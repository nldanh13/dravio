#!/usr/bin/env node
// Bot máy chủ (LateFuzzTests) gửi lệnh ngẫu nhiên lên một đảo lớn bật hết tính năng và ghi lại từng câu trả lời.
// Client phát lại các câu trả lời đó, vừa mở màn vừa bấm nút ngẫu nhiên. Có lỗi kịch bản hay lỗi bố cục thì hỏng.
//   node Client/tools/check-monkey.mjs [số lệnh] [hạt giống] [cỡ chữ]
//   node Client/tools/check-monkey.mjs --live [số lần bấm] [hạt giống] [cỡ chữ]
// --live: client tự bấm trên máy chủ thật với một đảo lớn; nút đang sáng mà bấm vào bị từ chối thì hỏng.
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { clientRoot, runGodot, startServer } from './local-server.mjs';

const live = process.argv[2] === '--live';
const [commands = '800', seed = '1', text = '1'] = process.argv.slice(live ? 3 : 2);
const botProject = ['run', '-c', 'Release', '--project', join(clientRoot, '..', 'Backend', 'IslandServer.Tests'), '--'];
const work = mkdtempSync(join(tmpdir(), 'dravio-monkey-'));
const home = { XDG_DATA_HOME: join(work, 'home'), APPDATA: join(work, 'home') };
async function playLive() {
  mkdirSync(home.XDG_DATA_HOME);
  let server = await startServer(work);
  try {
    if (await runGodot(['--headless', 'res://tests/live_session.tscn', '--', 'play'], { ...server.env, ...home })) throw Error('Không chơi xong hướng dẫn.');
    await server.stop();
    if (spawnSync('dotnet', [...botProject, '--seed-late', work, seed], { stdio: 'inherit' }).status !== 0) throw Error('Không dựng được đảo lớn.');
    server = await startServer(work);
    process.exitCode = await runGodot(['--headless', 'res://tests/replay_fuzz.tscn', '--', 'live', seed, text, commands], { ...server.env, ...home });
  } finally {
    await server.stop();
  }
}
function replay() {
  const frames = join(work, 'frames');
  const made = spawnSync('dotnet', [...botProject, '--fuzz'],
    { stdio: 'inherit', env: { ...process.env, DRAVIO_FUZZ_FRAMES: frames, DRAVIO_FUZZ_ITERATIONS: commands, DRAVIO_FUZZ_SEED: seed } });
  if (made.status !== 0) throw Error('Bot máy chủ không chạy xong.');
  return runGodot(['--headless', 'res://tests/replay_fuzz.tscn', '--', frames, seed, text], home);
}
try {
  if (live) await playLive();
  else process.exitCode = await replay();
} finally {
  rmSync(work, { recursive: true, force: true });
}
