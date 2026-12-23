import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(new URL('../../Assets/_Project/'+p,import.meta.url),'utf8');
test('Telemetry is explicit Alpha only, local only, and subscribes/unsubscribes',()=>{
 const source=read('UI/Navigation/AlphaPlaytestTelemetry.cs');
 assert.match(source,/#if DRAVIO_ALPHA_PLAYTEST \|\| UNITY_EDITOR/);
 assert.match(source,/Environment.GetEnvironmentVariable\("DRAVIO_ALPHA_P1"\) == "1"/);
 assert.match(source,/Application.logMessageReceived \+= OnLog/);
 assert.match(source,/Application.logMessageReceived -= OnLog/);
 assert.match(source,/_writer.Enqueue\(/);
 assert.match(source,/alpha-playtest-report\.json/);
 assert.doesNotMatch(source,/UnityWebRequest|HttpClient|WebSocket|Upload|PlayerPrefs|PlayerId|RequestId|SystemInfo.deviceUniqueIdentifier/);
 assert.doesNotMatch(source,/\.WriteAllText\([^;]*(condition|stackTrace)/);
 const editor=read('Editor/DravioDesktop.cs');
 assert.match(editor,/extraScriptingDefines = alpha \? new\[\] \{ Alpha, "DRAVIO_ALPHA_PLAYTEST" \} : null/);
 assert.match(editor,/Do not persist Alpha defines/);
});
test('Only terminal campaign receipt records actions; replay skip is separate',()=>{
 const bus=read('UI/Navigation/CommandBus.Campaign.cs');
 assert.match(bus,/AlphaPlaytestTelemetry\.Sent\(endpoint, target\)/);
 assert.match(bus,/AlphaPlaytestTelemetry\.Receipt\(_write.Endpoint, reply.Receipt, island\)/);
 const source=read('UI/Navigation/AlphaPlaytestTelemetry.cs');
 assert.match(source,/receipt == null \|\| receipt.Pending/);
 assert.match(source,/if \(!receipt.Accepted\) return/);
 assert.match(read('UI/Screens/BattleReplayScreen.cs'),/!_archived && _outcome != null && _tick < ReplayPresenter.EndTick\(_outcome\)/);
});
import {summarize} from '../summarize-alpha-playtest.mjs';
test('Offline aggregation excludes Editor, does not count unconfirmed as defeats',()=>{
 const one={schema:1, platformCode:1, closed:false, tutorialAtStart:1, tutorialCompleted:3,
  tutorialSeconds:[0,5],frames:60,frameSeconds:2,minFps:20,pendingStage:1,pveWins:[1],exceptions:[1]};
 const r=summarize([{schema:1,sessions:[one,{...one,platformCode:3}]}]);
 assert.equal(r.reports,1);assert.equal(r.sessions,1);assert.equal(r.averageFps,30);
 assert.equal(r.tutorial[1].completedReports,1);assert.equal(r.tutorial[1].medianObservedSeconds,5);
 assert.equal(r.stages[0].wins,1);assert.equal(r.stages[0].losses,0);assert.equal(r.stages[0].unconfirmed,1);
 assert.equal(r.exceptionCounts[0],1);
});

import {readReports,formatReport} from '../summarize-playtest.mjs';
import {mkdtempSync,writeFileSync,rmSync,mkdirSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
const session=(overrides={})=>({
 schema:1,platformCode:1,closed:true,tutorialAtStart:1,tutorialCompleted:3,pendingStage:0,
 activeSeconds:120,frameSeconds:120,frames:3600,minFps:15,peakUnityReservedBytes:104857600,
 peakProcessWorkingSetBytes:209715200,harvests:1,builds:0,upgrades:0,feeds:0,gcCollections:1,
 missingLocalizationLookups:0,ioFailures:0,resolutionChanges:0,tutorialSeconds:[0,10,...Array(9).fill(0)],
 pveWins:[1,...Array(19).fill(0)],pveLosses:Array(20).fill(0),pveUnconfirmed:Array(20).fill(0),
 replaySkipped:Array(20).fill(0),exceptions:[2,0,0,0,0,0],resolutionSeconds:[120,0,0,0],...overrides
});
test('Folder report: duplicate, malformed, Editor exclusion, Android, 7-day estimate, no raw input',()=>{
 const dir=mkdtempSync(join(tmpdir(),'dravio-alpha-'));
 try{
  const a={schema:1,sessions:[session(),session({platformCode:3})]};
  const b={schema:1,sessions:[session({platformCode:2,tutorialCompleted:1,closed:false,pendingStage:1,
   pveWins:Array(20).fill(0),pveLosses:[1,...Array(19).fill(0)],peakProcessWorkingSetBytes:0})]};
  writeFileSync(join(dir,'a.json'),JSON.stringify(a));
  writeFileSync(join(dir,'duplicate.json'),JSON.stringify(a,null,2));
  writeFileSync(join(dir,'b.json'),JSON.stringify(b));
  writeFileSync(join(dir,'PRIVATE_TOKEN.json'),JSON.stringify({schema:1,sessions:[session({activeSeconds:-1})],secret:'PRIVATE_TOKEN'}));
  writeFileSync(join(dir,'notes.txt'),'not a report');
  mkdirSync(join(dir,'nested'));
  const r=readReports(dir);assert.equal(r.duplicates,1);assert.equal(r.rejected,1);
  const t=summarize(r.reports);assert.equal(t.reports,2);assert.equal(t.sessions,2);
  assert.deepEqual(t.platformSessions,{windows:1,android:1});
  assert.equal(t.tutorial[1].completedReports,1);assert.equal(t.tutorial[1].notConfirmedAfterPrevious,1);
  assert.equal(t.tutorial[1].medianObservedSeconds,10);assert.equal(t.tutorial[1].timedReports,1);
  assert.equal(t.stages[0].wins,1);assert.equal(t.stages[0].losses,1);assert.equal(t.stages[0].unconfirmed,1);
  assert.equal(t.averageFps,30);assert.equal(t.lowestObservedFps,15);
  const out=formatReport(t,{days:7,duplicates:r.duplicates,rejected:r.rejected});
  assert.match(out,/bước 2, 3 \(1 báo cáo\)/);assert.match(out,/Trung vị lâu nhất: bước 2 \(10 giây\)/);
  assert.match(out,/Phiên \/ người \/ ngày/);assert.match(out,/100 MiB/);
  assert.doesNotMatch(out,/PRIVATE_TOKEN|duplicate\.json/);
  const cli=spawnSync(process.execPath,[fileURLToPath(new URL('../summarize-playtest.mjs',import.meta.url)),dir],{encoding:'utf8'});
  assert.equal(cli.status,1);assert.doesNotMatch(cli.stdout+cli.stderr,/PRIVATE_TOKEN/);
  rmSync(join(dir,'PRIVATE_TOKEN.json'));
  assert.equal(spawnSync(process.execPath,[fileURLToPath(new URL('../summarize-playtest.mjs',import.meta.url)),dir]).status,0);
 }finally{rmSync(dir,{recursive:true,force:true});}
});
test('No timing or PvE sample is not reported as zero percent',()=>{
 const t=summarize([{schema:1,sessions:[session({tutorialAtStart:2047,tutorialCompleted:2047,
  pveWins:Array(20).fill(0),tutorialSeconds:Array(11).fill(0)})]}]);
 assert.equal(t.tutorial[0].alreadyCompletedReports,1);assert.equal(t.tutorial[0].timedReports,0);
 assert.match(formatReport(t),/Chưa đủ mẫu thời gian/);
 assert.match(formatReport(t),/\| 001 \| 0 \| 0 \(—\)/);
});
test('Alpha build guards, explicit P1 worker, pseudo locale and QA isolation',()=>{
 const desktop=read('Editor/DravioDesktop.cs'), android=read('Editor/AndroidTrialBuild.cs');
 assert.match(desktop,/ValidateAlphaRelease\(NamedBuildTarget\.Standalone, report\.summary\.options\)/);
 assert.match(android,/ValidateAlphaRelease\(NamedBuildTarget\.Android, BuildOptions\.None\)/);
 assert.match(desktop,/define\.StartsWith\("DRAVIO_", StringComparison\.Ordinal\)/);
 assert.match(desktop,/Directory\.GetFileSystemEntries\(output\)\.Length != 0/);
 assert.match(desktop,/!alpha && File\.Exists\(Enabled\)/);
 assert.match(desktop,/alpha\s*\? "Không chuẩn bị được máy chủ Alpha/);
 assert.match(android,/new\[\] \{ "DRAVIO_ANDROID_STAGING", "DRAVIO_ALPHA_P1", "DRAVIO_ALPHA_PLAYTEST" \}/);
 assert.match(android,/RealmInvitePolicy\.StagingEndpoints\(Environment\.GetEnvironmentVariable\("DRAVIO_ANDROID_STAGING_ORIGINS"\)\)/);
 assert.match(read('UI/Navigation/IslandConnection.cs'),/_p1Only \? "--island-p1 " : "--island "/);
 assert.match(read('UI/Navigation/IslandConnection.cs'),/name\.StartsWith\("DRAVIO_", StringComparison\.OrdinalIgnoreCase\)/);
 assert.match(read('UI/Navigation/IslandConnection.cs'),/_p1Only && reply\.Error == null && !IsP1\(reply\)/);
 assert.match(read('Core/Text/EditorPseudoLocale.cs'),/^#if UNITY_EDITOR\n/);
 assert.match(read('Core/Text/Loc.cs'),/#if UNITY_EDITOR\s+if \(EditorPseudoLocale\.Enabled\)/);
 assert.match(read('App/QaBugReporter.cs'),/^#if UNITY_EDITOR \|\| DEBUG \|\| DRAVIO_QA\n/);
 const telemetry=read('UI/Navigation/AlphaPlaytestTelemetry.cs');
 assert.match(telemetry,/if \(!_bound \|\| string\.IsNullOrEmpty\(_folder\)\) return/);
 assert.match(telemetry,/#if UNITY_ANDROID && !UNITY_EDITOR\s+if \(paused\) \{ Save\(true\)/);
});
