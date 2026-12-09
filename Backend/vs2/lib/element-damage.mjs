// D09 Detail §2–5 / D13 Detail §6, local-review elemental components.
// Input base HP is the already rounded D13 step-1 result. Current ATK/DEF,
// eligibility, resistance gear/skill sources and mastery/affinity provenance
// belong to the future trusted snapshot assembler, not client input.
// Return exact fractions (decimal strings), not an actual HP mutation.
// No RNG/crit, status pipeline, reaction application, shield or final hit.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid elemental fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
function gcd(a,b){while(b){const t=a%b;a=b;b=t;}return a;}
function rat(n,d=1n){need(n>=0n&&d>0n,'fraction');const g=gcd(n,d);return [n/g,d/g];}
const mul=(a,b)=>rat(a[0]*b[0],a[1]*b[1]);
const add=(a,b)=>rat(a[0]*b[1]+b[0]*a[1],a[1]*b[1]);
const frac=(n,d=1)=>rat(BigInt(n),BigInt(d));
const serialize=a=>({numerator:String(a[0]),denominator:String(a[1])});
function percent100(x){need([0.8,1,1.2].includes(x),'matchup');return x===0.8?80:x===1?100:120;}
export function compileElementDamageRules(m,load){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const e=load('element_rules').data,c=load('combat_rules').data,el=load('elements').data;
 need(e.neutral_damage_fraction===0.6&&e.element_damage_fraction===0.4&&e.primary_component_min_fraction===0.5&&e.max_elements===3&&e.max_secondary_active_per_hit===1,'split');
 need(e.primary_resist_pct===15&&e.secondary_resist_pct===10&&e.resist_cap_pct===c.element_resistance_max_percent&&e.resist_cap_pct===60&&e.penetration_cap_pct===c.element_penetration_max_percent&&e.penetration_cap_pct===20,'resist');
 need(e.mastery_level_max===10&&e.mastery_bonus_percent.length===11&&e.mastery_bonus_percent.every((x,i)=>x===2*i),'mastery');
 need(e.team_synergy_pct['2']===3&&e.team_synergy_pct['3']===5&&e.team_synergy_pct['4']===6&&e.team_synergy_pct['5']===6&&c.max_team_size===5,'synergy');
 need(Array.isArray(el)&&el.length===9&&new Set(el.map(x=>x.id)).size===9,'elements');
 const ids=el.map(x=>x.id);
 const elements=el.map(x=>{
  need(Object.keys(x.matchups).length===9&&ids.every(id=>Object.hasOwn(x.matchups,id)),'matrix');
  need(x.primary_affinity_min===60&&x.primary_affinity_max===100&&x.secondary_affinity_min===10&&x.secondary_affinity_max===80&&x.resistance_primary_percent===15&&x.resistance_secondary_percent===10,'affinity');
  return {id:x.id,matchups:Object.fromEntries(ids.map(id=>[id,percent100(x.matchups[id])]))};
 });
 return freeze({elements,neutral_pct:60,element_pct:40,primary_resist_bp:1500,secondary_resist_bp:1000,
  resist_cap_bp:6000,penetration_cap_bp:2000,mastery_bonus:[...e.mastery_bonus_percent],
  synergy_pct:[0,0,3,5,6,6]});
}
function element(r,id){return r.elements.find(e=>e.id===id);}
function entries(r,list){
 need(Array.isArray(list)&&list.length>=1&&list.length<=3&&new Set(list.map(x=>x.id)).size===list.length,'element ownership');
 need(list.every((x,i)=>element(r,x.id)&&int(x.affinity,i===0?60:10,i===0?100:80)&&int(x.mastery_level,0,10)),'element values');
 return list;
}
// Keep designated primary even when secondary affinity becomes larger.
// Equal eligible highest secondary affinity is not resolved by D09 §2;
// block rather than invent a tie breaker. "eligible" is trusted skill data.
export function planElementSplit(r,baseHp,owned,eligibleSecondary,elemental){
 need(int(baseHp,1)&&typeof elemental==='boolean','base');
 if(!elemental){
  need(Array.isArray(eligibleSecondary)&&eligibleSecondary.length===0,'neutral eligibility');
  return freeze({kind:'split',neutral:serialize(frac(baseHp)),components:[]});
 }
 entries(r,owned);
 need(Array.isArray(eligibleSecondary)&&new Set(eligibleSecondary).size===eligibleSecondary.length&&eligibleSecondary.every(id=>owned.slice(1).some(x=>x.id===id)),'eligible secondary');
 const p=owned[0],secondary=owned.slice(1).filter(x=>eligibleSecondary.includes(x.id)).sort((a,b)=>b.affinity-a.affinity);
 if(secondary.length>1&&secondary[0].affinity===secondary[1].affinity)return Object.freeze({kind:'blocked_secondary_tie'});
 const s=secondary[0],pool=mul(frac(baseHp),frac(r.element_pct,100)),neutral=mul(frac(baseHp),frac(r.neutral_pct,100));
 const pShare=s?(p.affinity>=s.affinity?frac(p.affinity,p.affinity+s.affinity):frac(1,2)):frac(1);
 const components=[{id:p.id,mastery_level:p.mastery_level,raw:serialize(mul(pool,pShare))}];
 if(s){const rest=rat(pShare[1]-pShare[0],pShare[1]);components.push({id:s.id,mastery_level:s.mastery_level,raw:serialize(mul(pool,rest))});}
 return freeze({kind:'split',neutral:serialize(neutral),components});
}
const parse=a=>rat(BigInt(a.numerator),BigInt(a.denominator));
function resistance(r,target,id,extra,pen){
 need(Array.isArray(target)&&target.length>=1&&target.length<=3&&new Set(target).size===target.length&&target.every(x=>element(r,x)),'target elements');
 need(int(extra,0,1000000)&&int(pen,0,1000000),'resist inputs');
 const base=target[0]===id?r.primary_resist_bp:target.includes(id)?r.secondary_resist_bp:0;
 const capped=Math.min(r.resist_cap_bp,base+extra),penetration=Math.min(r.penetration_cap_bp,pen);
 return Math.max(0,capped-penetration);
}
// A caller-supplied reaction plan is deliberately not accepted here.
// No implicit reaction multiplier: actual reaction validity/atomic consumption
// must be linked to the same hit and tick in the future integration.
export function elementalDamageComponents(r,obs){
 need(obs&&int(obs.base_hp,1)&&typeof obs.elemental==='boolean','observation');
 const split=planElementSplit(r,obs.base_hp,obs.owned,obs.eligible_secondary,obs.elemental);
 if(split.kind!=='split')return split;
 need(Array.isArray(obs.modifiers)&&obs.modifiers.length===split.components.length&&new Set(obs.modifiers.map(x=>x.id)).size===obs.modifiers.length&&obs.modifiers.every(x=>split.components.some(p=>p.id===x.id)),'modifier coverage');
 let total=parse(split.neutral);
 const components=split.components.map(p=>{
  const mod=obs.modifiers.find(x=>x.id===p.id);
  need(int(mod.same_element_team_count,1,5),'synergy count');
  const matchup=element(r,p.id).matchups[obs.target_elements?.[0]];
  const effective=resistance(r,obs.target_elements,p.id,mod.extra_resistance_bp,mod.penetration_bp);
  need(int(matchup,80,120),'target primary');
  const mastery=r.mastery_bonus[p.mastery_level],synergy=r.synergy_pct[mod.same_element_team_count];
  let out=parse(p.raw);
  for(const factor of [frac(matchup,100),frac(100+mastery,100),frac(10000-effective,10000),frac(100+synergy,100)])out=mul(out,factor);
  total=add(total,out);
  return {...p,matchup_pct:matchup,effective_resistance_bp:effective,mastery_bonus_pct:mastery,synergy_bonus_pct:synergy,adjusted:serialize(out)};
 });
 return freeze({kind:'components_only',neutral:split.neutral,components,total_before_crit_status_reaction:serialize(total)});
}
