// Private, disposable stack. Only earned, non-bred P1 eggs have a proven
// founder genome. Never apply these neutral biology timings to offspring.
import assert from 'node:assert/strict';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {loadCatalog,manifest} from '../../../GameData/resolve-implementation.mjs';
import {catchupRules} from './founder-catchup-migration.mjs';

export function hatcheryRules(){
 const data=id=>loadCatalog(id).data;
 const active=row=>row?.feature==='P1'&&manifest.feature_flags[row.feature]===true;
 const roster=data('progression_rules').dragon_roster_policy,storage=data('egg_storage_rules');
 assert.equal(manifest.deployment_allowed,false);
 assert.ok(active(roster));
 assert.equal(storage.roster_policy_id,roster.id);
 assert.equal(storage.base_hatch_slots,1);
 assert.equal(storage.reserve_owned_slot_on_hatch_start,true);
 assert.equal(storage.no_hatch_when_owned_cap_full,true);
 assert.equal(storage.active_cap_full_blocks_hatch,false);
 assert.equal(storage.hatch_claim_honors_reserved_slot,true);
 assert.equal(storage.hatch_destination,'active_if_free_else_preserved');
 assert.equal(roster.hatch_destination,storage.hatch_destination);
 assert.equal(roster.honor_existing_reservation_on_cap_decrease,true);
 assert.equal(roster.stored_progression,false);
 assert.equal(roster.stored_biology_clock,'frozen_at_entry_no_catchup_on_exit');
 const actions=loadCatalog('screen_actions',{role:'contract'}).data;
 for(const [action,fields] of Object.entries({preview:['egg_id'],start:['egg_id','slot_id','preview_id'],claim:['job_id']})){
  const row=actions.find(x=>x.endpoint==='egg.hatch_'+action);
  assert.ok(active(row));
  assert.deepEqual(row.request_fields,fields);
 }
 const caps={};
 for(const {id,dragon_cap} of data('hq_levels')){
  const {owned_cap}=roster.ownership_cap_by_hq.find(x=>x.hq===id);
  assert.ok(Number.isSafeInteger(owned_cap)&&Number.isSafeInteger(dragon_cap)&&owned_cap>=dragon_cap&&dragon_cap>0);
  caps[id]={active_cap:dragon_cap,owned_cap};
 }
 const nest=data('buildings').find(x=>x.id==='BLD_003');
 assert.ok(active(nest)&&nest.prebuilt&&nest.unlock_hq===1&&!nest.unlock_tech);
 const genetics=data('genetics_rules'),biology=data('biology_rules'),hatch=genetics.hatch;
 const founder=catchupRules();
 assert.equal(genetics.no_birth_failure,true);
 assert.equal(hatch.rarity_multipliers[0],1);
 assert.deepEqual(data('genome_expression_rules').founder_sampling.biology,[5,5,5]);
 const dragons=data('dragons'),skills=data('skills'),species={};
 function register(id,source,key){
  if(!id)return;
  const d=dragons.find(row=>row.id===id);
  assert.ok(active(d)&&active(skills.find(x=>x.id===d.innate_skill_id)));
  assert.equal(d.source,source);
  assert.equal(d.base_rarity,'Common');
  assert.equal(d.hatch_seconds_common,hatch.base_seconds_by_size[d.size]);
  assert.ok(d.hatch_seconds_common>0&&d.hatch_seconds_common<=hatch.max_seconds);
  assert.deepEqual(d.founder_biology,{...biology.initial,age_seconds:0});
  const ages=biology.age_duration_seconds[d.size];
  assert.equal(ages.baby,d.growth_seconds.juvenile);
  assert.equal(ages.juvenile,d.growth_seconds.adult_after_juvenile);
  const juvenile=ages.baby*9/10,adult=juvenile+ages.juvenile*9/10;
  assert.ok(Number.isSafeInteger(juvenile)&&Number.isSafeInteger(adult)&&adult<founder.local_idle_limit_seconds);
  assert.ok(!species[id]);
  species[id]={source_key:key,hatch_seconds:d.hatch_seconds_common,juvenile_seconds:juvenile,
   adult_seconds:adult,innate_skill_id:d.innate_skill_id,genome:d.genome_baseline,rarity:d.base_rarity};
 }
 for(const stage of data('pve_stages').filter(active))register(stage.first_win.egg_species_id,stage.id,'pve:first:'+stage.id);
 for(const quest of data('quests').filter(active))register(quest.reward.egg_species_id,quest.id,'lifetime:'+quest.id);
 return {caps,species,nest:nest.id};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href){
 console.log("insert into game.local_hatchery_rules(singleton,rules) values(true,'"+JSON.stringify(hatcheryRules()).replaceAll("'","''")+"'::jsonb);");
}
