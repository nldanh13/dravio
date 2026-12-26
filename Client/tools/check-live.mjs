// Client thật nói chuyện với IslandServer thật.
//   node <client>/tools/check-live.mjs                 lệnh mạng: 11 bước hướng dẫn, mất mạng giữa chừng, mở lại app
//   Thêm --p1 để tắt các tính năng mở rộng khi kiểm tra mạng hoặc --ui.
//   node <client>/tools/check-live.mjs --ui [thư mục]  giao diện: chơi hướng dẫn bằng cú chạm; có thư mục thì lưu ảnh (cần màn hình hoặc xvfb-run)
//   node <client>/tools/check-live.mjs --pve [thư mục] giao diện: đánh PvE bằng cú chạm với rồng đã lớn; cần lệnh faketime (Linux)
//   node <client>/tools/check-live.mjs --research [thư mục] giao diện: Học viện trên đảo Nhà chính 3; cần lệnh faketime (Linux)
//   node <client>/tools/check-live.mjs --expedition [thư mục] giao diện: bản đồ quần đảo, gửi và gọi đoàn; cần lệnh faketime (Linux)
//   node <client>/tools/check-live.mjs --storm [thư mục] giao diện: chăm Lõi Đảo và chống một đợt bão; cần lệnh faketime (Linux)
//   node <client>/tools/check-live.mjs --specialize [thư mục] giao diện: chọn và đổi chuyên môn trên đảo Nhà chính 5; cần lệnh faketime (Linux)
//   node <client>/tools/check-live.mjs --evolve [thư mục] giao diện: đưa một rồng lên bậc ba trên đảo lớn, chờ một ngày rồi nhận, thêm lượt và đổi nhánh, chờ thêm một ngày rồi nhận nhánh mới; cần lệnh faketime (Linux)
//   node <client>/tools/check-live.mjs --rough         lệnh mạng qua đường truyền chập chờn: đứt giữa lệnh, đổi Wi-Fi sang 4G
// Dùng cùng một trong các lựa chọn giao diện trên:
//        --lang en        chơi bằng tiếng Anh
//        --size 1600x720  cỡ cửa sổ, ví dụ màn 20:9
//        --stretch 0.4    kéo dài mọi câu thêm 40% để tìm chỗ tràn chữ
//        --text 1.3       cỡ chữ trong Cài đặt: 1, 1.15, 1.3 hoặc 1.5
//        --cutout 90      giả lập tai thỏ rộng 90 px ở cạnh trái
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { clientRoot, clockScript, runGodot, startServer } from './local-server.mjs';
import { roughNetwork } from './rough-network.mjs';
import { verifyLiveLog } from './live-log.mjs';

const { values: options, positionals } = parseArgs({
  allowPositionals: true,
  options: {
    p1: { type: 'boolean' }, rough: { type: 'boolean' },
    ui: { type: 'boolean' }, pve: { type: 'boolean' }, research: { type: 'boolean' }, expedition: { type: 'boolean' }, storm: { type: 'boolean' }, specialize: { type: 'boolean' }, evolve: { type: 'boolean' },
    lang: { type: 'string', default: 'vi' }, size: { type: 'string', default: '1280x720' }, cutout: { type: 'string', default: '0' },
    stretch: { type: 'string', default: '0' }, text: { type: 'string', default: '1' },
  },
});
const modes = ['ui', 'pve', 'research', 'expedition', 'storm', 'specialize', 'evolve'].filter(name => options[name]);
if (modes.length > 1) throw Error('Chọn một trong --ui, --pve, --research, --expedition, --storm, --specialize và --evolve');
const mode = modes[0] ?? '';
// The extended PvE walk also visits Story and Decorations, which are gated in P1.
if (options.p1 && mode && mode !== 'ui') throw Error('--p1 không hỗ trợ --' + mode);
if (options.rough && mode) throw Error('--rough không dùng cùng --' + mode);
if (!mode && process.argv.slice(2).some(arg => arg !== '--p1' && arg !== '--rough')) throw Error('Các tham số giao diện cần một chế độ kiểm thử');
if (options.p1 && mode === 'ui' && !/^[1-9]\d{0,4}x[1-9]\d{0,4}$/.test(options.size))
  throw Error('Cỡ cửa sổ P1 cần dạng 1600x720');
const profile = options.p1 ? { features: [] } : {};
const [folder] = positionals;
if (folder) mkdirSync(folder, { recursive: true });
const saves = mkdtempSync(join(tmpdir(), 'wings-live-'));
const walk = options.p1 ? 'res://tests/p1_walk.tscn' : 'res://tests/ui_walk.tscn';
const runs = mode
  ? [[...(folder ? ['--rendering-driver', 'opengl3'] : ['--headless']), '--resolution', options.size, walk, '--', mode,
    ...(options.p1 ? ['size=' + options.size] : []), 'lang=' + options.lang, 'cutout=' + options.cutout, 'stretch=' + options.stretch, 'text=' + options.text, ...(folder ? ['shots=' + resolve(folder)] : [])]]
  : (options.rough ? ['play', 'rough'] : ['play', 'return']).map(pass => ['--headless', 'res://tests/live_session.tscn', '--', pass, ...(options.p1 ? ['p1'] : [])]);
function weekendNoon() {
  const now = new Date();
  for (let month = now.getUTCMonth(); ; month--) {
    const first = new Date(Date.UTC(now.getUTCFullYear(), month, 1, 12));
    first.setUTCDate(7 - first.getUTCDay());
    if (first <= now) return first / 1000;
  }
}

// Thư mục user:// riêng cho mỗi lần chạy: chạy song song không giẫm lên lệnh chờ của nhau, cũng không đụng dữ liệu chơi thật.
const home = { XDG_DATA_HOME: join(saves, 'user'), APPDATA: join(saves, 'user') };
mkdirSync(home.XDG_DATA_HOME);

// Mỗi lần mở Godot cần xác nhận riêng, kể cả khi chạy lại cùng một cảnh.
// Đóng cửa sổ giữa lượt có thể trả mã 0 mà chưa thực hiện xong các bước kiểm.
let attempt = 0;
async function checkPass(args, env) {
  const log = join(saves, `live-${++attempt}.log`);
  const session = args.includes('res://tests/live_session.tscn');
  const checkCleanup = session || args.includes('res://tests/p1_walk.tscn');
  const code = await runGodot(['--log-file', log, ...args], env, { checkCleanup });
  if (code !== 0) return code;
  const expected = session ? 'live_session: OK' : 'ui_walk: OK';
  verifyLiveLog(readFileSync(log, 'utf8'), expected, args[args.indexOf('--') + 1]);
  return code;
}

let server;
try {
  // Rồng ra trận phải đủ tuổi, Học viện cần Nhà chính 3. Chơi hướng dẫn trên máy chủ có đồng hồ lùi vài ngày,
  // với --research và --expedition thì mỗi ngày sau đó xây thêm một việc và cho rồng đi một chuyến, rồi mở lại đảo đó với giờ thật.
  const past = { pve: ['play'], storm: ['play'], research: ['play', 'grow', 'grow', 'grow', 'grow'], expedition: ['play', 'grow', 'grow', 'grow', 'grow', 'grow'], specialize: ['play', ...Array(9).fill('settle')], evolve: ['play'] }[mode] ?? [];
  // --research chơi vào trưa thứ Bảy đầu tháng gần nhất, để Cuối tuần nghiên cứu luôn đang diễn ra dù chạy ngày nào.
  const shift = mode === 'research' ? weekendNoon() - Math.floor(Date.now() / 1000) : 0;
  const daysAgo = days => clockScript(saves, String(shift - days * 86400));
  for (const [i, pass] of past.entries()) {
    server = await startServer(saves, { executable: daysAgo(past.length - i + (mode === 'pve' || mode === 'storm' ? 2 : 0)) });
    const code = await checkPass(['--headless', 'res://tests/live_session.tscn', '--', pass], { ...server.env, ...home });
    if (code !== 0) throw Error('Không chuẩn bị được đảo cho --' + mode);
    await server.stop();
  }
  if (mode === 'evolve') {
    const made = spawnSync('dotnet', ['run', '-c', 'Release', '--project', join(clientRoot, '..', 'Backend', 'IslandServer.Tests'), '--', '--seed-late', saves, '1'], { stdio: 'inherit' });
    if (made.status !== 0) throw Error('Không dựng được đảo lớn.');
    runs.push(runs[0], runs[0]);
  }
  server = await startServer(saves, shift ? { executable: daysAgo(0) } : profile);
  for (const [i, run] of runs.entries()) {
    if (mode === 'evolve' && i > 0) {
      // Hơn một ngày sau, hình mới đang chờ nhận. Thêm một ngày nữa thì nhánh vừa đổi cũng xong.
      await server.stop();
      server = await startServer(saves, { executable: clockScript(saves, '+' + 90000 * i) });
    }
    // Lượt rough có thể còn tham số p1 phía sau.
    const rough = run.includes('rough') ? await roughNetwork(server.port) : null;
    try {
      const code = await checkPass(run, { ...server.env, ...home, ...(rough && { WINGS_REALTIME_URL: 'http://127.0.0.1:' + rough.port }) });
      if (code !== 0) throw Error('Không đạt: ' + run.join(' '));
    } finally {
      await rough?.stop();
    }
    if (rough && Object.keys(rough.met).length < 3) throw Error('Chưa gặp đủ các kiểu trục trặc: ' + JSON.stringify(rough.met));
  }
  console.log('check-live: OK');
} finally {
  await server?.stop();
  rmSync(saves, { recursive: true, force: true });
}
