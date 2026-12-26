import assert from 'node:assert/strict';
import test from 'node:test';
import { fileErrors, loadAlignment, loadPolicy, parsePermissions, permissionErrors } from '../check-android-apk.mjs';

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

test('đọc căn lề PT_LOAD nhỏ nhất', () => {
  const elf = Buffer.alloc(64 + 56 * 2);
  elf.writeBigUInt64LE(64n, 32);
  elf.writeUInt16LE(56, 54);
  elf.writeUInt16LE(2, 56);
  for (const [i, alignment] of [16384n, 4096n].entries()) {
    elf.writeUInt32LE(1, 64 + i * 56);
    elf.writeBigUInt64LE(alignment, 64 + i * 56 + 48);
  }
  assert.equal(loadAlignment(elf), 4096);
});
