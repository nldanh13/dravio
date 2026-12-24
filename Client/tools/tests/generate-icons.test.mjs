import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import path from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

const tool = path.join(path.dirname(fileURLToPath(import.meta.url)), '../generate-icons.mjs');

test('hình trứng, vật phẩm và trang bị khớp với công cụ vẽ', () => {
  assert.match(execFileSync(process.execPath, [tool], { encoding: 'utf8' }), /OK/);
});
