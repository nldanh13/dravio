export function runStatusCases(assert,r,api){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const init=api.initialStatuses,apply=(s,t,id,cc=null)=>api.applyStatus(r,s,t,id,cc);
 eq(r.statuses.length,9,'all statuses');eq(r.cc_budget_ticks,30,'CC budget');eq(r.cc_window_ticks,100,'CC window');
 const b=apply(init(),0,'STS_001');
 eq(b.kind,'applied','burn');eq(b.state.active[0].expires_tick,30,'burn expiry');
 eq(api.statusTerms(r,b.state,29).terms[0].value,2,'burn 2 percent/s');
 eq(api.expireStatuses(r,b.state,30).active.length,0,'expire at exact tick');
 const fresh=apply(b.state,20,'STS_001');
 eq(fresh.kind,'refreshed','refresh');eq(fresh.state.active.length,1,'no magnitude stack');
 eq(fresh.state.active[0].expires_tick,50,'refreshed expiry');eq(b.state.active[0].expires_tick,30,'immutable original');
 const slow=apply(fresh.state,20,'STS_003');
 const wet=apply(slow.state,20,'STS_005');
 eq(api.statusTerms(r,wet.state,20).terms.length,3,'distinct terms');
 eq(api.statusTerms(r,wet.state,20).terms.find(x=>x.id==='STS_003').value,-20,'heavy');
 eq(api.statusTerms(r,wet.state,20).terms.find(x=>x.id==='STS_005').value,-10,'wet');
 eq(api.removeStatus(r,wet.state,20,'STS_005').state.active.length,2,'consume one');
 eq(api.removeStatus(r,wet.state,20,'STS_009').kind,'absent','no effect absent');
 for(const id of ['STS_004','STS_007']){
  const a=apply(init(),0,id);eq(a.kind,'instant_intent',id);eq(a.state.active.length,0,'not persistent');
 }
 const root=apply(init(),0,'STS_002',[]);
 eq(root.kind,'applied','root');eq(api.statusTerms(r,root.state,0).movement_rooted,true,'root moves only');
 eq(api.statusTerms(r,root.state,10).movement_rooted,false,'root expired');
 eq(api.checkCcInterval(r,Array.from({length:30},(_,i)=>i),30,10).kind,'blocked_cc_budget','budget exhausted');
 eq(api.checkCcInterval(r,Array.from({length:30},(_,i)=>i),100,10).kind,'cc_interval_candidate','rolling expiry');
 eq(api.checkCcInterval(r,Array.from({length:30},(_,i)=>i),20,10).occupied_ticks.length,30,'overlap union');
 eq(apply(init(),30,'STS_002',Array.from({length:30},(_,i)=>i)).kind,'blocked_cc_budget','root budget denied');
 eq(api.eventGapReady(r,'status',0,29),false,'source gap');eq(api.eventGapReady(r,'status',0,30),true,'source ready');
 eq(api.eventGapReady(r,'reaction',0,19),false,'reaction gap');eq(api.eventGapReady(r,'reaction',0,20),true,'reaction ready');
 eq(api.eventGapReady(r,'status',null,0),true,'first event');
 eq(apply({tick:10,active:[{id:'STS_003',expires_tick:40}]},10,'STS_003').kind,'blocked_extended_refresh','do not shorten extended');
 eq(Object.isFrozen(wet.state.active[0]),true,'frozen');
 for(const fn of [()=>apply(init(),0,'STS_999'),()=>apply(init(),0,'STS_002'),()=>apply(init(),0,'STS_001',[]),
  ()=>api.expireStatuses(r,b.state,1800),()=>api.eventGapReady(r,'status',11,10),
  ()=>api.checkCcInterval(r,[1,1],2,10),()=>api.checkCcInterval(r,[],0,0)]){
   assert.throws(fn,TypeError);n++;
 }
 for(const s of r.statuses){
  const a=apply(init(),1,s.id,s.effect==='root'?[]:null);
  if(s.duration_ticks){eq(a.state.active[0].expires_tick,1+s.duration_ticks,'catalog expiry');eq(api.expireStatuses(r,a.state,1+s.duration_ticks).active.length,0,'catalog removal');}
  else eq(a.kind,'instant_intent','catalog instant');
 }
 // Independent brute force rolling-window oracle over randomized traces.
 let seed=0x81efab19;const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 let accepted=0,rejected=0;
 for(let i=0;i<1000;i++){
  const occupied=[...new Set(Array.from({length:rand()%50},()=>rand()%240))];
  const tick=rand()%240,len=1+rand()%15;
  const union=new Set(occupied);for(let t=tick;t<tick+len;t++)union.add(t);
  let valid=true;
  for(let start=0;start<255;start++){
   let total=0;for(const t of union)if(t>=start&&t<start+100)total++;
   if(total>30){valid=false;break;}
  }
  const out=api.checkCcInterval(r,occupied,tick,len);
  assert.equal(out.kind,valid?'cc_interval_candidate':'blocked_cc_budget');
  if(valid){accepted++;assert.equal(out.occupied_ticks.length,union.size);}else rejected++;
 }
 assert.ok(accepted>0&&rejected>0);
 return {assertions:n,cc_oracle_cases:1000,accepted,rejected};
}
