// GCD 1.8: paired 365d budget stress; derives model from GCD 1.6 none participation. No real biology, market, research, gear, clinic or actual player data.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const d=Object.fromEntries(["hq_levels_release","building_levels_release","buildings","evolutions","pve_stages","recipes","genetics_rules","economy_cost_review"].map(k=>[k,get(k)]));
function budget(d,visits,policy,candidate){
const money={gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50},spent={},earned={},jobs=[],builds=[{id:"BLD_003",level:1,buffer:0},{id:"BLD_004",level:1,buffer:0}];
let hq=1,hq25=null,shortfalls=0,stage=0,lastDay=-1,activeDragons=1;
const defs=d.buildings.filter(b=>b.feature==="P1"&&!["BLD_001","BLD_002"].includes(b.id)),bmap=new Map(defs.map(x=>[x.id,x])),lmap=new Map(d.building_levels_release.map(x=>[x.id,x])),items={};
const c=d.economy_cost_review, hcost=new Map(c.hq.map(x=>[x.id,x.candidate])),bcost=new Map(c.building.map(x=>[x.id,x.candidate])),ecost=new Map(c.evolutions.map(x=>[x.id,x.candidate])),rcost=new Map(c.recipes.map(x=>[x.id,x.candidate]));
const getLevel=(b,L=b.level)=>lmap.get(b.id+"_"+String(L).padStart(2,"0"));
const log=(o,cat,k,v)=>{if(!o[cat])o[cat]={};o[cat][k]=(o[cat][k]||0)+v;};
const debit=(cost,cat)=>{if(!Object.entries(cost).every(([k,v])=>money[k]>=v))return false;for(const [k,v] of Object.entries(cost)){money[k]-=v;log(spent,cat,k,v);}return true;};
const credit=(k,v,cat)=>{money[k]+=v;log(earned,cat,k,v);};
const schedule=(b,cost,seconds,kind,h)=>{if(!debit(cost,"construction"))return false;jobs.push({b,at:h+seconds/3600,kind});return true;};
const award=r=>{for(const k of Object.keys(money))if(r[k])credit(k,r[k],"assumed_pve");for(const i of r.items||[])items[i.id]=(items[i.id]||0)+i.qty;};
const interval=24/visits;
for(let h=0;h<365*24;h+=.25){
for(let i=jobs.length-1;i>=0;i--)if(jobs[i].at<=h+1e-8){const j=jobs.splice(i,1)[0];if(j.kind==="hq"){hq++;if(hq===25)hq25=h/24;}else j.b.level++;}
for(const b of builds)if(b.level&&bmap.get(b.id).produces){const l=getLevel(b);b.buffer=Math.min(l.capacity,b.buffer+l.rate_per_hour*.25);}
if(Math.abs(h/interval-Math.round(h/interval))>1e-8)continue;
for(const b of builds)if(b.level&&bmap.get(b.id).produces){const qty=Math.floor(b.buffer);b.buffer-=qty;credit(bmap.get(b.id).produces,qty,"production");}
const day=Math.floor(h/24),cap=d.hq_levels_release[hq-1].dragon_cap;
activeDragons=Math.min(cap,1+Math.floor(day/(policy==="active"?7:14)));
const care=Math.ceil(activeDragons*interval*(policy==="active"?6:4.5));const paid=Math.min(care,money.food);debit({food:paid},"care_budget");if(paid<care)shortfalls++;
if(day!==lastDay){lastDay=day;
const next=d.pve_stages[stage];if(next&&hq>=next.unlock_hq&&day>=stage*(policy==="active"?4:8)){award(next.first_win);stage++;}
if(stage)for(let n=0;n<(policy==="active"?3:1);n++)award(d.pve_stages[stage-1].repeat_win);
const xp=Math.floor(Math.max(0,money.food-1000)*(policy==="active"?.1:.04));if(xp>0)debit({food:xp},"xp_budget");
const era=d.hq_levels_release[hq-1].era,f=d.genetics_rules.breed_cost.era_multipliers[era-1];
if(day%(policy==="active"?7:14)===0&&activeDragons>=2)debit({food:Math.round(500*f),gold:Math.round(300*f)},"breed_budget");
if(day%14===0){const tier=hq>=10?"E2":hq>=5?"E1":null,e=d.evolutions.find(x=>x.species_id==="DRG_001"&&x.branch==="guardian"&&x.tier===tier);if(e)debit(candidate?ecost.get(e.id):e.cost,"evolution_budget");}
const r=d.recipes.find(x=>x.id==="REC_002");if(day%7===0&&r.input_items.every(i=>(items[i.id]||0)>=i.qty)&&debit(candidate?rcost.get(r.id):r.cost,"craft_budget"))r.input_items.forEach(i=>items[i.id]-=i.qty);
}
let avail=(hq>=4?3:2)-jobs.length;
for(const def of defs){if(avail<=0||hq<def.unlock_hq)continue;const n=builds.filter(b=>b.id===def.id).length,want=def.second_instance&&hq>=def.second_instance.hq?2:1;if(n<want){const b={id:def.id,level:0,buffer:0};if(schedule(b,n?def.second_instance.cost:def.base_cost,def.base_seconds,"new",h)){builds.push(b);avail--;}}}
const nextHQ=d.hq_levels_release[hq-1].next_upgrade, costHQ=nextHQ&&(candidate?hcost.get(hq):nextHQ.cost);
if(nextHQ&&avail>0&&!jobs.some(j=>j.kind==="hq")&&schedule(null,costHQ,nextHQ.seconds,"hq",h))avail--;
for(const b of builds.filter(b=>b.level>0&&b.level<Math.min(hq,bmap.get(b.id).max_level)&&!jobs.some(j=>j.b===b)).sort((a,b)=>a.level-b.level)){if(avail<=0)break;const l=getLevel(b,b.level+1);if(!l)continue;const cost=candidate?bcost.get(l.id):l.cost_each_step;if(nextHQ&&!jobs.some(j=>j.kind==="hq")&&!Object.entries(cost).every(([r,v])=>money[r]-v>=(costHQ[r]||0)*.4))continue;if(schedule(b,cost,l.seconds_each_step,"upgrade",h))avail--;}
if(Object.values(money).some(v=>v<0))throw Error("negative wallet");
}
for(const [r,v] of Object.entries(money)){const init={gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50}[r],sum=o=>Object.values(o).reduce((n,c)=>n+(c[r]||0),0);if(v!==init+sum(earned)-sum(spent))throw Error("ledger");}
return {visits,policy,profile:candidate?"experiment_cost_review":"release_candidate",hq,hq25_day:hq25===null?null:+hq25.toFixed(2),care_shortfalls:shortfalls,resources:money,spent,earned};
}
const results=[2,3,4].flatMap(v=>["active","casual"].flatMap(p=>[false,true].map(c=>budget(d,v,p,c))));
console.log(JSON.stringify(results,null,2));
