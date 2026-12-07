// Offline presentation/diagnostic checks, not live game, breed predictor or biology engine.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {loadCatalog,manifest} from '../resolve-implementation.mjs';
import {battle,D} from './simulate-combat-10hz-prototype.mjs';
const get=k=>loadCatalog(k).data;
const g=get('genetics_rules'),e=get('evolution_rules'),el=get('element_rules'),elements=get('elements'),bio=get('biology_rules'),skills=get('skills'),basic=get('basic_attacks'),st=get('statuses');
let checks=0;const t=(ok,name)=>{assert.ok(ok,name);checks++;};
t(g.forbidden_kinship_generations===2&&g.stat_multiplier==='0.90+0.02*p','genetics unchanged');
t(g.rarity_cap_index===4&&g.potential_mutation_extra_budget_cap===2,'ordinary breed cap and mutation allowance');
t(e.primordial_refinement.additional_stat_bonus_pct===0&&e.primordial_refinement.same_form&&e.primordial_refinement.additional_level_cap_bonus===2,'no extra power');
t(e.ordinary_success_percent===100&&e.attempt_consumed_on_success_only,'ordinary evolution');
t(Array.from({length:7},(_,n)=>Math.min(100,e.ex.base_percent+n*e.ex.pity_increment_pp)).join(',')==='40,50,60,70,80,90,100','EX progression');
t(Object.values(manifest.content_release_policy.flags).every(x=>!x),'forms locked');
// Parent group intervals from already authorized, publicly displayed values only. Never infer hidden values from rarity budget.
function ranges(publicLoci,keys){
 let lo=0,hi=0,known=0;
 for(const k of keys){const x=publicLoci[k];if(x==null)continue;const a=Number.isInteger(x)?x:x.minimum,b=Number.isInteger(x)?x:x.maximum;
 assert(Number.isInteger(a)&&Number.isInteger(b)&&a>=0&&b<=10&&a<=b);known++;lo+=a;hi+=b;}
 return {known,range:known?{minimum:lo,maximum:hi+(4-known)*10}:null};
}
const combat=g.potential_loci.slice(0,4),work=g.potential_loci.slice(4);
assert.deepEqual(ranges({hp:9,atk:{minimum:4,maximum:8}},combat),{known:2,range:{minimum:13,maximum:37}});
assert.deepEqual(ranges({build:10},combat),{known:0,range:null});
assert.deepEqual(ranges({hp:9,atk:10,def:8,speed:7},combat),{known:4,range:{minimum:34,maximum:34}});
assert.throws(()=>ranges({hp:11},combat));
t(g.star_thresholds.at(-2)===8&&g.star_thresholds.at(-1)===10,'5-star = revealed 9–10 only');
// Input is a sanitized list of server-authorized elemental attack capabilities, not raw hidden genome or guessed skill timing.
function possibleCombos(actors){
 const available=new Map();
 for(const a of actors){if(!a.eligible)continue;for(const attack of a.attacks){
  const def=skills.find(x=>x.id===attack.id&&x.feature==='P1'&&x.effect==='attack'&&x.kind==='active')??basic.find(x=>x.id===attack.id);
  if(!def?.element_component)continue;
  for(const element of attack.authorized_components){if(!elements.some(x=>x.id===element))continue;if(!available.has(element))available.set(element,new Set());available.get(element).add(a.id);}
 }}
 return el.reactions.flatMap(r=>{const source=elements.find(x=>x.status_id===r.target_status);if(!source||!available.has(source.id)||!available.has(r.element))return [];
 return [{id:r.id,source:source.id,trigger:r.element,label:'possible_not_guaranteed',proc_percent:st.find(x=>x.id===r.target_status).proc_percent}];});
}
const actor=(id,element,eligible=true,attack='ATK_001')=>({id,eligible,attacks:[{id:attack,authorized_components:[element]}]});
assert.deepEqual(possibleCombos([actor('w','water'),actor('i','ice')]).map(x=>x.id),['REA_002']);
assert.deepEqual(possibleCombos([actor('w','water'),actor('i','ice',false)]),[]);
assert.deepEqual(possibleCombos([actor('w','water',true,'SKL_004'),actor('i','ice')]),[]);
assert.deepEqual(possibleCombos([actor('w','water'),actor('l','lightning')]).map(x=>x.id),['REA_001']);
assert.deepEqual(possibleCombos([actor('f','fire'),actor('w','wind')]).map(x=>x.id),['REA_003']);
t(el.neutral_damage_fraction===.6&&el.element_damage_fraction===.4&&el.resist_cap_pct===60&&el.penetration_cap_pct===20,'element caps');
// Instrumentation must not change results; these are offline actor slots, not runtime dragon IDs. Fractional prototype amounts are not wire integers.
let trials=0;
for(const stage of D.pve_stages)for(const profile of ['balanced','attack_only','support_only']){
 const old=battle(D,stage,profile,11,{collectReplay:false}),next=battle(D,stage,profile,11,{collectReplay:false,collectContribution:true});
 const {prototype_contributions:rows,...rest}=next;assert.deepEqual(rest,old,'instrumentation changes outcome');
 assert.equal(rows.length,stage.recommended_team_size);assert.equal(new Set(rows.map(x=>x.position)).size,rows.length);
 for(const row of rows){for(const k of ['damage_dealt','damage_taken','healing_done','shield_absorbed'])assert(Number.isFinite(row[k])&&row[k]>=0);assert.equal(row.reactions_triggered,null);}
 for(const [k,aggregate] of [['damage_dealt','player_damage'],['damage_taken','enemy_damage'],['healing_done','player_heal'],['shield_absorbed','player_shield_absorbed']])assert(Math.abs(rows.reduce((a,x)=>a+x[k],0)-next[aggregate])<1e-6,k+' reconciliation');
 trials++;
}
const wire=JSON.parse(readFileSync(new URL('../design/p1-wire-v4.schema.json',import.meta.url)));
const result=wire.endpoints['battle.resolve'].response.oneOf;
t(result[0].properties.result.required.includes('contributions'),'committed report candidate');
t(result[0].properties.result.properties.contributions.oneOf[0].properties.rows.maxItems===5,'report bound');
t(result.slice(1).every(x=>!Object.hasOwn(x.properties,'contributions')&&!Object.hasOwn(x.properties,'result')),'no pending/rejected report');
t(!wire.production_allowed,'wire blocked');
// Single-timestamp bulk-feed reference: integer millipoints, adult neutral species food cost 3.
// Only illustrates eligible active herd and food reserve. No actual automatic scheduler, production, XP caps, age changes or biology simulation.
function feedAll(rows,food,reserved,protectedFood,maximum,target=75000){
 const reserve=Math.ceil(protectedFood*bio.auto_feed.reserve_protected_food_fraction);
 let available=Math.max(0,Math.min(maximum,food-reserved-reserve)),used=0;
 const priority=x=>x.hunger<10000?0:x.hunger<25000?1:x.working?2:4;
 const order=rows.filter(x=>x.active&&!x.locked).sort((a,b)=>priority(a)-priority(b)||a.id.localeCompare(b.id));
 for(const row of order){
  const cost=bio.food_per_hunger_point.adult;
  const qty=Math.min(available,Math.floor(Math.max(0,target-row.hunger)*cost/1000));
  // Preserve exact fractional satiety in the reference using rational numerator (food units * 1000 / cost).
  row.hunger+=qty*1000/cost;available-=qty;used+=qty;
 }
 return {used,remaining:food-used,reserve};
}
const examples=[];
for(const herd of [20,40])for(const visits of [2,3,4]){
 const hours=24/visits;
 // Explicit worst-case continuous activity bracket, not actual rotation. Idle loss bracket is separate.
 const rows=Array.from({length:herd},(_,i)=>({id:String(i).padStart(3,'0'),active:true,locked:false,working:i%2===0,hunger:Math.max(0,75000-hours*1000*(i%2===0?bio.hunger_loss_per_hour.large:bio.hunger_loss_per_hour.idle))}));
 const preserved={id:'p',active:false,locked:false,working:false,hunger:1000},locked={id:'l',active:true,locked:true,working:false,hunger:1000};rows[rows.length-1]=locked;rows.push(preserved);
 t(rows.filter(x=>x.active).length===herd,'active cap fixture');
 const before=structuredClone(rows);const full=feedAll(rows,100000,1000,1000,100000);
 t(full.remaining>=1200&&full.used===100000-full.remaining,'reserve ledger');
 t(rows.every(x=>!x.active||x.locked||x.hunger<=75000),'no overfeed');
 t(preserved.hunger===1000&&locked.hunger===1000,'preserved/locked skip');
 const limited=feedAll(before,1300,1000,1000,9999);
 t(limited.used<=100&&limited.remaining>=1200,'scarce food guard');
 examples.push({herd,visits,hours,food_per_visit:full.used,bulk_manual_taps:1,individual_manual_taps_upper:herd,scarce_food_consumed:limited.used});
}
t(bio.hunger_loss_per_hour.idle===1&&bio.hunger_bands[0].min===25&&bio.auto_rotation_min_energy===60&&bio.energy_stop_below===20,'care balance unchanged');
t(manifest.feature_flags.P3===false&&!manifest.business_social_policy.cross_uid_interaction_through_p2,'solo lock');
console.log(JSON.stringify({status:'offline_design_checks',checks,trials,examples,limits:'Care bracket uses neutral adults, half continuous large activity and half idle, no auto scheduler/production/genetics/XP. Not player telemetry. Prototype reactions unavailable, full engine and device playtest required.'}));
