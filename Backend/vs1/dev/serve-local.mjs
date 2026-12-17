// Foreground Unity Editor integration bridge. Never deploy this fixture.
import { existsSync,readFileSync,realpathSync,statSync,writeFileSync,unlinkSync } from 'node:fs';
import { basename,join } from 'node:path';
import { randomUUID } from 'node:crypto';
import assert from 'node:assert/strict';
import { disposableDatabase,literal,startLocalHttp } from '../tests/local-http-fixture.mjs';
import { provisionLocalTutorial } from '../tests/local-tutorial-account.mjs';
import { authCall } from '../lib/local-auth.mjs';

function requireDisposableRoot(){
 const root=realpathSync(process.cwd()),expected=process.env.DRAVIO_VS1_DISPOSABLE;
 if(!expected||root!==expected||!/^dravio-vs1\.[A-Za-z0-9]+$/.test(basename(root))||
    (statSync(root).mode&0o077)!==0||
    !existsSync(join(root,'.dravio-vs1-disposable'))||
    existsSync(join(root,'supabase','.temp','project-ref')))throw Error('Disposable runner required');
 const config=readFileSync(join(root,'supabase','config.toml'),'utf8');
 if(!/^project_id = "[A-Za-z0-9._-]+"$/m.test(config))throw Error('Missing local config');
 return root;
}
async function smoke(server,db,account){
 const first=await authCall(db.auth,'/token?grant_type=password',{body:account.credentials});
 const wire=async(endpoint,payload,token,status=200)=>{
  const res=await fetch(server.base+'/'+endpoint,{method:'POST',headers:{'content-type':'application/json',...(token?{authorization:'Bearer '+token}:{})},body:JSON.stringify(payload),redirect:'error',signal:AbortSignal.timeout(30000)});
  assert.equal(res.status,status);return res.json();
 };
 const boot={protocol_version:1,app_version:'editor-bridge-smoke'};
 await wire('session.bootstrap',boot,null,401);
 const initial=await wire('session.bootstrap',boot,first.access_token);
 assert.equal(initial.status,'ready');
 assert.equal(initial.snapshot.revision,0);
 const request={request_id:randomUUID(),session_epoch:1,config_version:1,expected_revision:0,payload:{}};
 const receipt=await wire('region.profile_confirm',request,first.access_token);
 assert.equal(receipt.status,'committed');
 assert.deepEqual(await wire('region.profile_confirm',request,first.access_token),receipt);
 const delta=await wire('session.delta',{session_epoch:1,config_version:1,since_revision:0},first.access_token);
 assert.equal(delta.status,'delta');
 const second=await authCall(db.auth,'/token?grant_type=password',{body:account.credentials});
 const challenge=await wire('session.bootstrap',boot,second.access_token);
 assert.equal(challenge.status,'takeover_required');
 assert.ok(!Object.hasOwn(challenge,'snapshot'));
 const takeover={protocol_version:1,request_id:randomUUID(),expected_previous_epoch:1,confirm:true};
 const changed=await wire('session.takeover',takeover,second.access_token);
 assert.equal(changed.session_epoch,2);
 await wire('session.delta',{session_epoch:1,config_version:1,since_revision:1},first.access_token,409);
 const restored=await wire('session.bootstrap',boot,second.access_token);
 assert.equal(restored.status,'ready');assert.equal(restored.snapshot.revision,1);
 assert.deepEqual(await wire('region.profile_confirm',{...request,session_epoch:2},second.access_token),receipt);
 console.log(JSON.stringify({status:'PASS',editor_bridge:{real_local_auth:true,bootstrap:true,mutation_retry:true,delta:true,takeover:true,stale_session_denied:true,reconnect_revision:1},limits:'Disposable loopback only; not Unity or Android evidence'}));
}
async function main(){
 const mode=process.argv.slice(2);
 if(mode.length>1||(mode.length===1&&!['--smoke','--pve'].includes(mode[0])))throw Error('Unexpected mode');
 const root=requireDisposableRoot();
 const db=await disposableDatabase();
 let server,descriptor;
 try{
  const account=await provisionLocalTutorial(db);
  // Sign-up session has not been bound to game state. Revoke it so the
  // Editor starts with its own real login. No token in handoff.
  await authCall(db.auth,'/logout?scope=local',{token:account.signup.access_token});
  if(mode[0]==='--pve'){
   // ENGINE_V1 PvE routes: only when run-local.sh --serve-pve installed the VS2 schema.
   const {createEngineBattleRoutes}=await import('../../vs2/lib/engine-http.mjs');
   const routes=createEngineBattleRoutes(db,{log:m=>console.log('PvE: '+m)});
   // Controlled birth time, the same fixture technique as pve-http-local: the
   // starter hatch is backdated in the hatch_complete transaction so the
   // tutorial dragon is past juvenile (4860 s) and battle-eligible right away.
   const aged=(identity,endpoint,raw,base)=>{
    const command=base(identity,endpoint,raw);
    if(endpoint!=='tutorial.hatch_complete'||typeof command.statement!=='string')return command;
    const backdate=`update game.local_tutorial set hatch_end_at=hatch_end_at-interval '4900 seconds' where uid=${literal(identity.uid)} and completed=5 and hatch_end_at>clock_timestamp()-interval '4000 seconds'`;
    return {...command,statement:backdate+';\n'+command.statement};
   };
   server=await startLocalHttp(db,routes.battlePlan,routes.replayPlan,aged);
  }else server=await startLocalHttp(db);
  // Only advertise the typed route on stacks with its atomic settlement.
  const bulk=await db.sql("select to_regprocedure('game.run_local_collect_all(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)') is not null");
  if(mode[0]==='--smoke'){
   assert.equal(bulk,'t','Fresh VS1 must include atomic harvest');
   assert.equal(server.supportsHatch,true,'Fresh VS1 must include reward hatching');
   await smoke(server,db,account);return;
  }
  const path=join(root,'editor-connection.json');
  writeFileSync(path,JSON.stringify({scope:'disposable_editor_only',api_base:server.base,auth_base:db.auth.base,
   auth_public_key:db.auth.apiKey,email:account.credentials.email,password:account.credentials.password,
   approved_name:account.approvedName,protocol_version:1,config_version:1,...(bulk==='t'?{collect_all:true}:{}),
   ...(server.supportsHatch?{supports_hatch:true}:{}),
   ...(mode[0]==='--pve'?{pve_engine:'ENGINE_V1'}:{})},null,2)+'\n',{flag:'wx',mode:0o600});
  descriptor=path;
  console.log('VS1 local Editor HTTP ready: '+server.base);
  console.log('Read connection descriptor locally: '+descriptor);
  console.log('Keep this terminal open. Ctrl+C stops and destroys the fixture.');
  await new Promise(resolve=>{
   const done=()=>{process.removeListener('SIGINT',done);process.removeListener('SIGTERM',done);resolve();};
   process.once('SIGINT',done);process.once('SIGTERM',done);
  });
 }finally{
  if(descriptor)unlinkSync(descriptor);
  if(server)await server.close();
 }
}
main().catch(()=>{console.error('VS1 Editor bridge failed (no credentials or SQL logged).');process.exitCode=1;});
