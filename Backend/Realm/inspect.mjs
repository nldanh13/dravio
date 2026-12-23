import pg from 'pg';
import { ftueSummary } from './ftue.mjs';
import { economySummary } from './economy.mjs';
import { pathToFileURL } from 'node:url';
import { secret } from './secrets.mjs';
const valid = id => typeof id === 'string' && /^[a-z0-9][a-z0-9_-]{0,47}$/.test(id);

// Read-only snapshot, not an executable merge plan. The current map is personal
// and has no authoritative shared home slots; never pretend coordinates can merge.
export async function mergeReadiness(pool, source, target) {
  if (!valid(source) || !valid(target) || source === target) throw Error('Invalid realms');
  const db = await pool.connect();
  try {
    await db.query('BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY');
    const realms = (await db.query(`SELECT r.realm_id AS id,r.capacity,count(p.account_id)::int AS accounts
      FROM dravio_realms r LEFT JOIN dravio_profiles p USING(realm_id)
      WHERE r.realm_id=ANY($1) GROUP BY r.realm_id,r.capacity ORDER BY r.realm_id`, [[source,target]])).rows;
    if (realms.length !== 2) throw Error('Unknown realms');
    const tables = (await db.query(`SELECT to_regclass('dravio_guilds') IS NOT NULL AS guilds`)).rows[0];
    let nameConflicts = null;
    if (tables.guilds) {
      nameConflicts = (await db.query(`SELECT count(*)::int AS n FROM dravio_guilds a
        JOIN dravio_guilds b ON a.name_key=b.name_key WHERE a.realm_id=$1 AND b.realm_id=$2`,
        [source,target])).rows[0].n;
    }
    const uidConflicts = (await db.query(`SELECT count(*)::int AS n FROM dravio_profiles a
      JOIN dravio_profiles b USING(account_id) WHERE a.realm_id=$1 AND b.realm_id=$2`, [source,target])).rows[0].n;
    const a = realms.find(r=>r.id===source), b = realms.find(r=>r.id===target);
    const result = { source:a, target:b, combinedAccounts:a.accounts+b.accounts,
      remainingCapacity:b.capacity-a.accounts-b.accounts, nameConflicts, uidConflicts,
      canExecute:false, blockers:['SHARED_HOME_SLOTS_NOT_IMPLEMENTED','MIGRATION_TRANSACTION_NOT_IMPLEMENTED',
        'REHEARSE_BACKUP_AND_DRAIN'] };
    if (result.remainingCapacity<0) result.blockers.push('TARGET_CAPACITY');
    if (nameConflicts) result.blockers.push('GUILD_NAME_CONFLICTS');
    if (uidConflicts) result.blockers.push('ACCOUNT_ID_CONFLICTS');
    await db.query('COMMIT');
    return result;
  } catch (error) {
    await db.query('ROLLBACK').catch(()=>{});
    throw error;
  } finally { db.release(); }
}

async function main() {
  const [op, source, target, ...extra] = process.argv.slice(2);
  const url = await secret('DATABASE_URL');
  if (!url || !valid(source) || extra.length) throw Error('Invalid arguments');
  const pool = new pg.Pool({connectionString:url, statement_timeout:10000});
  try {
    if (op === 'merge' && valid(target)) console.log(JSON.stringify(await mergeReadiness(pool,source,target),null,2));
    else if (op === 'economy' && target === undefined) console.log(JSON.stringify(await economySummary(pool,source),null,2));
    else if (op === 'ftue' && target === undefined) console.log(JSON.stringify(await ftueSummary(pool,source),null,2));
    else if (op === 'support' && typeof target === 'string' &&
      /^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/.test(target)) {
      const {rows} = await pool.query(`SELECT ticket_id,account_id,category,wire_version,created_at
        FROM dravio_support_tickets WHERE realm_id=$1 AND ticket_id=$2
          AND created_at>now()-interval '30 days'`,[source,target]);
      console.log(JSON.stringify(rows[0] ?? null,null,2));
    }
    else if (op === 'reports' && target === undefined) {
      // Operator-local output only, deliberately no public route or token.
      const {rows} = await pool.query(`SELECT message_id,reporter,target,body,created_at
        FROM dravio_chat_reports WHERE realm_id=$1
        ORDER BY created_at DESC,message_id LIMIT 50`,[source]);
      console.log(JSON.stringify(rows,null,2));
    }
    else throw Error('Invalid arguments');
  } finally { await pool.end(); }
}
if (process.argv[1] && import.meta.url===pathToFileURL(process.argv[1]).href)
  main().catch(()=>{ process.stderr.write('Read-only realm inspection failed. Check arguments and schema.\n'); process.exitCode=1; });
