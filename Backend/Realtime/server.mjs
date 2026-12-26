// The room transports the existing island protocol. Only the C# worker owns
// the save, clock, command sequence, validation and mutation receipts.
import { spawn } from 'node:child_process';
import { timingSafeEqual } from 'node:crypto';
import { createServer } from 'node:http';
import { isAbsolute } from 'node:path';
import { bucket, exclusive, hash, roster, validateProfiles } from './staging.mjs';

// Colyseus debug namespaces can print packet contents and write to stdout.
// This host is always private and only its port belongs on that stream.
delete process.env.DEBUG;
delete process.env.COLYSEUS_CLOUD;
const { Room, Server, ServerError, matchMaker } = await import('@colyseus/core');
const { WebSocketTransport } = await import('@colyseus/ws-transport');

const REQUEST = 1, REPLY = 2, PUSH = 3;
const REQUEST_LIMIT = 24 * 1024;
const REPLY_LIMIT = 34 * 1024 * 1024;
// A live phone answers a WebSocket ping within this, even on a slow network.
// Under two seconds, so the client's next retry already finds the island free.
const PROBE_MS = 1800;
const validToken = token => typeof token === 'string' && /^[a-f0-9]{64}$/.test(token);

// Pipes may split even a four-byte header or coalesce multiple pushes.
// Reserve at most one validated frame, and never repeatedly concatenate it.
async function readWorker(stream, deliver) {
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
        if (length < 2 || length > REPLY_LIMIT) throw Error('Invalid worker frame');
        frame = Buffer.allocUnsafe(length);
      } else {
        deliver(frame[0], frame.subarray(1));
        frame = header;
      }
      offset = 0;
    }
  }
}

// Finished post-P1 features a solo loopback server may open. The closed alpha never gets them.
const FEATURES = { research: 'DRAVIO_RESEARCH', expeditions: 'DRAVIO_EXPEDITIONS', survival: 'DRAVIO_SURVIVAL', decorations: 'DRAVIO_DECORATIONS',
  genetics: 'DRAVIO_GENETICS', story: 'DRAVIO_STORY', evolution: 'DRAVIO_EVOLUTION', achievements: 'DRAVIO_ACHIEVEMENTS', events: 'DRAVIO_EVENTS', forge: 'DRAVIO_FORGE', scrolls: 'DRAVIO_SCROLLS', weekly: 'DRAVIO_WEEKLY', festivals: 'DRAVIO_FESTIVALS', layouts: 'DRAVIO_LAYOUTS', mastery: 'DRAVIO_MASTERY', statuses: 'DRAVIO_STATUSES', evolution_e2: 'DRAVIO_EVOLUTION_E2', history: 'DRAVIO_HISTORY', skill_sets: 'DRAVIO_SKILL_SETS', memories: 'DRAVIO_MEMORIES', evolution_e3: 'DRAVIO_EVOLUTION_E3', evolution_rewards: 'DRAVIO_EVOLUTION_REWARDS', evolution_branch: 'DRAVIO_EVOLUTION_BRANCH' };

function islandRoom({ token, executable, directory, p1Only, features = [], invitations, stats }, firstReply) {
  // A private, one-seat room alone does not prevent a second create(). Keep
  // the host lease until the previous worker has released the island lock.
  let owner;
  const owners = new Map();
  const admission = new Map();
  return class Island extends Room {
    static onAuth(_bearer, options) {
      if (!validToken(options?.token) || Object.keys(options).length !== (p1Only ? 2 : 1) ||
          (p1Only && options.p1_alpha !== 1)) { stats.denied++; return false; }
      const profile = invitations ? invitations.get(hash(options.token)) :
        timingSafeEqual(Buffer.from(token), Buffer.from(options.token)) ? directory : undefined;
      if (!profile) { stats.denied++; return false; }
      if (invitations) {
        if (!admission.has(profile)) admission.set(profile, bucket(6, 1));
        if (!admission.get(profile)()) { stats.throttled++; throw new ServerError(429, 'Try later'); }
      }
      const holder = invitations ? owners.get(profile) : owner;
      if (holder) {
        holder.probe();
        throw new ServerError(409, 'Island in use');
      }
      delete options.p1_alpha;
      delete options.token; // Keep it out of the stored reservation and join options.
      return { granted: true, profile };
    }

    async onCreate() {
      if (invitations && stats.rooms >= 64) { stats.throttled++; throw new ServerError(429, 'Try later'); }
      if (!invitations) {
        if (owner) throw new ServerError(409, 'Island in use');
        owner = this;
      }
      stats.rooms++;
      this.counted = true;
      this.maxClients = 1;
      this.maxMessagesPerSecond = invitations ? 12 : 60;
      this.patchRate = null;
      this.seatReservationTimeout = 10;
      await this.setPrivate(true);
      const permit = bucket(12, 4);
      this.onMessageBytes(REQUEST, (client, bytes) => {
        if (this.closing) return;
        if (invitations && !permit()) { stats.throttled++; return this.fail(client); }
        if (!this.worker || this.pending || !(bytes instanceof Uint8Array) || bytes.length === 0 ||
            bytes.length > REQUEST_LIMIT) return this.fail(client);
        const frame = Buffer.allocUnsafe(4 + bytes.length);
        frame.writeInt32LE(bytes.length);
        frame.set(bytes, 4);
        this.pending = true;
        this.arm(client, 15000);
        this.worker.stdin.write(frame);
      });
    }

    onJoin(client) {
      if (client.auth?.granted !== true) throw new ServerError(403, 'Denied');
      const profile = client.auth.profile;
      this.seat = client.ref;
      if (invitations) {
        if (owners.has(profile)) throw new ServerError(409, 'Island in use');
        // Static authentication precedes seat reservation; claim again here.
        this.profile = profile;
        owners.set(profile, this);
      } else if (owner !== this) throw new ServerError(403, 'Denied');
      // --room-p1 switches every later feature off; with features open the clean environment names only those.
      const worker = this.worker = spawn(executable, [p1Only && !features.length ? '--room-p1' : '--room', profile], {
        env: p1Only ? { ...p1Environment(), ...Object.fromEntries(features.map(name => [FEATURES[name], '1'])) } : process.env,
        stdio: ['pipe', 'pipe', 'ignore'], windowsHide: true, shell: false,
      });
      worker.on('error', () => this.fail(client));
      worker.stdin.on('error', () => this.fail(client));
      stats.workers++;
      this.exited = new Promise(resolve => worker.once('close', () => { stats.workers--; resolve(); }));
      this.arm(client, 15000);
      readWorker(worker.stdout, (tag, bytes) => {
        if (this.closing) return;
        if ((tag === REPLY ? !this.pending : tag !== PUSH || !this.ready) ||
            client.ref.bufferedAmount > REPLY_LIMIT) return this.fail(client);
        if (tag === REPLY) {
          this.pending = false;
          if (!this.ready) firstReply?.(bytes);
          this.ready = true;
        }
        // The worker pushes a heartbeat at least every twenty seconds. An
        // unrelated push must never extend a pending command's deadline.
        if (!this.pending) this.arm(client, 30000);
        client.sendBytes(tag, bytes);
      }).then(() => this.fail(client), () => this.fail(client));
    }

    arm(client, delay) {
      clearTimeout(this.timer);
      this.timer = setTimeout(() => this.fail(client), delay);
    }

    // The same player is asking for the island again. After a phone changes
    // network the old link is dead but looks open until the transport's own
    // slower check. Ask it now; a link that still answers keeps the island.
    probe() {
      if (!this.seat || this.probing || this.closing) return;
      const seat = this.seat;
      const silent = this.probing = setTimeout(() => seat.terminate(), PROBE_MS);
      seat.once('pong', () => {
        clearTimeout(silent);
        this.probing = undefined;
      });
      seat.once('close', () => clearTimeout(silent));
      seat.ping();
    }

    fail(client) {
      if (this.closing) return;
      stats.connectionErrors++;
      client.leave(4010);
      this.stop();
    }

    stop() {
      if (!this.closing) {
        clearTimeout(this.timer);
        this.closing = this.release();
      }
      return this.closing;
    }

    async release() {
      if (!this.worker) return;
      // EOF lets the worker finish a pending atomic save. A wedged worker
      // cannot keep the player locked out forever.
      this.worker.stdin.end();
      const force = setTimeout(() => this.worker.kill('SIGKILL'), 2000);
      await this.exited;
      clearTimeout(force);
    }

    onLeave() { return this.stop(); }
    async onDispose() {
      await this.stop();
      if (owner === this) owner = undefined;
      if (owners.get(this.profile) === this) owners.delete(this.profile);
      if (this.counted) stats.rooms--;
    }
  };
}

function p1Environment() {
  const env = {};
  for (const key of ['PATH', 'HOME', 'USERPROFILE', 'TMP', 'TEMP', 'TMPDIR', 'SystemRoot',
    'DOTNET_ROOT', 'DOTNET_ROOT_X64', 'LANG', 'LC_ALL']) {
    if (process.env[key]) env[key] = process.env[key];
  }
  return env;
}

async function managedConfig() {
  // The parent owns this pipe for the entire session. No secrets on the CLI.
  const config = Buffer.alloc(32768);
  let size = 0;
  for await (const chunk of process.stdin.iterator({ destroyOnReturn: false })) {
    const newline = chunk.indexOf(10);
    const amount = newline < 0 ? chunk.length : newline;
    if (size + amount > config.length) throw Error('Oversized configuration');
    chunk.copy(config, size, 0, amount);
    size += amount;
    if (newline >= 0) return JSON.parse(config.toString('utf8', 0, size));
  }
  throw Error('Missing configuration');
}

async function main() {
  const managed = process.argv[2] === '--managed';
  if (process.argv.length !== (managed ? 3 : 2)) throw Error('Invalid arguments');
  const closedAlpha = !managed && process.env.DRAVIO_DEPLOYMENT === 'alpha-p1';
  if (!managed && (process.env.DRAVIO_DEPLOYMENT || process.env.DRAVIO_ALPHA_ROOT) && !closedAlpha) throw Error('Invalid deployment');
  const startupTimeout = setTimeout(() => process.exit(1), 15000);
  const config = managed ? await managedConfig() : {
    executable: process.env.DRAVIO_ISLAND_SERVER,
    directory: process.env.DRAVIO_ISLAND_DIR,
    token: process.env.DRAVIO_REALTIME_TOKEN,
    p1Only: process.env.DRAVIO_REALTIME_P1 === '1',
    features: (process.env.DRAVIO_REALTIME_FEATURES ?? '').split(',').filter(Boolean),
  };
  if (config.features?.length && (closedAlpha || !config.p1Only || config.features.some(name => !Object.hasOwn(FEATURES, name)))) throw Error('Invalid features');
  const stats = { rooms: 0, workers: 0, denied: 0, throttled: 0, connectionErrors: 0 };
  config.stats = stats;
  // Legacy solo or closed roster on one loopback origin.
  const port = managed ? 0 : Number(process.env.DRAVIO_REALTIME_PORT ?? 2567);
  if (!managed && (!Number.isInteger(port) || (port < 1024 && !(closedAlpha && port === 0)) || port > 65535)) throw Error('Invalid port');
  let unlock;
  if (closedAlpha) {
    if (!config.p1Only || config.token || config.directory || !isAbsolute(config.executable)) throw Error('Invalid alpha configuration');
    process.umask(0o077);
    const root = process.env.DRAVIO_ALPHA_ROOT;
    if (!root) throw Error('Missing alpha root');
    unlock = exclusive(root);
    try {
      config.invitations = roster(root);
      validateProfiles(root, config.invitations);
    } catch (error) { unlock(); throw error; }
  }
  delete process.env.DRAVIO_REALTIME_TOKEN;
  if (!closedAlpha && (!isAbsolute(config.directory) || !isAbsolute(config.executable) || !validToken(config.token))) {
    throw Error('Invalid server configuration');
  }
  if (config.p1Only !== undefined && typeof config.p1Only !== 'boolean') throw Error('Invalid P1 profile');
  const http = createServer({ headersTimeout: 5000, requestTimeout: 10000 });
  http.maxConnections = closedAlpha ? 128 : 16;
  const transport = new WebSocketTransport({ server: http, maxPayload: REQUEST_LIMIT + 2 });
  const game = new Server({
    transport, greet: false, gracefullyShutdown: false,
    logger: {
      debug() {}, info() {}, trace() {}, warn() {},
      error() { process.stderr.write('Wings to Light realtime connection error.\n'); },
    },
  });
  matchMaker.controller.exposedMethods = ['create'];
  // Local Android QA can count fresh sessions over its private IPC pipe. The
  // worker requires a read first. Only count a reply with no error string.
  const firstReply = !managed && !closedAlpha && process.connected ? bytes => {
    if (process.connected && bytes.length >= 8 && bytes.readInt32LE(0) === 0x01535244 && bytes.readInt32LE(4) === -1)
      process.send('island-ready');
  } : undefined;
  game.define(config.p1Only ? 'island_p1' : 'island', islandRoom(config, firstReply));
  await game.listen(port, '127.0.0.1');
  let sockets = 0;
  let stopping = false;
  if (closedAlpha) {
    const allowUpgrade = bucket(64,12);
    const upgrades = http.listeners('upgrade');
    http.removeAllListeners('upgrade');
    http.on('upgrade', (req, socket, head) => {
      if (sockets >= 64 || stopping || !allowUpgrade()) {
        stats.throttled++;
        socket.end('HTTP/1.1 503 Service Unavailable\r\nConnection: close\r\n\r\n');
        return;
      }
      sockets++;
      socket.once('close', () => sockets--);
      for (const upgrade of upgrades) upgrade.call(http, req, socket, head);
    });
  }

  // Keep the HTTP body bounded before Colyseus reads JSON. The official
  // SDK and the desktop client both send a tiny, fixed-length token POST.
  const routes = http.listeners('request');
  const permit = bucket(64, 12);
  http.removeAllListeners('request');
  http.on('request', (request, response) => {
    if (closedAlpha && request.method === 'GET' && request.url === '/healthz') {
      response.writeHead(200, { 'Content-Type': 'application/json', 'Cache-Control': 'no-store' });
      response.end(JSON.stringify({ ...stats, sockets, rssBytes: process.memoryUsage.rss() }));
      return;
    }
    if (stopping) { response.writeHead(503, { Connection: 'close' }).end(); return; }
    const length = Number(request.headers['content-length']);
    if (request.method !== 'POST' || request.url !== (config.p1Only ? '/matchmake/create/island_p1' : '/matchmake/create/island') ||
        !(length > 0 && length <= 2048)) {
      response.writeHead(400, { Connection: 'close' });
      response.end();
      return;
    }
    if (closedAlpha && (!permit() || stats.rooms >= 64)) {
      stats.throttled++;
      response.writeHead(429, { Connection: 'close', 'Retry-After': '2' }).end();
      return;
    }
    for (const route of routes) route.call(http, request, response);
  });

  clearTimeout(startupTimeout);
  async function shutdown() {
    if (stopping) return;
    stopping = true;
    const limit = setTimeout(() => process.exit(1), 4500);
    await game.gracefullyShutdown(false);
    clearTimeout(limit);
    unlock?.();
    process.exit(0);
  }
  process.on('SIGTERM', shutdown);
  process.on('SIGINT', shutdown);
  if (managed) {
    process.stdin.once('end', shutdown);
    process.stdin.once('error', shutdown);
    process.stdin.resume();
    if (process.stdin.readableEnded) return shutdown();
  }
  process.stdout.write(String(http.address().port) + '\n');
}

main().catch(() => {
  // Do not forward process errors, paths or the parent configuration.
  process.stderr.write('Wings to Light realtime startup failed. Check server configuration and port.\n');
  process.exit(1);
});
