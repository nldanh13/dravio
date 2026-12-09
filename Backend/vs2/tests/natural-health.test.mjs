import test from 'node:test';
import assert from 'node:assert/strict';
import { localNaturalHealth } from '../lib/local-natural-health.mjs';
import { healthCheckpoint,settleHealth } from '../lib/natural-health.mjs';
import { runHealthCases } from './natural-health-cases.mjs';
test('D06 natural health segment projection and conservation',()=>{
 const result=runHealthCases(assert,localNaturalHealth,healthCheckpoint,settleHealth);
 assert.equal(result.partition_cases,1000);
 console.log(JSON.stringify(result));
});
