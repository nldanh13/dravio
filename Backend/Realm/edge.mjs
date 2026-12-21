// Origin-side connection caps. The public edge (Cloudflare Spectrum, AWS
// Global Accelerator or equivalent) hides the origin and enforces ASN and
// volumetric limits; see SECURITY.md. This module is the last line: it caps
// concurrent long-lived connections per client prefix so a single /24 (IPv4)
// or /48 (IPv6) cannot exhaust a realm's sockets even if it reaches us.
import { isIPv4, isIPv6 } from 'node:net';

function integer(env, name, fallback, min, max) {
  const value = env[name] ?? String(fallback);
  if (!/^\d+$/.test(value) || Number(value) < min || Number(value) > max) throw Error(name);
  return Number(value);
}

function expand6(address) {
  const [head, tail = ''] = address.split('::');
  const left = head ? head.split(':') : [], right = tail ? tail.split(':') : [];
  if (address.includes('::')) {
    const fill = 8 - left.length - right.length;
    if (fill < 1) return null;
    return [...left, ...Array(fill).fill('0'), ...right];
  }
  return left.length === 8 ? left : null;
}

// Normalise an address to the prefix used for counting. IPv4-mapped IPv6
// counts as IPv4. Anything unparseable shares a single bucket, fail closed.
export function prefixOf(address) {
  if (typeof address !== 'string') return 'unknown';
  let value = address.trim().toLowerCase();
  if (value.startsWith('::ffff:') && isIPv4(value.slice(7))) value = value.slice(7);
  if (isIPv4(value)) return value.split('.').slice(0, 3).join('.') + '.0/24';
  if (isIPv6(value) && !value.includes('.')) {
    const groups = expand6(value.split('%')[0]);
    if (groups) return groups.slice(0, 3).map(g => g.padStart(4, '0')).join(':') + '::/48';
  }
  return 'unknown';
}

// Only the TLS proxy on this machine may name the client. It must overwrite,
// never append to, X-Forwarded-For, so the single value is its own peer.
export function clientAddress(req, trustProxy) {
  const peer = req.socket?.remoteAddress;
  if (!trustProxy) return peer;
  const local = peer === '127.0.0.1' || peer === '::1' || peer === '::ffff:127.0.0.1';
  const header = req.headers?.['x-forwarded-for'];
  if (!local || typeof header !== 'string' || header.includes(',')) return null;
  return header.trim();
}

export function connectionCap({ perPrefix, total }) {
  const open = new Map();
  let count = 0;
  return {
    admit(prefix) {
      const used = open.get(prefix) ?? 0;
      if (count >= total || used >= perPrefix) return null;
      open.set(prefix, used + 1);
      count++;
      let done = false;
      return () => {
        if (done) return;
        done = true;
        count--;
        const left = open.get(prefix) - 1;
        if (left) open.set(prefix, left); else open.delete(prefix);
      };
    },
    get size() { return count; },
    get prefixes() { return open.size; },
  };
}

export function edgePolicy(env = process.env) {
  const trust = env.DRAVIO_REALM_TRUST_PROXY ?? '0';
  if (trust !== '0' && trust !== '1') throw Error('DRAVIO_REALM_TRUST_PROXY');
  return {
    trustProxy: trust === '1',
    perPrefix: integer(env, 'DRAVIO_REALM_PREFIX_CONNECTIONS', 64, 1, 100000),
  };
}

// Wrap every existing 'upgrade' listener. A rejected upgrade never reaches
// Colyseus or ws, so it costs no authentication or database work.
export function limitUpgrades(server, { trustProxy, perPrefix, total, onLimited = () => {} }) {
  const cap = connectionCap({ perPrefix, total });
  const handlers = server.listeners('upgrade');
  server.removeAllListeners('upgrade');
  server.on('upgrade', (req, socket, head) => {
    const address = clientAddress(req, trustProxy);
    const release = address ? cap.admit(prefixOf(address)) : null;
    if (!release) {
      onLimited();
      socket.end('HTTP/1.1 503 Service Unavailable\r\nConnection: close\r\nRetry-After: 5\r\n\r\n');
      return;
    }
    socket.once('close', release);
    for (const handler of handlers) handler.call(server, req, socket, head);
  });
  return cap;
}
