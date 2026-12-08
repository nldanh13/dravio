import test from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { mutationIdentity,decodeRawMutation } from '../lib/mutation-wire.mjs';
const request_id='30000000-0000-4000-8000-000000000001';
const envelope={request_id,session_epoch:1,config_version:3,payload:{dragon_id:'d1',food_qty:5}};
const raw=v=>Buffer.from(typeof v==='string'?v:JSON.stringify(v));
const identity=(v,endpoint='dragon.feed')=>mutationIdentity(endpoint,raw(v));
test('canonical identity ignores transport epoch and ID, sorts UTF-16 keys',()=>{
  const a=identity(envelope);
  assert.equal(a.canonicalInput,'{"config_version":3,"endpoint":"dragon.feed","payload":{"dragon_id":"d1","food_qty":5}}');
  assert.equal(a.payloadHash,createHash('sha256').update(a.canonicalInput).digest('hex'));
  assert.equal(a.payloadHash,identity({...envelope,session_epoch:2,request_id:'30000000-0000-4000-8000-000000000002',payload:{food_qty:5,dragon_id:'d1'}}).payloadHash);
  assert.match(identity({...envelope,payload:{'\uE000':1,'😀':2}}).canonicalInput,/"😀":2,"\uE000":1/);
});
test('semantic differences and explicit revision are hashed',()=>{
  const a=identity(envelope).payloadHash;
  for(const v of [{...envelope,config_version:4},{...envelope,payload:{...envelope.payload,food_qty:6}},{...envelope,expected_revision:0}]) assert.notEqual(a,identity(v).payloadHash);
  assert.notEqual(identity({...envelope,payload:{a:[1,2]}}).payloadHash,identity({...envelope,payload:{a:[2,1]}}).payloadHash);
});
test('raw parser rejects duplicate decoded keys, exact fractions and overflow',()=>{
  for(const s of ['{"a":1,"\\u0061":2}','{"a":{"x":1,"x":2}}','{"a":9007199254740992}','{"a":1.00000000000000001}','{"a":1e-1000}','{"a":"\\ud800"}','{"a":"\\u0000"}','{"a":01}','{"a":1} garbage','{"a":1,}','[]']) assert.throws(()=>decodeRawMutation(raw(s)),TypeError,s);
  assert.equal(decodeRawMutation(raw('{"a":1.0,"b":5e2,"c":-0,"d":9007199254740991}')).b,500);
  assert.throws(()=>decodeRawMutation(new Uint8Array([0xff])),TypeError);
  assert.throws(()=>decodeRawMutation(Buffer.alloc(1048577)),TypeError);
});
test('unknown transport fields, gated endpoints and missing required revision rejected',()=>{
  for(const e of [{...envelope,owner_id:'attacker'},{...envelope,payload_hash:'fake'},{...envelope,expected_revision:null},{...envelope,request_id:0},{...envelope,session_epoch:0}]) assert.throws(()=>identity(e),TypeError);
  for(const endpoint of ['battle.resolve','egg.hatch_preview','session.takeover','item.use','skill.template_save','unknown'])assert.throws(()=>identity(envelope,endpoint),TypeError);
  assert.throws(()=>identity(envelope,'dragon.feed_all'),TypeError);
  assert.doesNotThrow(()=>identity({...envelope,expected_revision:0},'dragon.feed_all'));
});
