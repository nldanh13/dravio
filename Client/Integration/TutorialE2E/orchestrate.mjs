// This file is copied into a disposable archive of the pinned backend's tests
// directory. Imports and SQL follow the already-tested fixture, not a new API.
import assert from 'node:assert/strict';
import { randomUUID,randomBytes } from 'node:crypto';
import { spawn } from 'node:child_process';
import { authCall,verifyLocalAccessToken } from '../lib/local-auth.mjs';
import { openingWallet } from '../lib/opening-wallet.mjs';
import { disposableDatabase,literal,startLocalHttp } from './local-http-fixture.mjs';
const dll=process.env.DRAVIO_E2E_DLL;
assert.ok(dll?.endsWith('/TutorialE2E.dll'));
const db=await disposableDatabase();
const credentials={email:'csharp-'+randomUUID()+'@example.invalid',password:randomBytes(24).toString('base64url')+'Aa1!'};
const a=await authCall(db.auth,'/signup',{body:credentials});
const b=await authCall(db.auth,'/token?grant_type=password',{body:credentials});
const idA=await verifyLocalAccessToken(db.auth,a.access_token);
const idB=await verifyLocalAccessToken(db.auth,b.access_token);
assert.equal(idA.uid,idB.uid);assert.notEqual(idA.sessionId,idB.sessionId);
const uid=literal(idA.uid);
const layout=['BLD_001','BLD_002','BLD_003'].map((def_id,i)=>({building_id:'tutorial-'+i,def_id,level:1,x:-6+6*i,y:0,rotation:0,buffer_amount:0,buffer_resource:null}));
const opening=openingWallet();
await db.sql("begin;insert into game.accounts(uid) values("+uid+");select game.initialize_wallet("+uid+","+literal(randomUUID())+",1,"+literal(JSON.stringify(opening))+"::jsonb);select game.enroll_local_tutorial("+uid+",1,now()+interval '2 hours',"+literal(JSON.stringify(layout))+"::jsonb);insert into game.local_approved_names(uid,name,valid_until) values("+uid+",'Moc Long',now()+interval '2 hours');commit;");
const server=await startLocalHttp(db);
try{
 await new Promise((resolve,reject)=>{
  // No token in command-line arguments, environment or a file.
  const child=spawn('dotnet',[dll],{stdio:['pipe','inherit','inherit']});
  const timer=setTimeout(()=>{child.kill();},180000);
  child.on('error',()=>{clearTimeout(timer);reject(Error('Cannot start C# fixture'));});
  child.on('close',code=>{clearTimeout(timer);code===0?resolve():reject(Error('C# fixture failed'));});
  child.stdin.on('error',()=>{child.kill();});
  child.stdin.end(JSON.stringify({origin:server.base+'/',uid:idA.uid,token_a:a.access_token,token_b:b.access_token,initial_food:opening.food}));
 });
 const state=JSON.parse(await db.sql("select jsonb_build_object('claims',(select count(*) from game.reward_claims where uid="+uid+" and claim_key like 'tutorial:%'),'food',(select sum(delta) from game.ledger_entries where uid="+uid+" and resource='food'),'dragons',(select count(*) from game.local_starter_dragons where uid="+uid+"),'farms',(select count(*) from game.local_tutorial_farms where uid="+uid+"),'feed_receipts',(select count(*) from game.request_registry where uid="+uid+" and endpoint='tutorial.feed' and state='committed'))"));
 assert.deepEqual(state,{claims:11,food:opening.food+150,dragons:1,farms:1,feed_receipts:1});
 console.log(JSON.stringify({status:'PASS',csharp_database_reconciliation:state}));
}finally{await server.close();}
