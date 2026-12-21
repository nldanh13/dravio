// Provisioning is a local operator command, never a route on the public host.
// Tokens are uniformly random 256-bit credentials. Only their digest is stored.
import { createHash, randomBytes, randomUUID } from 'node:crypto';
import { open } from 'node:fs/promises';
import { setTimeout as delay } from 'node:timers/promises';
import { applySchema, schemaTransaction } from './schema.mjs';

const HEADER = 40, MAX_SAVE = HEADER + 32 * 1024 * 1024;
const digest = bytes => createHash('sha256').update(bytes).digest();

export function validateSave(bytes) {
  if (!Buffer.isBuffer(bytes) || bytes.length <= HEADER || bytes.length > MAX_SAVE ||
      bytes.readUInt32LE() !== 0x31495344 || bytes.readUInt32LE(4) !== bytes.length - HEADER ||
      !digest(bytes.subarray(HEADER)).equals(bytes.subarray(8, HEADER))) {
    throw Error('Invalid island archive');
  }
  return bytes;
}

export async function trustedImport(path) {
  const file = await open(path, 'r');
  try {
    const info = await file.stat();
    if (!info.isFile() || info.size > MAX_SAVE) throw Error('Invalid island archive');
    return validateSave(await file.readFile());
  } finally { await file.close(); }
}

async function transaction(pool, operation) {
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    const result = await operation(db);
    await db.query('COMMIT');
    return result;
  } catch (error) {
    await db.query('ROLLBACK').catch(() => {});
    throw error;
  } finally { db.release(); }
}

export async function ensureAccounts(pool, realmId, capacity) {
  // Two newly provisioned realms may use the same initially empty database.
  await schemaTransaction(pool, async db => {
    await applySchema(db, `
      CREATE TABLE IF NOT EXISTS dravio_realms (
        realm_id text PRIMARY KEY,
        capacity integer NOT NULL CHECK (capacity BETWEEN 5000 AND 10000),
        fence uuid
      );
      CREATE TABLE IF NOT EXISTS dravio_profiles (
        realm_id text NOT NULL REFERENCES dravio_realms(realm_id),
        account_id uuid NOT NULL,
        token_digest bytea NOT NULL UNIQUE CHECK (octet_length(token_digest) = 32),
        snapshot bytea CHECK (octet_length(snapshot) BETWEEN 41 AND 33554472),
        version bigint NOT NULL DEFAULT 0,
        updated_at timestamptz NOT NULL DEFAULT now(),
        PRIMARY KEY (realm_id, account_id)
      )`);
    await db.query('INSERT INTO dravio_realms (realm_id,capacity) VALUES ($1,$2) ON CONFLICT DO NOTHING',
      [realmId, capacity]);
  }, { advisory: [93421, 1] });
}

// redeem(db, accountId) runs in the same transaction, e.g. a friend invite.
// If it throws, no account is created and the token is never disclosed.
export async function provision(pool, realmId, snapshot = null, redeem = null) {
  if (snapshot !== null) validateSave(snapshot);
  let extra = null;
  const token = randomBytes(32).toString('hex'), accountId = randomUUID();
  await transaction(pool, async db => {
    const realm = await db.query('SELECT capacity FROM dravio_realms WHERE realm_id=$1 FOR UPDATE', [realmId]);
    const count = await db.query('SELECT count(*) FROM dravio_profiles WHERE realm_id=$1', [realmId]);
    if (Number(count.rows[0].count) >= realm.rows[0].capacity) throw Error('Realm full');
    await db.query(`INSERT INTO dravio_profiles (realm_id,account_id,token_digest,snapshot)
      VALUES ($1,$2,$3,$4)`, [realmId, accountId, digest(token), snapshot]);
    if (redeem) extra = await redeem(db, accountId);
  });
  return { realmId, accountId, token, ...extra };
}

export function authenticateIn(pool, realmId) {
  return async token => {
    if (typeof token !== 'string' || !/^[a-f0-9]{64}$/.test(token)) return null;
    const { rows } = await pool.query(
      'SELECT account_id FROM dravio_profiles WHERE realm_id=$1 AND token_digest=$2',
      [realmId, digest(token)]);
    return rows[0]?.account_id ?? null;
  };
}

// Local recovery for an operator-verified test account. Acquiring the
// same exclusive realm lease prevents rotating a live player's credentials.
export async function rotateCredential(pool, realmId, accountId) {
  if (typeof accountId !== 'string' || !/^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/.test(accountId))
    throw Error('Invalid account');
  const lease = await leaseRealm(pool, realmId, () => {});
  try {
    const token = randomBytes(32).toString('hex');
    const changed = await pool.query(`UPDATE dravio_profiles p SET token_digest=$4
      FROM dravio_realms r WHERE p.realm_id=r.realm_id AND r.realm_id=$1
      AND r.fence=$2 AND p.account_id=$3 RETURNING p.account_id`, [realmId,lease.fence,accountId,digest(token)]);
    if (changed.rowCount !== 1) throw Error('Account unavailable');
    return {realmId,accountId,token};
  } finally { await lease.release(); }
}

// One host owns a realm. A dedicated connection owns a session advisory lock.
// Its replacement changes the fence before opening any rooms. A stale process
// retaining another pooled connection can no longer write a snapshot.
export async function leaseRealm(pool, realmId, lost, onWaiting = null) {
  const db = await pool.connect();
  const fence = randomUUID();
  let releasing = false, released;
  const onLost = error => { if (!releasing) lost(error); };
  db.on('error', onLost);
  try {
    // A standby never expires or revokes someone else's lease. PostgreSQL
    // releases the lock when the prior owner's dedicated connection closes.
    let notified = false;
    for (;;) {
      const result = await db.query('SELECT pg_try_advisory_lock(93422, hashtext($1)) AS ok', [realmId]);
      if (result.rows[0].ok) break;
      if (!onWaiting) throw Error('Realm occupied');
      if (!notified) onWaiting();
      notified = true;
      await delay(1000);
    }
    const lease = await db.query('UPDATE dravio_realms SET fence=$2 WHERE realm_id=$1', [realmId, fence]);
    if (!lease.rowCount) throw Error('Realm missing');
  } catch (error) {
    db.release(true);
    throw error;
  }
  const timer = setInterval(() => db.query('SELECT 1').catch(onLost), 10000);
  return { fence, release() {
    if (released) return released;
    releasing = true;
    clearInterval(timer);
    // The host has drained its rooms before this call. Await PostgreSQL's
    // explicit acknowledgment: closing a pool connection alone is asynchronous,
    // so an immediate successor could otherwise see a still-occupied realm.
    released = (async () => {
      try { await db.query('SELECT pg_advisory_unlock(93422, hashtext($1))', [realmId]); }
      finally { db.release(true); }
    })();
    return released;
  } };
}

export async function openProfile(pool, realmId, fence, accountId) {
  const keys = [realmId, fence, accountId];
  const result = await pool.query(`
    SELECT snapshot, version FROM dravio_profiles JOIN dravio_realms USING (realm_id)
    WHERE realm_id=$1 AND fence=$2 AND account_id=$3`, keys);
  if (!result.rowCount) throw Error('Account unavailable');
  let { snapshot, version } = result.rows[0];
  if (snapshot !== null) validateSave(snapshot);
  return {
    get snapshot() { return snapshot; },
    async commit(bytes) {
      validateSave(bytes);
      if (snapshot?.equals(bytes)) return;
      // Hold the fence row stable for the duration of this autocommit, including
      // any overlap between a network failure and the next host taking ownership.
      const updated = await pool.query(`
        WITH owner AS (SELECT realm_id FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE)
        UPDATE dravio_profiles p SET snapshot=$5, version=version+1, updated_at=now()
        FROM owner WHERE p.realm_id=owner.realm_id AND p.account_id=$3 AND p.version=$4
        RETURNING version`, [...keys, version, bytes]);
      if (!updated.rowCount) throw Error('Stale profile');
      version = updated.rows[0].version;
      snapshot = bytes;
    },
  };
}
