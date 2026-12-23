// The room transports the existing island protocol. Only the C# worker owns
// the save, clock, command sequence, validation and mutation receipts.
import { spawn } from 'node:child_process';
import { timingSafeEqual } from 'node:crypto';
import { createServer } from 'node:http';
import { isAbsolute } from 'node:path';

// Colyseus debug namespaces can print packet contents and write to stdout.
// This host is always private and only its port belongs on that stream.
delete process.env.DEBUG;
delete process.env.COLYSEUS_CLOUD;
const { Room, Server, ServerError, matchMaker } = await import('@colyseus/core');
const { WebSocketTransport } = await import('@colyseus/ws-transport');

const REQUEST = 1, REPLY = 2, PUSH = 3;
const REQUEST_LIMIT = 24 * 1024;
const REPLY_LIMIT = 34 * 1024 * 1024;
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

function islandRoom({ token, executable, directory, p1Only }) {
  // A private, one-seat room alone does not prevent a second create(). Keep
  // the host lease until the previous worker has released the island lock.
  let owner;
  return class Island extends Room {
    static onAuth(_bearer, options) {
      if (!validToken(options?.token) || Object.keys(options).length !== (p1Only ? 2 : 1) ||
          (p1Only && options.p1_alpha !== 1) ||
          !timingSafeEqual(Buffer.from(token), Buffer.from(options.token))) return false;
      if (owner) throw new ServerError(409, 'Island in use');
      delete options.p1_alpha;
      delete options.token; // Keep it out of the stored reservation and join options.
      return { granted: true };
    }

    async onCreate() {
      if (owner) throw new ServerError(409, 'Island in use');
      owner = this;
      this.maxClients = 1;
      this.maxMessagesPerSecond = 60;
      this.patchRate = null;
      this.seatReservationTimeout = 10;
      await this.setPrivate(true);
      this.onMessageBytes(REQUEST, (client, bytes) => {
        if (this.closing) return;
        if (this.pending || !(bytes instanceof Uint8Array) || bytes.length === 0 ||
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
      if (client.auth?.granted !== true || owner !== this) throw new ServerError(403, 'Denied');
      const worker = this.worker = spawn(executable, [p1Only ? '--room-p1' : '--room', directory], {
        env: p1Only ? p1Environment() : process.env,
        stdio: ['pipe', 'pipe', 'ignore'], windowsHide: true, shell: false,
      });
      worker.on('error', () => this.fail(client));
      worker.stdin.on('error', () => this.fail(client));
      this.exited = new Promise(resolve => worker.once('close', resolve));
      this.arm(client, 15000);
      readWorker(worker.stdout, (tag, bytes) => {
        if (this.closing) return;
        if ((tag === REPLY ? !this.pending : tag !== PUSH || !this.ready) ||
            client.ref.bufferedAmount > REPLY_LIMIT) return this.fail(client);
        if (tag === REPLY) {
          this.pending = false;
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

    fail(client) {
      if (this.closing) return;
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
    }
  };
}

function p1Environment() {
  const env = { ...process.env };
  for (const key of ['DRAVIO_EXPEDITIONS', 'DRAVIO_SURVIVAL', 'DRAVIO_BATTLE_CAPTURE',
    'DRAVIO_REALTIME_TOKEN']) delete env[key];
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
  const startupTimeout = setTimeout(() => process.exit(1), 15000);
  const config = managed ? await managedConfig() : {
    executable: process.env.DRAVIO_ISLAND_SERVER,
    directory: process.env.DRAVIO_ISLAND_DIR,
    token: process.env.DRAVIO_REALTIME_TOKEN,
    p1Only: process.env.DRAVIO_REALTIME_P1 === '1',
  };
  delete process.env.DRAVIO_REALTIME_TOKEN;
  if (!isAbsolute(config.directory) || !isAbsolute(config.executable) || !validToken(config.token)) {
    throw Error('Invalid server configuration');
  }
  if (config.p1Only !== undefined && typeof config.p1Only !== 'boolean') throw Error('Invalid P1 profile');
  // A staging instance uses one private profile and one loopback port. Never
  // point two processes at independent copies of the same player's save.
  const port = managed ? 0 : Number(process.env.DRAVIO_REALTIME_PORT ?? 2567);
  if (!managed && (!Number.isInteger(port) || port < 1024 || port > 65535)) throw Error('Invalid port');
  const http = createServer({ headersTimeout: 5000, requestTimeout: 10000 });
  http.maxConnections = 16;
  const transport = new WebSocketTransport({ server: http, maxPayload: REQUEST_LIMIT + 2 });
  const game = new Server({
    transport, greet: false, gracefullyShutdown: false,
    logger: {
      debug() {}, info() {}, trace() {}, warn() {},
      error() { process.stderr.write('Dravio realtime connection error.\n'); },
    },
  });
  matchMaker.controller.exposedMethods = ['create'];
  game.define(config.p1Only ? 'island_p1' : 'island', islandRoom(config));
  await game.listen(port, '127.0.0.1');

  // Keep the HTTP body bounded before Colyseus reads JSON. The official
  // SDK and the desktop client both send a tiny, fixed-length token POST.
  const routes = http.listeners('request');
  http.removeAllListeners('request');
  http.on('request', (request, response) => {
    const length = Number(request.headers['content-length']);
    if (request.method !== 'POST' || request.url !== (config.p1Only ? '/matchmake/create/island_p1' : '/matchmake/create/island') ||
        !(length > 0 && length <= 2048)) {
      response.writeHead(400, { Connection: 'close' });
      response.end();
      return;
    }
    for (const route of routes) route.call(http, request, response);
  });

  clearTimeout(startupTimeout);
  let stopping = false;
  async function shutdown() {
    if (stopping) return;
    stopping = true;
    const limit = setTimeout(() => process.exit(1), 4500);
    await game.gracefullyShutdown(false);
    clearTimeout(limit);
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
  process.stderr.write('Dravio realtime startup failed. Check server configuration and port.\n');
  process.exit(1);
});
