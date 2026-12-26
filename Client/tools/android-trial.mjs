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

// Giữ đảo trên máy tính nếu điện thoại vắng mặt, sai khóa ký hoặc không đặt lại được ứng dụng.
export function installTrial(options, apk, adb) {
  adb('install', '-r', apk);
  if (!options.new) return;
  const cleared = adb('shell', 'pm', 'clear', APP).toString().trim();
  if (cleared !== 'Success') throw Error('Chưa đặt lại được ứng dụng trên điện thoại. Đảo trên máy tính vẫn còn.');
  rmSync(options.saves, { recursive: true, force: true });
}

export function stopCount(log) {
  return log.split('OnStop: GodotFragment').length - 1;
}

// Lỗi của execFileSync chứa cả lệnh đã chạy, gồm nội dung ô mã mời.
export function typeTrialField(adb, value) {
  try {
    adb('shell', 'input', 'text', value);
  } catch {
    throw Error('Không nhập được thông tin kết nối qua adb. Kiểm tra điện thoại và cáp USB.');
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
