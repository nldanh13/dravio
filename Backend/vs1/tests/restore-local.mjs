// Logical restore of game schema to a second disposable DB in the local cluster.
// Auth dependencies use minimal synthetic identity/session rows, NOT a full
// Supabase Auth/Storage backup, provider credential restore, or production DR test.
import {hatcheryTables} from '../lib/hatchery-inspection.mjs';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { mkdtemp,writeFile,readFile,rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { randomBytes,createHash } from 'node:crypto';
import assert from 'node:assert/strict';
import { openingWallet } from '../lib/opening-wallet.mjs';
import { prepareInventoryRestore,verifyInventoryRestore } from './restore-inventory-fixture.mjs';
import { captureCareRestore,verifyCareRestore } from './restore-care-fixture.mjs';
const exec=promisify(execFile);
const {stdout:status}=await exec('supabase',['status','--output','json'],{timeout:30000});
const url=new URL(JSON.parse(status).DB_URL);
assert.ok(['postgresql:','postgres:'].includes(url.protocol));
assert.ok(['localhost','127.0.0.1','[::1]'].includes(url.hostname));
assert.equal(url.pathname,'/postgres');
assert.equal(decodeURIComponent(url.username),'postgres');
assert.equal(url.search,'');
const config=await readFile('supabase/config.toml','utf8');
const projectId=/^project_id = "([a-zA-Z0-9._-]+)"$/m.exec(config)?.[1];
assert.ok(projectId,'local CLI project required');
const container='supabase_db_'+projectId;
// The image contains pg_dump matching its server version.
const env={...process.env};
for(const k of Object.keys(env))if(k.startsWith('PG'))delete env[k];
Object.assign(env,{PGHOST:url.hostname.replace(/^\[|\]$/g,''),PGPORT:url.port,
 PGDATABASE:'postgres',PGUSER:'postgres',PGPASSWORD:decodeURIComponent(url.password),
 PGSSLMODE:'disable',PGCONNECT_TIMEOUT:'5',PGAPPNAME:'dravio_vs1_restore'});
const args=['-X','-q','-A','-t','-v','ON_ERROR_STOP=1'];
const sql=async(statement,db='postgres')=>(await exec('psql',[...args,'-d',db,'-c',statement],
 {env,timeout:90000,maxBuffer:16<<20})).stdout.trim();
const db='vs1_restore_'+randomBytes(8).toString('hex');
const dir=await mkdtemp(join(tmpdir(),'dravio-restore-'));
const dumpPath=join(dir,'game.sql');
const quote=s=>"'"+s.replaceAll("'","''")+"'";
const tables=['accounts','sessions','request_registry','balances','ledger_entries','reward_claims',
 'revision_log','wallet_reservations','read_projections','local_tutorial','local_approved_names','local_founder_rules','local_starter_dragons','local_farm_rules','local_tutorial_farms','local_build_jobs','local_producers',
 'local_items','local_skills','local_gear','local_previews','local_reward_rights','local_build_events','local_reward_eggs',
 'local_care_rules','local_manual_feeds',...hatcheryTables];
async function state(target){
  const result={};
  for(const t of tables){
    const data=await sql("select coalesce(jsonb_agg(to_jsonb(t) order by to_jsonb(t)::text),'[]') from game."+t+" t",target);
    result[t]={count:JSON.parse(data).length,sha256:createHash('sha256').update(data).digest('hex')};
  }
  const mismatch=await sql("select count(*) from game.balances b where b.amount<>(select coalesce(sum(l.delta),0) from game.ledger_entries l where l.uid=b.uid and l.resource=b.resource) or b.reserved<>(select coalesce(sum(r.amount),0) from game.wallet_reservations r where r.uid=b.uid and r.resource=b.resource and r.state='held')",target);
  assert.equal(mismatch,'0');
  return result;
}
let created=false;
try{
// Populate a separate disposable UID with a real held reservation and a
// nonempty read projection. No production assets, no client endpoint.
const fixtureUid='18000000-0000-4000-8000-000000000001';
const fixtureSession='28000000-0000-4000-8000-000000000001';
const fixtureInit='38000000-0000-4000-8000-000000000001';
const fixtureHold='38000000-0000-4000-8000-000000000002';
const fixtureLayout=['BLD_001','BLD_002','BLD_003'].map((def_id,i)=>({building_id:'restore-fixture-'+i,def_id,level:1,x:-6+6*i,y:0,rotation:0,buffer_amount:0,buffer_resource:null}));
await sql("begin;insert into auth.users(id) values("+quote(fixtureUid)+");insert into auth.sessions(id,user_id,created_at,updated_at) values("+quote(fixtureSession)+","+quote(fixtureUid)+",now(),now());insert into game.accounts(uid) values("+quote(fixtureUid)+");select game.initialize_wallet("+quote(fixtureUid)+","+quote(fixtureInit)+",1,"+quote(JSON.stringify(openingWallet()))+"::jsonb);select game.enroll_local_tutorial("+quote(fixtureUid)+",1,now()+interval '2 hours',"+quote(JSON.stringify(fixtureLayout))+"::jsonb);select game.refresh_early_tutorial("+quote(fixtureUid)+",1);select game.bind_session("+quote(fixtureUid)+","+quote(fixtureSession)+",now()+interval '2 hours');select game.admit_sync("+quote(fixtureUid)+","+quote(fixtureSession)+",1,"+quote(fixtureHold)+",'building.create',repeat('e',64),1,null,1,true);select game.wallet_hold("+quote(fixtureUid)+","+quote(fixtureHold)+",'48000000-0000-4000-8000-000000000001','58000000-0000-4000-8000-000000000001','gold',60);update game.accounts set revision=1 where uid="+quote(fixtureUid)+";insert into game.revision_log(uid,revision,config_version,delta) values("+quote(fixtureUid)+",1,'1','{\"revision\":1}');select game.refresh_early_tutorial("+quote(fixtureUid)+",1);select game.finish_sync("+quote(fixtureUid)+","+quote(fixtureSession)+",1,"+quote(fixtureHold)+",'committed','{}',null,null);commit;");
  const careFixture=await captureCareRestore(statement=>sql(statement));
  const inventoryFixture=await prepareInventoryRestore(statement=>sql(statement));
  const expected=await state('postgres');
  assert.ok(expected.wallet_reservations.count>0);
  assert.ok(expected.read_projections.count>0);
  assert.ok(expected.local_tutorial.count>0);
  assert.ok(expected.local_founder_rules.count===1);
  assert.ok(expected.local_starter_dragons.count>0);
  assert.ok(expected.local_approved_names.count>0);
  assert.ok(expected.local_farm_rules.count===1);
  assert.ok(expected.local_tutorial_farms.count>0);
  assert.ok(expected.local_build_jobs.count>0);
  assert.ok(expected.local_producers.count>=2);
  assert.ok(expected.local_gear.count>0&&expected.local_skills.count>0&&expected.local_reward_rights.count>0);
  assert.ok(expected.local_reward_eggs.count>0&&expected.local_previews.count>0,'restore must include pending assets and a live preview');
  assert.equal(expected.local_care_rules.count,1);assert.ok(expected.local_manual_feeds.count>=2,'restore must include nonempty care history');
  assert.equal(expected.local_hatchery_rules.count,1);
  for(const table of ['local_hatch_jobs','local_hatched_dragons','local_hatched_feeds'])
   assert.ok(expected[table].count>0,'restore must include hatchery history in '+table);
  const fixtureIds=JSON.parse(await sql("select coalesce(jsonb_agg(uid),'[]') from game.accounts"));
  const authSessions=JSON.parse(await sql("select coalesce(jsonb_agg(jsonb_build_object('id',s.id,'user_id',s.user_id,'not_after',s.not_after)),'[]') from auth.sessions s join game.accounts a on a.uid=s.user_id"));
  const sourceVersion=await sql('show server_version');
  const dump=await exec('docker',['exec',container,'pg_dump','-U','postgres','--schema=game','--no-owner','--format=plain','postgres'],
    {timeout:90000,maxBuffer:16<<20});
  await writeFile(dumpPath,dump.stdout,{mode:0o600});
  await sql('create database '+db+' template template0');
  created=true;
  await sql('create schema auth;create table auth.users(id uuid primary key);create table auth.sessions(id uuid primary key,user_id uuid references auth.users(id),not_after timestamptz)',db);
  for(const id of fixtureIds)await sql('insert into auth.users(id) values('+quote(id)+')',db);
  for(const s of authSessions)await sql('insert into auth.sessions(id,user_id,not_after) values('+quote(s.id)+','+quote(s.user_id)+','+(s.not_after?quote(s.not_after):'null')+')',db);
  await exec('psql',[...args,'-d',db,'-f',dumpPath],{env,timeout:90000,maxBuffer:16<<20});
  assert.deepEqual(await state(db),expected);
  assert.equal(await sql("select count(*) from game.request_registry where state='pending' and sync_xid is not null",db),'0');
  assert.equal(await sql("select bool_and(relrowsecurity) from pg_class c join pg_namespace n on n.oid=c.relnamespace where n.nspname='game' and c.relkind='r'",db),'t');
  assert.equal(await sql("select has_schema_privilege('authenticated','game','USAGE')",db),'f');
  const uid='15000000-0000-4000-8000-000000000001',sid='25000000-0000-4000-8000-000000000001';
  const req='35000000-0000-4000-8000-000000000002';
  const original=JSON.parse(await sql("select receipt from game.request_registry where uid='"+uid+"' and request_id='"+req+"'"));
  const admission=JSON.parse(await sql("select game.admit_sync('"+uid+"','"+sid+"',1,'"+req+"','quest.claim',encode(sha256(convert_to('fixture:duplicate','UTF8')),'hex'),1,null,1,true)",db));
  assert.equal(admission.status,'receipt');
  assert.deepEqual(admission.receipt,original);
  const replayInventory=await sql("select bool_and(game.p1_action(r.uid,s.verified_session_id,s.epoch,r.request_id,r.endpoint,r.payload_hash,r.config_version::bigint,null,'{}'::jsonb)=r.receipt) from game.request_registry r join game.sessions s using(uid) where s.revoked_at is null and r.state='committed' and r.endpoint in ('craft.commit','gear.enhance','mail.claim')",db);
  assert.equal(replayInventory,'t');
  const replayHarvest=await sql(`select bool_and(game.run_local_collect_all(r.uid,s.verified_session_id,s.epoch,
    r.request_id,r.endpoint,r.payload_hash,r.config_version::bigint,r.sync_revision_before,'{}'::jsonb)=r.receipt)
    from game.request_registry r join game.sessions s using(uid) where s.revoked_at is null
      and r.state='committed' and r.endpoint='building.collect_all'`,db);
  assert.equal(replayHarvest,'t','restored collect-all receipt returns without re-settling a single producer');
  const careRestore=await verifyCareRestore(statement=>sql(statement,db),careFixture);
  assert.deepEqual(await state(db),expected);
  const inventoryRestore=await verifyInventoryRestore(statement=>sql(statement,db),inventoryFixture);
  await state(db); // Recheck ledger/hold reconciliation after actual restored writes.
  console.log(JSON.stringify({status:'PASS',server_version:sourceVersion,scope:'game schema logical dump/restore, same disposable PostgreSQL cluster, minimal Auth dependencies',
    dump_sha256:createHash('sha256').update(dump.stdout).digest('hex'),
    rows:Object.fromEntries(Object.entries(expected).map(([k,v])=>[k,v.count])),
    exact_table_hashes:true,ledger_mismatch:0,receipt_replay:'unchanged',bulk_replay:true,rls:true,inventory_restore:inventoryRestore,care_restore:careRestore}));
}finally{
  try{if(created)await sql('drop database '+db+' with (force)');}
  finally{await rm(dir,{recursive:true,force:true});}
}
