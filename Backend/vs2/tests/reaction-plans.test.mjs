import test from 'node:test';
import assert from 'node:assert/strict';
import { localStatusRules } from '../lib/local-status-rules.mjs';
import { localReactionRules } from '../lib/local-reaction-rules.mjs';
import { planReaction } from '../lib/reaction-plans.mjs';
import { runReactionCases } from './reaction-plans-cases.mjs';
test('local reaction intent matrix and order invariance',()=>{
 const result=runReactionCases(assert,localReactionRules,localStatusRules,planReaction);
 assert.equal(result.matrix_cases,63);
 assert.equal(result.permutation_cases,1000);
 console.log(JSON.stringify(result));
});
