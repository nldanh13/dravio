import test from 'node:test';
import assert from 'node:assert/strict';
import { localPveRules,checkLocalPveCandidate } from '../lib/local-pve-rules.mjs';
import * as math from '../lib/combat-math.mjs';
import { runCases } from './preflight-cases.mjs';
test('pinned PvE preflight and exact combat primitives',()=>{
 const n=runCases(assert,localPveRules,(a,r)=>checkLocalPveCandidate(a,Buffer.from(JSON.stringify(r))),math);
 assert.equal(n,41);
});
test('raw decoder rejects client stats and out-of-slice stage',()=>{
 const r={request_id:'30000000-0000-4000-8000-000000000001',session_epoch:1,config_version:1,payload:{
 stage_id:'PVE_001',lineup:[{dragon_id:'d1',position:0,atk:9000}],tactics:[{dragon_id:'d1',target_priority:'nearest',skill_order:[]}]}};
 assert.throws(()=>checkLocalPveCandidate({},Buffer.from(JSON.stringify(r))),TypeError);
 delete r.payload.lineup[0].atk;r.payload.stage_id='PVE_005';
 assert.throws(()=>checkLocalPveCandidate({},Buffer.from(JSON.stringify(r))),TypeError);
});
