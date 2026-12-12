// Compile the two engine-free Unity asmdefs as separate assemblies.
// The ordinary .NET tests source-link them into one assembly, which masks
// illegal internal-member access between Core and Domain. This is a C#
// accessibility regression check, not a substitute for Unity compilation.
import assert from 'node:assert/strict';
import {mkdtempSync, mkdirSync, readFileSync, writeFileSync, rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join, resolve, dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {execFileSync} from 'node:child_process';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../Assets/_Project');
const read = name => JSON.parse(readFileSync(join(root, name, 'Dravio.' + name + '.asmdef'), 'utf8'));
assert.deepEqual(read('Core').references, []);
assert.deepEqual(read('Domain').references, ['Dravio.Core']);
assert.equal(read('Core').noEngineReferences, true);
assert.equal(read('Domain').noEngineReferences, true);
const xml = s => s.replaceAll('&', '&amp;').replaceAll('"', '&quot;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
const temp = mkdtempSync(join(tmpdir(), 'dravio-asmdef-'));
try {
  for (const name of ['Core', 'Domain']) {
    const dir = join(temp, name);
    mkdirSync(dir);
    const sources = xml(join(root, name, '**', '*.cs'));
    const reference = name === 'Domain' ? '<ProjectReference Include="../Core/Dravio.Core.csproj" />' : '';
    const project = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>' +
      '<TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion>' +
      '<Nullable>disable</Nullable><EnableDefaultCompileItems>false</EnableDefaultCompileItems>' +
      '</PropertyGroup><ItemGroup><Compile Include="' + sources + '" />' +
      reference + '</ItemGroup></Project>';
    writeFileSync(join(dir, 'Dravio.' + name + '.csproj'), project);
  }
  execFileSync('dotnet', ['build', join(temp, 'Domain', 'Dravio.Domain.csproj'), '--nologo', '--verbosity', 'quiet'], {stdio: 'inherit', cwd: temp});
  console.log(JSON.stringify({status: 'PASS', check: 'Core/Domain separate assembly compilation', unity_editor_compile: false}));
} finally {
  rmSync(temp, {recursive: true, force: true});
}
