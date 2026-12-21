import test from 'node:test';
import assert from 'node:assert/strict';
import { createServer } from 'node:http';
import { once } from 'node:events';
import { mkdtemp, readdir, readFile, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';
import { randomBytes, randomUUID } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import pg from 'pg';
import { createClient } from 'redis';
import { requestEndpoint } from '../worker.mjs';
import { FEATURES, blocksIsland, blocksSocial, decode, islandPrefixes, setSwitch, watchSwitches } from '../killswitch.mjs';
import { createEconomy, diff, ensureEconomy, loadRules, totals } from '../economy.mjs';
import { createAlerts } from '../alerts.mjs';
import { commandTrace, createTracer, otlpPayload } from '../trace.mjs';
import { createEvents, pseudonym, streamKey } from '../events.mjs';
import { exportOnce, GROUP } from '../analytics.mjs';
import { change, ensureAudit } from '../ops.mjs';
import { archiverStatus, drill } from '../dr.mjs';

const { DRAVIO_TEST_DATABASE_URL: database, DRAVIO_TEST_REDIS_URL: redisUrl, DRAVIO_TEST_PG_BIN: pgBin } = process.env;

// Same layout as IslandRequest.Write in Client/.../IslandChannel.cs.
function frame({ seq = 1, id = 'a'.repeat(32), uid = 'u', endpoint = null }) {
  const parts = [Buffer.alloc(12)];
  parts[0].writeUInt32LE(0x01435244, 0);
  parts[0].writeBigInt64LE(BigInt(seq), 4);
  for (const s of [id, uid, endpoint, null, null]) {
    const len = Buffer.alloc(4);
    if (s === null) { len.writeInt32LE(-1); parts.push(len); continue; }
    const b = Buffer.from(s, 'utf8');
    len.writeInt32LE(b.length);
    parts.push(len, b);
  }
  return new Uint8Array(Buffer.concat(parts));
}

test('gateway reads the endpoint of a request frame and nothing from a read', () => {
  assert.equal(requestEndpoint(frame({ endpoint: 'UI_breed_confirm' })), 'UI_breed_confirm');
  assert.equal(requestEndpoint(frame({ seq: 0, id: null, uid: null })), null);
  assert.equal(requestEndpoint(new Uint8Array(8)), null);
  const truncated = frame({ endpoint: 'UI_breed_confirm' }).subarray(0, 40);
  assert.equal(requestEndpoint(truncated), null);
});

test('kill switches map features to island prefixes and social ops; ignore junk', () => {
  const paused = decode({ breeding: JSON.stringify({ paused: true, reason: 'x', since: 1 }),
    rally: '{"paused":true}', unknown: '{"paused":true}', chat: 'not json', duel: '{"paused":false}' });
  assert.deepEqual([...paused.keys()].sort(), ['breeding', 'rally']);
  assert.equal(blocksIsland(paused, 'UI_breed_contract_confirm'), 'breeding');
  assert.equal(blocksIsland(paused, 'UI_building_build'), null);
  assert.equal(blocksSocial(paused, 'rally'), 'rally');
  assert.equal(blocksSocial(paused, 'chat'), null);
  assert.deepEqual(islandPrefixes(paused), ['UI_breed_']);
  for (const f of Object.values(FEATURES)) assert.ok(f.island || f.social);
});

test('economy totals reject malformed projections and diff both directions', () => {
  const a = totals({ balances: { gold: 10, wood: 5 }, eggs: { Rare: 1 }, dragons: 2, items: 3 });
  const b = totals({ balances: { gold: 25 }, eggs: { Rare: 3 }, dragons: 2, items: 0 });
  assert.deepEqual(diff(a, b), { 'balance.gold': 15, 'balance.wood': -5, 'egg.Rare': 2, items: -3 });
  assert.equal(totals({ balances: { 'x y': 1 } }), null);
  assert.equal(totals({ balances: { gold: -1 } }), null);
  assert.equal(totals(null), null);
  assert.throws(() => loadRules('{"multiplier":0.5}'));
  assert.equal(loadRules('{"floors":{"egg":3}}').floors.balance, 50000);
});

test('alerts accept only Slack, Telegram or a loopback test hook', () => {
  assert.throws(() => createAlerts({ DRAVIO_ALERT_SLACK_WEBHOOK: 'https://evil.example/hook' }));
  assert.throws(() => createAlerts({ DRAVIO_ALERT_TELEGRAM_TOKEN: 'x' }));
  assert.throws(() => createAlerts({ DRAVIO_ALERT_TEST_WEBHOOK: 'http://10.0.0.1/x' }));
  assert.equal(createAlerts({}).configured, false);
  assert.equal(createAlerts({ DRAVIO_ALERT_SLACK_WEBHOOK: 'https://hooks.slack.com/services/T/B/x' }).configured, true);
});

test('traces export OTLP JSON with parented phases and log slow commands', async t => {
  const received = [];
  const server = createServer(async (req, res) => {
    let body = '';
    for await (const c of req) body += c;
    received.push({ url: req.url, body: JSON.parse(body) });
    res.end('{}');
  }).listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(() => server.close());
  const logs = [];
  const tracer = createTracer({ endpoint: 'http://127.0.0.1:' + server.address().port, realmId: 'r',
    slowMs: 0, log: l => logs.push(JSON.parse(l)), flushMs: 60000 });
  const c = commandTrace(tracer, 'UI_breed_confirm');
  for (const phase of ['worker.compute', 'pg.commit', 'client.send']) c.mark(phase);
  const summary = c.end({ paused: 'breeding' });
  await tracer.close();
  assert.equal(received.length, 1);
  assert.equal(received[0].url, '/v1/traces');
  const spans = received[0].body.resourceSpans[0].scopeSpans[0].spans;
  assert.equal(spans.length, 4);
  const root = spans.find(s => s.name === 'island.command');
  assert.ok(spans.filter(s => s !== root).every(s => s.parentSpanId === root.spanId && s.traceId === root.traceId));
  assert.match(root.traceId, /^[0-9a-f]{32}$/);
  assert.equal(logs[0].trace_id, summary.trace_id);
  assert.ok(!JSON.stringify(received).includes('token'));
  assert.equal(otlpPayload('s', 'r', []).resourceSpans[0].scopeSpans[0].spans.length, 0);
});

test('kill switch reaches a watching host within a second, analytics drain to partitioned files',
  { skip: !redisUrl, timeout: 20000 }, async t => {
    const redis = createClient({ url: redisUrl });
    await redis.connect();
    const realm = 'ks-' + randomUUID();
    const out = await mkdtemp(join(tmpdir(), 'lake-'));
    t.after(async () => {
      await redis.del([streamKey(realm), 'dravio:' + realm + ':kill']);
      redis.destroy();
      await rm(out, { recursive: true, force: true });
    });
    const changes = [];
    const watch = await watchSwitches(redis, realm, { refreshMs: 60000, onChange: p => changes.push([...p.keys()]) });
    const t0 = Date.now();
    await setSwitch(redis, realm, 'breeding', true, 'egg loop');
    while (!watch.paused.has('breeding')) {
      assert.ok(Date.now() - t0 < 1000, 'switch not propagated by pub/sub');
      await new Promise(r => setTimeout(r, 10));
    }
    await setSwitch(redis, realm, 'breeding', false);
    while (watch.paused.size) await new Promise(r => setTimeout(r, 10));
    assert.deepEqual(changes, [['breeding'], []]);
    await assert.rejects(setSwitch(redis, realm, 'nope', true));
    await watch.close();

    const salt = randomBytes(32).toString('hex');
    const events = createEvents({ redis, realmId: realm, salt });
    const account = randomUUID();
    events.emit('island.command', { player: events.player(account), endpoint: 'UI_hatch_start', total_ms: 3 });
    events.emit('economy.delta', { player: events.player(account), deltas: { 'balance.gold': 5 } });
    while (events.stats.emitted < 2) await new Promise(r => setTimeout(r, 10));
    assert.equal(await exportOnce(redis, realm, out), 2);
    assert.equal(await exportOnce(redis, realm, out), 0);
    assert.equal(await redis.xLen(streamKey(realm)), 0);
    const [dt] = await readdir(join(out, 'realm=' + realm));
    const [hour] = await readdir(join(out, 'realm=' + realm, dt));
    const [file] = await readdir(join(out, 'realm=' + realm, dt, hour));
    const lines = gunzipSync(await readFile(join(out, 'realm=' + realm, dt, hour, file))).toString().trim().split('\n').map(JSON.parse);
    assert.deepEqual(lines.map(l => l.type), ['island.command', 'economy.delta']);
    assert.equal(lines[0].player, pseudonym(salt, account));
    assert.ok(!JSON.stringify(lines).includes(account), 'raw account id in the lake');

    // An exporter that crashed after reading leaves pending entries; the
    // next run reclaims them (idle 0 here) instead of losing them.
    events.emit('session.open', { player: 'p' });
    while (events.stats.emitted < 3) await new Promise(r => setTimeout(r, 10));
    await redis.xReadGroup(GROUP, 'crashed', { key: streamKey(realm), id: '>' }, { COUNT: 10 });
    assert.equal(await exportOnce(redis, realm, out, { idleMs: 0 }), 1);
    assert.throws(() => createEvents({ redis, realmId: realm, salt: 'short' }));
  });

async function scopedPool(t, prefix) {
  const admin = new pg.Client({ connectionString: database });
  await admin.connect();
  const schema = prefix + '_' + randomUUID().replaceAll('-', '');
  await admin.query('CREATE SCHEMA ' + schema);
  const url = new URL(database);
  url.searchParams.set('options', '-c search_path=' + schema);
  const pool = new pg.Pool({ connectionString: url.href, max: 4 });
  t.after(async () => {
    await pool.end();
    await admin.query('DROP SCHEMA ' + schema + ' CASCADE');
    await admin.end();
  });
  return pool;
}

test('economy sentinel flags realm spikes and per-account caps once, survives restarts, honours the fence',
  { skip: !database, timeout: 20000 }, async t => {
    const pool = await scopedPool(t, 'economy');
    const { ensureAccounts } = await import('../accounts.mjs');
    await ensureAccounts(pool, 'eco', 5000);
    const fence = randomUUID();
    await pool.query('UPDATE dravio_realms SET fence=$1 WHERE realm_id=$2', [fence, 'eco']);
    const ids = [randomUUID(), randomUUID()];
    for (const id of ids) await pool.query(`INSERT INTO dravio_profiles (realm_id,account_id,token_digest)
      VALUES ('eco',$1,$2)`, [id, randomBytes(32)]);
    await ensureEconomy(pool);
    let now = Date.UTC(2026, 11, 21, 0, 0, 5);
    const sent = [];
    const alerts = { send: async text => { sent.push(text); } };
    const make = () => createEconomy({ pool, realmId: 'eco', fence, alerts, clock: () => now,
      rules: loadRules('{"history":3,"floors":{"balance":100}}'), log: () => {} });
    let eco = make();
    const wallet = { gold: 1000 };
    const eggs = { Common: 0 };
    const publish = id => eco.observe(id, { balances: { ...wallet }, eggs: { ...eggs }, dragons: 1, items: 0 });
    for (const id of ids) { await eco.open(id); publish(id); }
    // Four quiet buckets: +50 gold each.
    for (let b = 0; b < 4; b++) {
      wallet.gold += 50;
      publish(ids[0]);
      await eco.flush();
      now += 300000;
      assert.deepEqual(await eco.check(), []);
    }
    // Restart: the mark survives, so offline accrual counts on reopen.
    eco = make();
    await eco.open(ids[0]);
    wallet.gold += 5000;   // exploit: 100x the usual mint
    eggs.Common = 9;       // and 9 eggs in five minutes on one account
    publish(ids[0]);
    await eco.flush();
    now += 300000;
    const flags = await eco.check();
    assert.deepEqual(flags.map(f => f.metric + ':' + f.rule).sort(), ['balance.gold:realm_spike', 'egg.Common:account_cap']);
    assert.equal(sent.length, 2);
    assert.ok(sent.every(s => !s.includes(ids[0])), 'account id in an outbound alert');
    assert.match(sent.find(s => s.includes('egg.Common')), /ops\.mjs pause eco breeding/);
    const stored = await pool.query('SELECT rule, account_id FROM dravio_economy_flags ORDER BY rule');
    assert.deepEqual(stored.rows.map(r => r.rule), ['account_cap', 'realm_spike']);
    assert.equal(stored.rows[0].account_id, ids[0]);
    assert.deepEqual(await eco.check(), []);

    // A host that lost its lease cannot write counts.
    await pool.query('UPDATE dravio_realms SET fence=$1', [randomUUID()]);
    wallet.gold += 1;
    publish(ids[0]);
    await eco.flush();
    assert.equal(eco.pendingBuckets, 1);
  });

test('kill switch changes are audited append-only before they take effect',
  { skip: !database || !redisUrl, timeout: 20000 }, async t => {
    const pool = await scopedPool(t, 'ops');
    const redis = createClient({ url: redisUrl });
    await redis.connect();
    const realm = 'ops-' + randomUUID();
    t.after(async () => { await redis.del('dravio:' + realm + ':kill'); redis.destroy(); });
    const db = await pool.connect();
    try {
      await change({ db, redis, realmId: realm, operator: 'Duy Anh', feature: 'breeding', pause: true, reason: 'egg loop' });
      assert.equal(decode(await redis.hGetAll('dravio:' + realm + ':kill')).get('breeding').reason, 'egg loop');
      await assert.rejects(change({ db, redis, realmId: realm, operator: 'x', feature: 'breeding', pause: false, reason: '' }));
      await change({ db, redis, realmId: realm, operator: 'Duy Anh', feature: 'breeding', pause: false, reason: 'fixed in 1.2.1' });
      const { rows } = await db.query('SELECT action, feature, operator FROM dravio_ops_audit ORDER BY id');
      assert.deepEqual(rows.map(r => r.action), ['pause', 'resume']);
      await assert.rejects(db.query('UPDATE dravio_ops_audit SET reason=$1', ['x']), /append-only/);
      await assert.rejects(db.query('DELETE FROM dravio_ops_audit'), /append-only/);
      await assert.rejects(db.query('TRUNCATE dravio_ops_audit'), /append-only/);
      await ensureAudit(db);
      const status = await archiverStatus(db, 60);
      assert.equal(typeof status.ok, 'boolean');
    } finally { db.release(); }
  });

test('point-in-time drill restores exactly to the target and reports RTO',
  { skip: !pgBin, timeout: 120000 }, async t => {
    const root = await mkdtemp(join(tmpdir(), 'pitr-'));
    t.after(async () => {
      spawnSync(join(pgBin, 'pg_ctl'), ['-D', join(root, 'live'), '-m', 'immediate', 'stop'], { stdio: 'ignore' });
      await rm(root, { recursive: true, force: true });
    });
    const sh = (p, a) => { const r = spawnSync(join(pgBin, p), a, { encoding: 'utf8' }); assert.equal(r.status, 0, r.stderr); return r.stdout; };
    const live = join(root, 'live'), wal = join(root, 'wal'), base = join(root, 'base'), sock = join(root, 's');
    spawnSync('mkdir', ['-p', wal, sock]);
    sh('initdb', ['-D', live, '-U', 'postgres', '--auth=trust']);
    sh('pg_ctl', ['-D', live, '-l', join(root, 'live.log'), '-w', '-o',
      `-c listen_addresses='' -c unix_socket_directories=${sock} -c wal_level=replica -c archive_mode=on ` +
      `-c archive_timeout=1 -c "archive_command=cp %p ${wal}/%f"`, 'start']);
    const psql = (sql, db = 'dravio') => sh('psql', ['-h', sock, '-U', 'postgres', '-d', db, '-XAtq', '-c', sql]).trim();
    psql('CREATE DATABASE dravio', 'postgres');
    psql(`CREATE TABLE dravio_profiles (realm_id text, account_id uuid, snapshot bytea, updated_at timestamptz DEFAULT now());
      INSERT INTO dravio_profiles SELECT 'home', gen_random_uuid(), NULL FROM generate_series(1,10)`);
    sh('pg_basebackup', ['-h', sock, '-U', 'postgres', '-D', base, '-X', 'none', '-c', 'fast']);
    psql(`INSERT INTO dravio_profiles SELECT 'home', gen_random_uuid(), NULL FROM generate_series(1,5)`);
    await new Promise(r => setTimeout(r, 1100));
    const target = psql('SELECT to_char(clock_timestamp() AT TIME ZONE \'UTC\', \'YYYY-MM-DD"T"HH24:MI:SS.US"Z"\')');
    await new Promise(r => setTimeout(r, 1100));
    psql(`INSERT INTO dravio_profiles SELECT 'home', gen_random_uuid(), NULL FROM generate_series(1,100)`);
    psql('SELECT pg_switch_wal()');
    await new Promise(r => setTimeout(r, 2000));
    const status = await (async () => {
      const c = new pg.Client({ host: sock, user: 'postgres', database: 'postgres' });
      await c.connect();
      try { return await archiverStatus(c, 60); } finally { await c.end(); }
    })();
    assert.equal(status.ok, true, JSON.stringify(status));
    const before = Date.now();
    process.env.PG_BIN = pgBin;
    const atTarget = await drill({ base, wal, target, maxRtoSeconds: 60 }).catch(e => { throw Error(e.message + '\n' + e.detail); });
    assert.equal(atTarget.ok, true);
    assert.equal(atTarget.realms[0].profiles, 15);
    const latest = await drill({ base, wal, maxRtoSeconds: 60 });
    assert.equal(latest.realms[0].profiles, 115);
    assert.ok(atTarget.rtoSeconds <= (Date.now() - before) / 1000);
    assert.equal(psql('SELECT count(*) FROM dravio_profiles'), '115', 'drill touched the live cluster');
  });

test('live host: kill switch reaches a connected island, commands are traced, counted and streamed',
  { skip: !database || !redisUrl || !process.env.DRAVIO_ISLAND_SERVER, timeout: 40000 }, async t => {
    const { execFileSync, spawn } = await import('node:child_process');
    const { resolve } = await import('node:path');
    const { Client } = await import('@colyseus/sdk');
    const spans = [];
    const collector = createServer(async (req, res) => {
      let body = ''; for await (const c of req) body += c;
      spans.push(...JSON.parse(body).resourceSpans[0].scopeSpans[0].spans); res.end('{}');
    }).listen(0, '127.0.0.1');
    await once(collector, 'listening');
    const pool = await scopedPool(t, 'live');
    const url = new URL(database);
    url.searchParams.set('options', '-c search_path=' + (await pool.query('SELECT current_schema() AS s')).rows[0].s);
    const realm = 'live-' + randomUUID().slice(0, 8);
    const cwd = resolve(import.meta.dirname, '..');
    const env = { ...process.env, DATABASE_URL: url.href, REDIS_URL: redisUrl, DRAVIO_REALM_ID: realm,
      DRAVIO_REALM_PORT: '0', DRAVIO_REALM_SOCIAL_PORT: '0', DRAVIO_REALM_WORKERS: '2',
      DRAVIO_REALM_ECONOMY: '1', DRAVIO_ECONOMY_FLUSH_SECONDS: '1', DRAVIO_REALM_ANALYTICS: '1',
      DRAVIO_ANALYTICS_SALT: randomBytes(32).toString('hex'), DRAVIO_TRACE_SLOW_MS: '1',
      OTEL_EXPORTER_OTLP_ENDPOINT: 'http://127.0.0.1:' + collector.address().port };
    const issued = JSON.parse(execFileSync(process.execPath, ['host.mjs', '--provision'], { cwd, env }));
    const redis = createClient({ url: redisUrl });
    await redis.connect();
    const child = spawn(process.execPath, ['host.mjs'], { cwd, env });
    const exited = once(child, 'exit');
    let logs = '';
    child.stderr.on('data', d => { logs += d; });
    t.after(async () => {
      if (child.exitCode === null) child.kill('SIGKILL');
      await redis.del([streamKey(realm), 'dravio:' + realm + ':kill']);
      redis.destroy();
      collector.close();
    });
    const [ready] = await Promise.race([once(child.stdout, 'data'), exited]);
    assert.ok(Buffer.isBuffer(ready), 'host start');
    const { port, socialPort } = JSON.parse(ready);
    const room = await new Client('http://127.0.0.1:' + port).create('island', { token: issued.token });
    room.reconnection.enabled = false;
    room.onMessage(3, () => {});
    const send = bytes => new Promise(done => {
      const off = room.onMessage(2, data => { off(); done(Buffer.from(data)); });
      room.sendBytes(1, bytes);
    });
    const opening = await send(frame({ seq: 0, id: null, uid: null }));
    const uid = opening.toString('latin1').match(/[0-9a-f]{32}/)[0];
    await setSwitch(redis, realm, 'breeding', true, 'test');
    const health = async () => (await fetch('http://127.0.0.1:' + socialPort + '/healthz')).json();
    for (let i = 0; !(await health()).paused.includes('breeding'); i++) {
      assert.ok(i < 50); await new Promise(r => setTimeout(r, 20));
    }
    const intro = await send(frame({ seq: 1, id: randomUUID().replaceAll('-', ''), uid, endpoint: 'intro.complete_or_skip' }));
    assert.equal(intro.readInt32LE(4), -1);
    assert.equal(intro.readBigInt64LE(32), 1n);
    const breed = await send(frame({ seq: 2, id: randomUUID().replaceAll('-', ''), uid, endpoint: 'UI_breed_confirm' }));
    assert.equal(breed.readBigInt64LE(32), 2n, 'paused command must still consume its sequence');
    assert.ok(breed.includes(Buffer.from('FEATURE_LOCKED')));
    await room.leave();
    child.kill('SIGTERM');
    const [code] = await exited;
    assert.equal(code, 0);
    const entries = (await redis.xRange(streamKey(realm), '-', '+')).map(e => JSON.parse(e.message.e));
    const commands = entries.filter(e => e.type === 'island.command');
    assert.deepEqual(commands.map(c => [c.endpoint, c.paused]), [['intro.complete_or_skip', null], ['UI_breed_confirm', 'breeding']]);
    assert.ok(commands.every(c => /^[0-9a-f]{32}$/.test(c.trace_id) && c.total_ms >= c.worker_ms));
    assert.ok(entries.every(e => !JSON.stringify(e).includes(issued.accountId) && !JSON.stringify(e).includes(issued.token)));
    const roots = spans.filter(s => s.name === 'island.command');
    assert.equal(roots.length, 2);
    for (const phase of ['worker.compute', 'pg.commit', 'client.send'])
      assert.ok(spans.some(s => s.name === phase && s.parentSpanId === roots[0].spanId), phase);
    assert.ok(roots.some(r => r.attributes.some(a => a.key === 'dravio.paused' && a.value.stringValue === 'breeding')));
    assert.match(logs, /slow island command/);
    assert.ok(!logs.includes(issued.token));
    const marks = await pool.query('SELECT totals FROM dravio_economy_marks WHERE account_id=$1', [issued.accountId]);
    assert.equal(marks.rowCount, 1);
  });

test('every social op the gateway routes has a kill switch', async () => {
  const { govOps } = await import('../governance.mjs');
  const src = await readFile(new URL('../social.mjs', import.meta.url), 'utf8');
  const guild = JSON.parse(src.match(/const guild = new Set\((\[[^\]]+\])\)/)[1].replaceAll("'", '"'));
  const covered = new Set(Object.values(FEATURES).flatMap(f => f.social ?? []));
  for (const op of [...guild, ...govOps, 'ticket', 'challenge', 'accept', 'decline'])
    if (!['block', 'unblock', 'report'].includes(op)) assert.ok(covered.has(op), op);
});
