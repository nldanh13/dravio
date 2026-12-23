// Local-only concurrency check. From Backend/Realm run node load.mjs [players] [reads].
// Requires dev dependencies, DRAVIO_ISLAND_SERVER and loopback URLs in
// DRAVIO_TEST_DATABASE_URL and DRAVIO_TEST_REDIS_URL. Never target a running realm.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { isAbsolute } from 'node:path';
import { createInterface } from 'node:readline';
import { setTimeout as wait } from 'node:timers/promises';
import pg from 'pg';
import { ensureAccounts, provision, validateSave } from './accounts.mjs';

delete process.env.DEBUG;
const { Client } = await import('@colyseus/sdk');

const read = Buffer.alloc(32);
read.writeInt32LE(0x01435244);
read.fill(0xff, 12);

function command(id, uid) {
  const header = Buffer.from(read.subarray(0, 12));
  header.writeBigInt64LE(1n, 4);
  const parts = [header];
  for (const value of [id, uid, 'intro.complete_or_skip', null, 'mode=skip']) {
    const length = Buffer.alloc(4);
    length.writeInt32LE(value === null ? -1 : Buffer.byteLength(value));
    parts.push(length, Buffer.from(value ?? ''));
  }
  return Buffer.concat(parts);
}

// IslandReply / IslandSnapshotCodec. Verify each profile identity exactly,
// including on resume. A successful web socket handshake alone is insufficient.
function inspect(reply, seq, id) {
  assert.equal(reply.readUInt32LE(), 0x01535244);
  assert.equal(reply.readInt32LE(4), -1);
  assert.equal(reply.readBigInt64LE(32), seq);
  assert.equal(reply.readUInt32LE(52), 0x49565244);
  assert.equal(reply[57], 5);
  const bush = 52 + 6 + 8 + 8 + 4 + 4 + 4 + 8 + 1;
  const account = bush + 1 + (reply[bush] ? 8 : 0);
  assert.equal(reply.readInt32LE(account), 32);
  const uid = reply.toString('ascii', account + 4, account + 36);
  assert.match(uid, /^[a-f0-9]{32}$/);
  const size = 52 + reply.readInt32LE(48);
  if (!id) assert.equal(reply.readInt32LE(size), -1);
  else {
    assert.equal(reply.readInt32LE(size), reply.length - size - 4);
    const receipt = reply.subarray(size + 4);
    assert.equal(receipt[5], 6);
    assert.equal(receipt.readInt32LE(6), 32);
    assert.equal(receipt.toString('ascii', 10, 42), id);
    assert.equal(receipt[42], 1); // Accepted
  }
  return uid;
}

function deadline(promise, ms = 15000) {
  let timeout;
  const limit = new Promise((_, reject) => { timeout = setTimeout(() => reject(Error('Timeout')), ms); });
  return Promise.race([promise, limit]).finally(() => clearTimeout(timeout));
}

async function send(room, bytes = read) {
  let off;
  const reply = new Promise(resolve => {
    off = room.onMessage(2, data => resolve(Buffer.from(data)));
  });
  try {
    room.sendBytes(1, bytes);
    return await deadline(reply);
  } finally { off(); }
}

function summary(samples) {
  const sorted = [...samples].sort((a, b) => a - b);
  const percentile = p => Number(sorted[Math.ceil(sorted.length * p) - 1].toFixed(2));
  return { n: sorted.length, p50: percentile(.50), p95: percentile(.95), p99: percentile(.99) };
}

async function withHost(env, action) {
  const host = spawn(process.execPath, ['host.mjs'], {
    cwd: import.meta.dirname, env, stdio: ['ignore', 'pipe', 'ignore'], windowsHide: true,
  });
  const exited = once(host, 'exit');
  const lines = createInterface({ input: host.stdout });
  try {
    const [line] = await deadline(Promise.race([once(lines, 'line'), exited]));
    const { realmId, port, socialPort } = JSON.parse(line);
    assert.equal(realmId, env.DRAVIO_REALM_ID);
    assert.ok(Number.isInteger(port) && port > 0 && port <= 65535);
    assert.ok(Number.isInteger(socialPort) && socialPort > 0 && socialPort <= 65535);
    await action(new Client('http://127.0.0.1:' + port), async () => {
      const res = await fetch('http://127.0.0.1:' + socialPort + '/healthz',{signal:AbortSignal.timeout(5000)});
      assert.ok(res.ok);
      return res.json();
    });
  } finally {
    lines.close();
    if (host.exitCode === null) host.kill();
    const guard = setTimeout(() => host.kill('SIGKILL'), 17000);
    try {
      const [code] = await exited;
      if (process.platform !== 'win32') assert.equal(code, 0);
    } finally { clearTimeout(guard); }
  }
}

function loopback(value, schemes) {
  const url = new URL(value);
  assert.ok(schemes.includes(url.protocol) && ['127.0.0.1', '[::1]'].includes(url.hostname));
  assert.ok(!url.search && !url.hash);
  return url;
}

let stage = 'configuration';
async function run() {
  const n = Number(process.argv[2] ?? 8), rounds = Number(process.argv[3] ?? 20);
  const drainLive = process.argv.includes('--drain-live');
  const soakArg = process.argv.slice(4).find(a => /^--soak-seconds=\d+$/.test(a));
  const soakSeconds = soakArg ? Number(soakArg.split('=')[1]) : 0;
  assert.ok(soakSeconds >= 0 && soakSeconds <= 600);
  assert.ok(process.argv.slice(4).every(a => a === '--drain-live' || a === soakArg) && Number.isInteger(n) && n >= 2 && n <= 64);
  assert.ok(Number.isInteger(rounds) && rounds >= 1 && rounds <= 100);
  const database = loopback(process.env.DRAVIO_TEST_DATABASE_URL, ['postgres:', 'postgresql:']);
  const redis = loopback(process.env.DRAVIO_TEST_REDIS_URL, ['redis:']);
  assert.ok(isAbsolute(process.env.DRAVIO_ISLAND_SERVER));
  // Unpredictable schema names, never taken from arguments or supplied credentials.
  const realmId = 'load_' + randomUUID().replaceAll('-', '');
  const admin = new pg.Pool({ connectionString: database.href, connectionTimeoutMillis: 5000 });
  const latencies = { open: [], write: [], read: [], resume: [], retry: [] };
  let pool, created = false;
  const occupancy = [], databaseConnections = [];
  const connections = async () => Number((await admin.query("SELECT count(*) AS n FROM pg_stat_activity WHERE application_name = 'dravio-realm'")).rows[0].n);
  const started = performance.now();
  try {
    stage = 'test schema';
    await admin.query('CREATE SCHEMA ' + realmId);
    created = true;
    database.searchParams.set('options', '-csearch_path=' + realmId);
    pool = new pg.Pool({ connectionString: database.href, connectionTimeoutMillis: 5000 });
    assert.equal((await pool.query('SELECT current_schema() AS name')).rows[0].name, realmId);
    const env = {
      DRAVIO_REALM_ID: realmId, DRAVIO_REALM_PORT: '0', DRAVIO_REALM_SOCIAL_PORT: '0',
      DRAVIO_REALM_WORKERS: String(n), DATABASE_URL: database.href, REDIS_URL: redis.href,
    };
    for (const key of ['PATH', 'HOME', 'USERPROFILE', 'TMP', 'TEMP', 'TMPDIR', 'SystemRoot',
      'DOTNET_ROOT', 'DOTNET_ROOT_X64', 'DRAVIO_ISLAND_SERVER']) {
      if (process.env[key]) env[key] = process.env[key];
    }
    stage = 'account provisioning';
    await ensureAccounts(pool, realmId, 5000);
    const baselineConnections = await connections();
    const users = await Promise.all(Array.from({ length: n }, async () => ({
      ...await provision(pool, realmId), requestId: randomUUID().replaceAll('-', ''),
    })));
    async function measure(name, action, batchSize = n) {
      stage = name;
      for (let i=0;i<users.length;i+=batchSize) {
        await Promise.all(users.slice(i,i+batchSize).map(async user => {
          const start = performance.now();
          await action(user);
          latencies[name].push(performance.now() - start);
        }));
        // Respect the shared admission token bucket, including on fast hosts.
        if (i+batchSize<users.length) await wait(400);
      }
    }
    for (const resume of [false, true]) {
      stage = resume ? 'restart' : 'startup';
      await withHost(env, async (client, health) => {
        await measure(resume ? 'resume' : 'open', async user => {
          const room = user.room = await deadline(client.create('island', { token: user.token }));
          room.reconnection.enabled = false;
          room.onMessage(3, () => {});
          const reply = await send(room);
          const uid = inspect(reply, resume ? 1n : 0n);
          if (resume) {
            assert.equal(uid, user.uid);
            assert.ok(reply.readBigInt64LE(24) > 0n);
          } else user.uid = uid;
        }, 8);
        assert.equal(new Set(users.map(u => u.uid)).size, n);
        const status=await health();
        assert.equal(status.workers,n); // All workers truly online together.
        occupancy.push(status.workers);
        await measure(resume ? 'retry' : 'write', async user => {
          const reply = await send(user.room, command(user.requestId, user.uid));
          assert.equal(inspect(reply, 1n, user.requestId), user.uid);
          const receipt = reply.subarray(56 + reply.readInt32LE(48));
          if (resume) assert.ok(receipt.equals(user.receipt));
          else user.receipt = receipt;
        });
        stage = 'durable snapshots';
        const saved = await pool.query('SELECT snapshot FROM dravio_profiles WHERE realm_id=$1', [realmId]);
        assert.equal(saved.rowCount, n);
        for (const row of saved.rows) assert.equal(validateSave(row.snapshot).readBigInt64LE(52), 1n);
        // Synchronized waves at <= 12.5 requests/s/player, below the room limiter.
        const until = performance.now() + soakSeconds * 1000;
        if (!resume) for (let i = 0; i < rounds || performance.now() < until; i++) {
          await wait(soakSeconds ? 3000 : 80);
          await measure('read', async user => {
            assert.equal(inspect(await send(user.room), 1n), user.uid);
          });
          if (soakSeconds) {
            assert.equal((await health()).workers, n);
            databaseConnections.push(await connections());
          }
        }
        if (!resume && drainLive) {
          stage = 'graceful live drain';
          assert.equal((await health()).workers,n);
          // Keep all rooms connected; withHost's SIGTERM invokes the real
          // maintenance drain. The next process must restore all receipts.
        } else {
          stage = 'disconnect';
          await deadline(Promise.all(users.map(u => u.room.leave())));
        }
      });
      // All host-owned PostgreSQL sessions must disappear after drain/exit.
      for (let i=0; i<30 && await connections() > baselineConnections; i++) await wait(100);
      assert.equal(await connections(), baselineConnections);
    }
  } finally {
    try {
      await pool?.end();
      if (created) await admin.query('DROP SCHEMA ' + realmId + ' CASCADE');
    } finally { await admin.end(); }
  }
  const ms = Object.fromEntries(Object.entries(latencies).map(([key, values]) => [key, summary(values)]));
  process.stdout.write(JSON.stringify({ players: n, readsPerPlayer: rounds, resumed: n, drainLive, occupancy, soakSeconds, databaseConnections, elapsedMs:Math.round(performance.now()-started), ms }) + '\n');
}

run().catch(() => {
  // Never include the connection string, token, worker environment or packet.
  process.stderr.write('Local realm load check failed at ' + stage + '.\n');
  process.exitCode = 1;
});
