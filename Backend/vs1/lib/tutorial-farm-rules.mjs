import assert from 'node:assert/strict';
import { fixtureRules } from './p1-fixture.mjs';
import { loadCatalog,manifest } from '../../../GameData/resolve-implementation.mjs';
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';
export function farmRules(){
 const data=k=>loadCatalog(k).data;
 const steps=data('tutorial_steps');
 const a=steps.find(x=>x.id==='TUT_008'),b=steps.find(x=>x.id==='TUT_009'),c=steps.find(x=>x.id==='TUT_010');
 for(const s of [a,b,c])assert.equal(manifest.feature_flags[s.feature],true);
 const building=data('buildings').find(x=>x.id===a.structured.reward.building_id);
 const level=data('building_levels').find(x=>x.building_id===building.id&&x.level===1);
 const xp=data('dragon_xp_levels').find(x=>x.level===c.structured.reward.dragon_level);
 assert.equal(manifest.deployment_allowed,false);
 assert.equal(building.id,'BLD_004');assert.equal(building.first_build_free,true);
 assert.equal(building.produces,'food');assert.equal(manifest.feature_flags[building.feature],true);
 assert.deepEqual(a.structured.cost,{});assert.deepEqual(b.structured.reward,{});
 assert.deepEqual(b.structured.transfer_from_existing_buffer,{building_id:building.id,resource:'food',qty:200});
 assert.equal(a.structured.reward.initial_buffer_food,b.structured.transfer_from_existing_buffer.qty);
 assert.equal(c.structured.cost.food,50);assert.equal(c.structured.reward.dragon_level,2);
 assert.ok(Number.isSafeInteger(level.rate_per_hour)&&level.rate_per_hour>0);
 assert.ok(Number.isSafeInteger(level.capacity)&&level.capacity>=200);
 assert.ok(Number.isSafeInteger(xp.cumulative_xp)&&xp.cumulative_xp>0);
 const footprints=Object.fromEntries(data('buildings').filter(x=>['BLD_001','BLD_002','BLD_003','BLD_004'].includes(x.id)).map(x=>[x.id,x.footprint]));
 return {def_id:building.id,initial_buffer:a.structured.reward.initial_buffer_food,first_collect:b.structured.transfer_from_existing_buffer.qty,
  feed_food:c.structured.cost.food,feed_level:c.structured.reward.dragon_level,feed_total_xp:xp.cumulative_xp,
  rate_per_hour:level.rate_per_hour,capacity:level.capacity,footprints,
  island_grid:data('island_expansions').find(x=>x.id==='EXP_001').grid,
  builder_unlock:data('builder_rules').unlock,p1:fixtureRules(),
  build_defs:Object.fromEntries(data('buildings').filter(x=>manifest.feature_flags[x.feature] && !x.unlock_tech).map(x=>[x.id,x])),
  build_levels:Object.fromEntries(data('building_levels').map(x=>[x.building_id+'_'+x.level,x])),
  hq_levels:Object.fromEntries(data('hq_levels').map(x=>[x.id,x]))};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href){
 console.log("insert into game.local_farm_rules(singleton,rules) values(true,'"+JSON.stringify(farmRules()).replaceAll("'","''")+"'::jsonb);");
}
