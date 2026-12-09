export function runNeedsCases(assert,r,checkpoint,settle){
 let direct=0;const eq=(a,b,m)=>{assert.equal(a,b,m);direct++;};
 const H=3600000,at=123456;
 const seg=(from,to,mode,size='small')=>({from_ms:from,to_ms:to,mode,size,proof:'trusted-needs-segment',no_feed_or_modifier_events:true,no_due_auto_feed:true});
 const run=(p,dt,mode,size)=>settle(r,checkpoint(r,p,at),[seg(at,at+dt,mode,size)],at+dt);
 const full={hunger:100,energy:100,health:100};
 const rested=run({hunger:60,energy:20,health:40},4*H,'rest');
 eq(rested.metrics.hunger_milli,56000,'rest hunger');eq(rested.metrics.energy_milli,80000,'rest energy');eq(rested.metrics.health_milli,60000,'rest health');
 for(const [size,loss] of [['small',2],['medium',3],['large',4]]){
  const p=run(full,H,'production',size);
  eq(p.metrics.hunger_milli,(100-loss)*1000,size);eq(p.metrics.energy_milli,95000,'production energy');
 }
 eq(run(full,H,'build','medium').metrics.energy_milli,94000,'build energy');
 const t=run({hunger:50,energy:20,health:40},1,'rest');
 eq(t.checkpoint.health_units,40*H+5,'inclusive first sample at 50');
 eq(run({hunger:50,energy:20,health:40},2,'rest').checkpoint.health_units,40*H+5,'no recovery below 50');
 const hungry=run({hunger:25,energy:60,health:40},1,'rest');
 eq(hungry.metrics.hunger_band,'hungry','exact fractional 25 crossing');eq(hungry.metrics.hunger_allows_new_job,false,'no new job');
 eq(run({hunger:10,energy:20,health:40},1,'rest').metrics.hunger_band,'conservation','below 10');
 eq(run({hunger:10,energy:20,health:40},2,'rest').checkpoint.health_units,40*H-1,'conservation next sample');
 const stop=run({hunger:100,energy:20,health:40},2,'build');
 eq(stop.reason,'WORK_STOP_REQUIRED','work cannot continue');eq(stop.at_ms,at+1,'stop timestamp');eq('checkpoint' in stop,false,'no partial checkpoint');
 const edge=run({hunger:100,energy:20,health:40},1,'build');
 eq(edge.metrics.energy_requires_stop,true,'exact stop at final sample');
 eq(run({hunger:10,energy:100,health:40},2,'production','large').at_ms,at+1,'conservation stop');
 eq(run({hunger:9,energy:100,health:40},1,'production').at_ms,at,'already conservation');
 eq(run({hunger:90,energy:19,health:40},1,'production').at_ms,at,'already exhausted');
 eq(run({hunger:90,energy:60,health:40},1,'rest').metrics.energy_meets_rotation_threshold,true,'rotation threshold');
 const famine=run({hunger:100,energy:20,health:100},168*H,'rest');
 eq(famine.metrics.hunger_milli,0,'7d hunger floor');eq(famine.metrics.energy_milli,100000,'energy cap');eq(famine.metrics.health_milli,30000,'health floor');
 const keep={hunger:37,energy:42,health:55},freeze=run(keep,168*H,'preserved');
 eq(freeze.metrics.hunger_milli,37000,'preserved hunger');eq(freeze.metrics.energy_milli,42000,'preserved energy');eq(freeze.metrics.health_milli,55000,'preserved health');
 const p=checkpoint(r,keep,at),a=at+H,b=a+168*H,c=b+H;
 const history=[seg(at,a,'rest'),seg(a,b,'preserved'),seg(b,c,'rest')];
 const total=settle(r,p,history,c);
 eq(total.metrics.hunger_milli,35000,'no catch-up');eq(total.metrics.energy_milli,72000,'rest around preservation');
 eq(total.metrics.health_milli,55000,'low hunger no recovery');
 eq(p.hunger_units,37*H,'input immutable');eq(Object.isFrozen(total.checkpoint),true,'frozen result');
 eq(JSON.stringify(settle(r,total.checkpoint,[],c).checkpoint),JSON.stringify(total.checkpoint),'same time retry');
 eq(settle(r,p,[],a).reason,'NONCONTIGUOUS_HISTORY','missing timeline');
 eq(settle(r,p,[seg(at+1,a,'rest')],a).reason,'NONCONTIGUOUS_HISTORY','gap');
 eq(settle(r,p,[seg(at,a,'rest'),seg(a-1,b,'rest')],b).reason,'NONCONTIGUOUS_HISTORY','overlap');
 eq(settle(r,p,[seg(at,a,'rest')],a-1).reason,'NONCONTIGUOUS_HISTORY','future segment');
 eq(settle(r,p,[{...seg(at,a,'rest'),no_due_auto_feed:false}],a).reason,'UNSUPPORTED_HISTORY','due auto-feed');
 eq(settle(r,p,[{...seg(at,a,'rest'),no_feed_or_modifier_events:false}],a).reason,'UNSUPPORTED_HISTORY','unknown modifier');
 eq(settle(r,p,[{...seg(at,a,'rest'),proof:'client'}],a).reason,'UNSUPPORTED_HISTORY','untrusted');
 eq(run(full,H,'combat').reason,'UNSUPPORTED_MODE','combat hunger unresolved');
 eq(run(full,H,'production','giant').reason,'UNKNOWN_SIZE','unknown size');
 assert.throws(()=>checkpoint(r,{...full,health:29},at),TypeError);direct++;
 assert.throws(()=>settle(r,p,[],at-1),TypeError);direct++;
 // Independent discrete oracle: one-ms steps across threshold boundaries,
 // not production code's segment splitter. Sample all 4 modes.
 let seed=123439;const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 const modes=['rest','production','build','preserved'],sizes=['small','medium','large'];
 let oracleChecks=0,partitionChecks=0;const modeCounts=[0,0,0,0];
 for(let i=0;i<1000;i++){
  const mi=(rand()>>>16)%4,mode=modes[mi],si=(rand()>>>16)%3,size=sizes[si],dt=1+rand()%250;
  const base=checkpoint(r,{hunger:50,energy:60,health:60},at);
  const h0=[0,10*H,25*H,50*H,100*H][(rand()>>>16)%5],e0=[0,20*H,60*H,100*H][(rand()>>>16)%4];
  const x={...base,hunger_units:Math.min(100*H,Math.max(0,h0+(rand()%201)-100)),energy_units:Math.min(100*H,Math.max(0,e0+(rand()%201)-100))};
  let h=x.hunger_units,e=x.energy_units,health=x.health_units,stopAt=null;
  const work=mi===1||mi===2,loss=work?si+2:mi===0?1:0,er=[15,-5,-6,0][mi];
  for(let j=0;j<dt;j++){
   if(work&&(h<10*H||e<20*H)){stopAt=at+j;break;}
   const hr=mi===0?(h>=50*H?5:h<10*H?-1:0):0;
   health=Math.max(30*H,Math.min(100*H,health+hr));h=Math.max(0,h-loss);e=Math.max(0,Math.min(100*H,e+er));
  }
  const out=settle(r,x,[seg(at,at+dt,mode,size)],at+dt);modeCounts[mi]++;
  if(stopAt!==null){assert.equal(out.reason,'WORK_STOP_REQUIRED');assert.equal(out.at_ms,stopAt);oracleChecks+=2;continue;}
  assert.equal(out.checkpoint.hunger_units,h);assert.equal(out.checkpoint.energy_units,e);assert.equal(out.checkpoint.health_units,health);oracleChecks+=3;
  const mid=at+rand()%dt,end=at+dt,first=mid===at?x:settle(r,x,[seg(at,mid,mode,size)],mid).checkpoint;
  const second=settle(r,first,[seg(mid,end,mode,size)],end);
  assert.equal(JSON.stringify(second.checkpoint),JSON.stringify(out.checkpoint));partitionChecks++;
 }
 for(const count of modeCounts){assert.equal(count>0,true);direct++;}
 // Long intervals and split invariance across the whole hunger spectrum.
 for(let i=0;i<500;i++){
  const x=checkpoint(r,{hunger:rand()%101,energy:rand()%101,health:30+rand()%71},at);
  const dt=1+rand()%(168*H),mid=at+rand()%dt,end=at+dt;
  const one=settle(r,x,[seg(at,end,'rest')],end);
  const first=mid===at?x:settle(r,x,[seg(at,mid,'rest')],mid).checkpoint;
  const two=settle(r,first,[seg(mid,end,'rest')],end);
  assert.equal(JSON.stringify(one.checkpoint),JSON.stringify(two.checkpoint));partitionChecks++;
 }
 return {direct,oracle_cases:1000,oracle_checks:oracleChecks,partition_checks:partitionChecks,mode_counts:modeCounts};
}
