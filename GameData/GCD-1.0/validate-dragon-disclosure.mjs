import {readFileSync,existsSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..'),g='GameData/GCD-1.0/';
const read=p=>readFileSync(resolve(root,p),'utf8'),data=k=>JSON.parse(read(g+k+'.json')).data,ok=(v,m)=>{if(!v)throw Error(m);};
const p=data('ux_specs').dragon_disclosure_policy,m=JSON.parse(read('GameData/implementation-profile.json'));
ok(p.id==='DRAGON_DISCLOSURE_V1'&&!p.runtime_deployed&&p.mechanics_unchanged&&p.feature==='P1'&&existsSync(resolve(root,p.source)),'design policy');
ok(p.axes.length===7&&new Set(p.axes).size===7&&p.concepts.length===7&&p.axes.every(x=>p.concepts.some(c=>c.id===x)),'seven concepts');
ok(p.mode_default==='simple'&&p.advanced_mode_available_after==='tutorial_done'&&!p.advanced_mode_requires_gameplay_unlock&&p.mandatory_tutorial_steps_added===0&&p.new_server_mutations===0&&p.new_screen_ids===0,'presentation only');
ok(p.limits.mandatory_new_concepts_per_step===1&&p.limits.proactive_tips_per_context===1&&p.limits.proactive_tips_per_session===2&&p.limits.max_default_summary_info_groups===3&&p.limits.max_primary_cta===1&&p.limits.show_all_blocking_requirements_before_commit&&!p.limits.repeat_dismissed_tip,'disclosure limits');
ok(p.display.simple_groups.length===3&&p.display.advanced_tabs.length===5&&p.display.hidden_genes_never_sent&&p.display.rarity_and_outcome_disclosed_at_claim&&p.display.age_and_level_distinct&&p.display.help_on_demand&&!p.display.auto_equip&&!p.display.auto_spend&&p.display.advanced_preserves_existing_feature_gates,'UI invariants');
const t=data('tutorial_steps'),s=id=>t.find(x=>x.id===id).structured;
ok(t.filter(x=>x.section==='mandatory').length===11&&s('TUT_006').target_seconds===7&&s('TUT_006').reward.qty===1&&s('TUT_009').transfer_from_existing_buffer.qty===200&&s('TUT_010').cost.food===50&&s('TUT_010').reward.dragon_level===2&&s('TUT_011').completion_event==='tutorial_done','tutorial baseline');
const pv=data('pve_stages').find(x=>x.id==='PVE_001');ok(pv.unlock_requirements.min_age==='juvenile'&&pv.unlock_requirements.tutorial_done&&pv.unlock_requirements.min_health===40,'no invented PvE unlock');
const skill=data('skill_learning_rules');ok(skill.learned_max===8&&JSON.stringify(skill.slot_unlocks)===JSON.stringify([[1,2],[10,3],[25,4],[40,5]])&&skill.no_automatic_equip,'skill baseline');
ok(m.dragon_disclosure_policy.contract===p.id&&!m.dragon_disclosure_policy.runtime_deployed&&!m.production_ready&&['P2','P3','P4'].every(k=>m.feature_flags[k]===false),'manifest locks');
ok(read('Docs/CURRENT.md').includes(p.id)&&read('Docs/GDD-2.0/06-UX-UI/screens/S32-dragon-profile.md').includes(p.id),'doc binding');
// Abstract presentation-only model, not real UI or device/retention test.
const seen=new Set();let count=0;function tip(ids,{pending=false,contextSeen=false}={}){if(pending||contextSeen||count>=p.limits.proactive_tips_per_session)return null;const k=ids.find(x=>p.axes.includes(x)&&!seen.has(x));if(!k)return null;seen.add(k);count++;return k;}
ok(tip(['level','age','rarity'])==='level'&&tip(['age'],{contextSeen:true})===null&&tip(['age'],{pending:true})===null,'one context; no pending overlay');
ok(tip(['level','age'])==='age'&&tip(['rarity'])===null,'no repeat; session cap');
console.log('PASS DRAGON_DISCLOSURE_V1 static and abstract tip model; actual UI/playtest NOT RUN');
