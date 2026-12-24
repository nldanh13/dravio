// node Client/tools/check-pause-resume.mjs — mô phỏng sự kiện vòng đời trên đảo P1 tạm.
import { mkdirSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { runGodot, startServer } from './local-server.mjs';

const saves = mkdtempSync(join(tmpdir(), 'p1-resume-'));
let server;
try {
  const home = join(saves, 'user');
  mkdirSync(home);
  const result = join(saves, 'resume.txt');
  server = await startServer(saves, { features: [] });
  const code = await runGodot(['--headless', 'res://tests/pause_resume.tscn'], {
    ...server.env, APPDATA: home, XDG_DATA_HOME: home, P1_RESUME_RESULT: result,
  });
  if (code !== 0 || readFileSync(result, 'utf8') !== 'OK') throw Error('P1 pause/resume failed');
  console.log('P1 pause/resume: OK');
} finally {
  await server?.stop();
  rmSync(saves, { recursive: true, force: true });
}
