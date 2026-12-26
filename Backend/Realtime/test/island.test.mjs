// End-to-end compatibility with the official Colyseus SDK. Everything written
// by the worker lives under the temporary test directory, never the player's.
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import { once } from 'node:events';
import { connect as dial, createServer } from 'node:net';
import { randomBytes } from 'node:crypto';
import { mkdtempSync, existsSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { setTimeout as wait } from 'node:timers/promises';
import { Client } from '@colyseus/sdk';
import { startServer } from '../../../Client/tools/local-server.mjs';

const root = mkdtempSync(join(tmpdir(), 'Wings realtime '));
const executable = join(root, 'bin', process.platform === 'win32' ? 'WingsToLight.IslandServer.exe' : 'WingsToLight.IslandServer');

before(() => {
  const project = resolve(import.meta.dirname, '../../IslandServer/WingsToLight.IslandServer.csproj');
  execFileSync('dotnet', ['publish', project, '-c', 'Release', '--artifacts-path', join(root, 'obj'),
    '-o', join(root, 'bin'), '--no-self-contained', '-p:NuGetAudit=false'], { timeout: 120000 });
});
after(() => rmSync(root, { recursive: true, force: true, maxRetries: 4 }));

async function start(t, name, p1Only = false, features = undefined) {
  const directory = join(root, name);
  const token = randomBytes(32).toString('hex');
  const child = spawn(process.execPath, ['server.mjs', '--managed'], {
    cwd: resolve(import.meta.dirname, '..'), env: { ...process.env, DEBUG: 'colyseus:*', WINGS_EXPEDITIONS: p1Only ? '1' : '0', WINGS_SURVIVAL: p1Only ? '1' : '0' },
  });
  const exited = once(child, 'exit');
  let errors = '', stdout = '';
  child.stderr.on('data', b => { errors += b; });
  child.stdout.on('data', b => { stdout += b; });
  t.after(async () => {
    if (child.exitCode === null) child.stdin.end();
    const guard = setTimeout(() => child.kill('SIGKILL'), 6500);
    const [code] = await exited;
    clearTimeout(guard);
    assert.equal(code, 0);
    assert.match(stdout, /^\d+\n$/);
    assert.ok(!errors.includes(token) && !errors.includes(directory));
  });
  const config = JSON.stringify({ executable, token, directory, p1Only, features }) + '\r\n';
  // The managed startup handshake need not arrive in a single pipe read.
  child.stdin.write(config.slice(0, 17));
  await wait(20);
  child.stdin.write(config.slice(17));
  const ready = once(child.stdout, 'data');
  await Promise.race([ready, exited]);
  assert.match(stdout, /^\d+\n$/);
  const client = new Client('http://127.0.0.1:' + Number(stdout));
  async function connect() {
    const room = await client.create(p1Only ? 'island_p1' : 'island', p1Only ? { token, p1_alpha: 1 } : { token });
    room.reconnection.enabled = false;
    return room;
  }
  return { connect, client, token, directory, child, exited, port: Number(stdout) };
}

function receive(room, tag) {
  return new Promise(resolve => {
    const off = room.onMessage(tag, data => {
      off();
      resolve(Buffer.from(data));
    });
  });
}

const read = Buffer.alloc(32);
read.writeInt32LE(0x01435244);
read.fill(0xff, 12);

async function send(room, bytes = read) {
  const reply = receive(room, 2);
  room.sendBytes(1, bytes);
  return await reply;
}

function snapshot(bytes) {
  assert.equal(bytes.readInt32LE(), 0x01535244);
  assert.equal(bytes.readInt32LE(4), -1);
  assert.equal(bytes.readInt32LE(48) + 56, bytes.length);
  assert.equal(bytes.readInt32LE(bytes.length - 4), -1); // no receipt on reads
  assert.equal(bytes.readInt32LE(52), 0x49565244);
  assert.equal(bytes[57], 5); // projected state, never the full server snapshot
  return {
    now: bytes.readBigInt64LE(8),
    lastVisit: bytes.readBigInt64LE(24),
    sequence: bytes.readBigInt64LE(32),
  };
}

test('SDK authenticates one player, receives a pushed snapshot and leaves cleanly', { timeout: 30000 }, async t => {
  const host = await start(t, 'Đảo trên máy');
  await assert.rejects(host.client.create('island', { token: 'f'.repeat(64) }), { code: 525 });
  await assert.rejects(host.client.create('island', { token: host.token, directory: root }), { code: 525 });
  assert.equal(existsSync(host.directory), false);
  const room = await host.connect();
  const initial = snapshot(await send(room));
  await assert.rejects(host.connect(), { code: 409 });
  assert.ok(existsSync(join(host.directory, 'island.sav')));
  // No second request. The authoritative worker must initiate the update.
  const pushed = snapshot(await receive(room, 3));
  assert.ok(pushed.now > initial.now);
  assert.equal(pushed.sequence, initial.sequence);
  await room.leave();

  // A second create may briefly wait for the first worker to release the lock.
  let resumed;
  for (let n = 0; !resumed; n++) {
    try { resumed = await host.connect(); }
    catch (error) {
      if (error.code !== 409 || n >= 40) throw error;
      await wait(100);
    }
  }
  const saved = snapshot(await send(resumed));
  assert.ok(saved.lastVisit >= initial.now);
  assert.equal(saved.sequence, initial.sequence);
  const left = new Promise(resolve => resumed.onLeave(resolve));
  host.child.stdin.end(); // simulate the parent process going away
  await left;
  assert.equal((await host.exited)[0], 0);
});

// A phone that changes network never says goodbye: its old link stays open but answers nothing.
test('a silent link gives the island back quickly, a live one keeps it', { timeout: 30000 }, async t => {
  const host = await start(t, 'Đổi mạng');
  const links = [];
  const mast = createServer(near => {
    const far = dial(host.port, '127.0.0.1');
    links.push(near, far);
    for (const link of [near, far]) link.on('error', () => {});
    near.pipe(far).pipe(near);
  });
  mast.listen(0, '127.0.0.1');
  await once(mast, 'listening');
  t.after(() => { for (const link of links) link.destroy(); mast.close(); });
  const live = await new Client('http://127.0.0.1:' + mast.address().port).create('island', { token: host.token });
  live.reconnection.enabled = false;
  const first = snapshot(await send(live));
  for (let n = 0; n < 8; n++) {
    await assert.rejects(host.connect(), { code: 409 });
    await wait(500);
  }
  assert.equal(snapshot(await send(live)).sequence, first.sequence);

  // Out of range: nothing passes in either direction and neither end is told.
  for (const link of links) { link.unpipe(); link.pause(); }
  const lost = Date.now();
  let back;
  while (!back) {
    try { back = await host.connect(); }
    catch (error) {
      if (error.code !== 409) throw error;
      await wait(100);
    }
  }
  assert.ok(Date.now() - lost < 5000, `took ${Date.now() - lost} ms`);
  assert.equal(snapshot(await send(back)).sequence, first.sequence);
  await back.leave();
});

test('an invalid first frame cannot create a save', { timeout: 12000 }, async t => {
  const host = await start(t, 'invalid');
  const room = await host.connect();
  const closed = new Promise(resolve => room.onLeave(resolve));
  const reply = await send(room, Buffer.concat([read, Buffer.from([1])]));
  assert.equal(reply.subarray(8).toString(), 'INVALID_REQUEST');
  await closed;
  assert.equal(existsSync(host.directory), false);
});

test('an oversized binary request closes the room before an island is opened', { timeout: 12000 }, async t => {
  const host = await start(t, 'oversized');
  const room = await host.connect();
  const closed = new Promise(resolve => room.onLeave(resolve));
  room.sendBytes(1, Buffer.alloc(24 * 1024 + 1));
  await closed;
  assert.equal(existsSync(host.directory), false);
});

test('P1 staging has separate admission and resumes the same save after carrier-style disconnect', { timeout: 20000 }, async t => {
  const host = await start(t, 'P1 staging', true);
  await assert.rejects(host.client.create('island_p1', { token: host.token }), { code: 525 });
  await assert.rejects(host.client.create('island_p1', { token: 'f'.repeat(64), p1_alpha: 1 }), { code: 525 });
  assert.equal(existsSync(host.directory), false);
  const room = await host.connect();
  const first = snapshot(await send(room));
  await assert.rejects(host.connect(), { code: 409 });
  await room.leave(false);
  await wait(600);
  let resumed;
  for (let n = 0; !resumed; n++) {
    try { resumed = await host.connect(); }
    catch (error) {
      if (error.code !== 409 || n >= 40) throw error;
      await wait(100);
    }
  }
  await wait(350); // simulate delayed remote read
  const second = snapshot(await send(resumed));
  assert.equal(second.sequence, first.sequence);
  assert.ok(second.lastVisit >= first.now);
  await resumed.leave();
});

test('Android QA counts only the first successful sync of each local session', { timeout: 30000 }, async t => {
  const host = await startServer(join(root, 'phone'), { executable, features: [], observeSessions: true });
  t.after(() => host.stop());
  const client = new Client(host.env.WINGS_REALTIME_URL);
  const connect = async () => {
    for (let n = 0; ; n++) {
      try {
        const room = await client.create('island_p1', { token: host.token, p1_alpha: 1 });
        room.reconnection.enabled = false;
        return room;
      } catch (error) {
        if (error.code !== 409 || n >= 40) throw error;
        await wait(100);
      }
    }
  };
  const broken = await connect();
  const closed = new Promise(resolve => broken.onLeave(resolve));
  assert.equal((await send(broken, Buffer.concat([read, Buffer.from([1])]))).subarray(8).toString(), 'INVALID_REQUEST');
  await closed;
  for (const expected of [1, 2]) {
    const room = await connect();
    assert.equal(host.initialReplies, expected - 1);
    snapshot(await send(room));
    snapshot(await send(room));
    for (let i = 0; i < 100 && host.initialReplies < expected; i++) await wait(20);
    assert.equal(host.initialReplies, expected);
    await room.leave();
  }
});

test('a solo P1 room opens a later feature only when its host names it', { timeout: 20000 }, async t => {
  const version = async (name, features) => {
    const room = await (await start(t, name, true, features)).connect();
    const bytes = await send(room);
    snapshot(bytes);
    await room.leave();
    return bytes[56];
  };
  assert.ok(await version('plain P1') < 5);
  assert.equal(await version('with research', ['research']), 5); // state v5 carries research
});
