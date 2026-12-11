// Actual Auth / loopback HTTP / PostgreSQL lifecycle, not real combat.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { spawn } from 'node:child_process';
import { createInterface } from 'node:readline';
import { realpathSync,existsSync,statSync } from 'node:fs';
import { resolve } from 'node:path';
import { disposableDatabase,startLocalHttp,literal } from '../../vs1/tests/local-http-fixture.mjs';
import { provisionLocalTutorial } from '../../vs1/tests/local-tutorial-account.mjs';
import { authCall } from '../../vs1/lib/local-auth.mjs';
import { battleFixturePlan } from '../lib/battle-http-fixture.mjs';
let step='guard';
try {
 const root=realpathSync(process.cwd());
 assert.equal(root,process.env.DRAVIO_VS1_DISPOSABLE);
 assert.match(root,/\/dravio-vs1\.[A-Za-z0-9]+$/);
 assert.equal(statSync(root).mode&0o077,0);
 assert.ok(existsSync(resolve(root,'.dravio-vs1-disposable')));
 assert.ok(!existsSync(resolve(root,'supabase/.temp/project-ref')));
 const dll=process.env.DRAVIO_E2E_DLL;
 assert.ok(dll?.endsWith('/TutorialE2E.dll')&&existsSync(dll));
 const db=await disposableDatabase();
 step='provision';
 const account=await provisionLocalTutorial(db),uid=literal(account.identity.uid),dragon=randomUUID();
 await authCall(db.auth,'/logout?scope=local',{token:account.signup.access_token});
 await db.sql('insert into game.local_battle_fixture_roster(uid,dragon_id) values('+uid+','+literal(dragon)+')');
 const count=async(table,extra='')=>Number(await db.sql('select count(*) from game.'+table+' where uid='+uid+extra));
 const effectState=async()=>JSON.parse(await db.sql("select jsonb_build_object('wallet',(select jsonb_agg(to_jsonb(w) order by resource) from game.balances w where uid="+uid+"),'ledger',(select count(*) from game.ledger_entries where uid="+uid+"),'claims',(select count(*) from game.reward_claims where uid="+uid+"),'revision',(select revision from game.accounts where uid="+uid+"),'journal',(select count(*) from game.revision_log where uid="+uid+"))"));
 const before=await effectState();
 const server=await startLocalHttp(db,battleFixturePlan),disabled=await startLocalHttp(db);
 try {
  let workers=0,passes=0,work=Promise.resolve();
  const stages=['PVE_001','PVE_002','PVE_003','PVE_004'];
  async function worker(stage){
   step='worker '+stage;
   const job=JSON.parse(await db.sql("select to_jsonb(j) from game.local_battle_jobs j where uid="+uid+" and state='prepared'"));
   assert.equal(job.snapshot.selection.stage_id,stage);
   assert.equal(await count('local_battle_reservations'),1);
   const b=literal(job.battle_id);
   // Test-only availability flag: claim the existing private lifecycle
   // fixture. No CPU simulation or invented approved engine.
   const claim=JSON.parse(await db.sql('select game.local_battle_claim_fixture('+uid+','+b+',true,false)'));
   assert.equal(claim.status,'claimed');assert.equal(claim.attempt,1);
   const fence=await db.sql('select game.local_battle_check_fence_fixture(uid,battle_id,1,snapshot_hash,engine_version,1,config_checksum) from game.local_battle_jobs where uid='+uid+' and battle_id='+b);
   assert.equal(fence,'fence_valid');
   const aborted=JSON.parse(await db.sql('select game.local_battle_claim_fixture('+uid+','+b+',true,true)'));
   assert.equal(aborted.status,'receipt');assert.equal(aborted.receipt.error_code,'BATTLE_ABORTED');
   assert.equal(await count('local_battle_reservations'),0);
   assert.deepEqual(await effectState(),before);
  }
  step='C# lifecycle';
  await new Promise((resolve,reject)=>{
   const child=spawn('dotnet',[dll,'--battle-fixture'],{stdio:['pipe','pipe','inherit']});
   const lines=createInterface({input:child.stdout,crlfDelay:Infinity});
   const timer=setTimeout(()=>child.kill(),180000);
   let failure;
   lines.on('line',line=>{
    if(line.startsWith('BATTLE_FIXTURE_WORKER ')){
     const stage=line.slice('BATTLE_FIXTURE_WORKER '.length);
     if(stage!==stages[workers++]){failure=Error('Unexpected worker stage');child.kill();return;}
     work=work.then(()=>worker(stage)).catch(e=>{failure=e;child.kill();});
    }else if(line.startsWith('BATTLE_FIXTURE_PASS ')){
     if(line.slice('BATTLE_FIXTURE_PASS '.length)!==stages[passes++]){failure=Error('Unexpected pass stage');child.kill();}
    }
   });
   child.on('error',()=>{clearTimeout(timer);reject(Error('Cannot start C# fixture'));});
   child.on('close',async code=>{clearTimeout(timer);await work;lines.close();
    if(failure||code!==0||workers!==4||passes!==4)reject(Error('C# lifecycle failed'));else resolve();});
   child.stdin.on('error',()=>child.kill());
   child.stdin.end(JSON.stringify({scope:'disposable_battle_lifecycle_only',origin:server.base+'/',disabled_origin:disabled.base+'/',
    auth_base:db.auth.base,auth_public_key:db.auth.apiKey,email:account.credentials.email,password:account.credentials.password,
    uid:account.identity.uid,fixture_dragon_id:dragon}));
  });
  step='DB reconciliation';
  assert.deepEqual(await effectState(),before);
  assert.equal(await count('local_battle_jobs'," and state='aborted'"),4);
  assert.equal(await count('request_registry'," and endpoint='battle.resolve' and state='rejected' and receipt->>'error_code'='BATTLE_ABORTED'"),4);
  assert.equal(await count('request_registry'," and endpoint='battle.resolve'"),4);
  assert.equal(await count('local_battle_reservations'),0);
  console.log(JSON.stringify({status:'PASS',scope:'disposable_lifecycle_only',stages:4,pending_exact_retry:4,
   busy_transient:4,aborted:4,takeover:true,stale_denied:true,wallet_ledger_claim_revision_unchanged:true,
   engine:false,reward_settlement:false}));
 } finally {await server.close();await disabled.close();}
} catch(e){ console.error('Battle HTTP lifecycle failed at '+step+': '+e.name);process.exitCode=1; }
