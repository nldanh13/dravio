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
const idx=f.festival_cycle_indexes;
tt(idx.every((x,i)=>Number.isInteger(x)&&x>=0&&x<f.cycles_per_year&&(!i||x>idx[i-1])),'festival cycles');
tt(f.festivals.length===idx.length&&f.festivals.every((x,i)=>x.slot===i),'one festival per slot');
const fest=cycle=>{const y=cycle%f.cycles_per_year,s=f.festival_cycle_indexes.indexOf(y);return s<0?null:f.festivals[s].id;};
for(const x of f.festivals){const at=[];for(let cy=0;cy<f.cycles_per_year*3;cy++)if(fest(cy)===x.id)at.push(cy);tt(at.length===3&&at[1]-at[0]===f.return_policy.returns_every_cycles&&at[2]-at[1]===13,'returns yearly '+x.id);}
tt(Math.abs((365.25-364)-f.calendar_drift_days_per_year)<1e-9,'drift');
const rp2=f.return_policy;tt(rp2.past_free_pieces_claimable_again&&rp2.past_paid_pieces_back_in_store&&rp2.duplicate_grant==='skip_no_conversion'&&rp2.progress_carry_over===false,'no FOMO, no conversion');
console.log(JSON.stringify({festival_checks:k}));}
// Welcome back
{const w=c.welcome_back;let k=0;const tt=(x,m)=>{assert.ok(x,m);k++;};
tt(w.enabled===false&&w.source_rule==='D20.44','locked, anchored to D20.44');
const e=w.eligibility;tt(e.min_absence_days>=c.cycle.days&&e.cooldown_days_between_activations>=e.min_absence_days*3&&e.one_active_at_a_time,'eligibility');
tt(w.duration_days===7&&w.milestones_days.every((d,i)=>d<=5&&(!i||d>w.milestones_days[i-1])),'no grind');
tt(w.claim_key.includes('activation_id')&&w.rewards.map(r=>r.milestone_days).join()===w.milestones_days.join(),'claims');
const kinds=new Set([...mon.phase_ready_kinds,'missed_free_set_piece']);tt(w.rewards.every(r=>kinds.has(r.kind)),'cosmetic kinds');
for(const f of ['resource_catch_up','speedup','diamond','paid_offer_on_return','countdown','extra_push_notifications'])tt(w.forbidden.includes(f),'forbidden '+f);
// Activation simulation: absence and cooldown
const DAY=86400000,act=[];const login=(t,last)=>{const prev=act.at(-1);if(t-last<e.min_absence_days*DAY)return false;if(prev!==undefined&&t-prev<e.cooldown_days_between_activations*DAY)return false;act.push(t);return true;};
tt(!login(29*DAY,0)&&login(30*DAY,0)&&!login(70*DAY,35*DAY)&&login(130*DAY,90*DAY),'absence + cooldown');
console.log(JSON.stringify({welcome_back_checks:k}));}
// Year schedule
{const y=c.year_schedule,f=c.returning_festivals;let k=0;const tt=(x,m)=>{assert.ok(x,m);k++;};
const DAY=86400000,ep=Date.parse(y.example_epoch_utc+'T00:00:00Z');
tt(new Date(ep).getUTCDay()===1,'epoch Monday');
tt(y.cycles.length===f.cycles_per_year&&JSON.stringify(y.weeks)===JSON.stringify(c.templates.map(t=>t.id)),'13 cycles, 4 weekly templates');
for(const [i,cy] of y.cycles.entries()){
 tt(cy.cycle===i+1&&Date.parse(cy.example_start_utc+'T00:00:00Z')===ep+i*28*DAY&&Date.parse(cy.example_end_utc_exclusive+'T00:00:00Z')===ep+(i+1)*28*DAY,'contiguous '+cy.cycle);
 const fi=f.festival_cycle_indexes.indexOf(i);tt(cy.festival_id===(fi<0?null:f.festivals[fi].id),'festival slot '+cy.cycle);
}
tt(new Set(y.cycles.map(x=>x.theme_vi)).size===y.cycles.length,'unique themes');
console.log(JSON.stringify({schedule_checks:k}));}
// Holidays and classification
{const h=c.holidays,DAY=86400000;let k=0;const tt=(x,m)=>{assert.ok(x,m);k++;};
tt(h.enabled===false&&h.claim_key==='uid:holiday_id:year:milestone','holiday locked');
const fests=new Set(c.returning_festivals.festivals.map(x=>x.id));
for(const x of h.list){tt(['solar','lunar','launch_date'].includes(x.calendar)&&x.days_before>=1&&x.days_after>=1&&x.days_before+x.days_after+1<=7,'window '+x.id);if(x.festival_link)tt(fests.has(x.festival_link),'festival link '+x.id);if(x.calendar==='lunar')tt(h.lunar_table[x.anchor]&&Object.keys(h.lunar_table[x.anchor]).length>=2,'lunar table '+x.id);}
// No overlapping solar/lunar windows in table years; holiday sits inside its linked festival cycle in the example year.
const ep=Date.parse(c.year_schedule.example_epoch_utc+'T00:00:00Z'),cycOf=t=>Math.floor((t-ep)/(28*DAY));
const win=(x,y)=>{let a;if(x.calendar==='solar')a=Date.parse(y+'-'+x.anchor+'T00:00:00Z');else if(x.calendar==='lunar'){const v=h.lunar_table[x.anchor][y];if(!v)return null;a=Date.parse(v+'T00:00:00Z');}else return null;return [a-(x.days_before+1)*DAY,a+(x.days_after+2)*DAY];};
for(const y of ['2027','2028']){const ws=h.list.map(x=>[x.id,win(x,y)]).filter(([,w])=>w).sort((a,b)=>a[1][0]-b[1][0]);for(let i=1;i<ws.length;i++)tt(ws[i][1][0]>=ws[i-1][1][1],'no overlap '+y+' '+ws[i-1][0]+'/'+ws[i][0]);}
for(const x of h.list.filter(x=>x.festival_link)){const w=win(x,'2027'),anchor=w[0]+(x.days_before+1)*DAY,ci=cycOf(anchor),f=c.year_schedule.cycles[ci];tt(f&&f.festival_id===x.festival_link,'2027 '+x.id+' inside '+x.festival_link);}
const all=c.classification.flatMap(x=>x.items);tt(new Set(all).size===all.length,'no item in two classes');
for(const id of [...c.templates.map(t=>t.id),...fests,...h.list.map(x=>x.id),'WELCOME_BACK_V1'])tt(all.includes(id),'classified '+id);
const cat=j('event_catalog.json').data.map(x=>x.id);for(const id of cat)tt(all.includes(id),'catalog event classified '+id);
console.log(JSON.stringify({holiday_checks:k}));}
// Detail doc covers every classified event
{const doc=readFileSync(new URL('../../Docs/GDD-2.0/04-Business-LiveOps/LIVEOPS-EVENTS-DETAIL.md',import.meta.url),'utf8');let k=0;
for(const id of c.classification.flatMap(x=>x.items).filter(x=>/^[A-Z_0-9]+$/.test(x))){assert.ok(doc.includes(id),'detail doc missing '+id);k++;}
for(const f of c.returning_festivals.festivals){assert.ok(doc.includes(f.name_vi),'festival name '+f.id);k++;}
console.log(JSON.stringify({detail_doc_checks:k}));}
