// Diagnostic only. Explicitly compare two provisional profiles; 15-min scheduler, fixed visits, no quest/buffs/free completion/food/other sinks.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
function simulate(hqLevels,buildingDefs,buildingLevels,visits,daysMax=730){
 const res={gold:1500,food:500,wood:1000,stone:600,crystal:0},jobs=[],builds=[],milestones=[{hq:1,day:0}],dt=.25,interval=24/visits;let hq=1,wait=0,buildHours=0;
 const floor=Math.floor,bmap=Object.fromEntries(buildingDefs.map(b=>[b.id,b])),levelMap=Object.fromEntries(buildingLevels.map(l=>[l.id,l])),prod=buildingDefs.filter(b=>b.feature==="P1"&&b.produces&&b.produces!=="food");
 function affordable(cost){return Object.entries(cost).every(([r,v])=>res[r]>=v);}
 function schedule(b,cost,duration,action,time){if(!affordable(cost))return false;for(const [r,v] of Object.entries(cost))res[r]-=v;jobs.push({b,finish:time+duration/3600,action});buildHours+=duration/3600;return true;}
 for(let h=0;h<=daysMax*24;h+=dt){
  for(let i=jobs.length-1;i>=0;i--)if(jobs[i].finish<=h+1e-8){const j=jobs.splice(i,1)[0];if(j.action==="hq"){hq++;milestones.push({hq,day:+(h/24).toFixed(2)});}else if(j.action==="new"){j.b.level=1;j.b.half=false;}else if(j.action==="half")j.b.half=true;else{j.b.level++;j.b.half=false;}}
  if(hq===25)return {visits_per_day:visits,completed:true,days:+(h/24).toFixed(2),milestones,resources:Object.fromEntries(Object.entries(res).map(([k,v])=>[k,floor(v)])),hq_wait_hours_at_visits:wait,build_hours:Math.round(buildHours)};
  for(const b of builds)if(b.level){let d=bmap[b.id],rate=d.rate_per_hour_lv1*1.18**(b.level-1),capH=8+.4*(b.level-1);if(b.half){rate=(rate+d.rate_per_hour_lv1*1.18**b.level)/2;capH+=.2;}b.buffer=Math.min(b.buffer+floor(rate)*dt,floor(rate)*capH);}
  if(Math.abs(h/interval-Math.round(h/interval))>1e-8)continue;
  for(const b of builds)if(b.level){let amount=floor(b.buffer);res[bmap[b.id].produces]+=amount;b.buffer-=amount;}
  let available=(hq>=4?3:2)-jobs.length;
  for(const d of prod)if(hq>=d.unlock_hq&&available>0){const count=builds.filter(b=>b.id===d.id).length,wanted=d.second_instance&&hq>=d.second_instance.hq?2:1;if(count<wanted){let b={id:d.id,level:0,half:false,buffer:0};if(schedule(b,count===1?d.second_instance.cost:d.base_cost,d.base_seconds,"new",h)){builds.push(b);available--;}}}
  const hd=hqLevels[hq-1].next_upgrade;if(available>0&&!jobs.some(j=>j.action==="hq")){if(schedule(null,hd.cost,hd.seconds,"hq",h))available--;else wait+=interval;}
  const sorted=builds.filter(b=>b.level&&b.level<hq&&!jobs.some(j=>j.b===b)).sort((a,b)=>a.level-b.level);
  for(const b of sorted){if(available<=0)break;const l=levelMap[b.id+"_"+String(b.level+1).padStart(2,"0")];if(!l)continue;const cost={...l.cost_each_step};if(builds.filter(x=>x.id===b.id).length>1&&builds.find(x=>x.id===b.id)!==b&&builds.find(x=>x.id===b.id).level>=b.level+1)for(const k of Object.keys(cost))cost[k]=floor(cost[k]*.7);const reserveOK=jobs.some(j=>j.action==="hq")||Object.entries(cost).every(([r,v])=>res[r]-v>=(hd.cost[r]||0)*.4);if(reserveOK&&schedule(b,cost,l.seconds_each_step,l.steps===1||b.half?"full":"half",h))available--;}
 }
 return {visits_per_day:visits,completed:false,hq,days:daysMax,milestones,resources:Object.fromEntries(Object.entries(res).map(([k,v])=>[k,floor(v)])),hq_wait_hours_at_visits:wait,build_hours:Math.round(buildHours)};
}
const profiles=get('release_profiles').profiles;console.log(JSON.stringify(profiles.map(p=>({profile:p.id,results:[2,3,4].map(v=>simulate(get(p.catalog_paths.hq_levels.replace('.json','')),get('buildings'),get(p.catalog_paths.building_levels.replace('.json','')),v))})),null,2));
