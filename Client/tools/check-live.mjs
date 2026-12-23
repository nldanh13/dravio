// Client thật nói chuyện với IslandServer thật.
//   node <client>/tools/check-live.mjs                 lệnh mạng: 11 bước hướng dẫn, mất mạng giữa chừng, mở lại app
//   node <client>/tools/check-live.mjs --ui [thư mục]  giao diện: chơi hướng dẫn bằng cú chạm; có thư mục thì lưu ảnh (cần màn hình hoặc xvfb-run)
import { mkdirSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { runGodot, startServer } from './local-server.mjs';

const [mode, folder] = process.argv.slice(2);
if (mode && mode !== '--ui') throw Error('Tham số lạ: ' + mode);
if (folder) mkdirSync(folder, { recursive: true });
const saves = mkdtempSync(join(tmpdir(), 'dravio-live-'));
const server = await startServer(saves);
const runs = mode === '--ui'
  ? [[...(folder ? ['--rendering-driver', 'opengl3'] : ['--headless']), 'res://tests/ui_walk.tscn', '--', 'ui', ...(folder ? [resolve(folder)] : [])]]
  : ['play', 'return'].map(pass => ['--headless', 'res://tests/live_session.tscn', '--', pass]);
try {
  for (const run of runs) {
    const code = await runGodot(run, server.env);
    if (code !== 0) throw Error('Không đạt: ' + run.join(' '));
  }
  console.log('check-live: OK');
} finally {
  await server.stop();
  rmSync(saves, { recursive: true, force: true });
}
