// Freeze integrity guard, not a second profile or a runtime permission check.
import assert from 'node:assert/strict';
import {readFileSync,readdirSync} from 'node:fs';
import {resolve,relative,dirname,sep} from 'node:path';
import {fileURLToPath} from 'node:url';
import {manifest,blobSha,loadCatalog} from '../resolve-implementation.mjs';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..');
const read=p=>readFileSync(resolve(root,p));
const lock=JSON.parse(read('GameData/p1-freeze.json'));
const eq=(a,b,name)=>assert.deepEqual(a,b,name);
eq(lock.id,'P1_FREEZE_V1','freeze ID');eq(lock.profile,manifest.profile,'profile drift');
eq(lock.status,'scope_and_source_lock_not_production','freeze not release approval');
const pinned=new Set();
for(const x of lock.source_pins){
 assert.ok(typeof x.path==='string'&&!x.path.includes('\\')&&!x.path.startsWith('/')&&x.path.split('/').every(s=>s&&s!=='.'&&s!=='..'),'unsafe path');
 assert.ok(/^[a-f0-9]{40}$/.test(x.git_blob_sha)&&!pinned.has(x.path),'duplicate or invalid SHA '+x.path);pinned.add(x.path);
 eq(blobSha(read(x.path)),x.git_blob_sha,'Frozen source drift: '+x.path+'; review decision and lock in same PR');
}
const mandatory=new Set(['AGENTS.md','Docs/CURRENT.md','GameData/implementation-profile.json',...Object.values(manifest.domain_rules),'GameData/project-core-localization.mjs','GameData/project-p1-localization.mjs']);
const doc=read('Docs/CURRENT.md').toString('utf8');
for(const [,link] of doc.matchAll(/\[[^\]\n]+\]\(([^)\s]+)\)/g)){
 const path=relative(root,resolve(root,'Docs',link.split('#')[0])).split(sep).join('/');
 if(path!=='GameData/p1-freeze.json')mandatory.add(path);
}
for(const dir of ['Docs/GDD-2.0/01-Gameplay','Docs/GDD-2.0/02-World-Art-Audio','Docs/GDD-2.0/03-Tech'])
 for(const f of readdirSync(resolve(root,dir)))if(/^D\d\d.*Detail\.md$/.test(f))mandatory.add(dir+'/'+f);
for(const dir of ['GameData/design','GameData/localization'])
 for(const f of readdirSync(resolve(root,dir)))if(f.endsWith('.json'))mandatory.add(dir+'/'+f);
eq([...pinned].sort(),[...mandatory].sort(),'Freeze coverage: every CURRENT link, domain/detail and sidecar must be classified and pinned');
eq(manifest.feature_flags,{P1:true,P2:false,P3:false,P4:false},'phase lock');
eq(manifest.experimental_directions,{DIR09:false,DIR10:false,DIR11:false,DIR12:false},'DIR decisions deferred');
eq(Object.keys(manifest.modules).length,12,'module inventory');
assert.ok(Object.values(manifest.modules).every(x=>x===false),'module promoted');
eq(Object.keys(manifest.content_release_policy.flags).length,6,'content inventory');
assert.ok(Object.values(manifest.content_release_policy.flags).every(x=>x===false),'content promoted');
assert.ok(!manifest.production_ready&&!manifest.deployment_allowed,'production lock');
eq(manifest.lookup.hq_levels,'GameData/GCD-1.0/hq_levels_release.json','HQ alias');
eq(manifest.lookup.building_levels,'GameData/GCD-1.0/building_levels_release.json','building alias');
assert.ok(loadCatalog('building_levels').data.every(x=>x.steps===1),'one step per level');
const b=loadCatalog('builder_rules').data,p=loadCatalog('progression_rules').data;
eq(b.diamond_finish_requires_profile_flag,'DIR11','diamond finish gate');
for(const k of ['build_steps_proposal_DIR09','late_hq_cost_proposal_DIR10','diamond_limit_proposal_DIR11','tower_proposal_DIR12'])eq(p[k],false,k);
eq(b.queue_base_slots,2,'P1 queue');eq(b.cancel_started_refund_fraction,.5,'started cancel');eq(b.cancel_unstarted_refund_fraction,1,'reservation release');
const bio=loadCatalog('biology_rules').data;
eq(bio.death,false,'no death');eq(bio.health,{conservation_delta_hour:-1,minimum:30,rest_recover_per_hour:5,recover_min_hunger:50,combat_min:40},'natural recovery baseline');
eq(bio.preserved_roster.rest_recovery,false,'preserved freeze');
const gear=loadCatalog('equipment_rules').data;
eq(gear.era_multiplier,[1,2,4.5,17,53],'era enhancement baseline');
eq(loadCatalog('recipes').data.filter(x=>x.feature==='P1').length,11,'P1 recipe count');
eq(loadCatalog('pve_stages').data.length,20,'P1 stage count');
for(const k of ['treatment_rules','anti_inflation_rules','economy_cost_review','craft_food_research_review','shop_catalog','tournament_rules','market_rules','story_quests','story_chapters','research','pvp_rules','system_review_v2']){
 assert.ok(!Object.hasOwn(manifest.lookup,k),'deferred lookup '+k);
 assert.throws(()=>loadCatalog(k),undefined,'blocked '+k);
}
const wire=JSON.parse(read('GameData/design/p1-wire-v4.schema.json'));
eq(wire.status,'design_candidate_not_runtime','wire candidate');
eq(wire.production_allowed,false,'wire gate');eq(Object.keys(wire.endpoints).length,34,'34 existing actions');eq(Object.keys(wire.proposed_actions).length,4,'4 proposals');
const league=JSON.parse(read('GameData/design/dravio-league-v1.json'));
eq(league.enabled,false,'league locked');eq(league.feature,'P3','league phase');
assert.ok(!manifest.business_social_policy.cross_uid_interaction_through_p2&&!manifest.business_social_policy.live_iap_enabled,'business lock');
console.log(JSON.stringify({status:'PASS',source_pins:pinned.size,baseline_catalogs:manifest.catalogs.filter(x=>x.role==='baseline').length,contracts:manifest.catalogs.filter(x=>x.role==='contract').length,production_allowed:false,scope:'freeze integrity, no runtime/Alpha evidence'}));
