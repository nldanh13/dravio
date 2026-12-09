// Run only inside run-local-db.sh's fresh disposable project.
// This is an actual multi-connection test, not an engine or reward benchmark.
import { execFile,spawn } from 'node:child_process';
import { promisify } from 'node:util';
import { randomUUID } from 'node:crypto';
import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
let stage='local guard';
try { await run(); }
catch(e) {
 // Never print psql argv, connection URL, password, raw SQL, seed or snapshot.
 console.error('Battle race failed at '+stage+': '+e.name);
 process.exitCode=1;
}
async function run(){
 const root=process.cwd();
 assert.ok(/\/dravio-vs2\.[A-Za-z0-9]+$/.test(root));
 assert.equal(process.env.DRAVIO_VS2_DISPOSABLE,root);
 assert.match(readFileSync('supabase/config.toml','utf8'),/^project_id = "dravio-vs2\.[A-Za-z0-9]+"$/m);
 const exec=promisify(execFile);
 const clean={...process.env};
 for(const k of Object.keys(clean))if(k.startsWith('PG')||k.startsWith('SUPABASE_'))delete clean[k];
 const info=JSON.parse((await exec('supabase',['status','--output','json'],{env:clean,timeout:30000})).stdout);
 const db=new URL(info.DB_URL);
 assert.ok(['postgresql:','postgres:'].includes(db.protocol));
 assert.ok(['127.0.0.1','localhost','[::1]'].includes(db.hostname));
 assert.equal(db.pathname,'/postgres');
 assert.equal(decodeURIComponent(db.username),'postgres');
 assert.equal(db.search,'');assert.equal(db.hash,'');assert.match(db.port,/^\d+$/);
 const env={...clean,PGHOST:db.hostname.replace(/^\[|\]$/g,''),PGPORT:db.port,
  PGDATABASE:'postgres',PGUSER:'postgres',PGPASSWORD:decodeURIComponent(db.password),PGSSLMODE:'disable',
  PGCONNECT_TIMEOUT:'5',PGAPPNAME:'dravio_vs2_race'};
 const args=['-X','-qAt','-v','ON_ERROR_STOP=1'];
 const sql=async q=>(await exec('psql',[...args,'-c',q],{env,timeout:30000,maxBuffer:1048576})).stdout.trim();
 const json=async q=>JSON.parse(await sql(q));
 const q=s=>{assert.match(s,/^[a-f0-9-]+$/);return "'"+s+"'";};
 const hash="'"+'a'.repeat(64)+"'",checksum="'"+'b'.repeat(64)+"'";
 const owner=()=>({uid:randomUUID(),sid:randomUUID(),dragon:randomUUID()});
 const a=owner(),b=owner(),c=owner();
 async function setup(o){
  await sql("begin;insert into auth.users(id) values("+q(o.uid)+");insert into auth.sessions(id,user_id,created_at,updated_at) values("+q(o.sid)+","+q(o.uid)+",now(),now());insert into game.accounts(uid) values("+q(o.uid)+");insert into game.local_battle_fixture_roster values("+q(o.uid)+","+q(o.dragon)+");select game.bind_session("+q(o.uid)+","+q(o.sid)+",now()+interval '1 hour');commit;");
 }
 stage='setup';for(const o of [a,b,c])await setup(o);
 const prepare=(o,req,h=hash,dragon=o.dragon,allowed=true)=>"select game.local_battle_prepare_fixture("+[q(o.uid),q(o.sid),1,q(req),h,1,1,allowed,"array["+q(dragon)+"::uuid]","'{\"fixture\":true}'::jsonb","'fixture-v1'",checksum].join(',')+")";
 const claim=(o,bid,emergency=false)=>"select game.local_battle_claim_fixture("+[q(o.uid),q(bid),true,emergency].join(',')+")";
 const fence=(o,bid,attempt)=>"select game.local_battle_check_fence_fixture(uid,battle_id,"+attempt+",snapshot_hash,engine_version,1,config_checksum) from game.local_battle_jobs where uid="+q(o.uid)+" and battle_id="+q(bid);
 const count=async(table,o,tail='')=>Number(await sql("select count(*) from game."+table+" where uid="+q(o.uid)+tail));
 async function parallel(n,fn){
  const out=new Array(n);let cursor=0;
  await Promise.all(Array.from({length:10},async()=>{while(cursor<n){const i=cursor++;out[i]=await fn(i);}}));
  return out;
 }
 // Admission races run before any lease is claimed: no timing assumption.
 stage='same identity admission';
 const req=randomUUID(),same=await parallel(100,()=>json(prepare(a,req)));
 assert.equal(same.filter(x=>x.status==='prepared').length,1);
 assert.equal(same.filter(x=>x.status==='pending').length,99);
 const bid=same[0].battle_id;assert.ok(same.every(x=>x.battle_id===bid));
 assert.equal(await count('local_battle_jobs',a),1);assert.equal(await count('local_battle_reservations',a),1);
 assert.equal(await count('request_registry',a," and endpoint='battle.resolve'"),1);
 await assert.rejects(()=>json(prepare(a,req,"'"+'c'.repeat(64)+"'")),e=>/REQUEST_CONFLICT/.test(e.stderr||''));
 stage='competing identities';
 const ids=Array.from({length:100},()=>randomUUID());
 const competing=await parallel(100,i=>json(prepare(b,ids[i])));
 assert.equal(competing.filter(x=>x.status==='prepared').length,1);
 assert.equal(competing.filter(x=>x.status==='busy').length,99);
 const other=competing.find(x=>x.status==='prepared').battle_id;
 assert.equal(await count('local_battle_jobs',b),1);assert.equal(await count('request_registry',b),1);
 await assert.rejects(()=>json(prepare(c,randomUUID(),hash,a.dragon)),e=>/NOT_OWNED/.test(e.stderr||''));
 // A single burst of ten worker connections. If the runner stalls beyond
 // lease expiry, fail rather than claiming a false one-worker result.
 stage='worker claim burst';
 const workers=await parallel(10,()=>json(claim(a,bid)));
 assert.equal(workers.filter(x=>x.status==='claimed'&&x.attempt===1).length,1);
 assert.equal(workers.filter(x=>x.status==='pending').length,9);
 assert.equal(await sql(fence(a,bid,0)),'stale_worker');
 // Multiple abort/recovery calls serialize. All see one identical receipt.
 stage='terminal abort burst';
 const aborted=await parallel(100,()=>json(claim(a,bid,true)));
 assert.ok(aborted.every(x=>x.status==='receipt'));
 for(const x of aborted)assert.deepEqual(x.receipt,aborted[0].receipt);
 assert.equal(aborted[0].receipt.error_code,'BATTLE_ABORTED');
 assert.equal(await count('local_battle_reservations',a),0);
 assert.equal(await count('local_battle_reservations',b),1);
 const replay=await json(prepare(a,req,hash,a.dragon,false));
 assert.deepEqual(replay.receipt,aborted[0].receipt);
 // Exact same request ID on another UID is legitimate; first finish that
 // UID's existing fixture, then admit independent identity.
 await json(claim(b,other,true));
 assert.equal((await json(prepare(b,req))).status,'prepared');
 const replacement=await json(prepare(a,randomUUID()));
 assert.equal(replacement.status,'prepared');
 assert.equal((await json(claim(a,bid,true))).status,'receipt');
 assert.equal(await sql(fence(a,bid,1)),'terminal');
 assert.equal(await count('local_battle_reservations',a," and battle_id="+q(replacement.battle_id)),1);
 // Kill the real local PostgreSQL backend after uncommitted statements,
 // not just the psql client; verify rollback then retry same identity.
 async function crash(statement){
  const app='dravio_vs2_crash_'+randomUUID().replaceAll('-','');
  const child=spawn('psql',args,{env:{...env,PGAPPNAME:app},stdio:['pipe','pipe','ignore']});
  let output='',timer;
  child.stdout.setEncoding('utf8');
  const closed=new Promise((resolve,reject)=>{child.once('error',reject);child.once('close',resolve);});
  // Attach both handlers before writing, so an early exit cannot hang.
  const ready=new Promise((resolve,reject)=>{
   timer=setTimeout(()=>reject(Error('Crash readiness timeout')),15000);
   child.stdout.on('data',v=>{output+=v;if(output.includes('UNCOMMITTED_READY')){clearTimeout(timer);resolve();}});
   child.once('close',()=>{clearTimeout(timer);reject(Error('Crash fixture closed early'));});
   child.once('error',reject);
  });
  child.stdin.on('error',()=>{});
  child.stdin.end("begin;\n"+statement+";\nselect 'UNCOMMITTED_READY';\nselect pg_sleep(60);\ncommit;\n");
  try{
   await ready;
   assert.equal(await sql("select pg_terminate_backend(pid) from pg_stat_activity where application_name='"+app+"' and pid<>pg_backend_pid()"),'t');
   assert.notEqual(await closed,0);
  }finally{clearTimeout(timer);if(child.exitCode===null)child.kill();await closed.catch(()=>{});}
 }
 stage='prepare crash rollback';
 const crashReq=randomUUID();await crash(prepare(c,crashReq));
 assert.equal(await count('request_registry',c),0);
 assert.equal(await count('local_battle_jobs',c),0);
 assert.equal(await count('local_battle_reservations',c),0);
 const retried=await json(prepare(c,crashReq));
 assert.equal(retried.status,'prepared');
 stage='abort crash rollback';
 await crash(claim(c,retried.battle_id,true));
 assert.equal(await count('local_battle_jobs',c," and state='prepared'"),1);
 assert.equal(await count('request_registry',c," and state='pending'"),1);
 assert.equal(await count('local_battle_reservations',c),1);
 const final=await json(claim(c,retried.battle_id,true));
 assert.equal(final.receipt.error_code,'BATTLE_ABORTED');
 assert.equal(await count('local_battle_reservations',c),0);
 stage='no grants or revision changes';
 for(const o of [a,b,c]){
   assert.equal(await count('ledger_entries',o),0);assert.equal(await count('reward_claims',o),0);
   assert.equal(await sql("select revision from game.accounts where uid="+q(o.uid)),'0');
 }
 // Ensure committed pending states and reservations agree after all races.
 assert.equal(await count('local_battle_reservations',a),1);
 assert.equal(await count('local_battle_reservations',b),1);
 console.log(JSON.stringify({status:'PASS',same_identity:100,competing_identities:100,worker_burst:10,abort_retries:100,
  crash_prepare:'rolled_back_then_retried',crash_abort:'rolled_back_then_retried',cross_uid:'denied',
  stale_worker:'fenced',ledger_writes:0,reward_claims:0,limits:'disposable synthetic roster/Auth rows; no engine or actual settlement'}));
}
