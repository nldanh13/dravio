// D13 local-review RNG candidate, server PRIVATE state only.
// xoshiro128** with little-endian 16-byte seed, reject zero state.
// Seed creation/HMAC and persistence belong to the future prepare adapter;
// never expose seed, RNG state or raw draws to public replay/receipt/logs.
// No Math.random, clock, I/O, actual hit or status mutation.
const U32=0x100000000,MAX_DRAWS=1000000,BP=10000;
const int=(x,min=0,max=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(x)&&x>=min&&x<=max;
const need=(ok,label)=>{if(!ok)throw new TypeError('Invalid RNG fixture: '+label);};
function freeze(x){if(x&&typeof x==='object'){for(const v of Object.values(x))freeze(v);Object.freeze(x);}return x;}
function valid(s){
 need(s&&Array.isArray(s.words)&&s.words.length===4&&s.words.every(x=>int(x,0,U32-1))&&s.words.some(x=>x!==0)&&int(s.draws,0,MAX_DRAWS),'state');
}
const rot=(x,k)=>((x<<k)|(x>>>(32-k)))>>>0;
export function seedPrivateRng(seedHex){
 need(typeof seedHex==='string'&&/^[0-9a-f]{32}$/.test(seedHex),'canonical 128-bit hex seed');
 const words=[];
 for(let i=0;i<32;i+=8){
  const bytes=seedHex.slice(i,i+8).match(/../g).reverse().join('');
  words.push(Number.parseInt(bytes,16));
 }
 const s={words,draws:0};valid(s);return freeze(s);
}
export function nextPrivateU32(s){
 valid(s);need(s.draws<MAX_DRAWS,'draw budget');
 let [a,b,c,d]=s.words;
 const value=Math.imul(rot(Math.imul(b,5)>>>0,7),9)>>>0,t=(b<<9)>>>0;
 c=(c^a)>>>0;d=(d^b)>>>0;b=(b^c)>>>0;a=(a^d)>>>0;c=(c^t)>>>0;d=rot(d,11);
 return freeze({value,state:{words:[a,b,c,d],draws:s.draws+1}});
}
// Uniform [0,10000) using rejection sampling, not raw modulo bias.
// Local candidate: impossible/certain outcomes consume no draw.
// 128 rejection attempts is a defensive failure bound, not a fallback roll.
export function privateChanceBp(s,chance){
 valid(s);need(int(chance,0,BP),'chance');
 if(chance===0||chance===BP)return freeze({success:chance===BP,state:{words:[...s.words],draws:s.draws}});
 let state=s;
 for(let i=0;i<128;i++){
  const out=nextPrivateU32(state);state=out.state;
  if(out.value<Math.floor(U32/BP)*BP)return freeze({success:out.value%BP<chance,state});
 }
 throw new RangeError('RNG rejection budget exhausted');
}
export function compileRollRules(m,load){
 need(m.profile==='release_candidate'&&m.production_ready===false&&m.deployment_allowed===false,'profile');
 const c=load('combat_rules').data,statuses=load('statuses').data,elements=load('elements').data;
 need(c.tick_hz===10&&c.max_seconds===180&&c.crit_max_percent===35&&c.crit_multiplier_max===1.75,'combat caps');
 need(Array.isArray(statuses)&&statuses.length===9&&new Set(statuses.map(x=>x.id)).size===9&&Array.isArray(elements)&&elements.length===9&&new Set(elements.map(x=>x.id)).size===9,'catalog identities');
 const blind=statuses.find(x=>x.id==='STS_008');
 need(blind?.effect==='miss_chance_pp'&&blind.value===15,'blind');
 const statusByElement=elements.map(e=>{
  const s=statuses.find(x=>x.id===e.status_id);need(s&&int(s.proc_percent,0,100),'proc mapping');
  return {element:e.id,status_id:s.id,chance_bp:s.proc_percent*100};
 });
 need(new Set(statusByElement.map(x=>x.status_id)).size===9,'status mapping coverage');
 return freeze({max_ticks:c.tick_hz*c.max_seconds,crit_cap_bp:c.crit_max_percent*100,crit_multiplier_cap_milli:1750,
  blind_miss_bp:blind.value*100,source_status_gap_ticks:30,statusByElement});
}
// Separate hit/crit from post-damage status eligibility. Trusted caller
// evaluates range, target validity, status view, and all stat provenance.
// Only blind miss chance supported; no invented accuracy or default crit.
// A miss does not consume a critical roll. No roll for an invalid action.
export function planPrivateHitRolls(r,s,obs){
 valid(s);need(obs&&typeof obs.eligible==='boolean'&&typeof obs.blinded==='boolean'&&int(obs.crit_chance_bp,0,1000000)&&int(obs.crit_multiplier_milli,1000,1000000),'hit observation');
 const out=(state,hit,critical,multiplier_milli)=>freeze({state,hit,critical,multiplier_milli});
 if(!obs.eligible)return out(s,false,false,1000);
 const miss=privateChanceBp(s,obs.blinded?r.blind_miss_bp:0);
 if(miss.success)return out(miss.state,false,false,1000);
 const crit=privateChanceBp(miss.state,Math.min(r.crit_cap_bp,obs.crit_chance_bp));
 return out(crit.state,true,crit.success,crit.success?Math.min(r.crit_multiplier_cap_milli,obs.crit_multiplier_milli):1000);
}
// One primary-only status candidate. Caller supplies successful hit and
// post-hit living target, immunity/CC acceptance eligibility and current
// source watermark. Secondary ordering and reaction-vs-proc unresolved.
// Do not spend source watermark until status is actually applied.
export function planPrivateStatusRoll(r,s,obs){
 valid(s);need(obs&&int(obs.tick,0,r.max_ticks-1)&&typeof obs.hit==='boolean'&&typeof obs.target_alive==='boolean'&&typeof obs.status_eligible==='boolean','status observation');
 need(obs.last_success_tick===null||int(obs.last_success_tick,0,obs.tick),'source watermark');
 const rule=obs.element===null?null:r.statusByElement.find(x=>x.element===obs.element);
 need(obs.element===null||rule,'element');
 if(!rule||!obs.hit||!obs.target_alive||!obs.status_eligible||
    (obs.last_success_tick!==null&&obs.tick-obs.last_success_tick<r.source_status_gap_ticks)){
  return freeze({state:s,status_id:null});
 }
 const roll=privateChanceBp(s,rule.chance_bp);
 return freeze({state:roll.state,status_id:roll.success?rule.status_id:null});
}
