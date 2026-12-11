import { createHash } from 'node:crypto';

// Local candidate only: raw decoder + envelope identity. Endpoint payload schema,
// provider token, region, ownership and gameplay validation are separate gates.
const MAX_BYTES = 1_048_576;
const MAX_DEPTH = 64;
const REQUIRED_REVISION = new Set([
  'region.profile_confirm','intro.complete_or_skip','leader.create',
  'tutorial.find_egg','tutorial.place_egg','tutorial.hatch_complete',
  'tutorial.dragon_seen','tutorial.build_farm','tutorial.feed','tutorial.complete',
  'dragon.feed_all','building.collect_all'
]);
const SYNC = new Set([...REQUIRED_REVISION,'dragon.feed','building.collect',
  'building.create','building.upgrade','egg.hatch_start','egg.hatch_claim','quest.claim']);
const UUID = /^(?!00000000-0000-0000-0000-000000000000$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
const safe = (n,min) => Number.isSafeInteger(n) && n >= min;
const object = v => v !== null && typeof v === 'object' && !Array.isArray(v);
const fail = () => { throw new TypeError('Malformed mutation wire'); };

function checkedString(s) {
  for (const c of s) {
    const n=c.codePointAt(0);
    if (n===0 || (n>=0xd800 && n<=0xdfff)) fail();
  }
  return s;
}

// Read exact numeric lexemes, not rounded floating point values. A decimal or
// exponent spelling is accepted only if its mathematical value is a safe integer.
function exactInteger(token) {
  const m=/^(-?)(\d+)(?:\.(\d+))?(?:[eE]([+-]?\d+))?$/.exec(token);
  if (!m) fail();
  let digits=(m[2]+(m[3]||'')).replace(/^0+/,'');
  if (!digits) return 0;
  const exponent=Number(m[4]||0);
  if (!Number.isSafeInteger(exponent)) fail();
  let scale=exponent-(m[3]||'').length;
  const zeros=digits.match(/0+$/)?.[0].length||0;
  if (zeros) { digits=digits.slice(0,-zeros); scale+=zeros; }
  if (!Number.isSafeInteger(scale)||scale<0||digits.length+scale>16) fail();
  const n=Number(m[1]+digits+'0'.repeat(scale));
  if (!Number.isSafeInteger(n)) fail();
  return n;
}

export function decodeRawMutation(raw) {
  if (!(raw instanceof Uint8Array)||raw.byteLength>MAX_BYTES) fail();
  if(raw.length>=3 && raw[0]===0xef && raw[1]===0xbb && raw[2]===0xbf) fail();
  let s;
  try { s=new TextDecoder('utf-8',{fatal:true}).decode(raw); } catch { fail(); }
  let i=0;
  const ws=()=>{while(i<s.length&&/[\x20\t\r\n]/.test(s[i]))i++;};
  function string() {
    if(s[i]!=='"')fail();
    const start=i++;
    while(i<s.length){
      const c=s[i++];
      if(c==='\\'){i++;continue;}
      if(c==='"') {
        let v;
        try{v=JSON.parse(s.slice(start,i));}catch{fail();}
        return checkedString(v);
      }
    }
    fail();
  }
  function value(depth) {
    if(depth>MAX_DEPTH)fail();
    ws();
    const c=s[i];
    if(c==='{'){
      i++;ws();
      const out=Object.create(null);
      if(s[i]==='}'){i++;return out;}
      while(true){
        const k=string();
        if(Object.hasOwn(out,k))fail();
        ws();if(s[i++]!==':')fail();
        out[k]=value(depth+1);
        ws();const end=s[i++];
        if(end==='}')return out;
        if(end!==',')fail();
        ws();
      }
    }
    if(c==='['){
      i++;ws();const out=[];
      if(s[i]===']'){i++;return out;}
      while(true){
        out.push(value(depth+1));
        ws();const end=s[i++];
        if(end===']')return out;
        if(end!==',')fail();
      }
    }
    if(c==='"')return string();
    for(const [word,v] of [['true',true],['false',false],['null',null]]){
      if(s.startsWith(word,i)){i+=word.length;return v;}
    }
    const number=/-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?/y;
    number.lastIndex=i;
    const m=number.exec(s);
    if(!m)fail();
    i=number.lastIndex;
    return exactInteger(m[0]);
  }
  const result=value(0);ws();if(i!==s.length||!object(result))fail();
  return result;
}

function canonical(v) {
  if(v===null||typeof v==='boolean')return JSON.stringify(v);
  if(typeof v==='string')return JSON.stringify(checkedString(v));
  if(typeof v==='number'&&Number.isSafeInteger(v))return JSON.stringify(v);
  if(Array.isArray(v))return '['+v.map(canonical).join(',')+']';
  if(object(v))return '{'+Object.keys(v).sort().map(k=>JSON.stringify(k)+':'+canonical(v[k])).join(',')+'}';
  fail();
}

// Only accepts raw bytes, never a client-provided hash or an already parsed object.
export function mutationIdentity(endpoint,raw) {
  if(!SYNC.has(endpoint))fail();
  return checkedIdentity(endpoint,raw);
}
// Separate disposable battle probe. This does not approve runtime hash or
// optional expected_revision semantics; synchronous allowlist stays unchanged.
export function battleFixtureIdentity(raw){return checkedIdentity('battle.resolve',raw);}
function checkedIdentity(endpoint,raw){
  const e=decodeRawMutation(raw);
  const allowed=new Set(['request_id','session_epoch','config_version','payload','expected_revision']);
  if(Object.keys(e).some(k=>!allowed.has(k))||!UUID.test(e.request_id??'')||
    typeof e.request_id!=='string'||!safe(e.session_epoch,1)||!safe(e.config_version,1)||!object(e.payload))fail();
  const has=Object.hasOwn(e,'expected_revision');
  if((REQUIRED_REVISION.has(endpoint)&&!has)||(has&&!safe(e.expected_revision,0)))fail();
  const input={endpoint,config_version:e.config_version,payload:e.payload};
  if(has)input.expected_revision=e.expected_revision;
  const canonicalInput=canonical(input);
  return {envelope:e,canonicalInput,payloadHash:createHash('sha256').update(canonicalInput,'utf8').digest('hex')};
}
