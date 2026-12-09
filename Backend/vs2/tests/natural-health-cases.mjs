export function runHealthCases(assert,r,checkpoint,settle){
 let n=0;const eq=(a,b,msg)=>{assert.equal(a,b,msg);n++;};
 const H=3600000,at=1000000;
 const segment=(from,to,mode)=>({from_ms:from,to_ms:to,mode,proof:'trusted-health-segment',other_health_modifiers:false});
 const run=(hp,duration,mode)=>settle(r,checkpoint(r,hp,at),[segment(at,at+duration,mode)],at+duration);
 eq(r.min_units,30*H,'floor');eq(r.max_units,100*H,'cap');eq(r.combat_min_units,40*H,'combat threshold');
 eq(r.recovery_min_hunger,50,'recovery hunger rule');
 eq(run(50,H,'active_rest_fed').health_milli,55000,'rest gain');
 eq(run(95,2*H,'active_rest_fed').health_milli,100000,'cap');
 eq(run(40,H,'active_conservation').health_milli,39000,'conservation loss');
 eq(run(100,168*H,'active_conservation').health_milli,30000,'seven days no death');
 eq(run(30,H,'active_conservation').health_milli,30000,'no below minimum');
 eq(run(39,719999,'active_rest_fed').meets_combat_health,false,'before combat threshold');
 eq(run(39,720000,'active_rest_fed').meets_combat_health,true,'exact combat threshold');
 eq(run(40,1,'active_conservation').meets_combat_health,false,'fraction below combat threshold');
 eq(run(40,1,'active_conservation').health_milli,39999,'display floor only');
 eq(run(67,168*H,'preserved').health_milli,67000,'no preserved recovery');
 eq(run(67,168*H,'active_nonconservation_no_recovery').health_milli,67000,'no recovery outside rest');
 eq(run(50,1,'active_rest_fed').checkpoint.health_units,50*H+5,'retain fractional units');
 const p=checkpoint(r,50,at);
 const modes=['active_rest_fed','active_conservation','active_nonconservation_no_recovery','preserved'];
 const a=at+H,b=a+168*H,c=b+2*H;
 const history=[segment(at,a,modes[0]),segment(a,b,modes[3]),segment(b,c,modes[1])];
 const mixed=settle(r,p,history,c);
 eq(mixed.health_milli,53000,'mixed timeline');eq(mixed.checkpoint.as_of_ms,c,'watermark');
 eq(p.health_units,50*H,'no input mutation');
 eq(Object.isFrozen(mixed.checkpoint),true,'immutable checkpoint');
 eq(settle(r,mixed.checkpoint,[],c).checkpoint.health_units,mixed.checkpoint.health_units,'same watermark');
 eq(settle(r,p,[],at+1).reason,'NONCONTIGUOUS_HISTORY','missing history');
 eq(settle(r,p,[segment(at+1,a,modes[0])],a).reason,'NONCONTIGUOUS_HISTORY','gap');
 eq(settle(r,p,[segment(at,a,modes[0]),segment(a-1,c,modes[1])],c).reason,'NONCONTIGUOUS_HISTORY','overlap');
 eq(settle(r,p,[segment(at,a,modes[0])],a-1).reason,'NONCONTIGUOUS_HISTORY','future history');
 eq(settle(r,p,[segment(at,a,'unknown')],a).reason,'UNSUPPORTED_MODE','unknown activity');
 const denied=settle(r,p,[segment(at,a,modes[0]),{...segment(a,c,modes[1]),proof:'client'}],c);
 eq(denied.reason,'UNSUPPORTED_HISTORY','untrusted interval');eq('checkpoint' in denied,false,'no partial result');
 eq(settle(r,p,[{...segment(at,a,modes[0]),other_health_modifiers:true}],a).reason,'UNSUPPORTED_HISTORY','modifiers blocked');
 assert.throws(()=>checkpoint(r,29,at),TypeError);n++;
 assert.throws(()=>checkpoint(r,101,at),TypeError);n++;
 assert.throws(()=>settle(r,p,[],at-1),TypeError);n++;
 assert.throws(()=>settle(r,p,[segment(at,at,modes[0])],at),TypeError);n++;
 assert.throws(()=>settle(r,{...p,health_units:NaN},[],at),TypeError);n++;
 // Independent exact oracle with points/hour expressed as rational whole-point
 // numerators. Split all four modes at a random millisecond, including clamps.
 let seed=278926;const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 const rates=[5,-1,0,0];
 let partition=0;const modeCounts=[0,0,0,0];
 for(let i=0;i<1000;i++){
  const init=30+rand()%71,duration=1+rand()%(200*H),mode=(rand()>>>16)%4,mid=at+rand()%duration,end=at+duration;
  const p=checkpoint(r,init,at),one=settle(r,p,[segment(at,end,modes[mode])],end);
  const start=mid===at?p:settle(r,p,[segment(at,mid,modes[mode])],mid).checkpoint;
  const two=settle(r,start,[segment(mid,end,modes[mode])],end);
  const oracle=Math.min(100*H,Math.max(30*H,init*H+duration*rates[mode]));
  assert.equal(one.checkpoint.health_units,oracle);
  assert.equal(two.checkpoint.health_units,oracle);
  assert.equal(one.meets_combat_health,oracle>=40*H);
  partition+=3;modeCounts[mode]++;
 }
 // Mixed sequences, independent clamping after each interval.
 let mixedAssertions=0;
 for(let i=0;i<200;i++){
  const init=30+rand()%71;let cursor=at,oracle=init*H;const history=[];
  for(let j=0;j<20;j++){
   const mode=(rand()>>>16)%4,dt=1+rand()%(24*H);
   history.push(segment(cursor,cursor+dt,modes[mode]));cursor+=dt;
   oracle=Math.max(30*H,Math.min(100*H,oracle+rates[mode]*dt));
  }
  const projected=settle(r,checkpoint(r,init,at),history,cursor);
  assert.equal(projected.checkpoint.health_units,oracle);mixedAssertions++;
  assert.equal(projected.health_milli,Math.floor(oracle/3600));mixedAssertions++;
 }
 for(const count of modeCounts){assert.equal(count>0,true);n++;}
 return {direct:n,partition_cases:1000,partition_assertions:partition,mode_counts:modeCounts,mixed_histories:200,mixed_assertions:mixedAssertions};
}
