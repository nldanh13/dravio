// Local-only SQL migration. Fresh runner and an explicitly chosen existing
// disposable fixture use the same reviewed source, never a hosted project.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {resolve} from 'node:path';
import {manifest,loadCatalog} from '../../../GameData/resolve-implementation.mjs';
import {founderRules} from './founder-rules.mjs';

export function catchupRules(){
 const legacy=founderRules(),b=loadCatalog('biology_rules').data;
 const d=loadCatalog('dragons').data.find(x=>x.id===legacy.species_id);
 assert.equal(manifest.deployment_allowed,false);
 assert.equal(b.death,false);
 const age=b.age_duration_seconds[d.size];
 assert.equal(age.baby,d.growth_seconds.juvenile);
 assert.equal(age.juvenile,d.growth_seconds.adult_after_juvenile);
 assert.equal(b.growth.well_fed_fraction,0.1);
 assert.equal(b.growth.stage_transition_requires_server_tick,true);
 // D06 Detail 5.1: uninterrupted >=75 gives 10% reduction. A birth-based
 // horizon is conservative even after the one full feed; no auto-feed,
 // health loss, or sleep/work threshold can be crossed in this interval.
 const wellFed=75*1000;
 assert.ok(b.health.recover_min_hunger*1000<=wellFed);
 assert.ok(b.auto_feed.trigger_hunger_below*1000<wellFed);
 assert.ok(b.energy_delta_per_hour.rest>0);
 const bound=(legacy.initial_satiety_milli-wellFed)*3600/legacy.idle_loss_milli_per_hour;
 const baby=age.baby*9/10,juvenile=age.juvenile*9/10;
 assert.ok(Number.isSafeInteger(bound)&&Number.isSafeInteger(baby)&&Number.isSafeInteger(juvenile));
 assert.ok(bound>baby+juvenile);
 // TUT010 consumes the fixed catalog food. Even at adult cost it restores
 // the entire supported deficit? The actual fixture's existing full feed
 // is a special tutorial reward; require baby/juvenile cost when reachable
 // under the unchanged 2h enrollment policy.
 const feed=loadCatalog('tutorial_steps').data.find(x=>x.id==='TUT_010');
 assert.equal(feed.structured.cost.food,50);
 return {...legacy,local_idle_limit_seconds:bound,well_fed_baby_seconds:baby,well_fed_juvenile_seconds:juvenile};
}
const literal=v=>"'"+JSON.stringify(v).replaceAll("'","''")+"'::jsonb";
export function migration(){
 const old=literal(founderRules()),next=literal(catchupRules());
 const fragment=readFileSync(fileURLToPath(new URL('../schema/013_founder_catchup.sql',import.meta.url)),'utf8');
 return `begin;
-- Require exact legacy fixture config and schema before any modification.
do $$ begin
 if current_database()<>'postgres' or
   (select rules from game.local_founder_rules where singleton) is distinct from ${old}
   or to_regclass('game.local_starter_dragons') is null then
   raise exception 'Not the expected disposable VS1 fixture; no changes applied';
 end if;
 if exists(select 1 from game.local_starter_dragons where extract(epoch from evaluated_at-born_at)>900) then
   raise exception 'Existing founder history exceeds old checkpoint bound; no changes applied';
 end if;
end $$;
${fragment}
update game.local_founder_rules set rules=${next} where singleton;
commit;
`;
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href) process.stdout.write(migration());
