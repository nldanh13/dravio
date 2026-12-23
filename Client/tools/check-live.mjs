// Client thật nói chuyện với IslandServer thật.
//   node <client>/tools/check-live.mjs                 lệnh mạng: 11 bước hướng dẫn, mất mạng giữa chừng, mở lại app
//   node <client>/tools/check-live.mjs --ui [thư mục]  giao diện: chơi hướng dẫn bằng cú chạm; có thư mục thì lưu ảnh (cần màn hình hoặc xvfb-run)
//        --lang en        chơi bằng tiếng Anh
//        --size 1600x720  cỡ cửa sổ, ví dụ màn 20:9
//        --cutout 90      giả lập tai thỏ rộng 90 px ở cạnh trái
import { mkdirSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { runGodot, startServer } from './local-server.mjs';

const { values: options, positionals } = parseArgs({
  allowPositionals: true,
  options: { ui: { type: 'boolean' }, lang: { type: 'string', default: 'vi' }, size: { type: 'string', default: '1280x720' }, cutout: { type: 'string', default: '0' } },
});
if (!options.ui && process.argv.length > 2) throw Error('Các tham số chỉ dùng cùng --ui');
const [folder] = positionals;
if (folder) mkdirSync(folder, { recursive: true });
const saves = mkdtempSync(join(tmpdir(), 'dravio-live-'));
const server = await startServer(saves);
const runs = options.ui
  ? [[...(folder ? ['--rendering-driver', 'opengl3'] : ['--headless']), '--resolution', options.size, 'res://tests/ui_walk.tscn', '--',
    'lang=' + options.lang, 'cutout=' + options.cutout, ...(folder ? ['shots=' + resolve(folder)] : [])]]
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
