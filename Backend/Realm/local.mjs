// Local development only. Run on the same machine as Docker, Node and the game client.
import { randomBytes } from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { closeSync, existsSync, mkdirSync, openSync, readFileSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { join, resolve } from 'node:path';

if (process.env.DRAVIO_DEPLOYMENT === 'alpha-p1') {
  process.stderr.write('Closed P1 Alpha must use Realtime.\n');
  process.exit(1);
}

const [command, name, path, ...args] = process.argv.slice(2);
const root = join(homedir(), '.dravio', 'realm-local');
const settings = join(root, 'database.json');
const cwd = import.meta.dirname;
const random = () => randomBytes(32).toString('hex');
const valid = s => typeof s === 'string' && /^[0-9a-f]{64}$/.test(s);
const read = file => JSON.parse(readFileSync(file, 'utf8'));
class UsageError extends Error {}
const fail = message => { throw new UsageError(message); };
const account = () => {
  if (!name || !/^[a-z0-9][a-z0-9_-]{0,30}$/.test(name)) fail('Invalid player alias.');
  return join(root, 'player-' + name + '.json');
};

function run(program, params, options = {}) {
  const result = spawnSync(program, params, { cwd, stdio: 'inherit', ...options });
  if (result.status !== 0) fail('Command failed. Check software, paths, ports and permissions.');
  return result.stdout;
}

function credentials() {
  if (!existsSync(settings) && command === 'up') {
    mkdirSync(root, { recursive: true, mode: 0o700 });
    writeFileSync(settings, JSON.stringify({ pg: random(), redis: random() }), { flag: 'wx', mode: 0o600 });
  }
  const auth = read(settings);
  if (!valid(auth.pg) || !valid(auth.redis)) fail('Invalid local database settings.');
  return auth;
}

function compose(params, stdio = 'inherit') {
  const { pg, redis } = credentials();
  const env = { ...process.env, DRAVIO_LOCAL_PG: pg, DRAVIO_LOCAL_REDIS: redis };
  return run('docker', ['compose', '-p', 'dravio-local', '-f', 'compose.yaml', ...params], { env, stdio });
}

function hostEnv() {
  const { pg, redis } = credentials();
  return {
    ...process.env, DRAVIO_REALM_ID: 'home', DRAVIO_REALM_PORT: '2567', DRAVIO_REALM_SOCIAL_PORT: '2568',
    DATABASE_URL: 'postgresql://dravio:' + pg + '@127.0.0.1:55432/dravio',
    REDIS_URL: 'redis://:' + redis + '@127.0.0.1:56379',
  };
}

function provision() {
  const target = account();
  const env = hostEnv();
  // Reserve the name before issuing an account. A second invocation cannot
  // overwrite the sole copy of a player's credential or consume another slot.
  const fd = openSync(target, 'wx', 0o600);
  let issued;
  try {
    issued = run(process.execPath, ['host.mjs', '--provision', ...(path ? [resolve(path)] : [])],
      { env, stdio: ['ignore', 'pipe', 'inherit'] });
    if (!valid(JSON.parse(issued).token)) fail('Missing token.');
    writeFileSync(fd, issued);
  } finally {
    closeSync(fd);
    if (!issued) rmSync(target);
  }
  console.log('Player ready:', name);
}

// Launch either an existing invited account or the explicit in-game prompt.
function playEnv(token) {
  const env = { ...process.env,
    DRAVIO_REALTIME_URL: 'http://127.0.0.1:2567/', DRAVIO_REALM_SOCIAL_URL: 'ws://127.0.0.1:2568/' };
  for (const key of ['DATABASE_URL', 'REDIS_URL', 'DRAVIO_LOCAL_PG', 'DRAVIO_LOCAL_REDIS',
    'DRAVIO_REALTIME_TOKEN', 'DRAVIO_EDITOR_MODE', 'DRAVIO_EDITOR_CONNECTION']) delete env[key];
  if (token) env.DRAVIO_REALTIME_TOKEN = token;
  return env;
}

function play() {
  const { token, realmId } = read(account());
  if (!valid(token) || realmId !== 'home' || !path) fail('Missing player or executable.');
  run(resolve(path), args, { cwd: process.cwd(), env: playEnv(token) });
}

function playPrompt() {
  if (!name) fail('Missing executable.');
  // No account file read, no secret in argv or environment. The operator
  // configures these loopback addresses; the player types the invite in the game client.
  run(resolve(name), path === undefined ? [] : [path, ...args],
    { cwd: process.cwd(), env: playEnv(null) });
}

function backup() {
  const file = join(root, 'realm-' + Date.now() + '.dump');
  const fd = openSync(file + '.partial', 'wx', 0o600);
  try {
    compose(['exec', '-T', 'postgres', 'pg_dump', '-Fc', '-U', 'dravio', '-d', 'dravio'],
      ['ignore', fd, 'inherit']);
  } finally { closeSync(fd); }
  renameSync(file + '.partial', file);
  console.log(file);
}

// Physical base backup for point-in-time recovery (dr.mjs drill). WAL is
// not embedded (-X none): replay comes from the continuous archive volume.
function basebackup() {
  const file = join(root, 'base-' + Date.now() + '.tar');
  const fd = openSync(file + '.partial', 'wx', 0o600);
  try {
    compose(['exec', '-T', 'postgres', 'pg_basebackup', '-U', 'dravio', '-D', '-', '-Ft', '-X', 'none',
      '-c', 'fast', '--no-sync'], ['ignore', fd, 'inherit']);
  } finally { closeSync(fd); }
  renameSync(file + '.partial', file);
  console.log(file);
}

// Copy the archived WAL segments out of the container volume.
function walCopy() {
  const target = resolve(name);
  if (existsSync(target)) fail('Choose a new, empty folder for the WAL copy.');
  compose(['cp', 'postgres:/wal-archive', target]);
  console.log(target);
}

// Restore a trusted dump into an independent, network-isolated disposable
// cluster. No admin connection, bind mount or volume from the live game.
function verify() {
  const file = openSync(resolve(name), 'r');
  const env = { ...process.env, POSTGRES_PASSWORD: random() };
  const id = run('docker', ['run', '--rm', '-d', '--network', 'none', '-e', 'POSTGRES_PASSWORD',
    '-e', 'POSTGRES_USER=dravio', 'postgres:17-alpine'], { env, stdio: ['ignore', 'pipe', 'inherit'] }).toString().trim();
  if (!/^[a-f0-9]{64}$/.test(id)) fail('Missing temporary container.');
  try {
    run('docker', ['exec', id, 'sh', '-ec',
      'for i in $(seq 1 60); do pg_isready -qh 127.0.0.1 -U dravio && exit 0; sleep 1; done; exit 1']);
    run('docker', ['exec', '-i', id, 'pg_restore', '-e', '-1', '-U', 'dravio', '-d', 'dravio'],
      { stdio: [file, 'inherit', 'inherit'] });
    run('docker', ['exec', id, 'psql', '-U', 'dravio', '-d', 'dravio', '-c',
      'SELECT realm_id, count(*) AS profiles, count(snapshot) AS islands FROM dravio_profiles GROUP BY realm_id']);
  } finally {
    closeSync(file);
    run('docker', ['stop', id]);
  }
}

async function main() {
  const limits = { up: 0, stop: 0, backup: 0, basebackup: 0, wal: 1, host: 0, standby: 0, health: 0, verify: 1, provision: 2 };
  if (process.argv.length - 3 > limits[command] || ((command === 'verify' || command === 'wal') && !name))
    fail('Read OPERATIONS.md for usage.');
  switch (command) {
    case 'up': return compose(['up', '-d', '--wait', '--wait-timeout', '90']);
    case 'stop': return compose(['stop']);
    case 'backup': return backup();
    case 'basebackup': return basebackup();
    case 'wal': return walCopy();
    case 'verify': return verify();
    case 'provision': return provision();
    case 'play': return play();
    case 'play-prompt': return playPrompt();
    case 'standby':
    case 'host': {
      const app = process.platform === 'win32' ? 'Dravio.IslandServer.exe' : 'Dravio.IslandServer';
      const binary = resolve(cwd, '../IslandServer/bin/Release/net8.0', app);
      if (!existsSync(binary)) fail('Build the island worker first.');
      Object.assign(process.env, hostEnv(), { DRAVIO_ISLAND_SERVER: binary });
      process.argv = [process.execPath, join(cwd, 'host.mjs')];
      if (command === 'standby') process.argv.push('--standby');
      return import('./host.mjs');
    }
    case 'health': {
      const result = await fetch('http://127.0.0.1:2568/healthz', { signal: AbortSignal.timeout(4000) });
      if (!result.ok) fail('Realm unavailable.');
      const { ready, workers, limit, social, uptimeSeconds, paused } = await result.json();
      if (ready !== true) fail('Realm unavailable.');
      console.log({ ready, workers, limit, social, uptimeSeconds, paused });
      return;
    }
    default: fail('Read OPERATIONS.md for usage.');
  }
}

main().catch(error => {
  // Never print raw driver errors, provision output or a URL with credentials.
  if (error instanceof UsageError) console.error(error.message);
  else if (error.code === 'EEXIST') console.error('Player alias already exists.');
  else if (error.code === 'ENOENT') console.error('Missing local settings, account or executable. See OPERATIONS.md.');
  else console.error('Local realm command failed. Check OPERATIONS.md and local dependencies.');
  process.exitCode = 1;
});
