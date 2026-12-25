import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import fs from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

const tool = path.join(path.dirname(fileURLToPath(import.meta.url)), '../generate-icons.mjs');

test('hình trứng, vật phẩm và trang bị khớp với công cụ vẽ', () => {
  assert.match(execFileSync(process.execPath, [tool], { encoding: 'utf8' }), /OK/);
});

test('bỏ qua CRLF nhưng vẫn phát hiện hình trứng bị sửa', t => {
  const root = fs.mkdtempSync(path.join(tmpdir(), 'dravio-icons-'));
  t.after(() => fs.rmSync(root, { recursive: true, force: true }));
  const source = path.resolve(path.dirname(tool), '../..');
  for (const file of ['Client/tools/generate-icons.mjs', 'Client/data/catalog.json', 'GameData/GCD-1.0/dragons.json']) {
    fs.mkdirSync(path.dirname(path.join(root, file)), { recursive: true });
    fs.copyFileSync(path.join(source, file), path.join(root, file));
  }
  const run = (...args) => spawnSync(process.execPath, ['Client/tools/generate-icons.mjs', ...args], { cwd: root, encoding: 'utf8' });
  assert.equal(run('--write').status, 0);
  const egg = path.join(root, 'Client/assets/icons/egg.DRG_001.svg');
  const crlf = fs.readFileSync(egg, 'utf8').replace(/\r?\n/g, '\r\n');
  fs.writeFileSync(egg, crlf);
  const check = run();
  assert.equal(check.status, 0, check.stderr);
  assert.equal(run('--write').status, 0);
  assert.equal(fs.readFileSync(egg, 'utf8'), crlf, 'không ghi lại hình chỉ vì xuống dòng');

  fs.writeFileSync(egg, crlf.replace('viewBox=', 'wrong='));
  const changed = run();
  assert.equal(changed.status, 1);
  assert.match(changed.stderr, /egg\.DRG_001\.svg/);
});
