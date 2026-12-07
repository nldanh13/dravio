// Report vs release gate: green regression is not evidence of readiness.
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {manifest,loadCatalog} from './resolve-implementation.mjs';
import {audit} from './audit-api-contract-v3.mjs';
function simulate(name){return JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL('./GCD-1.0/'+name+'.mjs',import.meta.url))],{encoding:'utf8'}));}
const combat=simulate('simulate-combat-10hz-prototype'),budget=simulate('simulate-budget-365');
const stages=[...new Set(combat.map(x=>x.stage))].map(stage=>{const r=combat.filter(x=>x.stage===stage);return {stage,n:r.length,wins:r.filter(x=>x.win).length,timeouts:r.filter(x=>x.outcome==='timeout').length,defeats:r.filter(x=>x.outcome==='team_defeated').length};});
const assets=loadCatalog('art_assets',{role:'contract'}).data;
const api=audit();
const blockers=['art_player_device_evidence','cosmetic_validation','reachable_full_engine_pve','integrated_economy_and_affordability','typed_api_contracts','region_latency','replay_codec_cross_language','catalog_delivery_security_and_budget','first_15_minutes_and_retention','e1_content_and_progression','privacy_security_legal_review','cross_layer_integration','device_and_alpha_playtest'].map(id=>({id,status:'unverified'}));
for(const s of stages.filter(s=>s.wins===0))blockers.push({id:'prototype_zero_wins:'+s.stage,status:'observed'});
const approved=assets.filter(x=>x.production_status==='approved').length;
if(!approved)blockers.push({id:'no_approved_assets',status:'observed'});
if(!manifest.content_release_policy.flags.evolution_e1)blockers.push({id:'e1_disabled',status:'observed'});
console.log(JSON.stringify({status:'BLOCKED',report_only:!process.argv.includes('--require-alpha'),production_allowed:manifest.deployment_allowed,approved_assets:approved,content_flags:manifest.content_release_policy.flags,api_counts:api.counts,api_contract_status:{p1_shapes:api.p1_contract_shapes,p1_proposed_actions:api.p1_proposed_actions,p1_runtime_implemented:api.p1_runtime_implemented,p3_payload_backlog:api.p3_payload_backlog},prototype_low_win_observations:stages.filter(s=>s.wins*2<s.n),stages,budget:budget.map(x=>({visits:x.visits_per_day,policy:x.policy,hq25_day:x.hq25_day,gold:x.resources.gold})),blockers,limits:'No evidence registry approved yet. This report never grants Alpha or production; legacy models are stress tests, not actual players.'},null,2));
if(process.argv.includes('--require-alpha'))process.exitCode=1;
