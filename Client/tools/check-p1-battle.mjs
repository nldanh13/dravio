// node Client/tools/check-p1-battle.mjs — PvE trên đảo tạm, không cần faketime.
import { execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { clientRoot, FEATURES, runGodot, startServer } from './local-server.mjs';

const saves = mkdtempSync(join(tmpdir(), 'p1-battle-'));
try {
  const home = join(saves, 'user');
  mkdirSync(home);
  // Chỉ mô phỏng môi trường máy phát triển trong tiến trình tạo đảo thử.
  // Bước chuẩn bị P1 phải từ chối mọi cờ kế thừa trước cả lệnh hướng dẫn đầu tiên.
  const inherited = Object.fromEntries(FEATURES.map(name => ['DRAVIO_' + name.toUpperCase(), '1']));
  execFileSync('dotnet', ['run', '--project', resolve(clientRoot, '../Backend/QA/Playtester'),
    '-c', 'Release', '--', 'prepare-p1-battle', join(saves, 'island'), ...FEATURES],
    { stdio: 'inherit', env: { ...process.env, ...inherited } });
  for (const pass of ['fight', 'replay']) {
    const server = await startServer(saves, { features: [] });
    try {
      const result = join(saves, pass + '.txt');
      const code = await runGodot(['--headless', 'res://tests/p1_battle.tscn', '--', 'pve', pass],
        { ...server.env, APPDATA: home, XDG_DATA_HOME: home, P1_BATTLE_RESULT: result }, { checkCleanup: true });
      if (code !== 0) throw Error('P1 battle failed: ' + pass);
      // Do not accept a clean engine exit after an interrupted GDScript method.
      const saved = readFileSync(join(saves, 'fight.txt'), 'utf8');
      if (!saved || saved !== readFileSync(result, 'utf8')) throw Error('Battle changed after restart');
    } finally {
      await server.stop();
    }
  }
  console.log('P1 battle and replay after restart: OK');
} finally {
  rmSync(saves, { recursive: true, force: true });
}
