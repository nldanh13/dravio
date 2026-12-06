// Catalog-driven offline candidate model; not server breeding or release evidence.
import {readFileSync} from 'node:fs';
import {pathToFileURL} from 'node:url';
import assert from 'node:assert/strict';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const G=get('genetics_rules'), L=get('lineage_rules').gene, E=get('element_rules'), D=get('dragons'), B=get('breeding'), loci=get('genetics'), ids=get('elements').map(x=>x.id), species=new Map(D.map(x=>[x.id,x]));
const pairKey=(a,b)=>[a,b].sort().join('__'), pairs=new Map(B.map(x=>[pairKey(...x.parent_species_ids),x]));
const sum=x=>x.reduce((a,b)=>a+b,0), clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
function rng(seed){let s=seed>>>0;return ()=>((s=(Math.imul(s,1664525)+1013904223)>>>0)/4294967296);}
function choose(weights,r){let u=r();for(const w of weights){u-=w.p;if(u<0)return w;}return weights.at(-1);}
const rarity=(a,b,r)=>clamp(Math.floor((a+b)/2)+choose(G.rarity_delta_weights,r).delta,0,G.rarity_cap_index);
const ancient=(a,b,r)=>{const inherited=[a,b].map(x=>x.ancient&&r()<L.inherit_probability_per_carrier_parent).some(Boolean);return {carrier:inherited||([a,b].some(x=>x.e2)&&r()<L.new_mutation_probability),inherited};};
// Snapshot ancestors at depth 1/2, including identity at depth 0 for direct relationships.
const kin=(a,b)=>{const A=new Set([a.id,...a.ancestors.flat()]);return [b.id,...b.ancestors.flat()].some(x=>A.has(x));};
const ancestors=(a,b)=>[[a.id,b.id],[...new Set([...a.ancestors[0]||[],...b.ancestors[0]||[]])]];
const mutation=Object.fromEntries(G.mutation.map(x=>[x.kind,x.base]));
const diploid=loci.filter(x=>x.kind==='diploid');
function founder(def,id,r,opts={}){
 const secondary=opts.secondary||[];
 return {id,species:def.id,rarity:opts.rarity??0,potential:[...def.genome_baseline],ancestors:[],primary:def.primary_element,affinity:80,secondary,ancient:!!opts.ancient,e2:!!opts.e2,genes:diploid.map(l=>[choose(l.alleles.map((a,i)=>({id:a,p:l.founder_weights[i]})),r).id,choose(l.alleles.map((a,i)=>({id:a,p:l.founder_weights[i]})),r).id])};
}
function normalize(p,budget){while(sum(p)>budget)p[p.indexOf(Math.max(...p))]--;return p;}
function breed(a,b,r,id){
 const rule=pairs.get(pairKey(a.species,b.species));if(!rule||kin(a,b))return null;
 const childSpecies=choose(rule.child_species_weights.map(w=>({id:w.id,p:w.probability_bp/10000})),r).id, tier=rarity(a.rarity,b.rarity,r),budget=G.potential_budgets[tier];
 const p=normalize(a.potential.map((x,i)=>clamp(Math.round((x+b.potential[i])/2+G.polygenic_sigma*Math.sqrt(-2*Math.log(Math.max(r(),1e-12)))*Math.cos(2*Math.PI*r())),G.locus_min,G.locus_max)),budget);
 // Independent base event draws are an explicit candidate assumption; full expression/research not modeled.
 const events=Object.fromEntries(Object.entries(mutation).map(([k,v])=>[k,r()<v]));let bonus=0;
 if(events.potential){const eligible=p.map((x,i)=>x<G.locus_max?i:-1).filter(i=>i>=0);if(eligible.length){p[eligible[Math.floor(r()*eligible.length)]]++;bonus=Math.max(0,sum(p)-budget);}}
 const primary=(r()<G.element.primary_parent_probability?a:b).primary;
 const pool=new Map();for(const e of [...a.secondary,...b.secondary])if(e.id!==primary)pool.set(e.id,Math.max(e.affinity,pool.get(e.id)||0));
 let secondary=[...pool].filter(()=>r()<G.element.secondary_probability_per_distinct_parent_allele).map(([id,affinity])=>({id,affinity})).sort((a,b)=>b.affinity-a.affinity||a.id.localeCompare(b.id)).slice(0,G.element.max_secondary);
 let pendingReplacement=false;
 if(events.element){const rest=ids.filter(x=>x!==primary&&!secondary.some(y=>y.id===x));if(rest.length){if(secondary.length<G.element.max_secondary)secondary.push({id:rest[Math.floor(r()*rest.length)],affinity:10});else pendingReplacement=true;}}
 // Affinity allocation candidate: keep primary 80, cap secondary at 80, reduce low-ranked extras to budget; no silent replacement at cap.
 let remaining=E.affinity_budget[tier]-80;secondary=secondary.map(x=>{const aff=clamp(x.affinity,10,Math.min(80,remaining-(secondary.length-1-secondary.indexOf(x))*10));remaining-=aff;return {id:x.id,affinity:aff};});
 const special=ancient(a,b,r), genes=diploid.map((_,i)=>[a.genes[i][r()<G.diploid_parent_draw_probability?0:1],b.genes[i][r()<G.diploid_parent_draw_probability?0:1]]);
 const child={id,species:childSpecies,rarity:tier,potential:p,ancestors:ancestors(a,b),primary,affinity:80,secondary,ancient:special.carrier,e2:false,genes,bonus,events,pendingReplacement};
 assert(tier<=G.rarity_cap_index&&p.length===G.potential_loci.length&&p.every(x=>Number.isInteger(x)&&x>=G.locus_min&&x<=G.locus_max));
 assert(sum(p)<=budget+bonus&&bonus<=G.potential_mutation_extra_budget_cap&&(!bonus||events.potential));
 assert(new Set([primary,...secondary.map(x=>x.id)]).size===1+secondary.length&&1+secondary.length<=E.max_elements);
 assert(secondary.every(x=>x.affinity>=10&&x.affinity<=80)&&80+sum(secondary.map(x=>x.affinity))<=E.affinity_budget[tier]);
 assert(genes.every((x,i)=>a.genes[i].includes(x[0])&&b.genes[i].includes(x[1]))&&!child.e2);
 return child;
}
function close(count,n,p,label){const sigma=Math.sqrt(n*p*(1-p));assert(Math.abs(count-n*p)<=Math.max(1,6*sigma),label+' observed '+count+' expected '+n*p);}
export function run(){
 const r=rng(20261206), n=1000000, cases={eligible:0,ineligible:0,one_carrier:0,two_carriers:0};
 for(let i=0;i<n;i++){cases.eligible+=Number(ancient({e2:true},{},r).carrier);cases.ineligible+=Number(ancient({},{},r).carrier);cases.one_carrier+=Number(ancient({ancient:true},{},r).carrier);cases.two_carriers+=Number(ancient({ancient:true},{ancient:true},r).carrier);}
 close(cases.eligible,n,L.new_mutation_probability,'ancient eligible');assert.equal(cases.ineligible,0);close(cases.one_carrier,n,.5,'one carrier');close(cases.two_carriers,n,.75,'two carriers');
 const rates=[];for(let a=0;a<7;a++)for(let b=0;b<7;b++){const N=5000,h=Array(5).fill(0),expected=Array(5).fill(0);for(const w of G.rarity_delta_weights)expected[clamp(Math.floor((a+b)/2)+w.delta,0,G.rarity_cap_index)]+=w.p;for(let i=0;i<N;i++)h[rarity(a,b,r)]++;for(let k=0;k<5;k++)close(h[k],N,expected[k],'rarity '+a+','+b+','+k);rates.push({parents:[a,b],counts:h});}
 let valid=0,invalid=0;for(let i=0;i<D.length;i++)for(let j=i;j<D.length;j++){const a=founder(D[i],'a',r),b=founder(D[j],'b',r),c=breed(a,b,r,'c');assert.equal(!!c,D[i].family_id===D[j].family_id);if(c){valid++;assert(pairs.get(pairKey(a.species,b.species)).child_species_weights.some(x=>x.id===c.species));}else invalid++;}
 assert.equal(valid,B.length);
 const f=id=>({id,ancestors:[]}), child=(id,a,b)=>({id,ancestors:ancestors(a,b)});
 const a=f('a'),b=f('b'),c=f('c'),d=f('d'),e=f('e'),h=f('h'),i=f('i'),j=f('j'),x=child('x',a,b),y=child('y',a,b),half=child('half',a,c),z=child('z',x,d),w=child('w',y,e),far=child('far',z,h),far2=child('far2',w,i);
 const kinCases=[['self',a,a,true],['parent_child',a,x,true],['siblings',x,y,true],['half_siblings',x,half,true],['grandparent',a,z,true],['first_cousins',z,w,true],['unrelated',a,j,false],['distant_cousins',far,far2,false]];
 for(const [name,u,v,expected] of kinCases)assert.equal(kin(u,v),expected,name);
 const cohorts=[], mutations={appearance:0,potential:0,element:0,skill:0}, total={births:0,blocked:0};
 for(const family of [...new Set(D.map(x=>x.family_id))])for(const strategy of ['random','power','element','ancient']){
  const pool=D.filter(x=>x.family_id===family);
  let pop=Array.from({length:96},(_,k)=>{const def=pool[k%pool.length],s=ids.filter(x=>x!==def.primary_element);return founder(def,'F0-'+k,r,{rarity:k%5,secondary:[{id:s[k%s.length],affinity:20},{id:s[(k+1)%s.length],affinity:20}],e2:k%4===0,ancient:k%24===0});});
  for(let gen=1;gen<=10;gen++){
   const ordered=pop.slice();if(strategy==='random')for(let k=ordered.length-1;k>0;k--){let q=Math.floor(r()*(k+1));[ordered[k],ordered[q]]=[ordered[q],ordered[k]];}
   else ordered.sort((a,b)=>strategy==='power'?sum(b.potential)-sum(a.potential)||b.rarity-a.rarity:strategy==='element'?b.secondary.length-a.secondary.length||sum(b.secondary.map(x=>x.affinity))-sum(a.secondary.map(x=>x.affinity)):Number(b.ancient)-Number(a.ancient)||b.rarity-a.rarity);
   const next=[];let blocked=0;
   // Fixed parents may breed multiple times: not time/cooldown/ownership simulation. No unrelated injection.
   for(let k=0;k<96;k++){const a=ordered[k%(strategy==='random'?96:32)];let b;for(let off=1;off<ordered.length;off++){const q=ordered[(k+off)%ordered.length];if(!kin(a,q)){b=q;break;}blocked++;}
    if(!b)continue;const c=breed(a,b,r,'F'+gen+'-'+k);assert(c);next.push(c);for(const key of Object.keys(mutations))mutations[key]+=Number(c.events[key]);}
   total.births+=next.length;total.blocked+=blocked;cohorts.push({family,strategy,gen,births:next.length,blocked_attempts:blocked,mean_potential:next.length?sum(next.map(x=>sum(x.potential)))/next.length:null,ancient:next.filter(x=>x.ancient).length,legendary:next.filter(x=>x.rarity===4).length,three_elements:next.filter(x=>x.secondary.length===2).length});
   if(next.length<2)break;pop=next;
  }
 }
 assert(cohorts.some(x=>x.gen===10),'no F10');assert(total.births>0&&total.blocked>0);
 // Mutation rates measured independently; population selection is not an independent binomial sample.
 const mutation_counts={};for(const m of G.mutation){let k=0;for(let i=0;i<n;i++)k+=Number(r()<m.base);close(k,n,m.base,m.kind);mutation_counts[m.kind]=k;}
 return {model:'GENETICS_SIM_V2 candidate',seed:20261206,ancient_trials_per_case:n,ancient:cases,rarity_pair_count:rates.length,rarity_trials_per_pair:5000,valid_species_pairs:valid,blocked_species_pairs:invalid,kinship_cases:kinCases.map(x=>x[0]),mutation_counts,totals:total,cohorts,rarity_counts:rates,limits:'No production engine; species-specific cap not in dragons catalog, uses global Legendary cap; no biology, cooldown, full mutation expression/affinity inheritance or E2 progression; eligible founders synthetic; new ancient roll only if not inherited; same-gen populations can stall and are reported, not silently replenished.'};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(run(),null,2));
