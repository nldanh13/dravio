import assert from 'node:assert/strict';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { TrialError, adbError, androidTrial, checkIslandFrames, checkResume, flatShare, installTrial, launchTrial, pickPhone, stopCount, trialLog, typeTrialField } from '../android-trial.mjs';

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

test('điện thoại chặn pm clear hoặc bản cũ khác khóa thì gỡ rồi cài lại, chỉ sau đó mới xóa đảo cũ', t => {
  const blocked = { stderr: 'java.lang.SecurityException: CLEAR_APP_USER_DATA' };
  const otherKey = { stderr: 'Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE: signatures do not match]' };
  for (const [refused, error] of [['shell pm clear com.wingstolight.game', blocked], ['install -r test.apk', otherKey]]) {
    const { normal, p1 } = trialSaves(t);
    const calls = [];
    const adb = (...args) => {
      assert.ok(existsSync(p1.saves));
      calls.push(args.join(' '));
      if (calls.at(-1) === refused) throw adbError(error);
      return Buffer.from('Success\n');
    };
    installTrial(p1, 'test.apk', adb);
    assert.deepEqual(calls.slice(-2), ['uninstall com.wingstolight.game', 'install test.apk']);
    assert.equal(existsSync(p1.saves), false);
    if (error === otherKey) assert.throws(() => installTrial(normal, 'test.apk', () => { throw adbError(error); }), /khóa khác/);
    assert.ok(existsSync(normal.saves));
  }
});

test('lỗi adb thường gặp báo ngắn, không kèm lệnh đã chạy', () => {
  const failed = stderr => adbError(Object.assign(Error('Command failed: adb shell input text invite-123'), { stderr: Buffer.from(stderr) }));
  for (const [stderr, message] of [
    ['adb.exe: no devices/emulators found', /Chưa thấy điện thoại/],
    ['adb: device unauthorized.', /bấm Cho phép/],
    ['adb: more than one device/emulator', /ANDROID_SERIAL/],
    ['java.lang.SecurityException: INJECT_EVENTS', /Tắt giám sát quyền/],
  ]) {
    const error = failed(stderr);
    assert.ok(error instanceof TrialError);
    assert.match(error.message, message);
  }
  assert.match(adbError(Object.assign(Error(), { code: 'ENOENT' })).message, /platform-tools/);
  const unknown = failed('lạ');
  assert.ok(!(unknown instanceof TrialError) && !unknown.stack.includes('invite-123'));
});

test('một điện thoại nối hai đường thì tự chọn, hai điện thoại khác nhau thì hỏi lại', () => {
  const wifi = '192.168.0.9:40513', found = 'adb-A1-x (2)._adb-tls-connect._tcp';
  const pick = (rows, serial = () => 'A1') => pickPhone((...args) => Buffer.from(args[0] === 'devices'
    ? ['List of devices attached', ...rows.map(row => row.join('\t')), '', ''].join('\r\n') : serial(args[1]) + '\r\n'));
  assert.equal(pick([]), undefined);
  assert.equal(pick([[wifi, 'device']]), undefined);
  assert.equal(pick([[found, 'device'], [wifi, 'device']]), found);
  assert.equal(pick([[wifi, 'device'], ['A1', 'device']]), 'A1');
  assert.equal(pick([['192.168.0.9:38353', 'offline'], [wifi, 'device']]), wifi);
  assert.throws(() => pick([[wifi, 'device'], ['B2', 'device']], name => name), /nhiều điện thoại/);
});

test('máy chặn monkey thì mở game bằng am start, không mở được thì báo lại', () => {
  const calls = [];
  const phone = answer => (...args) => {
    calls.push(args.slice(1, 3).join(' '));
    if (args[1] === 'monkey') throw Error('SecurityException');
    return Buffer.from(args[1] === 'cmd' ? answer : 'Starting: Intent');
  };
  assert.equal(launchTrial(phone('priority=0\ncom.wingstolight.game/com.godot.game.GodotAppLauncher\n')), true);
  assert.deepEqual(calls, ['monkey -p', 'cmd package', 'am start']);
  assert.equal(launchTrial(phone('No activity found')), false);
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
  assert.deepEqual(calls.slice(1), [['install', '-r', 'test.apk'], ['shell', 'pm', 'clear', 'com.wingstolight.game']]);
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

test('lỗi nhập liệu không in lại lệnh adb chứa mã mời', () => {
  const sent = [];
  typeTrialField((...args) => sent.push(args), 'invite-123');
  assert.deepEqual(sent, [['shell', 'input', 'text', 'invite-123']]);
  const failed = (...args) => { throw Error('adb ' + args.join(' ')); };
  assert.throws(() => typeTrialField(failed, 'invite-123'), err =>
    err.message.includes('Không nhập được') && !err.stack.includes('invite-123'));
});

test('báo cáo chỉ giữ nhật ký game trong lượt thử và che mã mời cả ở dòng lỗi', () => {
  const line = (pid, text) => `12-24 20:13:02.112  ${pid}  307 I ${text}`;
  const log = [
    line(71, 'ActivityManager: Start proc 333:com.wingstolight.game/u0a1'),
    line(333, 'Godot: SCRIPT ERROR cũ'),
    line(33, 'WingsToLightTrial: run-1'),
    line(222, 'godot: ứng dụng khác'),
    line(71, 'ActivityManager: Start proc 333:com.wingstolight.game/u0a1 for activity'),
    line(333, 'godot: SCRIPT ERROR invite-123'),
    line(71, 'ActivityManager: Start proc 333:com.example.other/u0a2'),
    line(333, 'AndroidRuntime: FATAL EXCEPTION của ứng dụng khác dùng lại PID'),
    line(71, 'ActivityManager: Start proc 444:com.wingstolight.game/u0a1 for activity'),
    line(444, 'Godot: OnStop: GodotFragment'),
  ].join('\r\n');
  assert.deepEqual(trialLog(log, 'run-1', 'invite-123', '444'), [
    line(333, 'godot: SCRIPT ERROR <mã mời>'),
    line(444, 'Godot: OnStop: GodotFragment'),
  ]);
  assert.throws(() => trialLog(log, 'missing', 'invite-123', '444'), /mốc/);
  assert.throws(() => trialLog(log, 'run-1', 'invite-123', '222'), /khởi động/);
  assert.throws(() => trialLog(log, 'run-1', 'invite-123', '333'), /khởi động/);
});

test('kiểm tra vùng đảo cả khi vào và khi quay lại dù hai tệp ảnh đều đủ lớn', () => {
  const raw = Buffer.alloc(16 + 970 * 4);
  raw.writeUInt32LE(97);
  raw.writeUInt32LE(10, 4);
  for (let i = 0; i < 970; i++) raw.writeUInt32LE(i, 16 + i * 4);
  const normal = flatShare(raw);
  assert.equal(normal, 0.1);
  raw.fill(0, 16, 16 + 485 * 4);
  const dark = flatShare(raw);
  assert.equal(dark, 0.5);
  assert.throws(() => checkIslandFrames(normal, dark), /4-quay-lai/);
  assert.throws(() => checkIslandFrames(dark, normal), /3-dao/);
  assert.throws(() => checkIslandFrames(normal, NaN), /4-quay-lai/);
  assert.doesNotThrow(() => checkIslandFrames(0.3, normal));
});

test('ảnh rỗng hoặc bị cắt không được tính là ảnh đảo hợp lệ', () => {
  assert.throws(() => flatShare(Buffer.alloc(0)), /screencap/);
  const raw = Buffer.alloc(16);
  assert.throws(() => flatShare(raw), /screencap/);
  raw.writeUInt32LE(640);
  raw.writeUInt32LE(360, 4);
  assert.throws(() => flatShare(raw), /screencap/);
});
