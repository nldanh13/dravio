import { applySchema } from './schema.mjs';
// Closed-realm prototype: one beacon, five-minute UTC rounds, one team per
// account. No item, currency, territory ownership or P1 progression changes.
const seconds = 300;
const roundsPerDay = 288;
// Rotate two-hour sessions at 00:00, 08:00, 16:00 UTC on successive
// UTC dates. This is an operator timetable for an existing gated test,
// not a progression catalog or a reward-bearing event.
export function validateSchedule(mode) {
  if (mode !== 'continuous' && mode !== 'rotating-v1') throw Error('Invalid beacon timetable');
  return mode;
}
export function scheduleAt(round, mode) {
  validateSchedule(mode);
  if (!Number.isSafeInteger(round) || round < 0) throw Error('Invalid round');
  if (mode === 'continuous') return {closed:false,nextOpensAt:0};
  const day = Math.floor(round/roundsPerDay), slot = day%3*96;
  const open = day*roundsPerDay+slot;
  const closed = round<open || round>=open+24;
  const next = round<open ? open : (day+1)*roundsPerDay+(day+1)%3*96;
  return {closed,nextOpensAt:closed ? next*seconds : 0};
}


export async function initializeContest(db, realm, mode) {
  validateSchedule(mode);
  await applySchema(db, `CREATE TABLE IF NOT EXISTS dravio_beacon_teams (
    realm_id text NOT NULL, round bigint NOT NULL, account_id uuid NOT NULL,
    guild_id uuid NOT NULL, guild_name text NOT NULL,
    PRIMARY KEY (realm_id,round,account_id),
    FOREIGN KEY (realm_id,account_id) REFERENCES dravio_profiles
  )`);
  await applySchema(db, `CREATE TABLE IF NOT EXISTS dravio_beacon_timetable (
    realm_id text PRIMARY KEY REFERENCES dravio_realms, mode text NOT NULL
      CHECK (mode IN ('continuous','rotating-v1'))
  )`);
  // A realm's operational timetable cannot silently change on host restart.
  // Pre-existing contributions establish the legacy continuous timetable.
  await db.query(`INSERT INTO dravio_beacon_timetable(realm_id,mode)
    SELECT $1,CASE WHEN EXISTS(SELECT 1 FROM dravio_beacon_teams WHERE realm_id=$1)
      THEN 'continuous' ELSE $2 END ON CONFLICT DO NOTHING`,[realm,mode]);
  const pinned = await db.query('SELECT mode FROM dravio_beacon_timetable WHERE realm_id=$1',[realm]);
  if (pinned.rows[0]?.mode !== mode) throw Error('Beacon timetable differs from saved realm');
}

// DB time is authoritative. A clock boundary after the INSERT starts belongs
// to the INSERT's round. A stale command must never enter the next round.
export async function contribute(db, realm, actor, guild, round, power, mode = 'continuous') {
  validateSchedule(mode);
  if (!Number.isSafeInteger(power) || power < 1 || power > 2147483647)
    throw Object.assign(Error('Cần có rồng sẵn sàng chiến đấu.'), {publicMessage:'Cần có rồng sẵn sàng chiến đấu.'});
  if (typeof round !== 'string' || !/^[0-9]{1,12}$/.test(round))
    throw Object.assign(Error('Vòng tranh điểm không hợp lệ.'), {publicMessage:'Vòng tranh điểm không hợp lệ.'});
  const r = await db.query(`WITH current_round AS (
    SELECT floor(extract(epoch FROM clock_timestamp())/$5)::bigint AS n
  ), eligible AS (
    SELECT n, ($6='continuous' OR (mod(n,288)>=mod(n/288,3)*96
      AND mod(n,288)<mod(n/288,3)*96+24)) AS open FROM current_round
  ), inserted AS (
    INSERT INTO dravio_beacon_teams (realm_id,round,account_id,guild_id,guild_name)
    SELECT $1::text,n,$2::uuid,$3::uuid,g.name FROM eligible
      JOIN dravio_guilds g ON g.realm_id=$1 AND g.guild_id=$3
    WHERE n=$4::bigint AND open
    ON CONFLICT DO NOTHING RETURNING 1
  ) SELECT n=$4::bigint AS valid,open FROM eligible`, [realm,actor,guild,round,seconds,mode]);
  if (!r.rows[0].valid)
    throw Object.assign(Error('Vòng tranh điểm đã đổi. Vui lòng làm mới.'), {publicMessage:'Vòng tranh điểm đã đổi. Vui lòng làm mới.'});
  if (!r.rows[0].open) throw Object.assign(Error('Chưa đến giờ tranh điểm.'), {publicMessage:'Chưa đến giờ tranh điểm.'});
}

export async function contestView(db, realm, actor, fence, mode = 'continuous') {
  const result = await db.query(`WITH current_round AS (
    SELECT floor(extract(epoch FROM statement_timestamp())/$4)::bigint AS n
  ), scores AS (
    SELECT round,guild_id AS id,min(guild_name) AS name,count(*)::int AS count
    FROM dravio_beacon_teams,current_round WHERE realm_id=$1 AND round BETWEEN n-1 AND n
    GROUP BY round,guild_id
  ), previous AS (
    SELECT name,count FROM scores,current_round WHERE round=n-1 ORDER BY count DESC,id LIMIT 2
  )
  SELECT n::text AS id,((n+1)*$4)::float8 AS "endsAt",
    EXISTS(SELECT 1 FROM dravio_beacon_teams WHERE realm_id=$1 AND round=n AND account_id=$2) AS joined,
    COALESCE((SELECT json_agg(s) FROM (
      SELECT id,name,count FROM scores WHERE round=n ORDER BY count DESC,id LIMIT 50
    ) s),'[]') AS scores,
    CASE WHEN (SELECT count(*) FROM previous)=0 THEN ''
      WHEN (SELECT count(*) FROM previous WHERE count=(SELECT max(count) FROM previous))>1 THEN 'Hòa'
      ELSE (SELECT name FROM previous ORDER BY count DESC LIMIT 1) END AS winner
  FROM current_round,dravio_realms WHERE realm_id=$1 AND fence=$3`, [realm,actor,fence,seconds]);
  if (!result.rowCount) throw Error('Expired realm fence');
  return {...result.rows[0],...scheduleAt(Number(result.rows[0].id),mode)};
}

export async function pruneContest(db, realm) {
  await db.query(`DELETE FROM dravio_beacon_teams WHERE ctid IN (
    SELECT ctid FROM dravio_beacon_teams WHERE realm_id=$1
      AND round<floor(extract(epoch FROM now())/$2)::bigint-1
    ORDER BY round LIMIT 1000 FOR UPDATE SKIP LOCKED)`, [realm,seconds]);
}
