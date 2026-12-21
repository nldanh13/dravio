// Read-only review of the pinned 365-day workload model, not a live economy forecast.
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {resolve} from 'node:path';

const opening = {gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50};
export function reconcile(row) {
  const resource = Object.entries(opening).map(([key,start]) => {
    const total = groups => Object.values(groups).reduce((sum, group) => {
      const n = group[key] ?? 0;
      assert(Number.isSafeInteger(n) && n >= 0, key + ' invalid ledger quantity');
      return sum + n;
    },0);
    const faucets = total(row.earned), sinks = total(row.spent), end = row.resources[key];
    assert(Number.isSafeInteger(end) && end >= 0);
    assert.equal(end,start + faucets - sinks,key + ' wallet drift');
    return {key,start,faucets,sinks,end,net:faucets-sinks,
      sinkRatio:faucets ? Number((sinks/faucets).toFixed(4)) : null};
  });
  for (const groups of [row.earned,row.spent])
    for (const group of Object.values(groups))
      for (const key of Object.keys(group)) assert(Object.hasOwn(opening,key), 'Untracked wallet: '+key);
  return {days:row.days,visits:row.visits_per_day,policy:row.policy,hq:row.hq,
    careShortfallVisits:row.care_shortfall_visits,resource};
}
export function audit() {
  const script = fileURLToPath(new URL('./GCD-1.0/simulate-budget-365.mjs',import.meta.url));
  const scenarios = [30,90,180,365].flatMap(days =>
    JSON.parse(execFileSync(process.execPath,[script,String(days)],{encoding:'utf8'})).map(reconcile));
  assert.equal(scenarios.length,24);
  return {model:'pinned workload simulation; not real players or rare item supply',scenarios};
}
if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href)
  console.log(JSON.stringify(audit(),null,2));
