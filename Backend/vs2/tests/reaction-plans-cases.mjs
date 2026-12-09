export function runReactionCases(assert,r,s,plan){
 let n=0;const eq=(a,b,label)=>{assert.equal(a,b,label);n++;};
 const fixture=(element,id,tick=0,extra={})=>({tick,hit:true,target_alive:true,components:[element],depth:0,child_events:0,
  target_statuses:{tick:0,active:[{id,expires_tick:40}]},last_success_tick:null,cc_occupied_ticks:[],...extra});
 const run=(element,id,tick=0,extra={})=>plan(r,s,fixture(element,id,tick,extra));
 eq(r.reactions.length,6,'all six');
 const shock=run('lightning','STS_005');
 eq(shock.reaction_id,'REA_001','shock');eq(shock.multiplier.numerator,13,'shock multiplier');
 eq(shock.multiplier.denominator,10,'rational');eq(shock.consume_status_id,null,'wet retained');
 const ice=run('ice','STS_005');
 eq(ice.reaction_id,'REA_002','freeze');eq(ice.freeze.duration_ticks,10,'freeze 1s');
 eq(ice.freeze.occupied_ticks.length,10,'CC interval');eq(ice.consume_status_id,'STS_005','consume wet');
 eq(run('ice','STS_005',30,{cc_occupied_ticks:Array.from({length:30},(_,i)=>i)}).reason,'CC_BUDGET','freeze budget');
 const spread=run('wind','STS_001');
 eq(spread.reason,'SPREAD_GEOMETRY_DURATION_UNRESOLVED','spread withheld');eq(spread.max_targets,1,'spread target cap');
 eq(spread.success_watermark_tick,undefined,'blocked no success');
 const mud=run('water','STS_003');
 eq(mud.reaction_id,'REA_004','mud');eq(mud.extend_status.from_expires_tick,40,'old expiry');
 eq(mud.extend_status.to_expires_tick,60,'two seconds extend');eq(mud.consume_status_id,null,'heavy retained');
 for(const [el,id,rid] of [['light','STS_009','REA_005'],['dark','STS_008','REA_006']]){
  const p=run(el,id);eq(p.reaction_id,rid,'void');eq(p.multiplier.numerator,12,'void multiplier');eq(p.consume_status_id,id,'consume');
 }
 eq(run('fire','STS_005').reason,'NO_MATCH','wrong element');
 eq(run('lightning','STS_005',40).reason,'NO_MATCH','expired exact boundary');
 eq(run('lightning','STS_005',0,{hit:false}).reason,'NO_LIVING_HIT','miss');
 eq(run('lightning','STS_005',0,{target_alive:false}).reason,'NO_LIVING_HIT','dead target');
 eq(run('lightning','STS_005',19,{last_success_tick:0}).reason,'TARGET_REACTION_GAP','one per 2s');
 eq(run('lightning','STS_005',20,{last_success_tick:0}).reaction_id,'REA_001','exact next gap');
 eq(run('lightning','STS_005',0,{components:[]}).reason,'NO_MATCH','neutral');
 eq(run('lightning','STS_005',0,{depth:1}).reason,'CHAIN_POLICY','no reaction chain');
 eq(run('lightning','STS_005',0,{child_events:32}).reason,'CHILD_BUDGET','32 cap');
 eq(run('lightning','STS_005',0,{child_events:31}).child_increment,1,'last child slot');
 eq(run('lightning','STS_005',0,{components:['lightning','ice']}).reason,'MULTIPLE_MATCH_ORDER_UNRESOLVED','two simultaneous reactions');
 eq(run('lightning','STS_005',0,{components:['lightning','wood']}).reaction_id,'REA_001','one matching component');
 eq(Object.isFrozen(ice.freeze.occupied_ticks),true,'immutable CC intent');
 eq(shock.expected_status.expires_tick,40,'snapshot expiry');
 eq(shock.success_watermark_tick,0,'proposed watermark');
 const original=fixture('water','STS_003');
 const before=JSON.stringify(original);plan(r,s,original);eq(JSON.stringify(original),before,'unchanged input');
 for(const f of [()=>run('bad','STS_005'),()=>run('ice','STS_005',0,{components:['ice','ice']}),
  ()=>run('ice','STS_005',0,{last_success_tick:1}),()=>run('ice','STS_005',0,{cc_occupied_ticks:null}),
  ()=>run('ice','STS_005',0,{child_events:33}),()=>run('ice','STS_005',1800)]){
  assert.throws(f,TypeError);n++;
 }
 // Matrix over all 9 elements and 7 persistent statuses; instantaneous
 // statuses cannot exist in a pre-hit view. Independent explicit oracle.
 const expected={'lightning:STS_005':'REA_001','ice:STS_005':'REA_002','wind:STS_001':'SPREAD_GEOMETRY_DURATION_UNRESOLVED','water:STS_003':'REA_004','light:STS_009':'REA_005','dark:STS_008':'REA_006'};
 let matrix=0;
 for(const el of r.elements)for(const st of s.statuses.filter(x=>x.duration_ticks>0)){
  const p=run(el,st.id);
  assert.equal(p.kind==='reaction_candidate'?p.reaction_id:p.reason,expected[el+':'+st.id]??'NO_MATCH');matrix++;
 }
 // Seeded permutations of element order and status order, arbitrary
 // elapsed ticks, compare exact plans (no side effect applied).
 let seed=0x415c7a12;
 const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 for(let i=0;i<1000;i++){
  const components=[...new Set([r.elements[rand()%9],r.elements[rand()%9]])];
  const active=s.statuses.filter(x=>x.duration_ticks>0).filter(()=>rand()%3!==0).map(x=>({id:x.id,expires_tick:1+rand()%40}));
  const obs=fixture('ice','STS_005',rand()%40,{components,target_statuses:{tick:0,active}});
  const a=plan(r,s,obs),b=plan(r,s,{...obs,components:[...components].reverse(),target_statuses:{tick:0,active:[...active].reverse()}});
  assert.equal(JSON.stringify(a),JSON.stringify(b));
 }
 return {assertions:n,matrix_cases:matrix,permutation_cases:1000};
}
