// node Client/tools/check-island-preload.mjs [--gpu]
// Tách hồ sơ ngay từ khi mở Godot để cả ảnh, bộ nhớ đệm shader và góc nhìn đều dùng thư mục thử.
import { mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { runGodot } from './local-server.mjs';

const home = mkdtempSync(join(tmpdir(), 'wings-preload-'));
try {
  const data = process.platform === 'darwin' ? join(home, 'Library', 'Application Support') : home;
  const mode = process.argv.includes('--gpu') ? ['--rendering-method', 'gl_compatibility'] : ['--headless'];
  // runGodot bắt cả lỗi kịch bản trong callback dù Godot thoát với mã 0.
  process.exitCode = await runGodot([...mode, '--fixed-fps', '60', 'res://tests/island_preload.tscn'], {
    HOME: home, XDG_DATA_HOME: data, APPDATA: data,
    WINGS_PRELOAD_PROFILE: join(data, 'godot', 'app_userdata', 'WingsToLight').replaceAll('\\', '/'),
  });
  if (process.exitCode === 0) console.log('check-island-preload: OK');
} finally {
  rmSync(home, { recursive: true, force: true });
}
