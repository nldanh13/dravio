import test from 'node:test';
import assert from 'node:assert/strict';
import { localFounderGrowth } from '../lib/local-founder-growth.mjs';
import { projectIdleFounder } from '../lib/founder-growth.mjs';
import { runGrowthCases } from './founder-growth-cases.mjs';
test('restricted founder idle growth with partition invariance',()=>{
 const result=runGrowthCases(assert,localFounderGrowth,projectIdleFounder);
 assert.equal(result.partition_cases,1000);
 console.log(JSON.stringify(result));
});
