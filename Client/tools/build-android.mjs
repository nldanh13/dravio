// Xuất bản Android.
//   node Client/tools/build-android.mjs          APK cài thử: Client/build/Dravio.apk
//   node Client/tools/build-android.mjs --aab    gói Google Play: Client/build/Dravio.aab (cần Android SDK 36)
//
// Biến môi trường:
//   DRAVIO_ANDROID_ABI                      chỉ cho máy ảo trong CI: kiến trúc mong đợi thay cho arm64-v8a
//   ANDROID_HOME, JAVA_HOME                 thư mục Android SDK và JDK 17 trở lên
//   DRAVIO_ANDROID_STAGING_ORIGINS          tùy chọn, địa chỉ https của máy chủ, phân cách bằng dấu phẩy
//   GODOT_ANDROID_KEYSTORE_RELEASE_PATH, _USER, _PASSWORD
//                                           khóa ký; bắt buộc với --aab. APK thiếu khóa thì dùng khóa thử trên máy này.
import { execFileSync, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { checkPackage } from './check-android-apk.mjs';
import { clientRoot } from './local-server.mjs';

const aab = process.argv.includes('--aab');
const env = { ...process.env };
for (const name of ['ANDROID_HOME', 'JAVA_HOME']) if (!env[name] || !existsSync(env[name])) throw Error(`Đặt ${name} trước khi xuất bản Android`);

const KEY = 'GODOT_ANDROID_KEYSTORE_RELEASE_';
if (!env[KEY + 'PATH']) {
  if (aab) throw Error(`Gói Google Play cần khóa ký thật: đặt ${KEY}PATH, ${KEY}USER và ${KEY}PASSWORD`);
  const keystore = join(homedir(), '.android', 'dravio-trial.keystore');
  if (!existsSync(keystore)) {
    mkdirSync(join(homedir(), '.android'), { recursive: true });
    execFileSync(join(env.JAVA_HOME, 'bin/keytool'), ['-genkeypair', '-keystore', keystore, '-storepass', 'dravio-trial', '-alias', 'trial',
      '-keyalg', 'RSA', '-keysize', '2048', '-validity', '10000', '-dname', 'CN=Dravio trial'], { stdio: 'inherit' });
  }
  Object.assign(env, { [KEY + 'PATH']: keystore, [KEY + 'USER']: 'trial', [KEY + 'PASSWORD']: 'dravio-trial' });
}

const origins = (env.DRAVIO_ANDROID_STAGING_ORIGINS ?? '').split(',').map(origin => origin.trim()).filter(Boolean);
for (const origin of origins) if (!/^https:\/\/[a-z0-9.-]+(?::\d{1,5})?$/.test(origin)) throw Error('Địa chỉ máy chủ phải có dạng https://tên-miền: ' + origin);
if (origins.length > 4) throw Error('Tối đa bốn địa chỉ máy chủ');

const godot = (...args) => {
  const run = spawnSync(env.GODOT || 'godot', ['--headless', '--path', clientRoot, ...args], { env, stdio: 'inherit' });
  if (run.error) throw run.error;
  if (run.status !== 0) throw Error('Godot dừng với mã ' + run.status);
};

const output = join(clientRoot, 'build', aab ? 'Dravio.aab' : 'Dravio.apk');
const built = join(clientRoot, 'data/server_origins.txt');
mkdirSync(join(clientRoot, 'build'), { recursive: true });
rmSync(output, { force: true });
try {
  if (origins.length) writeFileSync(built, origins.join(','));
  // Godot chỉ đọc đường dẫn SDK và JDK từ cài đặt của Editor.
  godot('--editor', '--script', 'res://tools/android_paths.gd');
  godot(...(aab ? ['--install-android-build-template'] : []), '--export-release', aab ? 'Google Play AAB' : 'Android APK', output);
} finally {
  rmSync(built, { force: true });
}
// Godot có thể trả mã 0 dù xuất lỗi, nên kiểm chính tệp ra.
if (!existsSync(output)) throw Error('Godot không tạo ra ' + output);
const errors = checkPackage(output, env.DRAVIO_ANDROID_ABI);
if (errors.length) throw Error(errors.join('\n'));
console.log(`${output} (${(statSync(output).size / 1048576).toFixed(1)} MB)`);
