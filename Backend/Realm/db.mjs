// Shared PostgreSQL pool policy for long-running realm processes.
//
// After a primary failover the DNS name moves, but pooled sockets can stay on
// the old node: either hung (no FIN) or attached to a node that now answers
// every write with SQLSTATE 25006 (read-only transaction). Bound how long any
// pooled socket lives, detect dead peers with TCP keepalive, and destroy a
// client the moment it reports read-only or shutdown instead of returning it
// to the pool, so recovery takes seconds rather than waiting for idle reuse.

// read_only_sql_transaction, admin_shutdown, crash_shutdown, cannot_connect_now
export const STALE_CODES = new Set(['25006', '57P01', '57P02', '57P03']);

export function poolOptions(options) {
  return {
    maxLifetimeSeconds: 300,
    idleTimeoutMillis: 30000,
    keepAlive: true,
    keepAliveInitialDelayMillis: 10000,
    ...options,
  };
}

// pg-pool emits 'connect' once per physical client and 'release' before it
// decides whether to keep the client. An ended client is never kept.
export function evictStale(pool, onEvict = () => {}) {
  const stale = new WeakSet();
  const mark = (client, error) => { if (STALE_CODES.has(error?.code)) stale.add(client); };
  pool.on('connect', client => {
    const query = client.query;
    client.query = function (...args) {
      const last = args.length - 1;
      if (typeof args[last] === 'function') {
        const callback = args[last];
        args[last] = (error, ...rest) => { mark(client, error); return callback(error, ...rest); };
      }
      const result = query.apply(this, args);
      if (typeof result?.then === 'function') result.then(undefined, error => mark(client, error));
      return result;
    };
  });
  pool.on('release', (error, client) => {
    if (!stale.has(client) && !STALE_CODES.has(error?.code)) return;
    stale.delete(client);
    // With an error argument pg-pool already removes and ends the client.
    if (!error && !client._ending) client.end().catch(() => {});
    onEvict(client);
  });
  return pool;
}
