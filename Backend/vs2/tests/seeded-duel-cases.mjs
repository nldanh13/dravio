export function runSeededDuelCases(assert,r,api){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const config={heal_level:1,passive_level:1,crit_chance_bp:500,crit_multiplier_milli:1500};
 const seed='01000000020000000300000004000000';
 const run=(s=seed,f={})=>api.simulateSeededDuel(r,{...config,...f},s);
 const normal=run();
 eq(normal.kind,'seeded_duel_fixture_only','diagnostic only');
 eq(JSON.stringify(normal),JSON.stringify(run()),'same seed');
 eq(JSON.stringify(normal),JSON.stringify(run(seed,{reverse_input:true})),'input order');
 eq(api.simulateBasicDuel(r).ticks,256,'old basic');
 eq(api.simulateSkillDuel(r,configWithoutCrit()).ticks,266,'old skill');
 eq(api.simulateElementalDuel(r,configWithoutCrit()).ticks,246,'old elemental');
 function configWithoutCrit(){return {heal_level:1,passive_level:1};}
 const idle=run(seed,{stationary:true});eq(idle.ticks,1800,'timeout');eq(idle.events.length,1,'no rolls without actions');
 for(const f of [()=>run('0'.repeat(32)),()=>run(seed,{crit_chance_bp:3501}),()=>run(seed,{crit_multiplier_milli:1751}),()=>run(seed,{seed:'secret'}),()=>run(seed,{rewards:true})]){
  assert.throws(f,TypeError);n++;
 }
 // Independent BigInt PRNG + basis-point sampling, damage and status
 // oracle. No dependency on the authored RNG, status or damage helpers.
 function verify(o,hex,f){
  let words=[];for(let i=0;i<32;i+=8)words.push(BigInt('0x'+hex.slice(i,i+8).match(/../g).reverse().join('')));
  const mask=0xffffffffn,rot=(x,k)=>((x<<k)|(x>>(32n-k)))&mask;
  const roll=chance=>{
   if(chance===0)return false;
   if(chance===10000)return true;
   while(true){
    let [a,b,c,d]=words;const v=(rot((b*5n)&mask,7n)*9n)&mask,t=(b<<9n)&mask;
    c^=a;d^=b;b^=c;a^=d;c^=t;d=rot(d,11n);words=[a,b,c,d];
    if(v<4294960000n)return Number(v%10000n)<chance;
   }
  };
  const rows={p0:{stats:f.player_stats??r.player.stats,pos:{...r.field.player[0]},attack:r.player.attack},
   e0:{stats:f.enemy_stats??r.enemy.stats,pos:{...r.field.enemy[0]},attack:r.enemy.attack}};
  for(const a of Object.values(rows)){a.hp=a.stats.hp_milli;a.def=a.stats.def_milli;a.status=null;a.last=null;a.cc=new Set();a.cast=null;}
  rows.e0.def=Number((BigInt(rows.e0.def)*BigInt(100+r.fixture_skills.defense_pct[f.passive_level-1])+50n)/100n);
  let expected=null,last=-1,crit=0,root=0,heavy=0,heals=0,hits=0,expires=0;
  const bounds=(target,start,end)=>{const union=new Set(target.cc);for(let t=start;t<Math.min(1800,end);t++)union.add(t);
   for(let s=Math.max(0,start-99);s<end;s++){let count=0;for(const t of union)if(t>=s&&t<s+100)count++;if(count>30)return null;}return union;};
  for(const ev of o.events){
   assert.ok(ev.tick>=last&&ev.tick<o.ticks);last=ev.tick;
   if(expected&&ev.kind!=='status_apply')throw Error('Missing immediate status application');
   const a=rows[ev.entity_id];
   assert.ok(a);
   for(const b of Object.values(rows))if(b.status&&b.status.expires<ev.tick)throw Error('Missing expiry');
   if(ev.kind==='status_expire'){assert.equal(a.status?.expires,ev.tick);assert.equal(a.status.id,ev.status_id);a.status=null;expires++;}
   if(ev.kind==='passive')assert.equal(ev.def_milli,a.def);
   if(ev.kind==='moved'){
    assert.ok(a.hp>0);
    const live=a.status&&ev.tick>=a.status.effective&&ev.tick<a.status.expires;
    if(live&&a.status.id==='STS_002')throw Error('Rooted actor moved');
    const speed=live&&a.status.id==='STS_003'?Math.floor(a.stats.speed_milli*80/100):a.stats.speed_milli;
    const limit=Math.ceil(speed/100);
    const dx=ev.x_milli-a.pos.x_milli,dy=ev.y_milli-a.pos.y_milli;
    assert.ok(dx*dx+dy*dy<=limit*limit);a.pos={x_milli:ev.x_milli,y_milli:ev.y_milli};
   }
   if(ev.kind==='start'){assert.ok(a.hp>0);assert.equal(ev.commit_tick,ev.tick+a.attack.windup_ticks);a.cast=ev;}
   if(ev.kind==='heal'){assert.ok(a.hp>0);a.hp+=ev.amount_milli;assert.ok(a.hp<=a.stats.hp_milli);assert.equal(a.hp,ev.target_hp_milli);heals++;}
   if(ev.kind==='hit'){
    const b=rows[ev.target_id],player=ev.entity_id==='p0';assert.ok(a.hp>0&&b.hp>0);
    assert.equal(a.cast?.commit_tick,ev.tick);
    assert.ok(Math.max(Math.abs(a.pos.x_milli-b.pos.x_milli),Math.abs(a.pos.y_milli-b.pos.y_milli))<=a.attack.range_milli);
    const c=roll(f.crit_chance_bp);assert.equal(ev.critical,c);const mult=c?f.crit_multiplier_milli:1000;
    assert.equal(ev.crit_multiplier_milli,mult);if(c)crit++;
    const den=1000n*(100000n+BigInt(b.def)),num=BigInt(a.stats.atk_milli)*BigInt(a.attack.coefficient_milli)*100n;
    const raw=(num+den/2n)/den,base=raw<1n?1n:raw;
    const numerator=base*(player?108n:92n)*BigInt(mult),rounded=(numerator+50000n)/100000n;
    const damage=Number(rounded<1n?1n:rounded)*1000;
    assert.equal(ev.damage_milli,damage);assert.equal(ev.hp_lost_milli,Math.min(damage,b.hp));b.hp-=ev.hp_lost_milli;assert.equal(b.hp,ev.target_hp_milli);hits++;
    const start=ev.tick+1,end=start+(player?10:20),cc=player?bounds(b,start,end):null;
    if(b.hp>0&&start<1800&&(!player||cc)&&(a.last===null||ev.tick-a.last>=30)&&roll(player?1000:1200)){
     expected={source:ev.entity_id,target:ev.target_id,id:player?'STS_002':'STS_003',effective:start,expires:end,cc};a.last=ev.tick;
    }
   }
   if(ev.kind==='status_apply'){
    assert.ok(expected);assert.equal(ev.entity_id,expected.source);assert.equal(ev.target_id,expected.target);
    assert.equal(ev.status_id,expected.id);assert.equal(ev.effective_tick,expected.effective);assert.equal(ev.expires_tick,expected.expires);
    const b=rows[ev.target_id];b.status={id:expected.id,effective:expected.effective,expires:expected.expires};
    if(expected.cc){b.cc=expected.cc;root++;}else heavy++;
    expected=null;
   }
   if(ev.kind==='defeat')assert.equal(a.hp,0);
  }
  assert.equal(expected,null);
  for(const a of o.final)assert.equal(a.hp_milli,rows[a.entity_id].hp);
  // No seed, internal RNG state or raw draws in diagnostic output.
  const json=JSON.stringify(o);
  assert.ok(!json.includes(hex)&&!/"(seed|seed_private|words|draws|rng)"/.test(json));
  return {crit,root,heavy,heals,hits,expires};
 }
 const base=verify(normal,seed,config);
 let traces=0,ticks=0,crit=0,root=0,heavy=0,heals=0,hits=0,expires=0;
 let random=0x81e4012c;const rand=()=>random=(Math.imul(random,1664525)+1013904223)>>>0;
 const stats=()=>({hp_milli:1000+rand()%500000,atk_milli:1000+rand()%100000,def_milli:rand()%50000,speed_milli:1000+rand()%20000});
 for(let i=0;i<100;i++){
  const hex=Array.from({length:4},()=>rand().toString(16).padStart(8,'0')).join('');
  const f={...config,crit_chance_bp:i%2?500:3500,player_stats:stats(),enemy_stats:stats()};
  const o=run(hex,f),v=verify(o,hex,f);
  assert.equal(JSON.stringify(o),JSON.stringify(run(hex,{...f,reverse_input:true})));
  traces++;ticks+=o.ticks;crit+=v.crit;root+=v.root;heavy+=v.heavy;heals+=v.heals;hits+=v.hits;expires+=v.expires;
 }
 assert.ok(crit>0&&root>0&&heavy>0&&expires>0);
 return {assertions:n,traces,ticks,crit,root,heavy,heals,hits,expires,normal:{ticks:normal.ticks,outcome:normal.outcome,hp_milli:normal.final[0].hp_milli,...base}};
}
