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
create function pg_temp.collect_all(req uuid,expected bigint,payload jsonb default '{}') returns jsonb language sql as $$
 select game.run_local_collect_all('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',
  1,req,'building.collect_all',encode(sha256(convert_to('building.collect_all:'||expected::text||payload::text,'UTF8')),'hex'),
  1,expected,payload);
$$;
select ok(not has_function_privilege('authenticated','game.run_local_collect_all(uuid,uuid,bigint,uuid,text,text,bigint,bigint,jsonb)','EXECUTE'),
 'bulk harvest is never a public RPC');
select throws_ok($q$select pg_temp.collect_all(gen_random_uuid(),null)$q$,'22023',null,'bulk requires a revision');
select throws_ok($q$select pg_temp.collect_all(gen_random_uuid(),1,'{"building_id":"hq"}')$q$,
 '22023',null,'bulk cannot select targets');
savepoint before_tutorial_bulk;
select is(pg_temp.collect_all(gen_random_uuid(),(select revision from game.accounts))->>'error_code',
 'FEATURE_LOCKED','the bulk route cannot replace TUT_009');
select is((select buffer_amount from game.local_tutorial_farms),200::bigint,'bulk leaves tutorial food in place');
select is((select completed from game.local_tutorial)::integer,8,'bulk cannot advance the tutorial');
rollback to before_tutorial_bulk;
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
select ok(not exists(select 1 from game.read_projections p, lateral jsonb_array_elements(p.snapshot->'quests') q
 where q->>'period_id'='lifetime'),'no lifetime goals before tutorial completion');
select is(pg_temp.step('37000000-0000-4000-8000-000000000028','tutorial.complete',(select revision from game.accounts),'{}')->'result'->>'tutorial_done','true','tutorial completion');
select is((select completed::integer from game.local_tutorial),11,'all eleven steps');
create function pg_temp.milestone(id text) returns jsonb language sql stable as $$
 select (select q from game.read_projections p, lateral jsonb_array_elements(p.snapshot->'quests') q
   where q->>'quest_id'=$1 and q->>'period_id'='lifetime')
$$;
select is(pg_temp.milestone('QST_051'),'{"quest_id":"QST_051","period_id":"lifetime","progress":50,"claimable":false,"claimed":false}'::jsonb,
 'first feed is halfway to the lifetime milestone without a grant');
select is(pg_temp.milestone('QST_061')->>'progress','1','the completed tutorial farm counts once');
select is(pg_temp.milestone('QST_031')->>'progress','0','opening wood is not collected wood');
select is(pg_temp.milestone('QST_001')->>'progress','1','HQ reads the actual level');
select is(pg_temp.milestone('QST_021')->>'claimable','true','earned row wins over partial progress');
select ok(pg_temp.milestone('QST_022') is null,'no future threshold until previous reward claimed');
select is(game.p1_quests('17000000-0000-4000-8000-000000000099',now()),'[]'::jsonb,'no goals for another UID');
select ok(not exists(select 1 from game.local_reward_rights where source_id='QST_051'),'partial progress never creates a right');
select is((select count(*)::integer from game.reward_claims where claim_key like 'tutorial:%'),11,'one claim each');
select is((select sum(delta) from game.ledger_entries where resource='food'),650::numeric,'food ledger reconciles');
-- Ordinary manual care uses only the completed tutorial wallet. Keep this
-- branch isolated so the construction/inventory unit cases below retain their
-- original inputs. Every deferred care guard is flushed before rollback.
set constraints all immediate;
set constraints all deferred;
-- Exercise the ordinary starter, a second farm and a mill. Supply two
-- rollback-only due jobs to isolate the payout from HQ and price admission.
savepoint before_bulk;
insert into game.local_build_jobs(uid,job_id,building_id,def_id,x,y,rotation,target_level,ready_at,cost)
 select a.uid,gen_random_uuid(),b.id,b.def,b.x,-15,0,1,date_trunc('milliseconds',clock_timestamp())-interval '125 seconds','{}'
 from game.accounts a cross join (values ('second-farm','BLD_004',-15),('mill','BLD_005',8)) b(id,def,x);
-- A single pickup uses the last published read even if jobs or fresh
-- production mature before arrival. No rejected request settles those jobs.
savepoint single_arrival;
create temp table arrival as select revision,gen_random_uuid() req from game.accounts;
select is(pg_temp.step('37000000-0000-4000-8000-000000000024','building.collect',
 (select (receipt->>'revision')::bigint-1 from harvest_receipt),jsonb_build_object('building_id',building_id)),
 (select receipt from harvest_receipt),'first tutorial pickup replays unchanged after completion') from game.local_tutorial_farms;
select throws_ok($q$select pg_temp.step(gen_random_uuid(),'building.collect',revision,'{"building_id":"mill","amount":999}') from arrival$q$,
 '22023','Invalid collection payload','arrival cannot specify a client reward');
select is(pg_temp.step(gen_random_uuid(),'building.collect',revision,'{"building_id":"foreign"}')->>'error_code',
 'NOT_OWNED','unowned pickup rejected') from arrival;
select is(pg_temp.step(gen_random_uuid(),'building.collect',revision,'{"building_id":"hq"}')->>'error_code',
 'NOT_PRODUCER','HQ pickup rejected') from arrival;
select throws_ok($q$select pg_temp.step(gen_random_uuid(),'building.collect',revision-1,'{"building_id":"mill"}') from arrival$q$,
 'P0001','VERSION_MISMATCH','a genuinely stale single pickup is still refused');
select is((select count(*) from game.local_build_jobs),2::bigint,'rejections and old receipt did not settle due jobs');
create temp table mill_pickup as select pg_temp.step(req,'building.collect',revision,'{"building_id":"mill"}') receipt from arrival;
select is((select revision from game.accounts),(select revision+1 from arrival),'due jobs and single pickup publish once');
select is((select receipt->'result' from mill_pickup),
 (select jsonb_build_object('entries',jsonb_build_array(jsonb_build_object('building_id','mill','resource_id','wood','collected',produced)),
  'wallet_delta',jsonb_build_array(jsonb_build_object('resource_id','wood','amount',produced))) from game.local_producers where building_id='mill'),
 'only the selected mill pays out its elapsed production');
select is((select amount-1000 from game.balances where resource='wood'),
 (select produced from game.local_producers where building_id='mill'),'mill credit matches the balance');
select is((pg_temp.milestone('QST_031')->>'progress')::bigint,
 (select produced from game.local_producers where building_id='mill'),'pickup advances the wood quest on its own checkpoint');
select ok((select jsonb_array_length(snapshot->'jobs')=0 from game.read_projections)
 and (select count(*)=2 from game.read_projections p,lateral jsonb_array_elements(p.snapshot->'buildings') b
  where (b->>'building_id'='mill' and (b->>'buffer_amount')::bigint=0)
     or (b->>'building_id'='second-farm' and (b->>'buffer_amount')::bigint>0)),
 'same checkpoint removes finished jobs and preserves the other producer');
update game.local_producers set origin_at=origin_at-interval '3 minutes';
update game.local_tutorial_farms set created_at=created_at-interval '3 minutes';
select is(pg_temp.step(req,'building.collect',revision,'{"building_id":"mill"}'),(select receipt from mill_pickup),
 'retry after another production interval returns the original receipt') from arrival;
select is((select buffer from game.local_producers where building_id='mill'),0::bigint,'replay leaves the mill clock untouched');
select is((select count(*) from game.ledger_entries l join arrival a on l.request_id=a.req),1::bigint,'exact replay pays once');
create temp table starter_pickup as select pg_temp.step(gen_random_uuid(),'building.collect',a.revision+1,
 jsonb_build_object('building_id',f.building_id)) receipt from arrival a cross join game.local_tutorial_farms f;
select is((select (receipt->>'revision')::bigint from starter_pickup),(select revision+2 from arrival),
 'starter and simultaneous mill refill share one new revision');
select is((select amount-650 from game.balances where resource='food'),
 (select produced_total from game.local_tutorial_farms),'starter pays only its own food');
select ok((select buffer_amount=0 from game.local_tutorial_farms) and (select buffer>0 from game.local_producers where building_id='mill'),
 'starter pickup leaves refilled mill intact');
update game.local_producers set origin_at=date_trunc('milliseconds',clock_timestamp()),produced=0,buffer=0 where building_id='mill';
create temp table empty_pickup as select pg_temp.step(gen_random_uuid(),'building.collect',revision,'{"building_id":"mill"}') receipt from game.accounts;
select is(receipt->'result','{"entries":[],"wallet_delta":[]}'::jsonb,'empty mill cannot collect another building') from empty_pickup;
select is(receipt->'ledger_ids','[]'::jsonb,'empty mill produces no ledger credit') from empty_pickup;
set constraints all immediate;
rollback to single_arrival;
-- One delta must advance the original farm even when settling other producers
-- would already force a journal entry. Then test bulk settlement independently.
savepoint simultaneous_read;
create temp table prior_read as select a.revision,f.buffer_amount from game.accounts a join game.local_tutorial_farms f using(uid);
update game.local_tutorial_farms set created_at=created_at-interval '3 minutes';
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select revision from game.accounts),(select revision+1 from prior_read),'one production refresh publishes one revision');
select ok((select buffer_amount from game.local_tutorial_farms)>=(select buffer_amount+9 from prior_read),
 'starter farm settles on the same read as newly completed producers');
select is((select count(*) from game.read_projections p,lateral jsonb_array_elements(p.snapshot->'buildings') b
 where (b->>'buffer_amount')::bigint>0),3::bigint,'all three sources are visible after one refresh');
rollback to simultaneous_read;
create temp table bulk_before as select revision,gen_random_uuid() req,gen_random_uuid() stale_req from game.accounts;
create temp table bulk_stale as select pg_temp.collect_all(stale_req,revision-1) receipt from bulk_before;
select is((select receipt->>'error_code' from bulk_stale),'VERSION_MISMATCH','older unadmitted bulk request is sealed rejected');
select is((select count(*) from game.local_build_jobs),2::bigint,'stale request did not settle jobs');
create temp table bulk as select pg_temp.collect_all(req,revision) receipt from bulk_before;
select is((select receipt->>'status' from bulk),'committed','all current producers harvested in one command');
select is((select revision from game.accounts),(select revision+1 from bulk_before),'due jobs and all credits share one revision');
select is((select count(*) from game.local_build_jobs),0::bigint,'both production jobs completed');
select is((select jsonb_array_length(receipt->'ledger_ids') from bulk),3,'one ledger line per positive source');
select is((select receipt->'result'->'entries' from bulk),
 (select jsonb_agg(jsonb_build_object('building_id',l.ref_id,'resource_id',l.resource,'collected',l.delta)
    order by l.ref_id collate "C") from game.ledger_entries l join bulk_before b on l.request_id=b.req
    where l.ref_type='building_collect' and l.delta>0),'entries reconcile to sorted individual ledger sources');
select is((select receipt->'result'->'wallet_delta' from bulk),
 (select jsonb_build_array(jsonb_build_object('resource_id','food','amount',sum(amount) filter(where resource='food')-650),
  jsonb_build_object('resource_id','wood','amount',sum(amount) filter(where resource='wood')-1000)) from game.balances),
 'two farms group into one food delta and the mill adds wood');
select is((select amount-650 from game.balances where resource='food'),
 (select f.produced_total+p.produced from game.local_tutorial_farms f join game.local_producers p using(uid)
   where p.building_id='second-farm'),'both farms pay exact production once');
select is((select (pg_temp.milestone('QST_031')->>'progress')::bigint),
 (select amount-1000 from game.balances where resource='wood'),'wood milestone counts the collected amount');
select ok(not exists(select from game.local_reward_rights where source_id='DLY_01'),
 'tutorial and one bulk action do not earn the three-collections reward');
select ok(not exists(select from game.read_projections p, lateral jsonb_array_elements(p.snapshot->'buildings') b
 where (b->>'buffer_amount')::bigint<>0),'checkpoint shows cleared buffers');
select is(pg_temp.collect_all(stale_req,revision-1),(select receipt from bulk_stale),
 'retry keeps earlier stale rejection even after a successful command') from bulk_before;
select is(pg_temp.collect_all(req,revision),(select receipt from bulk),'retry returns original bulk receipt') from bulk_before;
select throws_ok($q$select pg_temp.collect_all(req,revision+1) from bulk_before$q$,
 'P0001','REQUEST_CONFLICT','same bulk request id with changed revision conflicts');
select is((select count(*) from game.ledger_entries l join bulk_before b on l.request_id=b.req),3::bigint,
 'exact replay has no second payment');
-- The mill still owns the fractional part of its first 125 s. At its
-- next boundary it earns exactly one whole unit, not a reset clock.
select game.settle_producer(uid,building_id,origin_at+((produced+1)*interval '36 seconds'),game.farm_rules())
 from game.local_producers where building_id='mill';
select is((select buffer from game.local_producers where building_id='mill'),1::bigint,'bulk keeps the fractional production clock');
set constraints all immediate;
rollback to before_bulk;
select is((select amount from game.balances where resource='food'),650::bigint,'bulk rollback restores balances');
savepoint empty_bulk;
update game.local_tutorial_farms set buffer_amount=0,produced_total=0,
 created_at=date_trunc('milliseconds',statement_timestamp()),evaluated_at=date_trunc('milliseconds',statement_timestamp());
create temp table empty_bulk_receipt as select pg_temp.collect_all(gen_random_uuid(),(select revision from game.accounts)) receipt;
select is((select receipt->'result' from empty_bulk_receipt),'{"entries":[],"wallet_delta":[]}'::jsonb,'empty harvest has no credit');
select is((select receipt->'ledger_ids' from empty_bulk_receipt),'[]'::jsonb,'empty harvest has no ledger writes');
set constraints all immediate;
rollback to empty_bulk;
savepoint before_manual_care;
create function pg_temp.care(req uuid,qty bigint,expected bigint default null,dragon text default null)
returns jsonb language plpgsql as $$
declare p jsonb;
begin
 p:=jsonb_build_object('dragon_id',coalesce(dragon,(select dragon_id::text from game.local_starter_dragons)),'food_qty',qty);
 return game.run_local_manual_feed('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,
  req,'dragon.feed',encode(sha256(convert_to('dragon.feed'||coalesce(expected::text,'none')||p::text,'UTF8')),'hex'),1,expected,p);
end;
$$;
-- Let the first farm upgrade finish while away. Feed before the next read.
-- Only the disposable clocks move. Both jobs use the normal command and wallet.
savepoint feed_after_upgrade;
select is(pg_temp.step(gen_random_uuid(),'building.upgrade',(select revision from game.accounts),
 '{"building_id":"hq","target_level":2,"target_step":1}')->>'status','committed','start HQ upgrade for farm test');
update game.local_build_jobs set ready_at=clock_timestamp()-interval '1 second';
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is(pg_temp.step(gen_random_uuid(),'building.upgrade',(select revision from game.accounts),
 jsonb_build_object('building_id',building_id,'target_level',2,'target_step',1))->>'status','committed',
 'start first upgrade of the tutorial farm') from game.local_tutorial_farms;
update game.local_tutorial_farms set created_at=created_at-interval '270 seconds',evaluated_at=evaluated_at-interval '270 seconds';
update game.local_build_jobs set ready_at=ready_at-interval '270 seconds';
create temp table farm_due as select j.job_id,j.ready_at,a.revision,gen_random_uuid() req
 from game.local_build_jobs j join game.accounts a using(uid);
select is(pg_temp.care(gen_random_uuid(),1,null,'foreign')->>'error_code','NOT_OWNED','invalid feed rejected before settlement');
select is((select count(*) from game.local_build_jobs),1::bigint,'rejected feed leaves due job untouched');
-- The old starter row remains as tutorial identity after an upgrade.
-- At the same deadline only the transferred producer can be credited.
savepoint single_after_upgrade;
create temp table upgraded_single as select pg_temp.step(j.req,'building.collect',j.revision,
 jsonb_build_object('building_id',f.building_id)) receipt from farm_due j cross join game.local_tutorial_farms f;
select is((select jsonb_array_length(receipt->'ledger_ids') from upgraded_single),1,'first upgrade pays a single ledger credit');
select is((select amount-650 from game.balances where resource='food'),(
 select f.buffer_amount-f.produced_total+
  floor(extract(epoch from j.ready_at-f.created_at)*(game.farm_rules()->>'rate_per_hour')::int/3600)::bigint+p.produced
 from game.local_tutorial_farms f cross join farm_due j join game.local_producers p on p.origin_at=j.ready_at),
 'single pickup uses both production rates across the upgrade boundary');
select ok((select level=2 and buffer=0 from game.local_producers),'upgraded clock is authoritative after pickup');
set constraints all immediate;
rollback to single_after_upgrade;
savepoint bulk_after_upgrade;
create temp table upgraded_bulk as select pg_temp.collect_all(req,revision) receipt from farm_due;
select is((select jsonb_array_length(receipt->'result'->'entries') from upgraded_bulk),1,
 'an upgraded starter is harvested through one source');
select is((select amount-650 from game.balances where resource='food'),(
 select f.buffer_amount-f.produced_total+
  floor(extract(epoch from j.ready_at-f.created_at)*(game.farm_rules()->>'rate_per_hour')::int/3600)::bigint+p.produced
 from game.local_tutorial_farms f cross join farm_due j join game.local_producers p on p.origin_at=j.ready_at),
 'upgraded bulk credits the old buffer plus settled segments at the correct levels');
select is((select buffer from game.local_producers),0::bigint,'upgraded producer drained');
set constraints all immediate;
rollback to bulk_after_upgrade;
create temp table feed_after_job as select pg_temp.care(req,1,revision) receipt from farm_due;
select is((select receipt->>'status' from feed_after_job),'committed','feed resolves pending farm upgrade before idle');
select is(pg_temp.care(req,1,revision),(select receipt from feed_after_job),'retry returns original feed receipt') from farm_due;
select is((select revision from game.accounts),(select revision+1 from farm_due),'job completion and feed share one revision');
select is((select count(*) from game.local_build_events join farm_due using(job_id)),1::bigint,'farm completes exactly once');
select is((select amount from game.balances where resource='food'),649::bigint,'feed replay debits food only once');
select is((select origin_at from game.local_producers where level=2),(select ready_at from farm_due),
 'new production clock starts at the upgrade deadline');
select is((select buffer from game.local_producers),(
 select f.buffer_amount-f.produced_total+
  floor(extract(epoch from j.ready_at-f.created_at)*(game.farm_rules()->>'rate_per_hour')::int/3600)::bigint+
  floor(extract(epoch from m.fed_at-j.ready_at)*(game.farm_rules()->'build_levels'->'BLD_004_2'->>'rate_per_hour')::int/3600)::bigint
 from game.local_tutorial_farms f cross join farm_due j join game.local_manual_feeds m on m.request_id=j.req),
 'old uncollected food survives and each level accrues only over its own interval');
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select jsonb_array_length(snapshot->'jobs') from game.read_projections),0,'refresh after feed has no stale job');
select is(pg_temp.step(gen_random_uuid(),'building.collect',(select revision from game.accounts),
 jsonb_build_object('building_id',building_id))->>'status','committed','upgraded farm can be harvested') from game.local_tutorial_farms;
select is((select buffer from game.local_producers),0::bigint,'harvest drains upgraded farm');
set constraints all immediate;
rollback to feed_after_upgrade;
create function pg_temp.care_assets() returns jsonb language sql as $$
 select jsonb_build_object('revision',(select revision from game.accounts),
  'dragon',(select to_jsonb(d) from game.local_starter_dragons d),
  'food',(select amount from game.balances where resource='food'),
  'ledger',(select count(*) from game.ledger_entries),'feeds',(select count(*) from game.local_manual_feeds))
$$;
-- Actual-handler fixed-point cases at two controlled biological ages. These
-- rollback-only clocks do not claim an elapsed real-time adult play session.
-- PL/pgSQL variables retain the observations after each subtransaction rolls
-- back; no synthetic birth/feed clock or request escapes the function.
create function pg_temp.stage_care_paths(stage text) returns jsonb language plpgsql as $$
declare r jsonb:=game.local_care_rules();d game.local_starter_dragons%rowtype;outcomes jsonb:='[]';
 now_at timestamptz;born timestamptz;fed timestamptz;checkpoint jsonb;receipt jsonb;future jsonb;
 count_feeds int;quantity bigint;start_food bigint;actual_age text;
begin
 if stage not in ('juvenile','adult') then raise exception 'Test stage unsupported';end if;
 for variant in 1..3 loop
  begin
   set constraints all deferred;
   now_at:=date_trunc('milliseconds',clock_timestamp());
   born:=now_at-case when stage='juvenile' then interval '4 hours' else interval '12 hours' end;
   fed:=now_at-interval '2 hours';
   update game.local_tutorial set hatch_end_at=born;
   update game.local_starter_dragons set born_at=born,fed_at=fed,evaluated_at=fed,satiety_milli=100000,
    juvenile_at=game.local_founder_transition(born,fed,'juvenile'),adult_at=game.local_founder_transition(born,fed,'adult');
   select amount into start_food from game.balances where resource='food';
   perform game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
   count_feeds:=case when variant=1 then (r->'food_per_hunger_point'->>stage)::int else 1 end;
   quantity:=case when variant=1 then 1 when variant=2 then (r->'food_per_hunger_point'->>stage)::bigint else 100 end;
   for i in 1..count_feeds loop
    receipt:=pg_temp.care(gen_random_uuid(),quantity);
    if receipt->>'status' is distinct from 'committed' then raise exception 'Stage feed was not committed';end if;
   end loop;
   select * into strict d from game.local_starter_dragons;
   checkpoint:=game.local_manual_care_state(d.uid,d.evaluated_at);
   future:=game.local_manual_care_state(d.uid,d.evaluated_at+interval '1 hour');
   actual_age:=case when d.adult_at is not null then 'adult' when d.juvenile_at is not null then 'juvenile' else 'baby' end;
   outcomes:=outcomes||jsonb_build_array(jsonb_build_object('age',actual_age,'feeds',(select count(*) from game.local_manual_feeds),
    'food',start_food-(select amount from game.balances where resource='food'),'xp',d.xp_total-(game.farm_rules()->>'feed_total_xp')::bigint,
    'normalized_units',(checkpoint->>'hunger_units')::bigint+(extract(epoch from d.evaluated_at-fed)*1000000)::bigint,
    'units',(checkpoint->>'hunger_units')::bigint,'one_hour_units',(future->>'hunger_units')::bigint));
   set constraints all immediate;
   raise exception 'Rollback completed stage probe' using errcode='PZ001';
  exception when sqlstate 'PZ001' then null;
  end;
 end loop;
 return outcomes;
end;
$$;
create temp table care_stages as select stage,pg_temp.stage_care_paths(stage) paths from (values('juvenile'),('adult')) s(stage);
select is(paths->0->>'age',stage,'manual feed uses actual controlled '||stage||' age') from care_stages;
select is(paths->0->'normalized_units',paths->1->'normalized_units','split one-food feeds equal the grouped quantity for '||stage) from care_stages;
select is((paths->0->>'feeds')::int,(game.local_care_rules()->'food_per_hunger_point'->>stage)::int,'split path records each real request for '||stage) from care_stages;
select is(paths->0->'xp',paths->1->'xp','split/grouped XP agrees for '||stage) from care_stages;
select is(paths->0->'food',paths->1->'food','split/grouped debit agrees for '||stage) from care_stages;
select is((paths->2->>'units')::bigint,(game.local_care_rules()->>'max_units')::bigint,'overfeeding clamps hunger for '||stage) from care_stages;
select is((paths->2->>'one_hour_units')::bigint,99000*(game.local_care_rules()->>'units_per_milli')::bigint,'overfill creates no hunger bank for '||stage) from care_stages;
select is(paths->2->>'xp','100','overfill still grants all selected manual XP for '||stage) from care_stages;
select is((select count(*) from game.local_manual_feeds),0::bigint,'stage math probes leave no durable feed history');
select is((select amount from game.balances where resource='food'),650::bigint,'stage math probes restore the original earned food');
create temp table care_start as select revision,(select fed_at from game.local_starter_dragons) tutorial_fed_at from game.accounts;
create temp table care_first as select pg_temp.care('37000000-0000-4000-8000-000000000101',50,(select revision from care_start)) receipt;
select is(receipt->>'status','committed','ordinary feed admitted after eleven tutorial steps') from care_first;
select is(receipt->'result'->>'xp_granted','50','manual food grants one XP each, not tutorial bonus') from care_first;
select is(receipt->'result'->>'consumed_food','50','manual feed consumes exact selected quantity') from care_first;
select is(pg_temp.milestone('QST_051')->>'claimable','true','manual care replaces the same partial row with a real earned right');
select ok(exists(select 1 from game.revision_log l, lateral jsonb_array_elements(l.delta->'quests_upsert') q
 where l.revision=(select revision from game.accounts) and q=pg_temp.milestone('QST_051')),'delta agrees with snapshot after feeding');
select is((select xp_total from game.local_starter_dragons),150::bigint,'tutorial XP100 plus manual XP50');
select is((select fed_at from game.local_starter_dragons),(select tutorial_fed_at from care_start),'manual journal does not rewrite tutorial feed time');
select is((select sum(-delta) from game.ledger_entries where ref_type in ('tutorial_feed','dragon_feed')),100::numeric,'existing feed_food progress includes manual debit');
select ok(exists(select 1 from game.local_reward_rights r join lateral jsonb_array_elements(game.farm_rules()->'p1'->'daily'->'tasks') t on r.source_id=t->>'id'
 where t->>'trigger'='feed_food' and (t->>'threshold')::int=100),'earned daily feed milestone is issued');
select is(pg_temp.care('37000000-0000-4000-8000-000000000101',50,(select revision from care_start)),receipt,'same manual request returns exact original receipt') from care_first;
select is((select count(*) from game.local_manual_feeds),1::bigint,'replay adds no manual history');
select throws_ok($q$select pg_temp.care('37000000-0000-4000-8000-000000000101',51,(select revision from care_start))$q$,'P0001','REQUEST_CONFLICT','same ID different food conflicts');
create temp table care_second as select pg_temp.care('37000000-0000-4000-8000-000000000102',
 (select (v->>'cumulative_xp')::bigint-150 from jsonb_array_elements(game.local_care_rules()->'levels') v where v->>'level'='3')) receipt;
select is(receipt->>'status','committed','full or nearly full founder can be fed for XP') from care_second;
select is((select level from game.local_starter_dragons),3,'actual manual feed reaches resolver level three');
select is((select xp_total from game.local_starter_dragons),(select (v->>'cumulative_xp')::bigint from jsonb_array_elements(game.local_care_rules()->'levels') v where v->>'level'='3'),'cumulative XP uses pinned level table');
select is((select array_agg(ordinal order by ordinal) from game.local_manual_feeds),array[1,2]::bigint[],'multiple manual events have contiguous order');
select is((select count(*) from game.ledger_entries where ref_type='dragon_feed'),2::bigint,'each committed event has one debit');
select is(pg_temp.step('37000000-0000-4000-8000-000000000027','tutorial.feed',(select (receipt->>'revision')::bigint-1 from feed_receipt),jsonb_build_object('dragon_id',dragon_id)),(select receipt from feed_receipt),'original tutorial receipt remains level two after manual level three') from game.local_starter_dragons;
set constraints all immediate;
set constraints all deferred;
create temp table care_utc as select game.local_manual_care_state(uid,evaluated_at) state from game.local_starter_dragons;
set local timezone='Asia/Ho_Chi_Minh';
select is(game.local_manual_care_state(uid,evaluated_at),(select state from care_utc),'journal anchor and reconstruction are independent of session timezone') from game.local_starter_dragons;
set local timezone='UTC';
create temp table care_before_denials as select pg_temp.care_assets() state;
select is(pg_temp.care('37000000-0000-4000-8000-000000000103',1,null,'foreign')->>'error_code','NOT_OWNED','foreign founder cannot spend food');
select is(pg_temp.care('37000000-0000-4000-8000-000000000104',1000)->>'error_code','INSUFFICIENT_FOOD','food beyond current wallet is rejected');
select is(pg_temp.care('37000000-0000-4000-8000-000000000105',
 (game.local_care_rules()->>'unsupported_at_xp')::bigint-(select xp_total from game.local_starter_dragons))->>'error_code',
 'FEATURE_LOCKED','unresolved individual cap range blocks before debit');
select is(pg_temp.care('37000000-0000-4000-8000-000000000112',9007199254740991)->>'error_code',
 'FEATURE_LOCKED','maximum safe wire quantity rejects before bigint debit or XP overflow');
select is(pg_temp.care_assets(),state,'known denials do not alter revision, checkpoints, ledger or journal') from care_before_denials;
savepoint care_reserved;
-- Existing private battle reservation shape is a deny signal only; this test
-- does not implement a battle endpoint or unlock an activity.
create table game.local_battle_reservations(uid uuid,dragon_id uuid);
insert into game.local_battle_reservations select uid,dragon_id from game.local_starter_dragons;
select is(pg_temp.care('37000000-0000-4000-8000-000000000109',1)->>'error_code','DRAGON_BUSY','reserved founder cannot be fed');
select is(pg_temp.care_assets(),state,'busy rejection does not alter assets') from care_before_denials;
rollback to care_reserved;
savepoint care_held_food;
select game.admit_sync('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,
 '37000000-0000-4000-8000-000000000110','building.create',repeat('e',64),1,null,1,true);
select game.wallet_hold('17000000-0000-4000-8000-000000000001','37000000-0000-4000-8000-000000000110',
 '47000000-0000-4000-8000-000000000110','57000000-0000-4000-8000-000000000110','food',amount) from game.balances where resource='food';
select game.local_farm_journal('17000000-0000-4000-8000-000000000001',1,date_trunc('milliseconds',clock_timestamp()));
select game.finish_sync('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,
 '37000000-0000-4000-8000-000000000110','committed','{}',null,null);
select is(pg_temp.care('37000000-0000-4000-8000-000000000111',1)->>'error_code','INSUFFICIENT_FOOD','manual feed never spends held food');
set constraints all immediate;
set constraints all deferred;
rollback to care_held_food;
savepoint care_expired;
update game.local_tutorial set fixture_region_until=clock_timestamp()-interval '1 second';
select is(pg_temp.care('37000000-0000-4000-8000-000000000101',50,(select revision from care_start)),receipt,'exact committed receipt wins even after fixture enrollment expiry') from care_first;
select is(pg_temp.care('37000000-0000-4000-8000-000000000106',1)->>'status','blocked','expiry still blocks a new manual request');
rollback to care_expired;
-- A sealed request that never reached admission must terminate as stale after
-- a real read catch-up, while keeping its original ID/hash and selected amount.
create temp table care_unsent as select revision from game.accounts;
select pg_sleep(3.7);
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select ok((select revision>(select revision from care_unsent) from game.accounts),'read catch-up advances revision after a missed command');
create temp table care_stale as select pg_temp.care('37000000-0000-4000-8000-000000000107',1,(select revision from care_unsent)) receipt;
select is(receipt->>'error_code','VERSION_MISMATCH','strictly stale unsent manual feed has durable terminal rejection') from care_stale;
select is(pg_temp.care('37000000-0000-4000-8000-000000000107',1,(select revision from care_unsent)),receipt,'stale sealed retry returns exact rejection') from care_stale;
select is((select count(*) from game.ledger_entries where request_id='37000000-0000-4000-8000-000000000107'),0::bigint,'stale manual request never debits');
select is(pg_temp.care('37000000-0000-4000-8000-000000000108',1,(select revision from game.accounts))->>'status','committed','new command works after sealed stale rejection');
set constraints all immediate;
set constraints all deferred;
-- These defective private writes each run inside throws_ok's rolled-back
-- subtransaction; neither terminal immutability nor a domain guard is disabled.
create function pg_temp.bad_care(kind text) returns void language plpgsql as $$
declare d game.local_starter_dragons%rowtype;s jsonb;r jsonb:=game.local_care_rules();req uuid:=gen_random_uuid();after_units bigint;
begin
 select * into strict d from game.local_starter_dragons;
 if kind='direct_xp' then
  update game.local_starter_dragons set xp_total=xp_total+1;
 else
  s:=game.local_manual_care_state(d.uid,d.evaluated_at);
  after_units:=least((r->>'max_units')::bigint,(s->>'hunger_units')::bigint+1000*(r->>'units_per_milli')::bigint);
  perform game.admit_sync(d.uid,'27000000-0000-4000-8000-000000000001',1,req,'dragon.feed',repeat('c',64),1,null,1,true);
  if kind<>'missing_ledger' then perform game.wallet_post(d.uid,req,'food',-1,'dragon_feed',d.dragon_id::text);end if;
  insert into game.local_manual_feeds values(d.uid,req,d.dragon_id,1,(s->>'ordinal')::bigint+case when kind='gap' then 2 else 1 end,
   d.evaluated_at,case when kind='anchor' then repeat('d',64) else s->>'anchor_hash' end,repeat('c',64),1,d.xp_total,
   (s->>'hunger_units')::bigint,after_units+case when kind='remainder' then 1 else 0 end);
  update game.local_starter_dragons set xp_total=xp_total+1,satiety_milli=ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::int;
  perform game.local_farm_journal(d.uid,1,d.evaluated_at);
  if kind='missing_result' then
   update game.request_registry set state='committed',terminal_at=clock_timestamp(),receipt=jsonb_build_object('status','committed','request_id',req)
    where uid=d.uid and request_id=req;
  else
   perform game.finish_sync(d.uid,'27000000-0000-4000-8000-000000000001',1,req,'committed',jsonb_build_object('dragon_id',d.dragon_id,
    'consumed_food',1,'xp_granted',1,'satiety_before_milli',(s->>'satiety_milli')::int,
    'satiety_after_milli',ceil(after_units::numeric/(r->>'units_per_milli')::bigint)::int),null,null);
  end if;
 end if;
 set constraints all immediate;
end;
$$;
create temp table care_before_bad as select pg_temp.care_assets() state,(select count(*) from game.request_registry) requests;
select throws_ok($q$select pg_temp.bad_care('missing_result')$q$,'23514','Manual care request provenance mismatch','missing receipt result fails closed rather than SQL NULL');
select throws_ok('select pg_temp.bad_care('||quote_literal(kind)||')','23514',null,'care journal rejects '||kind)
 from unnest(array['direct_xp','missing_ledger','gap','anchor','remainder']) kind;
select throws_ok($q$update game.local_manual_feeds set food_qty=food_qty+1$q$,'23514','Asset history is append-only','manual history cannot be rewritten');
select throws_ok($q$delete from game.local_manual_feeds$q$,'23514','Asset history is append-only','manual history cannot be deleted');
select is(pg_temp.care_assets(),state,'failed private history writes leave no asset effects') from care_before_bad;
select is((select count(*) from game.request_registry),requests,'failed history writes leave no pending or terminal request') from care_before_bad;
-- Future evaluation here is a mathematical test only, rolled back below.
-- Microsecond partitions keep the private remainder; displayed milli-hunger
-- never becomes the source of a later settlement.
create temp table care_math as select uid,evaluated_at,game.local_manual_care_state(uid,evaluated_at+interval '7.200001 seconds') direct from game.local_starter_dragons;
select game.settle_local_founder_idle(uid,evaluated_at+interval '0.000001 seconds') from care_math;
select game.settle_local_founder_idle(uid,evaluated_at+interval '3.6 seconds') from care_math;
select game.settle_local_founder_idle(uid,evaluated_at+interval '7.200001 seconds') from care_math;
select is(game.local_manual_care_state(uid,evaluated_at+interval '7.200001 seconds'),direct,'partitioned catch-up equals one exact evaluation') from care_math;
select is((select satiety_milli from game.local_starter_dragons),99998,'microsecond remainder is preserved across visible rounding');
set constraints all immediate;
set constraints all deferred;
rollback to before_manual_care;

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
savepoint quest_progress_claim;
select is(pg_temp.p1('quest.claim','{"quest_id":"QST_051","period_id":"lifetime"}')->>'error_code','NOT_READY',
 'a published partial milestone is never a claim right');
select is(pg_temp.p1('quest.claim','{"quest_id":"QST_021","period_id":"lifetime"}')->>'status','committed',
 'claim only through the existing action');
select is(pg_temp.milestone('QST_021')->>'claimed','true','history still includes claimed milestones');
select is(pg_temp.milestone('QST_022')->>'claimable','true','prior harvest counts after unlocking the next milestone');
rollback to quest_progress_claim;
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
-- Rollback-only synthetic slot-boundary actor. CHECK remains installed; these
-- direct level samples are not progression evidence and are restored below
-- before the deferred XP/history guards run.
set constraints all immediate;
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
select ok(pg_temp.slots(lvl,slots),'equip cap at level '||lvl) from(values(2,2),(10,3),(25,4),(40,5)) limits(lvl,slots);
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
