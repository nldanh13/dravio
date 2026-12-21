// Immutable inputs of PvE battles and friendly duels, kept RETENTION_HOURS so a
// reported fight can be replayed exactly on a developer machine
// (tools/replay-battle.mjs). Operations data only: never sent to a client,
// never read by gameplay. A failed capture never fails the player's command.
//
// PvE: the C# worker writes battle-input.bin (Backend/IslandServer/BattleCapture.cs)
// with the island already settled to the battle time, the request and that
// time; the seed is the request id and the rules ship inside the server build.
// Duel: both squads and the match id, the only inputs of battle.mjs simulate().
import { createHash, randomUUID } from 'node:crypto';
import { ensureSchema } from './schema.mjs';

export const RETENTION_HOURS = 72;
export const MAX_CAPTURE_BYTES = 4 * 1024 * 1024;
// Keep in sync with BattleCapture.Captures in Backend/IslandServer.
export const CAPTURED_ENDPOINTS = new Set(['UI_pve_resolve', 'battle.resolve']);
export const DUEL_RULES = 'duel-v1';

export const digest = value => createHash('sha256').update(value).digest('hex');
export const duelDigest = rounds => digest(JSON.stringify(rounds));

export async function createBattleInputs({ pool, realmId, build = process.env.DRAVIO_BUILD || 'dev',
  hours = RETENTION_HOURS, onError = () => {} }) {
  await ensureSchema(pool, `CREATE TABLE IF NOT EXISTS dravio_battle_inputs (
      input_id uuid PRIMARY KEY, realm_id text NOT NULL, account_id uuid NOT NULL,
      kind text NOT NULL CHECK (kind IN ('pve','duel')), build text NOT NULL,
      capture bytea CHECK (octet_length(capture) <= ${MAX_CAPTURE_BYTES}),
      duel jsonb, result_sha256 text NOT NULL,
      created_at timestamptz NOT NULL DEFAULT now(),
      CHECK ((kind = 'pve') = (capture IS NOT NULL AND duel IS NULL)));
    CREATE INDEX IF NOT EXISTS dravio_battle_inputs_expiry ON dravio_battle_inputs (created_at);
    CREATE INDEX IF NOT EXISTS dravio_battle_inputs_player ON dravio_battle_inputs (realm_id,account_id,created_at)`);
  const stats = { recorded: 0, skipped: 0, failed: 0 };

  async function insert(accountId, kind, capture, duel, result) {
    const id = randomUUID();
    try {
      await pool.query(`INSERT INTO dravio_battle_inputs
          (input_id,realm_id,account_id,kind,build,capture,duel,result_sha256) VALUES ($1,$2,$3,$4,$5,$6,$7,$8)`,
        [id, realmId, accountId, kind, build, capture, duel, result]);
      stats.recorded++;
      return id;
    } catch (error) {
      stats.failed++;
      onError(error);
      return null;
    }
  }

  return {
    stats,
    // bytes: the worker's battle-input.bin. The digest covers the whole file.
    recordPve(accountId, bytes) {
      if (!bytes?.length || bytes.length > MAX_CAPTURE_BYTES) { stats.skipped++; return Promise.resolve(null); }
      return insert(accountId, 'pve', bytes, null, digest(bytes));
    },
    recordDuel(accountId, { match, left, right, rounds }) {
      return insert(accountId, 'duel', null, { rules: DUEL_RULES, match, left, right }, duelDigest(rounds));
    },
    // Bounded batches, so a backlog never holds a long lock.
    async prune() {
      let removed = 0;
      for (;;) {
        const { rowCount } = await pool.query(`DELETE FROM dravio_battle_inputs WHERE input_id IN (
            SELECT input_id FROM dravio_battle_inputs WHERE created_at < now() - make_interval(hours => $1)
            LIMIT 1000 FOR UPDATE SKIP LOCKED)`, [hours]);
        removed += rowCount;
        if (rowCount < 1000) return removed;
      }
    },
  };
}

export async function loadBattleInput(pool, inputId) {
  const { rows } = await pool.query(`SELECT input_id AS id, realm_id AS "realmId", account_id AS "accountId",
      kind, build, capture, duel, result_sha256 AS result, created_at AS "createdAt"
    FROM dravio_battle_inputs WHERE input_id=$1`, [inputId]);
  return rows[0] ?? null;
}
