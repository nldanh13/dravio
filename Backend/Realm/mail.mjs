// Segment mail: operator notices to a filtered set of accounts in one realm.
//
// A campaign selects accounts with a closed, parameterised filter (never raw
// SQL), records the segment and count, and inserts one row per account in the
// same transaction. Re-running the same campaign id is idempotent.
//
// Attachments are blocked. Granting items, gold or gems by mail is a new
// resource source (CURRENT §3 "Nguồn vật phẩm", GCD1.6–1.7 / D11, GCD1.10) and
// needs its own approved decision. Compensation for a selective restore is the
// restored state itself; the mail only explains what happened.
import { randomUUID } from 'node:crypto';
import { migrator } from './migrate.mjs';

export const TEMPLATES = Object.freeze(['restore_notice', 'maintenance_notice']);
export const MAIL_DAYS = 30, LIST_LIMIT = 10, SEGMENT_LIMIT = 10000;
const uuid = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/;

export class MailError extends Error {
  constructor(message) { super(message); this.publicMessage = 'Thư không hợp lệ.'; }
}

export async function ensureMail(pool) {
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    await db.query('SELECT pg_advisory_xact_lock(93421, 7)');
    await db.query(`
      CREATE TABLE IF NOT EXISTS dravio_mail_campaigns (
        realm_id text NOT NULL REFERENCES dravio_realms, campaign_id uuid NOT NULL,
        template text NOT NULL, segment jsonb NOT NULL, recipients integer NOT NULL,
        created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
        PRIMARY KEY(realm_id,campaign_id)
      );
      CREATE TABLE IF NOT EXISTS dravio_mail (
        realm_id text NOT NULL, campaign_id uuid NOT NULL, account_id uuid NOT NULL,
        body jsonb NOT NULL, created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
        read_at timestamptz,
        PRIMARY KEY(realm_id,campaign_id,account_id),
        FOREIGN KEY(realm_id,campaign_id) REFERENCES dravio_mail_campaigns ON DELETE CASCADE,
        FOREIGN KEY(realm_id,account_id) REFERENCES dravio_profiles
      );
      CREATE INDEX IF NOT EXISTS dravio_mail_inbox ON dravio_mail(realm_id,account_id,created_at DESC)`);
    await db.query('COMMIT');
  } catch (error) {
    await db.query('ROLLBACK').catch(() => {});
    throw error;
  } finally { db.release(); }
}

// Closed segment grammar. Exactly one selector:
//   { accounts: [uuid...] }                  explicit list (e.g. from a restore)
//   { restore_id: uuid }                     every account a restore job overwrote
//   { updated_from: iso, updated_to: iso }   profiles saved inside a bug window
export function parseSegment(segment) {
  if (!segment || typeof segment !== 'object' || Array.isArray(segment)) throw new MailError('Invalid segment');
  const keys = Object.keys(segment).sort().join(',');
  if (keys === 'accounts') {
    const list = segment.accounts;
    if (!Array.isArray(list) || !list.length || list.length > SEGMENT_LIMIT || list.some(a => typeof a !== 'string' || !uuid.test(a)))
      throw new MailError('Invalid account list');
    return { accounts: [...new Set(list)].sort() };
  }
  if (keys === 'restore_id') {
    if (typeof segment.restore_id !== 'string' || !uuid.test(segment.restore_id)) throw new MailError('Invalid restore id');
    return { restore_id: segment.restore_id };
  }
  if (keys === 'updated_from,updated_to') {
    const from = Date.parse(segment.updated_from), to = Date.parse(segment.updated_to);
    if (!Number.isFinite(from) || !Number.isFinite(to) || from >= to || to - from > 7 * 86400000)
      throw new MailError('Invalid time window');
    return { updated_from: new Date(from).toISOString(), updated_to: new Date(to).toISOString() };
  }
  throw new MailError('Segment needs exactly one selector');
}

function selectSql(segment) {
  if (segment.accounts) return ['SELECT account_id FROM dravio_profiles WHERE realm_id=$1 AND account_id = ANY($2::uuid[])', [segment.accounts]];
  if (segment.restore_id) return ['SELECT account_id FROM dravio_restore_items WHERE realm_id=$1 AND restore_id=$2 AND undone_at IS NULL', [segment.restore_id]];
  return ['SELECT account_id FROM dravio_profiles WHERE realm_id=$1 AND updated_at >= $2 AND updated_at < $3', [segment.updated_from, segment.updated_to]];
}

export function mailBody(template, params = {}) {
  if (!TEMPLATES.includes(template)) throw new MailError('Unknown template');
  if (!params || typeof params !== 'object' || Array.isArray(params)) throw new MailError('Invalid params');
  if (Object.hasOwn(params, 'attachments') || Object.hasOwn(params, 'rewards') || Object.hasOwn(params, 'grant'))
    throw new MailError('Mail attachments are blocked by the P1 freeze (no new resource source)');
  const allowed = { restore_notice: ['restored_to'], maintenance_notice: [] }[template];
  for (const [k, v] of Object.entries(params))
    if (!allowed.includes(k) || typeof v !== 'string' || v.length > 40) throw new MailError('Invalid params');
  if (params.restored_to !== undefined && !Number.isFinite(Date.parse(params.restored_to))) throw new MailError('Invalid params');
  return migrator.stamp('mail_body', { template, params });
}

// Plan (dry run) or send. Returns the segment, the count and, when sent, the
// campaign id. `campaignId` lets an operator retry a send without duplicates.
export async function sendCampaign(pool, realmId, { template, params, segment, campaignId = randomUUID(), dryRun = true }) {
  const parsed = parseSegment(segment), body = mailBody(template, params);
  if (!uuid.test(campaignId)) throw new MailError('Invalid campaign id');
  const [sql, args] = selectSql(parsed);
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    const { rows } = await db.query(sql, [realmId, ...args]);
    if (rows.length > SEGMENT_LIMIT) throw new MailError('Segment too large');
    if (dryRun) { await db.query('ROLLBACK'); return { dryRun: true, segment: parsed, recipients: rows.length }; }
    const created = await db.query(`INSERT INTO dravio_mail_campaigns (realm_id,campaign_id,template,segment,recipients)
      VALUES ($1,$2,$3,$4,$5) ON CONFLICT DO NOTHING`, [realmId, campaignId, template, parsed, rows.length]);
    if (!created.rowCount) {
      const prior = await db.query('SELECT template, segment, recipients FROM dravio_mail_campaigns WHERE realm_id=$1 AND campaign_id=$2', [realmId, campaignId]);
      await db.query('ROLLBACK');
      const p = prior.rows[0];
      if (p.template !== template || JSON.stringify(p.segment) !== JSON.stringify(parsed)) throw new MailError('Campaign id already used');
      return { dryRun: false, campaignId, segment: parsed, recipients: p.recipients, retried: true };
    }
    await db.query(`INSERT INTO dravio_mail (realm_id,campaign_id,account_id,body)
      SELECT $1, $2, a, $4::jsonb FROM unnest($3::uuid[]) AS a`, [realmId, campaignId, rows.map(r => r.account_id), body]);
    await db.query('COMMIT');
    return { dryRun: false, campaignId, segment: parsed, recipients: rows.length };
  } catch (error) {
    await db.query('ROLLBACK').catch(() => {});
    throw error;
  } finally { db.release(); }
}

// Player side, on the authenticated social socket.
export function createMailbox({ pool, realmId, fence }) {
  return {
    async list(accountId) {
      const { rows } = await pool.query(`SELECT campaign_id, body, extract(epoch FROM created_at)::bigint AS at, read_at IS NOT NULL AS read
        FROM dravio_mail WHERE realm_id=$1 AND account_id=$2 AND created_at > clock_timestamp() - make_interval(days => $3)
        ORDER BY created_at DESC LIMIT $4`, [realmId, accountId, MAIL_DAYS, LIST_LIMIT]);
      const out = [];
      for (const r of rows) {
        try {
          const { value } = migrator.upgrade('mail_body', r.body);
          out.push({ id: r.campaign_id, template: value.template, restoredTo: value.params?.restored_to ?? '', at: Number(r.at), read: r.read });
        } catch { /* A blob from a newer release stays stored and hidden. */ }
      }
      return out;
    },
    async read(accountId, id) {
      if (typeof id !== 'string' || !uuid.test(id)) throw new MailError('Invalid mail id');
      const { rowCount } = await pool.query(`WITH host AS (SELECT realm_id FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE)
        UPDATE dravio_mail m SET read_at=coalesce(read_at, clock_timestamp()) FROM host
        WHERE m.realm_id=host.realm_id AND m.account_id=$3 AND m.campaign_id=$4`, [realmId, fence, accountId, id]);
      if (!rowCount) throw new MailError('Mail unavailable');
    },
  };
}
