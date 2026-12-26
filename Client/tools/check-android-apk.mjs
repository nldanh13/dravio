// Kiểm APK hoặc AAB đã xuất: quyền, kiến trúc, SDK đích, không lẫn tệp test, thư viện chạy được trên máy trang nhớ 16 KiB.
//   node Client/tools/check-android-apk.mjs <tệp.apk|tệp.aab>
// aapt2 lấy từ biến AAPT2, build-tools mới nhất trong ANDROID_HOME, hoặc PATH. AAB được kiểm phần không cần đọc manifest.
import { execFileSync } from 'node:child_process';
import { closeSync, existsSync, openSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

export const loadPolicy = () => JSON.parse(readFileSync(new URL('android-permissions.json', import.meta.url), 'utf8'));

/** Quyền được yêu cầu trong kết quả `aapt2 dump permissions`. */
export function parsePermissions(text) {
  return [...new Set([...text.matchAll(/^\s*uses-permission(?:-sdk-23)?:\s*name='([^']+)'/gm)].map(found => found[1]))].sort();
}

export function permissionErrors(permissions, policy) {
  return permissions.filter(p => !policy.allowed.includes(p) && !policy.allowed_app_scoped_suffixes.some(suffix => p.endsWith(suffix)))
    .map(p => Object.hasOwn(policy.always_denied, p) ? `Quyền bị cấm ${p}: ${policy.always_denied[p]}` : `Quyền chưa có trong android-permissions.json: ${p}`);
}

export function fileErrors(names, abi = 'arm64-v8a') {
  const errors = names.filter(name => /assets\/(?:tests|tools)\//.test(name)).map(name => 'Tệp test hoặc công cụ lọt vào bản xuất: ' + name);
  const libraries = names.filter(name => /(?:^|\/)lib\/[^/]+\/.*\.so$/.test(name));
  if (!libraries.some(name => name.endsWith(abi + '/libgodot_android.so'))) errors.push('Thiếu thư viện Godot ' + abi);
  errors.push(...libraries.filter(name => !name.includes(`lib/${abi}/`)).map(name => `Kiến trúc ngoài ${abi}: ` + name));
  if (!names.some(name => name.endsWith('assets/data/strings.json'))) errors.push('Thiếu bảng chữ');
  return errors;
}

/** Căn lề PT_LOAD nhỏ nhất, hoặc null nếu không đo được trong ELF 64-bit little-endian. */
export function loadAlignment(elf) {
  if (elf.length < 64 || elf.toString('latin1', 0, 6) !== '\x7fELF\x02\x01') return null;
  const table = Number(elf.readBigUInt64LE(32)), size = elf.readUInt16LE(54), count = elf.readUInt16LE(56);
  if (table < 64 || size < 56 || table + count * size > elf.length) return null;
  let smallest = Infinity;
  for (let i = 0; i < count; i++) {
    const at = table + i * size;
    if (elf.readUInt32LE(at) === 1) smallest = Math.min(smallest, Number(elf.readBigUInt64LE(at + 48)));
  }
  return smallest === Infinity ? null : smallest;
}

function aapt2() {
  if (process.env.AAPT2) return process.env.AAPT2;
  const tools = process.env.ANDROID_HOME && join(process.env.ANDROID_HOME, 'build-tools');
  if (tools && existsSync(tools)) {
    for (const version of readdirSync(tools).sort((a, b) => b.localeCompare(a, undefined, { numeric: true }))) {
      const path = join(tools, version, process.platform === 'win32' ? 'aapt2.exe' : 'aapt2');
      if (existsSync(path)) return path;
    }
  }
  return 'aapt2';
}

export function checkPackage(path, abi) {
  const run = (command, args, options) => execFileSync(command, args, { encoding: 'utf8', maxBuffer: 1 << 28, ...options });
  const tar = process.platform === 'win32' && process.env.SystemRoot && join(process.env.SystemRoot, 'System32', 'tar.exe');
  const systemTar = tar && existsSync(tar);
  function readArchive(name) {
    const encoding = name ? 'buffer' : 'utf8';
    if (!systemTar) return run('unzip', name ? ['-p', path, name] : ['-Z1', path], { encoding });

    // tar của Windows đọc được ZIP nhưng có thể làm mất dấu tiếng Việt trên đường dẫn.
    // Mở lại từ đầu mỗi lượt và chỉ đọc ra stdout, không giải nén ra thư mục game.
    const fd = openSync(path, 'r');
    try {
      return run(tar, name ? ['-xOf', '-', name] : ['-tf', '-'], { encoding, stdio: [fd, 'pipe', 'pipe'] });
    } finally {
      closeSync(fd);
    }
  }
  const names = readArchive().split(/\r?\n/).filter(Boolean);
  const errors = fileErrors(names, abi);
  for (const name of names.filter(n => n.endsWith('.so'))) {
    const alignment = loadAlignment(readArchive(name));
    if (alignment === null) errors.push(`${name}: không đọc được căn lề PT_LOAD của ELF 64-bit`);
    else if (alignment < 16384) errors.push(`${name}: căn ${alignment} byte, Google Play cần 16 KiB`);
  }
  if (path.endsWith('.apk')) {
    const permissions = parsePermissions(run(aapt2(), ['dump', 'permissions', path]));
    if (!permissions.includes('android.permission.INTERNET')) errors.push('APK thiếu quyền INTERNET');
    errors.push(...permissionErrors(permissions, loadPolicy()));
    const badging = run(aapt2(), ['dump', 'badging', path]);
    if (!badging.includes("package: name='com.wingstolight.game'")) errors.push('Sai package id');
    if (Number(/targetSdkVersion:'(\d+)'/.exec(badging)?.[1] ?? 0) < 36) errors.push('targetSdkVersion dưới 36');
    if (/application-debuggable/.test(badging)) errors.push('APK là bản debug');
  }
  return errors;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const errors = checkPackage(process.argv[2]);
  console.log(errors.join('\n') || 'Bản Android: OK');
  process.exitCode = errors.length ? 1 : 0;
}
