import test from 'node:test';
import assert from 'node:assert/strict';
import { decodeSyncCommand,decodeSliceRequest,decodeSliceResponse } from '../lib/slice-contract.mjs';
const req={request_id:'30000000-0000-4000-8000-000000000001',session_epoch:1,config_version:1,
  payload:{dragon_id:'d1',food_qty:5}};
const raw=v=>Buffer.from(JSON.stringify(v));
test('strict endpoint payload required before synchronous admission',()=>{
  assert.equal(decodeSyncCommand('dragon.feed',raw(req)).envelope.payload.food_qty,5);
  for(const p of [{dragon_id:'d1'},{dragon_id:'d1',food_qty:0},{dragon_id:'d1',food_qty:5,owner_id:'x'},
    {dragon_id:'d1',food_qty:null},{dragon_id:'',food_qty:5},{dragon_id:1,food_qty:5}]){
    assert.throws(()=>decodeSyncCommand('dragon.feed',raw({...req,payload:p})),TypeError);
  }
  assert.throws(()=>decodeSyncCommand('building.collect',raw(req)),TypeError);
  assert.throws(()=>decodeSyncCommand('item.use',raw(req)),TypeError);
});
test('session shape checked but does not expose an endpoint',()=>{
  assert.equal(decodeSliceRequest('session.bootstrap',raw({protocol_version:1,app_version:'fixture'})).protocol_version,1);
  assert.throws(()=>decodeSliceRequest('session.takeover',raw({protocol_version:1,request_id:req.request_id,expected_previous_epoch:1,confirm:false})),TypeError);
  assert.throws(()=>decodeSliceRequest('session.bootstrap',raw({protocol_version:1,app_version:'fixture',uid:'fake'})),TypeError);
});
test('typed receipt rejects wrong status, result and unlisted errors',()=>{
  const receipt={request_id:req.request_id,server_time:'2026-12-08T00:00:00.123Z',revision:1,status:'committed',
    result:{dragon_id:'d1',consumed_food:5,satiety_before_milli:100,satiety_after_milli:200,xp_granted:0},ledger_ids:['l1']};
  assert.equal(decodeSliceResponse('dragon.feed',raw(receipt)).revision,1);
  for(const r of [{...receipt,result:{}},{...receipt,server_time:'2026-02-30T00:00:00Z'},
    {...receipt,ledger_ids:['l1','l1']},{...receipt,private_seed:123},{...receipt,status:'pending'}]){
    assert.throws(()=>decodeSliceResponse('dragon.feed',raw(r)),TypeError);
  }
  const rejected={request_id:req.request_id,server_time:receipt.server_time,revision:1,status:'rejected',
    error_code:'INSUFFICIENT_FOOD',error_params:{}};
  assert.equal(decodeSliceResponse('dragon.feed',raw(rejected)).error_code,'INSUFFICIENT_FOOD');
  assert.throws(()=>decodeSliceResponse('dragon.feed',raw({...rejected,error_code:'INVENTED'})),TypeError);
});

test('collect-all requires the verified revision and never accepts target or quantity hints',()=>{
 const command={...req,payload:{},expected_revision:0};
 const decode=v=>decodeSyncCommand('building.collect_all',raw(v));
 const first=decode(command);
 assert.equal(first.envelope.expected_revision,0);
 assert.notEqual(first.payloadHash,decode({...command,expected_revision:1}).payloadHash);
 assert.equal(first.payloadHash,decode({...command,session_epoch:2}).payloadHash);
 for(const expected_revision of [undefined,-1,null,'1',0.5,2**53])
  assert.throws(()=>decode({...command,expected_revision}),TypeError);
 for(const payload of [null,[],{amount:1},{building_id:'farm'},{building_ids:[]},{expected_revision:1}])
  assert.throws(()=>decode({...command,payload}),TypeError);
});
