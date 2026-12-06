import {run as genetics} from './simulate-genetics-v2.mjs';
import {run as combat} from './simulate-combat-v2.mjs';
import assert from 'node:assert/strict';
const g=genetics(),c=combat();
assert.equal(g.rarity_pair_count,49);assert.equal(g.ancient_trials_per_case,1000000);assert.equal(g.valid_species_pairs+g.blocked_species_pairs,465);
assert(c.rows.filter(x=>x.stage==='PVE_020').every(x=>x.n===100));assert(c.rows.every(x=>x.wins+x.timeouts+x.defeats===x.n));
console.log(JSON.stringify({genetics:{ancient:g.ancient,births:g.totals,cohorts:g.cohorts.length,max_generation:Math.max(...g.cohorts.map(x=>x.gen)),mutations:g.mutation_counts},combat:{trials:c.trials,cells:c.rows.length,final_stage:c.rows.filter(x=>x.stage==='PVE_020')}},null,2));
console.log('PASS QUALITY_GATE_V2 offline model assertions, not balance approval');
