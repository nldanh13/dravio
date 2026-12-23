import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import test from 'node:test';
import { checkToolchain } from '../check-toolchain.mjs';

test('báo lệch phiên bản, bước Unity, C# trong client và tệp Unity', t => {
  const root = mkdtempSync(join(tmpdir(), 'dravio-toolchain-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const write = (path, text) => { mkdirSync(dirname(join(root, path)), { recursive: true }); writeFileSync(join(root, path), text); };
  write('toolchain.json', '{"godot":"4.8-stable","godotEdition":"standard","node":"22","dotnet":"8.0.x","dotnetSdkFloor":"8.0.100"}');
  write('global.json', '{"sdk":{"version":"8.0.100"}}');
  write('Client/project.godot', 'config/features=PackedStringArray("4.8", "GL Compatibility")\n');
  write('.github/workflows/a.yml', "GODOT_VERSION: 4.8-stable\nnode-version: '22'\ndotnet-version: '8.0.x'\n");
  assert.deepEqual(checkToolchain(root, ['Client/main.gd', 'Backend/A.cs']), []);

  write('global.json', '{"sdk":{"version":"9.0.100"}}');
  write('Client/project.godot', 'config/features=PackedStringArray("4.7", "C#")\n');
  write('.github/workflows/a.yml', 'GODOT_VERSION: 4.7-stable\nnode-version: 20\nuses: game-ci/unity-test-runner@v4\n');
  assert.equal(checkToolchain(root, ['Client/A.cs', 'Client/icon.png.meta']).length, 8);
});
