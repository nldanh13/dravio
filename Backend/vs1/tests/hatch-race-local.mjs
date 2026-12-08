// Disposable local cluster, no hosted endpoint. Real independent psql clients.
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { randomUUID,createHash } from 'node:crypto';
import assert from 'node:assert/strict';
import { openingWallet } from '../lib/opening-wallet.mjs';
import { mutationIdentity } from '../lib/mutation-wire.mjs';
const exec=promisify(execFile);
const info=JSON.parse((await exec('supabase',['status','--output','json'],{timeout:30000})).stdout);
const db=new URL(info.DB_URL);
assert.ok(['postgresql:','postgres:'].includes(db.protocol));
assert.ok(['localhost','127.0.0.1','[::1]'].includes(db.hostname));
assert.equal(db.pathname,'/postgres');assert.equal(decodeURIComponent(db.username),'postgres');assert.equal(db.search,'');
const env={...process.env};
for(const k of Object.keys(env))if(k.startsWith('PG'))delete env[k];
Object.assign(env,{PGHOST:db.hostname.replace(/^\[|\]$/g,''),PGPORT:db.port,PGDATABASE:'postgres',PGUSER:'postgres',
 PGPASSWORD:decodeURIComponent(db.password),PGSSLMODE:'disable',PGCONNECT_TIMEOUT:'5',PGAPPNAME:'dravio_hatch_race'});
const sql=async q=>(await exec('psql',['-X','-qAt','-v','ON_ERROR_STOP=1','-c',q],{env,timeout:90000})).stdout.trim();
const quote=s=>"'"+s.replaceAll("'","''")+"'";
const uid=quote(randomUUID()),sid=quote(randomUUID());
const layout=['BLD_001','BLD_002','BLD_003'].map((def_id,i)=>({building_id:'hatch-'+i,def_id,level:1,x:-6+6*i,y:0,rotation:0,buffer_amount:0,buffer_resource:null}));
await sql("begin;insert into auth.users(id) values("+uid+");insert into auth.sessions(id,user_id,created_at,updated_at) values("+sid+","+uid+",now(),now());insert into game.accounts(uid) values("+uid+");select game.initialize_wallet("+uid+","+quote(randomUUID())+",1,"+quote(JSON.stringify(openingWallet()))+"::jsonb);select game.enroll_local_tutorial("+uid+",1,now()+interval '2 hours',"+quote(JSON.stringify(layout))+"::jsonb);insert into game.local_approved_names(uid,name,valid_until) values("+uid+",'Moc',now()+interval '2 hours');select game.refresh_early_tutorial("+uid+",1);select game.bind_session("+uid+","+sid+",now()+interval '2 hours');commit;");
function cmd(endpoint,payload,rev,request_id=randomUUID()){
 const raw=Buffer.from(JSON.stringify({request_id,session_epoch:1,config_version:1,expected_revision:rev,payload}));
 const {payloadHash}=mutationIdentity(endpoint,raw);
 return "select game.run_local_tutorial("+uid+","+sid+",1,"+quote(request_id)+","+quote(endpoint)+","+quote(payloadHash)+",1,"+rev+","+quote(JSON.stringify(payload))+"::jsonb)";
}
const run=async(endpoint,payload,rev)=>{const r=JSON.parse(await sql(cmd(endpoint,payload,rev)));assert.equal(r.status,'committed');return r;};
await run('region.profile_confirm',{},0);
await sql('select pg_sleep(3.1)');
await run('intro.complete_or_skip',{mode:'skip'},1);
await run('leader.create',{template:'m',name:'Moc'},2);
const egg=await run('tutorial.find_egg',{},3);
const hatch=await run('tutorial.place_egg',{egg_id:egg.result.egg_id,nest_id:'hatch-2'},4);
await sql('select pg_sleep(7.1)');
const explicit=cmd('tutorial.hatch_complete',{job_id:hatch.result.job_id},5);
const worker='select game.catch_up_local_founder('+uid+',1)';
const results=[];let i=0;
await Promise.all(Array.from({length:10},async()=>{while(i<100){
 const n=i++;
 try{
  const v=await sql(n%2===0?worker:explicit);
  results.push(n%2===0?{type:'worker'}:{type:'explicit',receipt:JSON.parse(v)});
 }catch(e){
  if(n%2!==0&&/VERSION_MISMATCH/.test(e.stderr||e.message))results.push({type:'explicit',stale:true});
  else throw e;
 }
}}));
assert.equal(results.length,100);
assert.equal(await sql("select count(*) from game.local_starter_dragons where uid="+uid),'1');
assert.equal(await sql("select count(*) from game.reward_claims where uid="+uid+" and claim_key='tutorial:TUT_006'"),'1');
assert.equal(await sql("select count(*) from game.request_registry where uid="+uid+" and endpoint in ('tutorial.hatch_complete','internal.tutorial.hatch') and state='committed'"),'1');
const row=JSON.parse(await sql("select jsonb_build_object('dragon_id',d.dragon_id,'born_at',d.born_at,'hatch_end_at',t.hatch_end_at,'completed',t.completed,'owned_count',p.snapshot->'owned_count','jobs',p.snapshot->'jobs') from game.local_starter_dragons d join game.local_tutorial t using(uid) join game.read_projections p using(uid) where d.uid="+uid));
assert.equal(row.born_at,row.hatch_end_at);assert.equal(row.completed,6);assert.equal(row.owned_count,1);assert.deepEqual(row.jobs,[]);
const receipts=results.filter(x=>x.receipt).map(x=>x.receipt);
for(const r of receipts){assert.equal(r.status,'committed');assert.equal(r.result.dragon_id,row.dragon_id);assert.deepEqual(r,receipts[0]);}
const internal=Number(await sql("select count(*) from game.request_registry where uid="+uid+" and endpoint='internal.tutorial.hatch' and state='committed'"));
assert.equal(internal,receipts.length?0:1);
console.log(JSON.stringify({status:'PASS',hatch_race:{n:100,concurrent_clients:10,workers:50,explicit_attempts:50,explicit_receipts:receipts.length,stale:results.filter(x=>x.stale).length,winner:internal?'worker':'explicit',dragon_count:1,claim_count:1,birth_at_deadline:true},limits:'One local founder, fake Auth rows; not production scheduler or full biology'}));
