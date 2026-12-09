import test from 'node:test';
import assert from 'node:assert/strict';
import { localBasicDuelRules } from '../lib/local-basic-duel-rules.mjs';
import { simulateBasicDuel } from '../lib/basic-battle-harness.mjs';
import { runBasicBattleCases } from './basic-battle-cases.mjs';
test('neutral-only diagnostic duel integration',()=>{
 const result=runBasicBattleCases(assert,localBasicDuelRules,simulateBasicDuel);
 assert.equal(result.trace_cases,100);
 console.log(JSON.stringify(result));
});
