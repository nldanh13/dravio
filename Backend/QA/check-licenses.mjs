// Static licensing guard: npm locks, NuGet references, Unity packages, fonts,
// audio, bundled binaries and art packs against Backend/QA/license-policy.json.
// It reads only what is committed. It does not replace legal review.
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join, relative, resolve, dirname, extname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const FONT = new Set(['.ttf', '.otf', '.ttc', '.woff', '.woff2']);
const AUDIO = new Set(['.wav', '.mp3', '.ogg', '.aif', '.aiff', '.flac', '.m4a', '.opus']);
const BINARY = new Set(['.dll', '.aar', '.jar', '.so', '.a', '.dylib', '.bundle', '.framework', '.xcframework']);
const ART = new Set(['.png', '.jpg', '.jpeg', '.psd', '.fbx', '.tga', '.exr']);
const FONT_LICENSES = new Set(['OFL-1.1', 'Apache-2.0']);
const SKIP = new Set(['.git', 'node_modules', 'Library', 'Temp', 'obj', 'bin', 'Logs', 'UserSettings']);

// SPDX expression: every AND term needs one allowed alternative of its OR group.
export function spdxAllowed(expression, allowed, denied) {
  if (typeof expression !== 'string' || !expression.trim()) return false;
  if (denied.test(expression)) return false;
  const text = expression.replace(/[()]/g, ' ');
  return text.split(/\s+AND\s+/).every(term =>
    term.split(/\s+OR\s+/).some(id => allowed.has(id.trim())));
}

// OS/2 fsType: 0x0002 restricted, 0x0200 bitmap-only embedding.
export function fontEmbedding(bytes) {
  if (bytes.length < 12) return null;
  const tables = bytes.readUInt16BE(4);
  for (let i = 0; i < tables; i++) {
    const at = 12 + i * 16;
    if (at + 16 > bytes.length) return null;
    if (bytes.toString('latin1', at, at + 4) !== 'OS/2') continue;
    const offset = bytes.readUInt32BE(at + 8);
    return offset + 10 <= bytes.length ? bytes.readUInt16BE(offset + 8) : null;
  }
  return null;
}

function walk(root, dir, out) {
  if (!existsSync(dir)) return;
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (SKIP.has(entry.name)) continue;
    const path = join(dir, entry.name);
    if (entry.isSymbolicLink()) throw Error('Unexpected symlink: ' + relative(root, path));
    const ext = extname(entry.name).toLowerCase();
    // Bundles/frameworks are directories on Apple platforms.
    if (entry.isDirectory() && !BINARY.has(ext)) { walk(root, path, out); continue; }
    out.push(relative(root, path).split('\\').join('/'));
  }
}

export function checkLicenses(root, policy) {
  const errors = [], pending = [];
  const allowed = new Set(policy.code.allowed);
  const denied = new RegExp(policy.code.denied_pattern);
  const read = path => readFileSync(join(root, path), 'utf8');

  for (const lock of policy.npm_locks) {
    if (!existsSync(join(root, lock))) { errors.push(lock + ': missing lockfile'); continue; }
    const doc = JSON.parse(read(lock));
    for (const [name, pkg] of Object.entries(doc.packages ?? {})) {
      if (!name) continue;
      if (!spdxAllowed(pkg.license, allowed, denied))
        errors.push(`${lock}: ${name.replace(/^.*node_modules\//, '')}@${pkg.version} license ${pkg.license ?? 'missing'}`);
    }
  }

  const files = [];
  walk(root, root, files);
  for (const file of files.filter(f => f.endsWith('.csproj'))) {
    for (const m of read(file).matchAll(/<PackageReference\s+Include="([^"]+)"/g)) {
      const entry = policy.nuget[m[1]];
      if (!entry) errors.push(`${file}: NuGet ${m[1]} not in license policy`);
      else if (!spdxAllowed(entry.license, allowed, denied)) errors.push(`${file}: NuGet ${m[1]} license ${entry.license}`);
    }
  }

  const unityFiles = ['Client/Packages/manifest.json', 'Client/Packages/packages-lock.json',
    ...files.filter(f => /^Client\/Optional\/[^/]+\/package\.json$/.test(f))];
  for (const file of unityFiles) {
    if (!existsSync(join(root, file))) continue;
    for (const name of Object.keys(JSON.parse(read(file)).dependencies ?? {})) {
      if (name.startsWith(policy.unity.first_party_prefix)) continue;
      const entry = policy.unity.third_party[name];
      if (!entry) errors.push(`${file}: Unity package ${name} not in license policy`);
      else if (!spdxAllowed(entry.license, allowed, denied)) errors.push(`${file}: Unity package ${name} license ${entry.license}`);
    }
  }

  const scoped = files.filter(f => policy.assets_scan.some(s => f === s || f.startsWith(s + '/')));
  for (const file of scoped) {
    const ext = extname(file).toLowerCase();
    if (FONT.has(ext)) {
      const entry = policy.fonts[file];
      if (!entry) { errors.push(`${file}: font not in license policy`); continue; }
      if (!FONT_LICENSES.has(entry.license)) errors.push(`${file}: font license ${entry.license}`);
      const licence = join(dirname(file), entry.license_file ?? '');
      if (!entry.license_file || !existsSync(join(root, licence))) errors.push(`${file}: missing ${licence}`);
      else if (entry.license === 'OFL-1.1' && !read(licence).includes('SIL Open Font License'))
        errors.push(`${licence}: not an OFL text`);
      const fsType = fontEmbedding(readFileSync(join(root, file)));
      if (fsType === null) errors.push(`${file}: unreadable OS/2 table`);
      else if (fsType & 0x0202) errors.push(`${file}: embedding restricted (fsType ${fsType})`);
    } else if (AUDIO.has(ext)) {
      const entry = policy.audio[file];
      if (!entry || !entry.source || !entry.license || !entry.receipt)
        errors.push(`${file}: audio needs source, license and receipt in license policy`);
    } else if (BINARY.has(ext)) {
      const entry = policy.binaries[file];
      if (!entry) errors.push(`${file}: bundled binary not in license policy`);
      else if (!spdxAllowed(entry.license, allowed, denied)) errors.push(`${file}: binary license ${entry.license}`);
    }
  }

  const packs = new Set(scoped.filter(f => ART.has(extname(f).toLowerCase()) && /\/Resources\/Skins\/[^/]+\//.test(f))
    .map(f => f.replace(/(\/Resources\/Skins\/[^/]+)\/.*$/, '$1')));
  for (const pack of [...packs].sort()) {
    const entry = policy.art_packs[pack];
    if (!entry) errors.push(`${pack}: art pack not in license policy`);
    else if (entry.status === 'pending') pending.push(`${pack}: ${entry.note ?? 'provenance pending'}`);
    else if (entry.status !== 'cleared' || !entry.source || !entry.license)
      errors.push(`${pack}: art pack needs status cleared, source and license`);
  }
  return { errors: [...new Set(errors)].sort(), pending };
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const root = resolve(fileURLToPath(new URL('../..', import.meta.url)));
  const policy = JSON.parse(readFileSync(join(root, 'Backend/QA/license-policy.json'), 'utf8'));
  const release = process.argv.includes('--release');
  const { errors, pending } = checkLicenses(root, policy);
  const fail = errors.length > 0 || (release && pending.length > 0);
  console.log(JSON.stringify({ status: fail ? 'FAIL' : 'PASS', release,
    scope: 'committed npm/NuGet/Unity manifests, fonts, audio, binaries and art packs; not a legal opinion',
    errors, pending }, null, 1));
  if (fail) process.exitCode = 1;
}
