// node Client/tools/check-unit-profile.mjs
// Chạy cả bộ unit trên hồ sơ giả đã có góc nhìn và vật phẩm từng xem.
import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { runGodot } from './local-server.mjs';

const home = mkdtempSync(join(tmpdir(), 'dravio-unit-'));
try {
  const data = process.platform === 'darwin' ? join(home, 'Library', 'Application Support') : home;
  const profile = join(data, 'godot', 'app_userdata', 'Dravio');
  mkdirSync(profile, { recursive: true });
  const samples = {
    'visit.cfg': '[visit]\nuid="LOCAL_TEST"\nat=12000\nview=Vector3(35, -25, 63)\n',
    'seen_items.cfg': '[seen]\nLOCAL_TEST="ITM_008"\n',
  };
  for (const [file, text] of Object.entries(samples)) writeFileSync(join(profile, file), text);
  const code = await runGodot(['--headless', 'res://tests/run_tests.tscn'], {
    HOME: home, XDG_DATA_HOME: data, APPDATA: data,
  });
  assert.equal(code, 0, 'Bộ unit phải chạy thành công');
  for (const [file, text] of Object.entries(samples))
    assert.equal(readFileSync(join(profile, file), 'utf8'), text, 'Bộ unit đã sửa ' + file);
  assert.deepEqual(readdirSync(profile).filter(name => name !== 'logs').sort(), Object.keys(samples).sort());
  console.log('check-unit-profile: OK');
} finally {
  rmSync(home, { recursive: true, force: true });
}
