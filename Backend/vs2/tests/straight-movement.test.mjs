import test from 'node:test';
import assert from 'node:assert/strict';
import { localMovementRules } from '../lib/local-movement-rules.mjs';
import { stepStraightMovement } from '../lib/straight-movement.mjs';
import { runMovementCases } from './straight-movement-cases.mjs';
test('local straight movement candidate and occupancy invariants',()=>{
 const result=runMovementCases(assert,localMovementRules,stepStraightMovement);
 assert.equal(result.trace_ticks,10000);
 console.log(JSON.stringify(result));
});
