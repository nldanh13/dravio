// Expanded roster/seed matrix on the limited 10Hz prototype, not a full combat engine.
import assert from 'node:assert/strict';
import {pathToFileURL} from 'node:url';
import {battle,D} from './simulate-combat-10hz-prototype.mjs';
export const profiles={balanced:['defense','attack','support','defense','attack'],attack_heavy:['attack','defense','support','attack','attack'],attack_only:Array(5).fill('attack'),defense_heavy:['defense','attack','support','defense','defense'],support_heavy:['support','attack','defense','support','support'],support_only:Array(5).fill('support'),defense_only:Array(5).fill('defense')};
const mean=a=>a.reduce((s,x)=>s+x,0)/a.length;
const quantile=(a,p)=>a.slice().sort((x,y)=>x-y)[Math.ceil(a.length*p)-1];
export function run({full=false,focused=true}={}){
 const rows=[];let trials=0;
 for(const stage of D.pve_stages)for(const size of new Set([stage.recommended_team_size,5]))for(const [profile,roles] of Object.entries(profiles)){
 const n=full||focused&&stage.id==='PVE_020'?100:3;
 const runs=[];for(let i=0;i<n;i++){
  const seed=(Math.imul(i+1,2654435761)>>>0),r=battle(D,stage,profile,seed,{roles,teamSize:size,distinctSpecies:true,collectReplay:false});runs.push(r);trials++;
  assert(r.seconds<=D.combat_rules.max_seconds&&r.enemy_hp_fraction>=0&&r.enemy_hp_fraction<=1);
  assert(r.win===(r.outcome==='win'));if(r.outcome==='timeout')assert(r.seconds===D.combat_rules.max_seconds&&r.survivors>0&&r.enemy_hp_remaining>0);
  if(r.win)assert.equal(r.enemy_hp_remaining,0);
 }
 const wins=runs.filter(x=>x.win),timeouts=runs.filter(x=>x.outcome==='timeout').length,defeats=n-wins.length-timeouts;
 rows.push({stage:stage.id,team_size:size,profile,n,wins:wins.length,timeouts,defeats,win_rate:wins.length/n,timeout_rate:timeouts/n,median_seconds:quantile(runs.map(x=>x.seconds),.5),p90_seconds:quantile(runs.map(x=>x.seconds),.9),median_win_seconds:wins.length?quantile(wins.map(x=>x.seconds),.5):null,mean_enemy_hp_fraction:mean(runs.map(x=>x.enemy_hp_fraction)),mean_effective_dps:mean(runs.map(x=>x.player_damage/Math.max(.1,x.seconds))),mean_heal:mean(runs.map(x=>x.player_heal)),mean_shield_absorbed:mean(runs.map(x=>x.player_shield_absorbed)),mean_survivors:mean(runs.map(x=>x.survivors))});
 }
 const s=D.pve_stages.at(-1),opts={roles:profiles.balanced,teamSize:s.recommended_team_size,distinctSpecies:true};
 assert.deepEqual(battle(D,s,'balanced',11,opts),battle(D,s,'balanced',11,opts),'deterministic replay');
 return {model:'COMBAT_SIM_V2 prototype',full,trials,rows,limits:'Single innate skill, no full gear, tactics, collisions, elemental effects, all skills or runtime; roster sampling deterministic but not measured player cohorts. Five-r dragon test is exploratory even if eligibility differs; no boss stats changed. Replay size and CPU not benchmarked.'};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(run({full:process.argv.includes('--full')}),null,2));
