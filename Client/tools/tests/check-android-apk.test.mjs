import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { checkPackage, fileErrors, loadAlignment, loadPolicy, parsePermissions, permissionErrors } from '../check-android-apk.mjs';

const policy = loadPolicy();

test('chỉ đọc quyền được yêu cầu', () => {
  const found = parsePermissions(`package: com.wingstolight.game
uses-permission: name='android.permission.INTERNET'
permission: com.wingstolight.game.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION
uses-permission: name='com.wingstolight.game.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION'
`);
  assert.deepEqual(found, ['android.permission.INTERNET', 'com.wingstolight.game.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION']);
  assert.deepEqual(permissionErrors(found, policy), []);
});

test('quyền lạ và quyền bị cấm đều chặn bản xuất', () => {
  assert.equal(permissionErrors(['android.permission.READ_PHONE_STATE', 'com.example.C2D'], policy).length, 2);
});

test('danh sách quyền không tự mâu thuẫn', () => {
  for (const permission of policy.allowed) assert.ok(!Object.hasOwn(policy.always_denied, permission), permission);
});

test('chặn tệp test và kiến trúc thừa', () => {
  const good = ['lib/arm64-v8a/libgodot_android.so', 'assets/data/strings.json'];
  assert.deepEqual(fileErrors(good), []);
  assert.equal(fileErrors([...good, 'assets/tests/ui_walk.gdc', 'lib/x86_64/libgodot_android.so']).length, 2);
  assert.equal(fileErrors([]).length, 2);
});

function library(alignments) {
  const elf = Buffer.alloc(64 + 56 * alignments.length);
  elf.write('\x7fELF\x02\x01', 'latin1');
  elf.writeBigUInt64LE(64n, 32);
  elf.writeUInt16LE(56, 54);
  elf.writeUInt16LE(alignments.length, 56);
  for (const [i, alignment] of alignments.entries()) {
    elf.writeUInt32LE(1, 64 + i * 56);
    elf.writeBigUInt64LE(alignment, 64 + i * 56 + 48);
  }
  return elf;
}

test('đọc căn lề PT_LOAD nhỏ nhất', () => {
  assert.equal(loadAlignment(library([16384n, 4096n])), 4096);
});

test('không tính thiếu PT_LOAD là đủ căn lề 16 KiB', () => {
  assert.equal(loadAlignment(library([])), null);
  const noLoad = library([16384n]);
  noLoad.writeUInt32LE(2, 64);
  assert.equal(loadAlignment(noLoad), null);
});

test('không đọc căn lề từ tệp sai dạng hoặc bảng đoạn bị cắt', () => {
  const elf = library([16384n]);
  for (const byte of [0, 4, 5, 32, 54]) {
    const invalid = Buffer.from(elf);
    invalid[byte] = 0;
    assert.equal(loadAlignment(invalid), null);
  }
  assert.equal(loadAlignment(elf.subarray(0, 40)), null);
  assert.equal(loadAlignment(elf.subarray(0, -1)), null);
});

test('Windows đọc gói Android bằng công cụ hệ thống khi thiếu unzip', { skip: process.platform !== 'win32' }, t => {
  const folder = mkdtempSync(join(tmpdir(), 'Wings test '));
  t.after(() => rmSync(folder, { recursive: true, force: true }));
  const bundle = join(folder, 'bản thử.aab');
  const lib = 'base/lib/arm64-v8a/libgodot_android.so';
  mkdirSync(join(folder, 'base/lib/arm64-v8a'), { recursive: true });
  mkdirSync(join(folder, 'base/assets/data'), { recursive: true });
  writeFileSync(join(folder, 'base/assets/data/strings.json'), '{}');
  const system = join(process.env.SystemRoot, 'System32');
  const original = process.env.PATH;
  t.after(() => { process.env.PATH = original; });
  process.env.PATH = system;
  for (const alignment of [16384n, 4096n, null]) {
    writeFileSync(join(folder, lib), alignment === null ? Buffer.alloc(64) : library([16384n, alignment]));
    writeFileSync(bundle, execFileSync(join(system, 'tar.exe'), ['--format', 'zip', '-cf', '-', 'base'], { cwd: folder }));
    const errors = checkPackage(bundle);
    if (alignment === null) assert.deepEqual(errors, [lib + ': không đọc được căn lề PT_LOAD của ELF 64-bit']);
    else if (alignment === 16384n) assert.deepEqual(errors, []);
    else assert.deepEqual(errors, [lib + ': căn 4096 byte, Google Play cần 16 KiB']);
  }
});
