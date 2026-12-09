// Local-review components, NOT a final BattleInput or a public read model.
// D05/D07 base formula before allocated points, equipment, age, tech, status.
// No DB, RNG, mutation, admission, or engine invocation. Never accept a client
// snapshot as a trusted source of these values.
const keys=['hp','atk','def','speed'];
const rarities=['Common','Uncommon','Rare','Epic','Legendary','Mythic','Primordial'];
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid combat stat fixture: '+label);};
const unique=(a,key)=>new Set(a.map(key)).size===a.length;
const freeze=x=>{if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;};
const exactKeys=(o,ks)=>o&&typeof o==='object'&&Object.keys(o).length===ks.length&&ks.every(k=>Object.hasOwn(o,k));
// Accept the pinned catalog's decimal literals with exactly two decimal places
// or fewer; no runtime floating point multiplication in the combat formula.
function pct(v){
 const s=String(v);need(/^\d+(\.\d{1,2})?$/.test(s),'catalog decimal');
 const [a,b='']=s.split('.');const n=Number(a+b.padEnd(2,'0'));need(int(n),'catalog percent');return n;
}
function safeMilli(n,d){
 const rounded=(2n*n+d)/(2n*d);
 need(rounded>=0n&&rounded<=BigInt(Number.MAX_SAFE_INTEGER),'milli overflow');
 return Number(rounded);
}
export function compileStatComponents(manifest,loadCatalog,wireStages){
 need(manifest.profile==='release_candidate'&&manifest.production_ready===false&&manifest.deployment_allowed===false,'profile');
 const p=loadCatalog('progression_rules').data,g=loadCatalog('genetics_rules').data,b=loadCatalog('biology_rules').data;
 const levels=loadCatalog('dragon_xp_levels').data,dragons=loadCatalog('dragons').data,enemies=loadCatalog('enemies').data,stages=loadCatalog('pve_stages').data;
 need(p.dragon_stat_per_level===0.04&&g.stat_multiplier==='0.90+0.02*p'&&g.locus_min===0&&g.locus_max===10,'formula');
 need(Array.isArray(g.potential_loci)&&g.potential_loci.join(',')==='hp,atk,def,speed,build,production,cargo,gather','locus order');
 need(p.rarity_multiplier.length===rarities.length&&p.rarity_level_cap.length===rarities.length&&g.potential_budgets.length===rarities.length,'rarities');
 need(levels.length===64&&levels.every((x,i)=>x.level===i+1&&pct(x.stat_level_multiplier)===100+4*i),'level curve');
 need(b.age_activity.baby.combat===0&&b.age_activity.juvenile.combat===0.75&&b.age_activity.adult.combat===1,'age factor');
 for(const rows of [dragons,enemies,stages])need(Array.isArray(rows)&&unique(rows,x=>x.id),'unique catalogs');
 const species=dragons.filter(d=>d.feature==='P1'&&manifest.feature_flags[d.feature]===true).map(d=>{
  need(exactKeys(d.base_stats,keys)&&exactKeys(d.role_template_stats,keys)&&exactKeys(d.species_stat_delta,keys)&&keys.every(k=>int(d.base_stats[k],1)&&int(d.role_template_stats[k],1)&&Number.isSafeInteger(d.species_stat_delta[k])&&d.base_stats[k]===d.role_template_stats[k]+d.species_stat_delta[k]),'species base+delta');
  return {species_id:d.id,base_stats:{...d.base_stats},basic_attack_id:d.basic_attack_id,primary_element:d.primary_element};
 });
 need(Array.isArray(wireStages)&&wireStages.length>0&&unique(wireStages,x=>x),'stage list');
 const encounters=stages.filter(s=>wireStages.includes(s.id)&&s.feature==='P1'&&manifest.feature_flags[s.feature]===true).map(s=>{
  const field=s.battlefield;
  need(int(field.width_tiles,1)&&int(field.height_tiles,1)&&field.obstacles.length===0,'supported field');
  function positions(a){need(Array.isArray(a)&&a.length===5&&unique(a,x=>x.join(','))&&a.every(x=>Array.isArray(x)&&x.length===2&&int(x[0],0,field.width_tiles-1)&&int(x[1],0,field.height_tiles-1)),'spawn');return a.map(x=>[x[0]*1000,x[1]*1000]);}
  const player=positions(field.player_positions),enemy=positions(field.enemy_positions);
  need(unique([...player,...enemy],x=>x.join(',')),'distinct spawns');
  need(s.enemy_lineup.length>=1&&s.enemy_lineup.length<=5&&unique(s.enemy_lineup,x=>x.position),'enemy lineup');
  return {stage_id:s.id,width_milli:field.width_tiles*1000,height_milli:field.height_tiles*1000,player_positions:player,enemy_positions:enemy,
   enemies:s.enemy_lineup.map(slot=>{
    const e=enemies.find(x=>x.id===slot.enemy_id);
    need(e&&exactKeys(e.base_stats,keys)&&keys.every(k=>int(e.base_stats[k],1))&&int(slot.level,1,64)&&int(slot.position,0,4)&&e.level_scaling_per_level===0.04,'enemy base');
    return {enemy_id:e.id,position:slot.position,level:slot.level,base_stats:{...e.base_stats},primary_element:e.primary_element,
      skill_ids:[...e.skill_ids],target_priority:e.ai_target};
   })};
 });
 need(encounters.length===wireStages.length,'wire stage coverage');
 return freeze({species,encounters,rarity_pct:p.rarity_multiplier.map(pct),rarity_caps:[...p.rarity_level_cap],
  potential_budgets:[...g.potential_budgets],age_combat_milli:{baby:0,juvenile:750,adult:1000},loci:[...g.potential_loci],
  slots:p.skill_slots_by_dragon_level.map(x=>({...x}))});
}
// The base component is useful even when the full combat assembly is blocked.
// Scope: un-evolved non-mutated rarity Common..Legendary, no claims about
// individual level cap adjustment or validity of actual persisted genome.
export function dragonBaseStats(r,d){
 const species=r.species.find(s=>s.species_id===d.species_id),ri=rarities.indexOf(d.rarity);
 need(species&&ri>=0&&ri<=4,'supported species/rarity');
 need(int(d.level,1,r.rarity_caps[ri])&&d.evolutions===0&&d.potential_mutation_extra===0,'unsupported progression');
 need(exactKeys(d.potential,r.loci)&&r.loci.every(k=>int(d.potential[k],0,10))&&
  r.loci.reduce((sum,k)=>sum+d.potential[k],0)<=r.potential_budgets[ri],'potential budget');
 // base * level% * rarity% * gene% / 100^3; output milli.
 const stats={};
 for(const k of keys)stats[k]=safeMilli(BigInt(species.base_stats[k])*BigInt(100+4*(d.level-1))*BigInt(r.rarity_pct[ri])*BigInt(90+2*d.potential[k])*1000n,1000000n);
 return freeze(stats);
}
// Enemy base component uses the encounter's pinned level. Affinity resistance,
// crit, actual skills/levels, status and all derived stats remain unresolved.
export function enemyComponents(r,stageId){
 const s=r.encounters.find(x=>x.stage_id===stageId);need(s,'stage');
 return freeze({stage_id:s.stage_id,width_milli:s.width_milli,height_milli:s.height_milli,
  enemies:s.enemies.map(e=>({enemy_id:e.enemy_id,position:e.position,level:e.level,
   spawn_milli:[...s.enemy_positions[e.position]],primary_element:e.primary_element,target_priority:e.target_priority,
   catalog_skill_ids:[...e.skill_ids],base_stats_milli:Object.fromEntries(keys.map(k=>[k,safeMilli(BigInt(e.base_stats[k])*BigInt(100+4*(e.level-1))*1000n,100n)]))}))});
}
// Deliberately does not create a final snapshot. Takes trusted already-settled
// account state and the preflight selection, checks ownership/identity/revision,
// then returns immutable components and explicit remaining assembly blockers.
export function buildStatComponents(r,account,selection){
 need(account&&selection?.status==='eligible_for_snapshot'&&selection.config_version===account.config_version&&selection.checked_revision===account.revision,'stale selection');
 need(Array.isArray(account.dragons)&&unique(account.dragons,x=>x.dragon_id)&&Array.isArray(selection.selection)&&
  selection.selection.length>=1&&selection.selection.length<=5&&unique(selection.selection,x=>x.dragon_id)&&unique(selection.selection,x=>x.position),'team');
 const encounter=r.encounters.find(x=>x.stage_id===selection.stage_id);need(encounter,'stage');
 const team=selection.selection.map(s=>{
  const d=account.dragons.find(x=>x.dragon_id===s.dragon_id),species=r.species.find(x=>x.species_id===s.species_id);
  need(d&&species&&d.owner_uid===account.uid&&d.species_id===s.species_id&&d.active===true&&d.activity==='idle'&&d.age===s.age&&
   ['juvenile','adult'].includes(d.age)&&d.health_milli===s.health_milli&&int(d.health_milli,40000,100000)&&int(s.position,0,4),'settled selection');
  need(Array.isArray(d.equipped_skill_ids)&&Array.isArray(s.equipped_skill_ids)&&d.equipped_skill_ids.length===s.equipped_skill_ids.length&&
   d.equipped_skill_ids.every((x,i)=>x===s.equipped_skill_ids[i]),'equipment changed');
  const slots=r.slots.filter(x=>x.min_level<=d.level).at(-1);need(slots&&d.equipped_skill_ids.length<=slots.slots,'level slot limit');
  return {dragon_id:d.dragon_id,species_id:d.species_id,position:s.position,level:d.level,rarity:d.rarity,age:d.age,
   spawn_milli:[...encounter.player_positions[s.position]],base_stats_milli:dragonBaseStats(r,d),
   age_combat_factor_milli:r.age_combat_milli[d.age],health_milli:d.health_milli,
   basic_attack_id:species.basic_attack_id,equipped_skill_ids:[...d.equipped_skill_ids]};
 }).sort((a,b)=>a.position-b.position);
 return freeze({status:'components_only',stage_id:selection.stage_id,config_version:account.config_version,checked_revision:account.revision,
  team,encounter:enemyComponents(r,selection.stage_id),
  blocked_on:['authoritative_gear_allocations_and_tech','age_health_application_order','skill_levels_and_element_mastery','crit_and_enemy_resistance','canonical_snapshot_and_seed','approved_engine']});
}
