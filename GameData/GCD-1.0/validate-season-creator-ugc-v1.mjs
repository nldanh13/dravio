// Offline candidate checks for SEASON_CREATOR_UGC_V1: conquest seasons, creator codes and preset-only identity.
// No PvP, shop, billing, payout or upload permission is granted here.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {manifest} from '../resolve-implementation.mjs';
const c=JSON.parse(readFileSync(new URL('../design/season-creator-ugc-v1.json',import.meta.url),'utf8'));
const mv2=JSON.parse(readFileSync(new URL('../design/monetization-v2.json',import.meta.url),'utf8'));
let n=0;const t=(x,m)=>{assert.ok(x,m);n++;};
const bus=manifest.business_social_policy;
t(c.status==='design_candidate_not_runtime'&&c.enabled===false&&c.production_allowed===false,'locked candidate');
t(manifest.feature_flags.P3===false&&manifest.feature_flags.P4===false,'P3/P4 still off');
t(bus.live_iap_enabled===false&&bus.paid_power_enabled===false&&bus.paid_random_enabled===false&&bus.paid_diamond_enabled===false,'BUS flags off');
t(bus.cross_uid_interaction_through_p2===false,'solo through P2');

// Conquest season
const s=c.conquest_season;
t(s.feature==='P3'&&s.enabled===false,'season gated P3');
t(s.days>=s.allowed_days_range[0]&&s.days<=s.allowed_days_range[1],'45–60 days');
t(s.days%28===0&&s.days%7===0&&s.start.startsWith('UTC Monday'),'aligned with 28-day cycles and UTC weeks');
let day=1;
for(const p of s.phases){t(p.days[0]===day&&p.days[1]>=p.days[0],'contiguous phase '+p.id);day=p.days[1]+1;if(!p.combat)t(!p.objective_capture,'no capture without combat '+p.id);}
t(day===s.days+1,'phases cover whole season');
t(s.phases[0].combat===false&&s.phases.at(-1).combat===false,'scout start, truce end');
t(new Set(s.rotation.map(r=>r.id)).size===s.rotation.length&&s.rotation.length>=3,'three distinct environments');
t(s.rotation.every(r=>r.player_resource_loss===false&&r.announce_hours_before>=24),'no loss, announced ahead');
t(s.rotation.every(r=>r.moves_player_islands!==true),'islands never move');
for(const k of ['island','dragons','dragon_lord','resources','items','gear','hq','alliance_membership','cosmetics','island_position'])t(s.persist.includes(k),'persist '+k);
t(s.reset.every(k=>!s.persist.includes(k)),'reset disjoint from persist');
t(s.reset.every(k=>/^(shared_objective_control|season_score|season_map_state)$/.test(k)),'only map/season state resets');
for(const k of ['stat','resource','diamond','speedup'])t(s.objective_control_forbidden_grants.includes(k)&&!s.objective_control_grants.includes(k),'objective no '+k);
t(s.rewards.kind==='cosmetic_only'&&s.rewards.economic_mint===false&&s.rewards.absence_penalty===false,'cosmetic rewards only');
t(s.anti_snowball.carry_over_control===false&&s.anti_snowball.max_objectives_held_per_alliance_candidate<s.anti_snowball.objective_count_candidate/2,'no single alliance majority');
t(s.settlement.idempotent_unique_per_season&&s.settlement.retry_cannot_move_to_next_season&&s.settlement.player_storage_moved===false,'settlement once');

// Creator code
const cc=c.creator_code;
t(cc.enabled===false&&/G2/.test(cc.earliest_phase),'creator code after G2');
t(cc.buyer_benefit==='none'&&cc.changes_price===false&&cc.unlocks_content===false,'code unlocks nothing (store 3.1.1)');
t(cc.code.issued_by==='studio_only'&&cc.code.self_registration===false,'studio-issued codes');
t(new RegExp(cc.code.pattern).test('DRAVIO2026')&&!new RegExp(cc.code.pattern).test('http://x'),'code pattern');
t(cc.attribution.player_can_change_or_remove&&cc.attribution.snapshot_at_purchase,'player controls attribution');
const kinds=new Set(['season_pass','supporter_packs','cosmetic_retail']);
t(cc.attribution.applies_to.every(k=>kinds.has(k)),'only cosmetic products');
t(mv2.invariants.grants_forbidden.includes('resource')&&mv2.invariants.grants_forbidden.includes('diamond'),'products stay cosmetic per V2');
const rs=cc.revenue_share;
t(rs.percent===5&&rs.base_options.includes(rs.base_recommended),'5% with listed base');
t(rs.base==='net_after_store_fee_tax_refund'&&c.decided['CC-01_revenue_share_base'].startsWith(rs.base)&&!c.pending_user_decisions.length,'CC-01: 5% of net revenue');
t(rs.hold_days_for_refund>=60&&rs.refund_clawback===true,'refund hold and clawback');
t(cc.fraud_guards.creator_own_accounts_excluded&&cc.fraud_guards.linked_accounts_excluded,'no self-referral');
t(cc.creator_requirements.adult&&cc.creator_requirements.ad_disclosure_required&&cc.creator_requirements.written_contract,'creator obligations');
t(cc.dashboard.aggregate_only&&cc.dashboard.buyer_identity_shown===false&&cc.dashboard.min_aggregate_count>=5,'buyer privacy');
const sb=cc.test_server;
t(sb.separate_realm_and_database&&sb.transfer_to_live===false&&sb.link_to_live_uid===false,'sandbox isolated');
t(sb.iap_enabled===false&&sb.creator_code_redeemable===false&&sb.reveals_breeding_rng_before_hatch===false,'sandbox no money, no RNG leak');
t(typeof sb.on_screen_watermark==='string'&&sb.on_screen_watermark.length>0,'sandbox watermark');

// Preset-only identity
const u=c.ugc_identity;
t(u.image_upload_enabled===false&&u.camera_or_gallery_access===false&&u.server_accepts==='preset_id_only','no image upload');
for(const k of ['bytes','base64','url','data_uri','unknown_id','unowned_id'])t(u.server_rejects.includes(k),'reject '+k);
t(new Set(u.slots.map(x=>x.id_prefix)).size===u.slots.length&&u.slots.every(x=>/^[A-Z]{3}_$/.test(x.id_prefix)),'distinct slot prefixes');
t(u.alliance_emblem.composed_from.every(x=>u.slots.some(s=>s.slot===x)),'emblem uses preset parts');
t(u.alliance_emblem.editor_rank==='R5'&&u.alliance_emblem.audit&&u.alliance_emblem.change_cooldown_hours>=24,'emblem change control');
t(u.reward_sources.includes('starter_free')&&u.reward_sources.includes('season_pass_free_track'),'free sources exist');
t(bus.local_showcase.upload===false&&bus.local_showcase.local_image_only===true,'showcase stays local');
t(u.reopen_requires.includes('separate_user_decision')&&u.reopen_requires.includes('human_review_queue'),'reopen needs decision');
console.log(JSON.stringify({status:'PASS',checks:n,scope:'offline candidate, no runtime/PvP/IAP/upload permission'}));
