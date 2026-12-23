// Offline synthetic QA ONLY. Never imported by host.mjs or a game client build.
// No financial predictions, product IDs, player data, actual revenue, or
// activation of any paid feature. Candidate assumptions require review.
import { pathToFileURL } from 'node:url';

const DAY = 86400, HOUR = 3600;
const integer = (n,max=Number.MAX_SAFE_INTEGER) => Number.isSafeInteger(n)&&n>=0&&n<=max;

// Rolling 24h cap (not reset at midnight). An explicit preview opt-in
// is required. Real issuance would need a fenced atomic persisted ledger.
export function offerPreview({now, history, preview=false}) {
  if (!integer(now) || !Array.isArray(history) ||
      history.some(t=>!integer(t)||t>now)) throw Error('Invalid offer history');
  if (!preview) return {allowed:false,reason:'PAID_FEATURE_DISABLED'};
  const recent=history.filter(t=>t>now-DAY);
  if (recent.length>=2) return {allowed:false,reason:'DAILY_CAP'};
  if (recent.some(t=>now-t<3*HOUR)) return {allowed:false,reason:'COOLDOWN'};
  return {allowed:true,reason:'PREVIEW_ONLY'};
}

// All input proceeds are already net of the scenario's assumed fees,
// taxes, returns and reserves. Costs paid at start of day; payouts at end.
// Fixed lag is a stress parameter, NOT a statement of platform terms.
export function cashflow({costs,netProceeds,payoutLagDays,initialCash=0}) {
  if (!Array.isArray(costs)||!costs.length||costs.length>3660||
      !Array.isArray(netProceeds)||netProceeds.length!==costs.length||
      !costs.every(n=>integer(n,1e12))||!netProceeds.every(n=>integer(n,1e12))||
      !integer(payoutLagDays,3660)||!integer(initialCash)) throw Error('Invalid scenario');
  let cash=initialCash, minCash=cash, paid=0, booked=0, cost=0;
  for(let day=0;day<costs.length;day++){
    cost+=costs[day]; cash-=costs[day];
    minCash=Math.min(minCash,cash);
    booked+=netProceeds[day];
    const payout=day>=payoutLagDays?netProceeds[day-payoutLagDays]:0;
    paid+=payout; cash+=payout;
    if (![cash,minCash,paid,booked,cost].every(Number.isSafeInteger)) throw Error('Scenario overflow');
  }
  return {days:costs.length,payoutLagDays,initialCash,cost,booked,paid,
    accruedNet:booked-cost,outstanding:booked-paid,endingCash:cash,
    additionalBuffer:Math.max(0,-minCash)};
}

// The snapshot must be a synthetic, single-time extraction of server-
// verified meaningful activity. Provision time, login/poll and client
// timestamps are NOT eligible evidence for a future production matchmaker.
export function activePower(players,now) {
  if (!integer(now)||!Array.isArray(players)||players.length>10000) throw Error('Invalid sample');
  const unique=new Set(), active=[];
  for(const p of players){
    if (!p||typeof p.id!=='string'||!p.id||unique.has(p.id)||
        !integer(p.lastActive)||p.lastActive>now||!integer(p.power,2147483647)) throw Error('Invalid sample');
    unique.add(p.id);
    if(p.lastActive>now-14*DAY) active.push(p.power);
  }
  active.sort((a,b)=>b-a);
  const top=active.slice(0,300);
  return {activeCount:active.length,topCount:top.length,
    top300:top.reduce((s,p)=>s+p,0),top10:top.slice(0,10).reduce((s,p)=>s+p,0)};
}

const ratio=(a,b)=>a>0&&b>0?Math.max(a,b)/Math.min(a,b):null;
// Conservative candidate-review heuristic only. No automatic matching,
// schedule, PvP state, rewards, or claim of fair competition.
export function reviewPair(a,b) {
  const powerRatio=ratio(a.top300,b.top300), peakRatio=ratio(a.top10,b.top10);
  const countRatio=ratio(a.activeCount,b.activeCount);
  const issues=[];
  if(Math.min(a.activeCount,b.activeCount)<100)issues.push('SMALL_ACTIVE_POOL');
  if(powerRatio===null||powerRatio>1.20)issues.push('TOP300_GAP');
  if(peakRatio===null||peakRatio>1.25)issues.push('TOP10_GAP');
  if(countRatio===null||countRatio>1.50)issues.push('ACTIVE_COUNT_GAP');
  return {powerRatio,peakRatio,countRatio,issues,needsReview:issues.length>0};
}

export function sampleReport() {
  // Synthetic currency units. Three cohorts earn assumed net proceeds
  // after 30/60/90 days, no marketing purchases are made.
  const length=180,costs=Array.from({length},(_,i)=>i<90?1000:100);
  const netProceeds=Array.from({length},(_,day)=>
    [30,60,90].reduce((s,lag)=>s+(day-lag>=0&&day-lag<90?450:0),0));
  const now=1800000000;
  const sample=(n,peak)=>Array.from({length:n},(_,i)=>({id:'sample-'+i,lastActive:now-1,power:i<10?peak:100}));
  return {scope:'synthetic QA only',cashflow:[30,45,75].map(payoutLagDays=>cashflow({costs,netProceeds,payoutLagDays})),
    kvk:reviewPair(activePower(sample(300,100),now),activePower(sample(300,1000),now)),
    popupDisabled:offerPreview({now,history:[]})};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href) console.log(JSON.stringify(sampleReport(),null,2));
