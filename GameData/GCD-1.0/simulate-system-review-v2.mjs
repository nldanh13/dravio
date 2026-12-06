// Offline sensitivity model. No DB, live quotas, full player simulation or activation.
import {readFileSync} from 'node:fs';
import {execFileSync} from 'node:child_process';
import {fileURLToPath,pathToFileURL} from 'node:url';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const s=get('system_review_v2'),r=get('research'),a=get('anti_inflation_rules');
const sum=(arr)=>arr.reduce((n,x)=>n+x,0);
export function run(){
 const baseline=JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL('simulate-budget-365.mjs',import.meta.url))],{encoding:'utf8'}));
 const academy=r.filter(x=>s.academy.tech_ids.includes(x.id)),cost={};for(const x of academy)for(const l of x.levels)for(const [k,v] of Object.entries(l.cost))cost[k]=(cost[k]||0)+v;
 const economy=[];for(const row of baseline)for(const days of [180,365])for(const adoption of s.shop.optional_sink_adoption){
 let bonus=0,shop=0,festival=0;for(let day=0;day<days;day++){const hq=row.milestones.filter(x=>x.day<=day).at(-1).hq,d=s.daily.rows[hq-1];bonus+=Math.max(0,5*d.task_gold+d.milestone_gold-200);if(day%7===0){if(hq>=18){shop+=s.shop.existing_gold_weekly_cap*adoption;const ref=a.hq_reference[hq-1].offers.find(o=>o.id==='ECO_FEST_GOLD');festival+=(ref?.cost.gold||0)*adoption;}}}
 economy.push({visits:row.visits_per_day,policy:row.policy,days,adoption,baseline_hq25_day:row.hq25_day,baseline_final_gold_365:days===365?row.resources.gold:null,additional_daily_gold_max:bonus,shop_gold_upper_bound:shop,festival_gold_upper_bound:festival,academy_all_levels_gold_upper_bound:cost.gold,net_delta_upper_bound_assumptions:bonus-shop-festival-cost.gold,not_balance_forecast:true});}
 // Supply/demand toy market, no new mint, integer units, independent scenario only.
 const market=[];for(const mode of ['synchronized','specialized']){let offered=0,wanted=0,matched=0;for(let k=0;k<4;k++){let supply=0,demand=0;for(let i=0;i<120;i++){const delta=mode==='synchronized'?[30,30,-20,-20][k]:i%4===k?40:-12;if(delta>0)supply+=delta;else demand-=delta;}offered+=supply;wanted+=demand;matched+=Math.min(supply,demand);}market.push({mode,offered,wanted,matched,unit_fill_fraction:offered?matched/offered:0});}
 const quota=[];for(const rooms of [1,5,10])for(const listeners of [20,50,100]){const sends=rooms*6/60;const current=sends*(listeners+2),batchSignal=sends*(listeners+1);quota.push({rooms,listeners,current_per_second:current,current_monthly:current*8*3600*30,notification_per_second_no_batch:batchSignal,warning:current>=s.chat.warning.messages_per_second,connection_warning:rooms*listeners>=s.chat.warning.connections});}
 return {economy,academy_cost:cost,market,quota,limits:'Baseline milestones fixed; arithmetic upper-bound sensitivity, no feedback on production, timing, resource reservations, academy progress, real market matching or player behavior. 180d wallet not available. Quota assumptions only, no billing/traffic measurement.'};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(run(),null,2));
