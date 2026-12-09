import test from 'node:test';
import assert from 'node:assert/strict';
import { localTargetRules } from '../lib/local-target-rules.mjs';
import * as api from '../lib/target-selection.mjs';
import { runTargetCases } from './target-selection-cases.mjs';
test('deterministic targeting primitives and permutation invariance',()=>{
 const result=runTargetCases(assert,localTargetRules,api);
 assert.equal(result.permutation_cases,1000);
 console.log(JSON.stringify(result));
});
