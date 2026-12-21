import test from 'node:test';
import assert from 'node:assert/strict';
import {offerPreview,cashflow,activePower,reviewPair,sampleReport} from './production-preview.mjs';
const hour=3600, day=86400, now=1800000000;

test('auto-offer preview defaults off, enforces rolling cap and three-hour gap',()=>{
  const check=(history,t=now)=>offerPreview({now:t,history,preview:true});
  assert.equal(offerPreview({now,history:[]}).allowed,false);
  assert.equal(check([]).allowed,true);
  assert.equal(check([now-3*hour+1]).reason,'COOLDOWN');
  assert.equal(check([now-3*hour]).allowed,true);
  assert.equal(check([now-day+1,now-3*hour]).reason,'DAILY_CAP');
  assert.equal(check([now-day,now-3*hour]).allowed,true);
  assert.throws(()=>check([now+1]));
  assert.throws(()=>check([NaN]));
});
test('positive booked margin can have a cash deficit; payout lag and intraday trough',()=>{
  const data={costs:[100,100,100],netProceeds:[200,200,200],payoutLagDays:2};
  assert.deepEqual(cashflow(data),{days:3,payoutLagDays:2,initialCash:0,cost:300,booked:600,paid:200,
    accruedNet:300,outstanding:400,endingCash:-100,additionalBuffer:300});
  assert.equal(cashflow({...data,initialCash:300}).additionalBuffer,0);
  assert.equal(cashflow({...data,payoutLagDays:0}).additionalBuffer,100);
  assert.throws(()=>cashflow({...data,netProceeds:[1]}));
  assert.throws(()=>cashflow({...data,payoutLagDays:-1}));
});
test('top 300 uses 14-day active evidence, excludes idle whales and deduplicates input',()=>{
  const roster=Array.from({length:350},(_,i)=>({id:String(i),lastActive:now-1,power:i+1}));
  roster.push({id:'idle',lastActive:now-14*day,power:2147483647});
  const result=activePower(roster,now);
  assert.deepEqual(result,{activeCount:350,topCount:300,top300:60150,top10:3455});
  assert.throws(()=>activePower([...roster,roster[0]],now));
  assert.throws(()=>activePower([{id:'future',lastActive:now+1,power:1}],now));
  assert.deepEqual(activePower([],now),{activeCount:0,topCount:0,top300:0,top10:0});
});
test('candidate review detects concentrated high power despite comparable top300; no match is executed',()=>{
  const a={activeCount:300,top300:30000,top10:1000},b={...a,top10:4000};
  assert.deepEqual(reviewPair(a,a).issues,[]);
  assert.deepEqual(reviewPair(a,b).issues,['TOP10_GAP']);
  assert.ok(reviewPair(a,{activeCount:80,top300:8000,top10:1000}).needsReview);
  assert.ok(reviewPair(a,{activeCount:0,top300:0,top10:0}).issues.includes('TOP300_GAP'));
  const report=sampleReport();
  assert.equal(report.cashflow.length,3);
  assert.ok(report.cashflow[2].additionalBuffer>=report.cashflow[0].additionalBuffer);
  assert.equal(report.popupDisabled.allowed,false);
});
