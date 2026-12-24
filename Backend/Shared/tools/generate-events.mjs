// Mirror EVT_RESEARCH_WEEKEND of event_catalog.json in ResearchWeekend.cs (D20.35). Run with --write after the source changes.
import assert from 'node:assert/strict';
import {readFileSync, writeFileSync} from 'node:fs';

const root = new URL('../../../', import.meta.url);
const event = JSON.parse(readFileSync(new URL('GameData/GCD-1.0/event_catalog.json', root), 'utf8')).data.find(e => e.id === 'EVT_RESEARCH_WEEKEND');
// The server knows this one shape only. Anything else needs new code, not a new number.
assert.deepEqual([event.schedule, event.utc, event.effect.applied_at, event.effect.subject_to_existing_cap, event.reward_milestones],
  ['first Saturday UTC 00:00 through Monday UTC 00:00 each month', true, 'start_only', true, []]);
const cut = event.effect.research_duration_reduction_pct;
assert.ok(Number.isInteger(cut) && cut > 0 && cut < 70);
assert.equal(event.duration_seconds, 2 * 86400);

const target = new URL('../Domain/State/ResearchWeekend.cs', import.meta.url);
const current = readFileSync(target, 'utf8').replaceAll('\r\n', '\n');
const expected = current.replace(/Percent = \d+, Duration = \d+;/, `Percent = ${cut}, Duration = ${event.duration_seconds};`);
if (process.argv.includes('--write')) writeFileSync(target, expected);
else assert.equal(current, expected, 'Run node Backend/Shared/tools/generate-events.mjs --write');
console.log('PASS research weekend');
