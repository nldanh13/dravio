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

const sh=bs.local_showcase;
ok(sh?.id==='SHOWCASE_V1'&&sh.feature==='P1'&&sh.own_content_only&&sh.local_image_only&&sh.explicit_preview_and_share&&sh.requires_region_age_privacy_legal_device_approval&&existsSync(resolve(root,sh.source)),'showcase scope');
for(const k of ['runtime_enabled','custom_text','public_code','public_profile','upload','cross_uid','server_mutation','share_reward','new_backend_infrastructure'])ok(sh[k]===false,'showcase lock '+k);
ok(sh.max_png_bytes===2097152&&sh.max_concurrent_renders===1&&sh.read_only_visit==='P3_candidate_separate_gate','showcase budgets');
const shareActions=data(dir+'ux_action_additions.json').actions.filter(a=>a.contract==='SHOWCASE_V1');
ok(shareActions.length===2&&shareActions.every(a=>a.feature==='P1'&&a.operation==='local'&&a.endpoint==='—'&&!a.request_id_required&&a.local_preview_required&&!a.runtime_enabled&&!a.server_mutation&&!a.upload&&!a.share_reward&&existsSync(resolve(root,a.spec))),'showcase action contract');
ok(shareActions.some(a=>a.id==='UI_island_showcase'&&a.screen_id==='island')&&shareActions.some(a=>a.id==='UI_dragon_profile_showcase'&&a.screen_id==='dragon_profile'),'showcase bindings');
ok(!data(dir+'screen_actions.json').some(a=>a.feature==='P1'&&/^(profile\.get_public|island\.visit_get|friend\.|group\.|chat[._])/.test(a.endpoint||'')),'no P1 public social endpoint');
console.log('PASS SHOWCASE_V1: two local actions only; runtime and social gates locked');

// FEASIBILITY_V1 is design-only, never grants production/commerce privileges.
const fz=manifest.feasibility_policy;
ok(fz?.id==='FEASIBILITY_V1'&&existsSync(resolve(root,fz.source))&&fz.runtime_enabled===false,'feasibility source/lock');
ok(fz.starter_iap.enabled===false&&fz.starter_iap.gcd_shop_24h_unchanged&&fz.starter_iap.earliest_phase==='soft_launch'&&fz.starter_iap.requires.includes('explicit_approval')&&fz.starter_iap.requires.includes('cosmetic_only')&&fz.future_paid_convenience_enabled===false&&fz.monthly_pass_enabled===false,'starter/future commerce lock');
ok(fz.analytics.enabled===false&&fz.analytics.raw_gameplay_db_retention_days===0&&fz.analytics.spool_ttl_hours===24&&fz.analytics.max_rows===10000&&fz.analytics.max_bytes===10485760,'analytics isolation design');
const fam=fz.visual.families;
ok(fz.visual.enabled===false&&fam.length===6&&new Set(fam.map(x=>x.family_id)).size===6&&fam.every(x=>data(dir+'families.json').some(y=>y.id===x.family_id))&&Math.max(...fam.map(x=>x.island))/Math.min(...fam.map(x=>x.island))<=1.65&&Math.max(...fam.map(x=>x.battle))/Math.min(...fam.map(x=>x.battle))<=1.4&&fz.visual.element_icon_and_ring,'visual scale and cue');
ok(fz.anti_cheat.replay_duration_enforced===false&&fz.anti_cheat.skip_is_evidence===false&&fz.anti_cheat.permanent_ban_human_only&&fz.anti_cheat.solo_review_delay_hours>=24,'solo review / skip');
for(const key of ['d1','d7','d30','tutorial'])ok(fz.kpi.minimum[key]<fz.kpi.target[key]&&fz.kpi.target[key]<fz.kpi.scale[key],'KPI increasing '+key);
for(const key of ['crash_max','anr_max'])ok(fz.kpi.minimum[key]>fz.kpi.target[key]&&fz.kpi.target[key]>fz.kpi.scale[key],'KPI decreasing '+key);
ok(fz.kpi.hard_gates_required&&fz.paid_ua.enabled===false&&fz.paid_ua.min_net_ltv_cac>=1.2&&fz.paid_ua.max_payback_days<=180&&fz.paid_ua.positive_contribution,'UA locks/gate');
console.log('PASS FEASIBILITY_V1 design-only locks and consistency');

const qg=manifest.quality_gate_policy;
ok(qg?.id==='QUALITY_GATE_V2'&&qg.runtime_enabled===false&&existsSync(resolve(root,qg.source)),'quality policy lock/source');
ok(qg.genetics.model_only&&qg.genetics.rarity_pairs===49&&qg.genetics.max_generation===10&&qg.genetics.ancient_trials_per_case===1000000&&existsSync(resolve(root,qg.genetics.script)),'genetics design');
ok(qg.combat.model_only&&qg.combat.profiles===7&&qg.combat.final_stage_seeds===100&&!qg.combat.boss_balance_changed&&!qg.combat.readiness_enabled&&existsSync(resolve(root,qg.combat.script)),'combat design lock');
ok(!qg.lore.pvp_mechanics_changed&&!qg.lore.official_names_changed&&!qg.playtest.human_tests_run&&qg.playtest.pt1.en===6&&qg.playtest.pt2.en===15&&qg.audio.licensed_asset_first&&!qg.audio.purchase_approved&&!qg.audio.assets_acquired,'lore/playtest/audio lock');
console.log('PASS QUALITY_GATE_V2 design-only scope');

const sv=manifest.schema_v2_policy,cr=manifest.content_release_policy;
ok(sv?.id==='GAMEDATA_SCHEMA_V2'&&sv.runtime_enabled===false&&sv.legacy_physical_ids_preserved&&sv.research_mapped===47&&sv.research_blocked===5&&sv.hybrid_candidate_count===12&&!sv.hybrid_enabled&&!sv.error_lqa_approved&&[sv.source,sv.adapter,sv.schema].every(p=>existsSync(resolve(root,p))),'schema v2 lock');
ok(cr?.id==='EVOLUTION_RELEASE_GATE_V1'&&cr.runtime_enabled===false&&cr.required_asset_status==='approved'&&cr.initial_art_candidate_count===90&&cr.deferred_evolution_count===150&&Object.keys(cr.flags).length===6&&Object.values(cr.flags).every(v=>v===false),'evolution content lock');
deny('hybrid_species_candidates');console.log('PASS schema V2 and evolution release locks');

const sys=manifest.system_review_policy;
ok(sys?.id==='SYSTEM_REVIEW_V2'&&sys.runtime_enabled===false&&sys.all_gameplay_candidates_disabled&&sys.approved_assets===0&&sys.initial_spec_candidates===125&&[sys.source,sys.catalog,sys.simulation,sys.asset_plan].every(p=>existsSync(resolve(root,p))),'system review locks');
deny('system_review_v2');console.log('PASS system review candidate scope');
