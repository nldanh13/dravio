// D06 local candidate: exact needs for trusted contiguous rest, production,
// build and preserved intervals. No wallet/XP, job mutation, auto-care,
// growth, combat admission or persistence. Millisecond sampling is local only.
import { compileNaturalHealth,settleHealth } from './natural-health.mjs';
const H=3600000;
const int=(x,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(x)&&x>=min&&x<=max;
const require=(ok,field)=>{if(!ok)throw new TypeError('Invalid needs fixture: '+field);};
const blocked=(reason,at_ms)=>Object.freeze(at_ms===undefined?{status:'blocked',reason}:{status:'blocked',reason,at_ms});
export function compileDragonNeeds(manifest,loadCatalog){
 const health=compileNaturalHealth(manifest,loadCatalog),b=loadCatalog('biology_rules').data;
 const h=b.hunger_loss_per_hour,e=b.energy_delta_per_hour,band=b.hunger_bands;
 require(h.idle===1&&h.small===2&&h.medium===3&&h.large===4,'hunger rates');
 require(e.rest===15&&e.production===-5&&e.build===-6,'energy rates');
 require(band.length===3&&band[0].min===25&&band[0].max===100&&band[0].new_job===true&&band[0].work_efficiency===1&&
  band[1].min===10&&band[1].max===24&&band[1].new_job===false&&band[1].work_efficiency===0.5&&
  band[2].min===0&&band[2].max===9&&band[2].new_job===false&&band[2].work_efficiency===0,'hunger bands');
 require(b.energy_stop_below===20&&b.auto_rotation_min_energy===60&&b.preserved_roster.freeze.includes('hunger')&&
  b.preserved_roster.freeze.includes('energy')&&b.preserved_roster.auto_feed===false,'thresholds and preservation');
 return Object.freeze({health,max_units:100*H,hunger:Object.freeze({...h}),energy:Object.freeze({rest:e.rest,production:e.production,build:e.build}),
  normal_units:band[0].min*H,conservation_units:band[1].min*H,stop_energy_units:b.energy_stop_below*H,
  rotation_units:b.auto_rotation_min_energy*H});
}
export function needsCheckpoint(r,points,atMs){
 require(points&&int(points.hunger,0,100)&&int(points.energy,0,100)&&int(points.health,r.health.min_units/H,100)&&int(atMs),'initial checkpoint');
 return Object.freeze({as_of_ms:atMs,hunger_units:points.hunger*H,energy_units:points.energy*H,health_units:points.health*H});
}
function advance(units,rate,dt,max){
 const v=BigInt(units)+BigInt(rate)*BigInt(dt);
 return Number(v<0n?0n:v>BigInt(max)?BigInt(max):v);
}
// First sampled millisecond strictly below threshold. Infinity if not falling.
function belowAfter(units,threshold,loss){
 if(units<threshold)return 0;
 return loss===0?Infinity:Math.floor((units-threshold)/loss)+1;
}
function metrics(r,p){
 const h=p.hunger_units,e=p.energy_units;
 return Object.freeze({hunger_milli:Math.floor(h/3600),energy_milli:Math.floor(e/3600),health_milli:Math.floor(p.health_units/3600),
  hunger_band:h<r.conservation_units?'conservation':h<r.normal_units?'hungry':'normal',
  hunger_work_efficiency:h<r.conservation_units?0:h<r.normal_units?0.5:1,
  hunger_allows_new_job:h>=r.normal_units,energy_requires_stop:e<r.stop_energy_units,
  energy_meets_rotation_threshold:e>=r.rotation_units,meets_combat_health:p.health_units>=r.health.combat_min_units});
}
// Each interval must be proven by a trusted adapter to have no omitted
// feeding, growth/modifier or job changes. In a work interval a mandatory
// stop cannot be crossed except at its final sample. Caller must settle
// job/producer state at that boundary before supplying a following interval.
export function settleDragonNeeds(r,prior,segments,asOfMs){
 require(prior&&int(prior.as_of_ms)&&int(prior.hunger_units,0,r.max_units)&&int(prior.energy_units,0,r.max_units)&&
  int(prior.health_units,r.health.min_units,r.health.max_units),'checkpoint');
 require(int(asOfMs)&&asOfMs>=prior.as_of_ms&&Array.isArray(segments),'timeline');
 let p={...prior},cursor=prior.as_of_ms;
 for(const s of segments){
  require(s&&int(s.from_ms)&&int(s.to_ms)&&s.to_ms>s.from_ms,'segment timestamps');
  if(s.from_ms!==cursor||s.to_ms>asOfMs)return blocked('NONCONTIGUOUS_HISTORY');
  if(s.proof!=='trusted-needs-segment'||s.no_feed_or_modifier_events!==true||s.no_due_auto_feed!==true)return blocked('UNSUPPORTED_HISTORY');
  const mode=s.mode,dt=s.to_ms-cursor,work=mode==='production'||mode==='build',rest=mode==='rest';
  if(!work&&!rest&&mode!=='preserved')return blocked('UNSUPPORTED_MODE');
  if(work&&!['small','medium','large'].includes(s.size))return blocked('UNKNOWN_SIZE');
  const loss=work?r.hunger[s.size]:rest?r.hunger.idle:0,rate=work||rest?r.energy[mode]:0;
  if(work){
   const stop=Math.min(belowAfter(p.hunger_units,r.conservation_units,loss),belowAfter(p.energy_units,r.stop_energy_units,-rate));
   if(stop<dt)return blocked('WORK_STOP_REQUIRED',cursor+stop);
  }
  const hs=[];
  const add=(a,b,mode)=>{if(b>a)hs.push({from_ms:cursor+a,to_ms:cursor+b,mode,proof:'trusted-health-segment',other_health_modifiers:false});};
  if(rest){
   // Split at first sample below 50 and 10. At equality the previous
   // rate still applies for one millisecond (local sampling convention).
   const fed=Math.min(dt,belowAfter(p.hunger_units,r.health.recovery_min_hunger*H,loss));
   const conserved=Math.min(dt,belowAfter(p.hunger_units,r.conservation_units,loss));
   add(0,fed,'active_rest_fed');add(fed,conserved,'active_nonconservation_no_recovery');add(conserved,dt,'active_conservation');
  }else add(0,dt,work?'active_nonconservation_no_recovery':'preserved');
  const health=settleHealth(r.health,{as_of_ms:cursor,health_units:p.health_units},hs,s.to_ms);
  if(health.status!=='projected')return blocked('HEALTH_HISTORY_BLOCKED');
  p={as_of_ms:s.to_ms,hunger_units:advance(p.hunger_units,-loss,dt,r.max_units),energy_units:advance(p.energy_units,rate,dt,r.max_units),health_units:health.checkpoint.health_units};
  cursor=s.to_ms;
 }
 if(cursor!==asOfMs)return blocked('NONCONTIGUOUS_HISTORY');
 // Metrics describe needs only. They never grant permission for a job,
 // feeding, roster move or battle (including for preserved dragons).
 const checkpoint=Object.freeze({as_of_ms:cursor,hunger_units:p.hunger_units,energy_units:p.energy_units,health_units:p.health_units});
 return Object.freeze({status:'projected',checkpoint,metrics:metrics(r,checkpoint)});
}
