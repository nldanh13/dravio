// Pure local-review candidate checks for NEW battle requests only.
// Never call before exact-retry lookup under future transaction A lock.
const integer=(n,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(n)&&n>=min&&n<=max;
const require=(ok,label)=>{if(!ok)throw new TypeError('Invalid trusted PvE fixture: '+label);};
const unique=(rows,key)=>new Set(rows.map(key)).size===rows.length;
const id=s=>typeof s==='string'&&s.length>0&&s.length<=128;
const ages={baby:0,juvenile:1,adult:2};
const priorities=new Set(['nearest','lowest_hp','strongest','protect_ally']);
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
const deny=error_code=>Object.freeze({status:'ineligible',error_code});
export function compilePveRules(manifest,loadCatalog,wireStages){
 require(manifest.profile==='release_candidate'&&manifest.production_ready===false&&manifest.deployment_allowed===false,'local profile');
 require(manifest.battle_transaction_policy.contract==='BATTLE_TX_V1'&&manifest.battle_transaction_policy.runtime_deployed===false,'policy');
 const battle=loadCatalog('mutation_contract',{role:'contract'}).data.battle_transaction_contract;
 const combat=loadCatalog('combat_rules').data;
 const stages=loadCatalog('pve_stages').data,enemies=loadCatalog('enemies').data,skills=loadCatalog('skills').data,dragons=loadCatalog('dragons').data;
 const phase=battle.phases.find(x=>x.id==='simulate');
 require(battle.id==='BATTLE_TX_V1'&&phase.transaction===false&&phase.db_io===false&&phase.db_connection_held===false,'phase');
 require(combat.tick_hz===phase.tick_hz&&combat.max_seconds*combat.tick_hz===phase.max_ticks&&combat.max_replay_bytes===phase.max_replay_bytes,'limits');
 require(combat.damage_formula==='max(1,round(ATK*coef*100/(100+DEF)))'&&combat.allow_manual_commands===false,'formula');
 require(integer(combat.max_team_size,1)&&integer(combat.max_skill_equipped)&&integer(combat.max_shield_hp_percent,0,100),'bounds');
 require(Array.isArray(wireStages)&&wireStages.length>0&&unique(wireStages,x=>x),'wire scope');
 for(const rows of [stages,enemies,skills,dragons])require(Array.isArray(rows)&&unique(rows,x=>x.id),'catalog identity');
 const available=stages.filter(s=>wireStages.includes(s.id)&&manifest.feature_flags[s.feature]===true);
 require(available.length===wireStages.length,'stage coverage');
 for(const s of available){
   const u=s.unlock_requirements;
   require(u.tutorial_done===true&&integer(u.min_hq,1)&&Object.hasOwn(ages,u.min_age)&&integer(u.min_health,0,100)&&integer(u.min_eligible_dragons,1,combat.max_team_size),'stage gate');
   require(s.win_condition==='all_enemies_defeated'&&s.timeout_seconds===combat.max_seconds&&s.on_defeat.permanent_loss===false&&s.on_defeat.reward===false,'outcome');
   require(s.repeat_reward_cap_scope==='account_all_pve_stages'&&integer(s.repeat_reward_cap_account_per_day),'reward window');
   require(s.enemy_lineup.length>0&&s.enemy_lineup.length<=combat.max_team_size&&unique(s.enemy_lineup,x=>x.position),'enemy slots');
   for(const e of s.enemy_lineup)require(enemies.some(x=>x.id===e.enemy_id)&&integer(e.level,1)&&integer(e.position,0,combat.max_team_size-1),'enemy reference');
 }
 return freeze(structuredClone({contract:battle.id,combat,limits:battle.limits,stages:available,
  skills:skills.filter(x=>manifest.feature_flags[x.feature]===true).map(x=>x.id),
  species:dragons.filter(x=>manifest.feature_flags[x.feature]===true).map(x=>x.id),
  enemies:enemies.filter(e=>available.some(s=>s.enemy_lineup.some(x=>x.enemy_id===e.id)))}));
}
// request passed typed raw decoder; account is server-side settled fixture.
// No auth, registry, stats, gear, seed, reservation, simulation or grants.
export function preflightNewPve(rules,a,r){
 require(a&&id(a.uid)&&integer(a.config_version,1)&&integer(a.revision)&&integer(a.hq_level,1)&&integer(a.session_epoch,1),'account identity');
 require(typeof a.policy_allowed==='boolean'&&typeof a.tutorial_done==='boolean'&&typeof a.battle_active==='boolean','gates');
 require(Array.isArray(a.won_stages)&&Array.isArray(a.dragons)&&unique(a.dragons,d=>d.dragon_id),'roster');
 if(r.session_epoch!==a.session_epoch)return deny('SESSION_REPLACED');
 if(r.config_version!==a.config_version||(Object.hasOwn(r,'expected_revision')&&r.expected_revision!==a.revision))return deny('VERSION_MISMATCH');
 if(!a.policy_allowed)return deny('FEATURE_LOCKED');
 if(a.battle_active)return deny('BATTLE_BUSY');
 const p=r.payload,s=rules.stages.find(x=>x.id===p.stage_id);
 if(!s)return deny('FEATURE_LOCKED');
 const u=s.unlock_requirements;
 if(!a.tutorial_done||a.hq_level<u.min_hq||(u.previous_stage_id!==null&&!a.won_stages.includes(u.previous_stage_id)))return deny('STAGE_LOCKED');
 if(p.lineup.length<u.min_eligible_dragons||p.lineup.length>rules.combat.max_team_size||!unique(p.lineup,x=>x.dragon_id)||
   !unique(p.lineup,x=>x.position)||p.lineup.some(x=>!id(x.dragon_id)||!integer(x.position,0,rules.combat.max_team_size-1)))return deny('LINEUP_INVALID');
 if(p.tactics.length!==p.lineup.length||!unique(p.tactics,x=>x.dragon_id)||p.tactics.some(x=>!p.lineup.some(y=>y.dragon_id===x.dragon_id)))return deny('TACTICS_INVALID');
 const selected=[];
 for(const slot of [...p.lineup].sort((x,y)=>x.position-y.position)){
   const d=a.dragons.find(x=>x.dragon_id===slot.dragon_id);
   if(!d||d.owner_uid!==a.uid)return deny('NOT_OWNED');
   require(typeof d.active==='boolean'&&Object.hasOwn(ages,d.age)&&integer(d.health_milli,0,100000)&&id(d.activity),'dragon state');
   if(!d.active||d.activity!=='idle'||ages[d.age]<ages[u.min_age]||d.health_milli<u.min_health*1000)return deny('DRAGON_INELIGIBLE');
   if(!rules.species.includes(d.species_id))return deny('FEATURE_LOCKED');
   require(Array.isArray(d.equipped_skill_ids)&&d.equipped_skill_ids.length<=rules.combat.max_skill_equipped&&unique(d.equipped_skill_ids,x=>x)&&d.equipped_skill_ids.every(x=>rules.skills.includes(x)),'equipped skills');
   const t=p.tactics.find(x=>x.dragon_id===d.dragon_id);
   if(!priorities.has(t.target_priority)||!Array.isArray(t.skill_order)||t.skill_order.length>rules.combat.max_skill_equipped||
      !unique(t.skill_order,x=>x)||t.skill_order.some(x=>!d.equipped_skill_ids.includes(x)))return deny('TACTICS_INVALID');
   selected.push({dragon_id:d.dragon_id,species_id:d.species_id,position:slot.position,age:d.age,health_milli:d.health_milli,
     equipped_skill_ids:[...d.equipped_skill_ids],target_priority:t.target_priority,skill_order:[...t.skill_order]});
 }
 // Not admitted: future transaction A still needs recheck, stats, snapshot, seed.
 return freeze({status:'eligible_for_snapshot',stage_id:s.id,config_version:a.config_version,checked_revision:a.revision,selection:selected});
}
