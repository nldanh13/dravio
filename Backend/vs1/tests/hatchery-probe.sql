-- Included inside early-tutorial.test.sql after TUT_011. Real upgrade, quest
-- claim and food debits. Only this rollback-only probe advances deadlines
-- and simulates a reduction of roster capacity between start and claim.
savepoint before_hatchery;
create function pg_temp.hatch(ep text,p jsonb,req uuid default gen_random_uuid()) returns jsonb language sql as $$
 select game.p1_action('17000000-0000-4000-8000-000000000001','27000000-0000-4000-8000-000000000001',1,
  req,ep,encode(sha256(convert_to(ep||p::text,'UTF8')),'hex'),1,null,p)
$$;
select is(pg_temp.step(gen_random_uuid(),'building.upgrade',(select revision from game.accounts),
 '{"building_id":"hq","target_level":2,"target_step":1}')->>'status','committed','start HQ2 for reward egg');
update game.local_build_jobs set ready_at=clock_timestamp()-interval '1 second';
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is(pg_temp.hatch('quest.claim','{"quest_id":"QST_001","period_id":"lifetime"}')->>'status','committed','earn wind egg');
select is(pg_temp.hatch('egg.hatch_preview','{"egg_id":"foreign"}')->>'error_code','NOT_OWNED','foreign egg cannot be previewed');
create temp table hatch_quote as select a.revision,e.id,
 pg_temp.hatch('egg.hatch_preview',jsonb_build_object('egg_id',e.id))->'result' as quote
 from game.local_reward_eggs e join game.accounts a using(uid);
select is((select revision from game.accounts),(select revision from hatch_quote),'preview is not a mutation');
select is((select quote->'counts' from hatch_quote),'{"owned":1,"active":1,"pending_hatch":0,"owned_cap":12,"active_cap":4}'::jsonb,'HQ2 release caps');
select is((select quote->>'duration_seconds' from hatch_quote),'1800','reward egg does not use the tutorial timer');
create temp table hatch_command as select gen_random_uuid() req,
 jsonb_build_object('egg_id',id,'slot_id',quote->'slot_ids'->0,'preview_id',quote->'preview_id') p from hatch_quote;
select is(pg_temp.hatch('egg.hatch_start',p||'{"slot_id":"nest-2"}')->>'error_code','HATCH_SLOT_FULL','no research slot') from hatch_command;
savepoint expired_hatch;
update game.local_previews set expires=clock_timestamp()-interval '1 second';
select is(pg_temp.hatch('egg.hatch_start',p)->>'error_code','PREVIEW_EXPIRED','expired preview rejected') from hatch_command;
rollback to expired_hatch;
savepoint stale_hatch;
select pg_temp.hatch('quest.claim','{"quest_id":"QST_071","period_id":"lifetime"}');
select is(pg_temp.hatch('egg.hatch_start',p)->>'error_code','PREVIEW_EXPIRED','revision-bound preview') from hatch_command;
rollback to stale_hatch;
savepoint cap_full;
update game.local_hatchery_rules set rules=jsonb_set(rules,'{caps,2,owned_cap}','1');
select is(pg_temp.hatch('egg.hatch_preview',p-'preview_id'-'slot_id')->'result'->'requirements',
 '["DRAGON_CAP_FULL"]'::jsonb,'owned cap prevents incubation') from hatch_command;
select is(pg_temp.hatch('egg.hatch_start',p)->>'error_code','DRAGON_CAP_FULL','owned cap rechecked at start') from hatch_command;
select ok((select stored from game.local_reward_eggs),'rejected start keeps egg stored');
rollback to cap_full;
create temp table earned_start as select p,req,pg_temp.hatch('egg.hatch_start',p,req) receipt from hatch_command;
select is(receipt->'result'->>'reserved_owned_slot','true','one ownership reservation') from earned_start;
select is(pg_temp.hatch('egg.hatch_start',p,req),receipt,'exact start retry without another job') from earned_start;
select is(pg_temp.hatch('egg.hatch_start',p)->>'error_code','NOT_OWNED','egg is no longer in storage') from earned_start;
select is((select delta->'eggs_removed' from game.revision_log order by revision desc limit 1),
 (select jsonb_build_array(id) from hatch_quote),'pending egg removed by delta');
select is((select game.hatch_counts(uid)->>'pending_hatch' from game.accounts),'1','one pending job');
create temp table earned_claim as select gen_random_uuid() req,jsonb_build_object('job_id',job_id) p from game.local_hatch_jobs;
select is(pg_temp.hatch('egg.hatch_claim',p)->>'error_code','NOT_READY','cannot claim early') from earned_claim;
update game.local_hatch_jobs set ready_at=ready_at-interval '31 minutes',started_at=started_at-interval '31 minutes';
select game.refresh_early_tutorial('17000000-0000-4000-8000-000000000001',1);
select is((select snapshot->'jobs'->0->>'state' from game.read_projections),'ready','reconnect journals readiness without auto-claim');
savepoint preserved_hatch;
update game.local_hatchery_rules set rules=jsonb_set(jsonb_set(rules,'{caps,2,active_cap}','1'),'{caps,2,owned_cap}','1');
select is(pg_temp.hatch('egg.hatch_claim',p,req)->'result'->>'destination','preserved','honors reservation even after cap reduction') from earned_claim;
select ok((select snapshot->>'preserved_count'='1' and snapshot->>'owned_count'='2'
 and jsonb_array_length(snapshot->'active_dragons')=1 from game.read_projections),'preserved counts only, hidden from active roster');
select is(pg_temp.hatch('dragon.feed',jsonb_build_object('dragon_id',dragon_id,'food_qty',1))->>'error_code',
 'DRAGON_PRESERVED','preserved biology frozen') from game.local_hatched_dragons;
set constraints all immediate;
rollback to preserved_hatch;
create temp table earned_dragon as select req,p,pg_temp.hatch('egg.hatch_claim',p,req) receipt from earned_claim;
select is(receipt->'result'->>'destination','active','room for a second active') from earned_dragon;
select is(pg_temp.hatch('egg.hatch_claim',p,req),receipt,'exact claim replay') from earned_dragon;
select is(pg_temp.hatch('egg.hatch_claim',p)->>'error_code','ALREADY_CLAIMED','new request cannot double claim') from earned_dragon;
select is((select delta->'jobs_removed' from game.revision_log order by revision desc limit 1),
 (select jsonb_build_array(job_id) from game.local_hatch_jobs),'claimed job removed from delta');
select is((select game.hatch_counts(uid) from game.accounts),
 '{"owned":2,"active":2,"pending_hatch":0,"owned_cap":12,"active_cap":4}'::jsonb,'exact counts after claim');
select ok((select d.genome=e.genome and d.parent_ids=e.parent_ids and d.species_id=e.species_id and d.rarity=e.rarity
 from game.local_hatched_dragons d join game.local_hatch_jobs j using(uid,job_id) join game.local_reward_eggs e on j.egg_id=e.id),
 'earned private lineage retained');
select ok((select snapshot::text not like '%genome%' and jsonb_array_length(snapshot->'active_dragons')=2
 from game.read_projections),'only public phenotype projected');
select is(game.hatched_state(d,born_at+interval '4859.999 seconds')->>'age','baby','before the juvenile boundary') from game.local_hatched_dragons d;
select is(game.hatched_state(d,born_at+interval '4860 seconds')->>'age','juvenile','species growth clock') from game.local_hatched_dragons d;
select is(game.hatched_state(d,born_at+interval '34020 seconds')->>'age','adult','adult transition') from game.local_hatched_dragons d;
select is(pg_temp.hatch('quest.claim','{"quest_id":"QST_071","period_id":"lifetime"}')->>'status','committed','claim earlier milestone');
select ok(exists(select 1 from game.local_reward_rights where source_id='QST_072' and not claimed),'hatches counted before milestone unlock');
create temp table hatch_feed as select gen_random_uuid() req,jsonb_build_object('dragon_id',dragon_id,'food_qty',100) p
 from game.local_hatched_dragons;
create temp table earned_feed as select req,p,pg_temp.hatch('dragon.feed',p,req) receipt from hatch_feed;
select is(receipt->'result'->>'xp_granted','100','feed a new hatchling') from earned_feed;
select is(pg_temp.hatch('dragon.feed',p,req),receipt,'feed receipt replay') from earned_feed;
select is((select snapshot->'active_dragons'->1->>'level' from game.read_projections),'2','newborn gained a level');
select is((select count(*) from game.local_hatched_feeds),1::bigint,'one feed event');
select is((select amount from game.balances where resource='food'),550::bigint,'one food debit');
select throws_ok($q$update game.local_hatched_feeds set xp_total=999$q$,'23514',null,'cannot rewrite XP history');
set constraints all immediate;
rollback to before_hatchery;
