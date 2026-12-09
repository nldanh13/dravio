export function runCastCases(assert,r,api){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const initial=()=>api.initialCastClock(r,[{id:'SKL_004',level:1},{id:'SKL_001',level:5}]);
 const step=(s,t,valid=[],commit=null,cc=false,alive=true)=>api.stepCastClock(r,s,{tick:t,valid_start_ids:valid,commit_valid:commit,hard_cc:cc,alive});
 const run=(s,end,observe)=>{const events=[];for(let t=s.last_tick+1;t<=end;t++){
  const x=observe(s,t);assert.equal(x.kind,'advanced');s=x.state;events.push(...x.events);
 }return {s,events};};
 eq(r.tick_hz,10,'tick');eq(r.max_ticks,1800,'duration');eq(r.active.length,39,'active count');eq(r.basic.length,6,'basic count');
 eq(r.basic[0].windup_ticks,4,'basic windup');eq(r.basic[0].interval_ticks,20,'basic interval');
 let x=step(initial(),0,['SKL_001','SKL_004']);eq(x.state.cast.id,'SKL_004','order');
 eq(x.state.cast.commit_tick,5,'windup');eq(x.state.cast.end_tick,10,'execution end');
 let p=run(x.state,10,(s,t)=>step(s,t,[],t===5?true:null));
 eq(p.events.filter(e=>e.kind==='effect_intent').length,1,'one effect');
 eq(p.s.slots[0].ready_tick,210,'full cooldown');eq(p.s.slots[1].ready_tick,0,'unrelated untouched');
 let q=run(p.s,209,(s,t)=>step(s,t,['SKL_004']));
 eq(q.events.length,0,'not early');eq(step(q.s,210,['SKL_004']).state.cast.id,'SKL_004','exact ready');
 p=run(x.state,10,(s,t)=>step(s,t,[],t===5?false:null));
 eq(p.events.filter(e=>e.kind==='effect_intent').length,0,'invalid commit');
 eq(p.events.filter(e=>e.kind==='skip_effect').length,1,'skip once');eq(p.s.slots[0].ready_tick,110,'half cooldown');
 const i=step(x.state,1,[],null,true);
 eq(i.state.cast,null,'interrupted');eq(i.state.slots[0].ready_tick,101,'half from interrupt');eq(i.events[0].kind,'interrupted','event');
 const pre=run(x.state,4,(s,t)=>step(s,t)).s;
 eq(step(pre,5,[],true,true).kind,'blocked_same_tick_order','coincident order blocked');
 const death=step(x.state,1,[],null,false,false);
 eq(death.state.dead,true,'death');eq(death.state.cast,null,'death cancels');
 assert.throws(()=>step(death.state,2),TypeError);n++;
 eq(step(initial(),0,[]).state.cast,null,'no target');eq(step(initial(),0,['SKL_001'],null,true).state.cast,null,'controlled');
 eq(step(initial(),0,['SKL_001']).state.cast.id,'SKL_001','next valid priority');
 assert.throws(()=>step(initial(),1),TypeError);n++;assert.throws(()=>step(pre,5),TypeError);n++;
 assert.throws(()=>step(initial(),0,['SKL_999']),TypeError);n++;
 assert.throws(()=>api.initialCastClock(r,[{id:'SKL_002',level:1}]),TypeError);n++;
 assert.throws(()=>api.initialCastClock(r,[{id:'SKL_004',level:6}]),TypeError);n++;
 let schedules=0;
 for(const rule of r.active)for(let level=1;level<=5;level++)for(const valid of [true,false]){
  let s=api.initialCastClock(r,[{id:rule.id,level}]);s=step(s,0,[rule.id]).state;
  const end=s.cast.end_tick,commit=s.cast.commit_tick;
  const out=run(s,end,(st,t)=>step(st,t,[],t===commit?valid:null));
  assert.equal(out.events.filter(e=>e.kind==='effect_intent').length,valid?1:0);
  assert.equal(out.s.slots[0].ready_tick,end+(valid?rule.cooldown_ticks:rule.half_cooldown_ticks)[level-1]);
  assert.equal(Object.isFrozen(out.s.slots[0]),true);schedules++;
 }
 return {assertions:n,schedules};
}
