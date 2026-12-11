// Local wire semantics, not a domain state builder or catch-up implementation.
import { decodeSliceResponse } from './slice-contract.mjs';
const resourceIds=new Set(['gold','food','wood','stone','crystal','diamond']);
const sets=[
  ['buildings','buildings_upsert','buildings_removed',v=>v.building_id],
  ['active_dragons','dragons_upsert','dragons_removed',v=>v.dragon_id],
  ['eggs','eggs_upsert','eggs_removed',v=>v.egg_id],
  ['jobs','jobs_upsert','jobs_removed',v=>v.job_id],
  ['quests','quests_upsert','quests_removed',v=>JSON.stringify([v.quest_id,v.period_id])]
];
const fail=msg=>{throw new TypeError('Invalid read model: '+msg);};
function keys(values,key){
  const result=new Set(values.map(key));
  if(result.size!==values.length)fail('duplicate entity key');
  return result;
}
function common(s){
  if(s.wallet.length!==6||keys(s.wallet,w=>w.resource_id).size!==6||
    s.wallet.some(w=>!resourceIds.has(w.resource_id)||w.reserved>w.amount))fail('wallet');
  if(s.preserved_count>s.owned_count)fail('roster counts');
  for(let i=0;i<s.tutorial_completed.length;i++){
    if(s.tutorial_completed[i]!=='TUT_'+String(i+1).padStart(3,'0'))fail('tutorial prefix');
  }
}
function semanticSnapshot(s){
  common(s);
  for(const [field,,,key] of sets)keys(s[field],key);
  if(s.owned_count!==s.active_dragons.length+s.preserved_count)fail('roster total');
  return s;
}
function semanticDelta(c){
  common(c);
  for(const [field,up,removed,key] of sets){
    const ups=keys(c[up],key);
    const gone=keys(c[removed],field==='quests'?key:x=>x);
    for(const k of gone)if(ups.has(k))fail('upsert/remove overlap');
  }
}
export function decodeReadResponse(endpoint,raw,{expectedEpoch,expectedConfig,since}={}){
  if(!['session.bootstrap','session.delta'].includes(endpoint))fail('endpoint');
  const r=decodeSliceResponse(endpoint,raw);
  if(r.status==='rejected'||r.status==='takeover_required')return r;
  if(expectedEpoch!==undefined&&r.session_epoch!==expectedEpoch)fail('epoch');
  if(expectedConfig!==undefined&&r.config_version!==expectedConfig)fail('config');
  if(r.status==='ready'||r.status==='syncing'){
    if(r.snapshot.revision!==r.revision||Date.parse(r.snapshot.as_of)>Date.parse(r.server_time))fail('snapshot watermark');
    semanticSnapshot(r.snapshot);
  }else if(r.status==='delta'){
    if((since!==undefined&&r.from_revision!==since)||r.from_revision>r.revision||
      r.changes.length!==r.revision-r.from_revision)fail('revision gap');
    let watermark=-Infinity,completed=0;
    for(let i=0;i<r.changes.length;i++){
      const c=r.changes[i],at=Date.parse(c.as_of);
      if(c.revision!==r.from_revision+i+1||at<watermark||at>Date.parse(r.server_time))fail('delta watermark');
      semanticDelta(c);
      if(c.tutorial_completed.length<completed)fail('tutorial progress regression');
      completed=c.tutorial_completed.length;watermark=at;
    }
  }
  return r;
}
// Apply only a verified delta to its matching snapshot. No additive receipt
// math; every wallet field is absolute. Caller swaps state only after success.
export function applyReadDelta(snapshot,response){
  const validated=decodeReadResponse('session.delta',Buffer.from(JSON.stringify(response)),{since:snapshot.revision});
  if(validated.status!=='delta')fail('not delta');
  // Validate the baseline against the same schema before applying.
  const base=decodeReadResponse('session.bootstrap',Buffer.from(JSON.stringify({
    status:'ready',server_time:response.server_time,session_epoch:response.session_epoch,
    config_version:response.config_version,revision:snapshot.revision,snapshot
  }))).snapshot;
  let state=structuredClone(base);
  for(const c of validated.changes){
    if(Date.parse(c.as_of)<Date.parse(state.as_of))fail('older watermark');
    if(c.tutorial_completed.length<state.tutorial_completed.length)fail('tutorial progress regression');
    for(const [field,up,removed,key] of sets){
      const map=new Map(state[field].map(v=>[key(v),v]));
      for(const v of c[removed]){
        const k=field==='quests'?key(v):v;
        if(!map.delete(k))fail('unknown removal');
      }
      for(const v of c[up])map.set(key(v),v);
      state[field]=[...map.values()];
    }
    for(const key of ['revision','as_of','hq_level','tutorial_completed','wallet','owned_count','preserved_count','tutorial_state'])state[key]=c[key];
    // Enforce cumulative bounds and invariants, not just each change shape.
    state=decodeReadResponse('session.bootstrap',Buffer.from(JSON.stringify({
      status:'ready',server_time:response.server_time,session_epoch:response.session_epoch,
      config_version:response.config_version,revision:state.revision,snapshot:state
    }))).snapshot;
  }
  return state;
}
