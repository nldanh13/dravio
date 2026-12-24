import assert from 'node:assert/strict';
import { join } from 'node:path';
import test from 'node:test';
import { androidTrial, checkResume, stopCount } from '../android-trial.mjs';

test('P1 mới và chơi tiếp dùng cùng đảo riêng, không thừa hưởng tùy chọn mở rộng', () => {
  const first = androidTrial('Client', ['--p1', '--new', '--shots', 'anh']);
  const resume = androidTrial('Client', ['--p1']);
  assert.equal(first.saves, join('Client', '.godot', 'phone-island-p1'));
  assert.equal(first.new, true);
  assert.equal(first.shots, 'anh');
  assert.equal(resume.saves, first.saves);
  assert.ok(!resume.new);
  for (const run of [first, resume]) assert.deepEqual(run.serverOptions, { features: [] });
});

test('đường chạy thường giữ thư mục cũ, cờ sai dừng trước khi chạy adb', () => {
  const normal = androidTrial('Client', []);
  assert.equal(normal.saves, join('Client', '.godot', 'phone-island'));
  assert.deepEqual(normal.serverOptions, {});
  assert.throws(() => androidTrial('Client', ['--p11']), { code: 'ERR_PARSE_ARGS_UNKNOWN_OPTION' });
});

test('không báo nối lại thành công nếu thiếu OnStop hoặc game khởi động lại', () => {
  const old = 'OnStop: GodotFragment\nOnResume: GodotFragment\n';
  assert.equal(stopCount(old), 1);
  assert.equal(stopCount(old + 'OnPause: GodotFragment'), stopCount(old));
  assert.equal(stopCount(old + 'OnStop: GodotFragment'), 2);
  assert.throws(() => checkResume('71', '71', 0), /xuống nền/);
  assert.throws(() => checkResume('71', '82', 1), /khởi động lại/);
  assert.doesNotThrow(() => checkResume('71', '71', 2));
});
