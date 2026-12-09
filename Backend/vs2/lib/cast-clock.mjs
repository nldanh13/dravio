// Local-review D10/D13 active-skill timing only. Trusted observations from
// future engine, not client input. No geometry, actual effect, RNG or DB.
// Candidate boundary: commit at end of windup; execution ends after commit
// duration + recovery; cooldown starts at execution end. Precommit interrupt
// ends execution immediately. Same-tick CC/commit order remains unresolved.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,why)=>{if(!ok)throw new TypeError('Invalid cast fixture: '+why);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
function ms(v){
 const s=String(v);need(/^\d+(\.\d{1,3})?$/.test(s),'decimal seconds');
 const [a,b='']=s.split('.');const n=Number(a+b.padEnd(3,'0'));need(int(n,0,3600000),'duration');return n;
}
const ticks=(v,hz)=>Math.ceil(ms(v)*hz/1000);
export function compileCastRules(m,load){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,t=load('skill_target_rules').data;
 const skills=load('skills').data,specs=load('skill_effect_specs').data,attacks=load('basic_attacks').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.max_skill_equipped===5&&c.cast_step_quantization==='ceil seconds * 10'&&c.allow_manual_commands===false,'combat');
 need(t.guard_failure==='do not consume cast if invalid at start; if invalid at commit, no effect and 50% cooldown','guard');
 for(const rows of [skills,specs,attacks])need(Array.isArray(rows)&&new Set(rows.map(s=>s.id)).size===rows.length,'unique catalog');
 const active=skills.filter(s=>s.feature==='P1'&&m.feature_flags[s.feature]===true&&s.kind==='active').map(s=>{
  const e=specs.find(x=>x.id===s.id);
  need(e&&s.cooldown_start==='end_of_cast'&&s.effect_application==='at_commit'&&s.no_target_policy==='do_not_cast'&&s.interruptible===true&&e.interrupt_cooldown_fraction===0.5&&e.activation_guard===s.activation_guard,'timing');
  need(s.max_level===5&&s.cooldown_seconds_by_level.length===5&&s.cooldown_seconds_by_level.every(x=>ms(x)>0),'levels');
  const wind=ticks(s.windup_seconds,c.tick_hz),commit=ticks(s.commit_seconds,c.tick_hz),recovery=ticks(s.recovery_seconds,c.tick_hz);
  need(wind>0&&commit>0,'phases');
  return {id:s.id,windup_ticks:wind,commit_ticks:commit,recovery_ticks:recovery,
   cooldown_ticks:s.cooldown_seconds_by_level.map(x=>ticks(x,c.tick_hz)),
   half_cooldown_ticks:s.cooldown_seconds_by_level.map(x=>Math.ceil(ms(x)*c.tick_hz/2000))};
 });
 const basic=attacks.map(s=>{
  const wind=ticks(s.windup_seconds,c.tick_hz),commit=ticks(s.commit_seconds,c.tick_hz),recovery=ticks(s.recovery_seconds,c.tick_hz),interval=ticks(s.interval_seconds,c.tick_hz);
  need(wind>0&&commit>0&&interval>=wind+commit+recovery,'basic timing');
  return {id:s.id,windup_ticks:wind,commit_ticks:commit,recovery_ticks:recovery,interval_ticks:interval};
 });
 return freeze({tick_hz:c.tick_hz,max_ticks:c.tick_hz*c.max_seconds,max_equipped:c.max_skill_equipped,active,basic});
}
// Only equipped active skills, in validated tactics order. Passive filtering,
// real loadout/skill level validation and effect conditions belong to adapter.
export function initialCastClock(r,order){
 need(Array.isArray(order)&&order.length<=r.max_equipped&&new Set(order.map(x=>x.id)).size===order.length,'loadout');
 const slots=order.map(x=>{need(r.active.some(s=>s.id===x.id)&&int(x.level,1,5),'level');return {id:x.id,level:x.level,ready_tick:0};});
 return freeze({last_tick:-1,slots,cast:null,dead:false});
}
const timing=(r,slot)=>r.active.find(x=>x.id===slot.id);
const setReady=(slots,id,ready)=>slots.map(s=>s.id===id?{...s,ready_tick:ready}:s);
// One observation per actor per tick, trusted engine has checked targets,
// range and guard. Fresh commit decision is mandatory; no effects applied here.
export function stepCastClock(r,prior,obs){
 need(prior&&obs&&int(obs.tick,0,r.max_ticks-1)&&obs.tick===prior.last_tick+1,'tick sequence');
 need(typeof obs.alive==='boolean'&&typeof obs.hard_cc==='boolean'&&Array.isArray(obs.valid_start_ids)&&
  new Set(obs.valid_start_ids).size===obs.valid_start_ids.length&&obs.valid_start_ids.every(id=>prior.slots.some(s=>s.id===id)),'observation');
 need(obs.commit_valid===null||typeof obs.commit_valid==='boolean','guard');
 const t=obs.tick;let slots=prior.slots.map(s=>({...s})),cast=prior.cast?{...prior.cast}:null,events=[];
 const output=()=>freeze({kind:'advanced',state:{last_tick:t,slots,cast,dead:prior.dead||!obs.alive},events});
 if(prior.dead||!obs.alive){
  need(!prior.dead||!obs.alive,'resurrection');
  if(cast)events.push({kind:'cancel_dead',skill_id:cast.id,tick:t});
  cast=null;return output();
 }
 // No implicit precedence at coincident commit/control; fail closed.
 if(cast&&t===cast.commit_tick&&obs.hard_cc)return Object.freeze({kind:'blocked_same_tick_order'});
 if(cast&&t<cast.commit_tick&&obs.hard_cc){
  need(obs.commit_valid===null,'unexpected commit');
  const s=slots.find(x=>x.id===cast.id);
  slots=setReady(slots,s.id,t+timing(r,s).half_cooldown_ticks[s.level-1]);
  events.push({kind:'interrupted',skill_id:s.id,tick:t});cast=null;return output();
 }
 if(cast&&t===cast.commit_tick){
  need(typeof obs.commit_valid==='boolean','fresh commit guard');
  cast.committed=true;cast.valid=obs.commit_valid;
  events.push({kind:obs.commit_valid?'effect_intent':'skip_effect',skill_id:cast.id,tick:t});
 }else need(obs.commit_valid===null,'unexpected commit guard');
 if(cast&&t===cast.end_tick){
  need(cast.committed,'missed commit');
  const s=slots.find(x=>x.id===cast.id),rule=timing(r,s);
  const cd=(cast.valid?rule.cooldown_ticks:rule.half_cooldown_ticks)[s.level-1];
  slots=setReady(slots,s.id,t+cd);events.push({kind:'execution_end',skill_id:s.id,tick:t,ready_tick:t+cd});cast=null;
 }
 if(!cast&&!obs.hard_cc){
  const s=slots.find(s=>t>=s.ready_tick&&obs.valid_start_ids.includes(s.id));
  if(s){const rule=timing(r,s);cast={id:s.id,start_tick:t,commit_tick:t+rule.windup_ticks,
   end_tick:t+rule.windup_ticks+rule.commit_ticks+rule.recovery_ticks,committed:false,valid:false};
   events.push({kind:'cast_start',skill_id:s.id,tick:t,commit_tick:cast.commit_tick,end_tick:cast.end_tick});}
 }
 return output();
}
