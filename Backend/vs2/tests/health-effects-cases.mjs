export function runHealthCases(assert,r,api){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const init=(max=100000,hp=max)=>api.initialHealth(r,max,hp);
 const skill=(s,t,id,level=1)=>api.applyHealthSkill(r,s,t,id,level);
 const hit=(s,t,d)=>api.absorbResolvedDamage(r,s,t,d);
 eq(r.effects.length,13,'skill count');
 eq(r.effects.filter(e=>e.kind==='heal').length,7,'heal count');
 eq(r.effects.filter(e=>e.kind==='shield').length,6,'shield count');
 const original=init(100000,70000);
 const heal=skill(original,0,'SKL_004');
 eq(heal.applied_milli,12000,'heal percentage');eq(heal.state.hp_milli,82000,'heal HP');
 eq(original.hp_milli,70000,'input unchanged');
 eq(skill(init(100000,95000),0,'SKL_004').applied_milli,5000,'overheal cap');
 eq(skill(init(),0,'SKL_004').applied_milli,0,'full HP');
 const shield=skill(original,1,'SKL_023');
 eq(shield.applied_milli,16000,'shield percent');eq(shield.state.shield.expires_tick,61,'expiry');
 eq(skill(shield.state,2,'SKL_024').kind,'blocked_overlap','overlap fail closed');
 eq(Object.isFrozen(shield.state.shield),true,'immutable shield');
 const blocked=hit(shield.state,2,10000);
 eq(blocked.absorbed_milli,10000,'shield first');eq(blocked.hp_lost_milli,0,'HP protected');
 eq(blocked.state.shield.amount_milli,6000,'remaining shield');
 const through=hit(blocked.state,3,10000);
 eq(through.absorbed_milli,6000,'consume remainder');eq(through.hp_lost_milli,4000,'overflow HP');
 eq(through.state.shield,null,'depleted');
 eq(hit(shield.state,60,16000).hp_lost_milli,0,'last live tick');
 eq(hit(shield.state,61,16000).hp_lost_milli,16000,'expiry first');
 eq(api.advanceHealth(r,shield.state,61).shield,null,'expiry no hit');
 eq(skill(shield.state,61,'SKL_024').applied_milli,8000,'new layer after expiry');
 eq(hit(shield.state,1,0).absorbed_milli,0,'zero hit');
 eq(skill(shield.state,2,'SKL_004').state.shield.amount_milli,16000,'heal preserves shield');
 const dead=hit(shield.state,3,Number.MAX_SAFE_INTEGER);
 eq(dead.state.hp_milli,0,'overkill clamps');eq(dead.defeated,true,'defeat edge');eq(dead.state.shield,null,'death clears');
 eq(skill(dead.state,4,'SKL_004').state.hp_milli,0,'no revive');eq(skill(dead.state,4,'SKL_023').kind,'no_effect_dead','no dead shield');
 eq(hit(dead.state,4,10000).defeated,false,'no duplicate defeat');
 eq(skill(init(5,1),0,'SKL_004').applied_milli,1,'half-up milli');
 eq(skill(init(2,1),0,'SKL_023',5).state.shield,null,'sub-milli cap');
 for(const f of [()=>init(0),()=>init(100,101),()=>hit(original,0,-1),()=>hit(original,0,1.5),
  ()=>skill(original,0,'SKL_002'),()=>skill(original,0,'SKL_004',6),
  ()=>api.advanceHealth(r,shield.state,0),()=>api.advanceHealth(r,shield.state,1800),
  ()=>hit({...original,shield:{amount_milli:25001,expires_tick:20}},0,1)]){
  assert.throws(f,TypeError);n++;
 }
 let skillLevels=0;
 for(const e of r.effects)for(let lv=1;lv<=5;lv++){
  const s=init(100000,1000),out=skill(s,0,e.id,lv);
  eq(out.applied_milli,e.percent_hundredths[lv-1]*10,'catalog exact percentage');
  assert.ok(out.state.hp_milli<=s.max_hp_milli);
  assert.ok((out.state.shield?.amount_milli??0)<=25000);skillLevels++;
 }
 // Randomized conservation: no HP or shield underflow, no extra damage,
 // expired shields absorb nothing. This is not a battle simulation.
 let seed=0x7ca3f219;
 const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 for(let i=0;i<2000;i++){
  const max=1+rand()%100000000,hp=1+rand()%max,dmg=rand()%200000000;
  const state=skill(init(max,hp),0,'SKL_023',1+rand()%5).state;
  const tick=rand()%80,out=hit(state,tick,dmg);
  const available=tick<60?(state.shield?.amount_milli??0):0;
  assert.equal(out.absorbed_milli,Math.min(available,dmg));
  assert.equal(out.hp_lost_milli,Math.min(hp,dmg-out.absorbed_milli));
  assert.equal(out.state.hp_milli,hp-out.hp_lost_milli);
  assert.ok((out.state.shield?.amount_milli??0)<=Math.floor(max/4));
  assert.equal(out.defeated,out.state.hp_milli===0);
 }
 return {assertions:n,skill_levels:skillLevels,conservation_cases:2000};
}
