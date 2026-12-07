// Balance calibration: clone-only, fixed cohort and held-out seeds, no catalog writes.
import {battle,D as combat} from './simulate-combat-10hz-prototype.mjs';
import {budget,D as economy} from './simulate-economy-v3.mjs';
import assert from 'node:assert/strict';
const ids=['PVE_004','PVE_008','PVE_016','PVE_020'];
const variants=[[1,1],[.95,.95],[.9,.9],[.85,.85],[.8,.8],[.75,.75],[.7,.7],[.65,.65],[.6,.6],[.55,.55]];
const seeds=Array.from({length:20},(_,i)=>Math.imul(i+10001,2654435761)>>>0);
const result=[];
for(const id of ids){
 const s=combat.pve_stages.find(x=>x.id===id),i=combat.pve_stages.indexOf(s);
 const available=new Set(['DRG_001',...combat.pve_stages.slice(0,i).map(x=>x.first_win.egg_species_id).filter(Boolean)]);
 const pool=combat.dragons.filter(x=>available.has(x.id)&&x.feature==='P1');
 const boss=s.enemy_lineup.find(x=>combat.enemies.find(e=>e.id===x.enemy_id).boss).enemy_id;
 const teams=[];
 for(const roles of [['defense','attack','support','attack'],['attack','attack','support','defense'],['support','attack','defense','support']]){
  const chosen=[];for(const role of roles.slice(0,s.recommended_team_size)){const x=pool.find(d=>d.role===role&&!chosen.includes(d.id))??pool.find(d=>!chosen.includes(d.id));chosen.push(x.id);}
  if(!teams.some(t=>JSON.stringify(t)===JSON.stringify(chosen)))teams.push(chosen);
 }
 if(id==='PVE_004'&&!teams.some(t=>t[0]==='DRG_001'))teams.push(['DRG_001']);
 for(const [hp,atk] of variants){
  const changed={...combat,enemies:combat.enemies.map(x=>x.id===boss?{...x,base_stats:{...x.base_stats,hp:Math.round(x.base_stats.hp*hp),atk:Math.round(x.base_stats.atk*atk)}}:x)};
  const cells=teams.map(team=>{
   const runs=seeds.map(seed=>battle(changed,s,'balanced',seed,{roles:team.map(id=>pool.find(x=>x.id===id).role),teamSize:team.length,playerSpecies:team,playerLevel:Math.min(40,s.recommended_dragon_level),collectReplay:false}));
   const wins=runs.filter(x=>x.win);return {team,wins:wins.length,n:runs.length,median_win_seconds:wins.length?wins.map(x=>x.seconds).sort((a,b)=>a-b)[Math.floor((wins.length-1)/2)]:null};
  });
  result.push({id,boss,hp,atk,cells});
 }
}
const budgets=[];
for(const growth of [.18,.12,.08,.04]){
 const changed={...economy,building_levels_release:economy.building_levels_release.map(x=>{
  if(x.building_id!=='BLD_007'||x.level<=17||growth===.18)return x;
  const rate=Math.floor(1695*Math.pow(1+growth,x.level-17));
  return {...x,rate_per_hour:rate,capacity:Math.floor(rate*x.buffer_hours)};
 })};
 for(const days of [365,730])for(const visits of [2,3,4])for(const policy of ['active','casual']){
  const x=budget(changed,visits,policy,{days,disableEvolution:true,stageLimit:3});
  budgets.push({growth,days,visits,policy,hq25_day:x.hq25_day,hq:x.hq,gold:x.resources.gold});
 }
}
assert(result.length===40&&budgets.length===48);
console.log(JSON.stringify({status:'calibration_only',pve:result,economy:budgets}));
