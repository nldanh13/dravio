export function runSkillDuelCases(assert,r,basic,simulate){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const run=(f={})=>simulate(r,{heal_level:1,passive_level:1,...f});
 const original=basic(r);
 eq(original.ticks,256,'old fixture unchanged');eq(original.final[0].hp_milli,333000,'old fixture HP');
 const normal=run();
 eq(normal.kind,'skill_duel_fixture_only','fixture only');eq(normal.outcome,'win','catalog fixture');
 eq(normal.events[0].kind,'passive','single passive');
 eq(normal.events[0].def_milli,37100,'DEF +6%');
 eq(normal.events.filter(e=>e.kind==='passive').length,1,'passive once');
 eq(normal.events.some(e=>e.kind==='heal'),true,'heal integrated');
 eq(JSON.stringify(normal),JSON.stringify(run({reverse_input:true})),'input order');
 const idle=run({stationary:true});eq(idle.ticks,1800,'bounded timeout');eq(idle.events.length,1,'no action when no damage or in range');
 const loss=run({player_stats:{hp_milli:1000,atk_milli:0,def_milli:0,speed_milli:11000}});
 eq(loss.reason,'team_defeated','death');eq(loss.events.filter(e=>e.kind==='heal').length,0,'no revive');
 for(const f of [{heal_level:0,passive_level:1},{heal_level:1,passive_level:6},{heal_level:1},{heal_level:1,passive_level:1,reward:true}]){
  assert.throws(()=>simulate(r,f),TypeError);n++;
 }
 // Independent trace oracle: reconstruct HP and both action clocks from
 // diagnostic events. Verify guard, exact heal, recovery, cooldown, passive
 // DEF application, hit timing, movement locks, no attack after death.
 function verify(o,f){
  const hpMax=f.player_stats?.hp_milli??r.player.stats.hp_milli;
  const maxEnemy=f.enemy_stats?.hp_milli??r.enemy.stats.hp_milli;
  const baseDef=f.enemy_stats?.def_milli??r.enemy.stats.def_milli;
  const eDef=Number((BigInt(baseDef)*BigInt(100+r.fixture_skills.defense_pct[f.passive_level-1])+50n)/100n);
  const pDef=f.player_stats?.def_milli??r.player.stats.def_milli;
  const pAtk=f.player_stats?.atk_milli??r.player.stats.atk_milli;
  const eAtk=f.enemy_stats?.atk_milli??r.enemy.stats.atk_milli;
  const timing=r.clock.active.find(x=>x.id==='SKL_004'),heal=r.health.effects.find(x=>x.id==='SKL_004');
  const actors={p0:{hp:hpMax,attack:r.player.attack,def:pDef,atk:pAtk,...r.field.player[0]},e0:{hp:maxEnemy,attack:r.enemy.attack,def:eDef,atk:eAtk,...r.field.enemy[0]}};
  let skill=null,ready=0,healCount=0,passiveCount=0,lastTick=-1;const attacks={};
  for(const ev of o.events){
   assert.ok(ev.tick>=lastTick&&ev.tick<o.ticks);lastTick=ev.tick;
   const a=actors[ev.entity_id];
   if(ev.kind==='passive'){passiveCount++;assert.equal(ev.tick,0);assert.equal(ev.def_milli,eDef);}
   if(ev.kind==='skill_cast_start'){
    assert.equal(ev.entity_id,'p0');assert.ok(a.hp>0&&a.hp*5<=hpMax*4&&ev.tick>=ready&&!skill);
    assert.ok(!attacks.p0||ev.tick>=attacks.p0.tick+r.player.attack.interval_ticks);
    assert.equal(ev.commit_tick,ev.tick+timing.windup_ticks);
    assert.equal(ev.end_tick,ev.commit_tick+timing.commit_ticks+timing.recovery_ticks);
    skill={...ev,healed:false};
   }
   if(ev.kind==='heal'){
    assert.ok(skill&&!skill.healed&&a.hp>0&&a.hp*5<=hpMax*4);
    assert.equal(ev.tick,skill.commit_tick);assert.equal(ev.target_id,'p0');
    const expected=Math.min(hpMax-a.hp,Number((BigInt(hpMax)*BigInt(heal.percent_hundredths[f.heal_level-1])+5000n)/10000n));
    assert.equal(ev.amount_milli,expected);a.hp+=expected;assert.equal(ev.target_hp_milli,a.hp);
    skill.healed=true;healCount++;
   }
   if(ev.kind==='skill_execution_end'){
    assert.ok(skill?.healed);assert.equal(ev.tick,skill.end_tick);
    ready=ev.tick+timing.cooldown_ticks[f.heal_level-1];assert.equal(ev.ready_tick,ready);skill=null;
   }
   if(ev.kind==='skill_skip_effect')throw Error('Self-heal guard changed before commit in fixture');
   if(ev.kind==='skill_cancel_dead'){assert.equal(a.hp,0);skill=null;}
   if(ev.kind==='start'){
    assert.ok(a.hp>0&&!(ev.entity_id==='p0'&&skill));
    if(attacks[ev.entity_id])assert.ok(ev.tick>=attacks[ev.entity_id].tick+a.attack.interval_ticks);
    assert.equal(ev.commit_tick,ev.tick+a.attack.windup_ticks);attacks[ev.entity_id]=ev;
   }
   if(ev.kind==='moved'){
    assert.ok(a.hp>0&&!(ev.entity_id==='p0'&&skill));
    if(attacks[ev.entity_id])assert.ok(ev.tick>=attacks[ev.entity_id].tick+a.attack.interval_ticks);
    a.x_milli=ev.x_milli;a.y_milli=ev.y_milli;
   }
   if(ev.kind==='hit'){
    const b=actors[ev.target_id];assert.ok(a.hp>0&&b.hp>0&&!(ev.entity_id==='p0'&&skill));
    assert.equal(attacks[ev.entity_id].commit_tick,ev.tick);
    assert.ok(Math.max(Math.abs(a.x_milli-b.x_milli),Math.abs(a.y_milli-b.y_milli))<=a.attack.range_milli);
    // Independent integer formula (whole HP before conversion to milli).
    const num=BigInt(a.atk)*BigInt(a.attack.coefficient_milli)*100n,den=1000n*(100000n+BigInt(b.def));
    const raw=(num+den/2n)/den,damage=Number(raw<1n?1n:raw)*1000;
    assert.equal(ev.damage_milli,damage);assert.equal(ev.hp_lost_milli,Math.min(damage,b.hp));
    b.hp-=ev.hp_lost_milli;assert.equal(ev.target_hp_milli,b.hp);
   }
   if(ev.kind==='defeat')assert.equal(a.hp,0);
  }
  assert.equal(passiveCount,1);
  for(const a of o.final)assert.equal(a.hp_milli,actors[a.entity_id].hp);
  return healCount;
 }
 verify(normal,{heal_level:1,passive_level:1});verify(loss,{heal_level:1,passive_level:1,player_stats:{hp_milli:1000,atk_milli:0,def_milli:0,speed_milli:11000}});
 const long={heal_level:1,passive_level:1,player_stats:{hp_milli:300000,atk_milli:1000,def_milli:200000,speed_milli:11000},
  enemy_stats:{hp_milli:1000000,atk_milli:20000,def_milli:0,speed_milli:7000}};
 const extended=run(long);assert.ok(verify(extended,long)>=2);n++;
 let seed=0x9485ac13;
 const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 let traceTicks=0,heals=0;
 for(let i=0;i<100;i++){
  const stats=()=>({hp_milli:1000+rand()%500000,atk_milli:1000+rand()%100000,def_milli:rand()%50000,speed_milli:1000+rand()%20000});
  const f={heal_level:1+rand()%5,passive_level:1+rand()%5,player_stats:stats(),enemy_stats:stats()};
  const o=run(f);heals+=verify(o,f);
  assert.equal(JSON.stringify(o),JSON.stringify(run({...f,reverse_input:true})));traceTicks+=o.ticks;
 }
 assert.ok(heals>0);
 return {assertions:n,traces:100,trace_ticks:traceTicks,heals,normal:{ticks:normal.ticks,outcome:normal.outcome,hp_milli:normal.final[0].hp_milli,heals:normal.events.filter(x=>x.kind==='heal').map(x=>({tick:x.tick,amount_milli:x.amount_milli}))},extended:{ticks:extended.ticks,heals:extended.events.filter(x=>x.kind==='heal').length}};
}
