// Independent exact integer oracle + shared raw wire vectors. No DB, no SDK,
// no network. Run against the verified PR #112 backend source, not arbitrary JS.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { createHash } from 'node:crypto';
const root=resolve(process.argv[2]||'.');
const source=resolve(root,'Backend/vs1/lib/mutation-wire.mjs');
const bytes=readFileSync(source);
// Git stores this source with LF; normalize a Windows CRLF checkout before
// calculating the blob ID so the pin verifies content rather than local EOLs.
const normalized=Buffer.from(bytes.toString('utf8').replace(/\r\n/g,'\n'),'utf8');
const blob=createHash('sha1').update('blob '+normalized.length+'\0').update(normalized).digest('hex');
assert.equal(blob,'dd0a0a5d734cafe02b4a6e2cb79ea850e803910f','pinned backend decoder');
const {decodeRawMutation,mutationIdentity}=await import(pathToFileURL(source));
const fixture=JSON.parse(readFileSync(new URL('./wire-vectors.json',import.meta.url),'utf8'));
for(const v of fixture.raw){
 const raw=v.hex===undefined?Buffer.from(v.raw,'utf8'):Buffer.from(v.hex,'hex');
 if(v.accept){const parsed=decodeRawMutation(raw);if(v.number!==undefined)assert.equal(parsed.n,v.number,v.id);}
 else assert.throws(()=>decodeRawMutation(raw),TypeError,v.id);
}
for(const v of fixture.request){
 const raw=Buffer.from(v.raw,'utf8');
 if(v.accept)assert.equal(mutationIdentity(v.endpoint,raw).canonicalInput,v.canonical,v.id);
 else assert.throws(()=>mutationIdentity(v.endpoint,raw),TypeError,v.id);
}
// Seeded arithmetic, with expected value calculated independently in BigInt.
// Keep exponent small enough that the oracle itself cannot allocate huge powers.
let seed=0x6d2b79f5;
function rand(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed;}
const max=9007199254740991n;
let accepted=0,rejected=0;
for(let i=0;i<4096;i++){
 const sign=rand()%2===0?'':'-';
 const coefficient=BigInt(rand())*10000000n+BigInt(rand()%10000000);
 const fraction=rand()%19;
 const exponent=Number(rand()%45)-22;
 const padded=coefficient.toString().padStart(fraction+1,'0');
 const whole=fraction?padded.slice(0,-fraction)+'.'+padded.slice(-fraction):padded;
 const token=sign+whole+'e'+exponent;
 let expected=coefficient;
 const scale=exponent-fraction;
 let exact=true;
 if(scale>=0)expected*=10n**BigInt(scale);
 else{const divisor=10n**BigInt(-scale);exact=expected%divisor===0n;expected/=divisor;}
 if(sign)expected=-expected;
 const raw=Buffer.from('{"n":'+token+'}');
 if(exact&&expected>=-max&&expected<=max){assert.equal(decodeRawMutation(raw).n,Number(expected),token);accepted++;}
 else{assert.throws(()=>decodeRawMutation(raw),TypeError,token);rejected++;}
}
assert.ok(accepted>0&&rejected>0);
console.log(JSON.stringify({status:'PASS',backend_blob:blob,raw_vectors:fixture.raw.length,request_vectors:fixture.request.length,
 numeric_oracle_cases:accepted+rejected,numeric_accepted:accepted,numeric_rejected:rejected}));
