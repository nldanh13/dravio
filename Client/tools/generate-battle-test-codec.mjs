// Test-only projection of the reviewed schema validator. Do not change
// Integration's tutorial allowlist or compile this file into Unity/Android.
import assert from 'node:assert/strict';
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {dirname,resolve,relative,isAbsolute} from 'node:path';
import {fileURLToPath} from 'node:url';
const client=resolve(dirname(fileURLToPath(import.meta.url)),'..');
assert.equal(process.argv.length,3,'Expected one test intermediate output path');
const target=resolve(process.argv[2]);
const under=relative(resolve(client,'DotnetTests','obj'),target);
assert.ok(under&&!under.startsWith('..')&&!isAbsolute(under),'Generated codec must stay in test obj directory');
let source=readFileSync(resolve(client,'Integration','SliceWire','SliceCodec.cs'),'utf8').replace(/\r\n/g,'\n');
function replaceOnce(from,to){
 assert.ok(source.includes(from)&&source.indexOf(from)===source.lastIndexOf(from),'Reviewed codec changed; revisit test projection');
 source=source.replace(from,to);
}
replaceOnce('namespace Dravio.Integration.SliceWire;','namespace Dravio.Tests\n{');
replaceOnce('public sealed class SliceCodec','internal sealed class BattleWireReviewCodec');
replaceOnce('public SliceCodec(byte[] generatedSchema)','public BattleWireReviewCodec(byte[] generatedSchema)');
replaceOnce('public static bool Enabled(string endpoint) => SessionBarrier.IsTutorialEndpoint(endpoint) ||\n        endpoint is "session.bootstrap" or "session.delta" or "session.takeover";',
 'public static bool Enabled(string endpoint) => endpoint == "battle.resolve";');
replaceOnce('if(!SessionBarrier.IsTutorialEndpoint(endpoint))throw Invalid();','if(!Enabled(endpoint))throw Invalid();');
mkdirSync(dirname(target),{recursive:true});
writeFileSync(target,'// Generated for tests only from Integration/SliceWire/SliceCodec.cs.\n'+source+'\n}\n');
