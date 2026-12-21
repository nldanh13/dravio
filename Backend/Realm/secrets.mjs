// Secrets come from files that a KMS/Vault agent (Vault Agent, the Secrets
// Store CSI driver, systemd LoadCredential, Docker secrets) renders into a
// private tmpfs, never from committed configuration. `NAME_FILE` names an
// absolute path; with DRAVIO_REALM_SECRETS=file a plain `NAME` is refused so
// a production host cannot silently fall back to a value in its environment.
import { open } from 'node:fs/promises';
import { isAbsolute } from 'node:path';

const LIMIT = 8192;

export function secretMode(value = process.env.DRAVIO_REALM_SECRETS ?? 'env') {
  if (value !== 'env' && value !== 'file') throw Error('DRAVIO_REALM_SECRETS');
  return value;
}

export async function secret(name, env = process.env) {
  const mode = secretMode(env.DRAVIO_REALM_SECRETS ?? 'env');
  const path = env[name + '_FILE'];
  if (path !== undefined) {
    if (env[name] !== undefined) throw Error(name + ' set twice');
    if (!isAbsolute(path)) throw Error(name + '_FILE');
    const file = await open(path, 'r');
    try {
      const info = await file.stat();
      // Owner-only on POSIX. Windows ACLs are not visible through mode bits.
      if (!info.isFile() || info.size > LIMIT ||
          (process.platform !== 'win32' && (info.mode & 0o077))) throw Error(name + '_FILE');
      const value = (await file.readFile('utf8')).replace(/\r?\n$/, '');
      if (!value || /[\r\n]/.test(value)) throw Error(name + '_FILE');
      return value;
    } finally { await file.close(); }
  }
  if (mode === 'file' && env[name] !== undefined) throw Error(name + ' must come from ' + name + '_FILE');
  return env[name];
}
