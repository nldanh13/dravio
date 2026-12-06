// Candidate-only sensitivity. Uses existing LIMITED prototype, never mutates catalog or flags.
import {battle,D} from './simulate-combat-10hz-prototype.mjs';
import {profiles} from './simulate-combat-v2.mjs';
import {pathToFileURL} from 'node:url';
export function run(n=20){
 const rows=[];
 for(const id of ['PVE_004','PVE_020']){
  const stage=D.pve_stages.find(x=>x.id===id);
  const boss=stage.enemy_lineup.find(x=>D.enemies.find(e=>e.id===x.enemy_id).boss).enemy_id;
  for(const scale of [1,.95,.9,.85]){
   const d={...D,enemies:D.enemies.map(x=>x.id===boss?{...x,base_stats:{...x.base_stats,hp:Math.round(x.base_stats.hp*scale)}}:x)};
   for(const size of new Set([stage.recommended_team_size,5]))for(const [profile,roles] of Object.entries(profiles)){
    const runs=Array.from({length:n},(_,i)=>battle(d,stage,profile,Math.imul(i+1,2654435761)>>>0,{roles,teamSize:size,distinctSpecies:true,collectReplay:false}));
    const wins=runs.filter(x=>x.win).length,timeouts=runs.filter(x=>x.outcome==='timeout').length;
    rows.push({stage:id,boss_hp_scale:scale,size,profile,n,wins,timeouts,defeats:n-wins-timeouts,win_rate:wins/n,timeout_rate:timeouts/n,mean_remaining_hp:runs.reduce((a,x)=>a+x.enemy_hp_fraction,0)/n});
   }
  }
 }
 return {status:'experiment_only',limits:'Limited innate-skill prototype; roster eligibility/gear/tactics not simulated. Five-dragon case exploratory. No balance approval.',rows};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(run(process.argv.includes('--full')?100:20),null,2));
