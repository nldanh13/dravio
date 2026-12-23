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
