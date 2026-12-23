// Balance config hand-off for live realms (Config Hot-Reload Desync).
//
// The operator uploads a reviewed bundle (for example to Cloudflare R2), then
// atomically replaces one small descriptor file on the realm host. This module
// never downloads or executes the bundle: the host only announces its version,
// digest and URL on the periodic social `state` push (the heartbeat). Clients
// fetch it silently and switch at their next scene transition.
//
// For GRACE_SECONDS after a publish both the previous and the new version are
// accepted. After that, a session still reporting the old version is refused
// with CONFIG_UPDATE_REQUIRED and must reload. Only two versions exist at once.
//
// P1 lock: a descriptor must name the exact SHA-256 of GameData/p1-freeze.json
// that this host was built from. A bundle produced from another lock (an
// unreviewed price change) is rejected and the current version stays live.
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { readFile, stat } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

export const GRACE_SECONDS = 15 * 60;
export const BASELINE_VERSION = 1; // ConfigVersion the Unity client and island worker ship with.
const MAX_DESCRIPTOR = 4096;
const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');
const hex64 = value => typeof value === 'string' && /^[a-f0-9]{64}$/.test(value);
const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');

export function freezeDigest(path = resolve(root, 'GameData/p1-freeze.json')) {
  return sha256(readFileSync(path));
}

export function baseline(freeze = freezeDigest()) {
  return { schema_ver: 1, config_version: BASELINE_VERSION, freeze_sha256: freeze,
    bundle_sha256: freeze, bundle_bytes: 0, url: null };
}

// Strict, closed descriptor. Unknown keys or a future schema are refused.
export function parseDescriptor(text, freeze = freezeDigest()) {
  if (typeof text !== 'string' || Buffer.byteLength(text) > MAX_DESCRIPTOR) throw Error('Invalid config descriptor');
  let d;
  try { d = JSON.parse(text); } catch { throw Error('Invalid config descriptor'); }
  const keys = ['schema_ver', 'config_version', 'freeze_sha256', 'bundle_sha256', 'bundle_bytes', 'url'];
  if (!d || typeof d !== 'object' || Array.isArray(d) ||
      Object.keys(d).some(k => !keys.includes(k)) || keys.some(k => !Object.hasOwn(d, k)))
    throw Error('Invalid config descriptor');
  if (d.schema_ver !== 1) throw Error('Unsupported config descriptor');
  if (!Number.isInteger(d.config_version) || d.config_version < BASELINE_VERSION || d.config_version > 2 ** 31 - 1)
    throw Error('Invalid config version');
  if (!hex64(d.freeze_sha256) || !hex64(d.bundle_sha256)) throw Error('Invalid config digest');
  if (d.freeze_sha256 !== freeze) throw Error('Config bundle was built from another P1 freeze lock');
  if (!Number.isInteger(d.bundle_bytes) || d.bundle_bytes < 0 || d.bundle_bytes > 8 * 1024 * 1024)
    throw Error('Invalid config size');
  if (d.config_version === BASELINE_VERSION) {
    if (d.url !== null || d.bundle_sha256 !== freeze || d.bundle_bytes !== 0) throw Error('Baseline is built in');
  } else {
    let url;
    try { url = new URL(d.url); } catch { throw Error('Invalid config URL'); }
    // Public CDN object only: HTTPS, no credentials, query or fragment.
    if (url.protocol !== 'https:' || url.username || url.password || url.search || url.hash ||
        d.url.length > 512 || !d.bundle_bytes) throw Error('Invalid config URL');
  }
  return Object.freeze({ ...d });
}

// Pure two-version window. `now` returns Unix seconds (server clock only).
export function createConfigWindow({ initial = baseline(), grace = GRACE_SECONDS, now = () => Math.floor(Date.now() / 1000) } = {}) {
  let current = initial, previous = null, until = 0;
  const live = () => {
    if (previous && now() >= until) previous = null;
    return previous;
  };
  return {
    get current() { return current; },
    get previous() { return live(); },
    // A version moves forward only. Republishing the same descriptor is a no-op.
    publish(next) {
      if (next.config_version === current.config_version) {
        if (next.bundle_sha256 !== current.bundle_sha256) throw Error('Config version reused with another bundle');
        return false;
      }
      if (next.config_version < current.config_version) throw Error('Config version must increase');
      previous = current;
      until = now() + grace;
      current = next;
      return true;
    },
    accepts(version) {
      if (version === current.config_version) return true;
      const old = live();
      return !!old && version === old.config_version;
    },
    heartbeat() {
      const old = live();
      return {
        config_version: current.config_version, config_sha256: current.bundle_sha256,
        config_bytes: current.bundle_bytes, config_url: current.url,
        ...(old ? { config_previous: old.config_version, config_grace_until: until } : {}),
      };
    },
  };
}

// Host side: watch one descriptor file. Errors keep the live version and are
// reported without the file contents. `onChange` runs after a version change.
export async function createConfigChannel({ path = process.env.DRAVIO_REALM_CONFIG, onChange = () => {},
  onError = message => process.stderr.write(message + '\n'), interval = 10000, now, grace } = {}) {
  const freeze = freezeDigest();
  const window = createConfigWindow({ initial: baseline(freeze), now, grace });
  if (!path) return { window, heartbeat: () => window.heartbeat(), accepts: v => window.accepts(v), reload: async () => false, close() {} };
  let signature = '';
  async function reload() {
    let text;
    try {
      const info = await stat(path);
      if (!info.isFile() || info.size > MAX_DESCRIPTOR) throw Error('Invalid config descriptor');
      text = await readFile(path, 'utf8');
    } catch (error) {
      if (error.code === 'ENOENT') return false;
      onError('Realm config descriptor unreadable; keeping version ' + window.current.config_version + '.');
      return false;
    }
    if (text === signature) return false;
    try {
      const changed = window.publish(parseDescriptor(text, freeze));
      signature = text;
      if (changed) onChange(window.heartbeat());
      return changed;
    } catch (error) {
      onError('Realm config rejected (' + error.message + '); keeping version ' + window.current.config_version + '.');
      return false;
    }
  }
  // Startup refuses an invalid descriptor instead of silently serving baseline.
  let text = null;
  try { text = await readFile(path, 'utf8'); }
  catch (error) { if (error.code !== 'ENOENT') throw error; }
  if (text !== null) {
    window.publish(parseDescriptor(text, freeze));
    // The first descriptor at boot replaces baseline without a grace window:
    // no session has seen the baseline from this process yet.
    signature = text;
  }
  const timer = setInterval(() => { reload(); }, interval);
  timer.unref?.();
  const onHangup = () => { reload(); };
  process.on('SIGHUP', onHangup);
  return {
    window, reload,
    heartbeat: () => window.heartbeat(),
    accepts: v => window.accepts(v),
    close() { clearInterval(timer); process.off('SIGHUP', onHangup); },
  };
}

// Operator helper: describe a bundle file that is about to be uploaded.
//   node config.mjs describe <bundle.json> <config_version> <https-url>
//   node config.mjs check <descriptor.json>
async function main() {
  const [op, file, version, url] = process.argv.slice(2);
  if (op === 'describe' && file && version && url) {
    const bytes = await readFile(file);
    const d = { schema_ver: 1, config_version: Number(version), freeze_sha256: freezeDigest(),
      bundle_sha256: sha256(bytes), bundle_bytes: bytes.length, url };
    parseDescriptor(JSON.stringify(d));
    process.stdout.write(JSON.stringify(d) + '\n');
  } else if (op === 'check' && file && !version) {
    const d = parseDescriptor(await readFile(file, 'utf8'));
    process.stdout.write(JSON.stringify({ ok: true, config_version: d.config_version }) + '\n');
  } else throw Error('Usage: node config.mjs describe <bundle> <version> <url> | check <descriptor>');
}
if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href)
  main().catch(error => { process.stderr.write(error.message + '\n'); process.exit(1); });
