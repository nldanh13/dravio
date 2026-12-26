// Chơi bản APK trên điện thoại cắm USB, nối Wi-Fi qua adb (hoặc máy ảo) với máy chủ trên máy tính này.
//   node Client/tools/play-android.mjs --new           lần đầu: cài APK, tạo đảo mới, tự điền địa chỉ và mã mời
//   node Client/tools/play-android.mjs                 chơi tiếp đảo cũ
//   node Client/tools/play-android.mjs --p1            dùng đảo thử P1 riêng, không mở tính năng mở rộng
//   node Client/tools/play-android.mjs --new --shots anh/   chụp ảnh rồi thoát; lỗi nếu game không vào được đảo
// Cần adb, đã bật Gỡ lỗi USB, và Client/build/WingsToLight.apk từ build-android.mjs. Điện thoại nối máy chủ qua đường adb, không mở cổng ra mạng.
import { execFileSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { existsSync, mkdirSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { setTimeout as wait } from 'node:timers/promises';
import { APP, TrialError, adbError, androidTrial, checkIslandFrames, checkResume, flatShare, installTrial, launchTrial, pickPhone, stopCount, trialLog, typeTrialField } from './android-trial.mjs';
import { clientRoot, startServer } from './local-server.mjs';

process.on('uncaughtException', error => {
  console.error(error instanceof TrialError ? '\n' + error.message : error);
  process.exit(1);
});

const options = androidTrial(clientRoot, process.argv.slice(2));
const PHONE_PORT = 2567;
const PHONE_URL = `http://127.0.0.1:${PHONE_PORT}`;
const TAB = '61', ENTER = '66';
const adb = (...args) => {
  try {
    return execFileSync('adb', args, { maxBuffer: 1 << 27, stdio: 'pipe' });
  } catch (error) {
    throw adbError(error);
  }
};
const shell = (...args) => adb('shell', ...args).toString().trim();
const key = async code => {
  shell('input', 'keyevent', code);
  await wait(400);
};

// Dravio.apk là tên trước khi đổi; máy nào còn tệp cũ thì vẫn cài được.
const apks = ['WingsToLight.apk', 'Dravio.apk'].map(name => join(clientRoot, 'build', name));
const apk = apks.find(existsSync) ?? apks[0];
if (!existsSync(apk)) throw Error('Chưa có APK. Chạy: node Client/tools/build-android.mjs');
const { saves } = options;
if (!process.env.ANDROID_SERIAL) {
  const phone = pickPhone(adb);
  if (phone) {
    process.env.ANDROID_SERIAL = phone;
    console.log('Có nhiều kết nối tới điện thoại, dùng ' + phone);
  }
}
installTrial(options, apk, adb);

const server = await startServer(saves, { ...options.serverOptions, observeSessions: Boolean(options.shots) });
try {
  adb('reverse', `tcp:${PHONE_PORT}`, `tcp:${server.port}`);
  const marker = randomUUID();
  if (options.shots) {
    await waitForSettledPhone();
    shell('log', '-t', 'DravioTrial', marker);
  }
  if (!launchTrial(adb)) console.log('Điện thoại không cho mở game từ máy tính. Chạm biểu tượng Wings to Light trên điện thoại.');
  if (options.new) {
    await waitForKeyboard();
    await shoot('1-khoi-dong');
    try {
      await fillInvite();
    } catch (error) {
      if (options.shots) throw error;
      // Không in mã mời ra đây vì người chơi hay chép cả cửa sổ lệnh khi hỏi lỗi.
      console.log(`${error.message}\nHoặc nhập tay trong game rồi bấm Bắt đầu:\n  Địa chỉ: ${PHONE_URL}\n  Mã mời: chép từ tệp ${join(saves, 'invite.token')}`);
    }
  }
  if (options.shots) {
    const entered = await until(90, () => server.initialReplies > 0);
    console.log(entered ? `Vào đảo sau ${entered} giây` : 'Chưa vào đảo sau 90 giây');
    await wait(30000);
    await shoot('3-dao');
    const entryShare = flatShare(adb('exec-out', 'screencap'));
    // Xuống nền rồi quay lại: game phải còn sống và nối lại được.
    const before = shell('pidof', APP);
    const stops = () => stopCount(adb('logcat', '-d', '--pid=' + before).toString());
    const previousStops = stops();
    await key('3');
    // Mở lại khi hệ thống còn đang cất cửa sổ thì vùng vẽ mới bị hủy theo cửa sổ cũ và màn đen. Máy ảo mất 5–8 giây cho bước này.
    const stopped = await until(30, () => stops() > previousStops);
    console.log(stopped ? `Game xuống nền sau ${stopped} giây` : 'Game chưa xuống nền hẳn sau 30 giây');
    const previousReplies = server.initialReplies;
    launchTrial(adb);
    const resumed = await until(30, () => server.initialReplies > previousReplies);
    await wait(10000);
    await shoot('4-quay-lai');
    const resumeShare = flatShare(adb('exec-out', 'screencap'));
    const lines = trialLog(adb('logcat', '-d', '-v', 'threadtime').toString(), marker, server.token, before);
    writeFileSync(join(options.shots, 'logcat.txt'), lines.join('\n'));
    console.log(lines.filter(line => /\bgodot\b/i.test(line)).slice(0, 80).join('\n'));
    // pidof trả mã lỗi khi game đã tắt.
    checkResume(before, shell('pidof', APP), stopped);
    const errors = lines.filter(line => /SCRIPT ERROR|FATAL EXCEPTION|Fatal signal|Program linking failed|shader compilation failed/i.test(line));
    if (errors.length) throw Error(errors.join('\n'));
    if (!entered) throw Error('Game chưa vào được đảo');
    if (!resumed) throw Error('Máy chủ chưa đồng bộ lại đảo với phiên mới sau khi trở về từ nền');
    console.log(`Máy chủ trả trạng thái đầu tiên cho phiên mới sau ${resumed} giây`);
    for (const name of ['3-dao', '4-quay-lai']) {
      // Ảnh đảo nặng cỡ MB; dưới mức này là màn đen hoặc một màu.
      const size = statSync(join(options.shots, name + '.png')).size;
      console.log(`${name}.png ${size} byte`);
      if (size < 100000) throw Error(`Ảnh ${name}.png gần như trống`);
    }
    console.log(`Màu phổ biến nhất khi vào đảo ${Math.round(entryShare * 100)}%, khi quay lại ${Math.round(resumeShare * 100)}%`);
    checkIslandFrames(entryShare, resumeShare);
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
  await wait(2000);
}

// Ô địa chỉ được chọn sẵn, Tab sang ô mã mời rồi tới nút Bắt đầu.
async function fillInvite() {
  for (const text of [PHONE_URL, server.token]) {
    typeTrialField(adb, text);
    await wait(1500);
    await key(TAB);
  }
  await shoot('2-ma-moi');
  await key(ENTER);
}

async function shoot(name) {
  if (!options.shots) return;
  mkdirSync(options.shots, { recursive: true });
  writeFileSync(join(options.shots, name + '.png'), adb('exec-out', 'screencap', '-p'));
}
