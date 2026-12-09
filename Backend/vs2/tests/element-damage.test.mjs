import test from 'node:test';
import assert from 'node:assert/strict';
import { localElementDamageRules } from '../lib/local-element-damage-rules.mjs';
import * as api from '../lib/element-damage.mjs';
import { runElementDamageCases } from './element-damage-cases.mjs';
test('local exact elemental components and split conservation',()=>{
 const result=runElementDamageCases(assert,localElementDamageRules,api);
 assert.equal(result.matrix_cases,891);
 assert.equal(result.split_cases,2000);
 console.log(JSON.stringify(result));
});
