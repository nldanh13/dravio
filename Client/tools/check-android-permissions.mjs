// Chặn quyền Android lạ trước khi APK rời CI.
//
// Plugin hoặc SDK bên thứ ba có thể chèn quyền vào AndroidManifest.xml lúc
// Gradle gộp manifest. Google Play từ chối bản cập nhật nếu quyền thực tế
// lệch với khai báo Data Safety. Script có hai chế độ:
//   node Client/tools/check-android-permissions.mjs            quét manifest/gradle trong Client/Assets và Client/Packages
//   node Client/tools/check-android-permissions.mjs --apk x.apk đọc quyền trong APK đã build bằng aapt2
// aapt2 lấy từ biến AAPT2, hoặc build-tools mới nhất trong ANDROID_HOME/ANDROID_SDK_ROOT.
import {readFileSync, readdirSync, existsSync} from 'node:fs';
import {dirname, resolve, join, relative} from 'node:path';
import {fileURLToPath} from 'node:url';
import {execFileSync} from 'node:child_process';

const tools = dirname(fileURLToPath(import.meta.url));
const client = resolve(tools, '..');

export function loadPolicy(path = resolve(tools, 'android-permissions.json')) {
  return JSON.parse(readFileSync(path, 'utf8'));
}

// aapt2 dump permissions: "uses-permission: name='android.permission.INTERNET'"
// and "permission: <pkg>.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION" (declared, not requested).
export function parseAapt2(text) {
  const out = new Set();
  for (const line of text.split(/\r?\n/)) {
    const m = line.match(/^\s*uses-permission(?:-sdk-23)?:\s*name='([^']+)'/);
    if (m) out.add(m[1]);
  }
  return [...out].sort();
}

// Plain-text manifests and Gradle files in the Unity project (before merging).
export function parseManifestSource(text) {
  const out = new Set();
  for (const [tag] of text.matchAll(/<uses-permission(?:-sdk-23)?\b[^>]*>/g)) {
    const name = tag.match(/android:name\s*=\s*"([^"]+)"/);
    // tools:node="remove" strips a permission a library adds; that is the fix, not a leak.
    if (name && !/tools:node\s*=\s*"remove"/.test(tag)) out.add(name[1]);
  }
  return [...out].sort();
}

export function evaluate(permissions, policy) {
  const allowed = new Set(policy.allowed);
  const denied = [], unknown = [];
  for (const p of permissions) {
    if (Object.hasOwn(policy.always_denied, p)) denied.push({permission: p, reason: policy.always_denied[p]});
    else if (!allowed.has(p) && !policy.allowed_app_scoped_suffixes.some(s => p.endsWith(s))) unknown.push(p);
  }
  return {ok: denied.length === 0 && unknown.length === 0, denied, unknown};
}

function findAapt2() {
  if (process.env.AAPT2) return process.env.AAPT2;
  const sdk = process.env.ANDROID_HOME || process.env.ANDROID_SDK_ROOT;
  if (!sdk) throw Error('Không tìm thấy aapt2: đặt AAPT2 hoặc ANDROID_HOME');
  const bt = join(sdk, 'build-tools');
  const versions = readdirSync(bt).sort((a, b) => a.localeCompare(b, undefined, {numeric: true}));
  for (const v of versions.reverse()) {
    const p = join(bt, v, 'aapt2');
    if (existsSync(p)) return p;
  }
  throw Error('Không có aapt2 trong ' + bt);
}

function sourceFiles() {
  const files = [];
  const walk = dir => {
    if (!existsSync(dir)) return;
    for (const e of readdirSync(dir, {withFileTypes: true})) {
      const p = join(dir, e.name);
      if (e.isDirectory()) walk(p);
      else if (/^AndroidManifest.*\.xml$|\.gradle(\.kts)?$/i.test(e.name)) files.push(p);
    }
  };
  walk(resolve(client, 'Assets'));
  walk(resolve(client, 'Packages'));
  walk(resolve(client, 'Optional'));
  return files;
}

function main(argv) {
  const policy = loadPolicy();
  const apkIndex = argv.indexOf('--apk');
  let permissions, source;
  if (apkIndex >= 0) {
    const apk = argv[apkIndex + 1];
    if (!apk || !existsSync(apk)) throw Error('Thiếu APK: ' + apk);
    permissions = parseAapt2(execFileSync(findAapt2(), ['dump', 'permissions', apk], {encoding: 'utf8'}));
    source = 'apk';
    // An APK with no INTERNET permission means aapt2 output changed or the build is broken.
    if (!permissions.includes('android.permission.INTERNET')) throw Error('APK thiếu INTERNET; kiểm tra lại aapt2 output');
  } else {
    const seen = new Set();
    for (const f of sourceFiles()) {
      for (const p of parseManifestSource(readFileSync(f, 'utf8'))) seen.add(p);
    }
    permissions = [...seen].sort();
    source = 'project-sources';
  }
  const result = evaluate(permissions, policy);
  console.log(JSON.stringify({status: result.ok ? 'PASS' : 'FAIL', source, permissions, ...result}));
  if (!result.ok) {
    for (const d of result.denied) console.error(`::error::Quyền bị cấm ${d.permission}: ${d.reason}`);
    for (const u of result.unknown) console.error(`::error::Quyền chưa có trong Client/tools/android-permissions.json: ${u}`);
    process.exitCode = 1;
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main(process.argv.slice(2));
