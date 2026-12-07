// Run diagnostic experiments in CI and report a compact outcome. Never a quality PASS for the game.
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
const run=n=>JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL(n+'.mjs',import.meta.url))],{encoding:'utf8',maxBuffer:16*1024*1024}));
const pve=run('simulate-pve-boss-diagnosis'),gold=run('simulate-gold-sink-diagnosis');
assert.equal(pve.status,'experiment_only');assert.equal(gold.status,'experiment_only');
assert.equal(pve.rows.length,96);assert.equal(pve.trials,1152);
assert.equal(gold.rows.length,120);
const boss={};
for(const row of pve.rows){
 if(row.variant!=='baseline'&&row.variant!=='hp_atk_85'&&row.variant!=='hp_70_atk_85')continue;
 (boss[row.stage]??={})[row.team+' / '+row.variant]=[row.wins,row.n,row.timeouts,row.defeats,row.mean_remaining_hp,row.level];
}
const range=a=>[Math.min(...a),Math.max(...a)];
const economy={};
for(const days of [365,730]){
 const list=gold.rows.filter(x=>x.days===days),base=list.filter(x=>!x.uptake);
 economy[days]={baseline_gold:range(base.map(x=>x.gold_end)),hq25_day:range(base.map(x=>x.hq25_day)),weekly_net_after_hq25:range(base.map(x=>x.post_hq25_weekly_net)),scenarios:[...new Set(list.map(x=>x.price))].filter(Boolean).flatMap(price=>[.25,.5,1].map(uptake=>{const a=list.filter(x=>x.price===price&&x.uptake===uptake);return {price,uptake,gold:range(a.map(x=>x.gold_end)),purchases:range(a.map(x=>x.purchased)),unaffordable:range(a.map(x=>x.unaffordable))};}))};
}
console.log(JSON.stringify({status:'model_execution_pass_not_balance',boss_trials:pve.trials,model_boss_summary:boss,gold_scenarios:gold.rows.length,economy},null,2));
