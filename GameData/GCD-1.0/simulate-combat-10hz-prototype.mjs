// 10Hz prototype: movement toward nearest enemy, windup, basic attacks, selected active effects, basic passive stats, seeded order, boss phases. Single innate skill per player; no complete elemental statuses/reactions, collision/pathfinding, gear, loadouts, all tactics/AI selectors, reflect, crit, accuracy, full stacking or runtime integration. JSON character length is not compressed replay byte size. No CPU benchmark. Not production battle engine or measured win rate.
import {readFileSync} from 'node:fs';
import {pathToFileURL} from 'node:url';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
export const D=Object.fromEntries(["skills","elements","combat_rules","basic_attacks","enemies","pve_stages","dragons"].map(k=>[k,get(k)]));
// Movement stops at the attack radius; roundoff at that boundary must still allow an attack.
const rangeEpsilonTiles = 1e-8;
export function battle(d,stage,profile,seed,options={}){
 let rng=seed>>>0;const rand=()=>((rng=(Math.imul(rng,1664525)+1013904223)>>>0)/4294967296);
 const rules=d.combat_rules,S=new Map(d.skills.map(x=>[x.id,x])),E=new Map(d.elements.map(x=>[x.id,x])),B=new Map(d.basic_attacks.map(x=>[x.id,x]));const hz=rules.tick_hz,log=[];let tick=0,hash=2166136261;const metrics={player_damage:0,enemy_damage:0,player_heal:0,player_shield_absorbed:0,boss_heal:0};
 const event=(type,a,b,v)=>{if(options.collectReplay===false)return;const s=[tick,type,a?.id||0,b?.id||0,Math.round(v||0)];log.push(s);for(const c of JSON.stringify(s))hash=Math.imul(hash^c.charCodeAt(0),16777619)>>>0;};
 function unit(def,side,i,lvl,age,xy,ids,basic){
  const f=(1+.04*(lvl-1))*age,st=def.base_stats;const x={id:side*10+i+1,side,x:xy[0],y:xy[1],hp:Math.round(st.hp*f),maxHp:Math.round(st.hp*f),atk:st.atk*f,def:st.def*f,speed:st.speed*age,element:def.primary_element,skills:ids.map(id=>S.get(id)).filter(Boolean),basic,next:0,cd:{},shield:0,shieldUntil:0,buffAtk:0,buffAtkUntil:0,buffDef:0,buffDefUntil:0,slowUntil:0,pending:null,phases:new Set(),phaseQueue:null};
  for(const s of x.skills){if(s.kind==="passive"&&s.activation_guard==="always"){let v=s.values_by_level[0]/100;if(s.effect==="defense_pct")x.def*=1+v;if(s.effect==="attack_pct")x.atk*=1+v;if(s.effect==="hp_pct"){x.maxHp=Math.round(x.maxHp*(1+v));x.hp=x.maxHp;}}}return x;
 }
 const roles=options.roles??(profile==="balanced"?["defense","attack","support","attack","support"]:Array(5).fill(profile==="attack_only"?"attack":"support"));
 const usedSpecies=new Set();const players=roles.slice(0,options.teamSize??stage.recommended_team_size).map((role,i)=>{const pool=d.dragons.filter(x=>x.role===role),start=(seed+i)%pool.length,r=options.playerSpecies?d.dragons.find(x=>x.id===options.playerSpecies[i]):options.distinctSpecies?(Array.from({length:pool.length},(_,k)=>pool[(start+k)%pool.length]).find(x=>!usedSpecies.has(x.id))??pool[start]):pool[start];if(!r)throw Error('Unknown explicit player species');usedSpecies.add(r.id);return unit(r,0,i,options.playerLevel??stage.recommended_dragon_level,stage.recommended_age==="juvenile"?.75:1,stage.battlefield.player_positions[i],[r.innate_skill_id],B.get(r.basic_attack_id));});
 const enemies=stage.enemy_lineup.map((e,i)=>{const r=d.enemies.find(x=>x.id===e.enemy_id),u=unit(r,1,i,e.level,1,stage.battlefield.enemy_positions[e.position],r.skill_ids,r.basic_attack);u.isBoss=r.boss;return u;});
 const all=[...players,...enemies],alive=(s)=>all.filter(x=>x.side===s&&x.hp>0),dist=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y),fraction=a=>a.hp/a.maxHp;
 const contribution=options.collectContribution?new Map(players.map((p,i)=>[p.id,{actor_id:p.id,position:i,damage_dealt:0,damage_taken:0,healing_done:0,shield_absorbed:0,reactions_triggered:null}])):null;
 const add=(a,key,v)=>{if(contribution?.has(a.id))contribution.get(a.id)[key]+=v;};
 const atk=a=>a.atk*(1+(a.buffAtkUntil>tick?a.buffAtk:0)),def=a=>a.def*(1+(a.buffDefUntil>tick?a.buffDef:0));
 function damage(a,b,coef,elemental=true){if(b.hp<=0)return;let ratio=1;if(elemental)ratio=.6+.4*(E.get(a.element)?.matchups[b.element]??1)*(a.element===b.element?.85:1);let v=Math.max(1,Math.round(atk(a)*coef*100/(100+def(b))*ratio));if(b.shieldUntil>tick){let ab=Math.min(b.shield,v);b.shield-=ab;v-=ab;if(b.side===0){metrics.player_shield_absorbed+=ab;add(b,'shield_absorbed',ab);}}const actual=Math.min(b.hp,v);b.hp=Math.max(0,b.hp-v);metrics[a.side===0?"player_damage":"enemy_damage"]+=actual;add(a,"damage_dealt",actual);add(b,"damage_taken",actual);event("hit",a,b,v);}
 const shield=(b,percent,seconds)=>{b.shield=Math.min(b.maxHp*.25,Math.max(b.shieldUntil>tick?b.shield:0,b.maxHp*percent/100));b.shieldUntil=tick+Math.ceil(seconds*hz);};
 function targets(a,s){
  const ally=s.effect.includes("heal")||s.effect.includes("shield")||s.effect.includes("buff"),pool=alive(ally?a.side:1-a.side),type=s.target,range=s.range_tiles||0,rad=s.area_radius_tiles||0,limit=s.max_targets||1;let eligible=pool.filter(b=>dist(a,b)<=range+rangeEpsilonTiles);
  if(type==="self")eligible=[a];
  else if(type==="allies_circle_self"||type==="enemy_circle_self"||type==="radius_2_tiles")eligible=pool.filter(b=>dist(a,b)<=rad+1e-8);
  else if(type==="enemy_circle_target"){const center=eligible.sort((b,c)=>dist(a,b)-dist(a,c)||b.id-c.id)[0];eligible=center?pool.filter(b=>dist(b,center)<=rad):[];}
  else if(type.includes("cone")){const center=eligible.sort((b,c)=>dist(a,b)-dist(a,c)||b.id-c.id)[0];if(center){const dx=center.x-a.x,dy=center.y-a.y,n=Math.hypot(dx,dy);eligible=eligible.filter(b=>{const xx=b.x-a.x,yy=b.y-a.y,m=Math.hypot(xx,yy);return !n||!m||(dx*xx+dy*yy)/(n*m)>=Math.cos((s.cone_angle_deg||90)*Math.PI/360);});}else eligible=[];}
  if(type.includes("other_ally"))eligible=eligible.filter(b=>b!==a);
  const cmp=type.includes("highest_atk")?(b,c)=>atk(c)-atk(b):type.includes("highest_max_hp")?(b,c)=>c.maxHp-b.maxHp:type.includes("highest_hp_fraction")?(b,c)=>fraction(c)-fraction(b):type.includes("highest_missing")?(b,c)=>(c.maxHp-c.hp)-(b.maxHp-b.hp):type.includes("lowest_hp")?(b,c)=>fraction(b)-fraction(c):type.includes("lowest_def")?(b,c)=>def(b)-def(c):type.includes("highest_def")?(b,c)=>def(c)-def(b):type.includes("fastest")?(b,c)=>c.speed-b.speed:type.includes("furthest")?(b,c)=>dist(a,c)-dist(a,b):(b,c)=>dist(a,b)-dist(a,c);
  eligible.sort((b,c)=>cmp(b,c)||b.id-c.id);
  const guard=s.activation_guard||"target_in_range",m=guard.match(/(?:target|self)_hp_fraction(<=|>=|<|>)([\d.]+)/);
  if(m){const compare=v=>m[1]==="<="?v<=+m[2]:m[1]===">="?v>=+m[2]:m[1]==="<"?v<+m[2]:v>+m[2];if(guard.startsWith("self")){if(!compare(fraction(a)))return [];}else eligible=eligible.filter(b=>compare(fraction(b)));}
  if(guard.includes("injured_ally_count"))eligible=eligible.filter(b=>b.hp<b.maxHp);
  const count=guard.match(/count(?:_in_area)? >=(\d+)|count(?:_in_area)?>=(\d+)/);if(count&&eligible.length<+(count[1]||count[2]))return [];
  return eligible.slice(0,limit);
 }
 function cast(a,s,ts){const v=s.values_by_level[0];for(const b of ts){if(s.effect==="attack")damage(a,b,v);else if(s.effect==="heal_max_hp_pct"){const n=Math.min(b.maxHp-b.hp,Math.round(b.maxHp*v/100));b.hp+=n;if(a.side===0){metrics.player_heal+=n;add(a,"healing_done",n);}event("heal",a,b,n);}else if(s.effect==="shield_max_hp_pct"){shield(b,v,s.duration_seconds);event("shield",a,b,v);}else if(s.effect==="slow_duration"){b.slowUntil=Math.max(b.slowUntil,tick+Math.ceil(v*hz));event("slow",a,b,v);}else if(s.effect==="atk_buff_pct"){b.buffAtk=v/100;b.buffAtkUntil=tick+s.duration_seconds*hz;event("buffA",a,b,v);}else if(s.effect==="def_buff_pct"){b.buffDef=v/100;b.buffDefUntil=tick+s.duration_seconds*hz;event("buffD",a,b,v);}}}
 for(tick=0;tick<rules.max_seconds*hz&&alive(0).length&&alive(1).length;tick++){
  const order=all.filter(a=>a.hp>0).sort((a,b)=>a.id-b.id);if(rand()<.5)order.reverse();
  for(const a of order){if(a.hp<=0)continue;const foe=alive(1-a.side);if(!foe.length)break;
   if(a.isBoss&&!a.phaseQueue){const p=stage.boss_phase_config.find((p,i)=>!a.phases.has(i)&&fraction(a)<=p.hp_fraction_at_or_below);if(p){a.phases.add(stage.boss_phase_config.indexOf(p));a.phaseQueue={p,at:tick+Math.ceil(p.telegraph_seconds*hz)};event("phase",a,a,p.value_percent);}}
   if(a.phaseQueue&&a.phaseQueue.at<=tick){const p=a.phaseQueue.p;if(p.action==="self_shield")shield(a,p.value_percent,p.duration_seconds);if(p.action==="self_atk_buff"){a.buffAtk=p.value_percent/100;a.buffAtkUntil=tick+p.duration_seconds*hz;}if(p.action==="self_heal"){const old=a.hp;a.hp=Math.min(a.maxHp,a.hp+a.maxHp*p.value_percent/100);metrics.boss_heal+=a.hp-old;}a.phaseQueue=null;}
   if(a.pending){if(a.pending.at<=tick){const pend=a.pending;a.pending=null;if(pend.skill){const ts=targets(a,pend.skill);if(ts.length)cast(a,pend.skill,ts);}else{const b=all.find(x=>x.id===pend.target);if(b?.hp>0&&dist(a,b)<=a.basic.range_tiles+.2)damage(a,b,a.basic.damage_coefficient);}}continue;}
   if(tick<a.next)continue;
   let used=false;for(const s of a.skills){if(s.kind!=="active"||tick<(a.cd[s.id]||0))continue;const ts=targets(a,s);if(!ts.length)continue;const wind=Math.max(1,Math.ceil((s.windup_seconds||.5)*hz)),recover=Math.ceil((s.recovery_seconds||.4)*hz);a.pending={skill:s,at:tick+wind};a.next=tick+wind+recover;a.cd[s.id]=a.next+Math.ceil(s.cooldown_seconds_by_level[0]*hz);used=true;break;}if(used)continue;
   const b=foe.sort((b,c)=>dist(a,b)-dist(a,c)||b.id-c.id)[0],distance=dist(a,b);if(distance<=a.basic.range_tiles+rangeEpsilonTiles){a.pending={target:b.id,at:tick+Math.ceil((a.basic.windup_seconds||.4)*hz)};a.next=tick+Math.ceil(a.basic.interval_seconds*hz);}else{const step=Math.min(distance-a.basic.range_tiles,(.65+a.speed*.035)*(a.slowUntil>tick?.7:1)/hz);a.x+=(b.x-a.x)/distance*step;a.y+=(b.y-a.y)/distance*step;}
  }
 }
 const win=alive(0).length>0&&!alive(1).length;
 const enemyRemaining=alive(1).reduce((s,x)=>s+x.hp,0),enemyMax=enemies.reduce((s,x)=>s+x.maxHp,0);return {stage:stage.id,profile,seed,win,seconds:tick/hz,log_bytes_estimate:options.collectReplay===false?null:JSON.stringify(log).length,hash:options.collectReplay===false?null:hash.toString(16),survivors:alive(0).length,outcome:win?"win":alive(0).length===0?"team_defeated":"timeout",enemy_hp_remaining:enemyRemaining,enemy_hp_fraction:enemyRemaining/enemyMax,...metrics,...(contribution?{prototype_contributions:[...contribution.values()]}:{})};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)console.log(JSON.stringify(D.pve_stages.flatMap(s=>['balanced','attack_only','support_only'].flatMap(p=>[11,29,73].map(seed=>battle(D,s,p,seed)))),null,2));
