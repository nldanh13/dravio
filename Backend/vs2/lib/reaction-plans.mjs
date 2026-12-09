// Local-review reaction intents; NOT a hit resolver or final engine.
// Evaluate on a trusted pre-hit status view after hit eligibility is known.
// Caller must atomically apply the chosen effect, damage and success watermark
// in the approved tick order. No new gameplay rules or actual mutations.
import { expireStatuses,eventGapReady,checkCcInterval } from './status-components.mjs';
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid reaction fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
const blocked=reason=>Object.freeze({kind:'blocked',reason});
const none=reason=>Object.freeze({kind:'none',reason});
export function compileReactionRules(m,load,statusRules){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,e=load('element_rules').data,el=load('elements').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.max_chain_depth===3&&c.max_child_events_per_tick===32,'limits');
 need(e.max_secondary_active_per_hit===1&&e.max_elements===3&&statusRules.max_ticks===1800&&statusRules.target_reaction_gap_ticks===20,'scope');
 need(Array.isArray(el)&&el.length===9&&new Set(el.map(x=>x.id)).size===9,'elements');
 need(Array.isArray(e.reactions)&&e.reactions.length===6&&new Set(e.reactions.map(x=>x.id)).size===6,'reactions');
 const expected=[
  ['lightning','STS_005','element_component_multiplier',1.3,false],
  ['ice','STS_005','freeze',1,true],
  ['wind','STS_001','spread_burn',1,false],
  ['water','STS_003','extend_status',2,false],
  ['light','STS_009','element_component_multiplier',1.2,true],
  ['dark','STS_008','element_component_multiplier',1.2,true]
 ];
 const rows=expected.map(([element,status,effect,value,consume],i)=>{
  const id='REA_'+String(i+1).padStart(3,'0'),r=e.reactions.find(x=>x.id===id);
  need(r&&r.element===element&&r.target_status===status&&r.effect===effect&&(r.consume_status??false)===consume,'reaction identity');
  need(el.some(x=>x.id===element)&&statusRules.statuses.some(x=>x.id===status),'reference');
  const raw=effect==='freeze'?r.duration_seconds:effect==='spread_burn'?r.max_targets:effect==='extend_status'?r.seconds:r.value;
  need(raw===value,'reaction value');
  return {id,element,target_status:status,effect,consume,
   multiplier:effect==='element_component_multiplier'?{numerator:value===1.3?13:12,denominator:10}:null,
   duration_ticks:effect==='freeze'||effect==='extend_status'?value*c.tick_hz:0,max_targets:effect==='spread_burn'?value:0};
 });
 return freeze({max_ticks:c.tick_hz*c.max_seconds,chain_depth_limit:c.max_chain_depth,child_limit:c.max_child_events_per_tick,
  elements:el.map(x=>x.id),reactions:rows});
}
// A plan is conditional on the same status snapshot and event watermarks.
// Do not apply if the target/status/history changed. Do not reserve child
// budget or update reaction cooldown until the full engine accepts it.
// Input components list represents actual elemental parts of this hit, not
// all affinity elements; neutral-only hits use an empty list.
export function planReaction(r,statusRules,obs){
 need(obs&&int(obs.tick,0,r.max_ticks-1)&&typeof obs.hit==='boolean'&&typeof obs.target_alive==='boolean','hit');
 need(Array.isArray(obs.components)&&obs.components.length<=2&&new Set(obs.components).size===obs.components.length&&obs.components.every(e=>r.elements.includes(e)),'hit elements');
 need(int(obs.depth,0,r.chain_depth_limit)&&int(obs.child_events,0,r.child_limit),'event budget');
 const state=expireStatuses(statusRules,obs.target_statuses,obs.tick);
 const ready=eventGapReady(statusRules,'reaction',obs.last_success_tick,obs.tick);
 if(!obs.hit||!obs.target_alive)return none('NO_LIVING_HIT');
 if(!ready)return none('TARGET_REACTION_GAP');
 // D09 Detail explicitly says no chains. D13 permits a bounded queue:
 // use the narrower local candidate until the discrepancy is resolved.
 if(obs.depth>0)return blocked('CHAIN_POLICY');
 const matches=r.reactions.filter(x=>obs.components.includes(x.element)&&state.active.some(s=>s.id===x.target_status));
 if(matches.length===0)return none('NO_MATCH');
 if(matches.length>1)return blocked('MULTIPLE_MATCH_ORDER_UNRESOLVED');
 if(obs.child_events>=r.child_limit)return blocked('CHILD_BUDGET');
 const q=matches[0],active=state.active.find(x=>x.id===q.target_status);
 const intent={kind:'reaction_candidate',reaction_id:q.id,element:q.element,tick:obs.tick,
  expected_status:{...active},expected_last_success_tick:obs.last_success_tick,expected_child_events:obs.child_events,
  consume_status_id:q.consume?q.target_status:null,multiplier:q.multiplier,
  extend_status:null,freeze:null,success_watermark_tick:obs.tick,child_increment:1};
 if(q.effect==='spread_burn'){
  // No pinned spread radius, recipient selection or inherited duration.
  // Do not consume cooldown or invent a secondary target.
  return freeze({kind:'blocked',reason:'SPREAD_GEOMETRY_DURATION_UNRESOLVED',reaction_id:q.id,max_targets:q.max_targets});
 }
 if(q.effect==='freeze'){
  need(Array.isArray(obs.cc_occupied_ticks),'freeze history');
  const budget=checkCcInterval(statusRules,obs.cc_occupied_ticks,obs.tick,q.duration_ticks);
  // Whether Wet is consumed or cooldown spent when CC is immune is open.
  // Block the entire plan rather than removing it speculatively.
  if(budget.kind==='blocked_cc_budget')return blocked('CC_BUDGET');
  intent.freeze={duration_ticks:q.duration_ticks,occupied_ticks:[...budget.occupied_ticks]};
 }
 if(q.effect==='extend_status'){
  const expires=active.expires_tick+q.duration_ticks;
  if(expires>r.max_ticks+100)return blocked('EXTENSION_BOUND');
  intent.extend_status={id:q.target_status,from_expires_tick:active.expires_tick,to_expires_tick:expires};
 }
 return freeze(intent);
}
