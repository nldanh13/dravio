// Run one active process per realm behind a TLS-terminating reverse proxy.
// A second process with --standby waits on PostgreSQL before binding.
// The game client uses /matchmake/create/island and the original
// request/reply/push byte protocol. Social traffic uses a separate socket.
import { access, constants } from 'node:fs/promises';
import { createServer } from 'node:http';
import { isAbsolute } from 'node:path';
import { evictStale, poolOptions } from './db.mjs';
import { ensureAccounts, leaseRealm, provision, rotateCredential, trustedImport } from './accounts.mjs';
import { ensureFtue, observeFtue } from './ftue.mjs';
import { redeemer } from './invites.mjs';
import { minimumVersion } from './version.mjs';
import { bucket } from './area.mjs';
import { createProviders } from './providers/index.mjs';
import { islandRoom, REQUEST_LIMIT, writePause } from './worker.mjs';
import { edgePolicy, limitUpgrades } from './edge.mjs';
import { secret } from './secrets.mjs';
import { watchSwitches } from './killswitch.mjs';
import { createTracer } from './trace.mjs';
import { createEvents, noEvents, hqProgress } from './events.mjs';
import { createEconomy, ensureEconomy, loadRules, BUCKET_SECONDS } from './economy.mjs';
import { createAlerts } from './alerts.mjs';
import { migrateLegacyKeys } from './redis-keys.mjs';
import { everyExclusive, keepalive, PING_SECONDS } from './keepalive.mjs';
import { createBattleInputs, RETENTION_HOURS } from './battle-inputs.mjs';

// Disable packet traces before loading Colyseus. Don't copy third-party
// exceptions into process logs, since they can contain connection credentials.
delete process.env.DEBUG;
delete process.env.COLYSEUS_CLOUD;
const { default: pg } = await import('pg');
const env = process.env;

function integer(name, fallback, min, max) {
  const value = env[name] ?? String(fallback);
  if (!/^\d+$/.test(value) || Number(value) < min || Number(value) > max) throw Error(name);
  return Number(value);
}

// Global token bucket bounds database work even when individual credentials
// are invalid or continually change. Do not trust any forwarding headers here.
function guard(http, accepting) {
  const routes = http.listeners('request');
  http.removeAllListeners('request');
  const allowed = bucket(50, 25);
  http.on('request', (req, res) => {
    if (!accepting()) {
      res.writeHead(503, {Connection:'close','Retry-After':'5'}).end();
      return;
    }
    const length = Number(req.headers['content-length']);
    if (req.method !== 'POST' || req.url !== '/matchmake/create/island' ||
        !(length > 0 && length <= 2048)) {
      res.writeHead(400, { Connection: 'close' }).end();
      return;
    }
    if (!allowed()) {
      res.writeHead(429, { Connection: 'close', 'Retry-After': '1' }).end();
      return;
    }
    for (const route of routes) route.call(http, req, res);
  });
}

async function main() {
  if (env.DRAVIO_DEPLOYMENT === 'alpha-p1') throw Error('Closed P1 Alpha must use Realtime');
  const args = process.argv.slice(2);
  const standby = args.length === 1 && args[0] === '--standby';
  const rotate = args.length === 2 && args[0] === '--rotate-token';
  // --provision [island.sav] | --provision --invite <code> [island.sav]
  const invited = args[0] === '--provision' && args[1] === '--invite';
  if (!standby && !rotate && args.length && (args[0] !== '--provision' ||
      (invited ? args.length < 3 || args.length > 4 : args.length > 2))) throw Error('Invalid command');
  const realmId = env.DRAVIO_REALM_ID ?? 'home';
  const capacity = integer('DRAVIO_REALM_CAPACITY', 5000, 5000, 10000);
  const databaseUrl = await secret('DATABASE_URL');
  if (!/^[a-z0-9][a-z0-9_-]{0,47}$/.test(realmId) || !databaseUrl) throw Error('Invalid realm');
  const pool = evictStale(new pg.Pool(poolOptions({
    connectionString: databaseUrl, max: 16, connectionTimeoutMillis: 4000,
    statement_timeout: 8000, query_timeout: 10000, application_name: 'dravio-realm',
  })), () => process.stderr.write('Realm database connection evicted (read-only or shutdown).\n'));
  pool.on('error', () => process.stderr.write('Realm database connection interrupted.\n'));
  if (rotate) {
    const issued = await rotateCredential(pool,realmId,args[1]);
    await pool.end();
    // As with provisioning, redirect to a private file, never a log.
    process.stdout.write(JSON.stringify(issued) + '\n');
    return;
  }
  await ensureAccounts(pool, realmId, capacity);
  if (args[0] === '--provision') {
    const file = invited ? args[3] : args[1];
    const snapshot = file ? await trustedImport(file) : null;
    const issued = await provision(pool, realmId, snapshot, invited ? redeemer(realmId, args[2]) : null);
    await pool.end();
    // The only disclosure of the token. Redirect stdout to a private file.
    process.stdout.write(JSON.stringify(issued) + '\n');
    return;
  }

  const minimum = minimumVersion();
  const executable = env.DRAVIO_ISLAND_SERVER;
  const port = integer('DRAVIO_REALM_PORT', 2567, 0, 65535);
  const workers = integer('DRAVIO_REALM_WORKERS', 32, 1, 1000);
  const redisUrl = await secret('REDIS_URL');
  const edge = edgePolicy();
  if (!executable || !isAbsolute(executable) || !redisUrl) throw Error('Missing configuration');
  await access(executable, constants.X_OK);
  const { Room, Server, ServerError, matchMaker } = await import('@colyseus/core');
  const { WebSocketTransport } = await import('@colyseus/ws-transport');
  const { createClient } = await import('redis');
  const { startSocial } = await import('./social.mjs');

  const redis = createClient({
    url: redisUrl, disableOfflineQueue: true,
    socket: { connectTimeout: 4000, reconnectStrategy: retry => retry < 5 ? 500 : false },
  });
  redis.on('error', () => process.stderr.write('Realm Redis connection interrupted.\n'));
  let stopping = false, ready = false, drainFailed = false;
  const owners = new Map();
  const waiting = standby ? () => process.stderr.write('Wings to Light realm standby waiting for lease.\n') : null;
  // Graceful drains retain the lock. If the lock connection itself is lost,
  // immediately release both listeners rather than serving a stale session
  // while a replacement binds. Clients retry from their last durable receipt.
  const lease = await leaseRealm(pool, realmId, () => process.exit(1), waiting);
  await redis.connect();
  const movedKeys = await migrateLegacyKeys(redis, realmId);
  if (movedKeys.length) process.stderr.write(JSON.stringify({ msg: 'redis keys moved to hash-tag form', realmId, keys: movedKeys }) + '\n');
  const telemetry = env.DRAVIO_REALM_FTUE === '1';
  const behaviorAudit = env.DRAVIO_REALM_BEHAVIOR_AUDIT === '1';
  if (telemetry) await ensureFtue(pool);
  // Outbound services sit behind ports with ordered fallback (ADR 0012).
  // Never log the cause: vendor errors can carry credentials.
  const providers = createProviders({ pool, realmId,
    onEvent: ({ port, adapter, event }) => { if (event !== 'error') process.stderr.write(`Realm provider ${port}/${adapter} ${event}.\n`); } });
  const authenticate = providers.identity.verify;
  // Kill switches are always live; an empty Redis hash pauses nothing.
  const switches = await watchSwitches(redis, realmId, { onChange: paused => {
    process.stderr.write(JSON.stringify({ msg: 'realm kill switches', paused: [...paused.keys()] }) + '\n');
    for (const room of owners.values()) if (room.directory) {
      try { writePause(room.directory, paused); room.pauseVersion = switches.version; }
      catch { /* the next command rewrites it before forwarding */ }
    }
  } });
  const tracer = createTracer({ endpoint: env.OTEL_EXPORTER_OTLP_ENDPOINT ?? '', realmId,
    slowMs: integer('DRAVIO_TRACE_SLOW_MS', 1000, 1, 600000) });
  const events = env.DRAVIO_REALM_ANALYTICS === '1'
    ? createEvents({ redis, realmId, salt: await secret('DRAVIO_ANALYTICS_SALT'),
      maxLen: integer('DRAVIO_ANALYTICS_STREAM_MAX', 1000000, 10000, 50000000) }) : noEvents;
  const progress = hqProgress();
  let economy = null, economyTimer = null;
  if (env.DRAVIO_REALM_ECONOMY === '1') {
    await ensureEconomy(pool);
    economy = createEconomy({ pool, realmId, fence: lease.fence, alerts: createAlerts({
      DRAVIO_ALERT_SLACK_WEBHOOK: await secret('DRAVIO_ALERT_SLACK_WEBHOOK'),
      DRAVIO_ALERT_TELEGRAM_TOKEN: await secret('DRAVIO_ALERT_TELEGRAM_TOKEN'),
      DRAVIO_ALERT_TELEGRAM_CHAT: env.DRAVIO_ALERT_TELEGRAM_CHAT,
      DRAVIO_ALERT_TEST_WEBHOOK: env.DRAVIO_ALERT_TEST_WEBHOOK }),
      rules: loadRules(env.DRAVIO_ECONOMY_RULES),
      bucketSeconds: integer('DRAVIO_ECONOMY_BUCKET_SECONDS', BUCKET_SECONDS, 10, 3600) });
    // A pass slower than the period skips the next tick instead of
    // overlapping it. Shutdown awaits the pass in flight.
    economyTimer = everyExclusive(async () => {
      try { await economy.flush(); await economy.check(); }
      catch { process.stderr.write('Realm economy check deferred.\n'); }
    }, integer('DRAVIO_ECONOMY_FLUSH_SECONDS', 30, 1, 300) * 1000);
  }
  const meter = () => ({
    ready: ready && !stopping && redis.isReady,
    workers: owners.size, limit: workers, uptimeSeconds: Math.floor(process.uptime()),
    ...(behaviorAudit ? {regularTimingSessions:[...owners.values()].filter(o=>o.behavior?.review).length} : {}),
    paused: [...switches.paused.keys()],
    traces: tracer.stats(),
    ...(events.stats ? { analytics: events.stats } : {}),
    ...(economy ? { economyPending: economy.pendingBuckets } : {}),
  });
  // Battle inputs for exact replays (tools/replay-battle.mjs). 0 hours turns capture off.
  const battleHours = integer('DRAVIO_BATTLE_INPUT_HOURS', RETENTION_HOURS, 0, 168);
  const battleInputs = battleHours ? await createBattleInputs({ pool, realmId, hours: battleHours,
    onError: () => process.stderr.write('Realm battle input capture skipped.\n') }) : null;
  const battleInputTimer = battleInputs ? everyExclusive(async () => {
    try { await battleInputs.prune(); }
    catch { process.stderr.write('Realm battle input retention deferred.\n'); }
  }, 3600 * 1000) : null;
  const social = await startSocial({ pool, redis, realmId, authenticate, meter, fence: lease.fence, minimum, edge, switches, events, battleInputs });
  const http = createServer({ headersTimeout: 5000, requestTimeout: 10000 });
  http.maxConnections = workers * 2 + 32;
  const transport = new WebSocketTransport({ server: http, maxPayload: REQUEST_LIMIT + 2,
    ...keepalive(integer('DRAVIO_PING_SECONDS', PING_SECONDS, 10, 55)) });
  const game = new Server({
    transport, greet: false, gracefullyShutdown: false,
    logger: {
      debug() {}, trace() {}, info() {}, warn() {},
      error() { process.stderr.write('Realm realtime connection error.\n'); },
    },
  });
  matchMaker.controller.exposedMethods = ['create'];
  game.define('island', islandRoom({
    Room, ServerError, pool, realmId, fence: lease.fence, executable, workers, authenticate, owners, minimum, behaviorAudit, accepting:() => ready && !stopping, onDrainError:stage => { drainFailed=true; process.stderr.write("Realm drain failed at "+stage+".\n"); },
    switches, tracer: tracer, battleInputs,
    onOpen: async accountId => {
      if (economy) await economy.open(accountId);
      events.emit('session.open', { player: events.player(accountId) });
    },
    onClose: (accountId, seconds) => events.emit('session.close', { player: events.player(accountId), seconds }),
    onCommand: (accountId, c) => events.emit('island.command', { player: events.player(accountId), ...c }),
    onProfile: async (accountId, raw) => {
      await social.onProfile(accountId, raw);
      if (events !== noEvents) {
        if (!raw) progress.forget(accountId);
        else {
          const step = progress.observe(accountId, JSON.parse(raw).hq);
          if (step) events.emit('progress.hq', { player: events.player(accountId), ...step });
        }
      }
      if (economy) {
        if (!raw) economy.forget(accountId);
        else {
          const deltas = economy.observe(accountId, JSON.parse(raw).economy);
          if (deltas && Object.keys(deltas).length)
            events.emit('economy.delta', { player: events.player(accountId), deltas });
        }
      }
      if (telemetry && raw) {
        // Analytics failures do not affect a durable gameplay acknowledgment.
        try { await observeFtue(pool, realmId, lease.fence, accountId, JSON.parse(raw).ftue); }
        catch { process.stderr.write('Realm FTUE observation deferred.\n'); }
      }
    },
  }));
  http.on('error', () => stop(1));
  await game.listen(port, '127.0.0.1');
  guard(http, () => ready && !stopping);
  limitUpgrades(http, { ...edge, total: http.maxConnections });

  ready = true;
  async function stop(code) {
    if (stopping) return;
    stopping = true;
    if (!ready) process.exit(1);
    const timer = setTimeout(() => process.exit(1), 30000);
    let stage="social";
    try {
      // Stop new inbox work on both transports before closing either.
      // Social transactions already started finish while island profiles
      // are still available; workers drain their durable pipe writes next.
      await social.shutdown();
      stage="workers";
      await game.gracefullyShutdown(false);
      stage="telemetry";
      await economyTimer?.stop();
      await battleInputTimer?.stop();
      if (economy) await economy.flush();
      await tracer.close();
      await switches.close();
      stage="lease";
      if (redis.isOpen) redis.destroy();
      await lease.release();
      await pool.end();
      clearTimeout(timer);
      process.exit(drainFailed ? 1 : code);
    } catch { process.stderr.write("Realm maintenance failed at "+stage+".\n"); process.exit(1); }
  }
  process.on('SIGINT', () => stop(0));
  process.on('SIGTERM', () => stop(0));
  process.stdout.write(JSON.stringify({ realmId, port: http.address().port, socialPort: social.port }) + '\n');
}

main().catch(() => {
  process.stderr.write('Wings to Light realm command failed. Check startup settings, database, account capacity and ports.\n');
  process.exit(1);
});
