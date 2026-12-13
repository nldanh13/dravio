import test from 'node:test';
import assert from 'node:assert/strict';
import {localCommandSql} from './local-http-fixture.mjs';
import {assertExactCareReplay} from './restore-care-fixture.mjs';

const id='37000000-0000-4000-8000-000000000001';
const dragon='47000000-0000-4000-8000-000000000001';
const request={request_id:id,session_epoch:2,config_version:1,payload:{dragon_id:dragon,food_qty:5}};
const plan=localCommandSql({uid:'17000000-0000-4000-8000-000000000001',sessionId:'27000000-0000-4000-8000-000000000001'},
 'dragon.feed',Buffer.from(JSON.stringify(request)));
const receipt={request_id:id,status:'committed',revision:12,server_time:'2026-01-01T00:00:00.123Z',
 ledger_ids:['57000000-0000-4000-8000-000000000001'],
 result:{dragon_id:dragon,consumed_food:5,satiety_before_milli:99500,satiety_after_milli:100000,xp_granted:5}};

test('restore receipt equality accepts the strict decoder and PostgreSQL JSON object representations',()=>{
 const raw=JSON.stringify(receipt),decoded=plan.validate(Buffer.from(raw));
 assert.equal(Object.getPrototypeOf(decoded),null);
 assert.equal(Object.getPrototypeOf(decoded.result),null);
 assert.doesNotThrow(()=>assertExactCareReplay(plan,raw,JSON.parse(raw)));
 assert.doesNotThrow(()=>assertExactCareReplay(plan,raw,decoded));
});
test('restore equality retains exact XP, debit, revision, timestamp, identity and schema checks',()=>{
 for(const change of [r=>r.result.xp_granted++,r=>r.result.consumed_food++,r=>r.revision++,
  r=>r.server_time='2026-01-01T00:00:00.124Z',r=>r.ledger_ids[0]='57000000-0000-4000-8000-000000000002']){
  const changed=structuredClone(receipt);change(changed);
  assert.throws(()=>assertExactCareReplay(plan,JSON.stringify(changed),receipt),assert.AssertionError);
 }
 assert.throws(()=>assertExactCareReplay(plan,JSON.stringify({...receipt,unexpected:true}),receipt),TypeError);
 assert.throws(()=>assertExactCareReplay(plan,JSON.stringify(receipt),{...receipt,unexpected:true}),TypeError);
 assert.throws(()=>assertExactCareReplay(plan,JSON.stringify({...receipt,request_id:'37000000-0000-4000-8000-000000000002'}),receipt),/Receipt identity mismatch/);
});
