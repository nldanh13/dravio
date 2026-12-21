import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';

test('Addressable FBX uses the same trusted approval as Resources and cannot shadow it', t => {
  const root = mkdtempSync(join(tmpdir(), 'dravio-dragon-art-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const tools = join(root, 'tools');
  mkdirSync(tools);
  for (const file of ['check-skins.mjs', 'skin-slots.json'])
    copyFileSync(new URL('../' + file, import.meta.url), join(tools, file));
  const assets = join(root, 'Assets', '_Project');
  const skin = join(assets, 'Resources', 'Skins', 'artist');
  const pack = join(assets, 'AddressableModels', 'artist');
  for (const dir of [skin, pack]) mkdirSync(dir, { recursive: true });
  const slot = 'model.dragon.FAM_001', file = slot + '.fbx', content = 'fixture';
  const hash = createHash('sha256').update(content).digest('hex');
  const approve = tris => writeFileSync(join(skin, 'skin.txt'),
    `approve ${slot} = sha256:${hash} tris:${tris} by:qa on:2026-12-21\n`);
  const check = () => spawnSync(process.execPath, [join(tools, 'check-skins.mjs')], { encoding: 'utf8' });
  writeFileSync(join(pack, file), content);
  writeFileSync(join(skin, 'skin.txt'), '');
  assert.match(check().stderr, /chưa được duyệt/);
  approve(4501);
  assert.match(check().stderr, /vượt ngân sách/);
  approve(120);
  assert.equal(check().status, 0);
  writeFileSync(join(pack, file), content + 'tampered');
  assert.match(check().stderr, /đã đổi/);
  writeFileSync(join(skin, file), content);
  assert.match(check().stderr, /trùng giữa Resources/);
  rmSync(join(pack, file));
  assert.equal(check().status, 0);
});
