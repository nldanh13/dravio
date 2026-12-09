export function runElementalDuelCases(assert,r,simulate,basic,skill){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const run=(f={})=>simulate(r,{heal_level:1,passive_level:1,...f});
 eq(basic(r).ticks,256,'basic unchanged');eq(skill(r,{heal_level:1,passive_level:1}).ticks,266,'skill unchanged');
 const normal=run();eq(normal.kind,'elemental_duel_fixture_only','local only');eq(normal.outcome,'win','fixture outcome');
 eq(JSON.stringify(normal),JSON.stringify(run({reverse_input:true})),'order invariant');
 const first=normal.events.find(x=>x.kind==='hit'&&x.entity_id==='p0');
 const enemy=normal.events.find(x=>x.kind==='hit'&&x.entity_id==='e0');
 eq(first.base_hp,29,'base includes passive');eq(first.element,'wood','player primary');eq(first.damage_milli,31000,'wood favorable');
 eq(first.components.components[0].matchup_pct,120,'advantage');eq(enemy.base_hp,13,'enemy base');
 eq(enemy.damage_milli,12000,'earth unfavorable');eq(enemy.components.components[0].matchup_pct,80,'disadvantage');
 eq(run({stationary:true}).ticks,1800,'timeout');
 for(const f of [{heal_level:0},{passive_level:6},{element:'fire'},{reaction:true},{rewards:true}]){
  assert.throws(()=>run(f),TypeError);n++;
 }
 // Independent arithmetic and HP/action reconciliation. For the fixed
 // wood/earth matchup, factors are 108% and 92% of base respectively.
 function verify(o,f){
  const pMax=f.player_stats?.hp_milli??r.player.stats.hp_milli;
  const eMax=f.enemy_stats?.hp_milli??r.enemy.stats.hp_milli;
  const pDef=f.player_stats?.def_milli??r.player.stats.def_milli;
  const eBase=f.enemy_stats?.def_milli??r.enemy.stats.def_milli;
  const passive=r.fixture_skills.defense_pct[f.passive_level-1];
  const eDef=Number((BigInt(eBase)*BigInt(100+passive)+50n)/100n);
  const actors={p0:{hp:pMax,atk:f.player_stats?.atk_milli??r.player.stats.atk_milli,def:pDef,attack:r.player.attack,...r.field.player[0]},
   e0:{hp:eMax,atk:f.enemy_stats?.atk_milli??r.enemy.stats.atk_milli,def:eDef,attack:r.enemy.attack,...r.field.enemy[0]}};
  const timings=r.clock.active.find(x=>x.id==='SKL_004'),heal=r.health.effects.find(x=>x.id==='SKL_004');
  let last=-1,casts={},active=null,ready=0,hits=0,heals=0,passives=0;
  for(const ev of o.events){
   assert.ok(ev.tick>=last&&ev.tick<o.ticks);last=ev.tick;
   const a=actors[ev.entity_id],isPlayer=ev.entity_id==='p0';
   if(ev.kind==='passive'){passives++;assert.equal(ev.def_milli,eDef);}
   if(ev.kind==='moved'||ev.kind==='start'){
    assert.ok(a.hp>0&&!(isPlayer&&active));
    if(casts[ev.entity_id])assert.ok(ev.tick>=casts[ev.entity_id].tick+a.attack.interval_ticks);
    if(ev.kind==='moved'){a.x_milli=ev.x_milli;a.y_milli=ev.y_milli;}
    else{assert.equal(ev.commit_tick,ev.tick+a.attack.windup_ticks);casts[ev.entity_id]=ev;}
   }
   if(ev.kind==='skill_cast_start'){
    assert.ok(isPlayer&&!active&&a.hp>0&&a.hp*5<=pMax*4&&ev.tick>=ready);
    if(casts.p0)assert.ok(ev.tick>=casts.p0.tick+a.attack.interval_ticks);
    assert.equal(ev.commit_tick,ev.tick+timings.windup_ticks);active={...ev,healed:false};
   }
   if(ev.kind==='heal'){
    assert.ok(active&&!active.healed&&a.hp>0&&a.hp*5<=pMax*4);
    assert.equal(ev.tick,active.commit_tick);
    const amount=Math.min(pMax-a.hp,Number((BigInt(pMax)*BigInt(heal.percent_hundredths[f.heal_level-1])+5000n)/10000n));
    assert.equal(ev.amount_milli,amount);a.hp+=amount;assert.equal(a.hp,ev.target_hp_milli);active.healed=true;heals++;
   }
   if(ev.kind==='skill_execution_end'){
    assert.ok(active?.healed);assert.equal(ev.tick,active.end_tick);
    ready=ev.tick+timings.cooldown_ticks[f.heal_level-1];assert.equal(ev.ready_tick,ready);active=null;
   }
   if(ev.kind==='skill_cancel_dead'){assert.equal(a.hp,0);active=null;}
   if(ev.kind==='skill_skip_effect')throw Error('unexpected self guard change');
   if(ev.kind==='hit'){
    const b=actors[ev.target_id];assert.ok(a.hp>0&&b.hp>0&&!(isPlayer&&active));
    assert.equal(casts[ev.entity_id].commit_tick,ev.tick);
    assert.ok(Math.max(Math.abs(a.x_milli-b.x_milli),Math.abs(a.y_milli-b.y_milli))<=a.attack.range_milli);
    const den=1000n*(100000n+BigInt(b.def)),num=BigInt(a.atk)*BigInt(a.attack.coefficient_milli)*100n;
    const raw=(num+den/2n)/den,base=raw<1n?1n:raw;
    const factor=isPlayer?108n:92n,total=base*factor;
    const rounded=(total+50n)/100n,damage=Number(rounded<1n?1n:rounded)*1000;
    assert.equal(ev.base_hp,Number(base));assert.equal(ev.damage_milli,damage);
    assert.equal(ev.element,isPlayer?'wood':'earth');
    const p=ev.components.total_before_crit_status_reaction;
    assert.equal(BigInt(p.numerator)*100n,total*BigInt(p.denominator));
    assert.equal(ev.hp_lost_milli,Math.min(damage,b.hp));b.hp-=ev.hp_lost_milli;assert.equal(b.hp,ev.target_hp_milli);hits++;
   }
   if(ev.kind==='defeat')assert.equal(a.hp,0);
  }
  assert.equal(passives,1);
  for(const a of o.final)assert.equal(a.hp_milli,actors[a.entity_id].hp);
  assert.ok(o.ticks>=1&&o.ticks<=1800);
  if(o.outcome==='win')assert.equal(actors.e0.hp,0);
  else if(o.reason==='team_defeated')assert.equal(actors.p0.hp,0);
  else assert.equal(o.ticks,1800);
  return {hits,heals};
 }
 verify(normal,{heal_level:1,passive_level:1});
 let seed=0x39fdca22;const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 let ticks=0,hits=0,heals=0;
 for(let i=0;i<100;i++){
  const stats=()=>({hp_milli:1000+rand()%500000,atk_milli:rand()%100000,def_milli:rand()%50000,speed_milli:1000+rand()%20000});
  const f={heal_level:1+rand()%5,passive_level:1+rand()%5,player_stats:stats(),enemy_stats:stats()};
  const o=run(f),v=verify(o,f);hits+=v.hits;heals+=v.heals;ticks+=o.ticks;
  assert.equal(JSON.stringify(o),JSON.stringify(run({...f,reverse_input:true})));
 }
 return {assertions:n,traces:100,trace_ticks:ticks,hits,heals,normal:{ticks:normal.ticks,outcome:normal.outcome,hp_milli:normal.final[0].hp_milli,heals:normal.events.filter(x=>x.kind==='heal').length,player_damage:first.damage_milli,enemy_damage:enemy.damage_milli}};
}
