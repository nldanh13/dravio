// D13 §7–8 local-review targeting primitives. Trusted tick state only.
// No movement, cast, RNG, mutations, final engine or settlement.
const int=(x,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(x)&&x>=min&&x<=max;
const id=x=>typeof x==='string'&&/^[A-Za-z0-9_-]{1,128}$/.test(x);
const need=(ok,why)=>{if(!ok)throw new TypeError('Invalid target fixture: '+why);};
const cmp=(a,b)=>a<b?-1:a>b?1:0;
const slot=(a,b)=>cmp(a.position,b.position)||cmp(a.entity_id,b.entity_id);
const fraction=(a,b)=>cmp(BigInt(a.hp_milli)*BigInt(b.max_hp_milli),BigInt(b.hp_milli)*BigInt(a.max_hp_milli));
const dist=(a,b)=>Math.max(Math.abs(a.x_milli-b.x_milli),Math.abs(a.y_milli-b.y_milli));
export function compileTargetRules(m,load,wireStages){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,t=load('skill_target_rules').data;
 need(c.max_team_size===5&&c.friendly_fire===false&&c.aoe_duplicate_target===false,'team rules');
 need(t.position_unit==='tile'&&t.target_health_fraction==='current_hp/max_hp'&&t.target_in_range_inclusive===true&&t.ally_includes_self_unless_other===true,'target rules');
 const stages=load('pve_stages').data,enemies=load('enemies').data;
 need(Array.isArray(wireStages)&&wireStages.length>0&&new Set(wireStages).size===wireStages.length,'wire scope');
 const selected=stages.filter(s=>wireStages.includes(s.id)&&s.feature==='P1'&&m.feature_flags[s.feature]===true);
 need(selected.length===wireStages.length,'stage scope');
 const enemyRules={};
 for(const s of selected)for(const v of s.enemy_lineup){
  const e=enemies.find(x=>x.id===v.enemy_id);
  need(e&&['nearest','lowest_hp','strongest'].includes(e.ai_target)&&e.target_tie_break==='nearest_then_position_then_entity_id','enemy rule');
  enemyRules[e.id]=e.ai_target;
 }
 return Object.freeze({max_team_size:c.max_team_size,enemy_priorities:Object.freeze(enemyRules)});
}
export function chebyshevMilli(a,b){
 need(a&&b&&[a.x_milli,a.y_milli,b.x_milli,b.y_milli].every(x=>int(x,0,1000000000)),'coordinates');
 return dist(a,b);
}
function state(r,field,entities,actorId){
 need(field&&int(field.width_milli,1000,1000000000)&&int(field.height_milli,1000,1000000000),'field');
 need(Array.isArray(entities)&&entities.length>=1&&entities.length<=2*r.max_team_size,'entity count');
 const ids=new Set(),slots=new Set();
 for(const e of entities){
  need(e&&id(e.entity_id)&&!ids.has(e.entity_id)&&['player','enemy'].includes(e.side)&&int(e.position,0,r.max_team_size-1)&&!slots.has(e.side+':'+e.position),'identity');
  ids.add(e.entity_id);slots.add(e.side+':'+e.position);
  need(int(e.max_hp_milli,1)&&int(e.hp_milli,0,e.max_hp_milli)&&int(e.atk_milli)&&int(e.x_milli,0,field.width_milli-1)&&int(e.y_milli,0,field.height_milli-1),'integer state');
  need(e.target_id===null||id(e.target_id),'target reference');
 }
 const actor=entities.find(e=>e.entity_id===actorId);need(actor,'actor absent');
 // Full tick state includes defeated participants; missing or friendly
 // opponent references are invalid, even if not used by this strategy.
 for(const e of entities)if(e.target_id!==null)need(entities.some(x=>x.entity_id===e.target_id&&x.side!==e.side),'opponent reference');
 return actor;
}
const nearest=(actor,a,b)=>cmp(dist(actor,a),dist(actor,b))||slot(a,b);
function first(rows,compare){let best=null;for(const e of rows)if(best===null||compare(e,best)<0)best=e;return best;}
const result=e=>Object.freeze({status:e?'selected':'no_target',entity_id:e?.entity_id??null});
export function chooseOpponent(r,field,entities,actorId,priority,maxRangeMilli=null){
 need(['nearest','lowest_hp','strongest','protect_ally'].includes(priority),'priority');
 need(maxRangeMilli===null||int(maxRangeMilli,0,1000000000),'range');
 const actor=state(r,field,entities,actorId);
 if(actor.hp_milli===0)return result(null);
 const opponents=entities.filter(e=>e.side!==actor.side&&e.hp_milli>0&&(maxRangeMilli===null||dist(actor,e)<=maxRangeMilli));
 const tie=(a,b)=>nearest(actor,a,b);
 if(priority==='lowest_hp')return result(first(opponents,(a,b)=>fraction(a,b)||tie(a,b)));
 if(priority==='strongest')return result(first(opponents,(a,b)=>cmp(b.atk_milli,a.atk_milli)||tie(a,b)));
 if(priority==='protect_ally'){
  // Explicit local candidate: teammate excludes actor; equal weakest
  // teammates resolve by slot/ID. D13 self/tie boundary is not explicit.
  const ally=first(entities.filter(e=>e.side===actor.side&&e.entity_id!==actor.entity_id&&e.hp_milli>0),(a,b)=>fraction(a,b)||slot(a,b));
  if(ally){const threat=first(opponents.filter(e=>e.target_id===ally.entity_id),tie);if(threat)return result(threat);}
 }
 return result(first(opponents,tie));
}
export function chooseAlly(r,field,entities,actorId,mode,maxRangeMilli){
 need(['self','lowest_hp_ally','highest_missing_hp_ally'].includes(mode)&&int(maxRangeMilli,0,1000000000),'ally mode/range');
 const actor=state(r,field,entities,actorId);
 if(actor.hp_milli===0)return result(null);
 if(mode==='self')return result(actor);
 const allies=entities.filter(e=>e.side===actor.side&&e.hp_milli>0&&dist(actor,e)<=maxRangeMilli);
 return result(first(allies,(a,b)=>(mode==='lowest_hp_ally'?fraction(a,b):cmp(b.max_hp_milli-b.hp_milli,a.max_hp_milli-a.hp_milli))||slot(a,b)));
}
export function chooseCatalogEnemy(r,field,entities,actorId,enemyId,maxRangeMilli=null){
 need(Object.hasOwn(r.enemy_priorities,enemyId),'pinned enemy');
 const actor=state(r,field,entities,actorId);
 need(actor.side==='enemy'&&actor.enemy_id===enemyId,'enemy identity');
 return chooseOpponent(r,field,entities,actorId,r.enemy_priorities[enemyId],maxRangeMilli);
}
