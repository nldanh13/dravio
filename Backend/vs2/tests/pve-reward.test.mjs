import test from 'node:test';
import assert from 'node:assert/strict';
import { localPveRewardRules } from '../lib/local-pve-reward-rules.mjs';
import { planPveReward,utcRewardDay } from '../lib/pve-reward-plan.mjs';
import { runRewardCases } from './pve-reward-cases.mjs';
test('pinned PvE reward intents, shared cap and UTC finalization',()=>{
 const result=runRewardCases(assert,localPveRewardRules,planPveReward,utcRewardDay);
 assert.equal(result.model_events,1000);
 console.log(JSON.stringify(result));
});
