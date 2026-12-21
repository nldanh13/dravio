// Structured support requests in an opt-in closed test realm. No customer
// free text, machine identifiers, email, receipts, payment or raw logs.
import { randomUUID } from 'node:crypto';
import { reject } from './battle.mjs';
import { compatible } from './version.mjs';
import { applySchema, schemaTransaction } from './schema.mjs';
export const categories = new Set(['account','progress','connection','other']);
const requestId = /^[a-f0-9]{32}$/;
const expiry = "interval '30 days'";

async function transaction(pool, fn) {
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    const result = await fn(db);
    await db.query('COMMIT');
    return result;
  } catch (error) {
    await db.query('ROLLBACK').catch(()=>{});
    throw error;
  } finally { db.release(); }
}

export async function createSupport({pool,realmId,fence}) {
  await schemaTransaction(pool, async db=>{
    await applySchema(db, `CREATE TABLE IF NOT EXISTS dravio_support_tickets (
      realm_id text NOT NULL, account_id uuid NOT NULL,
      ticket_id uuid NOT NULL UNIQUE, request_id text NOT NULL CHECK (request_id ~ '^[a-f0-9]{32}$'),
      category text NOT NULL CHECK (category IN ('account','progress','connection','other')),
      wire_version int NOT NULL CHECK (wire_version > 0),
      created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
      PRIMARY KEY(realm_id,account_id,request_id),
      FOREIGN KEY(realm_id,account_id) REFERENCES dravio_profiles
    );
    CREATE INDEX IF NOT EXISTS dravio_support_account_time
      ON dravio_support_tickets(realm_id,account_id,created_at DESC);
    CREATE INDEX IF NOT EXISTS dravio_support_expiry ON dravio_support_tickets(realm_id,created_at)`);
  }, { advisory: [93421, 3] });
  async function prune() {
    await pool.query(`WITH owner AS (
      SELECT realm_id FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE
    ) DELETE FROM dravio_support_tickets WHERE ctid IN (
      SELECT t.ctid FROM dravio_support_tickets t JOIN owner USING(realm_id)
      WHERE t.created_at<now()-${expiry} ORDER BY created_at LIMIT 1000 FOR UPDATE OF t SKIP LOCKED
    )`,[realmId,fence]);
  }
  await prune();
  async function submit(id,data,wireVersion) {
    if (!data || Object.keys(data).some(k=>!['op','id','category'].includes(k)) ||
        typeof data.id !== 'string' || !requestId.test(data.id) ||
        !categories.has(data.category) || !compatible(wireVersion)) reject('Phiếu hỗ trợ không hợp lệ.');
    return transaction(pool,async db=>{
      const owner = await db.query('SELECT 1 FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE',[realmId,fence]);
      if (!owner.rowCount) reject('Phiên máy chủ đã hết hạn.');
      const account = await db.query('SELECT 1 FROM dravio_profiles WHERE realm_id=$1 AND account_id=$2 FOR UPDATE',[realmId,id]);
      if (!account.rowCount) reject('Tài khoản không hợp lệ.');
      const keys=[realmId,id,data.id];
      const previous=await db.query(`SELECT ticket_id AS id,category FROM dravio_support_tickets
        WHERE realm_id=$1 AND account_id=$2 AND request_id=$3`,keys);
      if (previous.rowCount) {
        if (previous.rows[0].category!==data.category) reject('Mã yêu cầu đã dùng.');
        return previous.rows[0].id;
      }
      const count=await db.query(`SELECT count(*)::int AS n FROM dravio_support_tickets
        WHERE realm_id=$1 AND account_id=$2 AND created_at>now()-interval '24 hours'`,[realmId,id]);
      if (count.rows[0].n>=3) reject('Đã đạt giới hạn phiếu hỗ trợ hôm nay.');
      const ticket=randomUUID();
      await db.query(`INSERT INTO dravio_support_tickets(realm_id,account_id,request_id,ticket_id,category,wire_version)
        VALUES($1,$2,$3,$4,$5,$6)`,[...keys,ticket,data.category,wireVersion]);
      return ticket;
    });
  }
  async function list(id) {
    const {rows}=await pool.query(`SELECT ticket_id AS id,category,floor(extract(epoch FROM created_at))::bigint::float8 AS at
      FROM dravio_support_tickets t JOIN dravio_realms r USING(realm_id)
      WHERE t.realm_id=$1 AND r.fence=$2 AND account_id=$3 AND created_at>now()-${expiry}
      ORDER BY created_at DESC,ticket_id LIMIT 5`,[realmId,fence,id]);
    return rows;
  }
  let cleaning;
  const timer=setInterval(()=>{
    if (!cleaning) cleaning=prune().catch(()=>{}).finally(()=>{cleaning=null;});
  },60000);
  timer.unref();
  return {submit,list,async close(){clearInterval(timer);await cleaning;}};
}
