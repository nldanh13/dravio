// P1 WIRE V3: offline design checks only. Never import as runtime schema or authorize a mutation.
import {readFileSync} from 'node:fs';
import {createHash} from 'node:crypto';
const defs={
  "building.collect_all": {},
  "dragon.feed_all": {
    "target_hunger": "satiety",
    "maximum_food": "qty"
  },
  "dragon.feed": {
    "dragon_id": "instance",
    "food_qty": "qty"
  },
  "egg.hatch_preview": {
    "egg_id": "instance"
  },
  "egg.hatch_start": {
    "egg_id": "instance",
    "slot_id": "opaque",
    "preview_id": "opaque"
  },
  "egg.hatch_claim": {
    "job_id": "instance"
  },
  "breed.preview": {
    "parent_a_id": "instance",
    "parent_b_id": "instance"
  },
  "breed.start": {
    "parent_a_id": "instance",
    "parent_b_id": "instance",
    "preview_id": "opaque"
  },
  "evolution.preview": {
    "dragon_id": "instance",
    "evolution_id": "catalog"
  },
  "evolution.start": {
    "dragon_id": "instance",
    "evolution_id": "catalog",
    "preview_id": "opaque"
  },
  "evolution.claim": {
    "job_id": "instance"
  },
  "building.create": {
    "def_id": "catalog",
    "x": "coordinate",
    "y": "coordinate",
    "rotation": "unresolved"
  },
  "building.upgrade": {
    "building_id": "instance",
    "target_level": "positive",
    "target_step": "unresolved"
  },
  "building.collect": {
    "building_id": "instance"
  },
  "building.cancel_job": {
    "job_id": "instance",
    "preview_id": "opaque"
  },
  "skill.learn": {
    "dragon_id": "instance",
    "skill_id": "catalog",
    "scroll_id": "unresolved"
  },
  "skill.equip": {
    "dragon_id": "instance",
    "skill_ids": "skills"
  },
  "skill.upgrade": {
    "dragon_id": "instance",
    "skill_id": "catalog",
    "target_level": "skillLevel"
  },
  "skill.upgrade_preview": {
    "dragon_id": "instance",
    "skill_id": "catalog",
    "target_level": "skillLevel"
  },
  "item.use": {
    "item_id": "catalog",
    "quantity": "qty",
    "target_id": "unresolved",
    "preview_id": "unresolved"
  },
  "battle.resolve": {
    "stage_id": "catalog",
    "lineup": "lineup",
    "tactics": "tactics"
  },
  "quest.claim": {
    "quest_id": "catalog",
    "period_id": "opaque"
  },
  "gear.equip": {
    "dragon_id": "instance",
    "gear_id": "instance",
    "slot": "gearSlot"
  },
  "gear.unequip": {
    "dragon_id": "instance",
    "slot": "gearSlot"
  },
  "gear.enhance_preview": {
    "gear_id": "instance",
    "target_level": "gearLevel"
  },
  "gear.enhance": {
    "gear_id": "instance",
    "target_level": "gearLevel",
    "preview_id": "opaque"
  },
  "gear.preset_apply": {
    "dragon_id": "instance",
    "preset_index": "unresolved",
    "gear_ids": "unresolved"
  },
  "account.link": {
    "provider": "provider",
    "proof": "unresolved"
  },
  "story.claim": {
    "story_quest_id": "catalog"
  },
  "mail.claim": {
    "entitlement_id": "opaque"
  },
  "mail.claim_all": {
    "entitlement_ids": "entitlements"
  },
  "craft.preview": {
    "recipe_id": "catalog",
    "quantity": "qty"
  },
  "craft.commit": {
    "recipe_id": "catalog",
    "quantity": "qty",
    "preview_id": "opaque"
  },
  "dragon.roster_move": {
    "dragon_id": "instance",
    "destination": "destination",
    "swap_dragon_id?": "instance"
  }
};
const blockers={
  "building.collect_all": [
    "zero/no-op revision and ineligible producer policy",
    "fractional carry and result cap"
  ],
  "dragon.feed_all": [
    "bulk XP/rounding and priority/partial allocation"
  ],
  "dragon.feed": [
    "fractional satiety, species modifiers and XP cap"
  ],
  "egg.hatch_preview": [
    "preview token lifetime and error mapping"
  ],
  "egg.hatch_start": [
    "slot encoding and cancel/recovery"
  ],
  "egg.hatch_claim": [
    "claim result schema and reservation recovery"
  ],
  "breed.preview": [
    "public odds allowlist and token lifetime"
  ],
  "breed.start": [
    "RNG timing and missing completion endpoint"
  ],
  "evolution.preview": [
    "content flag off; public fields"
  ],
  "evolution.start": [
    "content flag off; debit/freeze timing"
  ],
  "evolution.claim": [
    "content flag off; failure settlement"
  ],
  "building.create": [
    "rotation encoding"
  ],
  "building.upgrade": [
    "DIR09 disabled; target_step inactive representation"
  ],
  "building.collect": [
    "zero/no-op revision and fractional carry"
  ],
  "building.cancel_job": [
    "missing preview endpoint"
  ],
  "skill.learn": [
    "scroll stack/instance encoding"
  ],
  "skill.equip": [
    "missing template selector; active template semantics"
  ],
  "skill.upgrade": [
    "inventory book stack DTO"
  ],
  "skill.upgrade_preview": [
    "preview/result DTO"
  ],
  "item.use": [
    "discriminated target/effect and preview optionality"
  ],
  "battle.resolve": [
    "skill_order completeness/empty rule and replay DTO"
  ],
  "quest.claim": [
    "period ID format and expiry"
  ],
  "gear.equip": [
    "equipment instance/slot delta DTO"
  ],
  "gear.unequip": [
    "equipment instance/slot delta DTO"
  ],
  "gear.enhance_preview": [
    "pity response and preview TTL"
  ],
  "gear.enhance": [
    "pity/receipt result DTO"
  ],
  "gear.preset_apply": [
    "index base, nullable slots and array order"
  ],
  "account.link": [
    "provider proof protocol, conflict IDENTITY_IN_USE and reconciliation"
  ],
  "story.claim": [
    "story catalog eligibility and claim DTO"
  ],
  "mail.claim": [
    "expiration and overflow policy"
  ],
  "mail.claim_all": [
    "batch bounds and partial/atomic policy"
  ],
  "craft.preview": [
    "recipe execution/preview DTO"
  ],
  "craft.commit": [
    "instant versus job and quantity bounds"
  ],
  "dragon.roster_move": [
    "optional/null swap encoding and result DTO"
  ]
};
function check(condition,message){if(!condition)throw Error(message);}

function validateInventory(rows,defs,blockers){
 const remote=rows.filter(x=>x.feature==="P1"&&x.endpoint);
 check(remote.length===34,"P1 inventory count changed; review required");
 check(new Set(remote.map(x=>x.endpoint)).size===remote.length,"duplicate endpoint");
 check(Object.keys(defs).length===remote.length&&Object.keys(blockers).length===remote.length,"coverage");
 for(const x of remote){check(Object.hasOwn(defs,x.endpoint)&&blockers[x.endpoint]?.length,"missing "+x.endpoint);
 const expected=x.request_fields.filter(k=>k!=="expected_revision"&&k!=="config_version").sort();
 check(JSON.stringify(Object.keys(defs[x.endpoint]).sort())===JSON.stringify(expected),"field drift "+x.endpoint);
 check(x.request_id_required===(x.operation==="mutation"),"request_id rule "+x.endpoint);}
 return remote;
}

function isObject(x){return x!==null&&typeof x==="object"&&!Array.isArray(x)&&[Object.prototype,null].includes(Object.getPrototypeOf(x));}

function int(x,min,max=Number.MAX_SAFE_INTEGER){return Number.isSafeInteger(x)&&x>=min&&x<=max;}

function str(x){return typeof x==="string"&&x.length>0&&x.trim()===x&&!/[\u0000-\u001f\u007f]/u.test(x)&&!(/[\uD800-\uDFFF]/u.test(x));}

function exact(x,keys){return isObject(x)&&Object.keys(x).length===keys.length&&keys.every(k=>Object.hasOwn(x,k));}

function unique(arr){return new Set(arr).size===arr.length;}

function validType(t,v){
 switch(t){
 case "instance":case "catalog":case "opaque":return str(v);
 case "qty":case "positive":return int(v,1);
 case "satiety":return int(v,0,100);
 case "coordinate":return int(v,-32,31);
 case "skillLevel":return int(v,2,5);
 case "gearLevel":return int(v,1,10);
 case "gearSlot":return ["attack","defense","support"].includes(v);
 case "destination":return ["active","preserved"].includes(v);
 case "provider":return ["google","apple","email_otp"].includes(v);
 case "skills":return Array.isArray(v)&&v.length<=5&&v.every(str)&&unique(v);
 case "entitlements":return Array.isArray(v)&&v.length>0&&v.every(str)&&unique(v);
 case "lineup":return Array.isArray(v)&&v.length>=1&&v.length<=5&&v.every(x=>exact(x,["dragon_id","position"])&&str(x.dragon_id)&&int(x.position,0,4))&&unique(v.map(x=>x.dragon_id))&&unique(v.map(x=>x.position));
 case "tactics":return Array.isArray(v)&&v.length>=1&&v.length<=5&&v.every(x=>exact(x,["dragon_id","target_priority","skill_order"])&&str(x.dragon_id)&&["nearest","lowest_hp","strongest","protect_ally"].includes(x.target_priority)&&validType("skills",x.skill_order))&&unique(v.map(x=>x.dragon_id));
 default:return false;
 }
}

function validatePayload(endpoint,payload,defs){
 if(!Object.hasOwn(defs,endpoint)||!isObject(payload))return false;
 const fields=defs[endpoint],allowed=Object.keys(fields).map(k=>k.replace(/\?$/,""));
 if(Object.keys(payload).some(k=>!allowed.includes(k)))return false;
 for(const [key,type] of Object.entries(fields)){
 const opt=key.endsWith("?"),name=key.replace(/\?$/,"");
 if(!Object.hasOwn(payload,name)){if(opt)continue;return false;}
 if(!validType(type,payload[name]))return false;
 }
 if(endpoint==="battle.resolve"&&JSON.stringify(payload.lineup.map(x=>x.dragon_id).sort())!==JSON.stringify(payload.tactics.map(x=>x.dragon_id).sort()))return false;
 if(endpoint.startsWith("breed.")&&payload.parent_a_id===payload.parent_b_id)return false;
 if(endpoint==="dragon.roster_move"&&(payload.swap_dragon_id===payload.dragon_id||(payload.destination==="preserved"&&Object.hasOwn(payload,"swap_dragon_id"))))return false;
 return true;
}

function canonical(v){
 if(v===null||typeof v==="boolean"||typeof v==="string")return JSON.stringify(v);
 if(Number.isSafeInteger(v))return JSON.stringify(v);
 if(Array.isArray(v))return "["+v.map(canonical).join(",")+"]";
 if(isObject(v))return "{"+Object.keys(v).sort().map(k=>JSON.stringify(k)+":"+canonical(v[k])).join(",")+"}";
 throw Error("unsupported canonical value");
}

function hashInput(endpoint,envelope,defs,rows){
 const row=rows.find(x=>x.endpoint===endpoint&&x.feature==="P1");
 check(row?.operation==="mutation","not mutation");
 const required=["request_id","session_epoch","config_version","payload"];
 const revRequired=row.request_fields.includes("expected_revision");
 const keys=Object.keys(envelope);
 check(isObject(envelope)&&required.every(k=>Object.hasOwn(envelope,k))&&keys.every(k=>required.includes(k)||k==="expected_revision"),"envelope");
 check(typeof envelope.request_id==="string"&&/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/.test(envelope.request_id)&&envelope.request_id!=="00000000-0000-0000-0000-000000000000","request ID");
 check(int(envelope.session_epoch,1)&&int(envelope.config_version,1),"epoch/config");
 check(!revRequired||Object.hasOwn(envelope,"expected_revision"),"required revision");
 check(!Object.hasOwn(envelope,"expected_revision")||int(envelope.expected_revision,0),"revision");
 check(validatePayload(endpoint,envelope.payload,defs),"invalid or unresolved payload");
 const input={endpoint,config_version:envelope.config_version,payload:envelope.payload};
 if(Object.hasOwn(envelope,"expected_revision"))input.expected_revision=envelope.expected_revision;
 return canonical(input);
}

function selfTest(defs,blockers,rows){
 const remote=validateInventory(rows,defs,blockers);
 let n=0;
 function t(ok,label){check(ok,label);n++;}
 function rejects(fn,label){let caught=false;try{fn();}catch{caught=true;}t(caught,label);}
 const v=(e,p)=>validatePayload(e,p,defs);
 t(v("dragon.feed",{dragon_id:"d1",food_qty:1}),"feed valid");
 for(const q of [0,-1,1.5,"1",Number.MAX_SAFE_INTEGER+1,null])t(!v("dragon.feed",{dragon_id:"d1",food_qty:q}),"invalid quantity");
 t(!v("dragon.feed",{dragon_id:"d1",food_qty:1,owner_id:"b"}),"unknown owner");
 t(!v("dragon.feed",{dragon_id:"d1"}),"missing qty");
 t(v("dragon.feed_all",{target_hunger:75,maximum_food:3}),"bulk shape");
 t(!v("dragon.feed_all",{target_hunger:101,maximum_food:3}),"satiety bound");
 t(!v("building.create",{def_id:"BLD_001",x:0,y:0,rotation:0}),"unresolved rotation");
 t(!v("account.link",{provider:"google",proof:"secret"}),"proof not accepted");
 t(!v("breed.start",{parent_a_id:"a",parent_b_id:"a",preview_id:"p"}),"same parent");
 t(v("dragon.roster_move",{dragon_id:"a",destination:"active",swap_dragon_id:"b"}),"swap");
 t(!v("dragon.roster_move",{dragon_id:"a",destination:"active",swap_dragon_id:null}),"null swap");
 t(!v("dragon.roster_move",{dragon_id:"a",destination:"preserved",swap_dragon_id:"b"}),"reverse swap rejected by candidate");
 t(!v("skill.equip",{dragon_id:"a",skill_ids:["s","s"]}),"duplicate skills");
 t(!v("skill.upgrade",{dragon_id:"a",skill_id:"s",target_level:6}),"skill cap");
 t(!v("gear.enhance",{gear_id:"g",target_level:11,preview_id:"p"}),"gear cap");
 t(!v("mail.claim_all",{entitlement_ids:["m","m"]}),"duplicate mail");
 const battle={stage_id:"PVE_001",lineup:[{dragon_id:"d",position:0}],tactics:[{dragon_id:"d",target_priority:"nearest",skill_order:[]}]};
 t(v("battle.resolve",battle),"battle wire shape only");
 t(!v("battle.resolve",{...battle,lineup:[...battle.lineup,{dragon_id:"x",position:0}]}),"duplicate position");
 t(!v("battle.resolve",{...battle,tactics:[{...battle.tactics[0],dragon_id:"other"}]}),"tactics mismatch");
 t(!v("battle.resolve",{...battle,tactics:[{...battle.tactics[0],target_priority:"client_code"}]}),"unknown priority");
 t(!v("battle.resolve",{...battle,seed:1}),"client seed");
 t(!v("battle.resolve",{...battle,config_version:1}),"config only envelope");
 const env={request_id:"12345678-1234-4234-8234-123456789abc",session_epoch:1,config_version:2,expected_revision:5,payload:{target_hunger:75,maximum_food:10}};
 const h=(e)=>hashInput("dragon.feed_all",e,defs,rows);
 const expected='{"config_version":2,"endpoint":"dragon.feed_all","expected_revision":5,"payload":{"maximum_food":10,"target_hunger":75}}';
 t(h(env)===expected,"golden canonical bytes");
 t(h({...env,payload:{maximum_food:10,target_hunger:75},session_epoch:2})===expected,"reorder/session retry stable");
 t(h({...env,expected_revision:6})!==expected,"revision changes hash input");
 t(h({...env,config_version:3})!==expected,"config changes hash input");
 t(h({...env,payload:{...env.payload,maximum_food:11}})!==expected,"payload changes hash input");
 const {expected_revision,...without}=env;rejects(()=>h(without),"required revision");
 rejects(()=>h({...env,payload:{...env.payload,expected_revision:5}}),"duplicated revision");
 rejects(()=>h({...env,request_id:"bad"}),"invalid UUID");
 rejects(()=>h({...env,config_version:1.1}),"invalid config");
 t(canonical(["b","a"])!==canonical(["a","b"]),"array order preserved");
 t(remote.length===34,"coverage");
 return {checks:n,endpoints:remote.length,unresolvedWireFields:Object.values(defs).flatMap(x=>Object.values(x)).filter(x=>x==="unresolved").length,allRuntimeBlocked:true};
}
const rows=JSON.parse(readFileSync(new URL('./screen_actions.json',import.meta.url),'utf8')).data;
const result=selfTest(defs,blockers,rows);
const golden='{"config_version":2,"endpoint":"dragon.feed_all","expected_revision":5,"payload":{"maximum_food":10,"target_hunger":75}}';
console.log(JSON.stringify({...result,canonical_sha256:createHash('sha256').update(golden,'utf8').digest('hex'),status:'draft_offline_checks_only'},null,2));
