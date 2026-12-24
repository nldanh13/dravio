// Chơi bản APK trên điện thoại cắm USB (hoặc máy ảo) với máy chủ trên máy tính này.
//   node Client/tools/play-android.mjs --new           lần đầu: cài APK, tạo đảo mới, tự điền địa chỉ và mã mời
//   node Client/tools/play-android.mjs                 chơi tiếp đảo cũ
//   node Client/tools/play-android.mjs --p1            dùng đảo thử P1 riêng, không mở tính năng mở rộng
//   node Client/tools/play-android.mjs --new --shots anh/   chụp ảnh rồi thoát; lỗi nếu game không vào được đảo
// Cần adb, đã bật Gỡ lỗi USB, và Client/build/Dravio.apk từ build-android.mjs. Điện thoại nối máy chủ qua cáp USB, không mở cổng ra mạng.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { setTimeout as wait } from 'node:timers/promises';
import { androidTrial, checkResume, stopCount } from './android-trial.mjs';
import { clientRoot, startServer } from './local-server.mjs';

const options = androidTrial(clientRoot, process.argv.slice(2));
const APP = 'com.dravio.game';
const PHONE_PORT = 2567;
const TAB = '61', ENTER = '66';
const adb = (...args) => execFileSync('adb', args, { maxBuffer: 1 << 27 });
const shell = (...args) => adb('shell', ...args).toString().trim();
const key = async code => {
  shell('input', 'keyevent', code);
  await wait(400);
};

const apk = join(clientRoot, 'build/Dravio.apk');
if (!existsSync(apk)) throw Error('Chưa có APK. Chạy: node Client/tools/build-android.mjs');
const { saves } = options;
if (options.new) rmSync(saves, { recursive: true, force: true });
adb('install', '-r', apk);
if (options.new) shell('pm', 'clear', APP);

const server = await startServer(saves, options.serverOptions);
try {
  adb('reverse', `tcp:${PHONE_PORT}`, `tcp:${server.port}`);
  if (options.shots) await waitForSettledPhone();
  adb('logcat', '-c');
  shell('monkey', '-p', APP, '-c', 'android.intent.category.LAUNCHER', '1');
  if (options.new) {
    await waitForKeyboard();
    await shoot('1-khoi-dong');
    // Ô địa chỉ được chọn sẵn, Tab sang ô mã mời rồi tới nút Bắt đầu.
    for (const text of [`http://127.0.0.1:${PHONE_PORT}`, server.token]) {
      shell('input', 'text', text);
      await wait(1500);
      await key(TAB);
    }
    await shoot('2-ma-moi');
    await key(ENTER);
  }
  if (options.shots) {
    const entered = await until(90, () => existsSync(join(saves, 'island')));
    console.log(entered ? `Vào đảo sau ${entered} giây` : 'Chưa vào đảo sau 90 giây');
    await wait(30000);
    await shoot('3-dao');
    const flat = flatShare();
    // Xuống nền rồi quay lại: game phải còn sống và nối lại được.
    const before = shell('pidof', APP);
    const stops = () => stopCount(adb('logcat', '-d', '--pid=' + before).toString());
    const previousStops = stops();
    await key('3');
    // Mở lại khi hệ thống còn đang cất cửa sổ thì vùng vẽ mới bị hủy theo cửa sổ cũ và màn đen. Máy ảo mất 5–8 giây cho bước này.
    const stopped = await until(30, () => stops() > previousStops);
    console.log(stopped ? `Game xuống nền sau ${stopped} giây` : 'Game chưa xuống nền hẳn sau 30 giây');
    shell('monkey', '-p', APP, '-c', 'android.intent.category.LAUNCHER', '1');
    await wait(10000);
    await shoot('4-quay-lai');
    const log = adb('logcat', '-d').toString();
    writeFileSync(join(options.shots, 'logcat.txt'), log.replaceAll(server.token, '<mã mời>'));
    console.log(log.split('\n').filter(line => /\bgodot\b/i.test(line)).slice(0, 80).join('\n').replaceAll(server.token, '<mã mời>'));
    // pidof trả mã lỗi khi game đã tắt.
    checkResume(before, shell('pidof', APP), stopped);
    const errors = gameLines(log).filter(line => /SCRIPT ERROR|FATAL EXCEPTION|Fatal signal|Program linking failed|shader compilation failed/i.test(line));
    const others = log.split('\n').filter(line => /FATAL EXCEPTION|AndroidRuntime: Process:/.test(line) && !errors.includes(line));
    if (others.length) console.log('Ứng dụng khác trên máy bị hỏng:\n' + others.join('\n'));
    if (errors.length) throw Error(errors.join('\n'));
    if (!entered) throw Error('Game chưa vào được đảo');
    for (const name of ['3-dao', '4-quay-lai']) {
      // Ảnh đảo nặng cỡ MB; dưới mức này là màn đen hoặc một màu.
      const size = statSync(join(options.shots, name + '.png')).size;
      console.log(`${name}.png ${size} byte`);
      if (size < 100000) throw Error(`Ảnh ${name}.png gần như trống`);
    }
    // Cảnh 3D không vẽ được thì sau HUD chỉ còn một màu: nền màn khởi động hoặc màu đen.
    console.log(`Một màu chiếm nhiều nhất ${Math.round(flat * 100)}% ảnh đảo`);
    if (flat > 0.3) throw Error('Đảo 3D không hiện: phần lớn màn hình chỉ có một màu');
    console.log('play-android: OK');
  } else {
    console.log('Đang chơi trên điện thoại. Nhấn Ctrl+C để tắt máy chủ.');
    await new Promise(done => process.once('SIGINT', done));
  }
} finally {
  await server.stop();
}

// Chỉ các dòng do tiến trình của game ghi. Ứng dụng có sẵn trên máy ảo đôi khi tự hỏng, không phải lỗi của game.
function gameLines(log) {
  const pids = new Set([...log.matchAll(/Start proc (\d+):(\S+?)\//g)].filter(match => match[2] === APP).map(match => match[1]));
  if (!pids.size) throw Error('Nhật ký không có dòng khởi động của game');
  return log.split('\n').filter(line => pids.has(line.trim().split(/\s+/)[2]));
}

// Trả số giây đã chờ (ít nhất 1), hoặc 0 khi hết giờ.
async function until(seconds, ready) {
  const start = Date.now();
  while (Date.now() - start < seconds * 1000) {
    if (ready()) return Math.max(1, Math.round((Date.now() - start) / 1000));
    await wait(1000);
  }
  return 0;
}

// Vài giây sau khi báo khởi động xong, máy ảo còn đổi cấu hình (giao diện, lớp phủ, mạng). Đổi đúng lúc Godot đang nạp thì Android
// dựng lại cửa sổ, Godot thấy động cơ đã khởi tạo dở và tự thoát. Vì vậy chờ cấu hình đứng yên 15 giây rồi mới mở game.
async function waitForSettledPhone() {
  const config = () => shell('dumpsys window | grep -m1 mGlobalConfiguration || true');
  let last = config(), since = Date.now(), changes = 0;
  if (!last) console.log('Không đọc được cấu hình máy; chỉ chờ 15 giây');
  const waited = await until(120, () => {
    const now = config();
    if (now !== last) [last, since, changes] = [now, Date.now(), changes + 1];
    return Date.now() - since >= 15000;
  });
  console.log(waited ? `Máy ổn định sau ${waited} giây, đổi cấu hình ${changes} lần` : 'Máy vẫn đổi cấu hình sau 120 giây; vẫn mở game');
}

// Game chọn sẵn ô địa chỉ nên bàn phím bật lên là lúc nhận được chữ. Máy ảo chậm hơn điện thoại nhiều, không chờ cố định được.
async function waitForKeyboard() {
  const shown = await until(options.shots ? 60 : 8, () => shell('dumpsys', 'input_method').includes('mInputShown=true'));
  console.log(shown ? `Bàn phím bật sau ${shown} giây` : 'Không thấy bàn phím bật; vẫn thử nhập');
  if (!shown) console.log(shell('dumpsys window | grep -E "mCurrentFocus|mFocusedApp"'));
  await wait(2000);
}

// Phần màn hình thuộc về màu gặp nhiều nhất. screencap không có -p trả 16 byte đầu rồi tới RGBA thô.
function flatShare() {
  const raw = adb('exec-out', 'screencap');
  const pixels = raw.readUInt32LE(0) * raw.readUInt32LE(4);
  const start = raw.length - pixels * 4;
  const counts = new Map();
  let seen = 0;
  for (let pixel = 0; pixel < pixels; pixel += 97, seen++) {
    const color = raw.readUIntLE(start + pixel * 4, 3);
    counts.set(color, (counts.get(color) ?? 0) + 1);
  }
  return Math.max(...counts.values()) / seen;
}

async function shoot(name) {
  if (!options.shots) return;
  mkdirSync(options.shots, { recursive: true });
  writeFileSync(join(options.shots, name + '.png'), adb('exec-out', 'screencap', '-p'));
}
