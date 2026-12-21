import test from 'node:test';
import assert from 'node:assert/strict';
import {balance} from '../balance.mjs';
import {BehaviorWindow} from '../behavior.mjs';
import {scheduleAt, validateSchedule} from '../contest.mjs';
import {reconcile} from '../../../GameData/audit-economy.mjs';

test('seeded 10k five-versus-five audit covers every pinned P1 species and is repeatable',()=>{
  const a=balance(20261221);
  assert.deepEqual(a,balance(20261221));
  assert.equal(a.games,10000);
  assert.equal(a.matches.length,100);
  assert(a.teams.every(t=>t.length===5&&new Set(t).size===5));
  assert(a.matches.every(m=>m.wins>=0&&m.wins<=100&&m.meanRounds<=90));
  assert(a.matches.some(m=>m.review));
});
test('rotating beacon windows cover all three global time bands without boundary drift',()=>{
  for(let d=0;d<21;d++){
    const start=d*288+(d%3)*96;
    if(start>0) assert.deepEqual(scheduleAt(start-1,'rotating-v1'),{closed:true,nextOpensAt:start*300});
    assert.equal(scheduleAt(start,'rotating-v1').closed,false);
    assert.equal(scheduleAt(start+23,'rotating-v1').closed,false);
    const next=(d+1)*288+((d+1)%3)*96;
    assert.deepEqual(scheduleAt(start+24,'rotating-v1'),{closed:true,nextOpensAt:next*300});
    assert.equal(scheduleAt(start+24,'continuous').closed,false);
  }
  assert.throws(()=>validateSchedule('arbitrary'));
});
test('passive timing observation ignores reads and retries, and resets on gaps',()=>{
  const w=new BehaviorWindow();
  for(let i=1;i<=13;i++){
    w.sample(BigInt(i),i*1000);
    w.sample(0n,i*1000+100);
    w.sample(BigInt(i),i*1000+110);
  }
  assert.equal(w.review,true);
  w.sample(14n,60000);
  assert.equal(w.review,false);
  for(let i=15;i<28;i++) w.sample(BigInt(i),60000+(i-14)*1000+(i%2?200:0));
  assert.equal(w.review,false);
});
test('wallet audit refuses untracked resource, negative or drifting balances',()=>{
  const base={resources:{gold:1500,food:650,wood:1000,stone:600,crystal:0,diamond:50},earned:{},spent:{}};
  assert.equal(reconcile(base).resource.length,6);
  assert.throws(()=>reconcile({...base,resources:{...base.resources,wood:999}}));
  assert.throws(()=>reconcile({...base,earned:{x:{unknown:1}}}));
  assert.throws(()=>reconcile({...base,spent:{x:{gold:-1}}}));
});
