// Local-review D06 health component. No gameplay admission, persistence or client input.
// A trusted adapter must prove every contiguous segment and settle all other biology
// (including hunger threshold crossings, care, roster moves and activity changes).
const HOUR_MS=3600000;
const integer=(x,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(x)&&x>=min&&x<=max;
const require=(ok,field)=>{if(!ok)throw new TypeError('Invalid health fixture: '+field);};
const blocked=reason=>Object.freeze({status:'blocked',reason});
export function compileNaturalHealth(manifest,loadCatalog){
 require(manifest.profile==='release_candidate'&&manifest.production_ready===false&&manifest.deployment_allowed===false&&manifest.feature_flags.P1===true,'profile');
 const b=loadCatalog('biology_rules').data,h=b.health,p=b.preserved_roster;
 require(b.death===false&&b.range[0]===0&&b.range[1]===100&&b.initial.health===100,'health range');
 require(h.conservation_delta_hour===-1&&h.minimum===30&&h.rest_recover_per_hour===5&&h.recover_min_hunger===50&&h.combat_min===40,'CURRENT health');
 require(p.policy_id==='ROSTER_V1'&&p.freeze.includes('health')&&p.rest_recovery===false&&p.settle_at_entry===true&&p.reset_last_evaluated_at_on_exit===true,'preservation');
 return Object.freeze({min_units:h.minimum*HOUR_MS,max_units:b.range[1]*HOUR_MS,
  combat_min_units:h.combat_min*HOUR_MS,recovery_min_hunger:h.recover_min_hunger,
  recovery_per_hour:h.rest_recover_per_hour,conservation_per_hour:h.conservation_delta_hour});
}
// Exact health unit = 1/3,600,000 point (local internal representation).
// For every millisecond the change in units equals the points/hour rate.
// Store units, not the rounded projection. Rounding is display-only.
export function healthCheckpoint(r,healthPoints,atMs){
 require(integer(healthPoints*HOUR_MS,r.min_units,r.max_units)&&typeof healthPoints==='number','health');
 require(integer(atMs),'timestamp');
 return Object.freeze({as_of_ms:atMs,health_units:healthPoints*HOUR_MS});
}
function project(r,checkpoint){
 return Object.freeze({checkpoint:Object.freeze(checkpoint),
  health_milli:Math.floor(checkpoint.health_units/3600),
  meets_combat_health:checkpoint.health_units>=r.combat_min_units});
}
// Mode is evidence about the WHOLE interval, not inferred from endpoint hunger.
// The fixture proof is not authentication. Caller must split at every real
// transition. Never pass untrusted request fields as evidence. No combat HP.
export function settleHealth(r,prior,segments,asOfMs){
 require(prior&&integer(prior.as_of_ms)&&integer(prior.health_units,r.min_units,r.max_units),'checkpoint');
 require(integer(asOfMs)&&asOfMs>=prior.as_of_ms&&Array.isArray(segments),'timeline');
 let cursor=prior.as_of_ms,units=BigInt(prior.health_units);
 const min=BigInt(r.min_units),max=BigInt(r.max_units);
 for(const s of segments){
  require(s&&integer(s.from_ms)&&integer(s.to_ms)&&s.to_ms>s.from_ms,'segment timestamps');
  if(s.from_ms!==cursor||s.to_ms>asOfMs)return blocked('NONCONTIGUOUS_HISTORY');
  if(s.proof!=='trusted-health-segment'||s.other_health_modifiers!==false)return blocked('UNSUPPORTED_HISTORY');
  let rate;
  switch(s.mode){
   case 'active_rest_fed': rate=r.recovery_per_hour;break;
   case 'active_nonconservation_no_recovery': rate=0;break;
   case 'active_conservation': rate=r.conservation_per_hour;break;
   case 'preserved': rate=0;break;
   default:return blocked('UNSUPPORTED_MODE');
  }
  units+=BigInt(s.to_ms-s.from_ms)*BigInt(rate);
  units=units<min?min:units>max?max:units;
  cursor=s.to_ms;
 }
 if(cursor!==asOfMs)return blocked('NONCONTIGUOUS_HISTORY');
 return Object.freeze({status:'projected',...project(r,{as_of_ms:cursor,health_units:Number(units)})});
}
