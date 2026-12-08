// Steward convenience stress test adapted from simulate-budget-365 (original untouched): same budget model; "auto" banks full production buffers between visits (candidate auto-harvest). Spending still only at visits. Not runtime or forecast.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const D=Object.fromEntries(["hq_levels_release","building_levels_release","buildings","dragons","evolutions","pve_stages","recipes","genetics_rules"].map(k=>[k,get(k)]));
function budget(d,visits,policy,auto=false,visitHours=null){
 const money={gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50},spent={},earned={},jobs=[],builds=[{id:"BLD_003",level:1,buffer:0},{id:"BLD_004",level:1,buffer:0}],milestones=[{hq:1,day:0}];let hq=1,hq25=null,shortfalls=0,careDemand=0,feed=0,breed=0,evo=0,stage=0,craft=0,lastDay=-1,activeDragons=1;
 const defs=d.buildings.filter(b=>b.feature==="P1"&&!["BLD_001","BLD_002"].includes(b.id)),bmap=new Map(defs.map(x=>[x.id,x])),lmap=new Map(d.building_levels_release.map(x=>[x.id,x]));
 const getLevel=(b,L=b.level)=>lmap.get(b.id+"_"+String(L).padStart(2,"0"));
 const log=(o,c,k,v)=>{if(!o[c])o[c]={};o[c][k]=(o[c][k]||0)+v;};
 const debit=(cost,cat)=>{if(!Object.entries(cost).every(([k,v])=>money[k]>=v))return false;for(const [k,v] of Object.entries(cost)){money[k]-=v;log(spent,cat,k,v);}return true;};
 const credit=(k,v,cat)=>{money[k]+=v;log(earned,cat,k,v);};
 const schedule=(b,cost,seconds,kind,h)=>{if(!debit(cost,"construction"))return false;jobs.push({b,at:h+seconds/3600,kind});return true;};
 const items={},award=r=>{for(const k of Object.keys(money))if(r[k])credit(k,r[k],"assumed_pve");for(const i of r.items||[])items[i.id]=(items[i.id]||0)+i.qty;};
 const interval=24/visits;
 for(let h=0;h<365*24;h+=.25){
  for(let i=jobs.length-1;i>=0;i--)if(jobs[i].at<=h+1e-8){const j=jobs.splice(i,1)[0];if(j.kind==="hq"){hq++;milestones.push({hq,day:+(h/24).toFixed(2)});if(hq===25)hq25=h/24;}else j.b.level++;}
  for(const b of builds)if(b.level&&bmap.get(b.id).produces){const l=getLevel(b);b.buffer=Math.min(l.capacity,b.buffer+l.rate_per_hour*.25);}
  const isVisit=visitHours?(typeof visitHours==='function'?visitHours(h):visitHours.some(v=>Math.abs((h%24)-v)<1e-8)):Math.abs(h/interval-Math.round(h/interval))<=1e-8;
  if(auto)for(const b of builds)if(b.level&&bmap.get(b.id).produces){const l=getLevel(b);if(b.buffer>=l.capacity){const qty=Math.floor(b.buffer);b.buffer-=qty;credit(bmap.get(b.id).produces,qty,"production");}}
  if(!isVisit)continue;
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
  let avail=(hq>=4?3:2)-jobs.length;
  for(const def of defs){if(avail<=0||hq<def.unlock_hq)continue;const n=builds.filter(b=>b.id===def.id).length,want=def.second_instance&&hq>=def.second_instance.hq?2:1;if(n<want){const b={id:def.id,level:0,buffer:0};if(schedule(b,n?def.second_instance.cost:def.base_cost,def.base_seconds,"new",h)){builds.push(b);avail--;}}}
  const nextHQ=d.hq_levels_release[hq-1].next_upgrade;if(nextHQ&&avail>0&&!jobs.some(j=>j.kind==="hq")&&schedule(null,nextHQ.cost,nextHQ.seconds,"hq",h))avail--;
  for(const b of builds.filter(b=>b.level>0&&b.level<Math.min(hq,bmap.get(b.id).max_level)&&!jobs.some(j=>j.b===b)).sort((a,b)=>a.level-b.level)){if(avail<=0)break;const l=getLevel(b,b.level+1);if(!l)continue;const cost={...l.cost_each_step};if(nextHQ&&!jobs.some(j=>j.kind==="hq")&&!Object.entries(cost).every(([r,v])=>money[r]-v>=(nextHQ.cost[r]||0)*.4))continue;if(schedule(b,cost,l.seconds_each_step,"upgrade",h))avail--;}
  if(Object.values(money).some(v=>v<0))throw Error("negative wallet");
 }
 return {visits_per_day:visits,policy,days:365,hq,hq25_day:hq25===null?null:+hq25.toFixed(2),assumed_first_clears:stage,assumed_roster_size:activeDragons,care_demand:careDemand,care_shortfall_visits:shortfalls,xp_food_budget:feed,breeding_budget_paid:breed,evolution_budget_paid:evo,craft_budget_paid:craft,resources:money,spent,earned,milestones};
}
const prod=r=>Object.fromEntries(['gold','food','wood','stone','crystal'].map(k=>[k,r.earned.production?.[k]||0]));
const rows=[];
const cases=[...[2,3,4].map(v=>({id:v+'_even',visits:v,schedule:null})),{id:'2_office',visits:2,schedule:[7,21]},{id:'3_office',visits:3,schedule:[7,12.5,21]},{id:'1_evening',visits:1,schedule:[21]},{id:'2_busy_every_3rd_day_1',visits:2,schedule:h=>{const t=h%24,day=Math.floor(h/24);return Math.abs(t-21)<1e-8||(day%3!==2&&Math.abs(t-7)<1e-8);}}];
for(const c of cases)for(const policy of ['active','casual']){
 const f2p=budget(D,c.visits,policy,false,c.schedule),auto=budget(D,c.visits,policy,true,c.schedule),a=prod(f2p),b=prod(auto);
 rows.push({case:c.id,policy,f2p_hq25_day:f2p.hq25_day,auto_hq25_day:auto.hq25_day,hq25_days_saved:f2p.hq25_day==null||auto.hq25_day==null?null:+(f2p.hq25_day-auto.hq25_day).toFixed(2),
  production_gain_pct:Object.fromEntries(Object.keys(a).map(k=>[k,a[k]?+((b[k]-a[k])/a[k]*100).toFixed(2):0])),f2p_production:a,auto_production:b});
}
console.log(JSON.stringify(rows,null,2));
