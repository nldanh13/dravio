// Existing screen actions explicitly admitted on the disposable HTTP bridge.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { loadCatalog,manifest } from '../../../GameData/resolve-implementation.mjs';

export const p1Mutations=['skill.learn','skill.upgrade','skill.equip','gear.equip','gear.unequip',
  'gear.enhance','craft.commit','mail.claim','quest.claim','egg.hatch_start','egg.hatch_claim'];
export const p1Queries=['gear.enhance_preview','craft.preview','egg.hatch_preview'];
export const hatchRoutes=[...p1Queries,...p1Mutations].filter(id=>id.startsWith('egg.'));
const wire=JSON.parse(readFileSync(new URL('../../../GameData/design/p1-wire-v4.schema.json',import.meta.url),'utf8'));
const actions=loadCatalog('screen_actions',{role:'contract'}).data;
assert.equal(wire.status,'design_candidate_not_runtime');
assert.equal(wire.production_allowed,false);
export const fixtureSchemas=Object.fromEntries([...p1Mutations,...p1Queries].map(id=>{
  const schema=wire.endpoints[id];
  assert.ok(actions.some(a=>a.id===schema.ui_action_id&&a.endpoint===id));
  return [id,schema];
}));

export function fixtureRules(){
  const rows=k=>loadCatalog(k).data;
  const active=x=>manifest.feature_flags[x.feature]===true;
  const indexed=xs=>Object.fromEntries(xs.map(x=>[x.id,x]));
  const skills=rows('skill_learning_rules');
  const book=rows('item_flows').find(i=>i.sinks.some(s=>s.action==='skill.upgrade'));
  const cost=book.sinks.find(s=>s.action==='skill.upgrade').qty.match(/^(\d+)\/(\d+)\/(\d+)\/(\d+) per target level$/);
  assert.ok(cost);
  const items=rows('items').filter(active).filter(i=>!i.kind.startsWith('evolution'));
  const recipes=rows('recipes').filter(active);
  assert.deepEqual(recipes.map(r=>r.id),fixtureSchemas['craft.commit'].request.properties.payload.properties.recipe_id.enum);
  const rewards=rows('reward_tables');
  const weekly=rewards.find(r=>r.id==='WEEKLY');
  assert.equal(weekly.milestones.length,5);
  return {skills:indexed(rows('skills').filter(active)),learning:skills,book:book.id,book_cost:cost.slice(1).map(Number),
    items:indexed(items),gear:indexed(rows('equipment').filter(active)),equipment:rows('equipment_rules'),
    species:indexed(rows('dragons').filter(active).map(({id,family_id,innate_skill_id,genome_baseline,base_rarity})=>({id,family_id,innate_skill_id,genome_baseline,base_rarity}))),
    egg_storage:rows('egg_storage_rules'),
    recipes:indexed(recipes),daily:rewards.find(r=>r.id==='DAILY'),weekly,quests:indexed(rows('quests').filter(active))};
}
