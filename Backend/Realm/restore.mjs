// Selective restore by account (player_id) instead of rolling back the realm.
//
// Recover the damaged window into a STAGING database first (for example with
// the PITR drill from a base backup + WAL to a time before the incident). This
// tool then copies only the island snapshots of the listed accounts from
// staging into the live database. Every other account, table and row,
// including anything a future purchase ledger records, is untouched.
//
//   DATABASE_URL=<live> DRAVIO_RESTORE_SOURCE_URL=<staging> DRAVIO_REALM_ID=s1 \
//     node restore.mjs plan  accounts.txt
//     node restore.mjs apply accounts.txt <reason_code>
//     node restore.mjs undo  <restore_id>
//     node restore.mjs mail  <restore_id> <restored_to ISO time> [--send]
//
// Safe while the realm is online. The overwrite bumps each profile's version
// in one transaction, so a live session holding the damaged state can no
// longer commit it (accounts.mjs compare-and-set fails with "Stale profile");
// its client reconnects and opens the restored island. Credentials
// (token_digest) are never copied from staging. The previous live snapshot is
// kept in dravio_restore_items so a job can be undone.
import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { validateSave } from './accounts.mjs';
import { ensureMail, sendCampaign } from './mail.mjs';
import { ensureSchema } from './schema.mjs';

export const MAX_ACCOUNTS = 5000;
const uuid = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/;

export function parseAccounts(text) {
  const ids = text.split(/\r?\n/).map(l => l.replace(/#.*/, '').trim().toLowerCase()).filter(Boolean);
  if (!ids.length || ids.some(id => !uuid.test(id))) throw Error('Account list must hold one account UUID per line');
  const unique = [...new Set(ids)].sort();
  if (unique.length > MAX_ACCOUNTS) throw Error('Too many accounts for one restore job');
  return unique;
}

export async function ensureRestore(pool) {
  await ensureSchema(pool, `
    CREATE TABLE IF NOT EXISTS dravio_restore_jobs (
      realm_id text NOT NULL REFERENCES dravio_realms, restore_id uuid NOT NULL DEFAULT gen_random_uuid(),
      reason text NOT NULL CHECK (reason ~ '^[a-z0-9_-]{1,40}$'),
      accounts integer NOT NULL, created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
      PRIMARY KEY (realm_id, restore_id)
    );
    CREATE TABLE IF NOT EXISTS dravio_restore_items (
      realm_id text NOT NULL, restore_id uuid NOT NULL, account_id uuid NOT NULL,
      previous_snapshot bytea, previous_version bigint NOT NULL,
      restored_version bigint NOT NULL, staging_updated_at timestamptz NOT NULL,
      undone_at timestamptz,
      PRIMARY KEY (realm_id, restore_id, account_id),
      FOREIGN KEY (realm_id, restore_id) REFERENCES dravio_restore_jobs,
      FOREIGN KEY (realm_id, account_id) REFERENCES dravio_profiles
    );
    CREATE INDEX IF NOT EXISTS dravio_restore_items_account ON dravio_restore_items (realm_id, account_id)`,
    { advisory: [93421, 11] });
}

async function stagingRows(source, realmId, accounts) {
  const { rows } = await source.query(`SELECT account_id, snapshot, updated_at FROM dravio_profiles
    WHERE realm_id=$1 AND account_id = ANY($2::uuid[])`, [realmId, accounts]);
  const found = new Map();
  for (const r of rows) {
    if (r.snapshot !== null) validateSave(r.snapshot);
    found.set(r.account_id, r);
  }
  return found;
}

// Read-only report. `restore` holds accounts whose staging snapshot differs.
export async function planRestore({ live, source, realmId, accounts }) {
  const staged = await stagingRows(source, realmId, accounts);
  const { rows } = await live.query(`SELECT account_id, snapshot, version FROM dravio_profiles
    WHERE realm_id=$1 AND account_id = ANY($2::uuid[])`, [realmId, accounts]);
  const current = new Map(rows.map(r => [r.account_id, r]));
  const plan = { restore: [], unchanged: [], missingInStaging: [], missingLive: [], emptyInStaging: [] };
  for (const id of accounts) {
    const s = staged.get(id), l = current.get(id);
    if (!l) plan.missingLive.push(id);
    else if (!s) plan.missingInStaging.push(id);        // created after the backup point
    else if (s.snapshot === null) plan.emptyInStaging.push(id); // never played at that point
    else if (l.snapshot?.equals(s.snapshot)) plan.unchanged.push(id);
    else plan.restore.push(id);
  }
  return plan;
}

export async function applyRestore({ live, source, realmId, accounts, reason }) {
  if (typeof reason !== 'string' || !/^[a-z0-9_-]{1,40}$/.test(reason)) throw Error('Reason must be a short code');
  await ensureRestore(live);
  const plan = await planRestore({ live, source, realmId, accounts });
  if (!plan.restore.length) return { restoreId: null, ...plan };
  const staged = await stagingRows(source, realmId, plan.restore);
  const db = await live.connect();
  try {
    await db.query('BEGIN');
    const job = await db.query(`INSERT INTO dravio_restore_jobs (realm_id, reason, accounts)
      VALUES ($1,$2,$3) RETURNING restore_id`, [realmId, reason, plan.restore.length]);
    const restoreId = job.rows[0].restore_id;
    // Lock in a stable order so two operators cannot interleave.
    const locked = await db.query(`SELECT account_id, snapshot, version FROM dravio_profiles
      WHERE realm_id=$1 AND account_id = ANY($2::uuid[]) ORDER BY account_id FOR UPDATE`, [realmId, plan.restore]);
    for (const row of locked.rows) {
      const s = staged.get(row.account_id);
      const updated = await db.query(`UPDATE dravio_profiles SET snapshot=$3, version=version+1, updated_at=now()
        WHERE realm_id=$1 AND account_id=$2 RETURNING version`, [realmId, row.account_id, s.snapshot]);
      await db.query(`INSERT INTO dravio_restore_items (realm_id, restore_id, account_id, previous_snapshot,
        previous_version, restored_version, staging_updated_at) VALUES ($1,$2,$3,$4,$5,$6,$7)`,
        [realmId, restoreId, row.account_id, row.snapshot, row.version, updated.rows[0].version, s.updated_at]);
    }
    await db.query('COMMIT');
    return { restoreId, ...plan };
  } catch (error) {
    await db.query('ROLLBACK').catch(() => {});
    throw error;
  } finally { db.release(); }
}

// Put back the pre-restore snapshot for accounts that have not played since.
// An account that has saved again is reported, never overwritten.
export async function undoRestore({ live, realmId, restoreId }) {
  if (!uuid.test(restoreId)) throw Error('Invalid restore id');
  const db = await live.connect();
  try {
    await db.query('BEGIN');
    const { rows } = await db.query(`SELECT i.account_id, i.previous_snapshot, i.restored_version, p.version
      FROM dravio_restore_items i JOIN dravio_profiles p USING (realm_id, account_id)
      WHERE i.realm_id=$1 AND i.restore_id=$2 AND i.undone_at IS NULL ORDER BY i.account_id FOR UPDATE OF p, i`,
      [realmId, restoreId]);
    const undone = [], playedSince = [];
    for (const r of rows) {
      if (String(r.version) !== String(r.restored_version)) { playedSince.push(r.account_id); continue; }
      await db.query(`UPDATE dravio_profiles SET snapshot=$3, version=version+1, updated_at=now()
        WHERE realm_id=$1 AND account_id=$2`, [realmId, r.account_id, r.previous_snapshot]);
      await db.query(`UPDATE dravio_restore_items SET undone_at=clock_timestamp()
        WHERE realm_id=$1 AND restore_id=$2 AND account_id=$3`, [realmId, restoreId, r.account_id]);
      undone.push(r.account_id);
    }
    await db.query('COMMIT');
    return { restoreId, undone, playedSince };
  } catch (error) {
    await db.query('ROLLBACK').catch(() => {});
    throw error;
  } finally { db.release(); }
}

async function main() {
  const [op, arg, extra, flag] = process.argv.slice(2);
  const env = process.env, realmId = env.DRAVIO_REALM_ID ?? 'home';
  if (!/^[a-z0-9][a-z0-9_-]{0,47}$/.test(realmId) || !env.DATABASE_URL) throw Error('Set DRAVIO_REALM_ID and DATABASE_URL');
  const { default: pg } = await import('pg');
  const live = new pg.Pool({ connectionString: env.DATABASE_URL, max: 2, statement_timeout: 60000, application_name: 'dravio-restore' });
  let source = null;
  const needsSource = op === 'plan' || op === 'apply';
  try {
    if (needsSource) {
      if (!env.DRAVIO_RESTORE_SOURCE_URL || env.DRAVIO_RESTORE_SOURCE_URL === env.DATABASE_URL)
        throw Error('DRAVIO_RESTORE_SOURCE_URL must name a separate staging database');
      // Staging is only ever read.
      source = new pg.Pool({ connectionString: env.DRAVIO_RESTORE_SOURCE_URL, max: 1,
        options: '-c default_transaction_read_only=on', application_name: 'dravio-restore-source' });
    }
    let result;
    if (op === 'plan' && arg && !extra) {
      const accounts = parseAccounts(await readFile(arg, 'utf8'));
      result = { dryRun: true, ...(await planRestore({ live, source, realmId, accounts })) };
    } else if (op === 'apply' && arg && extra && !flag) {
      const accounts = parseAccounts(await readFile(arg, 'utf8'));
      result = await applyRestore({ live, source, realmId, accounts, reason: extra });
    } else if (op === 'undo' && arg && !extra) {
      result = await undoRestore({ live, realmId, restoreId: arg });
    } else if (op === 'mail' && arg && extra && (!flag || flag === '--send')) {
      await ensureRestore(live);
      await ensureMail(live);
      result = await sendCampaign(live, realmId, { template: 'restore_notice', params: { restored_to: extra },
        segment: { restore_id: arg }, campaignId: arg, dryRun: flag !== '--send' });
    } else throw Error('Read OPERATIONS.md (Khôi phục chọn lọc) for usage');
    // Counts and ids only: no snapshot bytes or credentials.
    const summary = Object.fromEntries(Object.entries(result).map(([k, v]) => [k, Array.isArray(v) ? { count: v.length, ids: v } : v]));
    process.stdout.write(JSON.stringify(summary, null, 2) + '\n');
  } finally {
    await live.end();
    await source?.end();
  }
}
if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href)
  main().catch(error => { process.stderr.write('Restore failed: ' + error.message + '\n'); process.exit(1); });
