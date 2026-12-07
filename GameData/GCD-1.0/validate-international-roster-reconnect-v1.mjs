// Offline design checks, not an implemented client, economy simulator or PvP engine.
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
const loc=JSON.parse(execFileSync(process.execPath,[fileURLToPath(new URL('../project-core-localization.mjs',import.meta.url)),'check'],{encoding:'utf8'}));
assert.equal(loc.data.records,278);assert.equal(loc.data.keys,468);
assert.deepEqual(loc.data.coverage,{en:1,vi:1});
let checks=0;
const t=(c,msg)=>{assert.ok(c,msg);checks++;};
// Model only: offered hatch demand, not possible production or actual breeder behavior.
function roster({days,offersPerDay,retainFraction,initial=40,cap=1000}){
 const offers=days*offersPerDay;
 const retained=Math.floor(offers*retainFraction);
 // Assume voluntary departures immediately after hatching; reserve one temporary slot if not all retained.
 const effectiveCap=retainFraction===1?cap:cap-1;
 const peak=Math.min(cap,initial+retained+(retainFraction<1&&offers>0?1:0));
 return {days,offersPerDay,retainFraction,offeredHatches:offers,desiredRetained:retained,ownedIfAdmitted:Math.min(effectiveCap,initial+retained),peakOwned:peak,unconstrainedOwned:initial+retained,capacityPressure:initial+retained>effectiveCap};
}
const scenarios=[];
for(const days of [365,730])for(const offersPerDay of [1,3,5])for(const retainFraction of [1,.5,.25,.1])scenarios.push(roster({days,offersPerDay,retainFraction}));
t(roster({days:365,offersPerDay:3,retainFraction:1}).capacityPressure,'3/day can pressure cap in a year (unconstrained demand)');
t(!roster({days:365,offersPerDay:3,retainFraction:.25}).capacityPressure,'selective retention reduces pressure');
t(scenarios.every(s=>s.peakOwned<=1000),'illustrative capacity limit');
// Reconnect candidate state machine: only previously submitted requests are retried.
// UI intent is not a command. No offline mutation admission or local wallet credit.
const initial=(uid='fixture-a',epoch=1)=>({uid,online:true,epoch,pending:null,revision:0,wallet:0,view:'ready',applied:[]});
function transition(s,event){
 const n=structuredClone(s);
 // Revoked/replaced session is a terminal barrier for transport callbacks.
 // Only a separately authenticated, user-confirmed session transition can leave it.
 if(n.view==='session_replaced'&&event.type!=='authorized_session')return n;
 if(event.uid!==undefined&&event.uid!==n.uid&&event.type!=='authorized_session')return n;
 switch(event.type){
 case 'authorized_session':
  if(event.verified!==true||event.explicit!==true||typeof event.uid!=='string'||!Number.isSafeInteger(event.epoch)||event.epoch<1)return n;
  if(event.uid!==n.uid){const fresh=initial(event.uid,event.epoch);fresh.view='syncing';return fresh;}
  if(n.view==='session_replaced'&&event.epoch<=n.epoch)return n;
  n.epoch=event.epoch;n.online=true;n.view='syncing';return n;
 case 'submit':
  if(!n.online||n.pending||n.view!=='ready')return n;
  n.pending={id:event.id,payload:event.payload,epoch:n.epoch};return n;
 case 'disconnect':n.online=false;n.view='reconnecting';return n;
 case 'elapsed30':if(!n.online)n.view='offline_readonly';return n;
 case 'reconnect':if(n.online)return n;n.online=true;n.view='syncing';return n;
 case 'session_replaced':n.online=false;n.view='session_replaced';return n;
 case 'sync':
  if(!n.online||n.view!=='syncing'||event.epoch!==n.epoch)return n;
  if(event.revision<n.revision)return n; // stale snapshot cannot mark view ready
  n.revision=event.revision;n.wallet=event.wallet;
  n.view=n.pending?'recovering':'ready';return n;
 case 'retry':
  if(!n.online||!n.pending||!['ready','recovering'].includes(n.view))return n;
  // same bytes and ID; no second command or speculative wallet update
  return n;
 case 'pending_receipt':
  if(n.pending?.id===event.id&&n.online&&event.epoch===n.epoch&&n.view!=='syncing')n.view='recovering';return n;
 case 'terminal':
  if(!n.online||n.pending?.id!==event.id||event.epoch!==n.epoch||n.view==='syncing')return n;
  if(event.revision>n.revision){n.revision=event.revision;n.wallet=event.wallet;}
  n.applied.push(event.id);n.pending=null;n.view='ready';return n;
 default:throw Error('unknown event');
 }
}
let s=initial();
s=transition(s,{type:'submit',id:'r1',payload:'original-bytes'});
t(s.pending.id==='r1'&&s.wallet===0,'submit no optimistic credit');
s=transition(s,{type:'disconnect'});
t(s.view==='reconnecting'&&s.pending.id==='r1','silent reconnect keeps pending');
let x=transition(s,{type:'submit',id:'r2',payload:'other'});
t(x.pending.id==='r1','no offline admission');
x=transition(s,{type:'elapsed30'});t(x.view==='offline_readonly','long interruption read-only');
s=transition(s,{type:'reconnect'});t(s.view==='syncing','reconnect sync first');
s=transition(s,{type:'sync',epoch:1,revision:1,wallet:120});t(s.view==='recovering'&&s.wallet===120,'snapshot authoritative');
s=transition(s,{type:'retry'});t(s.pending.id==='r1'&&s.pending.payload==='original-bytes','retry exact');
s=transition(s,{type:'pending_receipt',id:'r1',epoch:1});t(s.pending.id==='r1','pending not terminal');
s=transition(s,{type:'terminal',id:'r1',epoch:1,revision:1,wallet:120});t(s.wallet===120&&s.pending===null,'old receipt no duplicate credit');
s=transition(s,{type:'terminal',id:'r1',epoch:1,revision:1,wallet:120});t(s.applied.length===1,'duplicate response ignored');
let y=transition(initial(),{type:'submit',id:'r3',payload:'x'});
y=transition(y,{type:'session_replaced'});t(y.view==='session_replaced'&&!y.online,'no silent takeover');
y=transition(y,{type:'terminal',id:'r3',epoch:1,revision:2,wallet:10});t(y.wallet===0,'replaced session no application');
// Regression: a network callback used to erase the replaced-session barrier.
for(const event of [{type:'reconnect'},{type:'disconnect'},{type:'elapsed30'},{type:'sync',epoch:1,revision:2,wallet:100},{type:'retry'},{type:'pending_receipt',id:'r3',epoch:1},{type:'terminal',id:'r3',epoch:1,revision:2,wallet:100}]){
 const after=transition(y,event);t(after.view==='session_replaced'&&after.wallet===0&&!after.online,'revoked barrier '+event.type);
}
let z=transition(y,{type:'authorized_session',uid:'fixture-a',epoch:2,verified:true,explicit:false});
t(z.view==='session_replaced','no implicit session takeover');
z=transition(y,{type:'authorized_session',uid:'fixture-a',epoch:1,verified:true,explicit:true});t(z.view==='session_replaced','old epoch cannot recover');
z=transition(y,{type:'authorized_session',uid:'fixture-a',epoch:2,verified:true,explicit:true});t(z.view==='syncing'&&z.pending.id==='r3','same owner approved recovery keeps ID');
z=transition(z,{type:'terminal',uid:'fixture-a',id:'r3',epoch:2,revision:2,wallet:50});t(z.view==='syncing'&&z.wallet===0,'late terminal cannot bypass sync');
z=transition(z,{type:'sync',uid:'fixture-a',epoch:2,revision:2,wallet:50});t(z.view==='recovering','current session sync');
z=transition(z,{type:'terminal',uid:'fixture-a',id:'r3',epoch:2,revision:1,wallet:20});t(z.wallet===50&&!z.pending,'older receipt does not roll back');
let cross=transition(y,{type:'authorized_session',uid:'fixture-b',epoch:1,verified:true,explicit:true});
t(cross.uid==='fixture-b'&&cross.pending===null&&cross.wallet===0&&cross.view==='syncing','account switch wipes prior view and pending');
cross=transition(cross,{type:'sync',uid:'fixture-a',epoch:1,revision:3,wallet:999});
t(cross.wallet===0&&cross.view==='syncing','foreign snapshot cannot apply');
let stale=transition(s,{type:'disconnect'});stale=transition(stale,{type:'reconnect'});stale=transition(stale,{type:'sync',epoch:1,revision:0,wallet:0});
t(stale.view==='syncing'&&stale.wallet===120,'stale revision does not unlock view');
console.log(JSON.stringify({localization:loc.data,checks,rosterScenarios:scenarios.length,example:scenarios.filter(s=>s.days===365&&s.offersPerDay===3),status:'offline_design_only',pvpEngineRun:false,deviceTestRun:false}));
