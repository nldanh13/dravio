import { test } from 'node:test';
import assert from 'node:assert/strict';
import { runLoad, validateConfig, summarize } from './smoke.mjs';
const config={url:'https://ecyszmbcymvuftfdwiyk.supabase.co',key:'sb_publishable_mock',mode:'poll',accounts:[{email:'dravio-load-a@example.invalid',password:'fake-test-password'},{email:'dravio-load-b@example.invalid',password:'fake-test-password'}],rounds:2,intervalMs:30000};
const json=(x,status=200)=>new Response(JSON.stringify(x),{status});
test('only bounded dedicated staging accounts allowed',()=>{
  assert.throws(()=>validateConfig({...config,url:'https://other.supabase.co'}));
  assert.throws(()=>validateConfig({...config,accounts:[config.accounts[0],config.accounts[0]]}));
  assert.throws(()=>validateConfig({...config,intervalMs:0}));
  assert.throws(()=>validateConfig({...config,rounds:100}));
  assert.throws(()=>validateConfig({...config,mode:'race'}));
});
test('poll waves overlap in mock transport and logout every session',async()=>{
  let active=0,peak=0,logouts=0,waits=0;
  const send=async (url,opts)=>{
    active++;peak=Math.max(peak,active);await new Promise(r=>setImmediate(r));active--;
    if(url.includes('/token?'))return json({access_token:JSON.parse(opts.body).email});
    if(url.includes('play_status'))return json({status:'active',generation:1});
    if(url.includes('world_open'))return json({status:'ready',revision:0,gold_micro:150000000,dragons:[]});
    if(url.includes('/logout')){logouts++;return new Response(null,{status:204});}
    throw Error('unexpected request');
  };
  const r=await runLoad(config,{send,sleep:async ms=>{assert.equal(ms,30000);waits++;}});
  assert.equal(r.passed,true);assert.equal(peak,2);assert.equal(logouts,2);assert.equal(waits,1);
  assert.equal(r.measurements.world_open_v5.count,4);
  assert.ok(!JSON.stringify(r).includes('example.invalid'));
});
test('stops on HTTP failure and cleans up successful logins',async()=>{
  let logouts=0;
  const send=async url=>{
    if(url.includes('/token?'))return json({access_token:'test'});
    if(url.includes('/logout')){logouts++;return new Response(null,{status:204});}
    return json({},429);
  };
  const r=await runLoad(config,{send,sleep:async()=>{throw Error('must not continue');}});
  assert.equal(r.passed,false);assert.equal(logouts,2);assert.equal(r.measurements.play_status.errors,2);
});
test('race mode checks one generation and exactly one debit',async()=>{
  let login=0,generation=1,owner='t1',gold=150000000,rev=0,request,logouts=0;
  const send=async(url,opts)=>{
    const body=JSON.parse(opts.body), token=opts.headers.Authorization?.slice(7);
    if(url.includes('/token?'))return json({access_token:'t'+(++login)});
    if(url.includes('/logout')){logouts++;return new Response(null,{status:204});}
    if(url.includes('play_status'))return json({status:'active',generation});
    if(url.includes('play_claim')){
      if(body.p_expected!==generation)return json({status:'conflict',generation});
      generation++;owner=token;return json({status:'active',generation});
    }
    if(url.includes('world_open'))return json({status:'ready',revision:rev,gold_micro:gold,dragons:[],starter_egg:{status:rev?'incubating':'available'}});
    if(url.includes('starter_egg_buy')){
      assert.equal(token,owner);
      if(request)assert.equal(body.p_request,request);else{request=body.p_request;gold-=100000000;rev++;}
      return json({status:'bought'});
    }
    if(url.includes('online_collect'))return json({status:'session_conflict'});
    throw Error('unexpected');
  };
  const r=await runLoad({...config,accounts:[config.accounts[0]],mode:'race'},{send});
  assert.equal(r.passed,true);assert.equal(gold,50000000);assert.equal(logouts,3);
});
test('nearest-rank percentile calculation',()=>{
  assert.deepEqual(summarize([{op:'x',ms:1,ok:true},{op:'x',ms:3,ok:false}]),{x:{count:2,errors:1,p50_ms:1,p95_ms:3,max_ms:3}});
});
