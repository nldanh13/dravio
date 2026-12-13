// Resolver-derived private fixture admission, not a new gameplay XP/cap policy.
import assert from 'node:assert/strict';
import {manifest,loadCatalog} from '../../../GameData/resolve-implementation.mjs';
import {catchupRules} from './founder-catchup-migration.mjs';

export function manualCareRules(){
 const founder=catchupRules(),biology=loadCatalog('biology_rules').data;
 const progression=loadCatalog('progression_rules').data;
 const dragon=loadCatalog('dragons').data.find(x=>x.id===founder.species_id);
 const expression=loadCatalog('genome_expression_rules').data;
 const action=loadCatalog('screen_actions',{role:'contract'}).data.find(x=>x.endpoint==='dragon.feed');
 const levels=loadCatalog('dragon_xp_levels').data;
 assert.equal(manifest.deployment_allowed,false);
 assert.equal(dragon.base_rarity,'Common');
 assert.deepEqual(action.request_fields,['dragon_id','food_qty']);
 assert.equal(progression.no_xp_bank_at_cap,true);
 assert.deepEqual(expression.founder_sampling.biology,[5,5,5]);
 assert.equal(expression.biology.food_efficiency.formula,'food_cost_per_hunger_point * (1.15 - 0.03*p)');
 assert.equal(expression.biology.food_efficiency.fractional_accounting,'keep fixed-point remainder; no integer rounding each point');
 assert.equal(expression.biology.growth.formula,'base_stage_seconds * (1.15 - 0.03*p)');
 // The pinned founder biological loci are neutral; this does not infer the
 // separate eight-locus potential adjustment or an individual level cap.
 assert.equal(115-3*expression.founder_sampling.biology[1],100);
 const firstUnresolvedLevel=progression.rarity_level_cap[0]+Math.min(...progression.potential_adjustment_range);
 const unsupportedAtXp=levels.find(row=>row.level===firstUnresolvedLevel)?.cumulative_xp;
 assert.ok(Number.isSafeInteger(unsupportedAtXp)&&unsupportedAtXp>levels.find(row=>row.level===5).cumulative_xp);
 assert.equal(founder.idle_loss_milli_per_hour,1000);
 const unitsPerMilli=3600000,costs=biology.food_per_hunger_point;
 for(const stage of ['baby','juvenile','adult']){
  assert.ok(Number.isSafeInteger(costs[stage])&&costs[stage]>0);
  assert.equal(1000*unitsPerMilli%costs[stage],0);
 }
 return {history_version:1,units_per_milli:unitsPerMilli,max_units:100000*unitsPerMilli,
  idle_loss_units_per_microsecond:founder.idle_loss_milli_per_hour/1000,
  food_per_hunger_point:costs,levels,
  unsupported_at_xp:unsupportedAtXp,first_unresolved_level:firstUnresolvedLevel};
}
