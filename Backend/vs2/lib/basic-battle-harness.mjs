// Local integration harness only. NOT BattleInput, battle.resolve, approved
// engine, replay or reward evidence. PVE_001 synthetic neutral-only duel:
// deliberately excludes actual elemental basic attacks, enemy passive,
// age/gear/skills/statuses/crit and all gameplay admission.
// Reuses merged movement, targeting, health and base damage primitives.
import { stepStraightMovement } from './straight-movement.mjs';
import { chooseOpponent,chebyshevMilli } from './target-selection.mjs';
import { initialHealth,advanceHealth,absorbResolvedDamage } from './health-effects.mjs';
import { baseDamage,durationTicks } from './combat-math.mjs';
const int=(x,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(x)&&x>=min&&x<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid basic duel fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
function milli(x){
 const s=String(x);need(/^\d+(\.\d{1,3})?$/.test(s),'catalog decimal');
 const [a,b='']=s.split('.');const v=Number(a+b.padEnd(3,'0'));need(int(v,0,1000000),'catalog magnitude');return v;
}
export function compileBasicDuelRules(m,load,movement,target,health){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,s=load('pve_stages').data.find(x=>x.id==='PVE_001');
 const enemies=load('enemies').data,dragons=load('dragons').data,attacks=load('basic_attacks').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.timeout==='loss_if_objective_incomplete','limits');
 need(s&&s.feature==='P1'&&m.feature_flags.P1===true&&s.win_condition==='all_enemies_defeated'&&s.timeout_seconds===180&&s.enemy_lineup.length===1&&s.boss_phase_config.length===0,'stage');
 const slot=s.enemy_lineup[0],e=enemies.find(x=>x.id===slot.enemy_id),d=dragons.find(x=>x.id==='DRG_001');
 need(e&&e.id==='ENM_001'&&slot.level===1&&slot.position===0&&e.ai_target==='nearest'&&e.boss===false,'enemy');
 need(d&&d.feature==='P1'&&d.basic_attack_id==='ATK_001','founder');
 const a=attacks.find(x=>x.id===d.basic_attack_id);
 need(a&&a.max_targets===1&&a.element_component===true,'basic catalog');
 const field=movement.fields.find(x=>x.stage_id===s.id);
 need(field&&movement.max_ticks===1800&&health.max_ticks===1800&&target.enemy_priorities[e.id]==='nearest','module alignment');
 function timing(b){
  const wind=durationTicks(milli(b.windup_seconds),10),commit=durationTicks(milli(b.commit_seconds),10),
   recovery=durationTicks(milli(b.recovery_seconds),10),interval=durationTicks(milli(b.interval_seconds),10);
  need(wind>0&&commit>0&&interval===wind+commit+recovery,'timing');
  return {range_milli:milli(b.range_tiles),coefficient_milli:milli(b.damage_coefficient),windup_ticks:wind,interval_ticks:interval};
 }
 function stats(row){return Object.fromEntries(['hp','atk','def','speed'].map(k=>{need(int(row.base_stats[k],1,100000),'base stats');return [k+'_milli',row.base_stats[k]*1000];}));}
 return freeze({max_ticks:1800,field,player:{stats:stats(d),attack:timing(a)},enemy:{stats:stats(e),attack:timing(e.basic_attack)},movement,target,health});
}
// Fixture overrides are intentionally separate from any public API. All
// stats are synthetic base components, no actual character progression.
export function simulateBasicDuel(r,fixture={}){
 need(fixture&&Object.keys(fixture).every(k=>['player_stats','enemy_stats','stationary','reverse_input'].includes(k)),'fixture fields');
 need(fixture.stationary===undefined||typeof fixture.stationary==='boolean','stationary');
 need(fixture.reverse_input===undefined||typeof fixture.reverse_input==='boolean','reverse input');
 function make(side,row,spawn,override){
  const stats=override??row.stats;
  need(stats&&Object.keys(stats).length===4&&['hp_milli','atk_milli','def_milli','speed_milli'].every(k=>int(stats[k],k==='hp_milli'?1:0,k==='speed_milli'?100000:100000000)),'fixture stats');
  return {entity_id:side==='player'?'p0':'e0',side,position:0,...spawn,
   atk_milli:stats.atk_milli,def_milli:stats.def_milli,speed_milli:stats.speed_milli,move_remainder:0,
   health:initialHealth(r.health,stats.hp_milli),attack:row.attack,target_id:null,cast:null,ready_tick:0};
 }
 const p=make('player',r.player,r.field.player[0],fixture.player_stats),e=make('enemy',r.enemy,r.field.enemy[0],fixture.enemy_stats);
 // Preserve D13 deterministic player then enemy phase order, irrespective
 // of input array order. No external hooks or random state.
 const actors=(fixture.reverse_input?[e,p]:[p,e]).sort((a,b)=>a.side==='player'?-1:b.side==='player'?1:0);
 const events=[];let ticks=0,outcome='loss',reason='timeout';
 const emit=(kind,tick,a,extra={})=>{events.push({kind,tick,entity_id:a.entity_id,...extra});};
 const find=id=>actors.find(a=>a.entity_id===id);
 const view=()=>actors.map(a=>({entity_id:a.entity_id,side:a.side,position:a.position,x_milli:a.x_milli,y_milli:a.y_milli,
  max_hp_milli:a.health.max_hp_milli,hp_milli:a.health.hp_milli,atk_milli:a.atk_milli,target_id:a.target_id}));
 for(let t=0;t<r.max_ticks;t++){
  ticks=t+1;
  for(const a of actors)a.health=advanceHealth(r.health,a.health,t);
  // Target and action phases. No skills, RNG, status or other branches.
  for(const a of actors){
   if(!a.health.hp_milli||a.cast)continue;
   const selected=chooseOpponent(r.target,r.field,view(),a.entity_id,'nearest');
   a.target_id=selected.entity_id;
   const b=find(a.target_id);
   if(b&&t>=a.ready_tick&&chebyshevMilli(a,b)<=a.attack.range_milli){
    a.cast={target_id:b.entity_id,commit_tick:t+a.attack.windup_ticks};
    a.ready_tick=t+a.attack.interval_ticks;
    emit('start',t,a,{target_id:b.entity_id,commit_tick:a.cast.commit_tick});
   }
  }
  // Stay still through full attack execution including recovery; actors
  // with no attack ready can move only after their interval ends.
  const mv=stepStraightMovement(r.movement,'PVE_001',t,actors.map(a=>({
   entity_id:a.entity_id,side:a.side,position:a.position,x_milli:a.x_milli,y_milli:a.y_milli,
   alive:a.health.hp_milli>0,speed_milli:a.speed_milli,move_remainder:a.move_remainder,
   may_move:!fixture.stationary&&!a.cast&&t>=a.ready_tick,range_milli:a.attack.range_milli,target_id:a.target_id
  })));
  for(const x of mv.actors){const a=find(x.entity_id);a.x_milli=x.x_milli;a.y_milli=x.y_milli;a.move_remainder=x.move_remainder;}
  for(const x of mv.events)if(x.kind==='moved')events.push({...x});
  // Local candidate: resolve commit sequentially; if earlier hit defeats
  // later actor, cancel its pending attack. Recheck locked target range.
  for(const a of actors){
   if(!a.health.hp_milli||a.cast?.commit_tick!==t)continue;
   const b=find(a.cast.target_id);a.cast=null;
   if(!b?.health.hp_milli||chebyshevMilli(a,b)>a.attack.range_milli){emit('skip',t,a,{target_id:b?.entity_id??null});continue;}
   const damage=baseDamage(a.atk_milli,b.def_milli,a.attack.coefficient_milli)*1000;
   const hit=absorbResolvedDamage(r.health,b.health,t,damage);b.health=hit.state;
   emit('hit',t,a,{target_id:b.entity_id,damage_milli:damage,hp_lost_milli:hit.hp_lost_milli,target_hp_milli:b.health.hp_milli});
   if(hit.defeated){b.cast=null;emit('defeat',t,b);}
  }
  if(!e.health.hp_milli){outcome='win';reason='objective_complete';break;}
  if(!p.health.hp_milli){reason='team_defeated';break;}
 }
 // Diagnostic event list only, not a compressed wire replay. At most two
 // movement events, two starts, two hits and two defeats per tick.
 need(events.length<=8*r.max_ticks,'diagnostic bound');
 return freeze({kind:'basic_duel_fixture_only',ticks,outcome,reason,final:view(),events});
}
