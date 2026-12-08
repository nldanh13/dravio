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
 assert.ok(['sk_mouth','sk_chest','sk_ground'].includes(x.vfx_socket),'canonical sk_* socket '+x.id);
 assert(Object.values(v.socket_aliases).includes(x.vfx_socket)||x.vfx_socket==='sk_ground','legacy alias map covers '+x.vfx_socket);
 assert(rigs.filter(r=>r.kind==='dragon').every(r=>r.sockets.includes(x.vfx_socket)),'socket '+x.vfx_socket);
 assert(x.particle_budget.low<=120&&x.particle_budget.low<=x.particle_budget.mid&&x.particle_budget.mid<=x.particle_budget.high);
 assert(x.windup_seconds>=0&&x.impact_seconds>=0&&x.hitstop_ms<=40);
 for(const f of ['windup_seconds','impact_seconds'])assert(Math.abs(x[f]*10-Math.round(x[f]*10))<1e-9,'0.1 s marker quantum '+x.id+' '+f);
}
// Scene-wide particle ceilings must equal animation_specs tiers (AN04 §4.3, UX10 §6).
assert.deepEqual([v.global_limits.low_tier_max_active_particles,v.global_limits.mid_tier_max_active_particles,v.global_limits.high_tier_max_active_particles],[300,600,1000]);
assert.equal(v.global_limits.marker_quantum_s,0.1);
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
const jobs=new Map(),receipts=new Map(),daily=new Set(),active=new Set(),claims=new Set(),totals=new Map(),cycles=new Map(),earned=new Set();
const cycleKey=(a,w)=>JSON.stringify([a,boss.id,w]);
const memberKey=(a,w,u)=>JSON.stringify([a,boss.id,w,u]);
const claimKey=(u,w,t,v)=>JSON.stringify([u,boss.id,w,t,v]);
const weekOf=day=>{const d=new Date(day+'T00:00:00Z');d.setUTCDate(d.getUTCDate()+4-(d.getUTCDay()||7));const year=d.getUTCFullYear();return year+'-W'+String(Math.ceil(((d-new Date(Date.UTC(year,0,1)))/86400000+1)/7)).padStart(2,'0');};
const createCycle=(a,w,damage=0)=>cycles.set(cycleKey(a,w),{damage});
createCycle('a','2026-W50',boss.weekly_hp-6000);
const admission=(uid,id,day,hash,alliance='a',enabled=true)=>{
 if(!enabled)return 'FEATURE_LOCKED';
 if(jobs.has(uid+'/'+id))return jobs.get(uid+'/'+id).hash===hash?'retry':'REQUEST_CONFLICT';
 if(active.has(uid))return 'BATTLE_BUSY';
 const quota=uid+'/'+boss.id+'/'+day;if(daily.has(quota))return 'DAILY_LIMIT';
 const week=weekOf(day),cycle=cycleKey(alliance,week);
 if(!cycles.has(cycle))createCycle(alliance,week);
 if(cycles.get(cycle).damage>=boss.weekly_hp)return 'BOSS_ALREADY_DEFEATED';
 daily.add(quota);active.add(uid);jobs.set(uid+'/'+id,{uid,id,hash,alliance,cycle,quota,fence:1,lease:15,deadline:120,week,state:'running'});return 'reserved';
};
const finish=(uid,id,hash,fence,now,actual,server=true)=>{
 const key=uid+'/'+id,j=jobs.get(key);if(!server||!j)return 'denied';if(j.hash!==hash)return 'REQUEST_CONFLICT';if(receipts.has(key))return receipts.get(key);
 if(j.state!=='running'||fence!==j.fence||now>=j.lease||now>=j.deadline||!Number.isSafeInteger(actual)||actual<0)return 'denied';
 const c=cycles.get(j.cycle),credit=Math.min(actual,boss.weekly_hp-c.damage,boss.max_damage_credited_per_attempt);
 c.damage+=credit;const m=memberKey(j.alliance,j.week,uid);totals.set(m,(totals.get(m)||0)+credit);
 // Fixture models a currently eligible contributor; group-wide eligibility fan-out is a separate DB gate.
 for(const x of boss.personal_milestones)if(totals.get(m)>=x.damage)earned.add(claimKey(uid,j.week,'personal',x.damage));
 for(const x of boss.group_milestones)if(totals.get(m)>=boss.group_min_personal_damage&&c.damage>=x.damage)earned.add(claimKey(uid,j.week,'group',x.damage));
 j.state='finalized';active.delete(uid);const receipt=Object.freeze({week:j.week,credit,cycle_damage:c.damage,personal_total:totals.get(m)});receipts.set(key,receipt);return receipt;
};
const reclaim=(uid,id,now)=>{const j=jobs.get(uid+'/'+id);if(j?.state!=='running'||now<j.lease||now>=j.deadline||j.fence>=3)return false;j.fence++;j.lease=Math.min(j.deadline,now+15);return true;};
assert.equal(admission('u1','r1','2026-12-13','h1'), 'reserved');
assert.equal(admission('u2','r2','2026-12-13','h2'), 'reserved');
assert.equal(admission('u1','r3','2026-12-13','h3','b'),'BATTLE_BUSY');
assert.equal(finish('u1','r1','h1',1,1,10000,false),'denied');
assert.equal(finish('u1','r1','h1',0,1,10000),'denied');
assert.equal(finish('u1','r1','h1',1,15,10000),'denied');
const one=finish('u1','r1','h1',1,2,10000);assert.equal(one.credit,6000);
const two=finish('u2','r2','h2',1,3,10000);assert.equal(two.credit,0);assert.equal(cycles.get(cycleKey('a','2026-W50')).damage,boss.weekly_hp);
assert.equal(admission('u1','r3','2026-12-13','h3','b'),'DAILY_LIMIT');
assert.deepEqual(finish('u1','r1','h1',1,50,10000),one);
assert.equal(finish('u1','r1','different',1,3,10000),'REQUEST_CONFLICT');
assert.equal(admission('u1','r4','2026-12-14','h4'),'reserved');
assert.equal(jobs.get('u1/r4').week,'2026-W51');assert.equal(one.week,'2026-W50');
assert.equal(cycles.get(cycleKey('a','2026-W51')).damage,0);
assert.equal(reclaim('u1','r4',15),true);
assert.equal(finish('u1','r4','h4',1,16,10000),'denied');
const next=finish('u1','r4','h4',2,16,12345);assert.equal(next.credit,10000);
assert.equal(admission('u2','r6','2026-12-14','h6'),'reserved');
assert.equal(finish('u2','r6','h6',1,5,2000).cycle_damage,12000);
assert.deepEqual(finish('u1','r4','h4',2,25,12345),next,'immutable receipt after a later hit');
assert.equal(admission('u3','r5','2026-12-14','h5','a',false),'FEATURE_LOCKED');assert(!jobs.has('u3/r5'));
assert.equal(admission('u1','r7','2026-12-15','h7','b'),'reserved');
assert.equal(finish('u1','r7','h7',1,2,5000).cycle_damage,5000);
assert.equal(cycles.get(cycleKey('a','2026-W51')).damage,12000,'separate alliance cycles');
assert.equal(weekOf('2021-01-01'),'2020-W53');assert.equal(weekOf('2021-01-04'),'2021-W01');
const claim=(uid,week,type,value)=>{const key=claimKey(uid,week,type,value);if(!earned.has(key)||claims.has(key))return false;claims.add(key);return true;};
assert(claim('u1','2026-W50','personal',1000));assert(!claim('u1','2026-W50','personal',1000));
assert(!claim('u2','2026-W50','group',75000));assert(claim('u1','2026-W50','group',75000));
assert(!claim('u1','2026-W50','group',75000));assert(!claim('u1','2026-W51','group',75000));assert(claim('u1','2026-W51','personal',1000));
console.log(JSON.stringify({status:'offline_spec_checks',vfx:60,skill_pity_removed:60,errors:112,spatial:'experiment_only',alliance:'P3 gated; reference ledger only',production_allowed:false}));
