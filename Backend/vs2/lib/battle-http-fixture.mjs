// Only the explicit disposable --battle-e2e runner imports this adapter.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { decodeSliceRequest,decodeSliceResponse } from '../../vs1/lib/slice-contract.mjs';
import { literal } from '../../vs1/tests/local-http-fixture.mjs';
const checksum=createHash('sha256').update(readFileSync(new URL('../../../GameData/implementation-profile.json',import.meta.url))).digest('hex');
const uuid=/^(?!00000000-0000-0000-0000-000000000000$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
// Only schema-validated values from decodeSliceRequest reach this serializer.
// Keep the pinned synchronous mutation-wire.mjs byte-for-byte unchanged.
function canonical(v){
 if(v===null||typeof v!=='object')return JSON.stringify(v);
 if(Array.isArray(v))return '['+v.map(canonical).join(',')+']';
 return '{'+Object.keys(v).sort().map(k=>JSON.stringify(k)+':'+canonical(v[k])).join(',')+'}';
}
export function battleFixtureIdentity(raw){
 const envelope=decodeSliceRequest('battle.resolve',raw);
 const input={endpoint:'battle.resolve',config_version:envelope.config_version,payload:envelope.payload};
 if(Object.hasOwn(envelope,'expected_revision'))input.expected_revision=envelope.expected_revision;
 return {envelope,payloadHash:createHash('sha256').update(canonical(input),'utf8').digest('hex')};
}
export function battleFixturePlan(identity,endpoint,raw){
 if(endpoint!=='battle.resolve')throw new TypeError('Fixture route');
 const {envelope:e,payloadHash}=battleFixtureIdentity(raw);
 const p=e.payload,ids=p.lineup.map(x=>x.dragon_id),tactics=p.tactics.map(x=>x.dragon_id);
 if(ids.some(id=>!uuid.test(id))||new Set(ids).size!==ids.length||
  new Set(p.lineup.map(x=>x.position)).size!==ids.length||tactics.length!==ids.length||
  new Set(tactics).size!==ids.length||tactics.some(id=>!ids.includes(id)))
  throw new TypeError('Fixture lineup/tactics');
 return {statement:'select game.local_battle_http_fixture('+[
  literal(identity.uid),literal(identity.sessionId),e.session_epoch,literal(e.request_id),literal(payloadHash),e.config_version,
  e.expected_revision??'null','array['+ids.map(id=>literal(id)+'::uuid').join(',')+']',
  literal(JSON.stringify(p))+'::jsonb',literal(checksum)].join(',')+')',
  validate:body=>{
   const candidate=JSON.parse(body.toString('utf8'));
   if(candidate.status==='blocked')throw Object.assign(new Error('Fixture blocked'),{httpStatus:503,publicCode:'FIXTURE_BLOCKED'});
   const result=decodeSliceResponse(endpoint,body);
   if(result.request_id!==e.request_id||result.status==='committed')throw Error('Fixture receipt invariant');
   return result;
  }};
}
