// Offline, one exported anonymous report per tester. Do not read save files or logs.
import {readFileSync,statSync} from 'node:fs';
import {resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
const finite=n=>typeof n==='number'&&Number.isFinite(n)&&n>=0?n:0;
const vector=(s,k,n)=>Array.from({length:n},(_,i)=>finite(s[k]?.[i]));
const median=a=>{if(!a.length)return null;a.sort((x,y)=>x-y);return (a[Math.floor((a.length-1)/2)]+a[Math.floor(a.length/2)])/2;};
export function summarize(reports){
 const totals={reports:0,sessions:0,unfinishedSessions:0,activeSeconds:0,frames:0,frameSeconds:0,
  averageFps:0,platformSessions:{windows:0,android:0},possiblyCappedReports:0,lowestObservedFps:null,peakUnityReservedBytes:0,peakProcessWorkingSetBytes:0,
  harvests:0,builds:0,upgrades:0,feeds:0,gcCollections:0,missingLocalizationLookups:0,ioFailures:0,
  tutorial:Array.from({length:11},(_,i)=>({step:i+1,completedReports:0,alreadyCompletedReports:0,newlyCompletedReports:0,timedReports:0,notConfirmedAfterPrevious:0,medianObservedSeconds:null})),
  stages:Array.from({length:20},(_,i)=>({stage:i+1,wins:0,losses:0,unconfirmed:0,replaySkipped:0})),
  exceptionCounts:Array(6).fill(0),resolutionSeconds:Array(4).fill(0),resolutionChanges:0};
 const times=Array.from({length:11},()=>[]);
 for(const report of reports){
  if(report?.schema!==1||!Array.isArray(report.sessions)||report.sessions.length>256)throw Error('Invalid report schema');
  let completed=0,started=2047,stepSeconds=Array(11).fill(0);
  const sessions=report.sessions.filter(s=>s?.schema===1&&(s.platformCode===1||s.platformCode===2)); // players, not Editor
  if(!sessions.length)continue;
  totals.reports++;
  if(report.sessions.length===256)totals.possiblyCappedReports++;
  for(const s of sessions){
   totals.sessions++;
   totals.platformSessions[s.platformCode===1?'windows':'android']++;
   if(s.closed!==true)totals.unfinishedSessions++;
   for(const k of ['activeSeconds','frames','frameSeconds','harvests','builds','upgrades','feeds','gcCollections','missingLocalizationLookups','ioFailures','resolutionChanges'])
    totals[k]+=finite(s[k]);
   for(const k of ['peakUnityReservedBytes','peakProcessWorkingSetBytes'])totals[k]=Math.max(totals[k],finite(s[k]));
   const min=finite(s.minFps);if(min>0)totals.lowestObservedFps=totals.lowestObservedFps===null?min:Math.min(min,totals.lowestObservedFps);
   completed|=finite(s.tutorialCompleted)&2047;
   // Start masks of unbound sessions (login failed, no gameplay) do not
   // identify the initial tutorial baseline; still count the session itself.
   if(finite(s.activeSeconds)>0||finite(s.tutorialCompleted)>0||finite(s.tutorialAtStart)>0)
    started&=finite(s.tutorialAtStart)&2047;
   vector(s,'tutorialSeconds',11).forEach((v,i)=>stepSeconds[i]+=v);
   vector(s,'exceptions',6).forEach((v,i)=>totals.exceptionCounts[i]+=v);
   vector(s,'resolutionSeconds',4).forEach((v,i)=>totals.resolutionSeconds[i]+=v);
   for(const [key,field] of [['pveWins','wins'],['pveLosses','losses'],['pveUnconfirmed','unconfirmed'],['replaySkipped','replaySkipped']])
    vector(s,key,20).forEach((v,i)=>totals.stages[i][field]+=v);
   if(s.closed!==true&&Number.isInteger(s.pendingStage)&&s.pendingStage>0&&s.pendingStage<=20)totals.stages[s.pendingStage-1].unconfirmed++;
  }
  for(let i=0;i<11;i++){
   const row=totals.tutorial[i], bit=1<<i;
   if(completed&bit){
    row.completedReports++;
    if(started&bit)row.alreadyCompletedReports++;
    else {
     row.newlyCompletedReports++;
     if(stepSeconds[i]>0)times[i].push(stepSeconds[i]);
    }
   }else if(i===0||(completed&(bit>>1)))row.notConfirmedAfterPrevious++;
  }
 }
 totals.averageFps=totals.frameSeconds>0?totals.frames/totals.frameSeconds:0;
 for(let i=0;i<11;i++){totals.tutorial[i].timedReports=times[i].length;totals.tutorial[i].medianObservedSeconds=median(times[i]);}
 return totals;
}
if(process.argv[1]&&resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 if(process.argv.length<3){console.error('Usage: node Client/tools/summarize-alpha-playtest.mjs <report.json> [...]');process.exit(1);}
 try{
  const reports=process.argv.slice(2).map(p=>{if(statSync(p).size>4*1024*1024)throw Error('Report too large');return JSON.parse(readFileSync(p,'utf8'));});
  console.log(JSON.stringify(summarize(reports),null,2));
 }catch{console.error('Could not read a valid Alpha report. No source data was exported.');process.exit(1);}
}
