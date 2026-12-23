// Friend invites for an opt-in closed realm (DRAVIO_REALM_INVITES=1).
// A code routes a new install to this realm and records who invited whom.
// It is not a credential: accounts are still issued only by the operator's
// --provision command, and redeeming grants no items, currency or rewards.
// Docs/GDD-2.0/04-Business-LiveOps/STOREFRONT-CPP-CSL.md §3.
import { randomBytes } from 'node:crypto';
import { reject } from './battle.mjs';

export const INVITE_TTL_DAYS = 7, ACTIVE_LIMIT = 5, DAILY_LIMIT = 10, MIN_HQ = 3;
const requestId = /^[a-f0-9]{32}$/;
const alphabet = 'abcdefghijklmnopqrstuvwxyz234567';
export const codePattern = /^([a-z0-9][a-z0-9_-]{0,47})\.([a-z2-7]{26})$/;

// 26 base32 characters carry 130 random bits.
export function newCode(realmId) {
  const bytes = randomBytes(17);
  let bits = 0, value = 0, out = '';
  for (const b of bytes) {
    value = (value << 8) | b; bits += 8;
    while (bits >= 5 && out.length < 26) { out += alphabet[(value >>> (bits - 5)) & 31]; bits -= 5; }
    value &= (1 << bits) - 1;
  }
  return realmId + '.' + out;
}

export function parseCode(raw) {
  if (typeof raw !== 'string') return null;
  const code = raw.trim().toLowerCase();
  const m = codePattern.exec(code);
  return m ? { code, realmId: m[1] } : null;
}

async function transaction(pool, fn) {
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    const result = await fn(db);
    await db.query('COMMIT');
    return result;
  } catch (error) {
    await db.query('ROLLBACK').catch(() => {});
    throw error;
  } finally { db.release(); }
}

export async function ensureInvites(db) {
  await db.query('SELECT pg_advisory_xact_lock(93421,4)');
  await db.query(`CREATE TABLE IF NOT EXISTS dravio_invites (
      code text PRIMARY KEY CHECK (code ~ '^[a-z0-9][a-z0-9_-]{0,47}\\.[a-z2-7]{26}$'),
      realm_id text NOT NULL, inviter uuid NOT NULL,
      request_id text NOT NULL CHECK (request_id ~ '^[a-f0-9]{32}$'),
      created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
      expires_at timestamptz NOT NULL,
      redeemed_by uuid, redeemed_at timestamptz,
      UNIQUE (realm_id, inviter, request_id),
      FOREIGN KEY (realm_id, inviter) REFERENCES dravio_profiles,
      CHECK ((redeemed_by IS NULL) = (redeemed_at IS NULL))
    );
    CREATE INDEX IF NOT EXISTS dravio_invites_inviter ON dravio_invites(realm_id, inviter, created_at DESC);
    CREATE TABLE IF NOT EXISTS dravio_referrals (
      realm_id text NOT NULL, invitee uuid NOT NULL, inviter uuid NOT NULL,
      code text NOT NULL UNIQUE REFERENCES dravio_invites(code),
      -- Placement hint for when a shared island map exists (D15, P2 gate). Today it is only recorded.
      neighbor_of uuid NOT NULL,
      created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
      PRIMARY KEY (realm_id, invitee), CHECK (invitee <> inviter),
      FOREIGN KEY (realm_id, invitee) REFERENCES dravio_profiles,
      FOREIGN KEY (realm_id, inviter) REFERENCES dravio_profiles
    );
    CREATE INDEX IF NOT EXISTS dravio_referrals_inviter ON dravio_referrals(realm_id, inviter)`);
}

// Runs inside provision()'s transaction, after the new profile row exists.
// Any refusal rolls the whole account creation back.
export function redeemer(realmId, raw) {
  const parsed = parseCode(raw);
  if (!parsed) throw Error('Invalid invite');
  if (parsed.realmId !== realmId) throw Error('Invite belongs to realm ' + parsed.realmId);
  return async (db, invitee) => {
    await ensureInvites(db);
    const row = await db.query(`SELECT inviter, redeemed_by, expires_at < now() AS expired
      FROM dravio_invites WHERE code=$1 AND realm_id=$2 FOR UPDATE`, [parsed.code, realmId]);
    if (!row.rowCount) throw Error('Unknown invite');
    const { inviter, redeemed_by: used, expired } = row.rows[0];
    if (used) throw Error('Invite already used');
    if (expired) throw Error('Invite expired');
    await db.query('UPDATE dravio_invites SET redeemed_by=$2, redeemed_at=clock_timestamp() WHERE code=$1',
      [parsed.code, invitee]);
    await db.query(`INSERT INTO dravio_referrals(realm_id,invitee,inviter,code,neighbor_of)
      VALUES($1,$2,$3,$4,$3)`, [realmId, invitee, inviter, parsed.code]);
    return { inviter };
  };
}

export async function createInvites({ pool, realmId, fence }) {
  await transaction(pool, ensureInvites);
  async function prune() {
    // Unredeemed codes are useless after expiry; keep 30 days for support lookups.
    await pool.query(`DELETE FROM dravio_invites WHERE ctid IN (
      SELECT ctid FROM dravio_invites WHERE realm_id=$1 AND redeemed_by IS NULL
      AND expires_at < now() - interval '30 days' LIMIT 1000)`, [realmId]);
  }
  await prune();

  async function issue(account, data, hq) {
    if (!data || Object.keys(data).some(k => !['op', 'id'].includes(k)) ||
        typeof data.id !== 'string' || !requestId.test(data.id)) reject('Yêu cầu mời không hợp lệ.');
    return transaction(pool, async db => {
      const owner = await db.query('SELECT 1 FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE', [realmId, fence]);
      if (!owner.rowCount) reject('Phiên máy chủ đã hết hạn.');
      const me = await db.query('SELECT 1 FROM dravio_profiles WHERE realm_id=$1 AND account_id=$2 FOR UPDATE', [realmId, account]);
      if (!me.rowCount) reject('Tài khoản không hợp lệ.');
      const previous = await db.query(`SELECT code, floor(extract(epoch FROM expires_at))::bigint::float8 AS "expiresAt"
        FROM dravio_invites WHERE realm_id=$1 AND inviter=$2 AND request_id=$3`, [realmId, account, data.id]);
      if (previous.rowCount) return previous.rows[0];
      if (!Number.isInteger(hq) || hq < MIN_HQ) reject('Cần Nhà chính cấp ' + MIN_HQ + ' để mời bạn.');
      const { rows: [n] } = await db.query(`SELECT
          count(*) FILTER (WHERE redeemed_by IS NULL AND expires_at > now())::int AS active,
          count(*) FILTER (WHERE created_at > now() - interval '24 hours')::int AS today
        FROM dravio_invites WHERE realm_id=$1 AND inviter=$2`, [realmId, account]);
      if (n.active >= ACTIVE_LIMIT) reject('Bạn đang có ' + ACTIVE_LIMIT + ' lời mời chưa dùng.');
      if (n.today >= DAILY_LIMIT) reject('Đã đạt giới hạn lời mời hôm nay.');
      const code = newCode(realmId);
      const { rows: [row] } = await db.query(`INSERT INTO dravio_invites(code,realm_id,inviter,request_id,expires_at)
        VALUES($1,$2,$3,$4,clock_timestamp() + interval '${INVITE_TTL_DAYS} days')
        RETURNING code, floor(extract(epoch FROM expires_at))::bigint::float8 AS "expiresAt"`,
        [code, realmId, account, data.id]);
      return row;
    });
  }

  // Own active codes and how many friends joined. Never exposes invitees' ids.
  async function view(account) {
    const { rows } = await pool.query(`SELECT i.code, floor(extract(epoch FROM i.expires_at))::bigint::float8 AS "expiresAt"
      FROM dravio_invites i JOIN dravio_realms r USING(realm_id)
      WHERE i.realm_id=$1 AND r.fence=$2 AND i.inviter=$3 AND i.redeemed_by IS NULL AND i.expires_at > now()
      ORDER BY i.created_at DESC LIMIT ${ACTIVE_LIMIT}`, [realmId, fence, account]);
    const joined = await pool.query('SELECT count(*)::int AS n FROM dravio_referrals WHERE realm_id=$1 AND inviter=$2',
      [realmId, account]);
    return { active: rows, joined: joined.rows[0].n };
  }

  let cleaning;
  const timer = setInterval(() => {
    if (!cleaning) cleaning = prune().catch(() => {}).finally(() => { cleaning = null; });
  }, 3600000);
  timer.unref();
  return { issue, view, async close() { clearInterval(timer); await cleaning; } };
}
