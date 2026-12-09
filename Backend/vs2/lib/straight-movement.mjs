// Local-review D13 §8 movement candidate. No full simulation or approved
// pathfinding. Only obstacle-free pinned PVE_001–004. Integer milli-coordinates.
// Speed/10 tiles/sec is a D13 proposal; Euclidean direction, floor-cell
// occupancy and conservative corner blocking are local candidate choices.
// No experimental spatial AI catalog, automatic detours, knockback or flight.
const int=(v,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(v)&&v>=min&&v<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid movement fixture: '+label);};
const cmp=(a,b)=>a<b?-1:a>b?1:0;
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
const cell=(x,y)=>Math.floor(x/1000)+':'+Math.floor(y/1000);
const distance=(a,b)=>Math.max(Math.abs(a.x_milli-b.x_milli),Math.abs(a.y_milli-b.y_milli));
const order=(a,b)=>cmp(a.side==='player'?0:1,b.side==='player'?0:1)||cmp(a.position,b.position)||cmp(a.entity_id,b.entity_id);
function ceilSqrt(n){
 if(n===0n)return 0n;
 let lo=1n,hi=n;
 while(lo<hi){const mid=(lo+hi)/2n;if(mid*mid>=n)hi=mid;else lo=mid+1n;}
 return lo;
}
export function compileMovementRules(m,load,wireStages){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,stages=load('pve_stages').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.max_team_size===5,'combat');
 need(Array.isArray(wireStages)&&wireStages.length===4&&new Set(wireStages).size===4,'scope');
 const fields=stages.filter(s=>wireStages.includes(s.id)&&s.feature==='P1'&&m.feature_flags[s.feature]===true).map(s=>{
  const f=s.battlefield;
  need(f.width_tiles===12&&f.height_tiles===8&&Array.isArray(f.obstacles)&&f.obstacles.length===0,'empty field');
  const spawn=rows=>{
   need(Array.isArray(rows)&&rows.length===5&&rows.every(p=>Array.isArray(p)&&p.length===2&&int(p[0],0,f.width_tiles-1)&&int(p[1],0,f.height_tiles-1)),'spawn');
   return rows.map(p=>({x_milli:p[0]*1000,y_milli:p[1]*1000}));
  };
  const player=spawn(f.player_positions),enemy=spawn(f.enemy_positions);
  need(new Set([...player,...enemy].map(p=>cell(p.x_milli,p.y_milli))).size===10,'spawn collision');
  return {stage_id:s.id,width_milli:f.width_tiles*1000,height_milli:f.height_tiles*1000,player,enemy};
 });
 need(fields.length===wireStages.length,'stage coverage');
 return freeze({max_ticks:c.tick_hz*c.max_seconds,max_team_size:c.max_team_size,fields});
}
function validate(r,field,actors){
 need(Array.isArray(actors)&&actors.length>=1&&actors.length<=2*r.max_team_size,'actors');
 const ids=new Set(),slots=new Set(),cells=new Set();
 for(const a of actors){
  need(a&&typeof a.entity_id==='string'&&/^[A-Za-z0-9_-]{1,128}$/.test(a.entity_id)&&!ids.has(a.entity_id)&&['player','enemy'].includes(a.side)&&int(a.position,0,4)&&!slots.has(a.side+':'+a.position),'identity');
  ids.add(a.entity_id);slots.add(a.side+':'+a.position);
  need(int(a.x_milli,0,field.width_milli-1)&&int(a.y_milli,0,field.height_milli-1)&&typeof a.alive==='boolean','coordinate');
  // Speed/10 tiles/sec at 10Hz => speed_milli/100 milli-tiles/tick.
  // Cap local supported speed at one tile/tick; faster movement needs a
  // swept collision policy. Never silently clamp an unsupported speed.
  need(int(a.speed_milli,0,100000)&&int(a.move_remainder,0,99)&&typeof a.may_move==='boolean'&&int(a.range_milli,0,1000000),'movement');
  need(a.target_id===null||typeof a.target_id==='string','target id');
  if(a.alive){const k=cell(a.x_milli,a.y_milli);need(!cells.has(k),'occupied cell');cells.add(k);}
 }
 for(const a of actors)if(a.target_id!==null)need(actors.some(b=>b.entity_id===a.target_id&&b.side!==a.side),'opponent reference');
}
// Straight direction: scale by ceil Euclidean length to avoid moving
// farther than budget. Stop short of target by exact Chebyshev range when
// possible. Truncate component displacement toward zero (local rounding).
function displacement(a,b,budget){
 const dx=BigInt(b.x_milli-a.x_milli),dy=BigInt(b.y_milli-a.y_milli);
 const abs=x=>x<0n?-x:x;
 const major=abs(dx)>abs(dy)?abs(dx):abs(dy);
 const gap=major-BigInt(a.range_milli);
 if(gap<=0n||budget===0)return [0,0];
 const length=ceilSqrt(dx*dx+dy*dy);
 // min(budget/length, gap/major) using cross multiplication.
 const move=BigInt(budget);
 const [n,d]=move*major<=gap*length?[move,length]:[gap,major];
 return [Number(dx*n/d),Number(dy*n/d)];
}
// Exactly one phase per tick; previous state is trusted engine state.
// Observations may_move already include root/freeze, casting/recovery, etc.
// Sequential occupancy candidate: updated earlier positions visible to later
// actors; dead actors do not occupy cells. No swaps or moves through occupied
// corners. Blocked movement loses whole step (no accumulated backlog).
export function stepStraightMovement(r,stageId,tick,actors){
 const field=r.fields.find(x=>x.stage_id===stageId);
 need(field&&int(tick,0,r.max_ticks-1),'stage/tick');validate(r,field,actors);
 const rows=actors.map(a=>({...a})).sort(order),events=[];
 const occupied=new Map(rows.filter(a=>a.alive).map(a=>[cell(a.x_milli,a.y_milli),a.entity_id]));
 for(const a of rows){
  const target=rows.find(x=>x.entity_id===a.target_id);
  if(!a.alive||!a.may_move||!target?.alive||distance(a,target)<=a.range_milli)continue;
  const sum=a.speed_milli+a.move_remainder,budget=Math.floor(sum/100);
  a.move_remainder=sum%100;
  const [dx,dy]=displacement(a,target,budget);
  if(dx===0&&dy===0)continue;
  const x=a.x_milli+dx,y=a.y_milli+dy;
  need(int(x,0,field.width_milli-1)&&int(y,0,field.height_milli-1),'movement outside field');
  const old=cell(a.x_milli,a.y_milli),next=cell(x,y);
  // If both cell axes change, reject either orthogonal occupied corner:
  // conservative local choice avoids passing through another actor.
  const candidates=new Set([next,cell(x,a.y_milli),cell(a.x_milli,y)]);
  const blocked=[...candidates].some(k=>occupied.has(k)&&occupied.get(k)!==a.entity_id);
  if(blocked){events.push({kind:'blocked_occupied',entity_id:a.entity_id,tick});continue;}
  occupied.delete(old);occupied.set(next,a.entity_id);
  a.x_milli=x;a.y_milli=y;
  events.push({kind:'moved',entity_id:a.entity_id,tick,x_milli:x,y_milli:y});
 }
 // Detached only the flat, explicitly supported fields; no arbitrary state.
 const projected=rows.map(a=>({entity_id:a.entity_id,side:a.side,position:a.position,x_milli:a.x_milli,y_milli:a.y_milli,
  alive:a.alive,speed_milli:a.speed_milli,move_remainder:a.move_remainder,may_move:a.may_move,range_milli:a.range_milli,target_id:a.target_id}));
 return freeze({kind:'movement_candidate',tick,actors:projected,events});
}
