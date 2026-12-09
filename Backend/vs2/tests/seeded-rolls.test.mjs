import test from 'node:test';
import assert from 'node:assert/strict';
import { localRollRules } from '../lib/local-roll-rules.mjs';
import * as api from '../lib/seeded-rolls.mjs';
import { runRollCases } from './seeded-rolls-cases.mjs';
test('private seeded RNG golden vectors and probability gates',()=>{
 const result=runRollCases(assert,localRollRules,api);
 assert.equal(result.raw_words,32000);console.log(JSON.stringify(result));
});
