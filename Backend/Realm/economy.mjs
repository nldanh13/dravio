import { ensureSchema } from './schema.mjs';
// Real-time economy anomaly sentinel. Every durable island projection carries
// host-only totals (balances, eggs by rarity, owned dragons, item count). The
// host turns successive totals into per-metric "minted" and "burned" amounts,
// aggregates them in memory per 5-minute bucket and flushes one small upsert
// per metric every 30 seconds: no analytics query ever scans player rows.
//
// After each bucket closes the sentinel compares what was minted realm-wide
// against the median of the previous hour, and each account against a hard
// per-bucket cap. A breach is stored once in dravio_economy_flags and sent
// to Slack/Telegram with the kill switch that would stop it. The sentinel
// never pauses, rolls back or edits anything on its own.

export const BUCKET_SECONDS = 300;

// Which kill switch stops new minting of a metric (see killswitch.mjs).
export function suggestFeature(metric) {
  if (metric.startsWith('egg.')) return 'breeding';
  if (metric === 'dragons') return 'hatchery';
  if (metric === 'items') return 'mail';
  return 'quests';
}

export const DEFAULT_RULES = Object.freeze({
  multiplier: 4,          // realm spike: minted > multiplier x hourly median
  history: 6,             // closed buckets needed before the ratio rule applies
  floors: { balance: 50000, egg: 20, dragons: 20, items: 500 },
  // Hard per-account caps per 5 minutes. A legitimate P1 player cannot hatch
  // or breed this many in five minutes (2 hatch slots, timed jobs).
  perAccount: { egg: 6, dragons: 6 },
});

export function loadRules(raw) {
  if (!raw) return DEFAULT_RULES;
  const custom = JSON.parse(raw);
  const rules = { ...DEFAULT_RULES, ...custom,
    floors: { ...DEFAULT_RULES.floors, ...custom.floors },
    perAccount: { ...DEFAULT_RULES.perAccount, ...custom.perAccount } };
  if (!(rules.multiplier > 1) || !Number.isInteger(rules.history) || rules.history < 1) throw Error('DRAVIO_ECONOMY_RULES');
  for (const v of [...Object.values(rules.floors), ...Object.values(rules.perAccount)])
    if (!(Number.isFinite(v) && v >= 0)) throw Error('DRAVIO_ECONOMY_RULES');
  return rules;
}

const family = metric => metric.startsWith('balance.') ? 'balance' : metric.startsWith('egg.') ? 'egg' : metric;
const lookup = (map, metric) => map[metric] ?? map[family(metric)];
const metricName = /^(balance\.[A-Za-z0-9_]{1,40}|egg\.[A-Za-z0-9_]{1,40}|dragons|items)$/;

// Flatten the projection's economy object into metric -> integer.
export function totals(economy) {
  const out = {};
  if (!economy || typeof economy !== 'object') return null;
  for (const [k, v] of Object.entries(economy.balances ?? {})) out['balance.' + k] = v;
  for (const [k, v] of Object.entries(economy.eggs ?? {})) out['egg.' + k] = v;
  out.dragons = economy.dragons ?? 0;
  out.items = economy.items ?? 0;
  for (const [k, v] of Object.entries(out))
    if (!metricName.test(k) || !Number.isSafeInteger(v) || v < 0) return null;
  return out;
}

export function diff(before, after) {
  const deltas = {};
  for (const k of new Set([...Object.keys(before), ...Object.keys(after)])) {
    const d = (after[k] ?? 0) - (before[k] ?? 0);
    if (d) deltas[k] = d;
  }
  return deltas;
}

export const bucketOf = (ms, size = BUCKET_SECONDS) => Math.floor(ms / 1000 / size) * size;

function median(values) {
  if (!values.length) return 0;
  const s = [...values].sort((a, b) => a - b), m = s.length >> 1;
  return s.length % 2 ? s[m] : (s[m - 1] + s[m]) / 2;
}

export async function ensureEconomy(pool) {
  await ensureSchema(pool, `
    CREATE TABLE IF NOT EXISTS dravio_economy_buckets (
      realm_id text NOT NULL, bucket_start timestamptz NOT NULL, metric text NOT NULL,
      minted bigint NOT NULL DEFAULT 0 CHECK (minted >= 0), burned bigint NOT NULL DEFAULT 0 CHECK (burned >= 0),
      accounts integer NOT NULL DEFAULT 0,
      PRIMARY KEY (realm_id, bucket_start, metric));
    CREATE TABLE IF NOT EXISTS dravio_economy_marks (
      realm_id text NOT NULL, account_id uuid NOT NULL, totals jsonb NOT NULL,
      observed_at timestamptz NOT NULL DEFAULT now(),
      PRIMARY KEY (realm_id, account_id), FOREIGN KEY (realm_id, account_id) REFERENCES dravio_profiles);
    CREATE TABLE IF NOT EXISTS dravio_economy_flags (
      realm_id text NOT NULL, bucket_start timestamptz NOT NULL, metric text NOT NULL, rule text NOT NULL,
      value bigint NOT NULL, threshold double precision NOT NULL, account_id uuid,
      created_at timestamptz NOT NULL DEFAULT now(),
      PRIMARY KEY (realm_id, bucket_start, metric, rule))`);
}

export function createEconomy({ pool, realmId, fence, alerts, rules = DEFAULT_RULES,
  bucketSeconds = BUCKET_SECONDS, clock = Date.now, log = line => process.stderr.write(line + '\n') }) {
  const marks = new Map();         // accountId -> last totals
  const dirty = new Set();
  let aggregate = new Map();       // `${bucket}|${metric}` -> {minted, burned, accounts:Set}
  const minters = new Map();       // `${bucket}|${metric}` -> Map(accountId -> minted)
  let checked = bucketOf(clock(), bucketSeconds) - bucketSeconds; // last bucket evaluated
  let flushing = null;

  async function open(accountId) {
    const { rows } = await pool.query(
      'SELECT totals FROM dravio_economy_marks WHERE realm_id=$1 AND account_id=$2', [realmId, accountId]);
    if (rows[0]) marks.set(accountId, rows[0].totals);
  }

  function observe(accountId, economy) {
    const next = totals(economy);
    if (!next) return null;
    const before = marks.get(accountId);
    marks.set(accountId, next);
    dirty.add(accountId);
    if (!before) return null; // first observation is the baseline
    const deltas = diff(before, next);
    const bucket = bucketOf(clock(), bucketSeconds);
    for (const [metric, d] of Object.entries(deltas)) {
      const k = bucket + '|' + metric;
      let a = aggregate.get(k);
      if (!a) aggregate.set(k, a = { minted: 0, burned: 0, accounts: new Set() });
      if (d > 0) {
        a.minted += d;
        let who = minters.get(k);
        if (!who) minters.set(k, who = new Map());
        who.set(accountId, (who.get(accountId) ?? 0) + d);
      } else a.burned -= d;
      a.accounts.add(accountId);
    }
    return deltas;
  }

  function forget(accountId) { if (!dirty.has(accountId)) marks.delete(accountId); }

  async function flush() {
    if (flushing) return flushing;
    flushing = (async () => {
      const rows = aggregate;
      aggregate = new Map();
      const marked = [...dirty];
      dirty.clear();
      try {
        const db = await pool.connect();
        try {
          await db.query('BEGIN');
          const owner = await db.query('SELECT 1 FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE', [realmId, fence]);
          if (!owner.rowCount) throw Error('Stale realm fence');
          for (const [k, a] of rows) {
            const [bucket, metric] = k.split('|');
            await db.query(`INSERT INTO dravio_economy_buckets AS b (realm_id,bucket_start,metric,minted,burned,accounts)
              VALUES ($1,to_timestamp($2),$3,$4,$5,$6) ON CONFLICT (realm_id,bucket_start,metric) DO UPDATE SET
              minted=b.minted+excluded.minted, burned=b.burned+excluded.burned, accounts=b.accounts+excluded.accounts`,
              [realmId, Number(bucket), metric, a.minted, a.burned, a.accounts.size]);
          }
          for (const id of marked) {
            if (!marks.has(id)) continue;
            await db.query(`INSERT INTO dravio_economy_marks (realm_id,account_id,totals) VALUES ($1,$2,$3)
              ON CONFLICT (realm_id,account_id) DO UPDATE SET totals=excluded.totals, observed_at=now()`,
              [realmId, id, JSON.stringify(marks.get(id))]);
          }
          await db.query('COMMIT');
        } catch (error) {
          await db.query('ROLLBACK').catch(() => {});
          throw error;
        } finally { db.release(); }
      } catch {
        // Merge back and retry on the next flush; nothing is lost while the
        // host is alive. A crash loses at most one flush interval of counts.
        for (const [k, a] of rows) {
          const cur = aggregate.get(k);
          if (!cur) aggregate.set(k, a);
          else { cur.minted += a.minted; cur.burned += a.burned; for (const id of a.accounts) cur.accounts.add(id); }
        }
        for (const id of marked) dirty.add(id);
        log('Realm economy flush deferred.');
      } finally { flushing = null; }
    })();
    return flushing;
  }

  // Evaluate every closed bucket not yet checked. Call after flush().
  async function check() {
    const current = bucketOf(clock(), bucketSeconds);
    const found = [];
    while (checked + bucketSeconds < current) {
      const bucket = checked + bucketSeconds;
      const { rows } = await pool.query(`SELECT metric, minted::float8 AS minted,
          extract(epoch FROM bucket_start)::bigint AS at FROM dravio_economy_buckets
        WHERE realm_id=$1 AND bucket_start BETWEEN to_timestamp($2) AND to_timestamp($3)`,
        [realmId, bucket - 12 * bucketSeconds, bucket]);
      const now = rows.filter(r => Number(r.at) === bucket);
      for (const r of now) {
        const history = rows.filter(h => h.metric === r.metric && Number(h.at) < bucket).map(h => h.minted);
        // Buckets with no row minted nothing: count them as zero once warm.
        const seen = Math.min(12, (bucket - Number(rows.reduce((m, h) => Math.min(m, Number(h.at)), bucket))) / bucketSeconds);
        while (history.length < seen) history.push(0);
        const floor = lookup(rules.floors, r.metric) ?? 0;
        if (history.length >= rules.history) {
          const threshold = Math.max(floor, rules.multiplier * median(history));
          if (r.minted > threshold) found.push({ bucket, metric: r.metric, rule: 'realm_spike', value: r.minted, threshold });
        }
      }
      for (const [k, who] of minters) {
        const [b, metric] = k.split('|');
        if (Number(b) > bucket) continue;
        minters.delete(k);
        const cap = lookup(rules.perAccount, metric);
        if (Number(b) < bucket || cap === undefined) continue;
        let peak = null;
        for (const [accountId, value] of who) if (!peak || value > peak.value) peak = { accountId, value };
        const over = [...who.values()].filter(v => v > cap).length;
        if (peak && peak.value > cap)
          found.push({ bucket, metric, rule: 'account_cap', value: peak.value, threshold: cap, accountId: peak.accountId, over });
      }
      checked = bucket;
    }
    const raised = [];
    for (const f of found) {
      const inserted = await pool.query(`INSERT INTO dravio_economy_flags
        (realm_id,bucket_start,metric,rule,value,threshold,account_id) VALUES ($1,to_timestamp($2),$3,$4,$5,$6,$7)
        ON CONFLICT DO NOTHING`, [realmId, f.bucket, f.metric, f.rule, Math.round(f.value), f.threshold, f.accountId ?? null]);
      if (!inserted.rowCount) continue;
      raised.push(f);
      const when = new Date(f.bucket * 1000).toISOString().slice(0, 16).replace('T', ' ');
      const what = f.rule === 'realm_spike'
        ? `toàn realm sinh ${f.value} (ngưỡng ${Math.round(f.threshold)})`
        : `${f.over} tài khoản vượt trần ${f.threshold} trong 5 phút, cao nhất ${f.value}`;
      await alerts?.send(`[Wings to Light ${realmId}] Dị thường kinh tế ${f.metric} lúc ${when} UTC: ${what}. ` +
        `Xem: node inspect.mjs economy ${realmId}. Nếu xác nhận lỗi khai thác: node ops.mjs pause ${realmId} ${suggestFeature(f.metric)} "<lý do>"`);
    }
    return raised;
  }

  return { open, observe, forget, flush, check, get pendingBuckets() { return aggregate.size; } };
}

// Read-only summary for operators (inspect.mjs economy).
export async function economySummary(db, realmId) {
  const flags = await db.query(`SELECT bucket_start, metric, rule, value, threshold, account_id
    FROM dravio_economy_flags WHERE realm_id=$1 ORDER BY bucket_start DESC LIMIT 50`, [realmId]);
  const recent = await db.query(`SELECT metric, sum(minted)::bigint AS minted, sum(burned)::bigint AS burned
    FROM dravio_economy_buckets WHERE realm_id=$1 AND bucket_start > now()-interval '1 hour'
    GROUP BY metric ORDER BY metric`, [realmId]);
  return { lastHour: recent.rows, flags: flags.rows };
}
