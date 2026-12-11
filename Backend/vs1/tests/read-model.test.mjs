import test from 'node:test';
import assert from 'node:assert/strict';
import { decodeReadResponse,applyReadDelta } from '../lib/read-model.mjs';
const as_of='2026-12-08T00:00:00.000Z';
const wallet=['gold','food','wood','stone','crystal','diamond'].map(resource_id=>({resource_id,amount:100,reserved:0}));
const tutorial_state={leader:null,intro_started_at:null,starter_egg_id:null,starter_hatch_job_id:null,starter_dragon_id:null,starter_farm_id:null};
const snapshot={revision:0,as_of,tutorial_completed:[],hq_level:1,wallet,buildings:[],active_dragons:[],owned_count:0,preserved_count:0,eggs:[],jobs:[],quests:[],tutorial_state};
const meta={server_time:'2026-12-08T00:00:01.000Z',session_epoch:1,config_version:1};
const delta={revision:1,as_of:'2026-12-08T00:00:00.500Z',hq_level:1,tutorial_completed:['TUT_001'],wallet,owned_count:0,preserved_count:0,
 buildings_upsert:[],buildings_removed:[],dragons_upsert:[],dragons_removed:[],eggs_upsert:[],eggs_removed:[],jobs_upsert:[],jobs_removed:[],quests_upsert:[],quests_removed:[],tutorial_state};
const raw=v=>Buffer.from(JSON.stringify(v));
const ready=s=>({status:'ready',...meta,revision:s.revision,snapshot:s});
const response=c=>({status:'delta',...meta,revision:1,from_revision:0,changes:[c]});
test('snapshot consistency: wallet, counts, prefix and revision',()=>{
  assert.equal(decodeReadResponse('session.bootstrap',raw(ready(snapshot))).revision,0);
  for(const s of [{...snapshot,wallet:[...wallet.slice(0,5),wallet[0]]},{...snapshot,wallet:[{...wallet[0],reserved:101},...wallet.slice(1)]},
    {...snapshot,owned_count:1},{...snapshot,tutorial_completed:['TUT_002']},{...snapshot,as_of:'2026-12-09T00:00:00.000Z'}]){
    assert.throws(()=>decodeReadResponse('session.bootstrap',raw(ready(s))),TypeError);
  }
  assert.throws(()=>decodeReadResponse('session.bootstrap',raw({...ready(snapshot),revision:1})),TypeError);
});
test('ordered delta is absolute, stale and overlapping changes fail',()=>{
  const d={...delta,wallet:[{...wallet[0],amount:107},...wallet.slice(1)]};
  const r=response(d);
  const next=applyReadDelta(snapshot,r);
  assert.equal(next.revision,1);assert.equal(next.wallet[0].amount,107);assert.equal(snapshot.wallet[0].amount,100);
  assert.throws(()=>applyReadDelta(next,r),TypeError);
  assert.throws(()=>decodeReadResponse('session.delta',raw({...r,revision:2})),TypeError);
  assert.throws(()=>decodeReadResponse('session.delta',raw(r),{expectedEpoch:2}),TypeError);
  assert.throws(()=>decodeReadResponse('session.delta',raw(r),{expectedConfig:2}),TypeError);
  const q={quest_id:'q',period_id:'p',progress:0,claimable:false,claimed:false};
  assert.throws(()=>decodeReadResponse('session.delta',raw(response({...d,quests_upsert:[q],quests_removed:[{quest_id:'q',period_id:'p'}]}))),TypeError);
  assert.throws(()=>applyReadDelta(snapshot,response({...d,eggs_removed:['unknown']})),TypeError);
});
test('syncing snapshot and no-state takeover challenge',()=>{
  assert.equal(decodeReadResponse('session.delta',raw({...ready(snapshot),status:'syncing',retry_after_ms:1000})).status,'syncing');
  const challenge={status:'takeover_required',server_time:meta.server_time,expected_previous_epoch:1};
  assert.equal(decodeReadResponse('session.bootstrap',raw(challenge)).status,'takeover_required');
  assert.throws(()=>decodeReadResponse('session.bootstrap',raw({...challenge,snapshot})),TypeError);
});

test('committed tutorial progress never regresses within or across deltas',()=>{
  const next=applyReadDelta(snapshot,response(delta));
  const second={...delta,revision:2,tutorial_completed:[]};
  const regression={...response(delta),revision:2,from_revision:1,changes:[second]};
  assert.throws(()=>applyReadDelta(next,regression),/tutorial progress regression/);
  const batch={...response(delta),revision:2,changes:[delta,second]};
  assert.throws(()=>decodeReadResponse('session.delta',raw(batch)),/tutorial progress regression/);
  assert.throws(()=>applyReadDelta(snapshot,{...batch,revision:3,changes:[delta,second,{...delta,revision:3}]}),/tutorial progress regression/);
  const forward={...second,tutorial_completed:['TUT_001','TUT_002']};
  assert.equal(applyReadDelta(next,{...regression,changes:[forward]}).tutorial_completed.length,2);
  assert.equal(next.tutorial_completed.length,1);
  assert.equal(snapshot.tutorial_completed.length,0);
  assert.throws(()=>applyReadDelta(next,{...regression,server_time:as_of,revision:1,changes:[]}),TypeError);
});
