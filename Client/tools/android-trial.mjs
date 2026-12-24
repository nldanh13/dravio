import { rmSync } from 'node:fs';
import { join } from 'node:path';
import { parseArgs } from 'node:util';

export const APP = 'com.dravio.game';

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

// Chỉ kết luận ứng dụng đã trở lại khi chính tiến trình đó đã xuống nền.
export function checkResume(before, after, stopped) {
  if (!stopped) throw Error('Chưa xác nhận game xuống nền');
  if (!before || before !== after) throw Error('Game đã khởi động lại khi trở về từ nền');
}
