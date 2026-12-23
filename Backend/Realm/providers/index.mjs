// The only place where Realm code reaches a service it does not operate.
// Business modules receive ports from createProviders() and never import a
// vendor SDK, call fetch() or read vendor credentials themselves. To add a
// vendor: write an adapter in this folder, register it in ADAPTERS, list its
// npm package in Backend/QA/vendor-boundary.json and select it by environment.
// See Docs/adr/0012-dich-vu-ngoai-sau-adapter.md.
import { authenticateIn } from '../accounts.mjs';
import { withFallback } from './resilience.mjs';

export const PORTS = Object.freeze({
  // token -> accountId | null. null is a definitive "not this account".
  identity: ['verify'],
  // {accountId, kind, params} -> {delivered:boolean, reason?:string}
  push: ['send'],
  // {text, from, to} -> {text, translated:boolean}
  translate: ['translate'],
});

const DEFAULTS = Object.freeze({ identity: 'local', push: 'none', translate: 'none' });
// identity matches the PostgreSQL query_timeout of host.mjs so the local
// adapter keeps its previous behaviour. Outbound vendors get a short budget.
const TIMEOUTS = Object.freeze({ identity: 10000, push: 3000, translate: 3000 });

export const ADAPTERS = Object.freeze({
  identity: {
    // Realm-issued token, digest stored in PostgreSQL (ADR 0003).
    local: ({ pool, realmId }) => {
      const verify = authenticateIn(pool, realmId);
      return { verify: token => verify(token) };
    },
  },
  push: {
    // P1–P3 closed realms do not send push or email (governance runbook).
    none: () => ({ async send() { return { delivered: false, reason: 'disabled' }; } }),
  },
  translate: {
    // Chat shows the original text. Clients label it untranslated.
    none: () => ({ async translate({ text }) { return { text, translated: false }; } }),
  },
});

function integer(env, name, fallback, min, max) {
  const value = env[name] ?? String(fallback);
  if (!/^\d+$/.test(value) || Number(value) < min || Number(value) > max) throw Error(name);
  return Number(value);
}

// DRAVIO_PROVIDER_<PORT>=primary,fallback selects an ordered chain. Unknown
// names stop the host at startup instead of silently running without a vendor.
export function createProviders({ env = process.env, adapters = ADAPTERS, onEvent, now, ...context } = {}) {
  const shared = {
    failures: integer(env, 'DRAVIO_PROVIDER_FAILURES', 3, 1, 100),
    cooldownMs: integer(env, 'DRAVIO_PROVIDER_COOLDOWN_MS', 30000, 1000, 3600000),
    onEvent, now,
  };
  const ports = {};
  for (const [port, methods] of Object.entries(PORTS)) {
    const raw = env['DRAVIO_PROVIDER_' + port.toUpperCase()] ?? DEFAULTS[port];
    const names = raw.split(',').map(s => s.trim());
    if (!names.length || names.some(n => !/^[a-z0-9-]{1,32}$/.test(n)) || new Set(names).size !== names.length)
      throw Error(`Invalid provider chain for ${port}`);
    const chain = names.map(name => {
      const factory = adapters[port]?.[name];
      if (!factory) throw Error(`Unknown ${port} provider ${name}`);
      return { name, impl: factory(context) };
    });
    const timeoutMs = integer(env, `DRAVIO_PROVIDER_${port.toUpperCase()}_TIMEOUT_MS`, TIMEOUTS[port], 100, 30000);
    ports[port] = withFallback(port, methods, chain, { ...shared, timeoutMs });
  }
  return Object.freeze(ports);
}
