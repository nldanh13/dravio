// Operator kill switch commands. Run from Backend/Realm with DATABASE_URL and
// REDIS_URL in the environment (never on the command line) and
// DRAVIO_OPERATOR naming the person acting. Every change is first written to
// an append-only audit table; PostgreSQL refuses UPDATE, DELETE and TRUNCATE
// on it, so a change cannot be hidden afterwards by the same role.
//
//   node ops.mjs status <realm>
//   node ops.mjs pause  <realm> <feature> "<reason>"
//   node ops.mjs resume <realm> <feature> "<reason>"
import { pathToFileURL } from 'node:url';
import { secret } from './secrets.mjs';
import { FEATURES, decode, key, setSwitch, validFeature } from './killswitch.mjs';
import { migrateLegacyKeys } from './redis-keys.mjs';

delete process.env.DEBUG;
const { default: pg } = await import('pg');
const { createClient } = await import('redis');

export async function ensureAudit(db) {
  await db.query(`
    CREATE TABLE IF NOT EXISTS dravio_ops_audit (
      id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
      at timestamptz NOT NULL DEFAULT clock_timestamp(),
      realm_id text NOT NULL, operator text NOT NULL, action text NOT NULL,
      feature text NOT NULL, reason text NOT NULL);
    CREATE OR REPLACE FUNCTION dravio_ops_audit_append_only() RETURNS trigger LANGUAGE plpgsql AS
      $$ BEGIN RAISE EXCEPTION 'dravio_ops_audit is append-only'; END $$;
    DROP TRIGGER IF EXISTS dravio_ops_audit_lock ON dravio_ops_audit;
    CREATE TRIGGER dravio_ops_audit_lock BEFORE UPDATE OR DELETE ON dravio_ops_audit
      FOR EACH ROW EXECUTE FUNCTION dravio_ops_audit_append_only();
    DROP TRIGGER IF EXISTS dravio_ops_audit_truncate ON dravio_ops_audit;
    CREATE TRIGGER dravio_ops_audit_truncate BEFORE TRUNCATE ON dravio_ops_audit
      FOR EACH STATEMENT EXECUTE FUNCTION dravio_ops_audit_append_only();`);
}

export async function change({ db, redis, realmId, operator, feature, pause, reason }) {
  if (!validFeature(feature)) throw Error('Unknown feature');
  if (typeof reason !== 'string' || reason.trim().length < 4 || reason.length > 200) throw Error('Reason');
  await ensureAudit(db);
  await db.query('INSERT INTO dravio_ops_audit (realm_id,operator,action,feature,reason) VALUES ($1,$2,$3,$4,$5)',
    [realmId, operator, pause ? 'pause' : 'resume', feature, reason.trim()]);
  await setSwitch(redis, realmId, feature, pause, reason.trim());
}

async function main() {
  const [command, realmId, feature, reason] = process.argv.slice(2);
  const env = process.env;
  const redisUrl = await secret('REDIS_URL');
  if (!/^[a-z0-9][a-z0-9_-]{0,47}$/.test(realmId ?? '') || !redisUrl) throw Error('Usage');
  const redis = createClient({ url: redisUrl, disableOfflineQueue: true,
    socket: { connectTimeout: 4000, reconnectStrategy: false } });
  redis.on('error', () => {});
  await redis.connect();
  await migrateLegacyKeys(redis, realmId);
  try {
    if (command === 'status') {
      const paused = decode(await redis.hGetAll(key(realmId)));
      console.log(JSON.stringify({ realmId, features: Object.keys(FEATURES),
        paused: Object.fromEntries(paused) }, null, 2));
      return;
    }
    if (command !== 'pause' && command !== 'resume') throw Error('Usage');
    const operator = env.DRAVIO_OPERATOR;
    const databaseUrl = await secret('DATABASE_URL');
    if (!/^[\p{L}\p{N} ._@-]{2,64}$/u.test(operator ?? '') || !databaseUrl) throw Error('Operator');
    const db = new pg.Client({ connectionString: databaseUrl, application_name: 'dravio-ops' });
    await db.connect();
    try { await change({ db, redis, realmId, operator, feature, pause: command === 'pause', reason }); }
    finally { await db.end(); }
    console.log(`${command === 'pause' ? 'Paused' : 'Resumed'} ${feature} on ${realmId}.`);
  } finally { redis.destroy(); }
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  main().catch(error => {
    const known = { Usage: 'Read OPERATIONS.md for usage.', Operator: 'Set DRAVIO_OPERATOR and DATABASE_URL.',
      'Unknown feature': 'Unknown feature. Features: ' + Object.keys(FEATURES).join(', '),
      Reason: 'Give a reason of 4 to 200 characters.' };
    console.error(known[error.message] ?? 'Ops command failed. Check REDIS_URL, DATABASE_URL and permissions.');
    process.exitCode = 1;
  });
}
