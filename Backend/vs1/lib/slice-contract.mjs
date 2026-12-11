// Local-review schema only, never a runtime feature permission or entitlement.
import { readFileSync } from 'node:fs';
import { isDeepStrictEqual } from 'node:util';
import { decodeRawMutation,mutationIdentity } from './mutation-wire.mjs';
import { fixtureSchemas } from './p1-fixture.mjs';
import { fixtureIdentity } from './fixture-identity.mjs';

const contract=JSON.parse(readFileSync(new URL('../../../GameData/contracts/vertical-slice-v1/schema.json',import.meta.url),'utf8'));
if(contract.id!=='VERTICAL_SLICE_WIRE_V1'||contract.status!=='integration_contract_for_local_review'||contract.production_allowed!==false)throw Error('Unexpected slice contract');
const supported=new Set(['type','properties','required','additionalProperties','enum','minLength','maxLength',
  'oneOf','anyOf','format','minimum','maximum','items','prefixItems','minItems','maxItems','uniqueItems','pattern']);
const types=new Set(['object','string','integer','array','null','boolean']);
function inspect(s){
  if(!s||typeof s!=='object'||Array.isArray(s)||Object.keys(s).some(k=>!supported.has(k)))throw Error('Unsupported slice schema keyword');
  if(s.type&&!types.has(s.type))throw Error('Unsupported slice type');
  if(s.format&&s.format!=='date-time')throw Error('Unsupported slice format');
  if(s.type==='object'&&s.additionalProperties!==false)throw Error('Open object schema is not permitted');
  for(const x of [...(s.oneOf||[]),...(s.anyOf||[]),...(s.prefixItems||[]),...Object.values(s.properties||{}),...(s.items?[s.items]:[])])inspect(x);
}
for(const endpoint of Object.values(contract.endpoints)){inspect(endpoint.request);inspect(endpoint.response);}
for(const endpoint of Object.values(fixtureSchemas)){inspect(endpoint.request);inspect(endpoint.response);}
const object=v=>v!==null&&typeof v==='object'&&!Array.isArray(v);
function dateTime(v){
  return /^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d{1,3})?Z$/.test(v)&&
    Number.isFinite(Date.parse(v))&&new Date(v).toISOString().slice(0,19)===v.slice(0,19);
}
function valid(s,v){
  if(s===false)return false;
  if(s.enum&&!s.enum.some(x=>isDeepStrictEqual(x,v)))return false;
  if(s.oneOf&&s.oneOf.filter(x=>valid(x,v)).length!==1)return false;
  if(s.anyOf&&!s.anyOf.some(x=>valid(x,v)))return false;
  switch(s.type){
    case 'object':
      return object(v)&&s.required.every(k=>Object.hasOwn(v,k))&&
        Object.keys(v).every(k=>Object.hasOwn(s.properties,k)&&valid(s.properties[k],v[k]));
    case 'array':
      return Array.isArray(v)&&v.length>=(s.minItems??0)&&v.length<=(s.maxItems??Infinity)&&
        v.every((x,i)=>valid(s.prefixItems?.[i]??s.items,x))&&(!s.uniqueItems||v.every((x,i)=>v.findIndex(y=>isDeepStrictEqual(x,y))===i));
    case 'string':
      return typeof v==='string'&&[...v].length>=(s.minLength??0)&&[...v].length<=(s.maxLength??Infinity)&&
        (!s.pattern||new RegExp(s.pattern,'u').test(v))&&(!s.format||dateTime(v));
    case 'integer':return Number.isSafeInteger(v)&&v>=(s.minimum??-Infinity)&&v<=(s.maximum??Infinity);
    case 'boolean':return typeof v==='boolean';
    case 'null':return v===null;
    case undefined:return true;
    default:return false;
  }
}
function shape(endpoint,kind,value){
  const schema=Object.hasOwn(contract.endpoints,endpoint)?contract.endpoints[endpoint]:
    Object.hasOwn(fixtureSchemas,endpoint)?fixtureSchemas[endpoint]:null;
  if(!schema||!valid(schema[kind],value))
    throw new TypeError('Slice '+kind+' does not match contract');
  return value;
}
// This only validates the local transport shape. It cannot authorize a feature,
// validate catalog ownership or prove semantic snapshot/delta consistency.
export function decodeSliceRequest(endpoint,raw){return shape(endpoint,'request',decodeRawMutation(raw));}
export function decodeSliceResponse(endpoint,raw){return shape(endpoint,'response',decodeRawMutation(raw));}
export function decodeSyncCommand(endpoint,raw){
  if(!Object.hasOwn(contract.endpoints,endpoint)&&Object.hasOwn(fixtureSchemas,endpoint)&&fixtureSchemas[endpoint].operation==='mutation'){
    return fixtureIdentity(endpoint,decodeSliceRequest(endpoint,raw));
  }
  const out=mutationIdentity(endpoint,raw);
  shape(endpoint,'request',out.envelope);
  return out;
}
