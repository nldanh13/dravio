// Design-only subset checker. Not a general JSON Schema validator or runtime admission.
import {readFileSync} from 'node:fs';
function canon(v){if(Array.isArray(v))return "["+v.map(canon).join(",")+"]";if(v&&typeof v==="object")return "{"+Object.keys(v).sort().map(k=>JSON.stringify(k)+":"+canon(v[k])).join(",")+"}";return JSON.stringify(v);}

function valid(s,v){
 if(s===false)return false;if(s===true)return true;
 if(s.oneOf)return s.oneOf.filter(x=>valid(x,v)).length===1;
 if(s.anyOf)return s.anyOf.some(x=>valid(x,v));
 if(s.enum)return s.enum.some(x=>canon(x)===canon(v));
 if(s.type==="null")return v===null;if(s.type==="boolean")return typeof v==="boolean";
 if(s.type==="integer")return Number.isSafeInteger(v)&&v>=(s.minimum??Number.MIN_SAFE_INTEGER)&&v<=(s.maximum??Number.MAX_SAFE_INTEGER);
 if(s.type==="string")return typeof v==="string"&&[...v].length>=(s.minLength??0)&&[...v].length<=(s.maxLength??Infinity)&&(!s.pattern||new RegExp(s.pattern).test(v))&&(!s.format||(s.format==="date-time"&&/^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d+)?Z$/.test(v)&&Number.isFinite(Date.parse(v))));
 if(s.type==="array"){if(!Array.isArray(v)||v.length<(s.minItems??0)||v.length>(s.maxItems??Infinity))return false;if(s.uniqueItems&&new Set(v.map(canon)).size!==v.length)return false;return v.every((x,i)=>valid(s.prefixItems?.[i]??s.items??true,x));}
 if(s.type==="object"){if(!v||typeof v!=="object"||Array.isArray(v))return false;if(!s.required.every(k=>Object.hasOwn(v,k)))return false;return Object.entries(v).every(([k,x])=>Object.hasOwn(s.properties,k)?valid(s.properties[k],x):s.additionalProperties!==false);}
 throw Error("unhandled schema");
}

function sample(s){
 if(s.oneOf)return sample(s.oneOf[0]);if(s.anyOf)return sample(s.anyOf[0]);if(s.enum)return s.enum[0];
 if(s.type==="null")return null;if(s.type==="boolean")return true;if(s.type==="integer")return s.minimum??0;
 if(s.type==="string")return s.format==="date-time"?"2026-12-07T00:00:00Z":s.pattern?"12345678-1234-4234-8234-123456789abc":"fixture";
 if(s.type==="array")return Array.from({length:s.minItems??0},(_,i)=>sample(s.prefixItems?.[i]??s.items));
 if(s.type==="object")return Object.fromEntries(s.required.map(k=>[k,sample(s.properties[k])]));
 throw Error("unhandled fixture schema");
}

function semantic(e,p,data){
 if(e==="skill.learn")return data.items.some(x=>x.id===p.scroll_id&&x.stackable&&x.feature==="P1"&&x.learn_skill_id===p.skill_id);
 if(e==="gear.preset_apply"){const g=p.gear_ids.filter(x=>x!==null);return new Set(g).size===g.length;}
 if(e==="battle.resolve"){const ids=p.lineup.map(x=>x.dragon_id),pos=p.lineup.map(x=>x.position),t=p.tactics.map(x=>x.dragon_id);return new Set(ids).size===ids.length&&new Set(pos).size===pos.length&&canon([...ids].sort())===canon([...t].sort());}
 if(e.startsWith("breed."))return p.parent_a_id!==p.parent_b_id;
 if(e==="dragon.roster_move")return !Object.hasOwn(p,"swap_dragon_id")||(p.destination==="active"&&p.dragon_id!==p.swap_dragon_id);
 if(e==="item.use"){const d=data.item_details.find(x=>x.id===p.item_id);return d?.feature==="P1"&&["job.speedup","dragon.growth_speedup","evolution.extend","evolution.reset"].includes(d.use_action)&&(!["evolution.extend","evolution.reset","dragon.growth_speedup"].includes(d.use_action)||p.quantity===1);}
 if(e.startsWith("craft."))return data.recipes.some(x=>x.id===p.recipe_id&&x.feature==="P1"&&x.seconds===0&&p.quantity<=x.batch_max);
 return true;
}

function run(spec,data){
 let checks=0;function t(ok,name){if(!ok)throw Error(name);checks++;}
 const rows=data.screen_actions.filter(x=>x.feature==="P1"&&x.endpoint), endpoints=spec.endpoints;
 t(rows.length===34&&Object.keys(endpoints).length===34,"coverage");
 t(!spec.production_allowed&&spec.status==="design_candidate_not_runtime","lock");
 t(data.building_levels_release.every(x=>x.steps===1),"one step baseline");
 const existing=new Set(data.error_catalog.map(x=>x.id));
 for(const x of rows){
 const e=x.endpoint,d=endpoints[e];t(d.ui_action_id===x.id&&d.operation===x.operation,"action "+e);
 const fields=x.request_fields.filter(k=>!["expected_revision","config_version"].includes(k)).map(k=>k.replace(/\?$/,"")).sort();
 t(canon(Object.keys(d.request.properties.payload.properties).sort())===canon(fields),"fields "+e);
 t(d.request.required.includes("request_id")===x.request_id_required,"request id "+e);
 t(d.request.required.includes("expected_revision")===x.request_fields.includes("expected_revision"),"revision "+e);
 t(d.error_codes.every(c=>existing.has(c)||spec.known_new_error_candidates.includes(c)),"error "+e);
 const req=sample(d.request);
 t(valid(d.request,req),"positive request "+e);
 t(!valid(d.request,{...req,owner_id:"foreign"}),"foreign owner "+e);
 t(!valid(d.request,{...req,payload:{...req.payload,extra_field:true}}),"extra payload "+e);
 t(!valid(d.request,{...req,session_epoch:0}),"epoch "+e);
 for(const branch of d.response.oneOf){const response=sample(branch);t(valid(d.response,response),"response "+e+" "+response.status);t(!valid(d.response,{...response,seed:"secret"}),"no seed "+e);}
 }
 const p=(e,v)=>valid(endpoints[e].request.properties.payload,v)&&semantic(e,v,data);
 t(p("building.create",{def_id:"BLD_003",x:0,y:0,rotation:90}),"rotation");
 t(!p("building.create",{def_id:"BLD_003",x:0,y:0,rotation:45}),"bad rotation");
 t(p("building.upgrade",{building_id:"b",target_level:2,target_step:1}),"step");
 t(!p("building.upgrade",{building_id:"b",target_level:2,target_step:2}),"DIR09 off");
 const scrolls=data.items.filter(x=>x.feature==="P1"&&x.kind==="skill_scroll"&&x.stackable);
 t(canon(endpoints["skill.learn"].request.properties.payload.properties.scroll_id.enum)===canon(scrolls.map(x=>x.id)),"scroll inventory");
 t(p("skill.learn",{dragon_id:"d",scroll_id:scrolls[0].id,skill_id:scrolls[0].learn_skill_id}),"matching scroll");
 t(!p("skill.learn",{dragon_id:"d",scroll_id:scrolls[0].id,skill_id:"wrong"}),"wrong scroll");
 t(p("item.use",{item_id:"ITM_087",target_id:"d",quantity:1,preview_id:"p"}),"catalyst");
 t(!p("item.use",{item_id:"ITM_087",target_id:"d",quantity:2,preview_id:"p"}),"catalyst batch");
 t(!p("item.use",{item_id:"ITM_001",target_id:"d",quantity:1,preview_id:"p"}),"book routed");
 t(!p("item.use",{item_id:"ITM_002",target_id:"j",quantity:1}),"preview mandatory");
 t(p("gear.preset_apply",{dragon_id:"d",preset_index:0,gear_ids:["g",null,null]}),"preset");
 t(!p("gear.preset_apply",{dragon_id:"d",preset_index:3,gear_ids:["g",null,null]}),"preset index");
 t(!p("gear.preset_apply",{dragon_id:"d",preset_index:0,gear_ids:["g","g",null]}),"duplicate gear");
 t(!p("gear.preset_apply",{dragon_id:"d",preset_index:0,gear_ids:["g"]}),"three slots");
 t(p("account.link",{provider:"google",proof:"verified-handle"}),"proof reference shape only");
 t(!p("account.link",{provider:"google",proof:{token:"raw"}}),"raw proof object");
 t(p("craft.commit",{recipe_id:"REC_002",quantity:10,preview_id:"p"}),"craft cap");
 t(!p("craft.commit",{recipe_id:"REC_002",quantity:11,preview_id:"p"}),"craft cap reject");
 t(!p("craft.commit",{recipe_id:"REC_022",quantity:1,preview_id:"p"}),"P2 recipe");
 t(canon(endpoints["craft.commit"].request.properties.payload.properties.recipe_id.enum)===canon(data.recipes.filter(x=>x.feature==="P1").map(x=>x.id)),"recipe drift");
 const b={stage_id:"PVE_001",lineup:[{dragon_id:"a",position:0}],tactics:[{dragon_id:"a",target_priority:"nearest",skill_order:[]}]};
 t(p("battle.resolve",b),"battle");t(!p("battle.resolve",{...b,tactics:[{...b.tactics[0],dragon_id:"b"}]}),"tactics match");
 t(!p("battle.resolve",{...b,lineup:[...b.lineup,{dragon_id:"b",position:0}]}),"positions unique");
 t(!p("dragon.roster_move",{dragon_id:"a",destination:"active",swap_dragon_id:"a"}),"same dragon swap");
 t(!p("mail.claim_all",{entitlement_ids:["a","a"]}),"duplicate mail");
 // Proposed actions are deliberately separate from the pinned inventory.
 const candidates=spec.proposed_actions;
 t(canon(Object.keys(candidates).sort())===canon(["building.cancel_preview","item.use_preview","skill.template_apply","skill.template_save"]),"candidate coverage");
 for(const [e,d] of Object.entries(candidates)){
  t(!rows.some(x=>x.endpoint===e)&&!Object.hasOwn(endpoints,e),"candidate not activated "+e);
  t(d.status==="proposed_not_in_pinned_screen_actions","candidate marker "+e);
  t(d.error_codes.every(c=>existing.has(c)||spec.known_new_error_candidates.includes(c)),"candidate errors "+e);
  const req=sample(d.request);
  t(valid(d.request,req),"candidate request "+e);
  t(!valid(d.request,{...req,payload:{...req.payload,owner_id:"other"}}),"candidate owner "+e);
  t(d.request.required.includes("request_id")===(d.operation==="mutation"),"candidate request id "+e);
  t(d.request.required.includes("expected_revision")===(d.operation==="mutation"),"candidate revision "+e);
  for(const b of d.response.oneOf){
   const response=sample(b);t(valid(d.response,response),"candidate response "+e);
   t(!valid(d.response,{...response,seed:"secret"}),"candidate no seed "+e);
  }
 }
 const c=(e,p)=>valid(candidates[e].request.properties.payload,p);
 t(c("skill.template_save",{dragon_id:"d",template:"work",skill_ids:["s"]}),"save work");
 t(!c("skill.template_save",{dragon_id:"d",template:"unknown",skill_ids:[]}),"invalid template");
 t(!c("skill.template_save",{dragon_id:"d",template:"combat",skill_ids:["s","s"]}),"duplicate template skills");
 t(!c("skill.template_apply",{dragon_id:"d",template:"work",skill_ids:["s"]}),"apply stored list only");
 t(c("building.cancel_preview",{job_id:"j"}),"cancel preview");
 t(!c("building.cancel_preview",{job_id:"j",refund:100}),"refund server only");
 t(c("item.use_preview",{item_id:"ITM_087",quantity:1,target_id:"d"}),"item preview");
 t(!c("item.use_preview",{item_id:"ITM_001",quantity:1,target_id:"d"}),"book routed");
 return {checks,endpoints:rows.length,request_response_pairs:rows.length,proposed_actions:Object.keys(candidates).length,scrolls:scrolls.length,production_allowed:false,status:"design_schema_checks_only"};
}
const spec=JSON.parse(readFileSync(new URL('../design/p1-wire-v4.schema.json',import.meta.url),'utf8'));
const names=["screen_actions","items","item_details","recipes","building_levels_release","error_catalog"];
const data=Object.fromEntries(names.map(n=>[n,JSON.parse(readFileSync(new URL('./'+n+'.json',import.meta.url),'utf8')).data]));
console.log(JSON.stringify(run(spec,data),null,2));
