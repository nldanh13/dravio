// Bật Backend/Realtime + IslandServer thật trên máy này, với mã mời ngẫu nhiên chỉ sống trong tiến trình.
import { spawn } from 'node:child_process';
import { randomBytes } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { createServer } from 'node:net';
import { join, resolve } from 'node:path';
import { createInterface } from 'node:readline';
import { fileURLToPath } from 'node:url';

export const clientRoot = fileURLToPath(new URL('..', import.meta.url));
const backend = resolve(clientRoot, '../Backend');

const islandServer = process.env.WINGS_ISLAND_SERVER ||
  join(backend, 'IslandServer/bin/Release/net8.0', process.platform === 'win32' ? 'WingsToLight.IslandServer.exe' : 'WingsToLight.IslandServer');

// Chỉ để kiểm thử: IslandServer không có lệnh chỉnh giờ, nên đổi giờ của riêng tiến trình bằng libfaketime.
export function clockScript(directory, offset) {
  const file = join(directory, 'island-server-clock.sh');
  writeFileSync(file, `#!/bin/sh\nexec faketime --exclude-monotonic -f '${offset}' '${islandServer}' "$@"\n`, { mode: 0o700 });
  return file;
}

// Hỏi hệ điều hành một cổng trống; chọn bừa một số có lúc trúng cổng đang dùng và máy chủ tắt ngay.
function freePort() {
  return new Promise((done, fail) => {
    const probe = createServer().once('error', fail).listen(0, '127.0.0.1', () => {
      const { port } = probe.address();
      probe.close(() => done(port));
    });
  });
}

// Tính năng sau P1 đã có màn hình trong client. features: [] cho đúng bản P1.
export const FEATURES = ['research', 'expeditions', 'survival', 'decorations', 'genetics', 'story', 'evolution', 'achievements', 'events', 'forge', 'scrolls', 'weekly', 'festivals', 'layouts', 'mastery', 'statuses', 'evolution_e2', 'history', 'skill_sets', 'memories', 'evolution_e3', 'evolution_rewards', 'evolution_branch'];

export async function startServer(saveDirectory, { executable = islandServer, features = FEATURES, observeSessions = false } = {}) {
  if (!existsSync(executable)) throw Error('Chưa có máy chủ đảo. Chạy: dotnet build -c Release Backend/IslandServer');
  if (!existsSync(join(backend, 'Realtime/node_modules'))) throw Error('Thiếu thư viện. Chạy: npm ci --prefix Backend/Realtime');
  mkdirSync(saveDirectory, { recursive: true, mode: 0o700 });
  // Đảo gắn với mã mời, nên giữ mã cạnh tệp lưu để lần sau vào lại đúng đảo.
  const tokenFile = join(saveDirectory, 'invite.token');
  if (!existsSync(tokenFile)) writeFileSync(tokenFile, randomBytes(32).toString('hex'), { mode: 0o600 });
  const token = readFileSync(tokenFile, 'utf8').trim();
  const port = await freePort();
  const server = spawn(process.execPath, [join(backend, 'Realtime/server.mjs')], {
    env: {
      ...process.env, WINGS_ISLAND_SERVER: executable, WINGS_ISLAND_DIR: join(saveDirectory, 'island'),
      WINGS_REALTIME_TOKEN: token, WINGS_REALTIME_P1: '1', WINGS_REALTIME_FEATURES: features.join(','), WINGS_REALTIME_PORT: String(port),
    },
    stdio: observeSessions ? ['ignore', 'pipe', 'inherit', 'ipc'] : ['ignore', 'pipe', 'inherit'],
  });
  let initialReplies = 0;
  if (observeSessions) server.on('message', message => {
    if (message === 'island-ready') initialReplies++;
  });
  await new Promise((done, fail) => {
    server.once('exit', code => fail(Error('Máy chủ dừng ngay khi mở, mã ' + code)));
    server.once('error', fail);
    server.stdout.once('data', done);
  });
  server.stdout.resume();
  return {
    port, token,
    get initialReplies() { return initialReplies; },
    env: { WINGS_REALTIME_URL: 'http://127.0.0.1:' + port, WINGS_REALTIME_TOKEN: token },
    stop: () => new Promise(done => {
      if (server.exitCode !== null || server.signalCode !== null) return done();
      server.removeAllListeners('exit');
      server.once('exit', done);
      server.kill('SIGTERM');
    }),
  };
}

export function runGodot(args, env, { checkCleanup = false } = {}) {
  // Lỗi kịch bản chỉ dừng hàm đang chạy chứ không dừng Godot, nên lượt kiểm vẫn báo OK dù đã bỏ dở. Vì vậy phải đọc cả nhật ký.
  const watched = args.some(arg => arg.startsWith('res://tests/'));
  return new Promise((done, fail) => {
    const godot = spawn(process.env.GODOT || 'godot', ['--path', clientRoot, ...args], { env: { ...process.env, ...env }, stdio: watched ? ['inherit', 'pipe', 'pipe'] : 'inherit' });
    let broken = false;
    let leaked = false;
    if (watched) for (const [from, to] of [[godot.stdout, process.stdout], [godot.stderr, process.stderr]])
      createInterface({ input: from }).on('line', line => {
        broken ||= line.startsWith('SCRIPT ERROR'); to.write(line + '\n');
        // Lỗi giải phóng tài nguyên có thể xuất hiện sau khi Godot đã đóng tệp nhật ký.
        if (checkCleanup && /^(WARNING: .*ObjectDB instances were leaked|ERROR: .*resources? still in use at exit)/.test(line)) leaked = true;
        // Kịch bản kiểm không dịch được thì chẳng ai gọi thoát, Godot sẽ mở mãi.
        if (line.startsWith('ERROR: Failed to load script "res://tests/')) { broken = true; godot.kill(); }
      });
    godot.once('error', () => fail(Error('Không mở được Godot. Cài Godot 4 Standard và đặt GODOT=<đường dẫn> nếu lệnh godot không có trong PATH.')));
    godot.once('close', (code, signal) => {
      if (broken) console.error('Có lỗi kịch bản trong lúc kiểm, xem dòng SCRIPT ERROR ở trên.');
      done(broken || leaked ? 1 : code ?? (signal ? 1 : 0));
    });
  });
}
