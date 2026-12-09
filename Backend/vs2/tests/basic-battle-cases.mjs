export function runBasicBattleCases(assert,r,simulate){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const base=simulate(r),reverse=simulate(r,{reverse_input:true});
 eq(base.kind,'basic_duel_fixture_only','not runtime');eq(JSON.stringify(base),JSON.stringify(reverse),'order invariant');
 eq(base.outcome,'win','catalog base neutral fixture');eq(base.reason,'objective_complete','objective');
 eq(base.final.find(x=>x.side==='enemy').hp_milli,0,'enemy defeated');eq(Object.isFrozen(base.events),true,'frozen');
 const timeout=simulate(r,{stationary:true});eq(timeout.reason,'timeout','stationary out of range');
 eq(timeout.ticks,1800,'max ticks');eq(timeout.events.length,0,'no out of range attack');
 const loss=simulate(r,{player_stats:{hp_milli:1000,atk_milli:0,def_milli:0,speed_milli:11000}});
 eq(loss.reason,'team_defeated','loss');eq(loss.final.find(x=>x.side==='player').hp_milli,0,'dead player');
 const tie=simulate(r,{player_stats:{hp_milli:1000,atk_milli:100000,def_milli:0,speed_milli:11000},enemy_stats:{hp_milli:1000,atk_milli:100000,def_milli:0,speed_milli:11000}});
 eq(tie.outcome,'win','candidate simultaneous commit order');
 for(const bad of [{player_stats:{hp_milli:0,atk_milli:1,def_milli:0,speed_milli:1}},{stationary:'yes'},{rewards:true}]){
  assert.throws(()=>simulate(r,bad),TypeError);n++;
 }
 // Independent diagnostic reconciliation: reconstruct start/commit timing,
 // HP and positions; every hit must be from living actors in range.
 function verify(o,fixture){
  const field=r.field,actors={p0:{...field.player[0],hp:fixture.player_stats?.hp_milli??r.player.stats.hp_milli,attack:r.player.attack},
    e0:{...field.enemy[0],hp:fixture.enemy_stats?.hp_milli??r.enemy.stats.hp_milli,attack:r.enemy.attack}};
  const lastStart={};let lastTick=-1;
  for(const ev of o.events){
   assert.ok(ev.tick>=lastTick&&ev.tick<o.ticks);lastTick=ev.tick;
   const a=actors[ev.entity_id];
   if(ev.kind==='moved'){assert.ok(a.hp>0);a.x_milli=ev.x_milli;a.y_milli=ev.y_milli;
    assert.ok(ev.x_milli>=0&&ev.x_milli<field.width_milli&&ev.y_milli>=0&&ev.y_milli<field.height_milli);}
   if(ev.kind==='start'){assert.ok(a.hp>0);if(lastStart[ev.entity_id])assert.ok(ev.tick-lastStart[ev.entity_id].tick>=a.attack.interval_ticks);
    assert.equal(ev.commit_tick,ev.tick+a.attack.windup_ticks);lastStart[ev.entity_id]=ev;}
   if(ev.kind==='hit'){const b=actors[ev.target_id],start=lastStart[ev.entity_id];
    assert.ok(a.hp>0&&b.hp>0);assert.equal(start.commit_tick,ev.tick);assert.equal(start.target_id,ev.target_id);
    assert.ok(Math.max(Math.abs(a.x_milli-b.x_milli),Math.abs(a.y_milli-b.y_milli))<=a.attack.range_milli);
    assert.equal(ev.hp_lost_milli,Math.min(ev.damage_milli,b.hp));b.hp-=ev.hp_lost_milli;assert.equal(b.hp,ev.target_hp_milli);}
   if(ev.kind==='defeat')assert.equal(a.hp,0);
  }
  for(const a of o.final)assert.equal(a.hp_milli,actors[a.entity_id].hp);
  assert.ok(o.ticks>=1&&o.ticks<=1800);
 }
 verify(base,{});verify(timeout,{});verify(loss,{player_stats:{hp_milli:1000,atk_milli:0,def_milli:0,speed_milli:11000}});
 let seed=0x26b390af;const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 let wins=0,losses=0,timeouts=0,traceTicks=0;
 for(let i=0;i<100;i++){
  const stats=()=>({hp_milli:1000+rand()%500000,atk_milli:1000+rand()%100000,def_milli:rand()%50000,speed_milli:1000+rand()%20000});
  const f={player_stats:stats(),enemy_stats:stats()},o=simulate(r,f);
  verify(o,f);assert.equal(JSON.stringify(o),JSON.stringify(simulate(r,{...f,reverse_input:true})));
  if(o.outcome==='win')wins++;else if(o.reason==='timeout')timeouts++;else losses++;
  traceTicks+=o.ticks;
 }
 eq(wins+losses+timeouts,100,'terminal fixtures');
 return {assertions:n,trace_cases:100,trace_ticks:traceTicks,base:{ticks:base.ticks,outcome:base.outcome,player_hp_milli:base.final[0].hp_milli,events:base.events.length},wins,losses,timeouts};
}
