#!/usr/bin/env node
// Bot máy chủ (LateFuzzTests) gửi lệnh ngẫu nhiên lên một đảo lớn bật hết tính năng và ghi lại từng câu trả lời.
// Client phát lại các câu trả lời đó, vừa mở màn vừa bấm nút ngẫu nhiên. Có lỗi kịch bản hay lỗi bố cục thì hỏng.
//   node Client/tools/check-monkey.mjs [số lệnh] [hạt giống] [cỡ chữ]
import { spawnSync } from 'node:child_process';
import { mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { clientRoot, runGodot } from './local-server.mjs';

const [commands = '800', seed = '1', text = '1'] = process.argv.slice(2);
const work = mkdtempSync(join(tmpdir(), 'dravio-monkey-'));
try {
  const frames = join(work, 'frames');
  const made = spawnSync('dotnet', ['run', '-c', 'Release', '--project', join(clientRoot, '..', 'Backend', 'IslandServer.Tests'), '--', '--fuzz'],
    { stdio: 'inherit', env: { ...process.env, DRAVIO_FUZZ_FRAMES: frames, DRAVIO_FUZZ_ITERATIONS: commands, DRAVIO_FUZZ_SEED: seed } });
  if (made.status !== 0) throw Error('Bot máy chủ không chạy xong.');
  const home = { XDG_DATA_HOME: join(work, 'home'), APPDATA: join(work, 'home') };
  process.exitCode = await runGodot(['--headless', 'res://tests/replay_fuzz.tscn', '--', frames, seed, text], home);
} finally {
  rmSync(work, { recursive: true, force: true });
}
