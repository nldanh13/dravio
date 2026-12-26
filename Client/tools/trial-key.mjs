// Khóa ký thử dùng chung cho máy tính này và GitHub Actions. APK cùng khóa cài đè được lên nhau và giữ dữ liệu trong máy.
//   node Client/tools/trial-key.mjs --copy     tạo khóa nếu chưa có, rồi chép vào bộ nhớ tạm để dán vào secret WINGS_TRIAL_KEYSTORE
// Mật khẩu nằm công khai trong mã, nên nội dung tệp khóa mới là phần phải giữ kín. Không dùng khóa này để phát hành.
import { execFileSync } from 'node:child_process';
import { chmodSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { homedir, tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

export const TRIAL_USER = 'trial';
export const TRIAL_PASSWORD = 'wings-trial';
const SUBJECT = 'Wings to Light trial';
const DAYS = '10000';

export function trialKeystore(home = homedir(), env = process.env) {
  const keystore = join(home, '.android', 'wings-trial.keystore');
  if (existsSync(keystore)) return keystore;
  mkdirSync(join(home, '.android'), { recursive: true });
  const keytool = env.JAVA_HOME && join(env.JAVA_HOME, 'bin', process.platform === 'win32' ? 'keytool.exe' : 'keytool');
  if (keytool && existsSync(keytool)) {
    execFileSync(keytool, ['-genkeypair', '-keystore', keystore, '-storepass', TRIAL_PASSWORD, '-alias', TRIAL_USER,
      '-keyalg', 'RSA', '-keysize', '2048', '-validity', DAYS, '-dname', 'CN=' + SUBJECT], { stdio: 'inherit' });
  } else {
    withOpenssl(keystore, env);
  }
  chmodSync(keystore, 0o600);
  return keystore;
}

// Máy chỉ tải APK từ GitHub thì thường không có JDK, nhưng Git cho Windows có sẵn openssl.
function withOpenssl(keystore, env) {
  const bundled = join(env.ProgramFiles ?? '', 'Git', 'usr', 'bin', 'openssl.exe');
  const openssl = env.ProgramFiles && existsSync(bundled) ? bundled : 'openssl';
  const folder = mkdtempSync(join(tmpdir(), 'trial-key-'));
  const key = join(folder, 'key.pem'), cert = join(folder, 'cert.pem');
  const run = (...args) => execFileSync(openssl, args, { stdio: 'pipe' });
  try {
    run('req', '-x509', '-newkey', 'rsa:2048', '-sha256', '-nodes', '-days', DAYS, '-subj', '/CN=' + SUBJECT, '-keyout', key, '-out', cert);
    run('pkcs12', '-export', '-inkey', key, '-in', cert, '-name', TRIAL_USER, '-passout', 'pass:' + TRIAL_PASSWORD, '-out', keystore);
  } catch (error) {
    rmSync(keystore, { force: true });
    if (error.code === 'ENOENT') throw Error('Cần Git cho Windows, openssl hoặc JAVA_HOME để tạo khóa thử');
    throw error;
  } finally {
    rmSync(folder, { recursive: true, force: true });
  }
}

function copy(text) {
  const [command, ...args] = { win32: ['clip'], darwin: ['pbcopy'] }[process.platform] ?? ['xclip', '-selection', 'clipboard'];
  execFileSync(command, args, { input: text, stdio: ['pipe', 'ignore', 'inherit'] });
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  if (process.argv[2] !== '--copy') throw Error('Cách dùng: node Client/tools/trial-key.mjs --copy');
  const keystore = trialKeystore();
  copy(readFileSync(keystore).toString('base64'));
  console.log(`Đã chép khóa thử vào bộ nhớ tạm. Dán vào secret WINGS_TRIAL_KEYSTORE trên GitHub, không gửi cho ai.\nTệp gốc: ${keystore}`);
}
