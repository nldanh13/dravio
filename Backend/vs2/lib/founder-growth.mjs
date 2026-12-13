// Local-review, pure, restricted founder growth calculator.
// NOT a general biology evaluator or database settlement. A trusted adapter
// must prove the complete idle history and validate the prior checkpoint.
// A blocked result has no replacement state, no rewards and no side effects.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const require=(ok,field)=>{if(!ok)throw new TypeError('Invalid founder growth fixture: '+field);};
const blocked=reason=>Object.freeze({status:'blocked',reason});
const floor=(n,d)=>n/d;
const milliPerHour=3600000n;
export function compileFounderGrowth(manifest,loadCatalog){
 require(manifest.profile==='release_candidate'&&manifest.production_ready===false&&manifest.deployment_allowed===false,'profile');
 const b=loadCatalog('biology_rules').data;
 const d=loadCatalog('dragons').data.find(x=>x.id==='DRG_001');
 require(d&&manifest.feature_flags[d.feature]===true&&d.source==='tutorial'&&d.size==='small','founder');
 require(b.death===false&&b.initial.hunger===100&&b.initial.health===100&&b.initial.energy===100,'initial values');
 require(d.founder_biology.hunger===100&&d.founder_biology.health===100&&d.founder_biology.energy===100&&d.founder_biology.age_seconds===0,'founder biology');
 const age=b.age_duration_seconds[d.size];
 require(int(age.baby,1)&&int(age.juvenile,1)&&d.growth_seconds.juvenile===age.baby&&
  d.growth_seconds.adult_after_juvenile===age.juvenile&&d.growth_seconds.adult_total===age.baby+age.juvenile,'growth durations');
 require(b.growth.well_fed_fraction===0.1&&b.growth.speedup_max_fraction===0.5&&b.growth.stage_transition_requires_server_tick===true,'growth reduction');
 require(b.hunger_loss_per_hour.idle===1&&b.health.recover_min_hunger<=75&&b.health.rest_recover_per_hour>0&&b.energy_delta_per_hour.rest>0&&b.auto_feed.trigger_hunger_below<75,'idle well-fed assumptions');
 require(b.age_activity.baby.combat===0&&b.age_activity.juvenile.combat===0.75&&b.age_activity.adult.combat===1,'combat age gate');
 // D06 detail §5.1: full-stage hunger >=75 -> 10% shorter duration.
 // Exact millis; no rounding of the stage transition.
 return Object.freeze({species_id:d.id,base_baby_ms:age.baby*1000,base_juvenile_ms:age.juvenile*1000,
  baby_ms:age.baby*900,juvenile_ms:age.juvenile*900,well_fed_milli:75000,
  full_milli:100000,idle_loss_milli_per_hour:b.hunger_loss_per_hour.idle*1000,
  tutorial_checkpoint_limit_ms:(b.initial.hunger-75)*3600000/b.hunger_loss_per_hour.idle});
}
function loss(r,elapsed){
 return BigInt(elapsed)*BigInt(r.idle_loss_milli_per_hour);
}
function wellFed(r,elapsed){
 // Compare exact fractional satiety before projecting a display integer.
 return loss(r,elapsed)<=BigInt(r.full_milli-r.well_fed_milli)*milliPerHour;
}
function satiety(r,elapsed,initialLoss){
 // Match existing tutorial subtract-floor watermark convention. All times
 // measured from birth or proven full feed, not accumulated rounded ticks.
 return r.full_milli-Number(floor(initialLoss+loss(r,elapsed),milliPerHour));
}
function stageAt(r,elapsed){
 return elapsed<r.baby_ms?'baby':elapsed<r.baby_ms+r.juvenile_ms?'juvenile':'adult';
}
// Proof is supplied only by an eventual trusted history/DB adapter, never
// a client request. Scope: born full, continuously idle active founder;
// one TUT010 full feed and optionally a verified manual feed checkpoint, no other
// biology events, research/catalyst/other modifiers. The local feed rule
// and checkpoint constraints need adapter verification. No assertion here
// can establish provenance. Refuse any gap outside this narrow history.
export function projectIdleFounder(r,history,prior,asOfMs){
 require(history&&prior&&int(asOfMs)&&int(history.born_at_ms)&&int(history.first_feed_at_ms)&&int(prior.as_of_ms),'timestamps');
 const born=history.born_at_ms,feed=history.first_feed_at_ms,prev=prior.as_of_ms;
 require(feed>=born&&prev>=feed&&asOfMs>=prev,'monotonic history');
 if(history.species_id!==r.species_id||history.proof!=='idle-active-founder-only'||history.tutorial_completed!==11||
   history.other_growth_modifiers!==false||history.other_biology_events!==false||
   history.first_feed_full!==true||feed-born>r.tutorial_checkpoint_limit_ms)
   return blocked('UNSUPPORTED_HISTORY');
 if(!wellFed(r,feed-born)||!wellFed(r,asOfMs-feed))return blocked('WELL_FED_INTERVAL_UNPROVEN');
 // Manual feeds can only add hunger. Their exact remainder uses 3,600,000
 // units per milli-point, the same denominator as the absolute idle loss.
 const anchor=history.manual_checkpoint;
 const from=anchor?anchor.at:feed;
 const full=BigInt(r.full_milli)*milliPerHour;
 if(anchor&&(!int(from,feed,prev)||!int(anchor.after,0,Number(full))||
    BigInt(anchor.after)<full-loss(r,from-feed)))return blocked('UNSUPPORTED_HISTORY');
 const deficit=anchor?full-BigInt(anchor.after):0n;
 const expectedStage=stageAt(r,prev-born);
 if(prior.age!==expectedStage||prior.satiety_milli!==satiety(r,prev-from,deficit)||
    prior.energy_milli!==r.full_milli||prior.health_milli!==r.full_milli||
    !int(prior.level,2,64)||prior.activity!=='idle'||prior.active!==true)
   return blocked('CHECKPOINT_MISMATCH');
 const age=stageAt(r,asOfMs-born);
 // Only one elapsed-time calculation; transitions are reported in order, even
 // if one read crosses both. Persisting either event requires separate
 // authoritative claim/revision logic (not provided).
 const transitions=[];
 for(const [offset,from,to] of [[r.baby_ms,'baby','juvenile'],[r.baby_ms+r.juvenile_ms,'juvenile','adult']]){
   if(prev-born<offset&&asOfMs-born>=offset)transitions.push(Object.freeze({from,to,at_ms:born+offset}));
 }
 return Object.freeze({status:'projected',snapshot:Object.freeze({...prior,as_of_ms:asOfMs,age,
    satiety_milli:satiety(r,asOfMs-from,deficit)}),transitions:Object.freeze(transitions)});
}
