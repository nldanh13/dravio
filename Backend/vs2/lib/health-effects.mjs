// Local-review D13.24–25 primitives, NOT a full effect engine.
// HP and final resolved damage are nonnegative integer milli-units.
// Caller proves source/target/guard, cast commit, all modifiers and ordering.
// Only one live shield layer is supported: ambiguous overlapping shields
// fail closed without a replacement state. No revive, reflect, RNG or DB.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid health fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
function hundredths(v){
 const s=String(v);need(/^\d+(\.\d{1,2})?$/.test(s),'decimal percentage');
 const [a,b='']=s.split('.');const n=Number(a+b.padEnd(2,'0'));
 need(int(n,0,10000),'percentage bound');return n;
}
const amount=(hp,pct)=>Number((BigInt(hp)*BigInt(pct)+5000n)/10000n);
const cap=(hp,pct)=>Number(BigInt(hp)*BigInt(pct)/10000n);
export function compileHealthRules(m,load){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,skills=load('skills').data,specs=load('skill_effect_specs').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.max_shield_hp_percent===25&&c.friendly_fire===false,'combat rules');
 for(const rows of [skills,specs])need(Array.isArray(rows)&&new Set(rows.map(x=>x.id)).size===rows.length,'catalog identity');
 const effects=skills.filter(s=>s.feature==='P1'&&m.feature_flags[s.feature]===true&&['heal_max_hp_pct','shield_max_hp_pct'].includes(s.effect)).map(s=>{
  const e=specs.find(x=>x.id===s.id),heal=s.effect==='heal_max_hp_pct';
  need(e&&s.kind==='active'&&s.max_level===5&&e.unit==='max_hp_percent'&&e.stack_rule===(heal?'instant':'cap_25_percent_max_hp')&&e.secondary_effect===null,'effect rule');
  need(s.values_by_level.length===5&&e.level_values.length===5&&s.values_by_level.every((v,i)=>v===e.level_values[i]),'level values');
  need(s.duration_seconds===(heal?0:6)&&s.effect_application==='at_commit','duration');
  return {id:s.id,kind:heal?'heal':'shield',percent_hundredths:s.values_by_level.map(hundredths),duration_ticks:s.duration_seconds*c.tick_hz};
 });
 return freeze({max_ticks:c.tick_hz*c.max_seconds,shield_cap_hundredths:hundredths(c.max_shield_hp_percent),effects});
}
// A validated actor state, no identity/ownership data in this primitive.
// tick is the current simulation tick; prior may be from an earlier tick.
function normalized(r,prior,tick){
 need(prior&&int(prior.max_hp_milli,1)&&int(prior.hp_milli,0,prior.max_hp_milli)&&int(prior.tick,0,r.max_ticks-1)&&int(tick,prior.tick,r.max_ticks-1),'HP/tick');
 let shield=prior.shield;
 need(shield===null||(shield&&int(shield.amount_milli,1,cap(prior.max_hp_milli,r.shield_cap_hundredths))&&int(shield.expires_tick,prior.tick+1,r.max_ticks+600)&&prior.hp_milli>0),'shield state');
 // D13 phase 1: expiry before subsequent effects at this tick.
 if(shield&&tick>=shield.expires_tick)shield=null;
 return {tick,max_hp_milli:prior.max_hp_milli,hp_milli:prior.hp_milli,shield:shield?{...shield}:null};
}
export function initialHealth(r,maxHp,hp=maxHp){
 return freeze(normalized(r,{tick:0,max_hp_milli:maxHp,hp_milli:hp,shield:null},0));
}
export function advanceHealth(r,prior,tick){
 return freeze(normalized(r,prior,tick));
}
// Single-target intent only. Multi-target geometry, max_targets, guard,
// cast clock and target ownership are separate gates.
export function applyHealthSkill(r,prior,tick,skillId,level){
 const e=r.effects.find(x=>x.id===skillId);need(e&&int(level,1,5),'skill/level');
 const s=normalized(r,prior,tick);
 if(s.hp_milli===0)return freeze({kind:'no_effect_dead',state:s,applied_milli:0});
 const requested=amount(s.max_hp_milli,e.percent_hundredths[level-1]);
 if(e.kind==='heal'){
  const applied=Math.min(requested,s.max_hp_milli-s.hp_milli);
  s.hp_milli+=applied;
  return freeze({kind:'heal',state:s,applied_milli:applied});
 }
 // No policy decision for refresh/add/replace or multi-layer consumption.
 if(s.shield)return Object.freeze({kind:'blocked_overlap'});
 const applied=Math.min(requested,cap(s.max_hp_milli,r.shield_cap_hundredths));
 if(applied>0)s.shield={amount_milli:applied,expires_tick:tick+e.duration_ticks};
 return freeze({kind:'shield',state:s,applied_milli:applied});
}
// Damage must already have passed the approved pipeline and final rounding.
// Zero is valid for a miss/no hit; do not reapply minimum-hit or modifiers.
export function absorbResolvedDamage(r,prior,tick,damageMilli){
 need(int(damageMilli),'resolved damage');
 const s=normalized(r,prior,tick);
 if(s.hp_milli===0)return freeze({kind:'no_effect_dead',state:s,absorbed_milli:0,hp_lost_milli:0,defeated:false});
 const absorbed=Math.min(damageMilli,s.shield?.amount_milli??0);
 if(s.shield){s.shield.amount_milli-=absorbed;if(!s.shield.amount_milli)s.shield=null;}
 const lost=Math.min(s.hp_milli,damageMilli-absorbed);s.hp_milli-=lost;
 if(!s.hp_milli)s.shield=null;
 return freeze({kind:'damage',state:s,absorbed_milli:absorbed,hp_lost_milli:lost,defeated:s.hp_milli===0});
}
