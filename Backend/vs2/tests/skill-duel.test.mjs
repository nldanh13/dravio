import test from 'node:test';
import assert from 'node:assert/strict';
import { localSkillDuelRules } from '../lib/local-skill-duel-rules.mjs';
import { simulateBasicDuel,simulateSkillDuel } from '../lib/basic-battle-harness.mjs';
import { runSkillDuelCases } from './skill-duel-cases.mjs';
test('explicit skill diagnostic duel integration',()=>{
 const result=runSkillDuelCases(assert,localSkillDuelRules,simulateBasicDuel,simulateSkillDuel);
 assert.equal(result.traces,100);console.log(JSON.stringify(result));
});
