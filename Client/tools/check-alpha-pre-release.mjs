// Aggregate static baseline validation. Not a proof of Unity/device readiness.
import {spawnSync} from 'node:child_process';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root=resolve(dirname(fileURLToPath(import.meta.url)),'../..');
const commands=[
 ['GameData/check-all.mjs'],
 ['GameData/check-release-readiness.mjs'],
 ...['check-toolchain','check-asset-imports','check-localization-lqa','check-runtime-hygiene','check-player-io','check-ui-lifetime','check-culture','check-unity-api','check-unity6-compat','check-assembly-boundaries','check-android-isolation','check-android-permissions'].map(x=>['Client/tools/'+x+'.mjs']),
 ['--test','Client/tools/tests/alpha-playtest.test.mjs','Client/tools/tests/painted-surfaces.test.mjs'],
];
let fail=0;
for(const args of commands){
 console.log('\n> node '+args.join(' '));
 const r=spawnSync(process.execPath,args,{cwd:root,stdio:'inherit'});
 if(r.status!==0){fail++;console.error('FAILED: '+args.join(' '));}
}
if(process.argv.includes('--dotnet')){
 const args=['run','--project','Backend/IslandServer.Tests/Dravio.IslandServer.Tests.csproj','-c','Release'];
 console.log('\n> dotnet '+args.join(' '));
 const r=spawnSync('dotnet',args,{cwd:root,stdio:'inherit'});
 if(r.status!==0){fail++;console.error(r.error?.message??'IslandServer tests failed');}
}
console.log(JSON.stringify({staticChecks:commands.length,failed:fail,dotnetRequested:process.argv.includes('--dotnet'),runtimeApproval:false}));
process.exitCode=fail?1:0;
