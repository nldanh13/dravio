// Candidate-only post-HQ25 economy diagnostics. No balance or offer activation.
import assert from 'node:assert/strict';
import {budget,D} from './simulate-economy-v3.mjs';
const scenarios=[{price:0,uptake:0},...([300000,900000,1500000].flatMap(price=>[.25,.5,1].map(uptake=>({price,uptake}))))];
const sum=(o,k='gold')=>Object.values(o).reduce((a,x)=>a+(x[k]??0),0);
const rows=[];
for(const days of [365,730])for(const visits of [2,3,4])for(const policy of ['active','casual']){
 const baseline=budget(D,visits,policy,{days,disableEvolution:true,stageLimit:3});
 assert.ok(baseline.hq25_day>=180&&baseline.hq25_checkpoint);
 const c=baseline.hq25_checkpoint;
 const annualized=(baseline.resources.gold-c.gold)*365/(days-baseline.hq25_day);
 const weeklyNet=(baseline.resources.gold-c.gold)*7/(days-baseline.hq25_day);
 for(const {price,uptake} of scenarios){
  const x=uptake?budget(D,visits,policy,{days,disableEvolution:true,stageLimit:3,wholeOffer:{price,uptake}}):baseline;
  assert.equal(x.hq25_day,baseline.hq25_day,'late sink cannot delay HQ25');
  assert.equal(x.resources.gold,1500+sum(x.earned)-sum(x.spent));
  const paid=x.spent.candidate_cosmetic_whole_offer?.gold??0;
  assert.equal(paid,x.optional_purchased*price,'whole offers only');
  assert.equal(x.optional_offers,x.optional_purchased+x.optional_declined+x.optional_unaffordable);
  const otherSpendingDelta=sum(x.spent)-paid-sum(baseline.spent);
  const incomeDelta=sum(x.earned)-sum(baseline.earned);
  assert.equal(x.resources.gold,baseline.resources.gold-paid-otherSpendingDelta+incomeDelta,'compare ledger changes, including indirect effects');
  rows.push({days,visits,policy,price,uptake,hq25_day:x.hq25_day,hq25_gold:c.gold,gold_end:x.resources.gold,baseline_end:baseline.resources.gold,post_hq25_weekly_net:Math.round(weeklyNet),annualized_net:Math.round(annualized),paid,other_spending_delta:otherSpendingDelta,income_delta:incomeDelta,offers:x.optional_offers,purchased:x.optional_purchased,declined:x.optional_declined,unaffordable:x.optional_unaffordable,earned:baseline.earned,spent:baseline.spent});
 }
}
console.log(JSON.stringify({status:'experiment_only',limits:'Budget stress model; stage3 stall and E1/E2 disabled, not actual player simulation. Assumes one new desirable cosmetic per week and synthetic whole-offer uptake, not observed adoption or pricing. No offer is granted, no mandatory fee, no paid power, no runtime activation. Unspent balance is not price inflation.',rows},null,2));
