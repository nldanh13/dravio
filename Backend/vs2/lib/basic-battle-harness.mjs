// Local integration harness only. NOT BattleInput, battle.resolve, approved
// engine, replay or reward evidence. PVE_001 synthetic neutral-only duel:
// basic default excludes actual elemental attacks, enemy passive, skills,
// age/gear/statuses/crit and admission. Explicit skill fixture adds only
// SKL_004 and SKL_002 without changing the default diagnostic.
// Explicit elemental fixture additionally uses pinned primary elements.
// Reuses merged movement, targeting, health and base damage primitives.
import { stepStraightMovement } from './straight-movement.mjs';
import { chooseOpponent,chooseAlly,chebyshevMilli } from './target-selection.mjs';
import { initialHealth,advanceHealth,absorbResolvedDamage,applyHealthSkill } from './health-effects.mjs';
import { baseDamage,durationTicks } from './combat-math.mjs';
import { initialCastClock,stepCastClock } from './cast-clock.mjs';
import { elementalDamageComponents } from './element-damage.mjs';
import { seedPrivateRng,planPrivateHitRolls,planPrivateStatusRoll } from './seeded-rolls.mjs';
import { initialStatuses,expireStatuses,applyStatus,checkCcInterval,statusTerms } from './status-components.mjs';
const int=(x,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(x)&&x>=min&&x<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid basic duel fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
function milli(x){
 const s=String(x);need(/^\d+(\.\d{1,3})?$/.test(s),'catalog decimal');
 const [a,b='']=s.split('.');const v=Number(a+b.padEnd(3,'0'));need(int(v,0,1000000),'catalog magnitude');return v;
}
export function compileBasicDuelRules(m,load,movement,target,health){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,s=load('pve_stages').data.find(x=>x.id==='PVE_001');
 const enemies=load('enemies').data,dragons=load('dragons').data,attacks=load('basic_attacks').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.timeout==='loss_if_objective_incomplete','limits');
 need(s&&s.feature==='P1'&&m.feature_flags.P1===true&&s.win_condition==='all_enemies_defeated'&&s.timeout_seconds===180&&s.enemy_lineup.length===1&&s.boss_phase_config.length===0,'stage');
 const slot=s.enemy_lineup[0],e=enemies.find(x=>x.id===slot.enemy_id),d=dragons.find(x=>x.id==='DRG_001');
 need(e&&e.id==='ENM_001'&&slot.level===1&&slot.position===0&&e.ai_target==='nearest'&&e.boss===false,'enemy');
 need(d&&d.feature==='P1'&&d.basic_attack_id==='ATK_001','founder');
 const a=attacks.find(x=>x.id===d.basic_attack_id);
 need(a&&a.max_targets===1&&a.element_component===true,'basic catalog');
 const field=movement.fields.find(x=>x.stage_id===s.id);
 need(field&&movement.max_ticks===1800&&health.max_ticks===1800&&target.enemy_priorities[e.id]==='nearest','module alignment');
 function timing(b){
  const wind=durationTicks(milli(b.windup_seconds),10),commit=durationTicks(milli(b.commit_seconds),10),
   recovery=durationTicks(milli(b.recovery_seconds),10),interval=durationTicks(milli(b.interval_seconds),10);
  need(wind>0&&commit>0&&interval===wind+commit+recovery,'timing');
  return {range_milli:milli(b.range_tiles),coefficient_milli:milli(b.damage_coefficient),windup_ticks:wind,interval_ticks:interval};
 }
 function stats(row){return Object.fromEntries(['hp','atk','def','speed'].map(k=>{need(int(row.base_stats[k],1,100000),'base stats');return [k+'_milli',row.base_stats[k]*1000];}));}
 return freeze({max_ticks:1800,field,player:{stats:stats(d),attack:timing(a)},enemy:{stats:stats(e),attack:timing(e.basic_attack)},movement,target,health});
}
// Explicit skill fixture: no learned/equipped state is inferred for actual
// users or enemies. Enemy skill level is not pinned; tests choose it.
export function compileSkillDuelRules(m,load,basic,clock){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const d=load('dragons').data.find(x=>x.id==='DRG_001'),e=load('enemies').data.find(x=>x.id==='ENM_001');
 const skills=load('skills').data,specs=load('skill_effect_specs').data;
 const heal=skills.find(x=>x.id==='SKL_004'),passive=skills.find(x=>x.id==='SKL_002');
 const hs=specs.find(x=>x.id==='SKL_004'),ps=specs.find(x=>x.id==='SKL_002');
 need(d?.innate_skill_id===heal?.id&&e?.skill_ids?.length===1&&e.skill_ids[0]===passive?.id,'fixture skill references');
 need(heal?.feature==='P1'&&passive?.feature==='P1'&&m.feature_flags.P1===true&&heal.kind==='active'&&heal.effect==='heal_max_hp_pct'&&heal.target==='lowest_hp_ally'&&heal.range_tiles===5&&heal.activation_guard==='target_hp_fraction<=0.8'&&heal.max_targets===1&&heal.element_component===false&&hs?.target_selection===heal.target&&hs.activation_guard===heal.activation_guard,'heal rule');
 need(passive.kind==='passive'&&passive.effect==='defense_pct'&&passive.target==='self'&&passive.activation_guard==='always'&&passive.duration_seconds===0&&ps?.unit==='percent'&&ps.stack_rule==='sum_then_global_cap'&&ps.secondary_effect===null&&passive.values_by_level.length===5&&passive.values_by_level.every((x,i)=>int(x,0,100)&&x===ps.level_values[i]),'passive rule');
 need(clock.max_ticks===basic.max_ticks&&clock.active.some(x=>x.id===heal.id)&&basic.health.effects.some(x=>x.id===heal.id&&x.kind==='heal'),'module alignment');
 return freeze({...basic,clock,fixture_skills:{heal_id:heal.id,heal_range_milli:milli(heal.range_tiles),passive_id:passive.id,defense_pct:[...passive.values_by_level]}});
}
// Primary-only elemental fixture. Enemy elemental basic and mastery zero
// are explicit local candidates; no assumed production resistance sources.
// No proc, crit, reaction, secondary affinity, gear, synergy or status.
export function compileElementalDuelRules(m,load,skill,elementRules){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const d=load('dragons').data.find(x=>x.id==='DRG_001'),e=load('enemies').data.find(x=>x.id==='ENM_001');
 const atk=load('basic_attacks').data.find(x=>x.id===d?.basic_attack_id);
 need(d?.primary_element==='wood'&&d.founder_primary_affinity===80&&d.founder_secondary_elements?.length===0&&atk?.element_component===true,'founder elements');
 need(e?.primary_element==='earth'&&e.element===e.primary_element&&e.element_affinity===80,'enemy elements');
 need(skill.fixture_skills&&elementRules.elements.some(x=>x.id===d.primary_element)&&elementRules.elements.some(x=>x.id===e.primary_element),'module alignment');
 return freeze({...skill,elementRules,fixture_elements:{player:{id:d.primary_element,affinity:d.founder_primary_affinity,mastery_level:0},
  enemy:{id:e.primary_element,affinity:e.element_affinity,mastery_level:0}}});
}
// Local final rounding candidate: round total once to whole HP (half up),
// minimum one for a hit, then convert to milli. Not a general hit pipeline.
function elementalFixtureHit(r,base,a,b,critMilli=1000){
 const p=r.fixture_elements[a.side],q=r.fixture_elements[b.side];
 const parts=elementalDamageComponents(r.elementRules,{base_hp:base,elemental:true,owned:[p],eligible_secondary:[],
  target_elements:[q.id],modifiers:[{id:p.id,extra_resistance_bp:0,penetration_bp:0,same_element_team_count:1}]});
 need(parts.kind==='components_only'&&parts.components.length===1,'elemental components');
 const total=parts.total_before_crit_status_reaction,n=BigInt(total.numerator)*BigInt(critMilli),d=BigInt(total.denominator)*1000n;
 const rounded=(2n*n+d)/(2n*d),damage=(rounded<1n?1n:rounded)*1000n;
 need(damage<=BigInt(Number.MAX_SAFE_INTEGER),'damage bound');
 return {damage_milli:Number(damage),base_hp:base,element:p.id,components:parts};
}
// Local candidate: only wood/root and earth/heavy, no generalized status
// or reaction engine. Explicit crit configuration is fixture-only.
export function compileSeededDuelRules(m,elemental,rolls,status){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 need(elemental.fixture_elements?.player.id==='wood'&&elemental.fixture_elements?.enemy.id==='earth'&&rolls.max_ticks===elemental.max_ticks&&status.max_ticks===elemental.max_ticks,'module alignment');
 const root=status.statuses.find(x=>x.id==='STS_002'),heavy=status.statuses.find(x=>x.id==='STS_003');
 need(root?.effect==='root'&&root.duration_ticks===10&&heavy?.effect==='move_speed_percent'&&heavy.value===-20&&heavy.duration_ticks===20,'status rules');
 need(rolls.statusByElement.find(x=>x.element==='wood')?.status_id===root.id&&rolls.statusByElement.find(x=>x.element==='earth')?.status_id===heavy.id&&rolls.source_status_gap_ticks===status.source_status_gap_ticks,'proc rules');
 return freeze({...elemental,rolls,status});
}
// Fixture overrides are intentionally separate from any public API. All
// stats are synthetic base components, no actual character progression.
export function simulateBasicDuel(r,fixture={}){
 return simulateDuel(r,fixture,null);
}
export function simulateSkillDuel(r,fixture){
 need(r.fixture_skills&&fixture&&int(fixture.heal_level,1,5)&&int(fixture.passive_level,1,5),'explicit fixture skill levels');
 const {heal_level,passive_level,...base}=fixture;
 return simulateDuel(r,base,{...r.fixture_skills,heal_level,passive_level});
}
export function simulateElementalDuel(r,fixture){
 need(r.fixture_elements&&r.elementRules&&r.fixture_skills&&fixture&&int(fixture.heal_level,1,5)&&int(fixture.passive_level,1,5),'explicit elemental fixture');
 const {heal_level,passive_level,...base}=fixture;
 return simulateDuel(r,base,{...r.fixture_skills,heal_level,passive_level},true);
}
export function simulateSeededDuel(r,fixture,privateSeedHex){
 need(r.rolls&&r.status&&fixture&&int(fixture.heal_level,1,5)&&int(fixture.passive_level,1,5)&&int(fixture.crit_chance_bp,0,r.rolls.crit_cap_bp)&&int(fixture.crit_multiplier_milli,1000,r.rolls.crit_multiplier_cap_milli),'explicit seeded fixture');
 const {heal_level,passive_level,crit_chance_bp,crit_multiplier_milli,...base}=fixture;
 return simulateDuel(r,base,{...r.fixture_skills,heal_level,passive_level},true,{rng:seedPrivateRng(privateSeedHex),crit_chance_bp,crit_multiplier_milli});
}
function simulateDuel(r,fixture,skills,elemental=false,seeded=null){
 need(fixture&&Object.keys(fixture).every(k=>['player_stats','enemy_stats','stationary','reverse_input'].includes(k)),'fixture fields');
 need(fixture.stationary===undefined||typeof fixture.stationary==='boolean','stationary');
 need(fixture.reverse_input===undefined||typeof fixture.reverse_input==='boolean','reverse input');
 function make(side,row,spawn,override){
  const stats=override??row.stats;
  need(stats&&Object.keys(stats).length===4&&['hp_milli','atk_milli','def_milli','speed_milli'].every(k=>int(stats[k],k==='hp_milli'?1:0,k==='speed_milli'?100000:100000000)),'fixture stats');
  return {entity_id:side==='player'?'p0':'e0',side,position:0,...spawn,
   atk_milli:stats.atk_milli,def_milli:stats.def_milli,speed_milli:stats.speed_milli,move_remainder:0,
   health:initialHealth(r.health,stats.hp_milli),attack:row.attack,target_id:null,cast:null,ready_tick:0};
 }
 const p=make('player',r.player,r.field.player[0],fixture.player_stats),e=make('enemy',r.enemy,r.field.enemy[0],fixture.enemy_stats);
 // Preserve D13 deterministic player then enemy phase order, irrespective
 // of input array order. No external hooks or random state.
 const actors=(fixture.reverse_input?[e,p]:[p,e]).sort((a,b)=>a.side==='player'?-1:b.side==='player'?1:0);
 const events=[];let ticks=0,outcome='loss',reason='timeout';
 let rng=seeded?.rng;
 if(seeded)for(const a of actors){a.status=initialStatuses();a.cc=[];a.last_proc=null;}
 let clock=skills?initialCastClock(r.clock,[{id:skills.heal_id,level:skills.heal_level}]):null;
 const emit=(kind,tick,a,extra={})=>{events.push({kind,tick,entity_id:a.entity_id,...extra});};
 const find=id=>actors.find(a=>a.entity_id===id);
 const view=()=>actors.map(a=>({entity_id:a.entity_id,side:a.side,position:a.position,x_milli:a.x_milli,y_milli:a.y_milli,
  max_hp_milli:a.health.max_hp_milli,hp_milli:a.health.hp_milli,atk_milli:a.atk_milli,target_id:a.target_id}));
 if(skills){
  const before=e.def_milli,pct=skills.defense_pct[skills.passive_level-1];
  // Single positive passive only; round half up to milli (fixture choice).
  // Never infer a generic passive stacking/cap formula from this case.
  e.def_milli=Number((BigInt(before)*BigInt(100+pct)+50n)/100n);
  emit('passive',0,e,{skill_id:skills.passive_id,level:skills.passive_level,base_def_milli:before,def_milli:e.def_milli});
 }
 const healGuard=()=>p.health.hp_milli>0&&BigInt(p.health.hp_milli)*5n<=BigInt(p.health.max_hp_milli)*4n&&chooseAlly(r.target,r.field,view(),p.entity_id,'lowest_hp_ally',skills.heal_range_milli).entity_id===p.entity_id;
 for(let t=0;t<r.max_ticks;t++){
  ticks=t+1;
  for(const a of actors){
   a.health=advanceHealth(r.health,a.health,t);
   if(seeded){
    const previous=a.status.active;
    a.status=expireStatuses(r.status,a.status,t);
    for(const x of previous)if(x.expires_tick===t)emit('status_expire',t,a,{status_id:x.id});
    const terms=statusTerms(r.status,a.status,t);
    a.rooted=terms.movement_rooted;
    const heavy=terms.terms.find(x=>x.id==='STS_003');
    // Single slow, truncate fractional milli-speed (candidate).
    a.effective_speed=heavy?Math.floor(a.speed_milli*(100+heavy.value)/100):a.speed_milli;
   }
  }
  // Active skill has priority only when the basic execution has ended.
  // Since the sole ally is self, movement cannot invalidate its range.
  // Player-first commit and no earlier phase HP effects mean the guard
  // observed here is identical at actual player commit in this fixture.
  let pendingHeal=false;
  if(skills){
   const guard=healGuard(),atCommit=clock.cast?.commit_tick===t;
   const step=stepCastClock(r.clock,clock,{tick:t,alive:p.health.hp_milli>0,hard_cc:false,
    valid_start_ids:guard&&!p.cast&&t>=p.ready_tick?[skills.heal_id]:[],commit_valid:atCommit?guard:null});
   need(step.kind==='advanced','skill clock');
   clock=step.state;
   for(const ev of step.events){
    if(ev.kind==='effect_intent'){pendingHeal=true;continue;}
    emit('skill_'+ev.kind,t,p,{...ev,kind:'skill_'+ev.kind,target_id:p.entity_id});
   }
  }
  // Target and basic action phases; no RNG or elemental statuses.
  for(const a of actors){
   if(!a.health.hp_milli||a.cast||(a===p&&clock?.cast))continue;
   const selected=chooseOpponent(r.target,r.field,view(),a.entity_id,'nearest');
   a.target_id=selected.entity_id;
   const b=find(a.target_id);
   if(b&&t>=a.ready_tick&&chebyshevMilli(a,b)<=a.attack.range_milli){
    a.cast={target_id:b.entity_id,commit_tick:t+a.attack.windup_ticks};
    a.ready_tick=t+a.attack.interval_ticks;
    emit('start',t,a,{target_id:b.entity_id,commit_tick:a.cast.commit_tick});
   }
  }
  // Stay still through full attack execution including recovery; actors
  // with no attack ready can move only after their interval ends.
  const mv=stepStraightMovement(r.movement,'PVE_001',t,actors.map(a=>({
   entity_id:a.entity_id,side:a.side,position:a.position,x_milli:a.x_milli,y_milli:a.y_milli,
   alive:a.health.hp_milli>0,speed_milli:seeded?a.effective_speed:a.speed_milli,move_remainder:a.move_remainder,
   may_move:!a.rooted&&!fixture.stationary&&!a.cast&&!(a===p&&clock?.cast)&&t>=a.ready_tick,range_milli:a.attack.range_milli,target_id:a.target_id
  })));
  for(const x of mv.actors){const a=find(x.entity_id);a.x_milli=x.x_milli;a.y_milli=x.y_milli;a.move_remainder=x.move_remainder;}
  for(const x of mv.events)if(x.kind==='moved')events.push({...x});
  // Local candidate: resolve commit sequentially; if earlier hit defeats
  // later actor, cancel its pending attack. Recheck locked target range.
  for(const a of actors){
   if(a===p&&pendingHeal){
    need(!a.cast&&healGuard(),'commit guard changed');
    const heal=applyHealthSkill(r.health,a.health,t,skills.heal_id,skills.heal_level);
    need(heal.kind==='heal','heal effect');a.health=heal.state;
    emit('heal',t,a,{skill_id:skills.heal_id,level:skills.heal_level,target_id:a.entity_id,amount_milli:heal.applied_milli,target_hp_milli:a.health.hp_milli});
   }
   if(!a.health.hp_milli||a.cast?.commit_tick!==t)continue;
   const b=find(a.cast.target_id);a.cast=null;
   if(!b?.health.hp_milli||chebyshevMilli(a,b)>a.attack.range_milli){emit('skip',t,a,{target_id:b?.entity_id??null});continue;}
   const base=baseDamage(a.atk_milli,b.def_milli,a.attack.coefficient_milli);
   let critical=false,multiplier=1000;
   if(seeded){
    const roll=planPrivateHitRolls(r.rolls,rng,{eligible:true,blinded:false,crit_chance_bp:seeded.crit_chance_bp,crit_multiplier_milli:seeded.crit_multiplier_milli});
    rng=roll.state;need(roll.hit,'no blind in this fixture');critical=roll.critical;multiplier=roll.multiplier_milli;
   }
   const elementalHit=elemental?elementalFixtureHit(r,base,a,b,multiplier):null;
   const damage=elementalHit?.damage_milli??base*1000;
   const hit=absorbResolvedDamage(r.health,b.health,t,damage);b.health=hit.state;
   emit('hit',t,a,{target_id:b.entity_id,damage_milli:damage,hp_lost_milli:hit.hp_lost_milli,target_hp_milli:b.health.hp_milli,
    ...(elementalHit?{base_hp:elementalHit.base_hp,element:elementalHit.element,components:elementalHit.components}:{}),
    ...(seeded?{critical,crit_multiplier_milli:multiplier}:{})});
   if(seeded&&b.health.hp_milli>0&&t+1<r.max_ticks){
    // Status commits follow movement; first affected movement is next tick.
    // Root reserves the next 10 movement phases; no freeze or cleanse here.
    // Distinct source/recipient per side ensures no second write to the
    // same target status during this commit phase.
    const effective=t+1,root=a===p;
    const budget=root?checkCcInterval(r.status,b.cc,effective,10):null;
    const proc=planPrivateStatusRoll(r.rolls,rng,{tick:t,hit:true,target_alive:true,
     status_eligible:!root||budget.kind==='cc_interval_candidate',element:elementalHit.element,last_success_tick:a.last_proc});
    rng=proc.state;
    if(proc.status_id){
     const applied=applyStatus(r.status,b.status,effective,proc.status_id,root?b.cc:null);
     need(applied.kind==='applied'||applied.kind==='refreshed','status application');
     b.status=applied.state;
     if(root)b.cc=budget.occupied_ticks;
     a.last_proc=t;
     emit('status_apply',t,a,{target_id:b.entity_id,status_id:proc.status_id,effective_tick:effective,
      expires_tick:b.status.active.find(x=>x.id===proc.status_id).expires_tick});
    }
   }
   if(hit.defeated){b.cast=null;emit('defeat',t,b);if(b===p&&clock?.cast)emit('skill_cancel_dead',t,b,{skill_id:clock.cast.id});}
  }
  if(!e.health.hp_milli){outcome='win';reason='objective_complete';break;}
  if(!p.health.hp_milli){reason='team_defeated';break;}
 }
 // Diagnostic event list only, not a compressed wire replay. At most two
 // movement events, two starts, two hits and two defeats per tick.
 need(events.length<=10*r.max_ticks,'diagnostic bound');
 return freeze({kind:seeded?'seeded_duel_fixture_only':elemental?'elemental_duel_fixture_only':skills?'skill_duel_fixture_only':'basic_duel_fixture_only',ticks,outcome,reason,final:view(),events});
}
