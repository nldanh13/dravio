export function runStatCases(assert,r,stats,enemy,build){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const d={dragon_id:'d1',owner_uid:'u1',species_id:'DRG_001',rarity:'Common',level:2,evolutions:0,potential_mutation_extra:0,
  potential:{hp:6,atk:4,def:5,speed:5,build:5,production:5,cargo:5,gather:5},
  age:'juvenile',active:true,activity:'idle',health_milli:100000,equipped_skill_ids:[]};
 const expected=stats(r,d);
 eq(expected.hp,477360,'founder HP');eq(expected.atk,40768,'founder ATK');eq(expected.def,31200,'founder DEF');eq(expected.speed,11440,'founder speed');
 eq(stats(r,{...d,level:1}).hp,459000,'level one');
 eq(stats(r,{...d,rarity:'Rare'}).hp,515549,'rarity half up');
 const two=stats(r,{...d,species_id:'DRG_002',level:1,potential:{hp:5,atk:5,def:5,speed:5,build:5,production:5,cargo:5,gather:5}});
 eq(two.hp,435000,'species delta included once');eq(two.atk,38000,'negative delta once');
 eq(enemy(r,'PVE_001').enemies[0].base_stats_milli.hp,340000,'enemy baseline');
 eq(enemy(r,'PVE_001').enemies[0].spawn_milli[0],9000,'enemy spawn');
 eq(enemy(r,'PVE_004').enemies[0].level,8,'encounter level');
 eq(r.encounters.length,4,'slice scope');eq(r.age_combat_milli.juvenile,750,'age factor separate');
 const a={uid:'u1',config_version:1,revision:11,dragons:[d]};
 const sel={status:'eligible_for_snapshot',stage_id:'PVE_001',config_version:1,checked_revision:11,selection:[{dragon_id:'d1',species_id:'DRG_001',position:0,age:'juvenile',health_milli:100000,equipped_skill_ids:[]}]};
 const out=build(r,a,sel);
 eq(out.status,'components_only','not final snapshot');eq(out.team[0].base_stats_milli.hp,477360,'no implicit age scaling');
 eq(out.team[0].age_combat_factor_milli,750,'separate age');eq(out.team[0].spawn_milli[0],2000,'player spawn');
 eq(Object.isFrozen(out.team[0].base_stats_milli),true,'frozen stats');eq(Object.isFrozen(out.team[0].spawn_milli),true,'frozen position');
 eq(out.blocked_on.length,6,'explicit blockers');eq(out.team[0].equipped_skill_ids.length,0,'no auto-equip');
 for(const bad of [{...d,level:41},{...d,rarity:'Primordial'},{...d,evolutions:1},{...d,potential_mutation_extra:1},
  {...d,potential:{...d.potential,hp:11}},{...d,potential:{...d.potential,hp:7}},{...d,potential:{...d.potential,extra:0}}]){
  assert.throws(()=>stats(r,bad),TypeError);n++;
 }
 for(const [a1,s1] of [[{...a,revision:12},sel],[{...a,uid:'u2'},sel],[{...a,dragons:[{...d,age:'baby'}]},sel],
  [{...a,dragons:[{...d,active:false}]},sel],[{...a,dragons:[{...d,health_milli:39999}]},sel],
  [{...a,dragons:[{...d,equipped_skill_ids:['a','b','c']}]},{...sel,selection:[{...sel.selection[0],equipped_skill_ids:['a','b','c']}]}]]){
   assert.throws(()=>build(r,a1,s1),TypeError);n++;
 }
 assert.throws(()=>enemy(r,'PVE_005'),TypeError);n++;
 // Exhaustive level/gene monotonicity for all four combat loci, other loci
 // zero to remain within the Common budget. No engine or balance claims.
 let cases=0;
 for(const k of ['hp','atk','def','speed'])for(let level=1;level<=40;level++)for(let gene=0;gene<=10;gene++){
  const potential=Object.fromEntries(r.loci.map(x=>[x,x===k?gene:0]));
  const input={...d,level,potential};
  const value=stats(r,input)[k];
  if(gene>0)assert.ok(value>stats(r,{...input,potential:{...potential,[k]:gene-1}})[k]);
  if(level>1)assert.ok(value>stats(r,{...input,level:level-1})[k]);
  cases++;
 }
 return {assertions:n,monotonic_cases:cases};
}
