// Diagnostic only; no production combat engine.
import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const D=Object.fromEntries(['dragons','enemies','elements','pve_stages'].map(k=>[k,get(k)]));
function analyzeCombat(D){
  // This is a static DPS/duration proxy, not the production 10 Hz battle engine.
  const stageResults=[];
  const attackDamage=(a,b)=>Math.max(1,Math.round(a.atk*100/(100+b.def)))*(.6+.4*(D.elements.find(e=>e.id===a.element)?.matchups[b.element]||1));
  for(const s of D.pve_stages){const lvl=s.recommended_dragon_level;const results=[];
    for(const profile of ["support_only","balanced","attack_only"]){
      const choices=profile==="balanced"?["defense","attack","support","attack","defense"]:Array(5).fill(profile==="support_only"?"support":"attack");
      let team=choices.slice(0,s.recommended_team_size).map((role,i)=>{const dragon=D.dragons.find(d=>d.role===role);const factor=(1+.04*(lvl-1))*(s.recommended_age==="juvenile"?.75:1);return {hp:dragon.base_stats.hp*factor,atk:dragon.base_stats.atk*factor,def:dragon.base_stats.def*factor,element:dragon.primary_element};});
      let foe=s.enemy_lineup.map(x=>{const e=D.enemies.find(e=>e.id===x.enemy_id),factor=1+.04*(x.level-1);return {hp:e.base_stats.hp*factor,atk:e.base_stats.atk*factor,def:e.base_stats.def*factor,element:e.element};});
      // focus sequentially, one attack per 2 sec; damage sum; no skills, healing, positioning or death during a hit until applied.
      let sec=0;while(sec<180&&team.some(x=>x.hp>0)&&foe.some(x=>x.hp>0)){let t=team.find(x=>x.hp>0),f=foe.find(x=>x.hp>0);let x=team.filter(v=>v.hp>0).reduce((a,v)=>a+attackDamage(v,f),0),y=foe.filter(v=>v.hp>0).reduce((a,v)=>a+attackDamage(v,t),0);f.hp-=x;t.hp-=y;sec+=2;}
      let win=foe.every(x=>x.hp<=0)&&team.some(x=>x.hp>0);results.push({profile,win,seconds:sec,in_target:sec>=30&&sec<=90});
    }stageResults.push({id:s.id,level:lvl,team_size:s.recommended_team_size,results});
  }return {status:"proxy_only",method:"focus sequentially, simultaneous basic attacks every 2 s, using level scaling, primary matchup and juvenile penalty; no active/passive skills, gear, movement, effects, resist, boss phases or RNG",stage_results:stageResults,scenarios:stageResults.length*3,wins:stageResults.flatMap(s=>s.results).filter(r=>r.win).length,within_30_90_seconds:stageResults.flatMap(s=>s.results).filter(r=>r.in_target).length};
}
console.log(JSON.stringify(analyzeCombat(D),null,2));
