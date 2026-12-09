import test from 'node:test';
import assert from 'node:assert/strict';
import { localHealthRules } from '../lib/local-health-rules.mjs';
import * as api from '../lib/health-effects.mjs';
import { runHealthCases } from './health-effects-cases.mjs';
test('local heal, shield, expiry and damage conservation',()=>{
 const result=runHealthCases(assert,localHealthRules,api);
 assert.equal(result.skill_levels,65);
 assert.equal(result.conservation_cases,2000);
 console.log(JSON.stringify(result));
});
