// Replays one captured battle exactly (battle-inputs.mjs). Operations tool:
// reads the realm database directly and never talks to a running realm.
//
//   DATABASE_URL=... WINGS_ISLAND_SERVER=/abs/WingsToLight.IslandServer \
//     node replay-battle.mjs <input_id>                 replay and compare
//   DATABASE_URL=... node replay-battle.mjs <input_id> --export /abs/in.bin
//     then debug: WingsToLight.IslandServer --replay-battle /abs/in.bin
//
// Exit 0 = same result, 3 = different result (engine, data or build changed),
// 1 = not found or unusable. A PvE input replays only on the build that wrote
// it (column build); the rules are compiled into that server.
import { spawn } from 'node:child_process';
import { mkdtemp, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { isAbsolute, join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { simulate } from './battle.mjs';
import { DUEL_RULES, digest, duelDigest, loadBattleInput } from './battle-inputs.mjs';

function run(executable, file) {
  return new Promise((resolve, reject) => {
    const child = spawn(executable, ['--replay-battle', file], { stdio: ['ignore', 'pipe', 'inherit'], shell: false });
    let out = '';
    child.stdout.on('data', chunk => { out += chunk; });
    child.on('error', reject);
    child.on('close', code => resolve({ code, out: out.trim() }));
  });
}

export async function replayInput(row, { executable } = {}) {
  if (row.kind === 'duel') {
    const { rules, match, left, right } = row.duel;
    if (rules !== DUEL_RULES) return { same: false, detail: 'rules ' + rules };
    const { rounds, leftWins } = simulate(match, left, right);
    return { same: duelDigest(rounds) === row.result, detail: `leftWins=${leftWins} rounds=${rounds.length}` };
  }
  if (digest(row.capture) !== row.result) return { same: false, detail: 'capture damaged' };
  if (!executable || !isAbsolute(executable)) throw Error('WINGS_ISLAND_SERVER must be an absolute path');
  const directory = await mkdtemp(join(tmpdir(), 'wings-replay-'));
  try {
    const file = join(directory, 'battle-input.bin');
    await writeFile(file, row.capture, { mode: 0o600 });
    const { code, out } = await run(executable, file);
    if (code !== 0 && code !== 3) throw Error('Island server replay failed');
    return { same: code === 0, detail: out };
  } finally { await rm(directory, { recursive: true, force: true }); }
}

async function main([id, flag, target]) {
  if (!/^[0-9a-f-]{36}$/i.test(id ?? '')) {
    process.stderr.write('Usage: node replay-battle.mjs <input_id> [--export /abs/file]\n');
    return 1;
  }
  const { default: pg } = await import('pg');
  const pool = new pg.Pool({ connectionString: process.env.DATABASE_URL, max: 1 });
  try {
    const row = await loadBattleInput(pool, id);
    if (!row) { process.stderr.write('No battle input (expired after retention or never captured).\n'); return 1; }
    process.stdout.write(`${row.kind} realm=${row.realmId} build=${row.build} at=${row.createdAt.toISOString()}\n`);
    if (flag === '--export') {
      if (row.kind !== 'pve' || !isAbsolute(target ?? '')) return 1;
      await writeFile(target, row.capture, { mode: 0o600, flag: 'wx' });
      return 0;
    }
    const { same, detail } = await replayInput(row, { executable: process.env.WINGS_ISLAND_SERVER });
    process.stdout.write(`${same ? 'MATCH' : 'MISMATCH'} ${detail}\n`);
    return same ? 0 : 3;
  } finally { await pool.end(); }
}

if (import.meta.url === pathToFileURL(process.argv[1]).href)
  main(process.argv.slice(2)).then(code => process.exit(code), () => {
    process.stderr.write('Battle replay failed. Check DATABASE_URL and WINGS_ISLAND_SERVER.\n');
    process.exit(1);
  });
