// node Client/tools/check-island-preload.mjs [--gpu]
// Tách hồ sơ ngay từ khi mở Godot để cả ảnh, bộ nhớ đệm shader và góc nhìn đều dùng thư mục thử.
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { runGodot } from './local-server.mjs';

const home = mkdtempSync(join(tmpdir(), 'wings-preload-'));
try {
  const data = process.platform === 'darwin' ? join(home, 'Library', 'Application Support') : home;
  const mode = process.argv.includes('--gpu') ? ['--rendering-method', 'gl_compatibility'] : ['--headless'];
  const log = join(home, 'preload.log');
  process.exitCode = await runGodot([...mode, '--fixed-fps', '60', '--log-file', log, 'res://tests/island_preload.tscn'], {
    HOME: home, XDG_DATA_HOME: data, APPDATA: data,
    WINGS_PRELOAD_PROFILE: join(data, 'godot', 'app_userdata', 'WingsToLight').replaceAll('\\', '/'),
  });
  // Đóng cửa sổ giữa lượt nạp cũng cho mã 0. Chỉ cảnh chạy đến cuối mới in dòng xác nhận.
  if (process.exitCode === 0) {
    const output = readFileSync(log, 'utf8');
    if (/^(?:SCRIPT )?ERROR:/m.test(output) || !/^island_preload: OK$/m.test(output)) {
      console.error('Godot gặp lỗi hoặc chưa kiểm xong việc nạp ảnh trên đảo.');
      process.exitCode = 1;
    } else console.log('check-island-preload: OK');
  }
} finally {
  rmSync(home, { recursive: true, force: true });
}
