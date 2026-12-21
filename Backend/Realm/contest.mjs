// Closed-realm prototype: one beacon, five-minute UTC rounds, one team per
// account. No item, currency, territory ownership or P1 progression changes.
const seconds = 300;

export async function initializeContest(db) {
  await db.query(`CREATE TABLE IF NOT EXISTS dravio_beacon_teams (
    realm_id text NOT NULL, round bigint NOT NULL, account_id uuid NOT NULL,
    guild_id uuid NOT NULL, guild_name text NOT NULL,
    PRIMARY KEY (realm_id,round,account_id),
    FOREIGN KEY (realm_id,account_id) REFERENCES dravio_profiles
  )`);
}

// DB time is authoritative. A clock boundary after the INSERT starts belongs
// to the INSERT's round. A stale command must never enter the next round.
export async function contribute(db, realm, actor, guild, round, power) {
  if (!Number.isSafeInteger(power) || power < 1 || power > 2147483647)
    throw Object.assign(Error('Cần có rồng sẵn sàng chiến đấu.'), {publicMessage:'Cần có rồng sẵn sàng chiến đấu.'});
  if (typeof round !== 'string' || !/^[0-9]{1,12}$/.test(round))
    throw Object.assign(Error('Vòng tranh điểm không hợp lệ.'), {publicMessage:'Vòng tranh điểm không hợp lệ.'});
  const r = await db.query(`WITH current_round AS (
    SELECT floor(extract(epoch FROM clock_timestamp())/$5)::bigint AS n
  ), inserted AS (
    INSERT INTO dravio_beacon_teams (realm_id,round,account_id,guild_id,guild_name)
    SELECT $1::text,n,$2::uuid,$3::uuid,g.name FROM current_round
      JOIN dravio_guilds g ON g.realm_id=$1 AND g.guild_id=$3
    WHERE n=$4::bigint
    ON CONFLICT DO NOTHING RETURNING 1
  ) SELECT n=$4::bigint AS valid FROM current_round`, [realm,actor,guild,round,seconds]);
  if (!r.rows[0].valid)
    throw Object.assign(Error('Vòng tranh điểm đã đổi. Vui lòng làm mới.'), {publicMessage:'Vòng tranh điểm đã đổi. Vui lòng làm mới.'});
}

export async function contestView(db, realm, actor, fence) {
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
  return result.rows[0];
}

export async function pruneContest(db, realm) {
  await db.query(`DELETE FROM dravio_beacon_teams WHERE ctid IN (
    SELECT ctid FROM dravio_beacon_teams WHERE realm_id=$1
      AND round<floor(extract(epoch FROM now())/$2)::bigint-1
    ORDER BY round LIMIT 1000 FOR UPDATE SKIP LOCKED)`, [realm,seconds]);
}
