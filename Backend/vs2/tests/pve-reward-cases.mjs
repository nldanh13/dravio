export function runRewardCases(assert,r,plan,day){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const ms=Date.parse('2026-12-09T23:59:59.999Z'),next=ms+1;
 const b={uid:'fixture-a',battle_id:'battle-a',stage_id:'PVE_001',team_ids:['d1','d2'],outcome:'win'};
 const h={uid:b.uid,terminal_exists:false,first_wins:[],utc_day:day(ms),repeat_used:0};
 const run=(changes={},history={},t=ms)=>plan(r,{...b,...changes},{...h,...history},t);
 eq(r.repeat_cap,3,'cap');eq(r.stages.length,4,'stages');
 eq(day(ms),'2026-12-09','last ms');eq(day(next),'2026-12-10','midnight');
 const first=run();eq(first.kind,'first_win','first');eq(first.record_first_win,true,'claim');
 eq(first.repeat_increment,0,'no repeat use');eq(first.grants.resources[0].amount,80,'gold');
 eq(first.grants.resources[1].amount,100,'food');eq(first.grants.items.length,4,'items');
 eq(first.grants.egg_species_id,'DRG_002','egg');eq(first.grants.xp.length,2,'participants');
 eq(first.grants.xp[0].requested_xp,30,'XP');
 const repeat=run({}, {first_wins:['PVE_001'],repeat_used:2});
 eq(repeat.kind,'repeat_win','third repeat');eq(repeat.repeat_increment,1,'one repeat');
 eq(repeat.record_first_win,false,'no first');eq(repeat.grants.resources[0].amount,20,'repeat gold');
 eq(repeat.grants.resources[1].amount,25,'repeat food');eq(repeat.grants.egg_species_id,null,'no repeat egg');
 eq(repeat.grants.xp[0].requested_xp,10,'repeat XP');
 const capped=run({}, {first_wins:['PVE_001'],repeat_used:3});
 eq(capped.reason,'REPEAT_CAP','cap');eq(capped.grants.xp.length,0,'cap XP');eq(capped.grants.resources.length,0,'cap resources');
 eq(run({stage_id:'PVE_002'},{first_wins:['PVE_001','PVE_002'],repeat_used:3}).reason,'REPEAT_CAP','shared cap');
 eq(run({stage_id:'PVE_002'},{first_wins:['PVE_001'],repeat_used:3}).kind,'first_win','first independent');
 const p3=run({stage_id:'PVE_003'});
 eq(p3.deferred_claim_ids[0],'PVE_003:ITM_063','deferred');
 eq(p3.grants.items.some(x=>x.item_id==='ITM_063'),false,'P2 withheld');
 eq(run({stage_id:'PVE_004'}).grants.items.some(x=>x.item_id==='ITM_064'),false,'P2 withheld 4');
 for(const outcome of ['loss','aborted']){
  const p=run({outcome});eq(p.kind,'none',outcome);eq(p.repeat_increment,0,'no count');
  eq(p.record_first_win,false,'no first');eq(p.grants.resources.length,0,'no currency');eq(p.grants.items.length,0,'no items');
  eq(p.grants.xp.length,0,'no XP');eq(p.grants.egg_species_id,null,'no egg');
 }
 eq(run({outcome:'aborted'}).reason,'BATTLE_ABORTED','abort distinct');
 eq(run({}, {terminal_exists:true}).kind,'read_terminal','replay');
 eq(run({}, {first_wins:['PVE_001'],utc_day:day(next)},next).kind,'repeat_win','new day');
 eq(Object.isFrozen(first.grants.xp[0]),true,'immutable');
 for(const [bc,hc,t] of [[{}, {uid:'other'},ms],[{}, {utc_day:day(next)},ms],[{}, {repeat_used:4},ms],
  [{team_ids:['d1','d1']},{},ms],[{stage_id:'PVE_005'},{},ms],[{}, {},-1],[{}, {first_wins:['PVE_001','PVE_001']},ms]]){
  assert.throws(()=>run(bc,hc,t),TypeError);n++;
 }
 // Serialized model, NOT SQL uniqueness or concurrency proof.
 let seed=0xc49e12a7,firstWins=[],repeatByDay={},seen=new Set(),firstCount=0,repeatCount=0,retries=0;
 const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 for(let i=0;i<1000;i++){
   const offset=Math.floor(i/334),t=next+offset*86400000+(i%334)*1000,d=day(t);
   const stage_id=r.stages[(rand()>>>8)%r.stages.length].stage_id;
   const outcome=['win','loss','aborted'][(rand()>>>10)%3];
   const bid=i%7===0&&i>0?'b'+(i-1):'b'+i;
   const terminal_exists=seen.has(bid),used=repeatByDay[d]??0;
   const p=plan(r,{...b,battle_id:bid,stage_id,outcome},{uid:b.uid,terminal_exists,first_wins:firstWins,utc_day:d,repeat_used:used},t);
   if(terminal_exists){assert.equal(p.kind,'read_terminal');retries++;continue;}
   seen.add(bid);
   if(p.record_first_win){assert.equal(firstWins.includes(stage_id),false);firstWins.push(stage_id);firstCount++;}
   repeatByDay[d]=used+p.repeat_increment;assert.ok(repeatByDay[d]<=r.repeat_cap);
   if(p.kind==='repeat_win')repeatCount++;
   if(outcome!=='win'){assert.equal(p.kind,'none');assert.equal(p.grants.xp.length,0);}
 }
 eq(firstCount,4,'lifetime first wins');eq(repeatCount,9,'three capped days');assert.ok(retries>0);
 return {assertions:n,model_events:1000,first_wins:firstCount,repeat_rewards:repeatCount,terminal_replays:retries};
}
