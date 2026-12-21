import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createHash, randomUUID } from 'node:crypto';
import { once } from 'node:events';
import { mkdtemp, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { execFileSync, spawn } from 'node:child_process';
import { setTimeout as delay } from 'node:timers/promises';
import { resolve } from 'node:path';
import pg from 'pg';
import { Client } from '@colyseus/sdk';
import { authenticateIn, ensureAccounts, leaseRealm, openProfile, provision, rotateCredential, validateSave } from '../accounts.mjs';
import { readFrames } from '../worker.mjs';

function envelope(value) {
  const data = Buffer.from(value);
  const header = Buffer.alloc(8);
  header.writeUInt32LE(0x31495344);
  header.writeUInt32LE(data.length, 4);
  return Buffer.concat([header, createHash('sha256').update(data).digest(), data]);
}

test('import rejects corrupt or incomplete snapshots before provisioning', () => {
  const bytes = envelope('sample');
  assert.equal(validateSave(bytes), bytes);
  assert.throws(() => validateSave(bytes.subarray(1)));
  assert.throws(() => validateSave(bytes.subarray(0, bytes.length - 1)));
  bytes[40] ^= 1;
  assert.throws(() => validateSave(bytes));
});

test('worker framing waits for persistence and rejects truncated and oversized frames', async () => {
  const frame = Buffer.alloc(13);
  frame.writeInt32LE(9);
  frame[4] = 2;
  frame.writeUInt32LE(0x01535244, 5);
  const other = Buffer.from(frame);
  other[4] = 3;
  const sequence = [];
  await readFrames([frame.subarray(0, 2), Buffer.concat([frame.subarray(2), other])], async tag => {
    sequence.push(tag);
    await delay(1);
    sequence.push(-tag);
  });
  assert.deepEqual(sequence, [2, -2, 3, -3]);
  await assert.rejects(readFrames([frame.subarray(0, 7)], assert.fail), /Incomplete/);
  frame.writeInt32LE(40 * 1024 * 1024);
  await assert.rejects(readFrames([frame], assert.fail), /Invalid length/);
});

const database = process.env.DRAVIO_TEST_DATABASE_URL;
const redis = process.env.DRAVIO_TEST_REDIS_URL;
const executable = process.env.DRAVIO_ISLAND_SERVER;

test('PostgreSQL isolates realms and fences stale writers after ownership changes',
  { skip: !database, timeout: 15000 }, async t => {
    const pool = new pg.Pool({ connectionString: database });
    const realm = 'test-' + randomUUID();
    let lease;
    t.after(async () => {
      await lease?.release();
      try {
        await pool.query('DELETE FROM dravio_profiles WHERE realm_id=$1', [realm]);
        await pool.query('DELETE FROM dravio_realms WHERE realm_id=$1', [realm]);
      } finally { await pool.end(); }
    });
    await ensureAccounts(pool, realm, 5000);
    const account = await provision(pool, realm);
    assert.equal(await authenticateIn(pool, realm)(account.token), account.accountId);
    assert.equal(await authenticateIn(pool, 'other')(account.token), null);
    assert.equal(await authenticateIn(pool, realm)('wrong'), null);
    lease = await leaseRealm(pool, realm, assert.fail);
    await assert.rejects(leaseRealm(pool, realm, assert.fail), /occupied/);
    const open = () => openProfile(pool, realm, lease.fence, account.accountId);
    const stale = await open(), owner = await open();
    await owner.commit(envelope('saved'));
    await assert.rejects(stale.commit(envelope('lost')), /Stale/);
    await lease.release();
    lease = await leaseRealm(pool, realm, assert.fail);
    await assert.rejects(owner.commit(envelope('old owner')), /Stale/);
    assert.deepEqual((await open()).snapshot, envelope('saved'));
    // Two independent handles race the same expected version; one and only
    // one compare-and-swap wins even when commands arrive together.
    const [one,two]=await Promise.all([open(),open()]);
    const contenders=[envelope('simultaneous A'),envelope('simultaneous B')];
    const race=await Promise.allSettled([one.commit(contenders[0]),two.commit(contenders[1])]);
    assert.equal(race.filter(r=>r.status==='fulfilled').length,1);
    assert.match(race.find(r=>r.status==='rejected').reason.message,/Stale/);
    assert.deepEqual((await open()).snapshot,contenders[race.findIndex(r=>r.status==='fulfilled')]);

  });

test('offline credential rotation preserves the snapshot and revokes the old token',
  {skip:!database,timeout:15000},async t=>{
    const pool=new pg.Pool({connectionString:database});
    const realm='recover-'+randomUUID(), other='recover-'+randomUUID();
    let lease;
    t.after(async()=>{
      await lease?.release();
      try {
        await pool.query('DELETE FROM dravio_profiles WHERE realm_id=ANY($1)',[[realm,other]]);
        await pool.query('DELETE FROM dravio_realms WHERE realm_id=ANY($1)',[[realm,other]]);
      } finally {await pool.end();}
    });
    await ensureAccounts(pool,realm,5000);
    await ensureAccounts(pool,other,5000);
    const issued=await provision(pool,realm,envelope('preserve'));
    lease=await leaseRealm(pool,realm,assert.fail);
    const owner=await openProfile(pool,realm,lease.fence,issued.accountId);
    await owner.commit(envelope('last receipt'));
    await assert.rejects(rotateCredential(pool,realm,issued.accountId),/occupied/);
    assert.equal(await authenticateIn(pool,realm)(issued.token),issued.accountId);
    await lease.release();
    lease=null;
    await assert.rejects(rotateCredential(pool,other,issued.accountId),/Account unavailable/);
    const rotated=await rotateCredential(pool,realm,issued.accountId);
    assert.notEqual(rotated.token,issued.token);
    assert.equal(rotated.accountId,issued.accountId);
    assert.equal(await authenticateIn(pool,realm)(issued.token),null);
    assert.equal(await authenticateIn(pool,realm)(rotated.token),issued.accountId);
    lease=await leaseRealm(pool,realm,assert.fail);
    assert.deepEqual((await openProfile(pool,realm,lease.fence,issued.accountId)).snapshot,envelope('last receipt'));
    await assert.rejects(owner.commit(envelope('stale')),/Stale/);
  });

const read = Buffer.alloc(32);
read.writeInt32LE(0x01435244);
read.fill(0xff, 12);

function command(uid) {
  const header = Buffer.from(read.subarray(0, 12));
  header.writeBigInt64LE(1n, 4);
  const parts = [header];
  for (const value of [randomUUID().replaceAll('-', ''), uid, 'intro.complete_or_skip', null, null]) {
    const length = Buffer.alloc(4);
    length.writeInt32LE(value === null ? -1 : value.length);
    parts.push(length, Buffer.from(value ?? ''));
  }
  return Buffer.concat(parts);
}

async function send(room, bytes = read) {
  const result = new Promise(resolve => {
    const off = room.onMessage(2, data => { off(); resolve(Buffer.from(data)); });
  });
  room.sendBytes(1, bytes);
  const reply = await result;
  assert.equal(reply.readInt32LE(), 0x01535244);
  assert.equal(reply.readInt32LE(4), -1);
  assert.equal(reply[57], 5); // projected state only
  return reply;
}

test('two SDK accounts use independent C# islands and resume committed commands without duplication',
  { skip: !database || !redis || !executable, timeout: 40000 }, async t => {
    const realm = 'test-' + randomUUID();
    const cwd = resolve(import.meta.dirname, '..');
    const env = {
      ...process.env, DATABASE_URL: database, REDIS_URL: redis, DRAVIO_REALM_ID: realm,
      DRAVIO_REALM_PORT: '0', DRAVIO_REALM_SOCIAL_PORT: '0', DRAVIO_REALM_WORKERS: '2',
      DEBUG: 'colyseus:*',
    };
    const issue = (...args) => JSON.parse(execFileSync(process.execPath,
      ['host.mjs', '--provision', ...args], { cwd, env }));
    const one = issue(), two = issue(), three = issue();
    const pool = new pg.Pool({ connectionString: database });
    const child = spawn(process.execPath, ['host.mjs'], { cwd, env });
    const exited = once(child, 'exit');
    let logs = '';
    for (const stream of [child.stdout, child.stderr]) stream.on('data', data => { logs += data; });
    t.after(async () => {
      if (child.exitCode === null) child.kill();
      const guard = setTimeout(() => child.kill('SIGKILL'), 17000);
      const [code] = await exited;
      clearTimeout(guard);
      try {
        await pool.query('DELETE FROM dravio_profiles WHERE realm_id=$1', [realm]);
        await pool.query('DELETE FROM dravio_realms WHERE realm_id=$1', [realm]);
      } finally { await pool.end(); }
      for (const account of [one, two, three]) assert.ok(!logs.includes(account.token));
      if (process.platform !== 'win32') assert.equal(code, 0);
    });
    const ready = await Promise.race([once(child.stdout, 'data'), exited]);
    assert.ok(Buffer.isBuffer(ready[0]), 'Realm failed to start');
    const { port, socialPort } = JSON.parse(ready[0]);
    const health = async () => (await fetch('http://127.0.0.1:' + socialPort + '/healthz')).json();
    assert.equal((await health()).ready, true);
    const client = new Client('http://127.0.0.1:' + port);
    const connect = async ({ token }) => {
      const room = await client.create('island', { token });
      room.reconnection.enabled = false;
      room.onMessage(3, () => {});
      return room;
    };
    await assert.rejects(connect({ token: 'e'.repeat(64) }), { code: 525 });
    await assert.rejects(client.create('island', { token: one.token, accountId: two.accountId }), { code: 525 });
    await assert.rejects(client.create('island', { token: one.token, client_version: 3 }), { code: 426 });
    const [a, b] = await Promise.all([connect(one), connect(two)]);
    assert.equal((await health()).workers, 2);
    const conflicts = await Promise.allSettled(Array.from({length:5}, () => connect(one)));
    assert.ok(conflicts.every(x => x.status === 'rejected' && x.reason.code === 409));
    assert.equal((await health()).workers, 2); // Conflicts never displace the existing owner.
    await assert.rejects(connect(three), { code: 503 });
    const [start, other] = await Promise.all([send(a), send(b)]);
    const uid = start.toString('latin1').match(/[0-9a-f]{32}/)[0];
    assert.equal(other.includes(uid), false);
    const request = command(uid);
    assert.equal((await send(a, request)).readBigInt64LE(32), 1n);
    const snapshot = await pool.query('SELECT snapshot FROM dravio_profiles WHERE realm_id=$1 AND account_id=$2',
      [realm, one.accountId]);
    // Persistent island.sav contains the sequence after its 40-byte envelope,
    // 4-byte version and 8-byte clock. It must already exist at acknowledgement.
    assert.equal(validateSave(snapshot.rows[0].snapshot).readBigInt64LE(52), 1n);
    assert.equal((await send(b)).readBigInt64LE(32), 0n);
    await a.leave();
    let resumed;
    for (let i = 0; !resumed; i++) {
      try { resumed = await connect(one); }
      catch (error) {
        if (error.code !== 409 || i >= 40) throw error;
        await delay(100);
      }
    }
    assert.equal((await send(resumed)).readBigInt64LE(32), 1n);
    assert.equal((await send(resumed, request)).readBigInt64LE(32), 1n);
    await resumed.leave();

    await t.test('a failed commit closes the stale worker before sending a success reply', async () => {
      const key = [realm, two.accountId];
      await pool.query('UPDATE dravio_profiles SET version=version+1 WHERE realm_id=$1 AND account_id=$2', key);
      const lost = new Promise(resolve => b.onLeave(() => resolve('closed')));
      const pending = send(b, command(other.toString('latin1').match(/[0-9a-f]{32}/)[0]));
      assert.equal(await Promise.race([lost, pending]), 'closed');
      const stored = await pool.query('SELECT snapshot FROM dravio_profiles WHERE realm_id=$1 AND account_id=$2', key);
      assert.equal(validateSave(stored.rows[0].snapshot).readBigInt64LE(52), 0n);
    });

    await t.test('operator migration carries the original island and receipt into a new account', async () => {
      const dir = await mkdtemp(resolve(tmpdir(), 'dravio-import-'));
      try {
        const path = resolve(dir, 'island.sav');
        await writeFile(path, snapshot.rows[0].snapshot);
        const issued = issue(path);
        const room = await connect(issued);
        const initial = await send(room);
        assert.ok(initial.includes(uid));
        assert.equal(initial.readBigInt64LE(32), 1n);
        assert.equal((await send(room, request)).readBigInt64LE(32), 1n);
        await room.leave();
      } finally { await rm(dir, { recursive: true, force: true }); }
    });
  });

test('standby waits without binding, then takes over both ports and the last committed receipt after a crash',
  { skip: !database || !redis || !executable, timeout: 30000 }, async t => {
    const realm = 'test-' + randomUUID();
    const cwd = resolve(import.meta.dirname, '..');
    const scratch = await mkdtemp(resolve(tmpdir(), 'dravio-failover-'));
    const env = {
      ...process.env, DATABASE_URL: database, REDIS_URL: redis, DRAVIO_REALM_ID: realm,
      DRAVIO_REALM_PORT: '0', DRAVIO_REALM_SOCIAL_PORT: '0',
      TMPDIR: scratch, TMP: scratch, TEMP: scratch,
    };
    const pool = new pg.Pool({ connectionString: database });
    const fence = async () => (await pool.query('SELECT fence FROM dravio_realms WHERE realm_id=$1',
      [realm])).rows[0].fence;
    const children = [];
    function launch(...args) {
      const child = spawn(process.execPath, ['host.mjs', ...args], { cwd, env });
      const exited = once(child, 'exit');
      children.push({ child, exited });
      return {
        child, exited,
        ready: Promise.race([once(child.stdout, 'data'), exited]),
        waiting: Promise.race([once(child.stderr, 'data'), exited]),
      };
    }
    t.after(async () => {
      for (const { child, exited } of children.reverse()) {
        if (child.exitCode === null && !child.signalCode) child.kill();
        const guard = setTimeout(() => child.kill('SIGKILL'), 5000);
        await exited;
        clearTimeout(guard);
      }
      try {
        await pool.query('DELETE FROM dravio_profiles WHERE realm_id=$1', [realm]);
        await pool.query('DELETE FROM dravio_realms WHERE realm_id=$1', [realm]);
      } finally {
        await pool.end();
        await rm(scratch, { force: true, recursive: true, maxRetries: 4 });
      }
    });

    const { token } = JSON.parse(execFileSync(process.execPath, ['host.mjs', '--provision'], { cwd, env }));
    const primary = launch();
    const ports = JSON.parse((await primary.ready)[0]);
    const client = new Client('http://127.0.0.1:' + ports.port);
    const room = await client.create('island', { token });
    room.reconnection.enabled = false;
    room.onMessage(3, () => {});
    const initial = await send(room);
    const uid = initial.toString('latin1').match(/[0-9a-f]{32}/)[0];
    const request = command(uid);
    assert.equal((await send(room, request)).readBigInt64LE(32), 1n);
    const owner = await fence();

    env.DRAVIO_REALM_PORT = String(ports.port);
    env.DRAVIO_REALM_SOCIAL_PORT = String(ports.socialPort);
    const standby = launch('--standby');
    assert.match(String((await standby.waiting)[0]), /standby waiting for lease/);
    assert.equal(await Promise.race([standby.ready, delay(1200, 'waiting')]), 'waiting');
    assert.equal(await fence(), owner);
    assert.equal((await send(room)).readBigInt64LE(32), 1n);

    // Simulate an abrupt host loss, bypassing any graceful final save.
    const disconnected = new Promise(resolve => room.onLeave(resolve));
    primary.child.kill('SIGKILL');
    await Promise.all([primary.exited, disconnected]);
    assert.deepEqual(JSON.parse((await standby.ready)[0]), ports);
    assert.notEqual(await fence(), owner);
    const health = await fetch('http://127.0.0.1:' + ports.socialPort + '/healthz');
    assert.equal((await health.json()).ready, true);
    const restored = await client.create('island', { token });
    restored.reconnection.enabled = false;
    restored.onMessage(3, () => {});
    const resumed = await send(restored);
    assert.ok(resumed.includes(uid));
    assert.equal(resumed.readBigInt64LE(32), 1n);
    assert.equal((await send(restored, request)).readBigInt64LE(32), 1n);
    await restored.leave();
  });

test('SIGTERM drains a blocked in-flight island commit before releasing the realm',
  {skip:!database||!redis||!executable,timeout:35000},async t=>{
    const realm='drain-'+randomUUID();
    const cwd=resolve(import.meta.dirname,'..');
    const pool=new pg.Pool({connectionString:database});
    const env={...process.env,DATABASE_URL:database,REDIS_URL:redis,DRAVIO_REALM_ID:realm,
      DRAVIO_REALM_PORT:'0',DRAVIO_REALM_SOCIAL_PORT:'0',DRAVIO_REALM_WORKERS:'2'};
    const account=JSON.parse(execFileSync(process.execPath,['host.mjs','--provision'],{cwd,env}));
    const hosts=[];
    let blocker;
    t.after(async()=>{
      if(blocker){await blocker.query('ROLLBACK').catch(()=>{});blocker.release();}
      for(const h of hosts){
        if(h.child.exitCode===null) h.child.kill();
        const timer=setTimeout(()=>h.child.kill('SIGKILL'),10000);
        try{await h.exited;}finally{clearTimeout(timer);}
      }
      try{
        await pool.query('DELETE FROM dravio_profiles WHERE realm_id=$1',[realm]);
        await pool.query('DELETE FROM dravio_realms WHERE realm_id=$1',[realm]);
      }finally{await pool.end();}
    });
    async function launch(){
      const child=spawn(process.execPath,['host.mjs'],{cwd,env});
      const exited=once(child,'exit');
      const h={child,exited,diagnostics:[]};
      child.stderr.on('data',b=>h.diagnostics.push(b.toString().replace(/[a-f0-9]{64}/g,'[redacted]')));
      hosts.push(h);
      const [first]=await Promise.race([once(child.stdout,'data'),exited]);
      assert.ok(Buffer.isBuffer(first),'Host startup');
      return {...h,...JSON.parse(first)};
    }
    async function connect(h){
      const room=await new Client('http://127.0.0.1:'+h.port).create('island',{token:account.token});
      room.reconnection.enabled=false;
      room.onMessage(3,()=>{});
      return room;
    }
    const old=await launch(), room=await connect(old);
    const start=await send(room);
    const uid=start.toString('latin1').match(/[0-9a-f]{32}/)[0];
    const packet=command(uid);
    blocker=await pool.connect();
    await blocker.query('BEGIN');
    const pid=(await blocker.query('SELECT pg_backend_pid() AS pid')).rows[0].pid;
    await blocker.query('SELECT 1 FROM dravio_profiles WHERE realm_id=$1 AND account_id=$2 FOR UPDATE',[realm,account.accountId]);
    room.sendBytes(1,packet);
    let waiting=false;
    for(let i=0;i<100&&!waiting;i++){
      waiting=(await pool.query(`SELECT EXISTS(SELECT 1 FROM pg_stat_activity
        WHERE $1::int=ANY(pg_blocking_pids(pid)) AND application_name='dravio-realm'
          AND query LIKE '%UPDATE dravio_profiles%') AS yes`,[pid])).rows[0].yes;
      if(!waiting) await delay(20);
    }
    assert(waiting,'The real worker commit must be waiting on our lock');
    old.child.kill('SIGTERM');
    // The process is in maintenance while an accepted DB write is blocked.
    await delay(100);
    assert.equal(old.child.exitCode,null);
    await blocker.query('COMMIT');
    blocker.release();blocker=null;
    const [code]=await old.exited;
    if(process.platform!=='win32')assert.equal(code,0,old.diagnostics.join(''));
    const saved=(await pool.query('SELECT snapshot FROM dravio_profiles WHERE realm_id=$1 AND account_id=$2',[realm,account.accountId])).rows[0].snapshot;
    assert.equal(validateSave(saved).readBigInt64LE(52),1n);
    const next=await launch(), resumed=await connect(next);
    assert.equal((await send(resumed)).readBigInt64LE(32),1n);
    assert.equal((await send(resumed,packet)).readBigInt64LE(32),1n);
    await resumed.leave();
  });
