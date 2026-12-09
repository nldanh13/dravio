export function runElementDamageCases(assert,r,api){
 let n=0;const eq=(a,b,l)=>{assert.equal(a,b,l);n++;};
 const own=(id,affinity=80,mastery_level=0)=>({id,affinity,mastery_level});
 const mod=(id,extra_resistance_bp=0,penetration_bp=0,same_element_team_count=1)=>({id,extra_resistance_bp,penetration_bp,same_element_team_count});
 const base={base_hp:1000,elemental:true,owned:[own('fire')],eligible_secondary:[],target_elements:['wood'],modifiers:[mod('fire')]};
 const run=(changes={})=>api.elementalDamageComponents(r,{...base,...changes});
 const ratio=(a,num,den=1)=>BigInt(a.numerator)*BigInt(den)===BigInt(num)*BigInt(a.denominator);
 const total=(x,num,den=1)=>eq(ratio(x.total_before_crit_status_reaction,num,den),true,'exact total');
 total(run(),1080);total(run({target_elements:['water']}),920);total(run({target_elements:['earth']}),1000);
 total(run({target_elements:['fire']}),940);
 total(run({target_elements:['wood','fire']}),1032);
 const split=run({owned:[own('fire'),own('wind',40)],eligible_secondary:['wind'],modifiers:[mod('fire'),mod('wind')]});
 total(split,3160,3);
 eq(ratio(split.components[0].raw,800,3),true,'primary split');
 eq(ratio(split.components[1].raw,400,3),true,'secondary split');
 const min=run({owned:[own('fire',60),own('wind',80)],eligible_secondary:['wind'],modifiers:[mod('fire'),mod('wind')]});
 eq(ratio(min.components[0].raw,200),true,'primary min share');
 eq(ratio(min.components[1].raw,200),true,'secondary share capped');
 const select=api.planElementSplit(r,1000,[own('fire'),own('wind',40),own('ice',50)],['wind','ice'],true);
 eq(select.components[1].id,'ice','highest eligible');
 eq(api.planElementSplit(r,1000,[own('fire'),own('wind',40),own('ice',50)],['wind'],true).components[1].id,'wind','eligibility before affinity');
 eq(api.planElementSplit(r,1000,[own('fire'),own('wind',40),own('ice',40)],['wind','ice'],true).kind,'blocked_secondary_tie','tie blocked');
 total(run({elemental:false,owned:[],modifiers:[]}),1000);
 const capped=run({target_elements:['fire'],modifiers:[mod('fire',9000,9000)]});
 eq(capped.components[0].effective_resistance_bp,4000,'cap resist then pen');total(capped,840);
 const noNegative=run({target_elements:['fire'],modifiers:[mod('fire',0,9000)]});
 eq(noNegative.components[0].effective_resistance_bp,0,'no negative resist');total(noNegative,1000);
 total(run({owned:[own('fire',80,10)]}),1176);
 total(run({modifiers:[mod('fire',0,0,5)]}),5544,5);
 eq(Object.isFrozen(split.components[0].adjusted),true,'frozen');
 for(const fn of [()=>run({base_hp:0}),()=>run({base_hp:0.1}),()=>run({owned:[own('fire',59)]}),
  ()=>run({owned:[own('fire',80,11)]}),()=>run({eligible_secondary:['ice']}),()=>run({target_elements:['unknown']}),
  ()=>run({target_elements:['wood','wood']}),()=>run({modifiers:[]}),()=>run({modifiers:[mod('fire',-1)]}),
  ()=>run({modifiers:[mod('fire',0,0,6)]}),()=>run({owned:[own('fire'),own('fire',20)]})]){
   assert.throws(fn,TypeError);n++;
 }
 // Independent exact formula oracle over every attack/defense pair and
 // eleven mastery levels; use catalog matchup as input, not output.
 let matrix=0;
 for(const a of r.elements)for(const b of r.elements)for(let lv=0;lv<=10;lv++){
  const out=run({owned:[own(a.id,80,lv)],target_elements:[b.id],modifiers:[mod(a.id)]});
  const expected=600n*100n*100n*100n+400n*BigInt(a.matchups[b.id])*BigInt(100+2*lv)*BigInt(a.id===b.id?85:100);
  assert.equal(BigInt(out.total_before_crit_status_reaction.numerator)*1000000n,expected*BigInt(out.total_before_crit_status_reaction.denominator));
  matrix++;
 }
 // Cross-multiplied conservation of neutral + raw components; primary
 // always >= half of elemental pool. Seeded integer fixtures.
 let seed=0x92a15431;
 const rand=()=>seed=(Math.imul(seed,1664525)+1013904223)>>>0;
 for(let i=0;i<2000;i++){
  const hp=1+rand()%1000000000,p=60+rand()%41,s=10+rand()%71;
  const o=api.planElementSplit(r,hp,[own('fire',p),own('wind',s)],['wind'],true);
  const parts=[o.neutral,...o.components.map(x=>x.raw)];
  const denominator=parts.reduce((d,x)=>d*BigInt(x.denominator),1n);
  const numerator=parts.reduce((v,x)=>v+BigInt(x.numerator)*(denominator/BigInt(x.denominator)),0n);
  assert.equal(numerator,BigInt(hp)*denominator);
  const [first,second]=o.components.map(x=>x.raw);
  assert.ok(BigInt(first.numerator)*BigInt(second.denominator)>=BigInt(second.numerator)*BigInt(first.denominator));
 }
 return {assertions:n,matrix_cases:matrix,split_cases:2000};
}
