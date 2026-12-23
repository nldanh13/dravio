// Operator actions with maker-checker approval and an append-only audit log.
// There is no admin HTTP route: operators run this file on a bastion with
// their own token (DRAVIO_OPERATOR_TOKEN_FILE). PostgreSQL triggers, not this
// script, enforce the rules, so a hand-written SQL session obeys them too.
//
// P1 scope: CURRENT §2 forbids adding resource sources, so an approved grant
// is an authorisation record only. Nothing here writes to a player profile.
import { createHash, randomBytes, randomUUID } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import { pathToFileURL } from 'node:url';
import { secret } from './secrets.mjs';
import { applySchema, schemaTransaction, createIndexConcurrently } from './schema.mjs';

const digest = token => createHash('sha256').update(token).digest();
const uuid = /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/;
const name = /^[a-z][a-z0-9_.-]{1,31}$/;
const PENDING_HOURS = 72;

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

export async function ensureAdmin(pool) {
  await schemaTransaction(pool, async db => {
    await applySchema(db, `
      CREATE TABLE IF NOT EXISTS dravio_operators (
        operator_id text PRIMARY KEY CHECK (operator_id ~ '^[a-z][a-z0-9_.-]{1,31}$'),
        token_digest bytea NOT NULL UNIQUE CHECK (octet_length(token_digest) = 32),
        can_make boolean NOT NULL, can_check boolean NOT NULL,
        disabled boolean NOT NULL DEFAULT false,
        created_at timestamptz NOT NULL DEFAULT now()
      );
      CREATE TABLE IF NOT EXISTS dravio_admin_audit_logs (
        seq bigint PRIMARY KEY,
        at timestamptz NOT NULL DEFAULT clock_timestamp(),
        operator_id text NOT NULL, action text NOT NULL, subject text NOT NULL,
        detail jsonb NOT NULL DEFAULT '{}'::jsonb,
        prev_hash bytea, hash bytea NOT NULL
      );
      CREATE TABLE IF NOT EXISTS dravio_admin_grants (
        grant_id uuid PRIMARY KEY,
        realm_id text NOT NULL, account_id uuid NOT NULL,
        items jsonb NOT NULL, value bigint NOT NULL CHECK (value >= 0),
        reason text NOT NULL CHECK (char_length(reason) BETWEEN 4 AND 200),
        needs_checker boolean NOT NULL,
        maker text NOT NULL REFERENCES dravio_operators, checker text REFERENCES dravio_operators,
        state text NOT NULL DEFAULT 'pending' CHECK (state IN ('pending','approved','rejected','expired')),
        created_at timestamptz NOT NULL DEFAULT clock_timestamp(), decided_at timestamptz,
        FOREIGN KEY (realm_id, account_id) REFERENCES dravio_profiles
      );

      -- Hash chain: each row commits to the previous one, so an edit made by
      -- someone able to bypass the triggers is still detected by verify.
      CREATE OR REPLACE FUNCTION dravio_audit_chain() RETURNS trigger LANGUAGE plpgsql AS $$
      DECLARE last record;
      BEGIN
        PERFORM pg_advisory_xact_lock(93421, 8);
        SELECT seq, hash INTO last FROM dravio_admin_audit_logs ORDER BY seq DESC LIMIT 1;
        NEW.seq := COALESCE(last.seq, 0) + 1;
        NEW.at := clock_timestamp();
        NEW.prev_hash := last.hash;
        NEW.hash := sha256(COALESCE(last.hash, '\\x'::bytea) || convert_to(
          NEW.seq::text || '|' || to_char(NEW.at AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS.US') || '|' ||
          NEW.operator_id || '|' || NEW.action || '|' || NEW.subject || '|' || NEW.detail::text, 'UTF8'));
        RETURN NEW;
      END $$;
      CREATE OR REPLACE FUNCTION dravio_audit_frozen() RETURNS trigger LANGUAGE plpgsql AS $$
      BEGIN RAISE EXCEPTION 'dravio_admin_audit_logs is append-only' USING ERRCODE = 'insufficient_privilege'; END $$;

      -- Grants move only pending -> approved/rejected/expired; their content
      -- never changes; above the threshold the checker is a different person.
      CREATE OR REPLACE FUNCTION dravio_grant_rules() RETURNS trigger LANGUAGE plpgsql AS $$
      BEGIN
        IF TG_OP = 'DELETE' THEN RAISE EXCEPTION 'grants are never deleted' USING ERRCODE = 'insufficient_privilege'; END IF;
        IF TG_OP = 'INSERT' THEN
          IF NEW.state <> 'pending' OR NEW.checker IS NOT NULL THEN RAISE EXCEPTION 'grant must start pending'; END IF;
          IF NOT EXISTS (SELECT 1 FROM dravio_operators WHERE operator_id = NEW.maker AND can_make AND NOT disabled)
            THEN RAISE EXCEPTION 'maker not allowed'; END IF;
          RETURN NEW;
        END IF;
        IF OLD.state <> 'pending' OR NEW.state = 'pending' OR
           (NEW.grant_id, NEW.realm_id, NEW.account_id, NEW.items, NEW.value, NEW.reason, NEW.needs_checker, NEW.maker, NEW.created_at)
           IS DISTINCT FROM
           (OLD.grant_id, OLD.realm_id, OLD.account_id, OLD.items, OLD.value, OLD.reason, OLD.needs_checker, OLD.maker, OLD.created_at)
          THEN RAISE EXCEPTION 'grant is immutable once decided'; END IF;
        IF NEW.state = 'approved' THEN
          IF NEW.needs_checker AND (NEW.checker IS NULL OR NEW.checker = NEW.maker OR NOT EXISTS (
               SELECT 1 FROM dravio_operators WHERE operator_id = NEW.checker AND can_check AND NOT disabled))
            THEN RAISE EXCEPTION 'grant needs a second, authorised checker'; END IF;
          IF NOT NEW.needs_checker AND NEW.checker IS DISTINCT FROM NEW.maker THEN RAISE EXCEPTION 'self-approval only'; END IF;
        END IF;
        NEW.decided_at := clock_timestamp();
        RETURN NEW;
      END $$;`);
    for (const sql of [
      `CREATE TRIGGER dravio_audit_chain BEFORE INSERT ON dravio_admin_audit_logs FOR EACH ROW EXECUTE FUNCTION dravio_audit_chain()`,
      `CREATE TRIGGER dravio_audit_frozen BEFORE UPDATE OR DELETE ON dravio_admin_audit_logs FOR EACH ROW EXECUTE FUNCTION dravio_audit_frozen()`,
      `CREATE TRIGGER dravio_audit_truncate BEFORE TRUNCATE ON dravio_admin_audit_logs FOR EACH STATEMENT EXECUTE FUNCTION dravio_audit_frozen()`,
      `CREATE TRIGGER dravio_grant_rules BEFORE INSERT OR UPDATE OR DELETE ON dravio_admin_grants FOR EACH ROW EXECUTE FUNCTION dravio_grant_rules()`,
      `CREATE TRIGGER dravio_grant_truncate BEFORE TRUNCATE ON dravio_admin_grants FOR EACH STATEMENT EXECUTE FUNCTION dravio_audit_frozen()`,
    ]) {
      const trigger = /TRIGGER (\w+)/.exec(sql)[1];
      const exists = await db.query('SELECT 1 FROM pg_trigger WHERE tgname=$1 AND tgrelid=$2::regclass',
        [trigger, /ON (\w+)/.exec(sql)[1]]);
      if (!exists.rowCount) await db.query(sql);
    }
  });
  // Foreign-key indexes (ddl-lint.mjs), built without blocking grants.
  await createIndexConcurrently(pool, 'dravio_admin_grants_maker', 'ON dravio_admin_grants (maker)');
  await createIndexConcurrently(pool, 'dravio_admin_grants_checker', 'ON dravio_admin_grants (checker)');
  await createIndexConcurrently(pool, 'dravio_admin_grants_account', 'ON dravio_admin_grants (realm_id,account_id)');
}

const audit = (db, operator, action, subject, detail = {}) =>
  db.query('INSERT INTO dravio_admin_audit_logs(operator_id,action,subject,detail) VALUES($1,$2,$3,$4)',
    [operator, action, subject, JSON.stringify(detail)]);

// Bootstrap is a database-owner action and is itself audited.
export async function addOperator(pool, operatorId, role, by = 'bootstrap') {
  if (!name.test(operatorId) || !['maker', 'checker', 'both'].includes(role)) throw Error('Invalid operator');
  const token = randomBytes(32).toString('hex');
  await transaction(pool, async db => {
    await db.query(`INSERT INTO dravio_operators(operator_id,token_digest,can_make,can_check) VALUES($1,$2,$3,$4)`,
      [operatorId, digest(token), role !== 'checker', role !== 'maker']);
    await audit(db, by, 'operator.add', operatorId, { role });
  });
  return { operatorId, token };
}

export async function disableOperator(pool, operatorId, by = 'bootstrap') {
  await transaction(pool, async db => {
    const r = await db.query('UPDATE dravio_operators SET disabled=true WHERE operator_id=$1 AND NOT disabled', [operatorId]);
    if (!r.rowCount) throw Error('Unknown operator');
    await audit(db, by, 'operator.disable', operatorId);
  });
}

async function operator(db, token) {
  if (typeof token !== 'string' || !/^[a-f0-9]{64}$/.test(token)) throw Error('Invalid operator token');
  const { rows } = await db.query('SELECT operator_id,can_make,can_check FROM dravio_operators WHERE token_digest=$1 AND NOT disabled',
    [digest(token)]);
  if (!rows.length) throw Error('Invalid operator token');
  return rows[0];
}

// policy = { threshold, kinds: { kind: { unit, max } } }. A kind that is not
// listed cannot be granted at all; value is in the policy's own unit.
export function valueOf(items, policy) {
  if (!Array.isArray(items) || !items.length || items.length > 16) throw Error('Invalid items');
  let value = 0;
  for (const item of items) {
    const rule = policy.kinds?.[item?.kind];
    if (!rule || Object.keys(item).some(k => k !== 'kind' && k !== 'qty') ||
        !Number.isSafeInteger(item.qty) || item.qty <= 0 || item.qty > rule.max) throw Error('Invalid items');
    value += Math.ceil(item.qty * rule.unit);
  }
  if (!Number.isSafeInteger(value)) throw Error('Invalid items');
  return value;
}

export async function proposeGrant(pool, token, { realmId, accountId, items, reason }, policy) {
  if (typeof accountId !== 'string' || !uuid.test(accountId) || typeof reason !== 'string' ||
      reason.trim().length < 4 || reason.length > 200) throw Error('Invalid grant');
  const value = valueOf(items, policy);
  return transaction(pool, async db => {
    const who = await operator(db, token);
    if (!who.can_make) throw Error('Operator cannot propose');
    const grantId = randomUUID(), needsChecker = value >= policy.threshold;
    await db.query(`INSERT INTO dravio_admin_grants(grant_id,realm_id,account_id,items,value,reason,needs_checker,maker)
      VALUES($1,$2,$3,$4,$5,$6,$7,$8)`, [grantId, realmId, accountId, JSON.stringify(items), value, reason.trim(), needsChecker, who.operator_id]);
    await audit(db, who.operator_id, 'grant.propose', grantId, { realmId, accountId, items, value, needsChecker });
    if (!needsChecker) {
      await db.query(`UPDATE dravio_admin_grants SET state='approved', checker=maker WHERE grant_id=$1`, [grantId]);
      await audit(db, who.operator_id, 'grant.approve', grantId, { value, self: true });
    }
    return { grantId, value, state: needsChecker ? 'pending' : 'approved' };
  });
}

export async function decideGrant(pool, token, grantId, approve) {
  if (typeof grantId !== 'string' || !uuid.test(grantId)) throw Error('Invalid grant');
  return transaction(pool, async db => {
    const who = await operator(db, token);
    if (!who.can_check) throw Error('Operator cannot check');
    const { rows } = await db.query(`SELECT maker,state,value,created_at < now() - make_interval(hours => $2) AS stale
      FROM dravio_admin_grants WHERE grant_id=$1 FOR UPDATE`, [grantId, PENDING_HOURS]);
    if (!rows.length || rows[0].state !== 'pending') throw Error('Grant not pending');
    if (rows[0].maker === who.operator_id) throw Error('Maker cannot check own grant');
    const state = rows[0].stale ? 'expired' : approve ? 'approved' : 'rejected';
    await db.query('UPDATE dravio_admin_grants SET state=$2, checker=$3 WHERE grant_id=$1', [grantId, state, who.operator_id]);
    await audit(db, who.operator_id, 'grant.' + (state === 'approved' ? 'approve' : state === 'rejected' ? 'reject' : 'expire'),
      grantId, { value: Number(rows[0].value) });
    return { grantId, state };
  });
}

// Recompute the chain in SQL with the same expression as the trigger.
export async function verifyAudit(pool) {
  const { rows } = await pool.query(`
    SELECT seq, hash, prev_hash, sha256(COALESCE(prev_hash, '\\x'::bytea) || convert_to(
      seq::text || '|' || to_char(at AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS.US') || '|' ||
      operator_id || '|' || action || '|' || subject || '|' || detail::text, 'UTF8')) AS expected,
      lag(hash) OVER (ORDER BY seq) AS previous, lag(seq) OVER (ORDER BY seq) AS before
    FROM dravio_admin_audit_logs ORDER BY seq`);
  for (const row of rows) {
    const linked = row.before === null ? Number(row.seq) === 1 && row.prev_hash === null
      : Number(row.before) + 1 === Number(row.seq) && row.prev_hash?.equals(row.previous);
    if (!linked || !row.hash.equals(row.expected)) return { ok: false, rows: rows.length, brokenAt: Number(row.seq) };
  }
  return { ok: true, rows: rows.length, head: rows.at(-1)?.hash.toString('hex') ?? null };
}

async function main() {
  const [command, ...args] = process.argv.slice(2);
  const { default: pg } = await import('pg');
  const pool = new pg.Pool({ connectionString: await secret('DATABASE_URL'), max: 2, statement_timeout: 8000 });
  const token = async () => secret('DRAVIO_OPERATOR_TOKEN');
  const policy = async () => JSON.parse(await readFile(process.env.DRAVIO_ADMIN_POLICY_FILE, 'utf8'));
  const print = value => process.stdout.write(JSON.stringify(value) + '\n');
  try {
    await ensureAdmin(pool);
    if (command === 'add-operator' && args.length === 2) print(await addOperator(pool, args[0], args[1]));
    else if (command === 'disable-operator' && args.length === 1) { await disableOperator(pool, args[0]); print({ ok: true }); }
    else if (command === 'propose' && args.length === 4) print(await proposeGrant(pool, await token(),
      { realmId: args[0], accountId: args[1], items: JSON.parse(args[2]), reason: args[3] }, await policy()));
    else if ((command === 'approve' || command === 'reject') && args.length === 1)
      print(await decideGrant(pool, await token(), args[0], command === 'approve'));
    else if (command === 'pending' && !args.length) print((await pool.query(`SELECT grant_id,realm_id,account_id,items,value,maker,created_at
      FROM dravio_admin_grants WHERE state='pending' ORDER BY created_at LIMIT 100`)).rows);
    else if (command === 'verify' && !args.length) print(await verifyAudit(pool));
    else throw Error('Usage: admin.mjs add-operator|disable-operator|propose|approve|reject|pending|verify');
  } finally { await pool.end(); }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href)
  main().catch(error => { process.stderr.write('Admin command failed: ' + error.message + '\n'); process.exitCode = 1; });
