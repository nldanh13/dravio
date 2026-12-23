import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { tmpdir } from 'node:os';
import { checkLicenses, spdxAllowed, fontEmbedding } from './check-licenses.mjs';

// Minimal sfnt with one OS/2 table carrying the given fsType.
function font(fsType) {
  const b = Buffer.alloc(12 + 16 + 16);
  b.writeUInt32BE(0x00010000, 0); b.writeUInt16BE(1, 4);
  b.write('OS/2', 12, 'latin1'); b.writeUInt32BE(28, 20); b.writeUInt32BE(16, 24);
  b.writeUInt16BE(fsType, 28 + 8);
  return b;
}
const policy = () => ({
  code: { allowed: ['MIT', 'Apache-2.0', 'BSD-3-Clause', 'ISC'], denied_pattern: '(?:^|[^A-Z])(?:A?GPL|LGPL|SSPL)' },
  npm_locks: ['Server/package-lock.json'],
  nuget: { NUnit: { license: 'MIT' } },
  unity: { first_party_prefix: 'com.unity.', third_party: {} },
  fonts: { 'Client/Fonts/A.ttf': { license: 'OFL-1.1', license_file: 'OFL-A.txt' } },
  audio: {}, binaries: {}, art_packs: { 'Client/Resources/Skins/v1': { status: 'pending', note: 'x' } },
  assets_scan: ['Client'],
});

test('SPDX expressions: OR needs one allowed option, AND needs all, copyleft is never allowed', () => {
  const allowed = new Set(['MIT', 'Apache-2.0']), denied = /(?:^|[^A-Z])(?:A?GPL|LGPL)/;
  assert.ok(spdxAllowed('MIT', allowed, denied));
  assert.ok(spdxAllowed('(MIT OR Apache-2.0)', allowed, denied));
  assert.ok(!spdxAllowed('MIT AND BSD-4-Clause', allowed, denied));
  assert.ok(!spdxAllowed('(MIT OR GPL-3.0)', allowed, denied));
  assert.ok(!spdxAllowed('AGPL-3.0-only', allowed, denied));
  assert.ok(!spdxAllowed(undefined, allowed, denied));
  assert.equal(fontEmbedding(font(0)), 0);
  assert.equal(fontEmbedding(font(2)), 2);
});

test('flags copyleft npm, unlisted NuGet/Unity packages, restricted fonts, audio without receipt and new art', t => {
  const dir = mkdtempSync(join(tmpdir(), 'dravio-license-qa-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const write = (path, value) => { mkdirSync(dirname(join(dir, path)), { recursive: true }); writeFileSync(join(dir, path), value); };
  write('Server/package-lock.json', JSON.stringify({ packages: { '': {}, 'node_modules/ok': { version: '1.0.0', license: 'MIT' } } }));
  write('Client/Packages/manifest.json', '{"dependencies":{"com.unity.ugui":"2.0.0"}}');
  write('Client/Fonts/A.ttf', font(0));
  write('Client/Fonts/OFL-A.txt', 'This Font Software is licensed under the SIL Open Font License, Version 1.1.');
  write('Client/Resources/Skins/v1/icon.png', 'png');
  write('Tests/T.csproj', '<PackageReference Include="NUnit" Version="3" />');
  let result = checkLicenses(dir, policy());
  assert.deepEqual(result.errors, []);
  assert.equal(result.pending.length, 1);

  write('Server/package-lock.json', JSON.stringify({ packages: { 'node_modules/bad': { version: '2.0.0', license: 'AGPL-3.0' }, 'node_modules/none': { version: '1.0.0' } } }));
  write('Client/Packages/manifest.json', '{"dependencies":{"com.vendor.sdk":"1.0.0"}}');
  write('Tests/T.csproj', '<PackageReference Include="Mystery.Lib" Version="1" />');
  write('Client/Fonts/A.ttf', font(2));
  write('Client/Fonts/B.otf', font(0));
  write('Client/Audio/hit.wav', 'riff');
  write('Client/Plugins/vendor.aar', 'zip');
  write('Client/Resources/Skins/v2/icon.png', 'png');
  result = checkLicenses(dir, policy());
  const text = result.errors.join('\n');
  for (const marker of ['bad@2.0.0 license AGPL-3.0', 'none@1.0.0 license missing', 'com.vendor.sdk', 'Mystery.Lib',
    'A.ttf: embedding restricted', 'B.otf: font not in license policy', 'hit.wav: audio needs', 'vendor.aar: bundled binary', 'Skins/v2: art pack not'])
    assert.ok(text.includes(marker), marker + '\n' + text);
});
