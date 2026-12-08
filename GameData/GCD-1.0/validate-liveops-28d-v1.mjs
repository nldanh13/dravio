// Offline candidate checks for LIVEOPS_28D_V1; no runtime event, reward or phase permission.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {manifest} from '../resolve-implementation.mjs';
const j=p=>JSON.parse(readFileSync(new URL(p,import.meta.url),'utf8'));
const c=j('../design/liveops-28d-v1.json'),mon=j('../design/monetization-v2.json');
const rules=new Set(j('progress_event_rules.json').data.map(r=>r.id)),fams=j('families.json').data;
let n=0;const t=(x,m)=>{assert.ok(x,m);n++;};
t(c.enabled===false&&c.production_allowed===false&&c.feature==='P4','locked');
t(manifest.feature_flags.P4===false&&manifest.business_social_policy.monetization_v2.liveops_28d_enabled===false,'flags off');
t(c.cycle.days===28&&c.cycle.weeks===4&&c.cycle.days===mon.season_pass.days&&c.cycle.manual_operation_required===false,'aligned with pass');
t(c.templates.length===4&&c.templates.map(x=>x.week).join()==='1,2,3,4','one template per week');
const s=c.scoring;t(s.retroactive===false&&s.count_only_events_inside_week&&s.new_action_types===false&&s.dedupe==='server event_id','scoring guards');
t(s.milestones_days.every((d,i)=>d>=1&&d<=7&&(!i||d>s.milestones_days[i-1]))&&Math.max(...s.milestones_days)<=s.max_days_needed_per_week&&s.max_days_needed_per_week<=5,'no grind: ≤5 of 7 days');
t(c.claim_key==='uid:event_template_id:utc_cycle:milestone','claim key');
const rp=c.reward_policy;t(rp.grants==='cosmetic_only'&&!rp.resource_grants&&!rp.skill_book_grants&&!rp.food_grants&&!rp.speedup_or_time_discount&&!rp.gold_exchange,'cosmetic only');
const ok=new Set([...mon.phase_ready_kinds,'set_piece_free']);
let free=0;
for(const tp of c.templates){
 const D20=new Set(['daily_complete','rewarded_pve_wins','rewarded_pve_wins_with_family']);
 for(const tr of tp.triggers)t(rules.has(tr)||(D20.has(tr)&&(tp.needs_progress_rule||[]).includes(tr)),'trigger exists or gap recorded '+tr);
 t(!tp.triggers.includes('evolve_success'),'evolution off');
 t(tp.rewards.map(r=>r.milestone_days).join()===s.milestones_days.join(),'milestones '+tp.id);
 for(const r of tp.rewards){t(ok.has(r.kind),'reward kind '+r.kind);if(r.kind==='set_piece_free')free++;}
}
t(free===rp.free_set_pieces_per_cycle&&free>=mon.set_completion.min_free_pieces,'2 free set pieces');
t(fams.length>=2,'family rotation pool');
// Claim simulation: duplicate events/claims and out-of-window events do not count.
const week=7*86400000,claims=new Set();
const days=evs=>new Set(evs.filter(e=>e.at>=0&&e.at<week).map(e=>Math.floor(e.at/86400000))).size;
const evs=[{at:-1},{at:0},{at:1000},{at:86400000},{at:3*86400000},{at:5*86400000},{at:week}];
t(days(evs)===4,'window half-open, distinct days');
const claim=(uid,tp,cy,m)=>{const k=[uid,tp,cy,m].join(':');if(claims.has(k))return false;claims.add(k);return true;};
t(claim('u','EVT_BUILD_FESTIVAL','c1',2)&&!claim('u','EVT_BUILD_FESTIVAL','c1',2)&&claim('u','EVT_BUILD_FESTIVAL','c2',2),'unique claim per cycle');
t(c.deferred_from_user_proposal.length===6,'deferred items recorded');
console.log(JSON.stringify({checks:n,templates:4,status:'design_only',runtime_enabled:false}));
// Returning festivals
{const f=c.returning_festivals;let k=0;const tt=(x,m)=>{assert.ok(x,m);k++;};
tt(f.enabled===false&&f.manual_operation_required===false,'festival locked, automatic');
tt(f.cycles_per_year*c.cycle.days===364,'13 cycles = 364 days');
const idx=[...Array(f.cycles_per_year).keys()].filter(i=>i%f.festival_every_n_cycles===0&&i<f.cycles_per_year-1);
tt(JSON.stringify(idx)===JSON.stringify(f.festival_cycle_indexes),'festival cycles');
tt(f.festivals.length===idx.length&&f.festivals.every((x,i)=>x.slot===i),'one festival per slot');
const fest=cycle=>{const y=cycle%f.cycles_per_year,s=f.festival_cycle_indexes.indexOf(y);return s<0?null:f.festivals[s].id;};
for(const x of f.festivals){const at=[];for(let cy=0;cy<f.cycles_per_year*3;cy++)if(fest(cy)===x.id)at.push(cy);tt(at.length===3&&at[1]-at[0]===f.return_policy.returns_every_cycles&&at[2]-at[1]===13,'returns yearly '+x.id);}
tt(Math.abs((365.25-364)-f.calendar_drift_days_per_year)<1e-9,'drift');
const rp2=f.return_policy;tt(rp2.past_free_pieces_claimable_again&&rp2.past_paid_pieces_back_in_store&&rp2.duplicate_grant==='skip_no_conversion'&&rp2.progress_carry_over===false,'no FOMO, no conversion');
console.log(JSON.stringify({festival_checks:k}));}
