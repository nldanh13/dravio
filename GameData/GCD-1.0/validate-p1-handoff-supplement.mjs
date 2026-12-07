// Offline candidate/spec checks only; no SQL, Unity, provider or runtime test.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {manifest,loadCatalog} from '../resolve-implementation.mjs';
const raw=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8'));
const s=loadCatalog('skills').data, e=loadCatalog('skill_effect_specs').data;
const lr=loadCatalog('skill_learning_rules').data;
assert.equal(s.length,60);assert.equal(e.length,60);
assert.equal(lr.upgrade_success_percent,100);assert(e.every(x=>!Object.hasOwn(x,'pity')));
assert.deepEqual(loadCatalog('combat_rules').data.skill_upgrade_cost,[1,2,3,5]);
const v=loadCatalog('vfx_specs',{role:'contract'});
assert.equal(v.production_allowed,false);assert.equal(v.data.length,60);
assert.equal(new Set(v.data.map(x=>x.skill_id)).size,60);
const rigs=loadCatalog('animation_specs',{role:'contract'}).data.rigs;
for(const x of v.data){
 const k=s.find(y=>y.id===x.skill_id),f=e.find(y=>y.id===x.skill_id);assert.ok(k&&f);
 for(const field of ['kind','effect','target','cast_seconds','feature'])assert.equal(x[field],k[field]);
 for(const field of ['audio_key','visual_key'])assert.equal(x[field],f[field]);
 assert.equal(x.id,'VFX_'+k.id);assert.ok(x.sync_note.includes('authoritative'));
 assert.ok(['socket_mouth','socket_chest','self_root'].includes(x.vfx_socket));
 const alias=v.socket_aliases[x.vfx_socket];
 assert(rigs.filter(r=>r.kind==='dragon').every(r=>r.sockets.includes(alias)),'socket '+alias);
 assert(x.particle_budget.low<=120&&x.particle_budget.low<=x.particle_budget.mid&&x.particle_budget.mid<=x.particle_budget.high);
 assert(x.windup_seconds>=0&&x.impact_seconds>=0&&x.hitstop_ms<=40);
}
assert.equal(v.global_limits.low_tier_max_active_particles,120);
const a=raw('combat_spatial_ai');
assert.equal(a.enabled,false);assert.equal(a.production_allowed,false);
assert.equal(manifest.catalogs.find(x=>x.path.endsWith('/combat_spatial_ai.json')).role,'experiment');
assert.throws(()=>loadCatalog('combat_spatial_ai'));
assert.equal(a.data.simulation_determinism.tick_hz,10);
assert.equal(a.data.simulation_determinism.max_ticks,1800);
assert.equal(a.data.movement_and_collision.flying_ignores_ground_body_block,false);
for(const side of ['player','enemy']){
 const slots=a.data.arena_layout[side+'_spawn_slots'];assert.deepEqual(slots.map(x=>x.slot),[0,1,2,3,4]);
 const b=a.data.arena_layout.playable_bounds;
 assert(slots.every(x=>x.x>=b.x_min&&x.x<=b.x_max&&x.y>=b.y_min&&x.y<=b.y_max));
}
const families=loadCatalog('families').data;
assert.equal(a.data.family_locomotion.length,6);
for(const x of a.data.family_locomotion){const f=families.find(y=>y.id===x.family_id);assert.equal(x.rig,f.rig);assert.equal(x.adult_length_m,f.adult_length_m);assert(x.battle_move_speed_tiles_per_sec>0);}
assert.deepEqual(a.data.ai_decision_priority.active_skill_priority_order.map(x=>x.priority),[1,2,3,4,5,6,7]);
assert(loadCatalog('pve_stages').data.every(x=>x.battlefield.player_positions.length===5));
const ui=JSON.parse(readFileSync(new URL('../localization/ui-copy-and-errors-vi-en-v1.json',import.meta.url),'utf8'));
assert.equal(ui.error_messages.length,112);assert.equal(ui.error_messages.find(x=>x.id==='SESSION_REPLACED').cta_en,'Sign in again');
assert.equal(ui.error_messages.find(x=>x.id==='CHAT_RATE_LIMIT').ui_presentation,'inline_cooldown_no_toast');
assert(ui.common_ui.push_notifications.every(x=>!x.enabled_in_p1));
assert.equal(manifest.business_social_policy.cross_uid_interaction_through_p2,false);
assert.equal(manifest.feature_flags.P3,false);
assert.throws(()=>loadCatalog('alliance_bosses'));assert.throws(()=>loadCatalog('alliance_rules'));
const boss=raw('alliance_bosses').data[0],ar=raw('alliance_rules').data;
assert.equal(boss.id,'ALB_001');assert.equal(boss.feature,'P3');assert.equal(boss.not_live,true);assert.equal(ar.boss_subflag,false);
assert.equal(boss.weekly_hp,300000);assert.equal(boss.attempts_per_member_day,1);assert.equal(boss.max_damage_credited_per_attempt,10000);
// Single-threaded reference ledger; no proof of DB race, auth, membership or engine.
let damage=boss.weekly_hp-6000;
const jobs=new Map(),receipts=new Map(),daily=new Set(),claims=new Set(),totals=new Map();
const admission=(uid,id,day,hash,alliance='a',enabled=true)=>{
 if(!enabled)return 'FEATURE_LOCKED';
 if(jobs.has(uid+'/'+id))return jobs.get(uid+'/'+id).hash===hash?'retry':'REQUEST_CONFLICT';
 const quota=uid+'/'+boss.id+'/'+day;if(daily.has(quota))return 'DAILY_LIMIT';
 daily.add(quota);jobs.set(uid+'/'+id,{uid,id,hash,alliance,quota,fence:1,lease:15,deadline:120,week:day<'2026-12-14'?'2026-W50':'2026-W51',state:'running'});return 'reserved';
};
const finish=(uid,id,hash,fence,now,actual,server=true)=>{
 const key=uid+'/'+id,j=jobs.get(key);if(!server||!j)return 'denied';if(j.hash!==hash)return 'REQUEST_CONFLICT';if(receipts.has(key))return receipts.get(key);
 if(j.state!=='running'||fence!==j.fence||now>=j.lease||now>=j.deadline||!Number.isSafeInteger(actual)||actual<0)return 'denied';
 const credit=Math.min(actual,boss.weekly_hp-damage,boss.max_damage_credited_per_attempt);
 damage+=credit;const m=j.alliance+'/'+uid+'/'+j.week;totals.set(m,(totals.get(m)||0)+credit);
 j.state='finalized';const receipt=Object.freeze({week:j.week,credit,cycle_damage:damage,personal_total:totals.get(m)});receipts.set(key,receipt);return receipt;
};
assert.equal(admission('u1','r1','2026-12-13','h1'), 'reserved');
assert.equal(admission('u2','r2','2026-12-13','h2'), 'reserved');
assert.equal(admission('u1','r3','2026-12-13','h3','b'),'DAILY_LIMIT');
assert.equal(finish('u1','r1','h1',1,1,10000,false),'denied');
assert.equal(finish('u1','r1','h1',0,1,10000),'denied');
assert.equal(finish('u1','r1','h1',1,15,10000),'denied');
const one=finish('u1','r1','h1',1,2,10000);assert.equal(one.credit,6000);
const two=finish('u2','r2','h2',1,3,10000);assert.equal(two.credit,0);assert.equal(damage,boss.weekly_hp);
assert.deepEqual(finish('u1','r1','h1',1,50,10000),one);
assert.equal(finish('u1','r1','different',1,3,10000),'REQUEST_CONFLICT');
assert.equal(admission('u1','r4','2026-12-14','h4'),'reserved');
assert.equal(jobs.get('u1/r4').week,'2026-W51');assert.equal(one.week,'2026-W50');
assert.equal(admission('u3','r5','2026-12-14','h5','a',false),'FEATURE_LOCKED');assert(!jobs.has('u3/r5'));
const claim=(uid,alliance,week,type,value)=>{
 const m=(type==='personal'?boss.personal_milestones:boss.group_milestones).find(x=>x.damage===value);
 const total=totals.get(alliance+'/'+uid+'/'+week)||0;
 if(!m||total<(type==='personal'?value:boss.group_min_personal_damage)||(type==='group'&&damage<value))return false;
 const key=JSON.stringify([uid,boss.id,week,type,value]);if(claims.has(key))return false;claims.add(key);return true;
};
assert(claim('u1','a','2026-W50','personal',1000));assert(!claim('u1','a','2026-W50','personal',1000));
totals.set('b/u1/2026-W50',6000);assert(!claim('u1','b','2026-W50','personal',1000));
assert(!claim('u2','a','2026-W50','group',75000));assert(claim('u1','a','2026-W50','group',75000));
assert(!claim('u1','b','2026-W50','group',75000));
console.log(JSON.stringify({status:'offline_spec_checks',vfx:60,skill_pity_removed:60,errors:112,spatial:'experiment_only',alliance:'P3 gated; reference ledger only',production_allowed:false}));
