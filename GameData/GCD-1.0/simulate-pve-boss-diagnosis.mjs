// Boss diagnosis, candidate-only. Existing engine limitations remain; never overwrite pinned stats.
import assert from 'node:assert/strict';
import {battle,D} from './simulate-combat-10hz-prototype.mjs';
import {loadCatalog} from '../resolve-implementation.mjs';
const bossIds=['PVE_004','PVE_008','PVE_012','PVE_016','PVE_020'];
const progression=loadCatalog('progression_rules').data;
const variants=[['baseline',1,1,1],['hp_85',.85,1,1],['atk_85',1,.85,1],['def_85',1,1,.85],['hp_atk_85',.85,.85,1],['hp_70_atk_85',.70,.85,1]];
const full=process.argv.includes('--full'),n=full?100:12;
const seeds=offset=>Array.from({length:n},(_,i)=>Math.imul(i+offset,2654435761)>>>0);
const result=[];
for(const id of bossIds){
 const stage=D.pve_stages.find(x=>x.id===id),index=D.pve_stages.indexOf(stage);
 const eligibleIds=new Set(['DRG_001',...D.pve_stages.slice(0,index).map(x=>x.first_win.egg_species_id).filter(Boolean)]);
 const pool=D.dragons.filter(x=>eligibleIds.has(x.id)&&x.feature==='P1');
 const bossId=stage.enemy_lineup.find(x=>D.enemies.find(e=>e.id===x.enemy_id).boss).enemy_id;
 const level=Math.min(stage.recommended_dragon_level,progression.rarity_level_cap[0]); // neutral potential, E0 Common scenario
 const teamSize=stage.recommended_team_size;
 const teams={};
 for(const [name,roles] of Object.entries({balanced:['defense','attack','support','attack','support'],attack_heavy:['attack','attack','support','defense','attack'],support_heavy:['support','attack','defense','support','attack']})){
  const chosen=[];for(const role of roles.slice(0,teamSize)){const x=pool.find(d=>d.role===role&&!chosen.includes(d.id))??pool.find(d=>!chosen.includes(d.id));assert.ok(x);chosen.push(x.id);}
  teams[name]=chosen;
 }
 if(id==='PVE_004')teams.starter=['DRG_001'];
 for(const [name,ids] of Object.entries(teams)){
  assert.equal(ids.length,teamSize);assert.ok(ids.every(x=>eligibleIds.has(x)));assert.equal(new Set(ids).size,ids.length);
  const roles=ids.map(x=>D.dragons.find(d=>d.id===x).role);
  const measure=(d,group)=>seeds(group).map(seed=>battle(d,stage,name,seed,{roles,teamSize,playerSpecies:ids,playerLevel:level,collectReplay:false}));
  const originals=measure(D,1);
  for(const [variant,hp,atk,def] of variants){
   const changed={...D,enemies:D.enemies.map(x=>x.id!==bossId?x:{...x,base_stats:{...x.base_stats,hp:Math.round(x.base_stats.hp*hp),atk:Math.round(x.base_stats.atk*atk),def:Math.round(x.base_stats.def*def)}})};
   const runs=variant==='baseline'?originals:measure(changed,1);
   const hold=full?measure(changed,10001):[];
   const summarize=a=>{const wins=a.filter(x=>x.win);return {n:a.length,wins:wins.length,timeouts:a.filter(x=>x.outcome==='timeout').length,defeats:a.filter(x=>x.outcome==='team_defeated').length,mean_remaining_hp:+(a.reduce((s,x)=>s+x.enemy_hp_fraction,0)/a.length).toFixed(4),median_win_seconds:wins.length?wins.map(x=>x.seconds).sort((a,b)=>a-b)[Math.floor((wins.length-1)/2)]:null};};
   assert.ok(runs.every(x=>x.seconds<=180&&x.enemy_hp_fraction>=0&&x.enemy_hp_fraction<=1));
   const paired=runs.reduce((a,x,i)=>a+Number(x.win)-Number(originals[i].win),0);
   result.push({stage:id,team:name,ids,level,variant,...summarize(runs),paired_net_wins:paired,holdout:full?summarize(hold):null});
  }
 }
}
assert.equal(D.pve_stages.length,20);
assert.equal(result.filter(x=>x.stage==='PVE_004'&&x.team==='starter').length,variants.length);
console.log(JSON.stringify({status:'experiment_only',trials:result.reduce((s,x)=>s+x.n+(x.holdout?.n??0),0),full,limits:'Prior-clear eggs only, conditional on claiming/hatching/raising; not proven affordable or reachable. E0 neutral Common cap, no gear/extra skills/genetics/complete engine. Paired seeds affect action order, not independent human outcomes. No balance or rollout approval.',rows:result},null,2));
