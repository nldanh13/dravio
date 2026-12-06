// Optional spending budget stress test, not player or biology simulation.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const D=Object.fromEntries(["hq_levels_release","building_levels_release","buildings","dragons","evolutions","pve_stages","recipes","genetics_rules","landmark_levels","landmark_projects","skill_training_fee","treatment_rules","tournament_rules","tournament_seasons"].map(k=>[k,get(k)]));
function budget(d,visits,policy,participation){
 const money={gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50},spent={},earned={},jobs=[],builds=[{id:"BLD_003",level:1,buffer:0},{id:"BLD_004",level:1,buffer:0}],milestones=[{hq:1,day:0}];let landmarkRanks={},landmarkEnd=0,landmarkStarts=0,landmarkCompleted=0,treatments=0,skillUpgrades=0,commissionCount=0;let hq=1,hq25=null,shortfalls=0,careDemand=0,feed=0,breed=0,evo=0,stage=0,craft=0,lastDay=-1,activeDragons=1;
 const defs=d.buildings.filter(b=>b.feature==="P1"&&!["BLD_001","BLD_002"].includes(b.id)),bmap=new Map(defs.map(x=>[x.id,x])),lmap=new Map(d.building_levels_release.map(x=>[x.id,x]));
 const getLevel=(b,L=b.level)=>lmap.get(b.id+"_"+String(L).padStart(2,"0"));
 const log=(o,c,k,v)=>{if(!o[c])o[c]={};o[c][k]=(o[c][k]||0)+v;};
 const debit=(cost,cat)=>{if(!Object.entries(cost).every(([k,v])=>money[k]>=v))return false;for(const [k,v] of Object.entries(cost)){money[k]-=v;log(spent,cat,k,v);}return true;};
 const credit=(k,v,cat)=>{money[k]+=v;log(earned,cat,k,v);};
 const schedule=(b,cost,seconds,kind,h)=>{if(!debit(cost,"construction"))return false;jobs.push({b,at:h+seconds/3600,kind});return true;};
 const items={},award=r=>{for(const k of Object.keys(money))if(r[k])credit(k,r[k],"assumed_pve");for(const i of r.items||[])items[i.id]=(items[i.id]||0)+i.qty;};
 const interval=24/visits;
 for(let h=0;h<365*24;h+=.25){
  for(let i=jobs.length-1;i>=0;i--)if(jobs[i].at<=h+1e-8){const j=jobs.splice(i,1)[0];if(j.kind==="hq"){hq++;milestones.push({hq,day:+(h/24).toFixed(2)});if(hq===25)hq25=h/24;}else if(j.kind==="landmark"){landmarkRanks[j.project_id]=j.rank;landmarkCompleted++;}else j.b.level++;}
  for(const b of builds)if(b.level&&bmap.get(b.id).produces){const l=getLevel(b);b.buffer=Math.min(l.capacity,b.buffer+l.rate_per_hour*.25);}
  if(Math.abs(h/interval-Math.round(h/interval))>1e-8)continue;
  for(const b of builds)if(b.level&&bmap.get(b.id).produces){const qty=Math.floor(b.buffer);b.buffer-=qty;credit(bmap.get(b.id).produces,qty,"production");}
  const day=Math.floor(h/24),cap=d.hq_levels_release[hq-1].dragon_cap;
  // Cohort demand is specified externally, not actual roster or biology simulation.
  activeDragons=Math.min(cap,1+Math.floor(day/(policy==="active"?7:14)));
  const care=Math.ceil(activeDragons*interval*(policy==="active"?6:4.5));careDemand+=care;const paid=Math.min(care,money.food);debit({food:paid},"care_budget");if(paid<care)shortfalls++;
  if(day!==lastDay){lastDay=day;
   // Conditional workload budget; stage clears are assumed only at HQ and elapsed-day gates.
   const next=d.pve_stages[stage];if(next&&hq>=next.unlock_hq&&day>=stage*(policy==="active"?4:8)){award(next.first_win);stage++;}
   if(stage){for(let n=0;n<(policy==="active"?3:1);n++)award(d.pve_stages[stage-1].repeat_win);}
   const xpBudget=Math.floor(Math.max(0,money.food-1000)*(policy==="active"?.1:.04));if(xpBudget>0&&debit({food:xpBudget},"xp_budget"))feed+=xpBudget;
   const era=d.hq_levels_release[hq-1].era,f=d.genetics_rules.breed_cost.era_multipliers[era-1];
   if(day%(policy==="active"?7:14)===0&&activeDragons>=2&&debit({food:Math.round(500*f),gold:Math.round(300*f)},"breed_budget"))breed++;
   if(day%14===0){const tier=hq>=10?"E2":hq>=5?"E1":null,e=d.evolutions.find(x=>x.species_id==="DRG_001"&&x.branch==="guardian"&&x.tier===tier);if(e&&debit(e.cost,"evolution_budget"))evo++;}
   const r=d.recipes.find(x=>x.id==="REC_002");if(day%7===0&&r.input_items.every(i=>(items[i.id]||0)>=i.qty)&&debit(r.cost,"craft_budget")){r.input_items.forEach(i=>items[i.id]-=i.qty);craft++;}
  }
  // Optional expense spending is opt-in and protected by a conservative wallet floor.
  // Stress-test purchases only; no real health, skill book, archive ownership or eligibility simulation.
  const refDaily={gold:0,food:0,wood:0,stone:0,crystal:0};
  for(const b of builds)if(b.level&&bmap.get(b.id).produces)refDaily[bmap.get(b.id).produces]+=24*getLevel(b).rate_per_hour;
  const reserve=Object.fromEntries(Object.keys(refDaily).map(k=>[k,Math.max(k==="food"?1000:0,refDaily[k]*3,(d.hq_levels_release[hq-1].next_upgrade?.cost[k]||0))]));
  const canSpend=cost=>Object.entries(cost).every(([k,v])=>money[k]-v>=(reserve[k]||0));
  const nth=participation==="high"?1:participation==="medium"?2:participation==="low"?4:Infinity;
  if(participation!=="none"&&hq>=18&&Math.abs(h%24)<1e-8){
    const day=Math.floor(h/24),era=d.hq_levels_release[hq-1].era,lev=hq>=25?40:25,m=1.5,n=5;
    if(day%(nth*7)===0){const pts=10,fee={gold:n*pts*Math.ceil((2+Math.floor(lev/5))*d.treatment_rules.era_multiplier[era-1]*m),food:n*pts*Math.ceil((1+Math.floor(lev/10))*m)};if(canSpend(fee)&&debit(fee,"treatment_budget"))treatments+=n;}
    if(day%(nth*7)===0){const fee={gold:Math.ceil(d.skill_training_fee.gold_by_target_level_base[5]*d.skill_training_fee.era_multipliers[era-1])};if(canSpend(fee)&&debit(fee,"skill_fee_budget"))skillUpgrades++;}
    // No recurring archive commission in model: unique target ownership is unmodelled.
  }
  let avail=(hq>=4?3:2)-jobs.length;
  for(const def of defs){if(avail<=0||hq<def.unlock_hq)continue;const n=builds.filter(b=>b.id===def.id).length,want=def.second_instance&&hq>=def.second_instance.hq?2:1;if(n<want){const b={id:def.id,level:0,buffer:0};if(schedule(b,n?def.second_instance.cost:def.base_cost,def.base_seconds,"new",h)){builds.push(b);avail--;}}}
  const nextHQ=d.hq_levels_release[hq-1].next_upgrade;if(nextHQ&&avail>0&&!jobs.some(j=>j.kind==="hq")&&schedule(null,nextHQ.cost,nextHQ.seconds,"hq",h))avail--;
  for(const b of builds.filter(b=>b.level>0&&b.level<Math.min(hq,bmap.get(b.id).max_level)&&!jobs.some(j=>j.b===b)).sort((a,b)=>a.level-b.level)){if(avail<=0)break;const l=getLevel(b,b.level+1);if(!l)continue;const cost={...l.cost_each_step};if(nextHQ&&!jobs.some(j=>j.kind==="hq")&&!Object.entries(cost).every(([r,v])=>money[r]-v>=(nextHQ.cost[r]||0)*.4))continue;if(schedule(b,cost,l.seconds_each_step,"upgrade",h))avail--;}
  if(participation!=="none"&&hq>=18&&avail>0&&!jobs.some(j=>j.kind==="landmark")&&h>=landmarkEnd){const options=d.landmark_levels.filter(x=>x.min_hq<=hq&&x.previous_rank===(landmarkRanks[x.project_id]||0)).sort((a,b)=>a.rank-b.rank||a.project_id.localeCompare(b.project_id));const pick=options.find(x=>canSpend(x.cost));if(pick&&debit(pick.cost,"landmarks")){jobs.push({b:null,kind:"landmark",project_id:pick.project_id,rank:pick.rank,at:h+pick.seconds/3600});landmarkEnd=h+pick.seconds/3600+24*(nth-1)*3;landmarkStarts++;}}
  if(Object.values(money).some(v=>v<0))throw Error("negative wallet");
 }
 return {visits_per_day:visits,policy,days:365,hq,hq25_day:hq25===null?null:+hq25.toFixed(2),assumed_first_clears:stage,assumed_roster_size:activeDragons,care_demand:careDemand,care_shortfall_visits:shortfalls,xp_food_budget:feed,breeding_budget_paid:breed,evolution_budget_paid:evo,craft_budget_paid:craft,resources:money,spent,earned,milestones,participation,landmarkStarts,landmarkCompleted,landmarkRanks,treatment_budget_purchases:treatments,skill_fee_budget_purchases:skillUpgrades};
}
console.log(JSON.stringify([2,3,4].flatMap(v=>['none','low','medium','high'].map(a=>budget(D,v,'active',a))),null,2));
