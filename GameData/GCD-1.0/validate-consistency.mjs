// Run: node GameData/GCD-1.0/validate-consistency.mjs
// Static core consistency checks; no runtime or player-test evidence.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const keys=["hq_levels","hq_levels_release","building_levels","building_levels_release","release_profiles","research","builder_rules","reward_tables","gear_upgrade_paths","equipment","evolutions","lineage_rules","evolution_rules","progression_rules"];
function validate(d){
 const tests=[],test=(name,pass)=>tests.push({name,pass:!!pass});
 const tech=new Map(d.research.map(x=>[x.id,x])),gear=new Map(d.equipment.map(x=>[x.id,x])),seen=new Set(),visiting=new Set();
 function visit(id){if(!tech.has(id)||visiting.has(id))return false;if(seen.has(id))return true;visiting.add(id);for(const p of tech.get(id).prerequisites){const parent=tech.get(p.id);if(!parent||parent.era>tech.get(id).era||p.level<1||parent.levels.length<p.level||!visit(p.id))return false;}visiting.delete(id);seen.add(id);return true;}
 const rel=d.release_profiles.profiles.find(p=>p.id==="release_candidate"),exp=d.release_profiles.profiles.find(p=>p.id==="experiment_round2");
 const w=d.reward_tables.find(r=>r.id==="WEEKLY"),daily=d.reward_tables.find(r=>r.id==="DAILY"),pve=d.reward_tables.find(r=>r.id==="WEEKLY_PVE_BOOKS");
 const books=r=>(r.items||[]).filter(i=>i.id==="ITM_001").reduce((s,i)=>s+i.qty,0);
 test("unique research IDs and acyclic prerequisites",tech.size===52&&d.research.every(t=>visit(t.id)));
 test("research era counts 12/10/12/9/9",[1,2,3,4,5].map(i=>d.research.filter(t=>t.era===i).length).join(",")==="12,10,12,9,9");
 test("queue slot cap reachable",d.builder_rules.queue_base_slots+d.builder_rules.queue_slot_unlock_tech_ids.reduce((s,id)=>s+tech.get(id).effect.add,0)===5);
 test("weekly entitlement only one source of five-book milestone",!Object.hasOwn(w,"reward")&&w.claim_mode==="milestones_only"&&w.milestones.length===5&&w.milestones.reduce((s,m)=>s+books(m.reward),0)===5&&new Set(w.milestones.map(m=>m.id)).size===5);
 test("15 recurring skill books F2P budget",7*books(daily.claim_all)+w.milestones.reduce((s,m)=>s+books(m.reward),0)+books(pve.reward)===15&&pve.claim_once_per_reset);
 test("gear paths match source/output slots and feature tiers",d.gear_upgrade_paths.every(x=>gear.has(x.source_definition_id)&&x.eligible_output_ids.length>0&&x.eligible_output_ids.every(id=>gear.has(id)&&gear.get(id).slot===x.required_slot&&Number(gear.get(id).feature.slice(1))<=Number(x.feature.slice(1)))&&Number(gear.get(x.source_definition_id).feature.slice(1))<=Number(x.feature.slice(1))));
 test("all E2 preserve actual elements",d.evolutions.filter(e=>e.tier==="E2").length===60&&d.evolutions.filter(e=>e.tier==="E2").every(e=>!e.required_primary_element&&e.element_policy.preserve_primary&&e.element_policy.preserve_secondary));
 test("all E3 resolve lineage rule",d.evolutions.filter(e=>e.tier==="E3").length===60&&d.evolutions.filter(e=>e.tier==="E3").every(e=>d.lineage_rules.rules.some(r=>r.id===e.lineage_rule_id)));
 const ex=d.evolution_rules.primordial_refinement;
 test("Primordial refinement bounded",ex.required_current_rarity==="Mythic"&&ex.rarity_target==="Primordial"&&ex.max_successes_per_dragon===1&&ex.additional_stat_bonus_pct===0&&3+1+ex.attempt_cost_on_success<=d.evolution_rules.max_attempts&&d.lineage_rules.rules.some(r=>r.id===ex.lineage_rule_id));
 test("skill slot thresholds",d.progression_rules.skill_slots_by_dragon_level.map(s=>s.min_level+":"+s.slots).join(",")==="1:2,10:3,25:4,40:5");
 test("profiles explicitly separated, no deployment",rel&&exp&&Object.values(rel.experimental_directions).every(v=>!v)&&Object.values(exp.experimental_directions).every(v=>v)&&!rel.deployment_allowed&&!exp.deployment_allowed&&rel.catalog_paths.hq_levels==="hq_levels_release.json"&&exp.catalog_paths.hq_levels==="hq_levels.json");
 test("same HQ timers, unlock only, distinct costs",d.hq_levels.length===25&&d.hq_levels_release.length===25&&d.hq_levels.every((h,i)=>h.next_upgrade?.seconds===d.hq_levels_release[i].next_upgrade?.seconds&&h.max_unlock_grid===d.hq_levels_release[i].max_unlock_grid&&!Object.hasOwn(h,"grid")&&h.grid_requires_completed_expansion)&&d.hq_levels[23].next_upgrade.cost.gold>d.hq_levels_release[23].next_upgrade.cost.gold);
 test("building schedule variants, integer nonnegative costs",d.building_levels_release.length===d.building_levels.length&&d.building_levels_release.every(l=>l.steps===1)&&d.building_levels.every(l=>l.steps===(l.level===1?1:2))&&[...d.building_levels,...d.building_levels_release].every(l=>Object.values(l.cost_each_step).every(x=>Number.isInteger(x)&&x>=0)&&Number.isInteger(l.seconds_each_step)&&l.seconds_each_step>=0));
 return {passed:tests.every(t=>t.pass),tests,scope:"Core catalog consistency, no runtime execution"};
}
const r=validate(Object.fromEntries(keys.map(k=>[k,get(k)])));console.log(JSON.stringify(r,null,2));if(!r.passed)process.exitCode=1;
