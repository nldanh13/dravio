// Integration-only HTTP fixture, bound to loopback and never started by a
// production entrypoint. Uses disposable privileged psql, NOT a deployed role.
import { createServer } from 'node:http';
import { spawn,execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { createInterface } from 'node:readline';
import { randomUUID } from 'node:crypto';
import assert from 'node:assert/strict';
import { localAuthConfig,verifyLocalAccessToken } from '../lib/local-auth.mjs';
import { decodeSyncCommand,decodeSliceRequest,decodeSliceResponse } from '../lib/slice-contract.mjs';
import { decodeReadResponse } from '../lib/read-model.mjs';
const exec=promisify(execFile);
const sync=new Set(['region.profile_confirm','intro.complete_or_skip','leader.create','tutorial.find_egg',
 'tutorial.place_egg','tutorial.hatch_complete','tutorial.dragon_seen','tutorial.build_farm',
 'building.collect','tutorial.feed','tutorial.complete']);
const sessions=new Set(['session.bootstrap','session.delta','session.takeover']);
const MAX=1048576;
const fail=(status,code)=>Object.assign(new Error(code),{httpStatus:status,publicCode:code});
export const literal=s=>"E'"+String(s).replaceAll("\\","\\\\").replaceAll("'","''")+"'";
export async function disposableDatabase(){
 const info=JSON.parse((await exec('supabase',['status','--output','json'],{timeout:30000})).stdout);
 const db=new URL(info.DB_URL);
 assert.ok(['postgresql:','postgres:'].includes(db.protocol));
 assert.ok(['localhost','127.0.0.1','[::1]'].includes(db.hostname));
 assert.equal(db.pathname,'/postgres');assert.equal(decodeURIComponent(db.username),'postgres');assert.equal(db.search,'');
 const env={...process.env};
 for(const k of Object.keys(env))if(k.startsWith('PG'))delete env[k];
 Object.assign(env,{PGHOST:db.hostname.replace(/^\[|\]$/g,''),PGPORT:db.port,PGDATABASE:'postgres',PGUSER:'postgres',
  PGPASSWORD:decodeURIComponent(db.password),PGSSLMODE:'disable',PGCONNECT_TIMEOUT:'5',PGAPPNAME:'dravio_http_fixture'});
 const args=['-X','-qAt','-v','ON_ERROR_STOP=1','-v','VERBOSITY=terse'];
 const sql=async q=>(await exec('psql',[...args,'-c',q],{env,timeout:90000,maxBuffer:4*MAX})).stdout.trim();
 // Keep transaction open until candidate response passes the exact wire validator.
 // No response sent before successful commit, including deferred SQL constraints.
 const transact=(statement,validate)=>new Promise((resolve,reject)=>{
   const marker='END_'+randomUUID().replaceAll('-','');
   const child=spawn('psql',args,{env,stdio:['pipe','pipe','pipe']});
   const lines=createInterface({input:child.stdout,crlfDelay:Infinity});
   let raw='',stderr='',value,validationError,received=false,finished=false;
   const finish=(err,result)=>{if(finished)return;finished=true;clearTimeout(timer);lines.close();if(err)reject(err);else resolve(result);};
   const timer=setTimeout(()=>{child.kill();finish(fail(503,'FIXTURE_TIMEOUT'));},30000);
   child.stderr.setEncoding('utf8');
   child.stderr.on('data',v=>{stderr=(stderr+v).slice(-16000);});
   child.stdin.on('error',()=>{}); // close/error determines success, never EPIPE.
   child.on('error',()=>finish(fail(500,'FIXTURE_DB_ERROR')));
   lines.on('line',line=>{
     if(received)return;
     if(line!==marker){
       raw+=line+'\n';
       if(Buffer.byteLength(raw)>MAX+1){validationError=fail(500,'FIXTURE_RESPONSE_LIMIT');child.kill();}
       return;
     }
     received=true;
     try{
       value=validate(Buffer.from(raw.trim(),'utf8'));
       child.stdin.end('commit;\n');
     }catch(e){validationError=e;child.stdin.end('rollback;\n');}
   });
   child.on('close',code=>{
     if(validationError)return finish(validationError);
     if(code===0&&received)return finish(null,value);
     const m=stderr.match(/ERROR:\s*(SESSION_REPLACED|VERSION_MISMATCH|REQUEST_CONFLICT|Local fixture denied|Account missing or not active|Invalid auth binding)(?:\r?\n|$)/);
     if(m){
       const publicCode=m[1];
       return finish(['SESSION_REPLACED','VERSION_MISMATCH','REQUEST_CONFLICT'].includes(publicCode)?
        fail(409,publicCode):fail(403,'FIXTURE_DENIED'));
     }
     finish(fail(500,'FIXTURE_DB_ERROR'));
   });
   child.stdin.write("begin;\nset local statement_timeout='15s';\n"+statement+";\n\\echo "+marker+"\n");
 });
 return {auth:localAuthConfig(info),sql,transact};
}
export function localCommandSql(identity,endpoint,raw){
 const u=literal(identity.uid),s=literal(identity.sessionId);
 if(sync.has(endpoint)){
   const {envelope:e,payloadHash}=decodeSyncCommand(endpoint,raw);
   return {statement:"select game.run_local_tutorial("+[u,s,e.session_epoch,literal(e.request_id),literal(endpoint),literal(payloadHash),
    e.config_version,e.expected_revision??'null',literal(JSON.stringify(e.payload))+'::jsonb'].join(',')+")",
    validate:body=>{
      // Internal blocked/pending are transport failures, not forged terminal receipts.
      const candidate=JSON.parse(body.toString('utf8'));
      if(['blocked','pending','tombstoned'].includes(candidate.status))throw fail(503,'FIXTURE_BLOCKED');
      const r=decodeSliceResponse(endpoint,body);
      if(r.request_id!==e.request_id)throw Error('Receipt identity mismatch');
      return r;
    }};
 }
 const e=decodeSliceRequest(endpoint,raw);
 if(endpoint==='session.bootstrap')return {statement:"select game.local_read_bootstrap("+u+","+s+")",
   validate:body=>decodeReadResponse(endpoint,body)};
 if(endpoint==='session.delta')return {statement:"select game.local_read_delta("+[u,s,e.session_epoch,e.config_version,e.since_revision].join(',')+")",
   validate:body=>decodeReadResponse(endpoint,body,{expectedEpoch:e.session_epoch,expectedConfig:e.config_version,since:e.since_revision})};
 if(endpoint==='session.takeover')return {statement:"select game.local_takeover("+[u,s,literal(e.request_id),e.expected_previous_epoch,'true'].join(',')+")",
   validate:body=>{const r=decodeSliceResponse(endpoint,body);if(r.request_id!==e.request_id)throw Error('Takeover receipt identity mismatch');return r;}};
 throw fail(404,'FIXTURE_ROUTE_DISABLED');
}
export async function startLocalHttp({auth,transact}){
 let active=0;
 const server=createServer({requestTimeout:15000,headersTimeout:10000,maxHeaderSize:65536},async(req,res)=>{
   let counted=false;
   const send=(status,value)=>{res.writeHead(status,{'content-type':'application/json','cache-control':'no-store'});res.end(JSON.stringify(value));};
   try{
     if(req.socket.remoteAddress!=='127.0.0.1')throw fail(403,'FIXTURE_LOOPBACK_ONLY');
     if(req.method!=='POST')throw fail(405,'FIXTURE_METHOD');
     const endpoint=req.url?.slice(1);
     if(!sync.has(endpoint)&&!sessions.has(endpoint))throw fail(404,'FIXTURE_ROUTE_DISABLED');
     if(req.headers['content-type']!=='application/json')throw fail(415,'FIXTURE_CONTENT_TYPE');
     if(active>=8)throw fail(503,'FIXTURE_BUSY');
     active++;counted=true;
     const token=/^Bearer ([-_.A-Za-z0-9]+)$/.exec(req.headers.authorization||'')?.[1];
     if(!token)throw fail(401,'FIXTURE_AUTH');
     const chunks=[];let size=0;
     for await(const chunk of req){
       size+=chunk.length;if(size>MAX)throw fail(413,'FIXTURE_BODY_LIMIT');chunks.push(chunk);
     }
     const raw=Buffer.concat(chunks);
     let identity;
     try{identity=await verifyLocalAccessToken(auth,token);}catch{throw fail(401,'FIXTURE_AUTH');}
     let plan;
     try{plan=localCommandSql(identity,endpoint,raw);}catch(e){if(e instanceof TypeError)throw fail(400,'FIXTURE_MALFORMED');throw e;}
     const result=await transact(plan.statement,plan.validate);
     send(200,result);
   }catch(e){
     // Never expose SQL, token, server secrets, payload or stack.
     if(!res.headersSent)send(e.httpStatus||500,{error:e.publicCode||'FIXTURE_INTERNAL'});
     else res.destroy();
   }finally{if(counted)active--;}
 });
 await new Promise((resolve,reject)=>{server.once('error',reject);server.listen(0,'127.0.0.1',resolve);});
 return {base:'http://127.0.0.1:'+server.address().port,
   close:()=>new Promise((resolve,reject)=>server.close(e=>e?reject(e):resolve()))};
}
