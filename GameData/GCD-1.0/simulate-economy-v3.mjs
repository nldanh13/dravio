// V3 candidate stress model adapted from simulate-budget-365; original untouched. Not runtime or forecast.
// Budget stress test, not actual player simulation: 15-minute production/construction; fixed visit schedules, assumed roster growth and PvE success from HQ/day gates; budget debits for care, XP, breeding, evolution, and crafting, not real biological eligibility or job resolution. No quests, weekly rewards, gear enhancement, expansions, research, trade, raid or speedups; no catchup discount. No claimed actual combat or inheritance.
import {readFileSync} from 'node:fs';
import {loadCatalog,manifest,blobSha} from '../resolve-implementation.mjs';
import assert from 'node:assert/strict';
import {pathToFileURL} from 'node:url';
const keys=['hq_levels_release','building_levels_release','buildings','dragons','evolutions','pve_stages','recipes','genetics_rules'];
export const D=Object.fromEntries(keys.map(k=>[k,loadCatalog(k.replace(/_release$/,'')).data]));
function experiment(k){const path='GameData/GCD-1.0/'+k+'.json', entry=manifest.catalogs.find(x=>x.path===path);const bytes=readFileSync(new URL(k+'.json',import.meta.url));assert.equal(entry.role,'experiment');assert.equal(entry.git_blob_sha,blobSha(bytes));return JSON.parse(bytes).data;}
const reference=experiment('anti_inflation_rules').hq_reference,daily=experiment('system_review_v2').daily.rows;
export function budget(d,visits,policy,options={}){
 const days=options.days??365, uptake=options.uptake??0, dailyBonus=options.dailyBonus??false; let voluntarySkipped=0,hq25Checkpoint=null,optionalOffers=0,optionalPurchased=0,optionalDeclined=0,optionalUnaffordable=0;
 const money={gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50},spent={},earned={},jobs=[],builds=[{id:"BLD_003",level:1,buffer:0},{id:"BLD_004",level:1,buffer:0}],milestones=[{hq:1,day:0}];let hq=1,hq25=null,shortfalls=0,careDemand=0,feed=0,breed=0,evo=0,stage=0,craft=0,lastDay=-1,activeDragons=1;
 const defs=d.buildings.filter(b=>b.feature==="P1"&&!["BLD_001","BLD_002"].includes(b.id)),bmap=new Map(defs.map(x=>[x.id,x])),lmap=new Map(d.building_levels_release.map(x=>[x.id,x]));
 const getLevel=(b,L=b.level)=>lmap.get(b.id+"_"+String(L).padStart(2,"0"));
 const log=(o,c,k,v)=>{if(!o[c])o[c]={};o[c][k]=(o[c][k]||0)+v;};
 const debit=(cost,cat)=>{if(!Object.entries(cost).every(([k,v])=>money[k]>=v))return false;for(const [k,v] of Object.entries(cost)){money[k]-=v;log(spent,cat,k,v);}return true;};
 const credit=(k,v,cat)=>{money[k]+=v;log(earned,cat,k,v);};
 const schedule=(b,cost,seconds,kind,h)=>{if(!debit(cost,"construction"))return false;jobs.push({b,at:h+seconds/3600,kind});return true;};
 const items={},award=r=>{for(const k of Object.keys(money))if(r[k])credit(k,r[k],"assumed_pve");for(const i of r.items||[])items[i.id]=(items[i.id]||0)+i.qty;};
 const interval=24/visits;
 for(let h=0;h<days*24;h+=.25){
  for(let i=jobs.length-1;i>=0;i--)if(jobs[i].at<=h+1e-8){const j=jobs.splice(i,1)[0];if(j.kind==="hq"){hq++;milestones.push({hq,day:+(h/24).toFixed(2)});if(hq===25){hq25=h/24;hq25Checkpoint={gold:money.gold,earned:structuredClone(earned),spent:structuredClone(spent)};}}else j.b.level++;}
  for(const b of builds)if(b.level&&bmap.get(b.id).produces){const l=getLevel(b);b.buffer=Math.min(l.capacity,b.buffer+l.rate_per_hour*.25);}
  if(Math.abs(h/interval-Math.round(h/interval))>1e-8)continue;
  for(const b of builds)if(b.level&&bmap.get(b.id).produces){const qty=Math.floor(b.buffer);b.buffer-=qty;credit(bmap.get(b.id).produces,qty,"production");}
  const day=Math.floor(h/24),cap=d.hq_levels_release[hq-1].dragon_cap;
  // Cohort demand is specified externally, not actual roster or biology simulation.
  activeDragons=Math.min(cap,1+Math.floor(day/(policy==="active"?7:14)));
  const care=Math.ceil(activeDragons*interval*(policy==="active"?6:4.5));careDemand+=care;const paid=Math.min(care,money.food);debit({food:paid},"care_budget");if(paid<care)shortfalls++;
  if(day!==lastDay){lastDay=day;
   // Conditional workload budget; stage clears are assumed only at HQ and elapsed-day gates.
   const next=d.pve_stages[stage];if(next&&stage<(options.stageLimit??Infinity)&&hq>=next.unlock_hq&&day>=stage*(policy==="active"?4:8)){award(next.first_win);stage++;}
   if(stage){for(let n=0;n<(policy==="active"?3:1);n++)award(d.pve_stages[stage-1].repeat_win);}
   const xpBudget=Math.floor(Math.max(0,money.food-1000)*(policy==="active"?.1:.04));if(xpBudget>0&&debit({food:xpBudget},"xp_budget"))feed+=xpBudget;
   const era=d.hq_levels_release[hq-1].era,f=d.genetics_rules.breed_cost.era_multipliers[era-1];
   if(day%(policy==="active"?7:14)===0&&activeDragons>=2&&debit({food:Math.round(500*f),gold:Math.round(300*f)},"breed_budget"))breed++;
   if(!options.disableEvolution&&day%14===0){const tier=hq>=10?"E2":hq>=5?"E1":null,e=d.evolutions.find(x=>x.species_id==="DRG_001"&&x.branch==="guardian"&&x.tier===tier);if(e&&debit(e.cost,"evolution_budget"))evo++;}
   if(options.candidate && hq>=18 && day%7===0 && uptake>0){
    const ref=options.reference[hq-1],offer=ref.offers.find(o=>o.id==='ECO_FEST_GOLD');
    const want=Math.floor((180000+(offer?.cost.gold??0))*uptake),reserve=ref.production.gold.daily*3+(d.hq_levels_release[hq-1].next_upgrade?.cost.gold??0);
    // Aggregate budget sensitivity, not an actual fractional purchase or offer grant.
    const spend=Math.min(want,Math.max(0,money.gold-reserve));
    if(spend>0)debit({gold:spend},"candidate_optional_sink"); if(spend<want)voluntarySkipped++;
   }
   // Candidate-only integer purchases: one rotating cosmetic offer per week AFTER HQ25, no rewards or power in the model.
   if(options.wholeOffer&&hq===25&&day%7===0){
    optionalOffers++;const {price,uptake,seed=0}=options.wholeOffer;
    // deterministic demand scenario, not estimated real adoption; no fractional purchases.
    const offered=((Math.imul(optionalOffers+seed,2654435761)>>>0)/4294967296)<uptake;
    if(!offered)optionalDeclined++;
    else if(money.gold-price<(options.reserveGold??917712))optionalUnaffordable++;
    else if(debit({gold:price},'candidate_cosmetic_whole_offer'))optionalPurchased++;
   }
   if(dailyBonus){const q=options.daily[hq-1];credit("gold",5*q.task_gold+q.milestone_gold,"candidate_daily_gold");}
   const r=d.recipes.find(x=>x.id==="REC_002");if(day%7===0&&r.input_items.every(i=>(items[i.id]||0)>=i.qty)&&debit(r.cost,"craft_budget")){r.input_items.forEach(i=>items[i.id]-=i.qty);craft++;}
  }
  let avail=(hq>=4?3:2)-jobs.length;
  for(const def of defs){if(avail<=0||hq<def.unlock_hq)continue;const n=builds.filter(b=>b.id===def.id).length,want=def.second_instance&&hq>=def.second_instance.hq?2:1;if(n<want){const b={id:def.id,level:0,buffer:0};if(schedule(b,n?def.second_instance.cost:def.base_cost,def.base_seconds,"new",h)){builds.push(b);avail--;}}}
  const nextHQ=d.hq_levels_release[hq-1].next_upgrade;if(nextHQ&&avail>0&&!jobs.some(j=>j.kind==="hq")&&schedule(null,nextHQ.cost,nextHQ.seconds,"hq",h))avail--;
  for(const b of builds.filter(b=>b.level>0&&b.level<Math.min(hq,bmap.get(b.id).max_level)&&!jobs.some(j=>j.b===b)).sort((a,b)=>a.level-b.level)){if(avail<=0)break;const l=getLevel(b,b.level+1);if(!l)continue;const cost={...l.cost_each_step};if(nextHQ&&!jobs.some(j=>j.kind==="hq")&&!Object.entries(cost).every(([r,v])=>money[r]-v>=(nextHQ.cost[r]||0)*.4))continue;if(schedule(b,cost,l.seconds_each_step,"upgrade",h))avail--;}
  if(Object.values(money).some(v=>v<0))throw Error("negative wallet");
 }
 return {visits_per_day:visits,policy,days,hq,hq25_day:hq25===null?null:+hq25.toFixed(2),assumed_first_clears:stage,assumed_roster_size:activeDragons,care_demand:careDemand,care_shortfall_visits:shortfalls,xp_food_budget:feed,breeding_budget_paid:breed,evolution_budget_paid:evo,craft_budget_paid:craft,resources:money,spent,earned,milestones,voluntary_skipped:voluntarySkipped,hq25_checkpoint:hq25Checkpoint,optional_offers:optionalOffers,optional_purchased:optionalPurchased,optional_declined:optionalDeclined,optional_unaffordable:optionalUnaffordable};
}

if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
const rows=[],smoke=process.argv.includes('--smoke');
for(const days of smoke?[30,365]:[30,90,180,365,730])for(const visits of smoke?[2]:[2,3,4])for(const policy of ['active','casual'])for(const scenario of [{uptake:0,dailyBonus:false},...([.1,.25,.5,1].map(u=>({uptake:u,dailyBonus:false}))),{uptake:.5,dailyBonus:true}]){
 const result=budget(D,visits,policy,{days,candidate:scenario.uptake>0,uptake:scenario.uptake,dailyBonus:scenario.dailyBonus,reference,daily,disableEvolution:true,stageLimit:3});
 const total=(x,k)=>Object.values(x).reduce((s,v)=>s+(v[k]??0),0);
 for(const [k,initial] of Object.entries({gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50}))assert.equal(result.resources[k],initial+total(result.earned,k)-total(result.spent,k));
 if(result.hq25_day!==null)assert(result.hq25_day>=180,'HQ25 floor');
 rows.push({...scenario,...result});
}
console.log(JSON.stringify({status:'experiment_only',limits:'Assumes PvE first 3 clears and repeated stage 3; E1/E2 off. Dynamic debits with reserve, synthetic adoption, no actual eligibility, gear, quests, expansion or research. No player prediction or activation.',rows},null,2));

}
