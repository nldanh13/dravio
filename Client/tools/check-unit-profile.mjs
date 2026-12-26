// node Client/tools/check-unit-profile.mjs [--gpu]
// Chạy cả bộ unit trên hồ sơ giả đã có góc nhìn và vật phẩm từng xem.
import assert from 'node:assert/strict';
import { mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { runGodot } from './local-server.mjs';

const home = mkdtempSync(join(tmpdir(), 'wings-unit-'));
try {
  const gpu = process.argv.includes('--gpu');
  const dataDir = root => process.platform === 'darwin' ? join(root, 'Library', 'Application Support') : root;
  const saved = root => join(dataDir(root), 'godot', 'app_userdata', 'WingsToLight');
  const profile = saved(home);
  mkdirSync(profile, { recursive: true });
  const samples = {
    'visit.cfg': '[visit]\nuid="LOCAL_TEST"\nat=12000\nview=Vector3(35, -25, 63)\n',
    'seen_items.cfg': '[seen]\nLOCAL_TEST="ITM_008"\n',
  };
  for (const [file, text] of Object.entries(samples)) writeFileSync(join(profile, file), text);
  // GPU tạo bộ nhớ đệm shader trước _ready. Tách hồ sơ từ lúc mở tiến trình.
  // Headless vẫn khởi động trên hồ sơ mẫu để kiểm tra cách chạy Godot trực tiếp.
  const root = gpu ? join(home, 'gpu') : home;
  if (gpu) {
    mkdirSync(saved(root), { recursive: true });
    // Cảnh kiểm chuyển động cần thiết lập cố định dù hệ điều hành tắt hoạt ảnh.
    writeFileSync(join(saved(root), 'settings.cfg'), '[display]\nreduced_motion=false\nhigh_contrast=false\n');
  }
  const mode = gpu ? ['--rendering-method', 'gl_compatibility'] : ['--headless'];
  const log = join(home, 'unit.log');
  const code = await runGodot([...mode, '--log-file', log, 'res://tests/run_tests.tscn'], {
    HOME: root, XDG_DATA_HOME: dataDir(root), APPDATA: dataDir(root),
    WINGS_UNIT_PROFILE: saved(root).replaceAll('\\', '/'),
  });
  const output = readFileSync(log, 'utf8');
  assert.ok(!output.includes('_save_to_cache'), 'Godot không ghi được bộ nhớ đệm shader');
  assert.ok(/^[1-9]\d* tests, 0 failures\s*$/m.test(output), 'Bộ unit chưa đạt hoặc chưa chạy xong');
  assert.equal(code, 0, 'Bộ unit phải chạy thành công');
  for (const [file, text] of Object.entries(samples))
    assert.equal(readFileSync(join(profile, file), 'utf8'), text, 'Bộ unit đã sửa ' + file);
  assert.deepEqual(readdirSync(profile).filter(name => name !== 'logs').sort(), Object.keys(samples).sort());
  if (gpu) {
    const files = readdirSync(saved(root));
    for (const file of Object.keys(samples)) assert.ok(files.includes(file), 'Thiếu tệp thử ' + file);
  }
  console.log('check-unit-profile: OK');
} finally {
  rmSync(home, { recursive: true, force: true });
}
