import { BehaviorWindow } from './behavior.mjs';
// Binary compatibility with Backend/IslandServer/RoomWorker.cs. Each child
// receives a private work directory and its own restored snapshot. No player
// tokens or database connection strings are passed to the worker.
import { spawn } from 'node:child_process';
import { mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { compatible } from './version.mjs';
import { openProfile } from './accounts.mjs';
import { renameSync, writeFileSync } from 'node:fs';
import { islandPrefixes, blocksIsland } from './killswitch.mjs';
import { commandTrace } from './trace.mjs';
import { CAPTURED_ENDPOINTS } from './battle-inputs.mjs';

const REQUEST = 1, REPLY = 2, PUSH = 3;
export const REQUEST_LIMIT = 24 * 1024;
const REPLY_LIMIT = 34 * 1024 * 1024;

// Read one complete bounded frame at a time. Awaiting deliver() serializes
// PostgreSQL writes and applies backpressure to the worker's output pipe.
export async function readFrames(stream, deliver) {
  const header = Buffer.alloc(4);
  let frame = header, offset = 0;
  for await (const chunk of stream) {
    for (let pos = 0; pos < chunk.length;) {
      const size = Math.min(frame.length - offset, chunk.length - pos);
      chunk.copy(frame, offset, pos, pos + size);
      pos += size;
      offset += size;
      if (offset !== frame.length) continue;
      if (frame === header) {
        const length = header.readInt32LE();
        if (length < 9 || length > REPLY_LIMIT) throw Error('Invalid length');
        frame = Buffer.allocUnsafe(length);
      } else {
        if (frame.readUInt32LE(1) !== 0x01535244) throw Error('Invalid response');
        await deliver(frame[0], frame.subarray(1));
        frame = header;
      }
      offset = 0;
    }
  }
  if (offset || frame !== header) throw Error('Incomplete frame');
}

function environment(accountId, capture) {
  const env = { DRAVIO_EXPEDITIONS: '1', DRAVIO_SURVIVAL: '1', DRAVIO_REALM_ACCOUNT_ID: accountId };
  if (capture) env.DRAVIO_BATTLE_CAPTURE = '1';
  for (const name of ['PATH', 'DOTNET_ROOT', 'DOTNET_ROOT_X64', 'HOME', 'TEMP', 'TMP',
    'TMPDIR', 'SystemRoot', 'USERPROFILE', 'LANG']) {
    if (process.env[name]) env[name] = process.env[name];
  }
  return env;
}

// Endpoint of a client request frame (IslandRequest.Write): magic, sequence,
// then length-prefixed UTF-8 id, uid and endpoint. Null for a read or a frame
// the worker will reject anyway. Used only for kill switches and tracing.
export function requestEndpoint(bytes) {
  try {
    const b = Buffer.from(bytes.buffer, bytes.byteOffset, bytes.length);
    if (b.length < 12 || b.readUInt32LE(0) !== 0x01435244) return null;
    let at = 12;
    for (let field = 0; field < 3; field++) {
      const n = b.readInt32LE(at);
      at += 4;
      if (n === -1) { if (field === 2) return null; continue; }
      if (n < 0 || n > 128 || at + n > b.length) return null;
      if (field === 2) return b.toString('utf8', at, at + n);
      at += n;
    }
  } catch { return null; }
  return null;
}

// battle-input.bin from Backend/IslandServer/BattleCapture.cs, removed once
// read so a rejected later battle never records an older input twice.
export async function takeCapture(directory) {
  const file = join(directory, 'battle-input.bin');
  try {
    const bytes = await readFile(file);
    await rm(file, { force: true });
    return bytes;
  } catch { return null; }
}

// Atomically replace the worker's paused.json (read by FeaturePause.cs).
export function writePause(directory, paused) {
  const file = join(directory, 'paused.json');
  writeFileSync(file + '.next', JSON.stringify({ prefixes: islandPrefixes(paused) }), { mode: 0o600 });
  renameSync(file + '.next', file);
}

export function islandRoom({ Room, ServerError, pool, realmId, fence, authenticate,
  executable, workers, onProfile, owners, minimum = 1, behaviorAudit = false, accepting = () => true, onDrainError = () => {},
  switches = null, tracer = null, battleInputs = null, onCommand = () => {}, onOpen = async () => {}, onClose = () => {} }) {
  // The seat reservation itself owns the lease. Abandoned reservations expire
  // in Colyseus and release it via onDispose without ever starting a process.
  return class Island extends Room {
    static async onAuth(_bearer, options) {
      if (!accepting()) throw new ServerError(503, 'Realm maintenance');
      if (!options || !Object.hasOwn(options, 'token') ||
          Object.keys(options).some(k => k !== 'token' && k !== 'client_version')) return false;
      if (!compatible(options.client_version, minimum)) throw new ServerError(426, 'CLIENT_UPDATE_REQUIRED');
      delete options.client_version;
      const token = options.token;
      delete options.token;
      let accountId;
      try { accountId = await authenticate(token); }
      catch { throw new ServerError(503, 'Account unavailable'); }
      if (!accountId) return false;
      if (!accepting()) throw new ServerError(503, 'Realm maintenance');
      options.accountId = accountId;
      return { accountId };
    }

    async onCreate({ accountId }) {
      if (!accepting()) throw new ServerError(503, 'Realm maintenance');
      if (!accountId || owners.has(accountId)) throw new ServerError(409, 'Island in use');
      if (owners.size >= workers) throw new ServerError(503, 'Realm busy');
      this.accountId = accountId;
      if (behaviorAudit) this.behavior = new BehaviorWindow();
      owners.set(accountId, this);
      this.maxClients = 1;
      this.maxMessagesPerSecond = 25;
      this.patchRate = null;
      this.seatReservationTimeout = 10;
      await this.setPrivate(true);
      this.onMessageBytes(REQUEST, (client, bytes) => {
        if (this.closing) return;
        if (!accepting()) { client.leave(4010); this.stop(); return; }
        if (this.pending || !(bytes instanceof Uint8Array) || !bytes.length ||
            bytes.length > REQUEST_LIMIT) return this.fail(client);
        if (this.behavior && bytes.length >= 12) {
          const header = Buffer.from(bytes.buffer, bytes.byteOffset, 12);
          if (header.readUInt32LE(0) === 0x01435244)
            this.behavior.sample(header.readBigInt64LE(4), performance.now());
        }
        const endpoint = requestEndpoint(bytes);
        if (switches && this.pauseVersion !== switches.version) {
          // A switch flipped since the last command: the worker must see the
          // new list before this command, not after.
          try { writePause(this.directory, switches.paused); this.pauseVersion = switches.version; }
          catch { return this.fail(client); }
        }
        if (endpoint) {
          this.command = { endpoint, paused: switches ? blocksIsland(switches.paused, endpoint) : null,
            trace: tracer ? commandTrace(tracer, endpoint) : null };
          this.command.trace?.mark('worker.compute');
        }
        const frame = Buffer.allocUnsafe(4 + bytes.length);
        frame.writeInt32LE(bytes.length);
        frame.set(bytes, 4);
        this.pending = true;
        this.arm(client, 15000);
        this.worker.stdin.write(frame);
      });
    }

    async onJoin(client) {
      if (!accepting()) throw new ServerError(503, 'Realm maintenance');
      if (client.auth?.accountId !== this.accountId || owners.get(this.accountId) !== this)
        throw new ServerError(403, 'Denied');
      try {
        this.opening = this.open(client);
        await this.opening;
      } catch { throw new ServerError(503, 'Profile unavailable'); }
    }

    async open(client) {
      const profile = await openProfile(pool, realmId, fence, this.accountId);
      await onOpen(this.accountId);
      this.openedAt = Date.now();
      const directory = this.directory = await mkdtemp(join(tmpdir(), 'dravio-'));
      if (switches) { writePause(directory, switches.paused); this.pauseVersion = switches.version; }
      const save = join(directory, 'island.sav');
      if (profile.snapshot) await writeFile(save, profile.snapshot, { mode: 0o600, flag: 'wx' });
      const worker = this.worker = spawn(executable, ['--room', directory], {
        stdio: ['pipe', 'pipe', 'ignore'], windowsHide: true, shell: false,
        env: environment(this.accountId, !!battleInputs),
      });
      worker.on('error', () => this.fail(client));
      worker.stdin.on('error', () => this.fail(client));
      this.exited = new Promise(resolve => worker.once('close', (code,signal) => resolve([code,signal])));
      this.arm(client, 15000);
      this.frames = readFrames(worker.stdout, async (tag, bytes) => {
        if (tag === REPLY ? !this.pending : tag !== PUSH || !this.ready)
          throw Error('Unexpected worker frame');
        const command = tag === REPLY ? this.command : null;
        if (tag === REPLY) this.command = null;
        if (bytes.readInt32LE(4) === -1) {
          // Never acknowledge an island mutation (including a timer settlement)
          // or expose the new public state until the snapshot is durable.
          // Read the projection first. A subsequent tick may commit its own
          // save while this frame waits for the database. Its later projection
          // belongs to that frame, never to an earlier durable save.
          const raw = await this.projection(directory);
          command?.trace?.mark('pg.commit');
          await profile.commit(await readFile(save));
          if (raw !== undefined && raw !== this.lastPublic && !this.closing) {
            command?.trace?.mark('realm.publish');
            await onProfile(this.accountId, raw);
            this.lastPublic = raw;
          }
        }
        if (this.closing) return;
        if (client.ref.bufferedAmount > REPLY_LIMIT) throw Error('Slow client');
        if (tag === REPLY) {
          this.pending = false;
          this.ready = true;
        }
        if (!this.pending) this.arm(client, 30000);
        // Take the battle input before the client can send the next command,
        // which may overwrite it. Stored after the reply, never awaited.
        const capture = command && battleInputs && CAPTURED_ENDPOINTS.has(command.endpoint) &&
          bytes.readInt32LE(4) === -1 ? await takeCapture(directory) : null;
        command?.trace?.mark('client.send');
        client.sendBytes(tag, bytes);
        if (command) {
          const error = bytes.readInt32LE(4) !== -1;
          const summary = command.trace?.end({ error, paused: command.paused });
          onCommand(this.accountId, { endpoint: command.endpoint, paused: command.paused, error, ...summary });
        }
        if (capture) battleInputs.recordPve(this.accountId, capture);
      });
      this.frames.then(() => this.fail(client), () => this.fail(client));
    }

    async projection(directory) {
      let raw;
      try { raw = await readFile(join(directory, 'realm-public.json'), 'utf8'); }
      catch (error) {
        if (error.code === 'ENOENT') return;
        throw error;
      }
      if (Buffer.byteLength(raw) > 256 * 1024) throw Error('Oversized public profile');
      return raw;
    }

    arm(client, ms) {
      clearTimeout(this.timer);
      this.timer = setTimeout(() => this.fail(client), ms);
    }

    fail(client) {
      if (this.closing) return;
      client.leave(4010);
      this.stop();
    }

    stop() {
      return this.closing ??= this.release().catch(() => {
        if (!accepting()) onDrainError("cleanup");
        process.stderr.write('Realm worker cleanup failed.\n');
      });
    }

    async release() {
      if (this.opening) await this.opening.catch(() => {});
      clearTimeout(this.timer);
      if (this.worker) {
        // Drain an in-flight mutation even if the client disconnected before
        // the reply. A later retry then recovers the original stored receipt.
        this.worker.stdin.end();
        const force = setTimeout(() => this.worker.kill('SIGKILL'), 3000);
        const [code, signal] = await this.exited;
        clearTimeout(force);
        if (!accepting() && (code !== 0 || signal)) onDrainError("worker-exit");
        await this.frames.catch(() => { if (!accepting()) onDrainError("frame-persistence"); });
      }
      try {
        if (this.openedAt) onClose(this.accountId, Math.round((Date.now() - this.openedAt) / 1000));
        if (this.lastPublic !== undefined) await onProfile(this.accountId, null);
      } finally {
        if (this.directory) await rm(this.directory, { recursive: true, force: true, maxRetries: 4 });
      }
    }

    onLeave() { return this.stop(); }
    async onDispose() {
      await this.stop();
      if (owners.get(this.accountId) === this) owners.delete(this.accountId);
    }
  };
}
