import test from 'node:test';
import assert from 'node:assert/strict';
import { localDragonNeeds } from '../lib/local-dragon-needs.mjs';
import { needsCheckpoint,settleDragonNeeds } from '../lib/dragon-needs.mjs';
import { runNeedsCases } from './dragon-needs-cases.mjs';
test('D06 trusted needs intervals and work stop boundaries',()=>{
 const result=runNeedsCases(assert,localDragonNeeds,needsCheckpoint,settleDragonNeeds);
 assert.equal(result.oracle_cases,1000);
 console.log(JSON.stringify(result));
});
