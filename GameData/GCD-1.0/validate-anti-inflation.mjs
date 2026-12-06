// Automatic catalog/ledger test (small smoke sample); full 1000-seed run via simulate-anti-inflation.mjs.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
function validate(c,buildings,levels,hqs){
 const ok=(b,m)=>{if(!b)throw Error(m);},rs=["gold","food","wood","stone","crystal"];
 ok(!c.enabled&&!c.offers.enabled&&c.offers.manual_confirm&&!c.offers.auto_spend,"flags");
 ok(c.hq_reference.length===25&&c.market.fee_percent===5&&!c.market.change_existing_rules,"catalog");
 ok(c.offers.types.length===5&&new Set(c.offers.types.map(t=>t.id)).size===5,"offer IDs");
 for(const row of c.hq_reference){for(const r of rs){const bs=buildings.filter(b=>b.produces===r&&b.unlock_hq<=row.hq);let rate=0,cap=0;for(const b of bs){const l=levels.find(l=>l.building_id===b.id&&l.level===Math.min(row.hq,b.max_level));const n=b.second_instance&&b.second_instance.hq<=row.hq?2:1;rate+=l.rate_per_hour*n;cap+=l.capacity*n;}ok(row.production[r].rate_per_hour===rate&&row.production[r].capacity===cap&&row.production[r].daily===rate*24,"reference drift");}
 ok(JSON.stringify(row.next_upgrade_cost)===JSON.stringify(hqs.find(h=>h.id===row.hq).next_upgrade?.cost??{}),"HQ cost drift");
 ok(row.offers.length===(row.hq>=18?5:0),"unlock");
 for(const o of row.offers){const t=c.offers.types.find(t=>t.id===o.id);ok(t&&Object.keys(o.cost).length===1&&o.cost[t.resource]===Math.ceil(row.production[t.resource].daily*t.days/c.offers.round_up_unit)*c.offers.round_up_unit&&o.cost[t.resource]>0,"offer price");}}
 ok(c.target_bands[0].hq_min===1&&c.target_bands.at(-1).hq_max===25&&c.target_bands.every((b,i)=>b.min_percent<=b.max_percent&&(!i||b.hq_min===c.target_bands[i-1].hq_max+1)),"target ranges");
 ok(c.simulation.seeds_per_case>=1000&&c.simulation.days.at(-1)>=730,"sample sizes");
}
function simulate(c){
 const rs=["gold","food","wood","stone","crystal"],s=c.simulation, out=[];
 function rng(seed){let x=seed>>>0||1;return ()=>{x^=x<<13;x^=x>>>17;x^=x<<5;return (x>>>0)/4294967296;};}
 const quant=(a,p)=>a.sort((a,b)=>a-b)[Math.floor((a.length-1)*p)];
 for(const hq of s.hq)for(const cohort of s.cohorts)for(const shock of s.shocks){
  const row=c.hq_reference[hq-1],daily=rs.map(r=>{const p=row.production[r];return Math.floor(Math.min(p.capacity,p.rate_per_hour*(1+shock.bonus)*24/cohort.visits))*cohort.visits+Math.floor(p.daily*shock.extra_mint);});
  const prices=rs.map(r=>row.offers.find(o=>r in o.cost)?.cost[r]??0), reserve=rs.map(r=>Math.max(row.production[r].daily*c.offers.reserve_days,row.next_upgrade_cost[r]??0)),results=s.days.map(day=>({day,baseline:rs.map(()=>[]),trial:rs.map(()=>[]),ratios:rs.map(()=>[])}));
  for(let seed=1;seed<=s.seeds_per_case;seed++){
   const random=rng(seed*2654435761>>>0),base=reserve.slice(),trial=reserve.slice(),mint=rs.map(()=>0),burn=rs.map(()=>0);let day=0,at=0;
   while(day<s.days.at(-1)){
    const next=Math.min(day+7,s.days[at],7*(Math.floor(day/7)+1)),delta=next-day;
    for(let i=0;i<rs.length;i++){
     const gain=daily[i]*delta,core=Math.floor(daily[i]*cohort.core)*delta;
     base[i]+=gain-core;trial[i]+=gain-core;mint[i]+=gain;burn[i]+=core;
     if(next%7===0){const wants=random()<cohort.adoption;if(wants&&prices[i]>0&&trial[i]-prices[i]>=reserve[i]){trial[i]-=prices[i];burn[i]+=prices[i];}}
     if(trial[i]<reserve[i]||trial[i]>base[i]||trial[i]!==reserve[i]+mint[i]-burn[i])throw Error("ledger invariant");
    }
    day=next;
    if(day===s.days[at]){for(let i=0;i<rs.length;i++){results[at].baseline[i].push(base[i]);results[at].trial[i].push(trial[i]);results[at].ratios[i].push(mint[i]?burn[i]/mint[i]:null);}at++;}
   }
  }
  out.push({hq,cohort:cohort.id,shock:shock.id,daily_income:Object.fromEntries(rs.map((r,i)=>[r,daily[i]])),checkpoints:results.map(m=>({day:m.day,resources:Object.fromEntries(rs.map((r,i)=>[r,{baseline_p50:quant(m.baseline[i],.5),trial_p50:quant(m.trial[i],.5),trial_p90:quant(m.trial[i],.9),sink_ratio_p50:daily[i]?+quant(m.ratios[i],.5).toFixed(4):null}]))}))});
 }
 return out;
}
const c=get('anti_inflation_rules');validate(c,get('buildings'),get('building_levels_release'),get('hq_levels_release'));const smoke={...c,simulation:{...c.simulation,seeds_per_case:4}};const a=simulate(smoke),b=simulate(smoke);if(JSON.stringify(a)!==JSON.stringify(b)||a.length!==75)throw Error('nondeterministic or incomplete');for(const x of a)for(const m of x.checkpoints)for(const r of Object.values(m.resources)){if(r.trial_p50>r.baseline_p50||((x.cohort==='hoarder'||x.hq<18)&&r.trial_p50!==r.baseline_p50))throw Error('opt-out mismatch');}console.log('PASS anti-inflation catalog + ledger + opt-out + repeatability');
