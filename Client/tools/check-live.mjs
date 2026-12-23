// Client thật nói chuyện với IslandServer thật.
//   node <client>/tools/check-live.mjs                 lệnh mạng: 11 bước hướng dẫn, mất mạng giữa chừng, mở lại app
//   node <client>/tools/check-live.mjs --ui [thư mục]  giao diện: chơi hướng dẫn bằng cú chạm; có thư mục thì lưu ảnh (cần màn hình hoặc xvfb-run)
//   node <client>/tools/check-live.mjs --pve [thư mục] giao diện: đánh PvE bằng cú chạm với rồng đã lớn; cần lệnh faketime (Linux)
import { mkdirSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { clockScript, runGodot, startServer } from './local-server.mjs';

const [mode, folder] = process.argv.slice(2);
if (mode && mode !== '--ui' && mode !== '--pve') throw Error('Tham số lạ: ' + mode);
if (folder) mkdirSync(folder, { recursive: true });
const saves = mkdtempSync(join(tmpdir(), 'dravio-live-'));
const runs = mode
  ? [[...(folder ? ['--rendering-driver', 'opengl3'] : ['--headless']), 'res://tests/ui_walk.tscn', '--', mode.slice(2), ...(folder ? [resolve(folder)] : [])]]
  : ['play', 'return'].map(pass => ['--headless', 'res://tests/live_session.tscn', '--', pass]);
let server;
try {
  if (mode === '--pve') {
    // Rồng ra trận phải đủ tuổi. Chơi hướng dẫn trên máy chủ có đồng hồ lùi ba ngày, rồi mở lại đảo đó với giờ thật.
    server = await startServer(saves, clockScript(saves, '-3d'));
    const code = await runGodot(['--headless', 'res://tests/live_session.tscn', '--', 'play'], server.env);
    if (code !== 0) throw Error('Không chuẩn bị được đảo ba ngày tuổi');
    await server.stop();
  }
  server = await startServer(saves);
  for (const run of runs) {
    const code = await runGodot(run, server.env);
    if (code !== 0) throw Error('Không đạt: ' + run.join(' '));
  }
  console.log('check-live: OK');
} finally {
  await server?.stop();
  rmSync(saves, { recursive: true, force: true });
}
