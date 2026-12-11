import {test} from 'node:test';
import assert from 'node:assert/strict';
import {battleFixtureIdentity,battleFixturePlan} from '../lib/battle-http-fixture.mjs';
import {mutationIdentity} from '../../vs1/lib/mutation-wire.mjs';
const id='00000000-0000-4000-8000-000000000041';
const dragon='00000000-0000-4000-8000-000000000042';
const e={request_id:id,session_epoch:1,config_version:1,expected_revision:0,payload:{stage_id:'PVE_001',
 lineup:[{dragon_id:dragon,position:0}],tactics:[{dragon_id:dragon,target_priority:'nearest',skill_order:[]}]}};
const bytes=o=>Buffer.from(JSON.stringify(o));
const hash=o=>battleFixtureIdentity(bytes(o)).payloadHash;
test('isolated battle identity preserves scope and exact semantic retry',()=>{
 const h=hash(e);assert.match(h,/^[a-f0-9]{64}$/);
 assert.equal(hash({...e,session_epoch:2,request_id:dragon}),h);
 assert.equal(hash({...e,payload:{tactics:e.payload.tactics,lineup:e.payload.lineup,stage_id:'PVE_001'}}),h);
 assert.notEqual(hash({...e,expected_revision:1}),h);
 const {expected_revision,...omitted}=e;assert.notEqual(hash(omitted),h);
 assert.notEqual(hash({...e,config_version:2}),h);
 assert.notEqual(hash({...e,payload:{...e.payload,stage_id:'PVE_002'}}),h);
 assert.throws(()=>mutationIdentity('battle.resolve',bytes(e)),TypeError);
 assert.throws(()=>battleFixtureIdentity(Buffer.from(JSON.stringify(e).replace('"session_epoch":1','"session_epoch":1,"session_epoch":2'))),TypeError);
 assert.throws(()=>hash({...e,payload:{...e.payload,seed:1}}),TypeError);
 const identity={uid:id,sessionId:dragon};
 assert.throws(()=>battleFixturePlan(identity,'battle.resolve',bytes({...e,payload:{...e.payload,lineup:[...e.payload.lineup,...e.payload.lineup]}})),TypeError);
 const plan=battleFixturePlan(identity,'battle.resolve',bytes(e));
 const pending={request_id:id,status:'pending',battle_id:dragon,retry_after_ms:1000};
 assert.equal(plan.validate(bytes(pending)).battle_id,dragon);
 assert.throws(()=>plan.validate(bytes({...pending,seed:'private'})),TypeError);
 assert.throws(()=>plan.validate(bytes({...pending,request_id:dragon})));
});
