import { rmSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';

export const APP = 'com.wingstolight.game';

export function androidTrial(clientRoot, args) {
  const { values } = parseArgs({ args, options: {
    p1: { type: 'boolean' }, new: { type: 'boolean' }, shots: { type: 'string' },
  } });
  return {
    ...values,
    saves: join(clientRoot, '.godot', values.p1 ? 'phone-island-p1' : 'phone-island'),
    serverOptions: values.p1 ? { features: [] } : {},
  };
}

// Lỗi đã biết cách xử lý: chỉ in câu chữ, không in ngăn xếp.
export class TrialError extends Error {}

const PERMISSION_HINT = 'Nếu là máy OPPO, realme hoặc OnePlus: bật "Tắt giám sát quyền" (Disable permission monitoring) ở gần cuối Tùy chọn nhà phát triển rồi chạy lại.';

const MANY_PHONES = 'Có nhiều điện thoại đang nối. Chỉ giữ một máy, hoặc đặt ANDROID_SERIAL theo tên trong "adb devices".';

const ADB_ERRORS = [
  [/no devices\/emulators found|device '.*' not found/, 'Chưa thấy điện thoại. Mở khóa máy, bật Gỡ lỗi USB, cắm cáp truyền được dữ liệu (hoặc ghép nối lại qua Wi-Fi) rồi chạy "adb devices" để kiểm tra.'],
  [/unauthorized/, 'Điện thoại chưa cho phép máy tính này. Mở khóa máy, bấm Cho phép ở câu hỏi về gỡ lỗi USB rồi chạy lại.'],
  [/device offline/, 'Điện thoại đang mất kết nối. Rút cáp cắm lại, hoặc tắt rồi bật Gỡ lỗi qua Wi-Fi.'],
  [/more than one device/, MANY_PHONES],
  [/INSTALL_FAILED_UPDATE_INCOMPATIBLE/, 'Bản đang có trên điện thoại ký bằng khóa khác. Chạy lại với --new để gỡ bản đó và tạo đảo mới.'],
  [/INSTALL_FAILED_USER_RESTRICTED|INSTALL_FAILED_ABORTED/, 'Điện thoại từ chối cài. Mở khóa máy, chạy lại rồi bấm Cài đặt khi điện thoại hỏi.'],
  [/INSTALL_FAILED_INSUFFICIENT_STORAGE/, 'Điện thoại không đủ chỗ trống để cài game.'],
];

// Thông báo gốc của execFileSync chứa cả lệnh, có khi gồm mã mời, nên không đưa vào lỗi mới.
export function adbError(error) {
  if (error.code === 'ENOENT') return new TrialError('Không tìm thấy lệnh adb. Cài Android platform-tools và thêm thư mục đó vào PATH.');
  const output = `${error.stderr ?? ''}\n${error.stdout ?? ''}`.trim();
  const known = ADB_ERRORS.find(([pattern]) => pattern.test(output));
  if (known) return Object.assign(new TrialError(known[1]), { output });
  if (/SecurityException/.test(output)) return Object.assign(new TrialError('Điện thoại chặn lệnh từ máy tính. ' + PERMISSION_HINT), { output });
  return Object.assign(new Error('Lệnh adb bị lỗi: ' + (output || 'mã ' + error.status)), { output });
}

// adb qua Wi-Fi hay nhận một điện thoại hai lần: tự dò được, và nối tay bằng adb connect hoặc cắm thêm cáp.
// Trả tên kết nối cần dùng, hoặc undefined khi adb tự chọn được.
export function pickPhone(adb) {
  const connections = adb('devices').toString().split(/\r?\n/).slice(1).map(line => line.split('\t')).filter(([, state]) => state);
  if (connections.length < 2) return undefined;
  const ready = connections.filter(([, state]) => state.trim() === 'device').map(([name]) => name);
  if (!ready.length) return undefined;
  const phones = new Set(ready.length > 1 ? ready.map(name => adb('-s', name, 'shell', 'getprop', 'ro.serialno').toString().trim() || name) : []);
  if (phones.size > 1) throw new TrialError(MANY_PHONES);
  // Cáp ổn định hơn Wi-Fi. Tên kết nối Wi-Fi có dạng ip:cổng hoặc adb-…._adb-tls-connect._tcp.
  return ready.find(name => !/:\d+$|\._tcp/.test(name)) ?? ready[0];
}

// Giữ đảo trên máy tính nếu điện thoại vắng mặt, sai khóa ký hoặc không đặt lại được ứng dụng.
export function installTrial(options, apk, adb) {
  let installed = false;
  try {
    adb('install', '-r', apk);
    installed = true;
  } catch (error) {
    if (!options.new || !/INSTALL_FAILED_UPDATE_INCOMPATIBLE/.test(error.output)) throw error;
  }
  if (!options.new) return;
  if (!installed || !cleared(adb)) {
    // ColorOS chặn pm clear nhưng vẫn cho gỡ. Gỡ rồi cài lại cũng xóa hết dữ liệu của ứng dụng.
    const removed = adb('uninstall', APP).toString().trim();
    if (removed !== 'Success') throw new TrialError('Chưa đặt lại được ứng dụng trên điện thoại. Gỡ game trên điện thoại rồi chạy lại. Đảo trên máy tính vẫn còn.');
    adb('install', apk);
  }
  rmSync(options.saves, { recursive: true, force: true });
}

function cleared(adb) {
  try {
    return adb('shell', 'pm', 'clear', APP).toString().trim() === 'Success';
  } catch {
    return false;
  }
}

// monkey cần quyền gửi thao tác nên có máy chặn; am start thì không. Trả false nếu người chơi phải tự mở game.
export function launchTrial(adb) {
  try {
    adb('shell', 'monkey', '-p', APP, '-c', 'android.intent.category.LAUNCHER', '1');
    return true;
  } catch {
    try {
      const activity = adb('shell', 'cmd', 'package', 'resolve-activity', '--brief', '-c', 'android.intent.category.LAUNCHER', APP).toString().trim().split(/\s+/).at(-1);
      if (!activity.startsWith(APP + '/')) return false;
      return !/^Error/m.test(adb('shell', 'am', 'start', '-n', activity).toString());
    } catch {
      return false;
    }
  }
}

export function stopCount(log) {
  return log.split('OnStop: GodotFragment').length - 1;
}

// Lỗi của execFileSync chứa cả lệnh đã chạy, gồm nội dung ô mã mời.
export function typeTrialField(adb, value) {
  try {
    adb('shell', 'input', 'text', value);
  } catch {
    throw new TrialError('Không nhập được thông tin kết nối qua adb. Kiểm tra điện thoại và cáp USB. ' + PERMISSION_HINT);
  }
}

// Logcat threadtime. Giữ lỗi của game trước khi khởi động lại, bỏ dòng của ứng dụng dùng lại PID.
export function trialLog(log, marker, token, pid) {
  const game = new Set();
  const lines = [];
  let started = false;
  for (const line of log.split(/\r?\n/)) {
    const entry = line.match(/^\s*\S+\s+\S+\s+(\d+)\s+\d+\s+\S\s+(.*)$/);
    if (!entry) continue;
    const [, source, text] = entry;
    if (!started) {
      started = text.match(/^WingsToLightTrial\s*:\s*(\S+)\s*$/)?.[1] === marker;
      continue;
    }
    const start = text.match(/^ActivityManager\s*:\s*Start proc (\d+):(\S+?)\//);
    if (start) {
      if (start[2] === APP) game.add(start[1]);
      else game.delete(start[1]);
    } else if (game.has(source)) {
      lines.push(line.replaceAll(token, '<mã mời>'));
    }
  }
  if (!started) throw Error('Nhật ký không có mốc bắt đầu lượt thử');
  if (!game.has(pid)) throw Error('Nhật ký không có dòng khởi động của game với PID đang kiểm tra');
  return lines;
}

// Chỉ kết luận ứng dụng đã trở lại khi chính tiến trình đó đã xuống nền.
export function checkResume(before, after, stopped) {
  if (!stopped) throw Error('Chưa xác nhận game xuống nền');
  if (!before || before !== after) throw Error('Game đã khởi động lại khi trở về từ nền');
}

// Lấy mẫu RGB trên ảnh screencap thô, bỏ qua kênh alpha.
export function flatShare(raw) {
  if (raw.length < 12) throw Error('Thiếu tiêu đề screencap');
  const pixels = raw.readUInt32LE(0) * raw.readUInt32LE(4);
  const start = raw.length - pixels * 4;
  if (!pixels || start < 12) throw Error('Kích thước screencap không hợp lệ');
  const counts = new Map();
  let seen = 0, most = 0;
  for (let pixel = 0; pixel < pixels; pixel += 97, seen++) {
    const color = raw.readUIntLE(start + pixel * 4, 3);
    const count = (counts.get(color) ?? 0) + 1;
    counts.set(color, count);
    most = Math.max(most, count);
  }
  return most / seen;
}

// HUD có thể khiến tệp PNG đủ lớn ngay cả khi vùng đảo 3D phía sau bị đen.
export function checkIslandFrames(entered, resumed) {
  for (const [name, share] of [['3-dao', entered], ['4-quay-lai', resumed]]) {
    if (!Number.isFinite(share)) throw Error(name + ': thiếu mẫu ảnh đảo');
    if (share > 0.3) throw Error(name + ': một màu chiếm ' + Math.round(share * 100) + '% ảnh đảo');
  }
}
