import test from 'node:test';
import assert from 'node:assert/strict';
import { localSeededDuelRules } from '../lib/local-seeded-duel-rules.mjs';
import * as api from '../lib/basic-battle-harness.mjs';
import { runSeededDuelCases } from './seeded-duel-cases.mjs';
test('seeded wood/earth diagnostic duel with independent roll and effect oracle',()=>{
 const result=runSeededDuelCases(assert,localSeededDuelRules,api);
 assert.equal(result.traces,100);console.log(JSON.stringify(result));
});
