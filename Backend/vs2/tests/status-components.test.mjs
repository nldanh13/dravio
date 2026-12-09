import test from 'node:test';
import assert from 'node:assert/strict';
import { localStatusRules } from '../lib/local-status-rules.mjs';
import * as api from '../lib/status-components.mjs';
import { runStatusCases } from './status-components-cases.mjs';
test('status lifecycle, event gaps and rolling CC candidate',()=>{
 const result=runStatusCases(assert,localStatusRules,api);
 assert.equal(result.cc_oracle_cases,1000);
 console.log(JSON.stringify(result));
});
