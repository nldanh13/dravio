import {readFileSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..'),g='GameData/GCD-1.0/',d='Docs/GDD-2.0/';
const read=p=>readFileSync(resolve(root,p),'utf8'),data=k=>JSON.parse(read(g+k+'.json')).data,ok=(x,m)=>{if(!x)throw Error(m);};
const p=data('progression_rules').dragon_roster_policy,e=data('egg_storage_rules'),b=data('biology_rules').preserved_roster,m=JSON.parse(read('GameData/implementation-profile.json')),hq=data('hq_levels_release');
ok(p.id==='ROSTER_V1'&&p.feature==='P1'&&!p.runtime_deployed&&p.active_cap_source.includes('hq_levels.dragon_cap')&&p.legacy_dragon_cap_means==='active_roster_only_not_ownership','policy');
ok(p.ownership_cap_by_hq.length===25&&hq.length===25&&p.ownership_cap_by_hq.every((r,i)=>r.hq===i+1&&r.owned_cap>=hq[i].dragon_cap&&(i===0||r.owned_cap>=p.ownership_cap_by_hq[i-1].owned_cap)),'cap schedule');
const marks=[[1,4,12],[3,6,24],[5,10,50],[8,13,80],[10,16,120],[13,20,180],[15,23,250],[18,28,400],[20,31,550],[23,35,750],[25,40,1000]];
ok(marks.every(([i,a,o])=>hq[i-1].dragon_cap===a&&p.ownership_cap_by_hq[i-1].owned_cap===o),'milestones');
ok(!p.paid_capacity&&p.stored_counts_owned&&!p.stored_counts_active&&p.stored_scene_instances===0&&!p.stored_passive_production&&!p.stored_progression&&p.stored_food_cost===0&&p.minimum_active===1&&p.representative_must_be_active,'preservation');
ok(p.pagination.max_page_size===50&&p.swap_cooldown_seconds===300&&p.honor_existing_reservation_on_cap_decrease&&p.grandfather_over_cap_no_forced_release,'capacity guard');
ok(!e.no_hatch_when_dragon_cap_full&&e.no_hatch_when_owned_cap_full&&e.reserve_owned_slot_on_hatch_start&&e.hatch_claim_honors_reserved_slot&&!e.active_cap_full_blocks_hatch&&e.hatch_destination===p.hatch_destination&&e.egg_never_expires,'hatch');
ok(b.freeze.join(',')==='age,hunger,energy,health'&&['auto_feed','manual_feed','growth_catalyst','rest_recovery','work','breeding','evolution','combat','experience','reset_cooldown'].every(k=>b[k]===false)&&b.absolute_job_and_breed_cooldowns_continue,'no idle exploit');
ok(m.dragon_roster_policy.contract===p.id&&!m.dragon_roster_policy.runtime_deployed&&!m.production_ready&&!m.dragon_roster_policy.paid_capacity,'manifest');
const a=data('screen_actions'),err=new Set(data('error_catalog').map(x=>x.id)),s=data('ui_screens').find(x=>x.id==='dragon_profile'),move=a.find(x=>x.id==='UI_dragon_profile_roster_move');
ok(s.action_spec_ids.includes(move.id)&&move.error_codes.every(x=>err.has(x))&&move.request_id_required&&move.server_preconditions.includes('no_job_or_battle_reservation'),'move binding');
ok(a.find(x=>x.id==='UI_hatch_start').server_preconditions.includes('owned_count_plus_pending_reservations_below_owned_cap')&&!a.find(x=>x.id==='UI_hatch_claim').error_codes.includes('DRAGON_CAP_FULL'),'no claim cap deadlock');
for(const f of ['01-Gameplay/D05-Dragons.md','01-Gameplay/D07-Genetics-Detail.md','03-Tech/D23-Server.md','01-Gameplay/D24-Balance.md','06-UX-UI/screens/S36-hatch.md'])ok(read(d+f).includes('ROSTER_V1'),'missing doc '+f);
/* Abstract model only; no production DB or real concurrency. */
class Roster{
 constructor(active,owned,ac,oc){this.a=active;this.o=owned;this.ac=ac;this.oc=oc;this.res=new Set();this.done=new Map();}
 start(id){if(this.res.has(id)||this.done.has(id))return 'existing';if(this.o+this.res.size>=this.oc)return 'full';this.res.add(id);return 'reserved';}
 claim(id){if(this.done.has(id))return this.done.get(id);if(!this.res.has(id))return 'invalid';this.res.delete(id);this.o++;const dest=this.a<this.ac?'active':'preserved';if(dest==='active')this.a++;this.done.set(id,dest);return dest;}
 swap({busy=false,representative=false,cooldown=false}={}){if(busy||representative||cooldown||this.o<=this.a)return 'blocked';return 'swapped';}
}
const x=new Roster(40,999,40,1000);ok(x.start('a')==='reserved'&&x.start('b')==='full'&&x.start('a')==='existing','concurrent admission model');
ok(x.claim('a')==='preserved'&&x.claim('a')==='preserved'&&x.o===1000&&x.a===40,'full active hatch');
ok(x.swap()==='swapped'&&x.a===40&&x.o===1000&&x.swap({busy:true})==='blocked'&&x.swap({representative:true})==='blocked'&&x.swap({cooldown:true})==='blocked','swap model');
const y=new Roster(4,11,4,12);ok(y.start('a')==='reserved','reservation');y.oc=10;ok(y.claim('a')==='preserved'&&y.o===12&&y.start('b')==='full','grandfather');const z=new Roster(3,10,4,12);z.start('a');ok(z.claim('a')==='active'&&z.a===4,'free active');
console.log('PASS ROSTER_V1 static contract + abstract admission model; actual DB/device/economy tests NOT RUN');
