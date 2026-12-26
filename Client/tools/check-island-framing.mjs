// node Client/tools/check-island-framing.mjs [--gpu]
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { runGodot } from './local-server.mjs';

// Godot tạo thư mục đệm shader trước khi nạp cảnh. Giữ nguyên user:// đến khi thoát.
const home = mkdtempSync(join(tmpdir(), 'wings-framing-'));
try {
  const data = process.platform === 'darwin' ? join(home, 'Library', 'Application Support') : home;
  const mode = process.argv.includes('--gpu') ? ['--rendering-method', 'gl_compatibility'] : ['--headless'];
  const log = join(home, 'framing.log');
  const code = await runGodot([...mode, '--fixed-fps', '60', '--quit-after', '600', '--log-file', log, 'res://tests/island_framing.tscn'], {
    HOME: home, XDG_DATA_HOME: data, APPDATA: data,
    WINGS_FRAMING_PROFILE: join(data, 'godot', 'app_userdata', 'WingsToLight').replaceAll('\\', '/'),
  });
  // Lỗi ghi đệm GLES3 vẫn cho mã thoát 0, kể cả khi bài đo khung hình đã báo đạt.
  if (code) process.exitCode = code;
  else {
    const output = readFileSync(log, 'utf8');
    if (/^(?:SCRIPT )?ERROR:/m.test(output) || !/^island_framing: OK /m.test(output)) {
      console.error('Godot gặp lỗi hoặc chưa kiểm xong khung hình đảo, xem nhật ký ở trên.');
      process.exitCode = 1;
    } else console.log('check-island-framing: OK');
  }
} finally {
  rmSync(home, { recursive: true, force: true });
}
