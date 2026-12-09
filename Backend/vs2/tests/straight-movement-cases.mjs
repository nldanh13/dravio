export function runMovementCases(assert,r,step){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const actor=(entity_id,side,position,x_milli,y_milli,target_id,extra={})=>({entity_id,side,position,x_milli,y_milli,target_id,
  alive:true,speed_milli:11000,move_remainder:0,may_move:true,range_milli:1500,...extra});
 const p=actor('p','player',0,2000,2000,'e');
 const e=actor('e','enemy',0,9000,2000,'p',{may_move:false});
 const run=(actors,tick=0)=>step(r,'PVE_001',tick,actors);
 eq(r.fields.length,4,'stage scope');eq(r.fields[0].player[0].x_milli,2000,'spawn');
 let out=run([p,e]);eq(out.actors[0].x_milli,2110,'speed conversion');eq(out.actors[0].y_milli,2000,'straight');
 eq(out.actors[1].x_milli,9000,'stationary');eq(p.x_milli,2000,'immutable input');
 let state=out.actors;
 for(let t=1;t<100;t++)state=run(state,t).actors;
 eq(state[0].x_milli,7500,'stop at range');eq(state[0].y_milli,2000,'straight range');
 eq(run(state,100).events.length,0,'no overshoot');
 const frac=actor('p','player',0,2000,2000,'e',{speed_milli:10001});
 state=[frac,e];for(let t=0;t<100;t++)state=run(state,t).actors;
 // At range after 55 ticks, no further movement or fractional carry.
 eq(state[0].x_milli,7500,'fraction no overshoot');
 state=[{...frac,speed_milli:101},e];for(let t=0;t<100;t++)state=run(state,t).actors;
 eq(state[0].x_milli,2101,'fraction carry');eq(state[0].move_remainder,0,'carry exact');
 const diag=run([p,{...e,y_milli:7000}]);
 const dx=diag.actors[0].x_milli-p.x_milli,dy=diag.actors[0].y_milli-p.y_milli;
 assert.ok(dx>0&&dy>0&&dx*dx+dy*dy<=110*110);n++;
 eq(run([{...p,may_move:false},e]).events.length,0,'root/casting gate');
 eq(run([p,{...e,alive:false}]).events.length,0,'dead target');
 const blocker=actor('b','player',1,3000,2000,null,{may_move:false});
 out=run([{...p,x_milli:2990},blocker,e]);
 eq(out.events[0].kind,'blocked_occupied','occupied cell');eq(out.actors[0].x_milli,2990,'blocked stays');
 eq(run([{...p,x_milli:2990},{...blocker,alive:false},e]).actors[0].x_milli,3100,'dead cell free candidate');
 const corner=actor('b','player',1,3000,2000,null,{may_move:false});
 out=run([{...p,x_milli:2990,y_milli:2990},corner,{...e,y_milli:7000}]);
 eq(out.events[0].kind,'blocked_occupied','conservative corner');
 eq(Object.isFrozen(out.actors[0]),true,'frozen actor');
 for(const f of [()=>run([p,{...e,side:'player'}]),()=>run([p,{...e,x_milli:2001,y_milli:2001}]),
  ()=>run([{...p,speed_milli:100001},e]),()=>run([{...p,move_remainder:100},e]),()=>run([{...p,target_id:'missing'},e]),
  ()=>run([{...p,x_milli:12000},e]),()=>run([p,e],1800),()=>step(r,'PVE_005',0,[p,e])]){
  assert.throws(f,TypeError);n++;
 }
 // 100 seeded 100-tick traces with both teams moving, different integer
 // speeds/ranges and randomized input order. Independent invariants.
 let seed=0x1923fae1;const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 let steps=0;
 for(let i=0;i<100;i++){
  let a=[actor('p0','player',0,2000,2000,'e0'),actor('p1','player',1,2000,4000,'e1'),
   actor('e0','enemy',0,9000,2000,'p0'),actor('e1','enemy',1,9000,4000,'p1')].map(x=>({...x,speed_milli:rand()%100001,range_milli:1000+rand()%2001}));
  for(let t=0;t<100;t++){
   const o=run(a,t),rev=run([...a].reverse(),t);assert.equal(JSON.stringify(o),JSON.stringify(rev));
   const cells=new Set();
   for(const x of o.actors){
    const old=a.find(y=>y.entity_id===x.entity_id),dx=x.x_milli-old.x_milli,dy=x.y_milli-old.y_milli;
    const budget=Math.floor((old.speed_milli+old.move_remainder)/100);
    assert.ok(dx*dx+dy*dy<=budget*budget);assert.ok(x.x_milli>=0&&x.x_milli<12000&&x.y_milli>=0&&x.y_milli<8000);
    const cell=Math.floor(x.x_milli/1000)+':'+Math.floor(x.y_milli/1000);
    assert.ok(!cells.has(cell));cells.add(cell);
   }
   a=o.actors;steps++;
  }
 }
 return {assertions:n,trace_cases:100,trace_ticks:steps};
}
