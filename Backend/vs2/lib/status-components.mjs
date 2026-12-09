// LOCAL REVIEW ONLY. D09/D13 lifecycle and conservative CC budget primitives.
// No RNG, hit resolution, actual damage, speed stacking, movement or cast
// interruption. Trusted simulation observations only, never client inputs.
// A rolling 100-tick union budget is a local candidate, not approved window
// anchor/immunity/overlap policy. Separate proposal review before engine use.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid status fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
export function compileStatusRules(m,load){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,s=load('statuses').data,e=load('element_rules').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.hard_cc_max_seconds_in_10s===3,'combat');
 need(Array.isArray(s)&&s.length===9&&new Set(s.map(x=>x.id)).size===9,'status identity');
 const expected=['damage_max_hp_per_second','root','move_speed_percent','interrupt','move_speed_percent','attack_speed_percent','knockback_tiles','miss_chance_pp','attack_percent'];
 const rows=expected.map((effect,i)=>{
  const row=s.find(x=>x.id==='STS_'+String(i+1).padStart(3,'0'));
  need(row&&row.effect===effect&&row.stack_rule==='refresh_no_magnitude_stack'&&int(row.duration_seconds,0,10)&&int(row.proc_percent,0,100)&&Number.isSafeInteger(row.value),'status rule');
  need((row.duration_seconds===0)===['interrupt','knockback_tiles'].includes(effect),'instant/duration');
  return {id:row.id,effect,value:row.value,duration_ticks:row.duration_seconds*c.tick_hz,proc_percent:row.proc_percent};
 });
 const ice=e.reactions.find(x=>x.id==='REA_002');
 need(ice&&ice.effect==='freeze'&&ice.duration_seconds===1&&ice.consume_status===true,'freeze rule');
 return freeze({max_ticks:c.tick_hz*c.max_seconds,cc_budget_ticks:c.hard_cc_max_seconds_in_10s*c.tick_hz,cc_window_ticks:10*c.tick_hz,
  // D09 Detail: 1 status per source dragon/3s, 1 reaction per target/2s.
  source_status_gap_ticks:3*c.tick_hz,target_reaction_gap_ticks:2*c.tick_hz,freeze_ticks:ice.duration_seconds*c.tick_hz,statuses:rows});
}
// Gate only, not a proc roll. Null means no successful prior event.
// Caller updates last-success watermark only for actually accepted events.
export function eventGapReady(r,kind,lastSuccessTick,tick){
 need(int(tick,0,r.max_ticks-1)&&['status','reaction'].includes(kind),'event clock');
 need(lastSuccessTick===null||int(lastSuccessTick,0,tick),'watermark');
 return lastSuccessTick===null||tick-lastSuccessTick>=(kind==='status'?r.source_status_gap_ticks:r.target_reaction_gap_ticks);
}
export function initialStatuses(){return freeze({tick:0,active:[]});}
function normalize(r,prior,tick){
 need(prior&&int(prior.tick,0,r.max_ticks-1)&&int(tick,prior.tick,r.max_ticks-1)&&Array.isArray(prior.active)&&new Set(prior.active.map(x=>x.id)).size===prior.active.length,'status clock');
 const active=[];
 for(const x of prior.active){
  const rule=r.statuses.find(s=>s.id===x.id);
  need(rule&&rule.duration_ticks>0&&int(x.expires_tick,prior.tick+1,r.max_ticks+100),'status entry');
  if(x.expires_tick>tick)active.push({id:x.id,expires_tick:x.expires_tick});
 }
 return {tick,active:active.sort((a,b)=>a.id<b.id?-1:a.id>b.id?1:0)};
}
export function expireStatuses(r,prior,tick){return freeze(normalize(r,prior,tick));}
// This budget checks the union of scheduled root/freeze ticks, not sum of
// overlapping durations. The caller supplies trustworthy actually consumed
// history and future existing reservations; never count a cancelled status
// as future active. Full proposal: reject the whole new interval if any
// rolling window exceeds 30 ticks; no automatic partial CC or immunity.
export function checkCcInterval(r,occupied,tick,duration){
 need(int(tick,0,r.max_ticks-1)&&int(duration,1,r.cc_window_ticks)&&Array.isArray(occupied)&&occupied.length<=r.max_ticks&&
  new Set(occupied).size===occupied.length&&occupied.every(t=>int(t,0,r.max_ticks-1)),'cc history');
 const union=new Set(occupied);
 const end=Math.min(r.max_ticks,tick+duration);
 for(let t=tick;t<end;t++)union.add(t);
 const sorted=[...union].sort((a,b)=>a-b);
 let left=0;
 for(let right=0;right<sorted.length;right++){
  while(sorted[right]-sorted[left]>=r.cc_window_ticks)left++;
  if(right-left+1>r.cc_budget_ticks)return freeze({kind:'blocked_cc_budget'});
 }
 return freeze({kind:'cc_interval_candidate',occupied_ticks:sorted});
}
// A successful elemental proc must already have passed valid hit, source
// gap, RNG, immunity and source/target validation. This does not roll RNG.
// Root additionally requires the exact matching approved-by-caller budget
// check of its proposed interval; the budget remains a separate candidate.
export function applyStatus(r,prior,tick,statusId,ccOccupied=null){
 const rule=r.statuses.find(s=>s.id===statusId);need(rule,'status id');
 const state=normalize(r,prior,tick);
 if(rule.effect==='root'){
  need(ccOccupied!==null,'root budget evidence required');
  const budget=checkCcInterval(r,ccOccupied,tick,rule.duration_ticks);
  if(budget.kind==='blocked_cc_budget')return budget;
 }else need(ccOccupied===null,'unexpected cc budget');
 if(rule.duration_ticks===0)return freeze({kind:'instant_intent',effect:rule.effect,value:rule.value,state});
 const existing=state.active.find(x=>x.id===statusId),expires=tick+rule.duration_ticks;
 // Do not silently shorten an extended status; extension + refresh
 // interaction is not specified by the frozen catalog.
 if(existing&&existing.expires_tick>expires)return freeze({kind:'blocked_extended_refresh'});
 if(existing)existing.expires_tick=expires;
 else state.active.push({id:statusId,expires_tick:expires});
 state.active.sort((a,b)=>a.id<b.id?-1:a.id>b.id?1:0);
 return freeze({kind:existing?'refreshed':'applied',state});
}
// Explicit status consumption only; cleanse target selection and reactions
// are separate. Never heal or confer immunity here.
export function removeStatus(r,prior,tick,statusId){
 need(r.statuses.some(x=>x.id===statusId),'status id');
 const state=normalize(r,prior,tick),before=state.active.length;
 state.active=state.active.filter(x=>x.id!==statusId);
 return freeze({kind:state.active.length===before?'absent':'removed',state});
}
// Return the active catalog terms, not combined derived statistics.
// Root prevents movement only per D09, not basic attack/cast by itself.
export function statusTerms(r,prior,tick){
 const state=normalize(r,prior,tick);
 const terms=state.active.map(x=>{const rule=r.statuses.find(s=>s.id===x.id);return {id:x.id,effect:rule.effect,value:rule.value,expires_tick:x.expires_tick};});
 return freeze({state,terms,movement_rooted:terms.some(x=>x.effect==='root')});
}
