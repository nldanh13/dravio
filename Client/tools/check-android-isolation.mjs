// Static guard only. Actual APK/AAB contents and IL2CPP runtime still need device tests.
import assert from 'node:assert/strict';
import {readFileSync, readdirSync} from 'node:fs';
import {dirname, resolve, basename} from 'node:path';
import {fileURLToPath} from 'node:url';
const client = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const assets = resolve(client, 'Assets');
const paths=[];
function walk(dir) {
 for (const entry of readdirSync(dir,{withFileTypes:true})) {
  const p=resolve(dir,entry.name);
  assert.ok(!entry.isSymbolicLink(),'Asset symlink requires explicit review');
  if(entry.isDirectory())walk(p);
  else if(entry.isFile())paths.push(p);
 }
}
walk(assets);
for(const p of paths) {
 const name=basename(p).toLowerCase();
 assert.ok(!['editor-connection.json','dravio.localeditorbridge.dll','serve-local.mjs','local-http-fixture.mjs'].includes(name),'Forbidden fixture asset');
 if(name.endsWith('.json')){
  const s=readFileSync(p,'utf8');
  assert.ok(!(s.includes('disposable_editor_only')&&s.includes('auth_public_key')&&s.includes('password')),'Disposable descriptor in Assets');
 }
}
const read=p=>readFileSync(resolve(assets,'_Project',p),'utf8');
assert.ok(read('App/LocalEditorTransport.cs').startsWith('#if UNITY_EDITOR\n'));
assert.ok(read('App/AndroidBuildTransport.cs').startsWith('#if UNITY_ANDROID && !UNITY_EDITOR\n'));
// Nút báo lỗi QA không được vào bản phát hành: chỉ Editor, Development hoặc define DRAVIO_QA.
assert.ok(read('App/QaBugReporter.cs').startsWith('#if UNITY_EDITOR || DEBUG || DRAVIO_QA\n'));
assert.ok(!/DRAVIO_QA/.test(readFileSync(resolve(client,'ProjectSettings','ProjectSettings.asset'),'utf8')),'DRAVIO_QA must stay a per-build define');
assert.ok(!/GetEnvironmentVariable|editor-connection\.json|Assembly\.Load|FakeServer|FakeIsland/.test(read('App/AndroidBuildTransport.cs')));
assert.ok(read('App/Bootstrap.cs').includes('#elif UNITY_ANDROID && !UNITY_EDITOR\n            BuildAndroid();\n#elif UNITY_EDITOR'));
assert.ok(read('App/Bootstrap.cs').includes('#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING\n            BuildCampaign();'));
const native=read('Plugins/Android/DravioPendingVault.java');
assert.ok(native.includes('Os.rename(tmp.getAbsolutePath(), target.getAbsolutePath())'));
assert.ok(native.includes('out.getFD().sync()') && native.includes('syncDirectory(directory)'));
assert.ok(native.includes('getNoBackupFilesDir()') && native.includes('AndroidKeyStore'));
assert.ok(read('App/AndroidKeystorePendingVault.cs').startsWith('#if UNITY_ANDROID && !UNITY_EDITOR\n'));
assert.ok(read('UI/Dev/DevOverlay.cs').startsWith('#if UNITY_EDITOR\n'));
assert.ok(!/PreviewEnabled\s*=\s*(true|Debug\.isDebugBuild)/.test(read('App/Bootstrap.cs')));
assert.ok(read('Domain/State/WorldCatalog.cs').includes('get => false; set { }'));
assert.ok(read('UI/Theme/Skin.cs').includes('get => false; set { }'));
const build=read('Editor/AndroidTrialBuild.cs');
assert.ok(!paths.some(p => basename(p) === 'AndroidAlphaOrigins.txt'), 'Staging origin asset must be build-only');
assert.ok(build.includes('GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3') && build.includes('MobileTextureSubtarget.ASTC'));
assert.ok(build.includes('qa && staging') && build.includes('DRAVIO_ANDROID_STAGING_ORIGINS'));
assert.ok(build.includes('ScriptingImplementation.IL2CPP') && build.includes('AndroidArchitecture.ARM64'));
assert.ok(read('App/AndroidBuildTransport.cs').includes('IntegrationSafeArea.Current()'));
const pending=read('Core/Network/EncryptedPendingStore.cs');
assert.ok(!/PlayerPrefs|JsonUtility|JsonSerializer|File\.Write/.test(pending));
// IL2CPP stripping guard: state/codec/DTO assemblies are preserved whole.
const linker=read('link.xml');
for(const asm of ['Dravio.Core','Dravio.Domain']){
 assert.ok(new RegExp(`<assembly fullname="${asm.replace('.','\\.')}" preserve="all"/>`).test(linker),'link.xml must preserve '+asm);
 assert.ok(read(asm.slice(7)+'/'+asm+'.asmdef').includes(`"name": "${asm}"`),'link.xml names a missing assembly '+asm);
}
console.log(JSON.stringify({status:'PASS',asset_files:paths.length,android_fixture_isolation:'static-only'}));
