// Historical GCD1.7 reference uses experiment building production curve; not the calibrated P1 release.
// Automatic catalog/ledger smoke test using the same implementation as full simulation.
import {readFileSync} from 'node:fs';
import {simulate,validate} from './simulate-anti-inflation.mjs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const c=get('anti_inflation_rules');validate(c,get('buildings'),get('building_levels'),get('hq_levels_release'));const smoke={...c,simulation:{...c.simulation,seeds_per_case:4}};const a=simulate(smoke),b=simulate(smoke);if(JSON.stringify(a)!==JSON.stringify(b)||a.length!==75)throw Error('nondeterministic or incomplete');for(const x of a)for(const m of x.checkpoints)for(const r of Object.values(m.resources)){if(r.trial_p50>r.baseline_p50||((x.cohort==='hoarder'||x.hq<18)&&r.trial_p50!==r.baseline_p50))throw Error('opt-out mismatch');}console.log('PASS anti-inflation catalog + ledger + opt-out + repeatability');
