import assert from 'node:assert/strict';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { androidTrial, checkResume, installTrial, stopCount } from '../android-trial.mjs';

function trialSaves(t) {
  const root = mkdtempSync(join(tmpdir(), 'android-trial-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const p1 = androidTrial(root, ['--new', '--p1']);
  const normal = androidTrial(root, []);
  for (const { saves } of [p1, normal]) {
    mkdirSync(saves, { recursive: true });
    writeFileSync(join(saves, 'progress'), 'before');
  }
  return { normal, p1 };
}

test('lỗi cài APK hoặc lỗi đặt lại điện thoại giữ nguyên đảo thử', t => {
  const { p1 } = trialSaves(t);
  const progress = () => readFileSync(join(p1.saves, 'progress'), 'utf8');
  assert.throws(() => installTrial(p1, 'test.apk', () => { throw Error('no device'); }), /no device/);
  assert.equal(progress(), 'before');
  assert.throws(() => installTrial(p1, 'test.apk', command => command === 'install' ? 'Success' : 'Failed'),
    /Chưa đặt lại/);
  assert.equal(progress(), 'before');
});

test('chơi tiếp giữ cả hai đảo, tạo mới chỉ đặt lại đảo đã chọn sau khi điện thoại xác nhận', t => {
  const { normal, p1 } = trialSaves(t);
  const calls = [];
  const adb = (...args) => {
    assert.ok(existsSync(p1.saves));
    calls.push(args);
    return Buffer.from('Success\r\n');
  };
  installTrial(normal, 'test.apk', adb);
  assert.deepEqual(calls, [['install', '-r', 'test.apk']]);
  assert.ok(existsSync(normal.saves));
  installTrial(p1, 'test.apk', adb);
  assert.deepEqual(calls.slice(1), [['install', '-r', 'test.apk'], ['shell', 'pm', 'clear', 'com.dravio.game']]);
  assert.equal(existsSync(p1.saves), false);
  assert.equal(readFileSync(join(normal.saves, 'progress'), 'utf8'), 'before');
});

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
