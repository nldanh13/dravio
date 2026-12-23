// Real Node HTTP sockets; synthetic auth/transaction dependencies only.
// This proves transport boundaries, not real Auth, SQL, or a game client.
import test from 'node:test';
import assert from 'node:assert/strict';
import { request } from 'node:http';
import { startLoopbackHttp } from '../lib/loopback-http.mjs';
const fixture=async()=>{
 const calls=[];let hold,release,entered=0;
 const wait=new Promise(resolve=>release=resolve);
 const server=await startLoopbackHttp({
  verify:async token=>{calls.push(['verify',token]);if(token!=='test-token')throw Error('private auth failure');return {uid:'test-uid'};},
  plan:(identity,endpoint,raw)=>{calls.push(['plan',identity.uid,endpoint,raw.toString()]);const body=JSON.parse(raw.toString());if(body.bad)throw new TypeError('private parser detail');return {statement:body.command??'ok',validate:x=>x};},
  transact:async(statement,validate)=>{calls.push(['transaction',statement]);if(statement==='hold'){entered++;hold?.();await wait;}if(statement==='fail')throw Error('private SQL details');return validate({status:'synthetic',statement});}
 });
 const wire=async(body='{}',opts={})=>{const res=await fetch(server.base+(opts.path??'/session.bootstrap'),{method:opts.method??'POST',headers:{'content-type':opts.type??'application/json',...(opts.token===null?{}:{authorization:'Bearer '+(opts.token??'test-token')})},body:opts.method==='GET'?undefined:body,signal:AbortSignal.timeout(5000),redirect:'error'});return {status:res.status,body:await res.json(),cache:res.headers.get('cache-control')};};
 return {server,calls,wire,release,waitForEight:()=>new Promise(resolve=>{hold=()=>{if(entered===8)resolve();};if(entered===8)resolve();})};
};
test('real loopback routing, auth gate, exact raw body, and redacted failure',async()=>{
 const f=await fixture();try{
  assert.match(f.server.base,/^http:\/\/127\.0\.0\.1:\d+$/);
  for(const [opts,status,code] of [[{method:'GET'},405,'FIXTURE_METHOD'],[{path:'/battle.resolve'},404,'FIXTURE_ROUTE_DISABLED'],[{path:'/session.bootstrap?x=1'},404,'FIXTURE_ROUTE_DISABLED'],[{type:'text/plain'},415,'FIXTURE_CONTENT_TYPE'],[{token:null},401,'FIXTURE_AUTH']]){
   const r=await f.wire('{}',opts);assert.equal(r.status,status);assert.deepEqual(r.body,{error:code});assert.equal(r.cache,'no-store');
  }
  assert.equal(f.calls.length,0);
  assert.deepEqual((await f.wire('{}',{token:'invalid'})).body,{error:'FIXTURE_AUTH'});
  assert.deepEqual(f.calls,[['verify','invalid']]);
  assert.equal((await f.wire('{"bad":true}')).status,400);
  assert.ok(!f.calls.some(c=>c[0]==='transaction'));
  const raw=' { "command" : "ok" } ';
  const r=await f.wire(raw);assert.equal(r.status,200);assert.deepEqual(r.body,{status:'synthetic',statement:'ok'});
  assert.ok(f.calls.some(c=>c[0]==='plan'&&c[3]===raw));
  const error=await f.wire('{"command":"fail"}');assert.equal(error.status,500);assert.deepEqual(error.body,{error:'FIXTURE_INTERNAL'});
 }finally{await f.server.close();}
});
test('body limit rejects before authorization or transaction (length and chunked)',async()=>{
 const f=await fixture();try{
  const r=await f.wire('x'.repeat(1048577));assert.equal(r.status,413);assert.deepEqual(r.body,{error:'FIXTURE_BODY_LIMIT'});
  const chunked=await new Promise((resolve,reject)=>{
   const req=request(f.server.base+'/session.bootstrap',{method:'POST',headers:{'content-type':'application/json',authorization:'Bearer test-token','transfer-encoding':'chunked'}},res=>{let body='';res.on('data',x=>body+=x);res.on('end',()=>resolve({status:res.statusCode,body:JSON.parse(body)}));res.on('error',reject);});
   req.on('error',reject);req.setTimeout(5000,()=>req.destroy(Error('timeout')));req.write('x'.repeat(600000));req.end('x'.repeat(600000));
  });
  assert.equal(chunked.status,413);assert.deepEqual(chunked.body,{error:'FIXTURE_BODY_LIMIT'});assert.equal(f.calls.length,0);
  assert.equal((await f.wire()).status,200);
 }finally{await f.server.close();}
});
test('eight in-flight requests, ninth fails closed, then capacity recovers',async()=>{
 const f=await fixture();const pending=[];try{
  for(let i=0;i<8;i++)pending.push(f.wire('{"command":"hold"}'));
  await Promise.race([f.waitForEight(),new Promise((_,reject)=>{const t=setTimeout(()=>reject(Error('not eight admitted')),3000);t.unref();})]);
  const blocked=await f.wire();assert.equal(blocked.status,503);assert.deepEqual(blocked.body,{error:'FIXTURE_BUSY'});
  assert.equal(f.calls.filter(c=>c[0]==='transaction').length,8);
  f.release();assert.ok((await Promise.all(pending)).every(x=>x.status===200));
  assert.equal((await f.wire()).status,200);
 }finally{f.release();await Promise.allSettled(pending);await f.server.close();}
});
