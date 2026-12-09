import test from 'node:test';
import assert from 'node:assert/strict';
import { localStatComponents } from '../lib/local-combat-stat-components.mjs';
import { dragonBaseStats,enemyComponents,buildStatComponents } from '../lib/combat-stat-components.mjs';
import { runStatCases } from './stat-components-cases.mjs';
test('pinned base stat components and integer monotonicity',()=>{
 const result=runStatCases(assert,localStatComponents,dragonBaseStats,enemyComponents,buildStatComponents);
 assert.equal(result.monotonic_cases,1760);
 console.log(JSON.stringify(result));
});
