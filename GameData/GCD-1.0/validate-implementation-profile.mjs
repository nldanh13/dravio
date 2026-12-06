import {readFileSync,readdirSync,existsSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {manifest,loadCatalog,blobSha} from '../resolve-implementation.mjs';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..'),dir='GameData/GCD-1.0/';
const ok=(v,m)=>{if(!v)throw Error(m);};const data=p=>JSON.parse(readFileSync(resolve(root,p),'utf8')).data;
const roles=new Set(['baseline','contract','gated_design','experiment','evidence','control']);const files=readdirSync(resolve(root,dir)).filter(x=>x.endsWith('.json')).map(x=>dir+x).sort();
ok(JSON.stringify(manifest.catalogs.map(x=>x.path).sort())===JSON.stringify(files),'unclassified or duplicate catalog');
for(const row of manifest.catalogs){ok(roles.has(row.role)&&/^GameData\/GCD-1\.0\/[a-z0-9_]+\.json$/.test(row.path),'invalid role/path');ok(blobSha(readFileSync(resolve(root,row.path)))===row.git_blob_sha,'blob drift '+row.path);}
const allowed=manifest.catalogs.filter(x=>['baseline','contract'].includes(x.role));ok(Object.keys(manifest.lookup).length===allowed.length&&new Set(Object.values(manifest.lookup)).size===allowed.length,'lookup coverage');
for(const row of allowed){const key=row.path.slice(dir.length,-5).replace(/_release$/,'');ok(manifest.lookup[key]===row.path,'alias '+key);loadCatalog(key,{role:row.role});}
const p=data(dir+'release_profiles.json');const rc=p.profiles.find(x=>x.id==='release_candidate');ok(manifest.profile==='release_candidate'&&p.production_ready===false&&!rc.deployment_allowed&&!manifest.deployment_allowed&&!manifest.production_ready,'production lock');ok(JSON.stringify(rc.feature_flags)===JSON.stringify(manifest.feature_flags)&&JSON.stringify(rc.experimental_directions)===JSON.stringify(manifest.experimental_directions),'flag drift');ok(manifest.feature_flags.P1===true&&['P2','P3','P4'].every(x=>manifest.feature_flags[x]===false)&&Object.values(manifest.experimental_directions).every(x=>x===false),'phase lock');ok(Object.keys(manifest.modules).length===12&&Object.values(manifest.modules).every(x=>x===false)&&Object.values(rc.optional_design_modules).every(x=>x===false),'module lock');
for(const key of ['hq_levels','building_levels'])ok(manifest.lookup[key]===dir+rc.catalog_paths[key],'release alias');
for(const f of ['anti_inflation_rules','economy_cost_review','craft_food_research_review','shop_catalog','treatment_rules','skill_training_fee','optional_expense_rules','tournament_rules'])ok(data(dir+f+'.json').enabled===false,'experiment enabled '+f);
for(const f of ['tournament_seasons','landmark_projects'])ok(data(dir+f+'.json').every(x=>x.enabled===false),'experiment enabled '+f);
const deny=(key,opts)=>{let blocked=false;try{loadCatalog(key,opts);}catch{blocked=true;}ok(blocked,'unsafe lookup '+key);};
for(const x of manifest.catalogs.filter(x=>!['baseline','contract'].includes(x.role))){const key=x.path.slice(dir.length,-5);if(!Object.hasOwn(manifest.lookup,key))deny(key);}
for(const key of ['hq_levels_release','building_levels_release','../release_profiles','shop_catalog','economy_cost_review','research','market_rules','screen_actions'])deny(key);
deny('hq_levels',{profile:'experiment_round2'});deny('hq_levels',{purpose:'production'});deny('hq_levels',{role:'experiment'});ok(Object.keys(manifest.domain_rules).length===24&&Object.values(manifest.domain_rules).every(p=>existsSync(resolve(root,p))),'domain mapping');
console.log('PASS '+files.length+' classified catalogs; '+allowed.length+' pinned lookup paths; profile/phase/production and blocked lookup checks');

const bs=manifest.business_social_policy;
ok(bs?.version==='BUS-1.0'&&bs.design_model==='deterministic_cosmetics_first'&&bs.design_before==='P0'&&bs.earliest_live_iap==='soft_launch_after_explicit_approval','business design policy');
for(const k of ['live_iap_enabled','paid_diamond_enabled','paid_random_enabled','paid_power_enabled','chat_enabled','free_text_enabled','friends_enabled','group_enabled','dm_enabled','world_chat_enabled','cross_uid_interaction_through_p2','chat_infrastructure_through_p2','vn_release_approved'])ok(bs[k]===false,'business/social release gate '+k);
ok(bs.phase_scope.P2==='solo_pve_npc_map_per_uid_stock'&&bs.future_chat_retention_months===24&&existsSync(resolve(root,bs.source)),'social scope/retention/source');
console.log('PASS BUS-1.0: IAP/chat/cross-UID through P2 locked; no live activation');
