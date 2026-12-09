import test from 'node:test';
import assert from 'node:assert/strict';
import { localCastRules } from '../lib/local-cast-rules.mjs';
import * as api from '../lib/cast-clock.mjs';
import { runCastCases } from './cast-clock-cases.mjs';
test('local cast timing candidate, guards and cooldowns',()=>{
 const result=runCastCases(assert,localCastRules,api);
 assert.equal(result.schedules,390);
 console.log(JSON.stringify(result));
});
