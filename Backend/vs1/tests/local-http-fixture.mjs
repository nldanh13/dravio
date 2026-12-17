// Integration-only HTTP fixture, bound to loopback and never started by a
// production entrypoint. Uses disposable privileged psql, NOT a deployed role.
import { startLoopbackHttp,isLocalSyncRoute } from '../lib/loopback-http.mjs';
import { spawn,execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { createInterface } from 'node:readline';
import { randomUUID } from 'node:crypto';
import assert from 'node:assert/strict';
import { localAuthConfig,verifyLocalAccessToken } from '../lib/local-auth.mjs';
import { decodeSyncCommand,decodeSliceRequest,decodeSliceResponse } from '../lib/slice-contract.mjs';
import { decodeReadResponse } from '../lib/read-model.mjs';
import { p1Mutations,p1Queries } from '../lib/p1-fixture.mjs';
import { hatcheryInstalled } from '../lib/hatchery-inspection.mjs';
const exec=promisify(execFile);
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
   // A private worker may need several locked reads before its final write.
   // Each yield is one SQL statement returning a single JSON value.
   const steps=typeof statement==='string'?null:statement;
   const first=steps?steps.next().value:statement;
   const child=spawn('psql',args,{env,stdio:['pipe','pipe','pipe']});
   const lines=createInterface({input:child.stdout,crlfDelay:Infinity});
   const send=query=>child.stdin.write(query+";\n\\echo "+marker+"\n");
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
       let body=Buffer.from(raw.trim(),'utf8');
       if(steps){
         const next=steps.next(JSON.parse(body));
         if(!next.done){
           received=false;
           raw='';
           send(next.value);
           return;
         }
         body=Buffer.from(JSON.stringify(next.value));
       }
       value=validate(body);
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
   child.stdin.write("begin;\nset local statement_timeout='15s';\n");
   send(first);
 });
 return {auth:localAuthConfig(info),sql,transact};
}
export function localCommandSql(identity,endpoint,raw,{supportsHatch=false}={}){
 const u=literal(identity.uid),s=literal(identity.sessionId);
 if(isLocalSyncRoute(endpoint)||p1Queries.includes(endpoint)){
   const query=p1Queries.includes(endpoint);
   const {envelope:e,payloadHash}=query?{envelope:decodeSliceRequest(endpoint,raw)}:decodeSyncCommand(endpoint,raw);
   const handler=endpoint==='dragon.feed'?(supportsHatch?'p1_action':'run_local_manual_feed'):
     endpoint==='building.collect_all'?'run_local_collect_all':
     query||p1Mutations.includes(endpoint)?'p1_action':'run_local_tutorial';
   return {statement:"select game."+handler+"("+[u,s,e.session_epoch,query?'null':literal(e.request_id),literal(endpoint),query?'null':literal(payloadHash),
    e.config_version,e.expected_revision??'null',literal(JSON.stringify(e.payload))+'::jsonb'].join(',')+")",
    validate:body=>{
      // Internal blocked/pending are transport failures, not forged terminal receipts.
      const candidate=JSON.parse(body.toString('utf8'));
      if(['blocked','pending','tombstoned'].includes(candidate.status))throw fail(503,'FIXTURE_BLOCKED');
      const r=decodeSliceResponse(endpoint,body);
      if(!query&&r.request_id!==e.request_id)throw Error('Receipt identity mismatch');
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
// wrapPlan (fixture only) may decorate an ordinary command plan, e.g. the
// --serve-pve controlled birth time; it receives the default planner.
export async function startLocalHttp({auth,sql,transact},battleFixturePlan,replayPlan,wrapPlan){
 const supportsHatch=await hatcheryInstalled(sql);
 const base=(identity,endpoint,raw)=>localCommandSql(identity,endpoint,raw,{supportsHatch});
 const plan=wrapPlan?(identity,endpoint,raw)=>wrapPlan(identity,endpoint,raw,base):base;
 const server=await startLoopbackHttp({verify:token=>verifyLocalAccessToken(auth,token),plan,transact,battleFixturePlan,replayPlan,supportsHatch});
 return {...server,supportsHatch};
}
