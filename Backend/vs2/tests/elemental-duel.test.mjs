import test from 'node:test';
import assert from 'node:assert/strict';
import { localElementalDuelRules } from '../lib/local-elemental-duel-rules.mjs';
import { simulateElementalDuel,simulateBasicDuel,simulateSkillDuel } from '../lib/basic-battle-harness.mjs';
import { runElementalDuelCases } from './elemental-duel-cases.mjs';
test('primary elemental diagnostic duel and independent exact damage oracle',()=>{
 const result=runElementalDuelCases(assert,localElementalDuelRules,simulateElementalDuel,simulateBasicDuel,simulateSkillDuel);
 assert.equal(result.traces,100);console.log(JSON.stringify(result));
});
