import assert from 'node:assert/strict';
import { loadCatalog,manifest } from '../../../GameData/resolve-implementation.mjs';
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';
export function founderRules(){
 const d=loadCatalog('dragons').data.find(x=>x.id==='DRG_001');
 const step=loadCatalog('tutorial_steps').data.find(x=>x.id==='TUT_006');
 const biology=loadCatalog('biology_rules').data;
 const skill=loadCatalog('skills').data.find(x=>x.id===d.innate_skill_id);
 assert.equal(manifest.deployment_allowed,false);
 assert.equal(manifest.feature_flags[d.feature],true);
 assert.equal(manifest.feature_flags[skill.feature],true);
 assert.deepEqual(step.structured.reward,{dragon_species_id:d.id,qty:1});
 assert.equal(step.structured.target_seconds,d.first_tutorial_hatch_seconds);
 assert.equal(d.founder_biology.age_seconds,0);
 assert.equal(d.founder_biology.hunger,biology.initial.hunger);
 assert.equal(d.founder_biology.energy,biology.initial.energy);
 assert.equal(d.founder_biology.health,biology.initial.health);
 assert.equal(d.founder_genome_loci.length,d.genome_baseline.length);
 assert.equal(d.first_tutorial_hatch_seconds,7); // existing pinned SQL timer must agree
 assert.equal(d.base_rarity,'Common');
 assert.equal(d.size,'small');
 assert.equal(biology.hunger_loss_per_hour.idle,1);
 // Only the short idle pre-farm interval is supported. No stage boundary,
 // health threshold, auto-feed or growth modifier may be crossed.
 const limit=900;
 assert.ok(limit<d.growth_seconds.juvenile*(1-biology.growth.speedup_max_fraction));
 assert.ok(d.founder_biology.hunger-limit/3600*biology.hunger_loss_per_hour.idle>75);
 return {species_id:d.id,rarity:d.base_rarity,primary_element:d.primary_element,primary_affinity:d.founder_primary_affinity,
  secondary_elements:d.founder_secondary_elements,genome_loci:d.founder_genome_loci,genome_baseline:d.genome_baseline,
  innate_skill_id:d.innate_skill_id,initial_satiety_milli:d.founder_biology.hunger*1000,
  initial_energy_milli:d.founder_biology.energy*1000,initial_health_milli:d.founder_biology.health*1000,
  idle_loss_milli_per_hour:biology.hunger_loss_per_hour.idle*1000,local_idle_limit_seconds:limit};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href){
 // Local-only SQL seed. No user-controlled values; JSON literal escaped.
 console.log("insert into game.local_founder_rules(singleton,rules) values(true,'"+JSON.stringify(founderRules()).replaceAll("'","''")+"'::jsonb);");
}
