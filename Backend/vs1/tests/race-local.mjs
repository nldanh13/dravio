import { execFile, spawn } from 'node:child_process';
import { promisify } from 'node:util';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';
import { openingWallet } from '../lib/opening-wallet.mjs';

const exec=promisify(execFile);
// Only use CLI status for a freshly created local project. No arbitrary DB URL.
// Parse as data, never eval shell exports. Never print URL/password.
const { stdout:status }=await exec('supabase',['status','--output','json'],{timeout:30000});
const info=JSON.parse(status);
const url=new URL(info.DB_URL);
assert.ok(['postgresql:','postgres:'].includes(url.protocol));
assert.ok(['localhost','127.0.0.1','[::1]'].includes(url.hostname));
assert.equal(url.pathname,'/postgres');
assert.equal(decodeURIComponent(url.username),'postgres');
assert.equal(url.search,'');
const env={...process.env};
for(const k of Object.keys(env))if(k.startsWith('PG'))delete env[k];
Object.assign(env,{PGHOST:url.hostname.replace(/^\[|\]$/g,''),PGPORT:url.port,
  PGDATABASE:'postgres',PGUSER:'postgres',PGPASSWORD:decodeURIComponent(url.password),
  PGSSLMODE:'disable',PGCONNECT_TIMEOUT:'5',PGAPPNAME:'dravio_vs1_race'});
const args=['-X','-q','-A','-t','-v','ON_ERROR_STOP=1'];
const sql=async statement=>{
  const result=await exec('psql',[...args,'-c',statement],{env,timeout:90000,maxBuffer:1<<20});
  return result.stdout.trim();
};
const wallet=openingWallet();
await exec('psql',[...args,'-v','opening='+JSON.stringify(wallet),'-f',
  fileURLToPath(new URL('./race-fixture.sql',import.meta.url))],{env,timeout:90000});
const uid='15000000-0000-4000-8000-000000000001', session='25000000-0000-4000-8000-000000000001';
const uidB='15000000-0000-4000-8000-000000000002', sessionB='25000000-0000-4000-8000-000000000002';
const id=n=>'35000000-0000-4000-8000-'+String(n).padStart(12,'0');
const claimSQL=(n,key,u=uid,s=session)=>"select vs1_fixture.claim('"+u+"','"+s+"','"+id(n)+"','"+key+"')";
const claim=async(n,key,u=uid,s=session)=>JSON.parse(await sql(claimSQL(n,key,u,s)));
async function parallel(n,fn){
  const out=new Array(n);let i=0;
  await Promise.all(Array.from({length:10},async()=>{while(i<n){const j=i++;out[j]=await fn(j);}}));
  return out;
}
function percentile(values,p){const a=[...values].sort((x,y)=>x-y);return a[Math.ceil(p*a.length)-1];}
async function timed(n,fn){
  const times=[];
  const out=await parallel(n,async i=>{const start=performance.now();try{return await fn(i);}finally{times.push(performance.now()-start);}});
  return {out,p50_ms:percentile(times,.5),p95_ms:percentile(times,.95),p99_ms:percentile(times,.99)};
}
const duplicate=await timed(100,()=>claim(2,'fixture:duplicate'));
assert.equal(duplicate.out[0].status,'committed');
for(const result of duplicate.out)assert.deepEqual(result,duplicate.out[0]);
const race=await timed(100,i=>claim(100+i,'fixture:race'));
assert.equal(race.out.filter(x=>x.status==='committed').length,1);
assert.equal(race.out.filter(x=>x.status==='rejected'&&x.error_code==='ALREADY_CLAIMED').length,99);
await assert.rejects(()=>claim(2,'fixture:changed'),/REQUEST_CONFLICT/);
await assert.rejects(()=>claim(201,'fixture:foreign',uid,sessionB),/Invalid auth binding/);
assert.equal((await claim(2,'fixture:duplicate',uidB,sessionB)).status,'committed');

// Crash before commit: wait until uncommitted writes are complete, terminate the
// actual backend from another connection, then retry with the same ID.
const child=spawn('psql',args,{env:{...env,PGAPPNAME:'dravio_vs1_crash'},stdio:['pipe','pipe','pipe']});
let output='',stderr='';
child.stdout.setEncoding('utf8');child.stderr.setEncoding('utf8');
child.stderr.on('data',v=>stderr+=v);
const closed=new Promise((resolve,reject)=>{child.on('error',reject);child.on('close',(code)=>resolve(code));});
const ready=new Promise((resolve,reject)=>{
  const timeout=setTimeout(()=>reject(Error('Crash fixture readiness timeout')),15000);
  child.stdout.on('data',v=>{output+=v;if(output.includes('UNCOMMITTED_READY')){clearTimeout(timeout);resolve();}});
  child.on('close',()=>{clearTimeout(timeout);reject(Error('Crash fixture closed early: '+stderr));});
});
child.stdin.end('begin;\n'+claimSQL(300,'fixture:crash')+";\nselect 'UNCOMMITTED_READY';\nselect pg_sleep(60);\ncommit;\n");
try{
  await ready;
  assert.equal(await sql("select pg_terminate_backend(pid) from pg_stat_activity where application_name='dravio_vs1_crash' and pid<>pg_backend_pid()"),'t');
  assert.notEqual(await closed,0);
}finally{if(child.exitCode===null)child.kill();}
assert.equal(await sql("select count(*) from game.request_registry where uid='"+uid+"' and request_id='"+id(300)+"'"),'0');
assert.equal((await claim(300,'fixture:crash')).status,'committed');

// Response lost AFTER commit: intentionally discard first response, retry exact.
await claim(301,'fixture:lost_response');
const retry=await claim(301,'fixture:lost_response');
assert.equal(retry.status,'committed');
assert.equal(retry.revision,4);
const summary=JSON.parse(await sql("select jsonb_build_object('gold',(select amount from game.balances where uid='"+uid+"' and resource='gold'),'gold_b',(select amount from game.balances where uid='"+uidB+"' and resource='gold'),'revision',(select revision from game.accounts where uid='"+uid+"'),'claims',(select count(*) from game.reward_claims where uid='"+uid+"' and claim_key like 'fixture:%'),'ledger_mismatch',(select count(*) from game.balances b where b.amount<>(select coalesce(sum(l.delta),0) from game.ledger_entries l where l.uid=b.uid and l.resource=b.resource) or b.reserved<>(select coalesce(sum(r.amount),0) from game.wallet_reservations r where r.uid=b.uid and r.resource=b.resource and r.state='held')))"));
assert.equal(summary.gold,wallet.gold+28);
assert.equal(summary.gold_b,wallet.gold+7);
assert.equal(summary.revision,4);
assert.equal(summary.claims,4);
assert.equal(summary.ledger_mismatch,0);
console.log(JSON.stringify({status:'PASS',duplicate:{n:100,p50_ms:duplicate.p50_ms,p95_ms:duplicate.p95_ms,p99_ms:duplicate.p99_ms},
  claim_race:{n:100,committed:1,rejected:99,p50_ms:race.p50_ms,p95_ms:race.p95_ms,p99_ms:race.p99_ms},
  crash_before_commit:'rollback and retry',lost_response_after_commit:'same receipt',cross_uid:'denied',summary,
  limits:'10 concurrent independent psql clients; timings include process/network overhead; fixture only, not real auth or engine load'},null,2));
