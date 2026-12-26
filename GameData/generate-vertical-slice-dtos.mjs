// One-way deterministic projection; no runtime activation. Node 20+.
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {resolve,dirname} from 'node:path';
import assert from 'node:assert/strict';
function project(plan,v4){
 const endpoints=JSON.parse(JSON.stringify(plan.p0));
 Object.assign(endpoints,JSON.parse(JSON.stringify(plan.tutorial)));
 for(const key of [...plan.p1_core,...plan.p1_companion_existing,...plan.p1_companion_proposals]){
  const e=JSON.parse(JSON.stringify(v4.endpoints[key]??v4.proposed_actions[key]));
  function normalize(s){
   if(s&&typeof s==="object"){
    if(s.pattern==="^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")s.pattern="^(?!00000000-0000-0000-0000-000000000000$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$";
    if(Array.isArray(s.enum)&&s.enum.includes("INVALID_REQUEST"))s.enum=s.enum.filter(v=>v!=="INVALID_REQUEST");
    for(const x of Object.values(s))normalize(x);
   }
  }
  normalize(e);e.error_codes=e.error_codes.filter(x=>x!=="INVALID_REQUEST");
  if(key==="battle.resolve")e.request.properties.payload.properties.stage_id={enum:["PVE_001","PVE_002","PVE_003","PVE_004"]};
  endpoints[key]=e;
 }
 return {id:plan.id,status:plan.status,production_allowed:false,scope:{core:[...Object.keys(plan.p0),...Object.keys(plan.tutorial),...plan.p1_core],companion:[...plan.p1_companion_existing,...plan.p1_companion_proposals]},endpoints};
}
function generate(spec){
 const names=s=>s.split(/[^a-zA-Z0-9]+/).filter(Boolean).map(p=>p[0].toUpperCase()+p.slice(1)).join("");
 const ts=[],cs=[],types=new Set();
 function type(s,name){
  if(s.oneOf){
   const variants=s.oneOf.map((v,i)=>type(v,name+names(String(v.properties?.status?.enum?.[0]??v.properties?.state?.enum?.[0]??("Variant"+(i+1))))));
   ts.push("export type "+name+" = "+variants.map(x=>x.ts).join(" | ")+";");
   return {ts:name,cs:"JsonElement"};
  }
  if(s.anyOf){
   const nonNull=s.anyOf.filter(x=>x.type!=="null");
   if(nonNull.length!==1||s.anyOf.length!==2)throw Error("unsupported anyOf "+name);
   const t=type(nonNull[0],name);return {ts:t.ts+" | null",cs:t.cs+"?"};
  }
  if(s.enum){
   if(s.enum.length===0)throw Error("empty enum");
   const k=typeof s.enum[0];if(!s.enum.every(x=>typeof x===k))throw Error("mixed enum");
   return {ts:s.enum.map(x=>JSON.stringify(x)).join(" | "),cs:k==="number"?"long":k==="boolean"?"bool":"string"};
  }
  if(s.type==="object"){
   if(types.has(name))throw Error("duplicate type "+name);types.add(name);
   const fields=Object.entries(s.properties).map(([k,v])=>({k,t:type(v,name+names(k)),required:s.required.includes(k)}));
   ts.push("export interface "+name+" {\n"+fields.map(f=>"  "+JSON.stringify(f.k)+(f.required?"":"?")+": "+f.t.ts+";").join("\n")+"\n}");
   cs.push("public sealed class "+name+"\n{\n"+fields.map(f=>{
    const t=f.t.cs+(!f.required&&!f.t.cs.endsWith("?")?"?":"");
    return "    [JsonPropertyName("+JSON.stringify(f.k)+")]\n    public "+t+" "+names(f.k)+" { get; set; }"+(t==="string"||(!["long","bool","JsonElement"].includes(t)&&!t.endsWith("?"))?" = default!;":"");
   }).join("\n")+"\n}");
   return {ts:name,cs:name};
  }
  if(s.type==="array"){if(s.prefixItems)throw Error("tuple unsupported "+name);const t=type(s.items,name+"Item");return {ts:"Array<"+t.ts+">",cs:"List<"+t.cs+">"};}
  if(s.type==="integer")return {ts:"number",cs:"long"};
  if(s.type==="boolean")return {ts:"boolean",cs:"bool"};
  if(s.type==="string")return {ts:"string",cs:"string"};
  throw Error("unsupported schema "+name);
 }
 for(const [endpoint,e] of Object.entries(spec.endpoints)){
  const name=names(endpoint);type(e.request,name+"Request");type(e.response,name+"Response");
 }
 const header="// GENERATED from vertical-slice-wire-v1 + pinned V4. DO NOT EDIT.\n// Local integration DTO shape only; validate raw JSON, enums, ranges and semantics before use.\n";
 return {"wings-slice-dtos.ts":header+ts.join("\n\n")+"\n","WingsToLightSliceDtos.cs":header+"#nullable enable\nusing System.Collections.Generic;\nusing System.Text.Json;\nusing System.Text.Json.Serialization;\nnamespace WingsToLight.Contracts.SliceV1\n{\n"+cs.join("\n\n")+"\n}\n","schema.json":JSON.stringify(spec,null,2)+"\n"};
}
const root=dirname(fileURLToPath(import.meta.url));
export function loadSlice(){
 const plan=JSON.parse(readFileSync(resolve(root,'design/vertical-slice-wire-v1.json'),'utf8'));
 const bytes=readFileSync(resolve(root,'design/p1-wire-v4.schema.json'));
 const normalized=Buffer.from(bytes.toString('utf8').replace(/\r\n/g,'\n'),'utf8');
 const sha=createHash('sha1').update('blob '+normalized.length+'\0').update(normalized).digest('hex');
 assert.equal(sha,plan.source_wire_v4_blob,'V4 source drift: review slice before regenerating');
 return project(plan,JSON.parse(bytes));
}
export {generate};
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
 const dir=resolve(root,'contracts/vertical-slice-v1'),files=generate(loadSlice());
 if(process.argv[2]==='--write'){mkdirSync(dir,{recursive:true});for(const [name,content] of Object.entries(files))writeFileSync(resolve(dir,name),content);}
 else if(process.argv[2]==='--check'){for(const [name,content] of Object.entries(files))assert.equal(readFileSync(resolve(dir,name),'utf8'),content,'generated drift '+name);console.log('PASS 30 operation DTO projections (not cross-language compilation)');}
 else throw Error('Use --write or --check');
}
