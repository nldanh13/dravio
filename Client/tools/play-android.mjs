// Chơi bản APK trên điện thoại cắm USB (hoặc máy ảo) với máy chủ trên máy tính này.
//   node Client/tools/play-android.mjs --new           lần đầu: cài APK, tạo đảo mới, tự điền địa chỉ và mã mời
//   node Client/tools/play-android.mjs                 chơi tiếp đảo cũ
//   node Client/tools/play-android.mjs --new --shots anh/   chụp ảnh rồi thoát; lỗi nếu game không vào được đảo
// Cần adb, đã bật Gỡ lỗi USB, và Client/build/Dravio.apk từ build-android.mjs. Điện thoại nối máy chủ qua cáp USB, không mở cổng ra mạng.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { setTimeout as wait } from 'node:timers/promises';
import { parseArgs } from 'node:util';
import { clientRoot, startServer } from './local-server.mjs';

const { values: options } = parseArgs({ options: { new: { type: 'boolean' }, shots: { type: 'string' } } });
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
const saves = join(clientRoot, '.godot/phone-island');
if (options.new) rmSync(saves, { recursive: true, force: true });
adb('install', '-r', apk);
if (options.new) shell('pm', 'clear', APP);

const server = await startServer(saves);
try {
  adb('reverse', `tcp:${PHONE_PORT}`, `tcp:${server.port}`);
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
    const covered = bootShare();
    // Xuống nền rồi quay lại: game phải còn sống và nối lại được.
    await key('3');
    await wait(3000);
    shell('monkey', '-p', APP, '-c', 'android.intent.category.LAUNCHER', '1');
    await wait(10000);
    await shoot('4-quay-lai');
    const log = adb('logcat', '-d').toString();
    writeFileSync(join(options.shots, 'logcat.txt'), log.replaceAll(server.token, '<mã mời>'));
    console.log(log.split('\n').filter(line => /\bgodot\b/i.test(line)).slice(0, 80).join('\n').replaceAll(server.token, '<mã mời>'));
    // pidof trả mã lỗi khi game đã tắt.
    shell('pidof', APP);
    const errors = log.split('\n').filter(line => /SCRIPT ERROR|FATAL EXCEPTION|Fatal signal|Program linking failed|shader compilation failed/i.test(line));
    if (errors.length) throw Error(errors.join('\n'));
    if (!entered) throw Error('Game chưa vào được đảo');
    for (const name of ['3-dao', '4-quay-lai']) {
      // Ảnh đảo nặng cỡ MB; dưới mức này là màn đen hoặc một màu.
      const size = statSync(join(options.shots, name + '.png')).size;
      console.log(`${name}.png ${size} byte`);
      if (size < 100000) throw Error(`Ảnh ${name}.png gần như trống`);
    }
    // Cảnh 3D không vẽ được thì màu nền màn khởi động còn nguyên phía sau HUD.
    console.log(`Màu nền màn khởi động chiếm ${Math.round(covered * 100)}% ảnh đảo`);
    if (covered > 0.3) throw Error('Đảo 3D không hiện: màn hình vẫn là nền màn khởi động');
    console.log('play-android: OK');
  } else {
    console.log('Đang chơi trên điện thoại. Nhấn Ctrl+C để tắt máy chủ.');
    await new Promise(done => process.once('SIGINT', done));
  }
} finally {
  await server.stop();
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

// Game chọn sẵn ô địa chỉ nên bàn phím bật lên là lúc nhận được chữ. Máy ảo chậm hơn điện thoại nhiều, không chờ cố định được.
async function waitForKeyboard() {
  const shown = await until(options.shots ? 60 : 8, () => shell('dumpsys', 'input_method').includes('mInputShown=true'));
  console.log(shown ? `Bàn phím bật sau ${shown} giây` : 'Không thấy bàn phím bật; vẫn thử nhập');
  if (!shown) console.log(shell('dumpsys window | grep -E "mCurrentFocus|mFocusedApp"'));
  await wait(2000);
}

// Phần màn hình còn đúng màu nền màn khởi động (Palette.BOOT, #f5e6c8). screencap không có -p trả 16 byte đầu rồi tới RGBA thô.
function bootShare() {
  const raw = adb('exec-out', 'screencap');
  const pixels = raw.readUInt32LE(0) * raw.readUInt32LE(4);
  const start = raw.length - pixels * 4;
  let same = 0, seen = 0;
  for (let pixel = 0; pixel < pixels; pixel += 97, seen++) {
    const at = start + pixel * 4;
    if ([0xf5, 0xe6, 0xc8].every((value, channel) => Math.abs(raw[at + channel] - value) <= 3)) same++;
  }
  return same / seen;
}

async function shoot(name) {
  if (!options.shots) return;
  mkdirSync(options.shots, { recursive: true });
  writeFileSync(join(options.shots, name + '.png'), adb('exec-out', 'screencap', '-p'));
}
