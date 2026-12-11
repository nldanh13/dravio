import { createHash } from 'node:crypto';

// Only called after strict raw decoding and endpoint-specific shape checks.
function canonical(v){
 if(v===null||typeof v!=='object')return JSON.stringify(v);
 if(Array.isArray(v))return '['+v.map(canonical).join(',')+']';
 return '{'+Object.keys(v).sort().map(k=>JSON.stringify(k)+':'+canonical(v[k])).join(',')+'}';
}
export function fixtureIdentity(endpoint,envelope){
 const input={endpoint,config_version:envelope.config_version,payload:envelope.payload};
 if(Object.hasOwn(envelope,'expected_revision'))input.expected_revision=envelope.expected_revision;
 return {envelope,payloadHash:createHash('sha256').update(canonical(input),'utf8').digest('hex')};
}
