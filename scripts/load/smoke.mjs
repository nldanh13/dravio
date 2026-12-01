import { readFile } from 'node:fs/promises';
import { randomUUID } from 'node:crypto';
import { performance } from 'node:perf_hooks';
import { pathToFileURL } from 'node:url';

const STAGING = 'https://ecyszmbcymvuftfdwiyk.supabase.co';
const sleepDefault = ms => new Promise(resolve => setTimeout(resolve, ms));
function requireThat(ok, label) { if (!ok) throw new Error(label); }
function boundedInt(value, min, max, name) {
  const n = Number(value);
  requireThat(Number.isInteger(n) && n >= min && n <= max, 'Invalid ' + name);
  return n;
}
export function validateConfig(c) {
  requireThat(c.url === STAGING, 'Only the designated Seoul staging project is allowed');
  requireThat(typeof c.key === 'string' && /^sb_publishable_[A-Za-z0-9_-]+$/.test(c.key), 'Publishable key required');
  requireThat(Array.isArray(c.accounts) && c.accounts.length >= 1 && c.accounts.length <= 10, 'Use 1–10 dedicated test accounts');
  requireThat(c.accounts.every(a => typeof a?.email === 'string' && /^dravio-load-[a-z0-9-]+@[^\s@]+\.[^\s@]+$/i.test(a.email) && typeof a.password === 'string' && a.password.length >= 12), 'Dedicated dravio-load-* test accounts required');
  requireThat(new Set(c.accounts.map(a=>a.email.toLowerCase())).size === c.accounts.length, 'Test accounts must be distinct');
  requireThat(c.mode === 'poll' || c.mode === 'race', 'Invalid mode');
  requireThat(c.mode !== 'race' || c.accounts.length === 1, 'Race mode requires exactly one fresh disposable account');
  return {...c, rounds:boundedInt(c.rounds,1,3,'rounds'), intervalMs:boundedInt(c.intervalMs,30000,60000,'interval')};
}
export function summarize(samples) {
  return Object.fromEntries([...new Set(samples.map(s=>s.op))].sort().map(op=>{
    const group=samples.filter(s=>s.op===op);
    const values=group.map(s=>s.ms).sort((a,b)=>a-b);
    const pct=p=>Math.round(values[Math.ceil(values.length*p)-1]*100)/100;
    return [op,{count:group.length, errors:group.filter(s=>!s.ok).length, p50_ms:pct(.5),p95_ms:pct(.95),max_ms:pct(1)}];
  }));
}
export async function runLoad(input, {send=fetch, sleep=sleepDefault, clock=()=>performance.now()} = {}) {
  const c=validateConfig(input);
  const samples=[], tokens=[];
  let failed=false;
  const start=clock();
  async function post(op,path,body,token) {
    const began=clock();
    let ok=false;
    try {
      const response=await send(c.url+path,{method:'POST',redirect:'error',cache:'no-store',headers:{apikey:c.key,'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:JSON.stringify(body),signal:AbortSignal.timeout(12000)});
      // Do not log bodies, credentials, bearer tokens, account IDs or error payloads.
      requireThat(response.ok, op+' HTTP '+response.status);
      const result=response.status===204||op==='logout'?null:await response.json();
      ok=true;return result;
    } finally {samples.push({op,ms:Math.max(0,clock()-began),ok});}
  }
  const rpc=(op,body,t)=>post(op,'/rest/v1/rpc/dravio_'+op,body,t);
  async function login(a) {
    const auth=await post('login','/auth/v1/token?grant_type=password',{email:a.email,password:a.password});
    requireThat(typeof auth?.access_token==='string','Invalid login response');
    tokens.push(auth.access_token);
    return auth.access_token;
  }
  async function lease(t) {
    let state=await rpc('play_status',{},t);
    requireThat(state?.status==='available'||state?.status==='active','Test account already occupied; refusing takeover');
    if(state.status==='available')state=await rpc('play_claim',{p_expected:state.generation},t);
    requireThat(state?.status==='active'&&Number.isSafeInteger(state.generation),'Lease failed');
    return state.generation;
  }
  async function open(t,generation) {
    const w=await rpc('world_open_v5',{p_generation:generation},t);
    requireThat(w?.status==='ready'&&Number.isSafeInteger(w.revision)&&Number.isSafeInteger(w.gold_micro)&&Array.isArray(w.dragons),'World invariant failed');
    return w;
  }
  async function wave(promises) {
    // Wait for all requests to settle before cleanup, including when a worker fails.
    const all=await Promise.allSettled(promises);
    requireThat(all.every(x=>x.status==='fulfilled'),'Load wave failed; inspect aggregated operation errors');
    return all.map(x=>x.value);
  }
  try {
    if(c.mode==='poll'){
      const workers=await wave(c.accounts.map(async a=>{const t=await login(a);return {t,g:await lease(t)};}));
      for(let i=0;i<c.rounds;i++){
        await wave(workers.map(async ({t,g})=>{
          const s=await rpc('play_status',{},t);
          requireThat(s.status==='active'&&s.generation===g,'Session changed during poll');
          await open(t,g);
        }));
        if(i+1<c.rounds)await sleep(c.intervalMs);
      }
    }else{
      const a=c.accounts[0], t=await login(a), g=await lease(t), w=await open(t,g);
      requireThat(w.revision===0&&w.gold_micro===150000000&&w.starter_egg?.status==='available','Race account is not fresh; no purchase attempted');
      const [b,d]=await wave([login(a),login(a)]);
      const claims=await wave([b,d].map(token=>rpc('play_claim',{p_expected:g},token)));
      requireThat(claims.filter(x=>x.status==='active'&&x.generation===g+1).length===1&&claims.filter(x=>x.status==='conflict').length===1,'Concurrent claim invariant failed');
      const winner=claims[0].status==='active'?b:d;
      const body={p_generation:g+1,p_expected:0,p_request:randomUUID()};
      const buys=await wave([rpc('starter_egg_buy',body,winner),rpc('starter_egg_buy',body,winner)]);
      requireThat(buys.every(x=>x.status==='bought'),'Concurrent duplicate purchase invariant failed');
      const after=await open(winner,g+1);
      requireThat(after.gold_micro===50000000&&after.revision===1&&after.starter_egg?.status==='incubating','Duplicate debit invariant failed');
      const old=await rpc('online_collect',{p_generation:g,p_expected:1,p_request:randomUUID()},t);
      requireThat(old.status==='session_conflict','Old generation mutation accepted');
    }
  }catch{failed=true;}
  finally {
    const cleanup=await Promise.allSettled(tokens.map(t=>post('logout','/auth/v1/logout?scope=local',{},t)));
    if(cleanup.some(x=>x.status==='rejected'))failed=true;
  }
  return {mode:c.mode,accounts:c.accounts.length,rounds:c.mode==='poll'?c.rounds:1,elapsed_ms:Math.round(clock()-start),rpc_and_auth_requests:samples.length,passed:!failed,measurements:summarize(samples)};
}
async function main() {
  requireThat(process.env.DRAVIO_LOAD_CONFIRM==='staging-test-accounts-only','Set explicit staging test confirmation');
  const mode=process.env.DRAVIO_LOAD_MODE??'poll';
  if(mode==='race')requireThat(process.env.DRAVIO_LOAD_RACE_CONFIRM==='spend-100-test-gold','Race mutates disposable test account; explicit confirmation required');
  const accounts=JSON.parse(await readFile(process.env.DRAVIO_LOAD_ACCOUNTS_FILE??'', 'utf8'));
  const report=await runLoad({url:process.env.DRAVIO_LOAD_URL,key:process.env.DRAVIO_LOAD_KEY,accounts,mode,rounds:process.env.DRAVIO_LOAD_ROUNDS??2,intervalMs:30000});
  console.log(JSON.stringify(report,null,2));
  if(!report.passed)process.exitCode=1;
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href)main().catch(()=>{console.error('Load run rejected; check staging-only configuration and test account prerequisites.');process.exitCode=1;});
