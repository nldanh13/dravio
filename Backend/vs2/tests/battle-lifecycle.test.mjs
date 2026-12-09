import test from 'node:test';
import assert from 'node:assert/strict';
import { localBattleLifecycle } from '../lib/local-battle-lifecycle.mjs';
import { planClaim,planFinalize } from '../lib/battle-lifecycle.mjs';
import { runLifecycleCases } from './battle-lifecycle-cases.mjs';
test('battle lifecycle plans and serialized recovery traces',()=>{
 const result=runLifecycleCases(assert,localBattleLifecycle,planClaim,planFinalize);
 assert.equal(result.trace_cases,1000);
 console.log(JSON.stringify(result));
});
