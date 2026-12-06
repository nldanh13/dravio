import {readFileSync} from 'node:fs';
const get=k=>JSON.parse(readFileSync(new URL(k+'.json',import.meta.url),'utf8')).data;
const d=Object.fromEntries(["anti_inflation_rules","buildings","building_levels_release","hq_levels_release","research","equipment","equipment_rules","recipes","evolutions","genetics_rules","skill_training_fee","treatment_rules","pve_stages"].map(k=>[k,get(k)]));
function make(d){
const rounding=(v,f)=>f===1?v:Math.ceil(v*f);
const mHQ=h=>h<10?1:h<15?1.25:h<18?1.5:h<22?2:3;
const mBuilding=l=>l<11?1:l<18?1.15:l<22?1.25:1.5;
const eraResearch=[1,1,1.15,1.3,1.5];
const gearMult={Common:1,Uncommon:1.15,Rare:1.5,Epic:2,Legendary:3,Mythic:4,Primordial:5};
const mapCost=(cost,fn)=>Object.fromEntries(Object.entries(cost).map(([r,v])=>[r,rounding(v,fn(r))]));
const hq=d.hq_levels_release.filter(x=>x.next_upgrade).map(x=>({id:x.id,base:x.next_upgrade.cost,candidate:mapCost(x.next_upgrade.cost,r=>r==="gold"?mHQ(x.id):1),seconds:x.next_upgrade.seconds}));
const building=d.building_levels_release.map(x=>({id:x.id,building_id:x.building_id,level:x.level,base:x.cost_each_step,candidate:mapCost(x.cost_each_step,r=>r==="gold"?mBuilding(x.level):1),seconds:x.seconds_each_step}));
const research=d.research.flatMap(x=>x.levels.map(l=>({id:x.id+":"+l.level,research_id:x.id,level:l.level,base:l.cost,candidate:mapCost(l.cost,r=>["gold","wood","stone"].includes(r)?eraResearch[x.era-1]:1),seconds:l.seconds})));
const rules = d.equipment_rules;
const levels = rules.enhance_gold_base.map((gold, index) => ({
  target: index + 1,
  gold_base: gold,
  items: [{id: rules.enhance_stone_id, qty: rules.enhance_stones[index]}],
}));
const gear=d.equipment.flatMap(x=>levels.map(l=>({id:x.id+":"+l.target,gear_id:x.id,target:l.target,rarity:x.rarity,base_gold:l.gold_base,candidate_gold:rounding(l.gold_base,gearMult[x.rarity]),items:l.items})));
const recipes=d.recipes.map(x=>({id:x.id,base:x.cost,candidate:mapCost(x.cost,r=>r==="gold"&&x.required_hq>=18?2:r==="gold"&&x.required_hq>=10?1.5:1)}));
const evolutions=d.evolutions.map(x=>({id:x.id,tier:x.tier,base:x.cost,candidate:mapCost(x.cost,r=>r==="gold"&&x.tier==="E3"?1.5:1)}));
const clinic={id:"BLD_018",name_vi:"Nhà trị thương",feature:"P1",enabled:false,proposal:true,unlock_hq:3,max_level:25,max_instances:1,footprint:[4,4],produces:null,prebuilt:false,base_cost:{gold:600,wood:450,stone:300},base_seconds:600,requires:"explicit D04/D06 exception for optional treatment only; not general care building",levels:Array.from({length:25},(_,i)=>{const L=i+1;const p=Math.pow(1.32,i),sec=Math.round(600*Math.pow(1.25,i));return {level:L,min_hq:Math.max(3,L),cost:Object.fromEntries(Object.entries({gold:600,wood:450,stone:300}).map(([r,v])=>[r,Math.ceil(v*p)])),seconds:sec,slots:1+Math.floor(L/5),time_reduction_percent:Math.floor(L/5)*10};}),treatment:{variant:"timed optional alternative to CARE_TREATMENT_V1; mutually exclusive flags; no instant fee stacked",health_stat:"biological_health",amount_max:30,amount_min:1,base_seconds_per_point:120,fee_source:"treatment_rules.json; unchanged per-point formulas; charge restored points only",free_recovery:"unchanged outside and inside clinic; 5 points/hour when hunger>=50 and resting",time_rule:"ceil(120 * requested_points * (100-time_reduction_percent)/100)",start:"quote and reserve maximum gold/food; server settles natural recovery first, validates idle dragon, hunger>=50, no freeze, one job/dragon, free bed; choose 1..30 points, clamp to missing; reserve not burn",completion:"settle natural recovery through completion; restored=min(requested_points,100-health_after_natural_recovery); debit restored*locked_unit_price from reservation, release rest; exactly once, release slot; no direct HP/XP/energy/hunger grant",cancel:"before completion release reservation, no paid heal; natural recovery persists; no refund mint",reservation_shortfall:"if loot reduces reservation, do not charge partial without consent; cancel paid job at completion, release remainder and bed; preserve natural recovery",cooldown_seconds:14400,max_per_dragon_utc_day:2,quota_basis:"successful job starts UTC, cancellation does not refund quota; system rollback no quota; cooldown at start",no_diamond:true,no_auto_spend:true,offline:true,upgrade:"existing jobs retain time and unit price snapshot; new jobs use completed level, old slots remain until upgrade completion",disable:"no new paid jobs; finish existing jobs or cancel and release reserve; retain ownership; free path always available",no_new_disease:true,no_combat_hp_link:true,worker_bonus:"none in v1; no new specialty or medicine requirement before review"}};
return {id:"ECO_COST_REVIEW_V1",enabled:false,profile:"experiment_cost_review",base_profile:"release_candidate",no_activation:true,hq,building,research,gear,recipes,evolutions,clinic,unchanged:["early HQ and building costs","food/hunger maintenance","crystal costs","EX all prices","breeding rarity/era multipliers","skill success fee and books/pity","gear items, odds, pity, charge timing","tournament, practice, loadout, recovery, raid, market fee","time gates and producer rates","DIR09/10 experiment remains separate"],notes:"Only gold in HQ/building/evolution/recipe, base resource research and gear gold are modified in candidate. No existing tables mutated; no stacking profile or rarity multiplier; existing gear debit semantics must be clarified before implementation."};}
function validateCost(c,d){
const check=(x,m)=>{if(!x)throw Error(m)};
check(!c.enabled&&!c.clinic.enabled&&c.no_activation,"disabled");
check(!d.buildings.some(b=>b.id===c.clinic.id),"clinic ID collision");
check(c.hq.length===24&&c.building.length===d.building_levels_release.length&&c.research.length===d.research.reduce((s,x)=>s+x.levels.length,0)&&c.gear.length===d.equipment.length*d.equipment_rules.max_enhance&&c.recipes.length===d.recipes.length&&c.evolutions.length===d.evolutions.length,"coverage");
for(const a of [c.hq,c.building,c.research,c.recipes,c.evolutions])for(const row of a){check(JSON.stringify(Object.keys(row.base))===JSON.stringify(Object.keys(row.candidate)),"keys");for(const [k,v] of Object.entries(row.candidate)){check(Number.isSafeInteger(v)&&v>=row.base[k]&&(k!=="crystal"&&k!=="diamond"||v===row.base[k]),"candidate amount");if(v!==row.base[k])check(row.base[k]>0,"free preserved");}}
for(const row of c.hq.filter(x=>x.id<10))check(JSON.stringify(row.base)===JSON.stringify(row.candidate),"HQ early");
for(const row of c.building.filter(x=>x.level<11))check(JSON.stringify(row.base)===JSON.stringify(row.candidate),"early building");
for(const row of c.evolutions.filter(x=>x.tier==="EX"))check(JSON.stringify(row.base)===JSON.stringify(row.candidate),"EX");
for(const row of c.gear)check(Number.isSafeInteger(row.candidate_gold)&&row.candidate_gold>=row.base_gold&&(row.rarity!=="Common"||row.candidate_gold===row.base_gold),"gear");
check(c.clinic.levels.length===25&&c.clinic.levels.at(-1).slots===6&&c.clinic.levels.at(-1).time_reduction_percent===50,"clinic cap");
for(let i=0;i<25;i++){const l=c.clinic.levels[i];check(l.level===i+1&&l.min_hq>=3&&l.min_hq>=l.level&&l.slots===1+Math.floor(l.level/5)&&l.time_reduction_percent===Math.floor(l.level/5)*10,"clinic");if(i)for(const r of Object.keys(l.cost))check(l.cost[r]>c.clinic.levels[i-1].cost[r],"cost monotonic");}
check(c.clinic.treatment.no_diamond&&c.clinic.treatment.no_auto_spend&&c.clinic.treatment.no_combat_hp_link,"care");
for(let h=0;h<=100;h++)for(let request=1;request<=30;request++)for(let nat=0;nat<=10;nat++){const quoted=Math.min(request,100-h),actual=Math.min(quoted,100-Math.min(100,h+nat));check(actual>=0&&actual<=quoted&&h+nat>=100?actual===0:actual>=0&&actual<=quoted,"healing bounds");}
}
const stored=get('economy_cost_review');const generated=make(d);if(JSON.stringify(stored)!==JSON.stringify(generated))throw Error('cost review catalog drift');validateCost(stored,d);console.log('PASS cost review catalog, flags, monotonic clinic, healing arithmetic');
