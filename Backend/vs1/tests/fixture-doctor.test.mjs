import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {mkdtemp,mkdir,writeFile,chmod,rm,symlink} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {spawnSync} from 'node:child_process';
import {tables,careTables,careTriggerState,expectedInspection,inspectFixture,metadataSql,stateSql,careStateSql,guardedMigration,guardedCareMigration,guardedBuildSettlement,guardedQuestProgress} from '../lib/fixture-inspection.mjs';
import {parseArguments,inspectProject,localDockerHost,checkedContainer,diagnose} from '../dev/fixture-doctor.mjs';

const oldFeedHash=readFileSync(new URL('../schema/014_manual_care.sql',import.meta.url),'utf8').includes('\r\n')
 ?'83e61706fd30a97f6716ab38f79c3a0f6c2da2978d6ae1770778316126fd1e63'
 :'04c2b682ca54c0d2a85c33a698714fd37c24c4c535a504374aa41bfdc3d79237';
const id='a'.repeat(64),project='fixture_test';
const container={id,name:'/supabase_db_'+project,running:true,networks:{['supabase_network_'+project]:{}}};
const options={project:'/tmp/dravio-vs1.test',container:container.name.slice(1),apply:false};
function fixture(kind='current'){
 const expected=expectedInspection()[kind];
 return {meta:{database:'postgres',user:'postgres',tables:Object.fromEntries(tables.map(name=>[name,true])),
  quest_projection:expected.earned,functions:Object.entries(expected.functions).map(([name,hash])=>({name,hash,invoker:true})),
  care_tables:kind==='care'?Object.fromEntries(careTables.map(name=>[name,true])):{},
  care_triggers:kind==='care'?structuredClone(careTriggerState):{},
  stage_columns:kind!=='legacy'?{juvenile_at:true,adult_at:true}:{},stage_constraint:kind!=='legacy'},
  state:{rules:expected.rules,enrollment:{total:1,active:1,expired:0},legacy_history_exceeded:0,founders_beyond_proven_window:0,pending_requests:1},
  care:kind==='care'?{rules:expected.care_rules,feeds:2}:null};
}
function harness(kind='current'){
 let current=fixture(kind),writes=0;
 const calls=[];
 return {calls,get writes(){return writes;},set value(v){current=v;},io:{inspectProject:async()=>({project,root:options.project}),
  command:async(executable,args,input)=>{
   assert.equal(executable,'docker');calls.push({args,input});
   if(args[0]==='context')return JSON.stringify('unix:///var/run/docker.sock');
   if(args[2]==='inspect')return JSON.stringify(container);
   assert.deepEqual(args.slice(0,5),['--host','unix:///var/run/docker.sock','exec','-i',id]);
   if(input===metadataSql)return JSON.stringify(current.meta);
   if(input===stateSql)return JSON.stringify(current.state);
   if(input===careStateSql)return JSON.stringify(current.care);
   if(input===guardedQuestProgress('ordered')||input===guardedQuestProgress('legacy')){
    writes++;current.meta.quest_projection=expectedInspection().care.progress;return '';
   }
   if(input===guardedBuildSettlement()){writes++;current=fixture('care');return '';}
   if(input===guardedCareMigration()){writes++;current=fixture('care');return '';}
   assert.equal(input,guardedMigration());writes++;current=fixture('current');return '';
  }}};
}

test('current, exact legacy, changed function and partial migration are distinct',()=>{
 for(const [kind,schema,migration] of [['current','current_013','already_applied'],['legacy','legacy_012','available']]){
  const {meta,state}=fixture(kind);assert.equal(inspectFixture(meta,state).schema,schema);assert.equal(inspectFixture(meta,state).migration,migration);
 }
 for(const change of [f=>f.meta.functions[0].hash='b'.repeat(64),f=>f.meta.functions.push(f.meta.functions[0]),
  f=>f.meta.stage_columns={juvenile_at:true},f=>f.meta.tables.accounts=false,f=>f.meta.functions[0].invoker=false,
  f=>f.state.rules.local_idle_limit_seconds++,f=>f.meta.database='other']){
  const f=fixture();change(f);assert.equal(inspectFixture(f.meta,f.state).schema,'incompatible');
 }
 const history=fixture('legacy');history.state.legacy_history_exceeded=1;
 assert.equal(inspectFixture(history.meta,history.state).migration,'history_unsupported');
});

test('enrollment and pending counts are authoritative summaries, not a permission grant',()=>{
 const f=fixture();f.state.enrollment={total:2,active:0,expired:2};f.state.founders_beyond_proven_window=1;
 const result=inspectFixture(f.meta,f.state);
 assert.equal(result.enrollment,'expired');assert.equal(result.schema,'current_013');assert.equal(result.pending_requests,1);
 assert.equal(result.founders_beyond_proven_window,1);assert.ok(!JSON.stringify(result).includes('rules'));
 f.state.enrollment={total:2,active:1,expired:1};assert.equal(inspectFixture(f.meta,f.state).enrollment,'mixed');
 f.state.enrollment={total:2,active:2,expired:2};assert.equal(inspectFixture(f.meta,f.state).enrollment,'unknown');
});

test('default doctor and already-applied explicit command never write',async()=>{
 for(const kind of ['legacy','current']){
  const h=harness(kind);const result=await diagnose(options,h.io);
  assert.equal(result.schema,kind==='legacy'?'legacy_012':'current_013');assert.equal(h.writes,0);
  assert.ok(h.calls.filter(c=>c.input).every(c=>c.input.startsWith('begin read only;')));
 }
 const h=harness();const result=await diagnose({...options,apply:true},h.io);
 assert.equal(result.migration,'already_applied');assert.equal(h.writes,0);
});

test('explicit legacy application is guarded, verified and refuses unsupported states',async()=>{
 const h=harness('legacy');assert.equal((await diagnose({...options,apply:true},h.io)).migration,'applied');assert.equal(h.writes,1);
 const unsafe=harness('legacy'),f=fixture('legacy');f.state.legacy_history_exceeded=1;unsafe.value=f;
 await assert.rejects(diagnose({...options,apply:true},unsafe.io),{safeCode:'MIGRATION_NOT_ADMITTED'});assert.equal(unsafe.writes,0);
 const sql=guardedMigration();assert.ok(sql.startsWith('begin;\n'));assert.ok(sql.trimEnd().endsWith('commit;'));
 assert.match(sql,/lock table game\.local_founder_rules,game\.local_starter_dragons/);
 assert.match(sql,/prosrc/);assert.match(sql,/Existing founder history exceeds old checkpoint bound/);
 const topLevel=sql.replace(/\$\$[\s\S]*?\$\$/g,'$$ function-or-guard-body $$');
 assert.ok(!/update game\.(accounts|balances|local_tutorial|request_registry)\s+set/i.test(topLevel),'migration does not rewrite player rows');
});

test('local Docker endpoint and exact project/container identity are mandatory',()=>{
 assert.equal(localDockerHost('unix:///var/run/docker.sock'),'unix:///var/run/docker.sock');
 assert.equal(localDockerHost('npipe:////./pipe/docker_engine'),'npipe:////./pipe/docker_engine');
 for(const bad of ['tcp://127.0.0.1:2375','ssh://host','unix://remote/socket',null])assert.throws(()=>localDockerHost(bad),{safeCode:'DOCKER_CONTEXT_NOT_LOCAL'});
 assert.equal(checkedContainer(container,project,id),id);
 for(const bad of [{...container,name:'/supabase_db_other'},{...container,networks:{}},{...container,id:'not-an-id'}])
  assert.throws(()=>checkedContainer(bad,project,options.container),{safeCode:'CONTAINER_PROJECT_MISMATCH'});
 assert.throws(()=>checkedContainer({...container,running:false},project,id),{safeCode:'CONTAINER_STOPPED'});
 assert.throws(()=>parseArguments(['--project','relative','--container',options.container]),{safeCode:'ARGUMENTS_INVALID'});
 assert.throws(()=>parseArguments(['--project',options.project,'--container','x;secret']),{safeCode:'ARGUMENTS_INVALID'});
 assert.deepEqual(parseArguments(['--project',options.project,'--container',options.container]),options);
});

test('project inspection rejects hosted links, writable directories and aliases',async()=>{
 const root=await mkdtemp(join(tmpdir(),'dravio-vs1.'));
 try{
  await chmod(root,0o700);await mkdir(join(root,'supabase'));await writeFile(join(root,'.dravio-vs1-disposable'),'');
  await writeFile(join(root,'supabase','config.toml'),'project_id = "'+project+'"\n');
  assert.equal((await inspectProject(root)).project,project);
  await chmod(root,0o755);await assert.rejects(inspectProject(root),{safeCode:'PROJECT_NOT_DISPOSABLE'});await chmod(root,0o700);
  await mkdir(join(root,'supabase','.temp'));await writeFile(join(root,'supabase','.temp','project-ref'),'private-hosted-reference');
  await assert.rejects(inspectProject(root),{safeCode:'HOSTED_PROJECT_DENIED'});
  await rm(join(root,'supabase','.temp','project-ref'));
  await rm(join(root,'.dravio-vs1-disposable'));await symlink(join(root,'supabase','config.toml'),join(root,'.dravio-vs1-disposable'));
  await assert.rejects(inspectProject(root),{safeCode:'PROJECT_NOT_DISPOSABLE'});
 }finally{await rm(root,{recursive:true,force:true});}
});

test('CLI failure output is bounded and never echoes paths, credentials or tool messages',()=>{
 const privateText='private-secret-SQL-and-credential';
 const result=spawnSync(process.execPath,[new URL('../dev/fixture-doctor.mjs',import.meta.url).pathname,'--project','/'+privateText,'--container','invalid'],{encoding:'utf8'});
 assert.equal(result.status,1);assert.equal(result.stdout,'');
 const error=JSON.parse(result.stderr);assert.deepEqual(error,{scope:'disposable_local_only',status:'blocked',reason:'ARGUMENTS_INVALID'});
 assert.ok(!result.stderr.includes(privateText));
});

test('014 is distinct from 013 and care proof/trigger drift blocks admission',()=>{
 const f=fixture('care'),report=inspectFixture(f.meta,f.state,f.care);
 assert.equal(report.schema,'current_014');assert.equal(report.manual_care_migration,'already_applied');assert.equal(report.manual_feeds,2);
 assert.equal(report.build_settlement,'ordered');
 assert.equal(inspectFixture(fixture().meta,fixture().state).manual_care_migration,'available');
 for(const change of [v=>delete v.meta.care_tables.local_manual_feeds,
  v=>v.meta.care_tables.local_care_rules=false,v=>v.meta.care_triggers.manual_care_checkpoint.enabled='D',
  v=>v.meta.care_triggers.manual_care_checkpoint.relation='local_manual_feeds',
  v=>v.meta.care_triggers.manual_care_checkpoint.events=5,
  v=>v.meta.care_triggers.manual_feeds_immutable.function_schema='public',
  v=>v.meta.care_triggers.manual_care_committed.function='other',v=>v.care.rules.history_version++,
  v=>v.care.rules.food_per_hunger_point.adult++,v=>v.care.feeds=-1]){
  const bad=fixture('care');change(bad);assert.equal(inspectFixture(bad.meta,bad.state,bad.care).schema,'incompatible');
 }
});
test('the exact original 014 feed stays identifiable without accepting other drift or rewriting it',async()=>{
 const f=fixture('care'),h=harness('care');
 const feed=f.meta.functions.find(row=>row.name==='run_local_manual_feed');
 feed.hash=oldFeedHash;
 h.value=f;
 const report=await diagnose({...options,applyCare:true},h.io);
 assert.equal(report.schema,'current_014');assert.equal(report.build_settlement,'legacy');
 assert.equal(report.manual_care_migration,'already_applied');assert.equal(h.writes,0);
 for(const change of [
  rows=>rows.find(row=>row.name===feed.name).hash='0'.repeat(64),
  rows=>rows.find(row=>row.name===feed.name).invoker=false,
  rows=>rows.find(row=>row.name!==feed.name).hash='0'.repeat(64),
  rows=>rows.push(feed)
 ]){
  const bad=structuredClone(f);change(bad.meta.functions);
  const rejected=inspectFixture(bad.meta,bad.state,bad.care);
  assert.equal(rejected.schema,'incompatible');assert.equal(rejected.build_settlement,undefined);
 }
});
test('ordered settlement upgrades only an idle, unmodified old 014 and is idempotent',async()=>{
 const args=['--project',options.project,'--container',options.container,'--apply-build-settlement'];
 const opt=parseArguments(args);
 for(const flag of ['--apply-manual-care','--apply-founder-catchup','--renew-expired','--apply-build-settlement']){
  assert.throws(()=>parseArguments([...args,flag]));
  assert.throws(()=>parseArguments([flag,...args]));
 }
 const h=harness('care'),f=fixture('care');
 f.meta.functions.find(row=>row.name==='run_local_manual_feed').hash=oldFeedHash;
 h.value=f;
 await assert.rejects(diagnose(opt,h.io),{safeCode:'MIGRATION_NOT_ADMITTED'});
 assert.equal(h.writes,0);
 f.state.pending_requests=0;
 const result=await diagnose(opt,h.io);
 assert.equal(result.build_settlement,'ordered');
 assert.equal(result.build_settlement_applied,true);
 assert.equal((await diagnose(opt,h.io)).build_settlement_applied,undefined);
 assert.equal(h.writes,1);
 for(const kind of ['legacy','current']){
  const older=harness(kind);
  await assert.rejects(diagnose(opt,older.io),{safeCode:'MIGRATION_NOT_ADMITTED'});
  assert.equal(older.writes,0);
 }
 const sql=guardedBuildSettlement();
 assert.match(sql,/create or replace function game\.run_local_manual_feed/);
 assert.doesNotMatch(sql.replace(/\$\$[\s\S]*?\$\$/g,''),/\b(update|delete|insert|truncate|drop)\b/i);
});

test('manual care upgrade is separate, explicit, guarded and idempotent',async()=>{
 const args=['--project',options.project,'--container',options.container,'--apply-manual-care'];
 assert.deepEqual(parseArguments(args),{...options,applyCare:true});
 assert.throws(()=>parseArguments([...args,'--apply-founder-catchup']),{safeCode:'ARGUMENTS_INVALID'});
 assert.throws(()=>parseArguments([...args,'--apply-manual-care']),{safeCode:'ARGUMENTS_INVALID'});
 const old=harness('legacy');
 await assert.rejects(diagnose({...options,applyCare:true},old.io),{safeCode:'MIGRATION_NOT_ADMITTED'});assert.equal(old.writes,0);
 const ready=harness('current');
 const applied=await diagnose({...options,applyCare:true},ready.io);
 assert.equal(applied.schema,'current_014');assert.equal(applied.manual_care_migration,'applied');assert.equal(ready.writes,1);
 for(const request of [options,{...options,apply:true},{...options,applyCare:true}]){
  const current=harness('care'),report=await diagnose(request,current.io);
  assert.equal(report.schema,'current_014');assert.equal(current.writes,0);
  assert.ok(current.calls.filter(c=>c.input).every(c=>c.input.startsWith('begin read only;')));
 }
 const sql=guardedCareMigration();
 assert.match(sql,/lock table game\.accounts,game\.local_founder_rules,game\.local_starter_dragons/);
 assert.match(sql,/local_founder_events/);assert.match(sql,/Not the expected disposable 013 care source/);
 const topLevel=sql.replace(/\$\$[\s\S]*?\$\$/g,'$$ function-or-guard-body $$');
 assert.ok(!/update game\.(accounts|balances|local_tutorial|request_registry)\s+set/i.test(topLevel));
});

test('renewal requires explicit exclusive opt-in and a single eligible expired account',async()=>{
 const args=['--project',options.project,'--container',options.container,'--renew-expired'];
 const opt=parseArguments(args);
 for(const flag of ['--apply-manual-care','--apply-founder-catchup','--renew-expired']){
  assert.throws(()=>parseArguments([...args,flag]));
  assert.throws(()=>parseArguments([flag,...args]));
 }
 for(const change of [{pending_requests:1},{founders_beyond_proven_window:1},
  {enrollment:{active:1,total:1,expired:0}},{enrollment:{active:0,total:2,expired:2}},{}]){
  const h=harness('care'),f=fixture('care');
  Object.assign(f.state,{pending_requests:0,enrollment:{active:0,total:1,expired:1}},change);
  h.value=f;
  let calls=0;
  const command=async(exe,a,input)=>{
   if(input?.includes('do $renew$')){
    calls++;
    assert.match(input,/begin;.*lock_timeout.*[\s\S]*commit;$/);
    f.state.enrollment={active:1,total:1,expired:0};
    return '';
   }
   return h.io.command(exe,a,input);
  };
  const run=()=>diagnose(opt,{...h.io,command});
  if(Object.keys(change).length===0)assert.equal((await run()).renewed,true);
  await assert.rejects(run(),{safeCode:'RENEWAL_NOT_ADMITTED'});
  assert.equal(calls,Object.keys(change).length?0:1);
 }
});

test('quest visibility is optional, guarded and independent of 014 feed ordering',async()=>{
 const args=['--project',options.project,'--container',options.container,'--apply-quest-progress'];
 const opt=parseArguments(args);
 for(const flag of ['--apply-manual-care','--apply-founder-catchup','--renew-expired','--apply-build-settlement','--apply-quest-progress']){
  assert.throws(()=>parseArguments([...args,flag]));
  assert.throws(()=>parseArguments([flag,...args]));
 }
 for(const legacy of [true,false]){
  const h=harness('care'),f=fixture('care');
  if(legacy)f.meta.functions.find(row=>row.name==='run_local_manual_feed').hash=oldFeedHash;
  h.value=f;
  assert.equal((await diagnose(options,h.io)).quest_progress,'earned_only');
  await assert.rejects(diagnose(opt,h.io),{safeCode:'MIGRATION_NOT_ADMITTED'});
  f.state.pending_requests=0;
  const original=f.meta.quest_projection;
  f.meta.quest_projection='drift';
  await assert.rejects(diagnose(opt,h.io),{safeCode:'MIGRATION_NOT_ADMITTED'});
  assert.equal(h.writes,0);
  f.meta.quest_projection=original;
  assert.equal((await diagnose(opt,h.io)).quest_progress_applied,true);
  assert.equal((await diagnose(opt,h.io)).quest_progress,'visible');
  assert.equal(h.writes,1);
 }
 for(const kind of ['legacy','current']){
  const h=harness(kind);
  await assert.rejects(diagnose(opt,h.io),{safeCode:'MIGRATION_NOT_ADMITTED'});
  assert.equal(h.writes,0);
 }
 const sql=guardedQuestProgress('ordered');
 assert.match(sql,/create or replace function game\.p1_quests/);
 assert.doesNotMatch(sql,/\b(update|delete|insert|truncate|drop|grant)\b/i);
 assert.throws(()=>guardedQuestProgress('unknown'));
});

test('both original 014 coordinator functions remain compatible as a pair only',()=>{
 const f=fixture('care'),get=name=>f.meta.functions.find(row=>row.name===name);
 const crlf=readFileSync(new URL('../schema/014_manual_care.sql',import.meta.url),'utf8').includes('\r\n');
 get('admit_sync').hash=crlf?'21c9d901b6f5881222d5dac4501608127e4e5b8856bfc0032970a3493c2ceb08':
  'e757f411f7e0910e8be89e4c6d5fddea9734aace1c7a383ba37245ff48837f28';
 assert.equal(inspectFixture(f.meta,f.state,f.care).schema,'incompatible');
 get('finish_sync').hash=crlf?'1313df03030f632cdfeac703fa7af44ba5fa69b6129c270e2877b055c8b5cf09':
  'e36900cb1bc77a68674966cc1ab34a2118aad9ab4412e456e3910da749e9c599';
 assert.equal(inspectFixture(f.meta,f.state,f.care).schema,'current_014');
 assert.ok(guardedQuestProgress('ordered').includes(get('admit_sync').hash));
 get('run_local_manual_feed').hash=oldFeedHash;
 assert.equal(inspectFixture(f.meta,f.state,f.care).build_settlement,'legacy');
 assert.ok(guardedBuildSettlement().includes(get('finish_sync').hash));
 assert.ok(guardedBuildSettlement().includes(readFileSync(new URL('../schema/011_local_build.sql',import.meta.url),'utf8').includes('\r\n')
   ?'aa16749052fa8c3df05905ba813122be3c8bbb43583757c2b09744cf0ef85e03'
   :'551bb6b211289dae75a877155bf0a60c3cc482dd28554f82a7874d93a47d7717'));
});

test('015 requires the reviewed dispatcher, complete protected hatchery and current quest projection',()=>{
 const f=fixture('care');
 f.meta.hatchery_present=true;
 const check=()=>inspectFixture(f.meta,f.state,f.care).schema;
 assert.equal(check(),'incompatible');
 f.meta.hatchery_installed=true;
 assert.equal(check(),'incompatible');
 f.meta.quest_projection=expectedInspection().care.progress;
 assert.equal(check(),'current_015');
 f.meta.hatchery_installed=false;
 assert.equal(check(),'incompatible');
});
