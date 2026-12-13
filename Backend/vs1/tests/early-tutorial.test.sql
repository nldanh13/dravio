begin;
create extension if not exists pgtap with schema extensions;
set local search_path=public,extensions,pg_catalog;
select no_plan();
insert into auth.users(id) values ('17000000-0000-4000-8000-000000000001');
insert into auth.sessions(id,user_id,created_at,updated_at) values
 ('27000000-0000-4000-8000-000000000001','17000000-0000-4000-8000-000000000001',now(),now());
insert into game.accounts(uid) values ('17000000-0000-4000-8000-000000000001');
select game.initialize_wallet('17000000-0000-4000-8000-000000000001','37000000-0000-4000-8000-000000000001',1,'{"gold":1500,"food":500,"wood":1000,"stone":600,"crystal":0,"diamond":50}');
select game.enroll_local_tutorial('17000000-0000-4000-8000-000000000001',1,now()+interval '1 hour',
 '[{"building_id":"hq","def_id":"BLD_001","level":1,"x":-6,"y":0,"rotation":0,"buffer_amount":0,"buffer_resource":null},
 {"building_id":"builder","def_id":"BLD_002","level":1,"x":0,"y":0,"rotation":0,"buffer_amount":0,"buffer_resource":null},
 {"building_id":"nest","def_id":"BLD_003","level":1,"x":5,"y":0,"rotation":0,"buffer_amount":0,"buffer_resource":null}]');
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is(game.bootstrap_projection('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',now()+interval '1 hour',1)->>'status','ready','real starter state projected');
create function pg_temp.step(req uuid,endpoint text,rev bigint,payload jsonb) returns jsonb language sql as $$
 select game.run_local_tutorial('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,req,endpoint,
 encode(sha256(convert_to(endpoint||rev::text||payload::text,'UTF8')),'hex'),1,rev,payload)
$$;
select is(pg_temp.step('37000000-0000-4000-8000-000000000002','intro.complete_or_skip',0,'{"mode":"skip"}')->>'error_code','REQ_MISSING','intro cannot bypass region');
create temp table saved as select pg_temp.step('37000000-0000-4000-8000-000000000003','region.profile_confirm',0,'{}') receipt;
select is(receipt->'result'->>'step_id','TUT_001','region proof advances step one') from saved;
select is(pg_temp.step('37000000-0000-4000-8000-000000000003','region.profile_confirm',0,'{}'),receipt,'exact retry same receipt despite newer revision') from saved;
select is(pg_temp.step('37000000-0000-4000-8000-000000000004','region.profile_confirm',1,'{}')->>'error_code','ALREADY_CLAIMED','new ID cannot repeat region');
select is(pg_temp.step('37000000-0000-4000-8000-000000000005','intro.complete_or_skip',1,'{"mode":"skip"}')->>'error_code','NOT_READY','skip blocked before 3 seconds');
select pg_sleep(3.1);
select is(pg_temp.step('37000000-0000-4000-8000-000000000006','intro.complete_or_skip',1,'{"mode":"complete"}')->>'error_code','NOT_READY','complete still blocked before 15 seconds');
select is(pg_temp.step('37000000-0000-4000-8000-000000000007','intro.complete_or_skip',1,'{"mode":"skip"}')->'result'->>'step_id','TUT_002','skip succeeds after server timer');
select is(revision,2::bigint,'two committed revisions only') from game.accounts;
select is(count(*)::integer,2,'one claim per step') from game.reward_claims where claim_key like 'tutorial:%';
select is(amount,500::bigint,'intro and region do not mint or spend') from game.balances where resource='food';
select is(game.read_projection('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,1,0,1)->'changes'->1->'tutorial_completed','["TUT_001","TUT_002"]'::jsonb,'delta exposes ordered prefix');
select is((select snapshot->'tutorial_completed' from game.read_projections),'["TUT_001","TUT_002"]'::jsonb,'snapshot agrees with committed progression');
select ok(not has_function_privilege('authenticated','game.run_early_tutorial(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)','EXECUTE'),'local fixture not public RPC');
-- Local name approval comes from the trusted fixture, not a user claim.
select is(pg_temp.step('37000000-0000-4000-8000-000000000008','leader.create',2,'{"template":"m","name":"Denied"}')->>'error_code','NAME_REJECTED','unapproved name fails closed');
insert into game.local_approved_names(uid,name,valid_until) values ('17000000-0000-4000-8000-000000000001','Moc',now()+interval '1 hour');
select is(pg_temp.step('37000000-0000-4000-8000-000000000009','leader.create',2,'{"template":"m","name":"Moc"}')->'result'->'leader'->>'name','Moc','approved name committed');
create temp table egg_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000010','tutorial.find_egg',3,'{}') receipt;
select is(receipt->'result'->>'egg_id',(select starter_egg_id::text from game.local_tutorial),'one server-generated egg') from egg_receipt;
select is(pg_temp.step('37000000-0000-4000-8000-000000000010','tutorial.find_egg',3,'{}'),receipt,'egg retry returns original ID') from egg_receipt;
select is(pg_temp.step('37000000-0000-4000-8000-000000000011','tutorial.find_egg',4,'{}')->>'error_code','ALREADY_CLAIMED','new request cannot mint second egg');
select is(pg_temp.step('37000000-0000-4000-8000-000000000012','tutorial.place_egg',4,jsonb_build_object('egg_id','not-owned','nest_id','nest'))->>'error_code','NOT_OWNED','foreign egg rejected');
select is(pg_temp.step('37000000-0000-4000-8000-000000000013','tutorial.place_egg',4,jsonb_build_object('egg_id',starter_egg_id,'nest_id','wrong'))->>'error_code','NOT_OWNED','foreign nest rejected') from game.local_tutorial;
create temp table hatch_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000014','tutorial.place_egg',4,jsonb_build_object('egg_id',starter_egg_id,'nest_id','nest')) receipt from game.local_tutorial;
select is(receipt->'result'->>'job_id',(select starter_hatch_job_id::text from game.local_tutorial),'one hatch job') from hatch_receipt;
select is((receipt->'result'->>'end_at')::timestamptz-(select as_of from game.read_projections),interval '7 seconds','seven second deadline from same server timestamp') from hatch_receipt;
select is((select jsonb_array_length(snapshot->'eggs') from game.read_projections),0,'egg moved into hatch job');
select is((select jsonb_array_length(snapshot->'jobs') from game.read_projections),1,'one hatch job in snapshot');
select is((select jsonb_array_length(snapshot->'active_dragons') from game.read_projections),0,'no dragon before hatch settlement exists');
select is(game.read_projection('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,1,4,1)->>'status','syncing','blocked on missing hatch settlement, no pretend ready');
select is(pg_temp.step('37000000-0000-4000-8000-000000000014','tutorial.place_egg',4,jsonb_build_object('egg_id',starter_egg_id,'nest_id','nest')),(select receipt from hatch_receipt),'exact hatch receipt retry during syncing') from game.local_tutorial;
select is(pg_temp.step('37000000-0000-4000-8000-000000000015','tutorial.hatch_complete',5,jsonb_build_object('job_id','wrong'))->>'error_code','NOT_OWNED','wrong hatch rejected');
select is(pg_temp.step('37000000-0000-4000-8000-000000000016','tutorial.hatch_complete',5,jsonb_build_object('job_id',starter_hatch_job_id))->>'error_code','NOT_READY','cannot claim before seven seconds') from game.local_tutorial;
select is(count(*)::integer,0,'no premature dragon') from game.local_starter_dragons;
-- Reconnect before deadline is a coherent started job, not a fake grant.
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select snapshot->'jobs'->0->>'state' from game.read_projections),'started','reconnect sees started hatch');
select pg_sleep(7.1);
create temp table born_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000017','tutorial.hatch_complete',5,jsonb_build_object('job_id',starter_hatch_job_id)) receipt from game.local_tutorial;
select is(receipt->'result'->>'species_id','DRG_001','fixed founder species') from born_receipt;
select is(count(*)::integer,1,'exactly one founder') from game.local_starter_dragons;
select is((select born_at from game.local_starter_dragons),(select hatch_end_at from game.local_tutorial),'birth at actual server deadline');
select is((select snapshot->'active_dragons'->0->>'age' from game.read_projections),'baby','newborn not juvenile');
select is((select snapshot->'owned_count' from game.read_projections),'1'::jsonb,'owned count coherent');
select is((select snapshot->'jobs' from game.read_projections),'[]'::jsonb,'completed job removed');
select ok(not ((select snapshot->'active_dragons'->0 from game.read_projections)?'founder_private'),'private genome not exposed');
select is(pg_temp.step('37000000-0000-4000-8000-000000000017','tutorial.hatch_complete',5,jsonb_build_object('job_id',starter_hatch_job_id)),(select receipt from born_receipt),'exact original hatch receipt') from game.local_tutorial;
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is(count(*)::integer,1,'reconnect after claim no second founder') from game.local_starter_dragons;
select is(pg_temp.step('37000000-0000-4000-8000-000000000018','tutorial.hatch_complete',(select revision from game.accounts),jsonb_build_object('job_id',starter_hatch_job_id))->>'error_code','ALREADY_CLAIMED','new ID cannot hatch twice') from game.local_tutorial;
select is(pg_temp.step('37000000-0000-4000-8000-000000000019','tutorial.dragon_seen',(select revision from game.accounts),'{"dragon_id":"wrong"}')->>'error_code','NOT_OWNED','foreign dragon rejected');
select is(pg_temp.step('37000000-0000-4000-8000-000000000020','tutorial.dragon_seen',(select revision from game.accounts),jsonb_build_object('dragon_id',dragon_id))->'result'->>'step_id','TUT_007','owned founder seen') from game.local_starter_dragons;
select is((select completed::integer from game.local_tutorial),7,'seven ordered steps');
select is((select count(*)::integer from game.reward_claims where claim_key='tutorial:TUT_006'),1,'one hatch claim');
select is(game.local_idle_satiety(now(),now()+interval '900 seconds'),99750,'short idle exact absolute math');
select is(game.local_idle_satiety(now(),now()+interval '901 seconds'),99750,'900s no longer a catch-up cutoff');
select is(game.local_idle_satiety(now(),now()+interval '2148 seconds'),99404,'reported 2148s idle history');
select is(game.local_idle_satiety(now(),now()+interval '1 hour'),99000,'one hour idle');
select is(game.local_idle_satiety(now(),now()+interval '24 hours'),76000,'well-fed mathematical 24h interval');
select is(game.local_idle_satiety(now(),now()+interval '25 hours'),75000,'exact well-fed bound');
select throws_ok($q$select game.local_idle_satiety(now(),now()+interval '25 hours 0.001 seconds')$q$,'P0001',null,'below proven well-fed history blocked');
select throws_ok($q$select game.local_idle_satiety(now(),now()+interval '7 days')$q$,'P0001',null,'general long absence remains unsupported');
select is(game.local_founder_transition(now(),now()+interval '4859.999 seconds','juvenile'),null::timestamptz,'before exact growth boundary');
select is(game.local_founder_transition(now(),now()+interval '4860 seconds','juvenile'),now()+interval '4860 seconds','juvenile exact boundary');
select is(game.local_founder_transition(now(),now()+interval '34020 seconds','adult'),now()+interval '34020 seconds','adult exact boundary');
select ok(not has_function_privilege('authenticated','game.settle_local_founder(uuid,uuid,bigint)','EXECUTE'),'no public founder settlement');
select is(pg_temp.step('37000000-0000-4000-8000-000000000021','tutorial.feed',(select revision from game.accounts),jsonb_build_object('dragon_id',dragon_id))->>'error_code','REQ_MISSING','feed cannot skip farm') from game.local_starter_dragons;
create temp table farm_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000022','tutorial.build_farm',(select revision from game.accounts),'{}') receipt;
select is(receipt->'result'->>'def_id','BLD_004','first farm created') from farm_receipt;
select is((select buffer_amount from game.local_tutorial_farms),200::bigint,'initial 200 food in farm, not wallet');
select is((select amount from game.balances where resource='gold'),1500::bigint,'first farm free');
select is((select amount from game.balances where resource='food'),500::bigint,'no food minted to wallet on build');
select is(pg_temp.step('37000000-0000-4000-8000-000000000022','tutorial.build_farm',(select (receipt->>'revision')::bigint-1 from farm_receipt),'{}'),receipt,'farm exact retry') from farm_receipt;
-- Advance the persisted fixture production clock by 220 seconds to exercise
-- 11 extra food from the actual pinned rate without slowing down CI.
update game.local_tutorial_farms set created_at=created_at-interval '220 seconds';
select is(pg_temp.step('37000000-0000-4000-8000-000000000023','building.collect',(select revision from game.accounts),'{"building_id":"foreign"}')->>'error_code','NOT_OWNED','wrong farm denied');
create temp table harvest_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000024','building.collect',(select revision from game.accounts),jsonb_build_object('building_id',building_id)) receipt from game.local_tutorial_farms;
select is(receipt->'result'->'entries'->0->>'collected','200','exact first harvest transfer') from harvest_receipt;
select is((select amount from game.balances where resource='food'),700::bigint,'wallet receives 200');
select ok((select buffer_amount>=11 from game.local_tutorial_farms),'extra production remains in buffer');
select is(pg_temp.step('37000000-0000-4000-8000-000000000024','building.collect',(select (receipt->>'revision')::bigint-1 from harvest_receipt),jsonb_build_object('building_id',building_id)),(select receipt from harvest_receipt),'harvest exact retry') from game.local_tutorial_farms;
select is(pg_temp.step('37000000-0000-4000-8000-000000000025','building.collect',(select revision from game.accounts),jsonb_build_object('building_id',building_id))->>'status','blocked','no general harvest through tutorial route') from game.local_tutorial_farms;
select is(pg_temp.step('37000000-0000-4000-8000-000000000026','tutorial.feed',(select revision from game.accounts),'{"dragon_id":"foreign"}')->>'error_code','NOT_OWNED','foreign feed denied');
-- Regression: shift the trusted fixture birth and matching hatch deadline,
-- leaving the old evaluated time at birth (coherent full baby checkpoint).
-- Publish through the normal read path, not by changing wallet or pending IDs.
savepoint before_long_read;
create temp table prior_feed_revision as select revision from game.accounts;
update game.local_tutorial set hatch_end_at=clock_timestamp()-interval '2148 seconds';
update game.local_starter_dragons set born_at=(select hatch_end_at from game.local_tutorial),
 evaluated_at=(select hatch_end_at from game.local_tutorial),satiety_milli=100000;
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select retry_after_ms from game.read_projections),null::integer,'reported 2148s read becomes ready');
select ok((select revision>(select revision from prior_feed_revision) from game.accounts),'catch-up journal advances revision');
select is((select amount from game.balances where resource='food'),700::bigint,'read does not spend food');
create temp table stale_feed as select pg_temp.step('37000000-0000-4000-8000-000000000097','tutorial.feed',
 (select revision from prior_feed_revision),jsonb_build_object('dragon_id',dragon_id)) receipt from game.local_starter_dragons;
select is(receipt->>'error_code','VERSION_MISMATCH','unadmitted stale sealed feed has durable rejection') from stale_feed;
select is(pg_temp.step('37000000-0000-4000-8000-000000000097','tutorial.feed',
 (select revision from prior_feed_revision),jsonb_build_object('dragon_id',dragon_id)),(select receipt from stale_feed),'exact stale retry returns same rejection') from game.local_starter_dragons;
select is((select count(*) from game.ledger_entries where request_id='37000000-0000-4000-8000-000000000097'),0::bigint,'rejected feed has no debit');
-- Move the fixture forward across the first stage. Persisted transition is
-- the exact deadline and not the read timestamp.
update game.local_tutorial set hatch_end_at=clock_timestamp()-interval '4861 seconds';
update game.local_starter_dragons set born_at=(select hatch_end_at from game.local_tutorial),
 evaluated_at=(select hatch_end_at from game.local_tutorial),satiety_milli=100000;
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select snapshot->'active_dragons'->0->>'age' from game.read_projections),'juvenile','age advances on server read');
select is((select juvenile_at-born_at from game.local_starter_dragons),interval '4860 seconds','transition timestamp persisted');
create temp table delayed_feed as select pg_temp.step('37000000-0000-4000-8000-000000000098','tutorial.feed',(select revision from game.accounts),jsonb_build_object('dragon_id',dragon_id)) receipt from game.local_starter_dragons;
select is(receipt->'result'->>'age','juvenile','feed receipt preserves actual age') from delayed_feed;
select is((select amount from game.balances where resource='food'),650::bigint,'delayed feed charged exactly 50');
select is(pg_temp.step('37000000-0000-4000-8000-000000000098','tutorial.feed',(select (receipt->>'revision')::bigint-1 from delayed_feed),jsonb_build_object('dragon_id',dragon_id)),(select receipt from delayed_feed),'delayed feed exact replay') from game.local_starter_dragons;
rollback to before_long_read;
create temp table feed_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000027','tutorial.feed',(select revision from game.accounts),jsonb_build_object('dragon_id',dragon_id)) receipt from game.local_starter_dragons;
select is(receipt->'result'->>'consumed_food','50','first feed costs 50') from feed_receipt;
select is((select amount from game.balances where resource='food'),650::bigint,'final food 650');
select is((select level from game.local_starter_dragons),2,'level two');
select is((select snapshot->'active_dragons'->0->>'age' from game.read_projections),'baby','biological age unchanged');
select is(pg_temp.step('37000000-0000-4000-8000-000000000027','tutorial.feed',(select (receipt->>'revision')::bigint-1 from feed_receipt),jsonb_build_object('dragon_id',dragon_id)),(select receipt from feed_receipt),'feed exact retry') from game.local_starter_dragons;
select is(pg_temp.step('37000000-0000-4000-8000-000000000028','tutorial.complete',(select revision from game.accounts),'{}')->'result'->>'tutorial_done','true','tutorial completion');
select is((select completed::integer from game.local_tutorial),11,'all eleven steps');
select is((select count(*)::integer from game.reward_claims where claim_key like 'tutorial:%'),11,'one claim each');
select is((select sum(delta) from game.ledger_entries where resource='food'),650::numeric,'food ledger reconciles');
savepoint before_general_harvest;
create temp table general_harvest as
 select pg_temp.step('37000000-0000-4000-8000-000000000029','building.collect',
   (select revision from game.accounts),jsonb_build_object('building_id',building_id)) receipt
 from game.local_tutorial_farms;
select is((select buffer_amount from game.local_tutorial_farms),0::bigint,'post-tutorial harvest drains the settled producer');
select is((select completed::integer from game.local_tutorial),11,'ordinary harvest does not advance tutorial');
select is((select amount from game.balances where resource='food'),
  650+(select (receipt->'result'->'entries'->0->>'collected')::bigint from general_harvest),'ordinary harvest credits actual production');
rollback to before_general_harvest;
select is((select count(*) from game.request_registry where request_id='37000000-0000-4000-8000-000000000029'),0::bigint,'rolled-back harvest leaves no receipt');
select is((select amount from game.balances where resource='food'),650::bigint,'rolled-back harvest restores wallet');
create temp table build_receipt as select pg_temp.step('37000000-0000-4000-8000-000000000030',
 'building.create',(select revision from game.accounts),'{"def_id":"BLD_005","x":-16,"y":-16,"rotation":90}') receipt;
select is(receipt->>'status','committed','rotated sawmill fits lower unlocked corner') from build_receipt;
select is(pg_temp.step('37000000-0000-4000-8000-000000000031','building.create',(select revision from game.accounts),
 '{"def_id":"BLD_006","x":-15,"y":-15,"rotation":0}')->>'error_code','CELL_OCCUPIED','in-progress footprint blocks another job');
select is(pg_temp.step('37000000-0000-4000-8000-000000000032','building.create',(select revision from game.accounts),
 '{"def_id":"BLD_006","x":14,"y":15,"rotation":0}')->>'error_code','CELL_OCCUPIED','whole footprint must fit EXP_001');
select is(pg_temp.step('37000000-0000-4000-8000-000000000033','building.upgrade',(select revision from game.accounts),
 '{"building_id":"hq","target_level":2,"target_step":1}')->>'status','committed','HQ next level starts');
select is(pg_temp.step('37000000-0000-4000-8000-000000000034','building.create',(select revision from game.accounts),
 '{"def_id":"BLD_008","x":8,"y":8,"rotation":0}')->>'error_code','NO_BUILDER','two workers occupied');
update game.local_build_jobs set ready_at=clock_timestamp()-interval '1 minute';
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select snapshot->>'hq_level' from game.read_projections),'2','completed HQ visible on read');
select is((select jsonb_array_length(snapshot->'jobs') from game.read_projections),0,'finished jobs removed');
select is((select count(*) from game.local_producers),1::bigint,'one producer created on completion');
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select level from game.local_starter_dragons),2,'reconnect keeps level');
select throws_ok($q$select game.catch_up_local_founder('17000000-0000-4000-8000-000000000001',1)$q$,'P0001',null,'old idle worker cannot overwrite feed');
select ok(not has_function_privilege('authenticated','game.run_local_tutorial(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)','EXECUTE'),'tutorial route private');
create function pg_temp.p1(ep text,p jsonb,req uuid default gen_random_uuid()) returns jsonb language sql as $$
 select game.p1_action('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,req,ep,
   encode(sha256(convert_to(ep||p::text,'UTF8')),'hex'),1,null,p)
$$;
insert into game.local_items select uid,id,n from game.accounts cross join
 (values ('ITM_021',1),('ITM_001',11),('ITM_010',2),('ITM_011',1),('ITM_088',1)) t(id,n);
select is(pg_temp.p1('skill.learn',jsonb_build_object('dragon_id',dragon_id,'skill_id','SKL_001','scroll_id','ITM_021'))->>'status',
 'committed','owned scroll learns a skill') from game.local_starter_dragons;
select is((select count(*) from game.local_skills where equipped_slot is not null),0::bigint,'learn does not equip');
select is(pg_temp.p1('skill.upgrade',jsonb_build_object('dragon_id',dragon_id,'skill_id','SKL_001','target_level',n))->'result'->>'books_consumed',
 b::text,'upgrade cost for level '||n) from game.local_starter_dragons cross join (values(2,1),(3,2),(4,3),(5,5)) levels(n,b);
select is((select qty from game.local_items where item_id='ITM_001'),0::bigint,'all eleven books consumed');
select is(pg_temp.p1('skill.equip',jsonb_build_object('dragon_id',dragon_id,'skill_ids',jsonb_build_array('SKL_004','SKL_001')))->>'status',
 'committed','both initial slots accepted') from game.local_starter_dragons;
select is(pg_temp.p1('craft.preview','{"recipe_id":"REC_001","quantity":1}')->>'error_code','FEATURE_LOCKED','blocked evolution input/output');
create temp table craft_preview as select pg_temp.p1('craft.preview','{"recipe_id":"REC_002","quantity":1}')->'result' quote;
select is(quote->>'eligible','true','recipe quote eligible') from craft_preview;
create temp table crafted as select pg_temp.p1('craft.commit',jsonb_build_object('recipe_id','REC_002','quantity',1,'preview_id',quote->>'preview_id')) receipt from craft_preview;
select is(jsonb_array_length(receipt->'result'->'grants'->'gear_instance_ids'),1,'craft returns one instance') from crafted;
select is(pg_temp.p1('gear.equip',jsonb_build_object('dragon_id',d.dragon_id,'slot','attack','gear_id',g.id))->>'error_code',
 'LEVEL_INVALID','baby founder cannot equip level-five gear') from game.local_starter_dragons d cross join game.local_gear g;
create temp table enhance as select pg_temp.p1('gear.enhance_preview',jsonb_build_object('gear_id',id,'target_level',1))->'result' quote from game.local_gear;
select is(quote->'cost'->'resources'->0->>'amount','200','era I gold quote') from enhance;
select is(pg_temp.p1('gear.enhance',jsonb_build_object('gear_id',id,'target_level',1,'preview_id',quote->>'preview_id'))->'result'->>'outcome',
 'success','level-one enhance succeeds') from game.local_gear cross join enhance;
select is(pg_temp.p1('quest.claim',jsonb_build_object('quest_id',source_id,'period_id',period_id))->>'status',
 'committed','server-earned daily harvest claim') from game.local_reward_rights where source_id='DLY_04';
select is(pg_temp.p1('quest.claim',jsonb_build_object('quest_id',source_id,'period_id',period_id))->>'error_code',
 'ALREADY_CLAIMED','new request cannot duplicate reward') from game.local_reward_rights where source_id='DLY_04';
-- Isolated high-level test actor. The outer pgTAP transaction rolls back this
-- temporary relaxation of the tutorial-only founder fixture.
set constraints all immediate;
alter table game.local_starter_dragons drop constraint local_first_feed_state;
set constraints all deferred;
update game.local_starter_dragons set level=5;
select is(pg_temp.p1('gear.equip',jsonb_build_object('dragon_id',d.dragon_id,'gear_id',g.id,'slot','attack'))->'result'->'gear_ids'->>0,
 g.id::text,'equip retains the same gear instance') from game.local_starter_dragons d cross join game.local_gear g;
select is(pg_temp.p1('gear.unequip',jsonb_build_object('dragon_id',dragon_id,'slot','attack'))->'result'->'gear_ids',
 '[null,null,null]'::jsonb,'unequip preserves empty tuple slots') from game.local_starter_dragons;
insert into game.local_skills(dragon_id,skill_id,level) select dragon_id,v,1 from game.local_starter_dragons
 cross join unnest(array['SKL_002','SKL_003','SKL_005','SKL_006','SKL_007','SKL_008']) v;
select is(pg_temp.p1('skill.learn',jsonb_build_object('dragon_id',dragon_id,'skill_id','SKL_010','scroll_id',
 game.farm_rules()->'p1'->'skills'->'SKL_010'->>'learn_scroll_id'))->>'error_code','SKILL_CAP','eight includes the innate skill') from game.local_starter_dragons;
create function pg_temp.slots(lvl int,slots int) returns boolean language plpgsql as $$
declare d uuid; ids jsonb; ok jsonb; excess jsonb;
begin
 update game.local_starter_dragons set level=lvl returning dragon_id into d;
 select jsonb_agg(skill_id order by skill_id) into ids from (select skill_id from game.local_skills where dragon_id=d order by skill_id limit slots) known;
 ok:=pg_temp.p1('skill.equip',jsonb_build_object('dragon_id',d,'skill_ids',ids));
 if slots<5 then
   excess:=pg_temp.p1('skill.equip',jsonb_build_object('dragon_id',d,'skill_ids',ids||jsonb_build_array('SKL_008')));
   if excess->>'error_code' is distinct from 'SLOT_CAP' then return false;end if;
 end if;
 return ok->>'status'='committed';
end;
$$;
select ok(pg_temp.slots(lvl,slots),'equip cap at level '||lvl) from(values(1,2),(10,3),(25,4),(40,5)) limits(lvl,slots);
-- A server-issued daily completion contributes once to the UTC week even if
-- its collector retries. Five days issue only one five-book entitlement.
do $$
declare a uuid; r jsonb:=game.farm_rules()->'p1'; day0 date:=date_trunc('week',now() at time zone 'UTC')::date;
 t jsonb;
begin
 select uid into strict a from game.accounts;
 for i in 0..4 loop
  for t in select value from jsonb_array_elements(r->'daily'->'tasks') limit 3 loop
   perform game.p1_record_task(a,'day:'||(day0+i)::text,(day0+i+1)::timestamp at time zone 'UTC',t,r);
  end loop;
 end loop;
end;
$$;
select is((select count(*) from game.local_reward_rights where source_id='WKL_05'),1::bigint,'unique fifth-day book milestone');
select is(pg_temp.p1('quest.claim',jsonb_build_object('quest_id',source_id,'period_id',period_id))->'result'->'grants'->'items'->0->>'quantity',
 '5','weekly grant matches the five-day book milestone') from game.local_reward_rights where source_id='WKL_05';
-- Occupy the six base egg slots before collecting the earned HQ2 egg.
insert into game.local_reward_eggs(uid,source_key,species_id,genome,rarity,config,stored)
 select uid,'test:'||n,'DRG_001','[]','Common',1,true from game.accounts cross join generate_series(1,6) n;
create temp table overflow_egg as select pg_temp.p1('quest.claim','{"quest_id":"QST_001","period_id":"lifetime"}')
 ->'result'->'grants'->'entitlement_ids'->>0 attachment;
select ok(attachment is not null,'full egg storage returns the pending attachment') from overflow_egg;
select is(pg_temp.p1('mail.claim',jsonb_build_object('entitlement_id',attachment))->>'error_code','FEATURE_LOCKED','mail retains egg while full') from overflow_egg;
delete from game.local_reward_eggs where source_key='test:1';
select is(pg_temp.p1('mail.claim',jsonb_build_object('entitlement_id',attachment))->>'status','committed','same earned egg moves to storage') from overflow_egg;
select is(pg_temp.p1('mail.claim',jsonb_build_object('entitlement_id',attachment))->>'error_code','ALREADY_CLAIMED','egg attachment grants once') from overflow_egg;
-- The rare +10 attempt ramps from 50% to certainty after three failures.
-- Use the trusted test fixture to quote the later HQ era independently of
-- affordability. Production callers obtain the snapshot from the account.
update game.local_gear set level=9,failures=2;
select is(game.p1_quote(uid,'gear.enhance_preview',jsonb_build_object('gear_id',id,'target_level',10),
 game.farm_rules()->'p1','{"hq_level":11}')->>'success_probability_bp','8333','pity interpolates in basis points') from game.local_gear;
update game.local_gear set failures=3;
select is(game.p1_quote(uid,'gear.enhance_preview',jsonb_build_object('gear_id',id,'target_level',10),
 game.farm_rules()->'p1','{"hq_level":11}')->>'success_probability_bp','10000','last pity attempt guaranteed') from game.local_gear;
select is((game.p1_quote(uid,'gear.enhance_preview',jsonb_build_object('gear_id',id,'target_level',10),
 game.farm_rules()->'p1','{"hq_level":11}')->'cost'->'resources'->0->>'amount')::numeric,
 4000*(game.farm_rules()->'p1'->'equipment'->'era_multiplier'->>((game.farm_rules()->'hq_levels'->'11'->>'era')::int-1))::numeric,
 'HQ era multiplier applies to level-ten base gold') from game.local_gear;
-- The synthetic slot-cap actor above never leaves this rollback-only test.
-- Restore its canonical tutorial XP before validating all deferred guards.
update game.local_starter_dragons set level=(game.farm_rules()->>'feed_level')::int,
 xp_total=(game.farm_rules()->>'feed_total_xp')::bigint;
set constraints all immediate;
select * from finish();
rollback;
