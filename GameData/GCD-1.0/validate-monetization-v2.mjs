// Offline candidate checks for MONETIZATION_V2; no shop, billing, price or runtime permission.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {manifest} from '../resolve-implementation.mjs';
const c=JSON.parse(readFileSync(new URL('../design/monetization-v2.json',import.meta.url),'utf8'));
let n=0;const t=(x,m)=>{assert.ok(x,m);n++;};
const bus=manifest.business_social_policy,fea=manifest.feasibility_policy;
t(c.enabled===false&&c.production_allowed===false,'locked candidate');
t(bus.live_iap_enabled===false&&bus.paid_diamond_enabled===false&&bus.paid_random_enabled===false&&bus.paid_power_enabled===false,'BUS flags');
t(bus.cross_uid_interaction_through_p2===false,'solo P0–P2');
const m=bus.monetization_v2;
t(m&&m.source==='GameData/design/monetization-v2.json'&&m.runtime_enabled===false,'manifest pointer');
t(['season_pass_enabled','steward_enabled','supporter_packs_enabled','ads_enabled','rewarded_ads_enabled','island_visit_enabled','island_vote_enabled'].every(k=>m[k]===false),'all V2 flags off');
t(fea.monthly_pass_enabled===false&&fea.future_paid_convenience_enabled===false,'feasibility flags off');
const pos=c.positioning;t(!pos.ads_sdk&&!pos.rewarded_ads&&!pos.paid_power&&!pos.paid_resources&&!pos.paid_random&&!pos.paid_diamond,'no ads, no P2W');
const inv=c.invariants;t(inv.hq25_f2p_min_days===180&&inv.auto_renew===false&&inv.paired_f2p_state_equal&&inv.owned_forever&&inv.adult_eligible_only,'invariants');
for(const k of ['resource','diamond','skill_book','food','slot_gameplay','speedup','stat'])t(inv.grants_forbidden.includes(k),'forbidden '+k);
const ready=new Set(c.phase_ready_kinds),gated=new Set(Object.keys(c.gated_kinds)),ref=c.retail_reference_usd;
const known=k=>ready.has(k)||gated.has(k);
const all=[...c.season_pass.variants.flatMap(v=>v.contents),...c.steward.recommended_contents,...c.supporter_packs.flatMap(s=>s.contents)];
for(const x of all){t(known(x.kind),'unknown kind '+x.kind);t(!inv.grants_forbidden.includes(x.kind),'forbidden grant '+x.kind);}
for(const s of c.supporter_packs)for(const x of s.contents)t(gated.has(x.kind)===!!x.gated,'gate marker '+s.id+'/'+x.kind);
// Season pass
const sp=c.season_pass;
t(sp.days===28&&sp.days%7===0&&sp.start.startsWith('UTC Monday'),'28 days = 4 UTC weeks');
t(sp.stamps_to_complete<=sp.days&&sp.stamps_to_complete<=Math.floor(sp.days*0.75),'completable with missed days');
t(sp.paid_tier_skip===false&&sp.retroactive_on_late_purchase===true&&sp.paid_track_grants==='cosmetic_only','no pressure');
t(sp.free_track.new_sources===false&&sp.free_track.same_entitlement_keys_no_double_grant===true,'free track adds no source');
const rewards=new Set(JSON.parse(readFileSync(new URL('reward_tables.json',import.meta.url),'utf8')).data.filter(r=>r.feature==='P1').map(r=>r.id));
for(const id of sp.free_track.mirrors_existing_rewards)t(rewards.has(id),'free track mirrors P1 reward '+id);
const pauseV=sp.variants.find(v=>v.id==='PASS_V_PAUSE_COMPATIBLE');
t(pauseV.contents.every(x=>ready.has(x.kind))&&pauseV.gated_kinds.length===0,'pause-compatible pass has no gated kind');
const value=(v,i)=>+v.contents.reduce((s,x)=>s+ref[x.kind][i]*x.qty,0).toFixed(2);
const ratios={};
for(const v of sp.variants)for(const price of sp.price_usd_candidates){ratios[v.id+'@'+price]=[+(value(v,0)/price).toFixed(2),+(value(v,1)/price).toFixed(2)];}
t(ratios['PASS_V_PAUSE_COMPATIBLE@4.99'][0]>=2,'pause pass value ≥2× at 4.99 (low retail)');
// Steward
const st=c.steward;t(st.auto_renew===false&&st.days===30,'non-renewing 30 days');
t(st.proposal_features.find(f=>f.id==='auto_harvest_when_full').verdict==='reject','auto harvest rejected');
t(st.proposal_features.find(f=>f.id==='extra_skill_preset_slots').verdict==='reject','paid skill preset slots rejected');
t(st.recommended_contents.every(x=>ready.has(x.kind)),'steward phase-ready only');
const sim=JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL('simulate-steward-convenience-365.mjs',import.meta.url))],{encoding:'utf8'}));
t(sim.length===14,'14 steward scenarios');
// The model spends greedily at visits, so income a visit earlier can reorder builds and move a 365-day total by about 0.1% either way
// (crystal price of main hall 11 from 40 to 110: worst -0.14%). 0.25% is that ordering noise, not a real loss.
const ORDER_NOISE_PCT=0.25;
for(const r of sim){t(r.f2p_hq25_day>=180&&r.auto_hq25_day>=180,'HQ25 floor '+r.case+'/'+r.policy);t(Object.values(r.production_gain_pct).every(x=>x>=-ORDER_NOISE_PCT),'auto never below F2P '+r.case);}
const maxGain=Math.max(...sim.map(r=>r.production_gain_pct.gold)),maxDays=Math.max(...sim.map(r=>r.hq25_days_saved));
t(maxGain>0&&maxDays>0,'auto harvest is a resource advantage → not sellable');
// Supporter and ladder
t(c.supporter_packs.every(s=>s.one_time_per_edition&&s.available_whole_edition_no_countdown),'no countdown');
const ladder=c.price_ladder_usd;t(ladder.every((x,i)=>!i||x>ladder[i-1]),'ascending ladder');
for(const p of [...sp.price_usd_candidates,...st.price_usd_candidates,...c.supporter_packs.map(s=>s.price_usd)])t(ladder.includes(p),'price on ladder '+p);
// Levers stay paused
for(const id of ['S87_READ_ONLY_VISIT','WEEKLY_ISLAND_VOTE'])t(c.levers.find(l=>l.id===id).status==='candidate_p3_paused','lever paused '+id);
// Sensitivity
const s=c.sensitivity,rows=s.scenarios.map(x=>{const gross=s.mau*x.payer_rate*x.arppu,net=gross*(1-s.refund)*(1-s.fee);return {id:x.id,gross:+gross.toFixed(2),net:+net.toFixed(2),contribution:+(net-s.monthly_cost_usd).toFixed(2),breakeven_mau:Math.ceil(s.monthly_cost_usd/(x.payer_rate*x.arppu*(1-s.refund)*(1-s.fee)))};});
t(rows[0].gross===300&&rows[1].gross===1000&&rows[2].gross===2000,'gross arithmetic');
t(rows[1].breakeven_mau===6812,'mid matches FEASIBILITY 6812');
console.log(JSON.stringify({checks:n,pass_value_ratio:ratios,steward_auto_max_gold_gain_pct:maxGain,steward_auto_max_hq25_days_saved:maxDays,sensitivity:rows,status:'design_only',runtime_enabled:false}));
// Set completion, alliance and web shop (appended checks)
{const sc=c.set_completion;let k=0;const tt=(x,mm)=>{assert.ok(x,mm);k++;};
tt(sc.deterministic&&sc.completion_reward_grants==='cosmetic_only'&&sc.every_piece_purchasable_or_free_after_season&&sc.last_piece_never_only_in_higher_bundle,'set fairness');
const ex=sc.example;tt(ex.pieces.length>=sc.pieces_per_set[0]&&ex.pieces.length<=sc.pieces_per_set[1],'set size');
tt(ex.pieces.filter(x=>x.source==='free').length>=sc.min_free_pieces&&ex.pieces.filter(x=>x.source==='retail').length<=sc.max_retail_pieces,'free/retail mix');
tt(ex.pieces.every(x=>ready.has(x.kind))&&ready.has(ex.completion_reward.kind),'example set phase-ready');
tt(sc.completion_reward_kinds_gated.every(x=>gated.has(x))&&sc.completion_reward_kinds_phase_ready.every(x=>ready.has(x)),'reward kinds classified');
tt(c.levers.find(l=>l.id==='ALLIANCE_COLLECTIVE_COSMETICS').status==='candidate_p3_paused','alliance paused');
tt(m.web_shop_enabled===false&&c.web_shop.status==='candidate_blocked'&&c.web_shop.requires.includes('in-app Play Billing still offered'),'web shop blocked');
console.log(JSON.stringify({extra_checks:k}));}
