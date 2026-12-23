// Invitation-only realms. Membership and raid results are separate from island
// inventory. No fees, player-to-player transfers or P1 rewards are issued here.
import { randomUUID } from 'node:crypto';
import { initializeGovernance, govLock, govOps, replayGov, govAction, recordPresence, recordAudit, governanceView, sweepGovernance, canRally, removeMember } from './governance.mjs';
import { initializeContest, contribute, contestView, pruneContest, validateSchedule } from './contest.mjs';
import { realmKey } from './redis-keys.mjs';
import { detachLegacy, adoptLegacy, ensurePartitions, maintainPartitions } from './partitions.mjs';
import { applySchema, schemaTransaction, createIndexConcurrently } from './schema.mjs';

const presets = new Set(['Xin chào!', 'Cùng tập kết nhé!', 'Tôi sẵn sàng!', 'Cảm ơn!']);
const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
function deny(message) {
  throw Object.assign(new Error(message), { publicMessage: message });
}

function fold(s) {
  return s.normalize('NFKD').replace(/\p{M}/gu, '').toLowerCase().replaceAll('đ', 'd')
    .replace(/[^a-z0-9]/g, '');
}

export function cleanText(value, { guild = false, freeChat = false } = {}) {
  if (typeof value !== 'string' || value.length > 500)
    deny('Nội dung không hợp lệ.');
  const text = value.normalize('NFKC').trim().replace(/ +/gu, ' ');
  if (!guild && !freeChat && !presets.has(text)) deny('Hãy chọn một câu có sẵn.');
  const length = Array.from(text).length;
  if (guild ? (length < 3 || length > 24 || !/^[\p{L}\p{N} ]+$/u.test(text)) :
    (!length || length > 200 || !/^[\p{L}\p{N} .,!?\-:()]+$/u.test(text))) {
    deny(guild ? 'Tên liên minh cần từ 3 đến 24 chữ hoặc số.' : 'Tối đa 200 ký tự. Chỉ gửi văn bản.');
  }
  const flat = fold(text);
  const words = flat.replace(/[013457]/g, x => ({ 0:'o', 1:'i', 3:'e', 4:'a', 5:'s', 7:'t' })[x]);
  if (!flat || /\p{N}{9}/u.test(text.replace(/[^\p{N}]/gu, '')) ||
      /\.(?:com|vn|net|me|org|gg|io|xyz|app|link|ly)\b/i.test(text.replaceAll(' ', '')) ||
      /https?|www|admin|nhanviendravio|hotrochinhthuc|banacc|napho|kimcuonggiare|caythue|facebook|zalo|telegram|discord|tiktok|acong|ditme|damdit|chochet/.test(words))
    deny('Không gửi thông tin cá nhân, liên kết hoặc nội dung không phù hợp.');
  return text;
}

// The badge shows "99+" beyond this; counting stops there.
export const UNREAD_CAP = 99;

function nickname(name) {
  try { return cleanText(name, { guild: true }); }
  catch { return 'Thủ lĩnh'; }
}

// Only server snapshots contribute. Solo attacks cannot break the sentry's
// shield. Five volleys against 2250 HP decide the encounter without any loot.
function raidOutcome(powers) {
  if (powers.length < 2) return {win:false,turns:0,hp:2250};
  const damage = powers.reduce((sum, power) => sum + power, 0);
  const turns = Math.ceil(2250 / damage);
  return {win:turns<=5,turns:Math.min(5,turns),hp:Math.max(0,2250-5*damage)};
}
function outcomeText({win,turns,hp}) {
  if (!turns) return 'Thất bại · Cần ít nhất hai đội để phá khiên.';
  return win ? 'Chiến thắng · Hạ Vệ Binh sau ' + turns + ' lượt!'
    : 'Thất bại · Vệ Binh còn ' + hp + ' HP sau 5 lượt.';
}
export function raidResult(powers) { return outcomeText(raidOutcome(powers)); }

async function transaction(pool, fn) {
  const db = await pool.connect();
  try {
    await db.query('BEGIN');
    const result = await fn(db);
    await db.query('COMMIT');
    return result;
  } catch (e) {
    await db.query('ROLLBACK').catch(() => {});
    throw e;
  } finally { db.release(); }
}

async function initialize(pool, contest, realmId, schedule, governance) {
  await schemaTransaction(pool, async db => {
    if (contest) await initializeContest(db, realmId, schedule);
    // Chat and guild log are partitioned by day (partitions.mjs); a plain
    // table from an older build is converted once, under this same lock.
    const legacyLog = await detachLegacy(db, 'dravio_guild_log');
    const legacyMessages = await detachLegacy(db, 'dravio_messages');
    await applySchema(db, `
      CREATE TABLE IF NOT EXISTS dravio_guilds (
        realm_id text NOT NULL REFERENCES dravio_realms,
        guild_id uuid NOT NULL,
        name text NOT NULL, name_key text NOT NULL,
        PRIMARY KEY (realm_id,guild_id), UNIQUE (realm_id,name_key)
      );
      CREATE TABLE IF NOT EXISTS dravio_members (
        realm_id text NOT NULL, account_id uuid NOT NULL,
        guild_id uuid, nickname text, joined_at timestamptz, rejoin_at timestamptz,
        PRIMARY KEY (realm_id,account_id),
        FOREIGN KEY (realm_id,account_id) REFERENCES dravio_profiles,
        FOREIGN KEY (realm_id,guild_id) REFERENCES dravio_guilds
      );
      CREATE INDEX IF NOT EXISTS dravio_members_guild ON dravio_members (realm_id,guild_id);
      -- Unread chat = messages after the reader's own mark. A new message
      -- writes one row; only a reader who opens chat moves their mark.
      ALTER TABLE dravio_members ADD COLUMN IF NOT EXISTS chat_read_at timestamptz;
      CREATE TABLE IF NOT EXISTS dravio_guild_log (
        realm_id text NOT NULL REFERENCES dravio_realms, guild_id uuid NOT NULL,
        event_id uuid NOT NULL DEFAULT gen_random_uuid(), actor uuid NOT NULL,
        nickname text NOT NULL, action text NOT NULL CHECK (action IN ('create','join','leave')),
        at timestamptz NOT NULL DEFAULT clock_timestamp(),
        PRIMARY KEY(realm_id,event_id,at), FOREIGN KEY(realm_id,actor) REFERENCES dravio_profiles
      ) PARTITION BY RANGE (at);
      CREATE INDEX IF NOT EXISTS dravio_guild_log_channel ON dravio_guild_log(realm_id,guild_id,at DESC);
      CREATE INDEX IF NOT EXISTS dravio_guild_log_expiry ON dravio_guild_log(realm_id,at);
      -- Foreign-key index. A partitioned parent cannot be indexed concurrently;
      -- the log keeps 30 days of create/join/leave rows, so the one-time build
      -- under this transaction's lock_timeout is short.
      CREATE INDEX IF NOT EXISTS dravio_guild_log_actor ON dravio_guild_log(realm_id,actor);
      CREATE TABLE IF NOT EXISTS dravio_messages (
        realm_id text NOT NULL, guild_id uuid NOT NULL, sender uuid NOT NULL, nickname text NOT NULL,
        sent_at timestamptz NOT NULL DEFAULT clock_timestamp(), body text NOT NULL,
        preset boolean NOT NULL, message_id uuid NOT NULL DEFAULT gen_random_uuid(),
        FOREIGN KEY (realm_id,guild_id) REFERENCES dravio_guilds ON DELETE CASCADE
      ) PARTITION BY RANGE (sent_at);
      -- A unique index on a partitioned table must include the partition key.
      -- message_id is server-generated, so (realm_id,message_id) stays unique.
      CREATE UNIQUE INDEX IF NOT EXISTS dravio_message_identity ON dravio_messages (realm_id,message_id,sent_at);
      CREATE TABLE IF NOT EXISTS dravio_chat_blocks (
        realm_id text NOT NULL, actor uuid NOT NULL, target uuid NOT NULL,
        PRIMARY KEY (realm_id,actor,target), CHECK(actor<>target),
        FOREIGN KEY (realm_id,actor) REFERENCES dravio_profiles,
        FOREIGN KEY (realm_id,target) REFERENCES dravio_profiles
      );
      CREATE TABLE IF NOT EXISTS dravio_chat_reports (
        realm_id text NOT NULL, reporter uuid NOT NULL, message_id uuid NOT NULL,
        target uuid NOT NULL, body text NOT NULL,
        created_at timestamptz NOT NULL DEFAULT clock_timestamp(),
        PRIMARY KEY (realm_id,reporter,message_id),
        FOREIGN KEY (realm_id,reporter) REFERENCES dravio_profiles,
        FOREIGN KEY (realm_id,target) REFERENCES dravio_profiles
      );
      CREATE INDEX IF NOT EXISTS dravio_chat_report_expiry ON dravio_chat_reports(realm_id,created_at);
      CREATE INDEX IF NOT EXISTS dravio_messages_channel ON dravio_messages (realm_id,guild_id,sent_at DESC);
      CREATE INDEX IF NOT EXISTS dravio_messages_sender ON dravio_messages (realm_id,sender,sent_at DESC);
      CREATE INDEX IF NOT EXISTS dravio_messages_expiry ON dravio_messages (realm_id,sent_at);
      CREATE TABLE IF NOT EXISTS dravio_rallies (
        realm_id text NOT NULL, guild_id uuid NOT NULL, raid_id uuid NOT NULL,
        ends_at timestamptz NOT NULL DEFAULT clock_timestamp() + interval '60 seconds',
        result text, PRIMARY KEY (realm_id,raid_id),
        FOREIGN KEY (realm_id,guild_id) REFERENCES dravio_guilds ON DELETE CASCADE
      );
      CREATE UNIQUE INDEX IF NOT EXISTS dravio_rally_active
        ON dravio_rallies (realm_id,guild_id) WHERE result IS NULL;
      CREATE INDEX IF NOT EXISTS dravio_rally_recent ON dravio_rallies (realm_id,guild_id,ends_at DESC);
      CREATE INDEX IF NOT EXISTS dravio_rally_expiry ON dravio_rallies (realm_id,ends_at) WHERE result IS NOT NULL;
      CREATE TABLE IF NOT EXISTS dravio_raid_teams (
        realm_id text NOT NULL, raid_id uuid NOT NULL, account_id uuid NOT NULL,
        power integer NOT NULL CHECK (power > 0),
        PRIMARY KEY (realm_id,raid_id,account_id),
        FOREIGN KEY (realm_id,raid_id) REFERENCES dravio_rallies ON DELETE CASCADE
      );
      -- A compact report per resolved raid, not one copied log per participant.
      -- Independent of mutable guild membership/disbandment; no names or chat.
      CREATE TABLE IF NOT EXISTS dravio_rally_reports (
        realm_id text NOT NULL REFERENCES dravio_realms, report_id uuid NOT NULL,
        resolved_at timestamptz NOT NULL DEFAULT clock_timestamp(),
        win boolean NOT NULL, turns smallint NOT NULL CHECK(turns BETWEEN 0 AND 5),
        hp smallint NOT NULL CHECK(hp BETWEEN 0 AND 2250),
        teams smallint NOT NULL CHECK(teams BETWEEN 0 AND 30),
        PRIMARY KEY(realm_id,report_id)
      );
      CREATE INDEX IF NOT EXISTS dravio_rally_report_expiry ON dravio_rally_reports(realm_id,resolved_at);
      CREATE TABLE IF NOT EXISTS dravio_rally_report_refs (
        realm_id text NOT NULL, report_id uuid NOT NULL, account_id uuid NOT NULL,
        resolved_at timestamptz NOT NULL,
        PRIMARY KEY(realm_id,report_id,account_id),
        FOREIGN KEY(realm_id,report_id) REFERENCES dravio_rally_reports ON DELETE CASCADE,
        FOREIGN KEY(realm_id,account_id) REFERENCES dravio_profiles
      );
      CREATE INDEX IF NOT EXISTS dravio_rally_report_account ON dravio_rally_report_refs(realm_id,account_id,resolved_at DESC,report_id)`);
    await initializeGovernance(db,realmId,governance);
    for (const table of ['dravio_guild_log', 'dravio_messages']) await ensurePartitions(db, table);
    await adoptLegacy(db, 'dravio_guild_log', legacyLog);
    await adoptLegacy(db, 'dravio_messages', legacyMessages);
  }, { advisory: [93421, 2] });
  // Foreign keys need an index on the referencing side (ddl-lint.mjs). These
  // tables already hold rows in running realms, so build without a write lock.
  await createIndexConcurrently(pool, 'dravio_chat_blocks_target', 'ON dravio_chat_blocks (realm_id,target)');
  await createIndexConcurrently(pool, 'dravio_chat_reports_target', 'ON dravio_chat_reports (realm_id,target)');
  if (contest) await createIndexConcurrently(pool, 'dravio_beacon_teams_account', 'ON dravio_beacon_teams (realm_id,account_id)');
}

async function ensureOwner(db, realmId, fence) {
  const valid = await db.query('SELECT 1 FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE',
    [realmId, fence]);
  if (!valid.rowCount) deny('Phiên máy chủ đã hết hạn.');
}

// These are closed test realms, without a production archive. A bounded
// batch in the background prevents a long outage from blocking fresh sends.
async function prune(pool, realmId, fence, contest, governance) {
  await transaction(pool, async db => {
    await ensureOwner(db, realmId, fence);
    if(governance)await govLock(db,realmId);
    if (contest) await pruneContest(db, realmId);
    await db.query(`DELETE FROM dravio_chat_reports WHERE ctid IN (
      SELECT ctid FROM dravio_chat_reports WHERE realm_id=$1 AND created_at<now()-interval '30 days'
      ORDER BY created_at LIMIT 1000 FOR UPDATE SKIP LOCKED)`, [realmId]);
    await db.query(`DELETE FROM dravio_rally_reports WHERE realm_id=$1 AND report_id IN (
      SELECT report_id FROM dravio_rally_reports WHERE realm_id=$1
        AND resolved_at<=now()-interval '14 days' ORDER BY resolved_at LIMIT 1000 FOR UPDATE SKIP LOCKED)`,[realmId]);
    await db.query(`DELETE FROM dravio_rallies WHERE realm_id=$1 AND raid_id IN (
      SELECT raid_id FROM dravio_rallies WHERE realm_id=$1 AND result IS NOT NULL
        AND ends_at<now()-interval '30 days' ORDER BY ends_at LIMIT 100 FOR UPDATE SKIP LOCKED)`, [realmId]);
  });
  // Chat and guild log leave by whole-day DROP (partitions.mjs), not DELETE.
  await maintainPartitions(pool).catch(e => process.stderr.write('Realm partition pass deferred: ' + e.message + '\n'));
}

// One statement gives one MVCC snapshot, including the membership check.
// Guild IDs are public within a realm. Chat history starts at admission.
const view = `
  WITH me AS (
    SELECT guild_id, joined_at, GREATEST(joined_at, chat_read_at) AS read_at
    FROM dravio_members WHERE realm_id=$1 AND account_id=$2
  ), mine AS (
    SELECT guild_id,name FROM dravio_guilds WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM me)
  ), recent AS (
    SELECT * FROM dravio_rallies WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM mine)
    ORDER BY ends_at DESC LIMIT 1
  )
  SELECT
    COALESCE((SELECT guild_id::text FROM mine),'') AS "guildId",
    COALESCE((SELECT name FROM mine),'') AS "guildName",
    COALESCE((SELECT json_agg(g) FROM (
      SELECT g.guild_id AS id, g.name, count(m.account_id)::int AS count
      FROM dravio_guilds g JOIN dravio_members m USING (realm_id,guild_id)
      WHERE realm_id=$1 AND (NOT g.dormant AND g.disband_at IS NULL OR g.guild_id=(SELECT guild_id FROM mine)) GROUP BY g.guild_id,g.name
      ORDER BY (g.guild_id=(SELECT guild_id FROM mine)) DESC, g.name LIMIT 50
    ) g),'[]') AS guilds,
    COALESCE((SELECT json_agg(json_build_object('id',account_id,'name',nickname) ORDER BY joined_at)
      FROM dravio_members WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM mine)),'[]') AS members,
    COALESCE((SELECT json_agg(json_build_object('name',nickname,'action',action,
      'at',floor(extract(epoch FROM at))) ORDER BY at DESC,event_id)
      FROM (SELECT nickname,action,at,event_id FROM dravio_guild_log
        WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM mine)
          AND at >= (SELECT joined_at FROM me) AND at>now()-interval '30 days'
        ORDER BY at DESC,event_id LIMIT 12) logs),'[]') AS "guildLog",
    COALESCE((SELECT json_agg(target ORDER BY target) FROM dravio_chat_blocks
      WHERE realm_id=$1 AND actor=$2),'[]') AS blocked,
    COALESCE((SELECT json_agg(json_build_object('id',message_id,'sender',sender,'name',nickname,'text',body,
      'at',floor(extract(epoch FROM sent_at))) ORDER BY sent_at)
      FROM (SELECT message_id,sender,nickname,body,sent_at FROM dravio_messages
        WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM mine)
          AND sent_at >= (SELECT joined_at FROM me) AND sent_at > now()-interval '30 days'
          AND NOT EXISTS (SELECT 1 FROM dravio_chat_blocks b WHERE b.realm_id=$1 AND b.actor=$2 AND b.target=sender)
          AND (preset OR $3) ORDER BY sent_at DESC LIMIT 30) c),'[]') AS chat,
    (SELECT count(*)::int FROM (SELECT 1 FROM dravio_messages
        WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM mine) AND sender<>$2
          AND sent_at > (SELECT read_at FROM me) AND sent_at > now()-interval '30 days'
          AND NOT EXISTS (SELECT 1 FROM dravio_chat_blocks b WHERE b.realm_id=$1 AND b.actor=$2 AND b.target=sender)
          AND (preset OR $3) LIMIT ${UNREAD_CAP}) u) AS unread,
    COALESCE((SELECT json_agg(report ORDER BY report.at DESC,report.id)
      FROM (SELECT r.report_id AS id,floor(extract(epoch FROM r.resolved_at)) AS at,
          r.win,r.turns,r.hp,r.teams
        FROM dravio_rally_report_refs f JOIN dravio_rally_reports r USING(realm_id,report_id)
        WHERE f.realm_id=$1 AND f.account_id=$2 AND f.resolved_at>now()-interval '14 days'
          AND r.resolved_at>now()-interval '14 days'
        ORDER BY f.resolved_at DESC,f.report_id LIMIT 10) report),'[]') AS "rallyReports",
    (SELECT json_build_object('id',r.raid_id,'endsAt',ceil(extract(epoch FROM r.ends_at)),
      'finished',r.result IS NOT NULL,'result',COALESCE(r.result,''),
      'count',count(t.account_id),'joined',COALESCE(bool_or(t.account_id=$2),false))
      FROM recent r LEFT JOIN dravio_raid_teams t USING (realm_id,raid_id)
      GROUP BY r.raid_id,r.ends_at,r.result) AS rally
  FROM dravio_realms WHERE realm_id=$1 AND fence=$4`;

async function joinGuild(db, realm, actor, name, cmd, member, governance) {
  if (member.guild_id) deny('Bạn đã ở trong một liên minh.');
  if (member.wait) deny('Cần chờ 24 giờ kể từ khi rời liên minh.');
  let gid = cmd.id;
  if (cmd.op === 'create') {
    const label = cleanText(cmd.name, { guild: true });
    gid = randomUUID();
    const created = await db.query(`INSERT INTO dravio_guilds (realm_id,guild_id,name,name_key)
      VALUES ($1,$2,$3,$4) ON CONFLICT DO NOTHING`, [realm, gid, label, fold(label)]);
    if (!created.rowCount) deny('Tên liên minh đã được sử dụng.');
  } else {
    if (typeof gid !== 'string' || !uuid.test(gid)) deny('Không tìm thấy liên minh.');
    await lockGuild(db, realm, gid);
    if(governance&&!(await db.query('SELECT 1 FROM dravio_guilds WHERE realm_id=$1 AND guild_id=$2 AND NOT dormant AND disband_at IS NULL',[realm,gid])).rowCount)deny('Liên minh không tuyển thành viên.');
    const seats = await db.query('SELECT count(*) AS n FROM dravio_members WHERE realm_id=$1 AND guild_id=$2',
      [realm, gid]);
    if (Number(seats.rows[0].n) >= 30) deny('Liên minh đã đủ 30 thành viên.');
  }
  await db.query(`UPDATE dravio_members SET guild_id=$3, nickname=$4, joined_at=clock_timestamp(), rejoin_at=NULL,
    rank=$5,perm_mask=0,promoted_at=NULL WHERE realm_id=$1 AND account_id=$2`, [realm, actor, gid, name,governance&&cmd.op==='create'?5:1]);
  await db.query(`INSERT INTO dravio_guild_log(realm_id,guild_id,actor,nickname,action)
    VALUES($1,$2,$3,$4,$5)`,[realm,gid,actor,name,cmd.op]);
}

async function lockGuild(db, realm, gid) {
  const found = await db.query('SELECT 1 FROM dravio_guilds WHERE realm_id=$1 AND guild_id=$2 FOR UPDATE',
    [realm, gid]);
  if (!found.rowCount) deny('Không tìm thấy liên minh.');
}

async function sendMessage(db, realm, actor, gid, name, text) {
  const limits = await db.query(`
    SELECT count(*) FILTER (WHERE sent_at>clock_timestamp()-interval '5 seconds')>0 OR
           count(*) FILTER (WHERE sent_at>clock_timestamp()-interval '10 seconds')>=3 OR
           count(*) FILTER (WHERE sent_at>clock_timestamp()-interval '30 seconds')>=6 OR
           count(*) FILTER (WHERE sent_at>clock_timestamp()-interval '60 seconds' AND body=$3)>=2 OR
           count(*)>=20 AS blocked
    FROM dravio_messages WHERE realm_id=$1 AND sender=$2
      AND sent_at>clock_timestamp()-interval '10 minutes'`, [realm, actor, text]);
  if (limits.rows[0].blocked) deny('Tin nhắn quá nhanh hoặc lặp lại. Vui lòng chờ.');
  await db.query(`INSERT INTO dravio_messages (realm_id,guild_id,sender,nickname,body,preset)
    VALUES ($1,$2,$3,$4,$5,$6)`, [realm, gid, actor, name, text, presets.has(text)]);
}

async function raid(db, realm, actor, gid, cmd, power) {
  const active = (await db.query(`SELECT raid_id, ends_at<=clock_timestamp() AS due FROM dravio_rallies
    WHERE realm_id=$1 AND guild_id=$2 AND result IS NULL`, [realm, gid])).rows[0];
  let rid = active?.raid_id;
  if (cmd.op === 'rally') {
    if (active) deny('Đã có đợt tập kết. Hãy tham gia hoặc xem kết quả.');
    rid = randomUUID();
    await db.query('INSERT INTO dravio_rallies (realm_id,guild_id,raid_id) VALUES ($1,$2,$3)',
      [realm, gid, rid]);
  } else if (!active || rid !== cmd.id) deny('Đợt tập kết không còn hiệu lực.');
  if (cmd.op === 'resolve') {
    if (!active.due) deny('Chưa đến giờ xuất kích.');
    const teams = await db.query('SELECT power FROM dravio_raid_teams WHERE realm_id=$1 AND raid_id=$2',
      [realm, rid]);
    const outcome=raidOutcome(teams.rows.map(t=>t.power));
    // Same fenced, guild-locked transaction as resolution. No orphan report,
    // duplicate recipient, or client-controlled outcome. Existing result is
    // a short compatibility projection, not another full battle payload.
    await db.query('UPDATE dravio_rallies SET result=$3 WHERE realm_id=$1 AND raid_id=$2',
      [realm,rid,outcomeText(outcome)]);
    await db.query(`INSERT INTO dravio_rally_reports(realm_id,report_id,win,turns,hp,teams,guild_id)
      VALUES($1,$2,$3,$4,$5,$6,$7)`,[realm,rid,outcome.win,outcome.turns,outcome.hp,teams.rowCount,gid]);
    await db.query(`INSERT INTO dravio_rally_report_refs(realm_id,report_id,account_id,resolved_at)
      SELECT t.realm_id,t.raid_id,t.account_id,r.resolved_at FROM dravio_raid_teams t
      JOIN dravio_rally_reports r ON r.realm_id=t.realm_id AND r.report_id=t.raid_id
      WHERE t.realm_id=$1 AND t.raid_id=$2`,[realm,rid]);
    return;
  }
  if (active?.due) deny('Đã hết thời gian tập kết.');
  if (!Number.isSafeInteger(power) || power < 1 || power > 2147483647)
    deny('Cần có rồng sẵn sàng chiến đấu.');
  // Retrying support cannot resample the team's attack or count it twice.
  await db.query(`INSERT INTO dravio_raid_teams (realm_id,raid_id,account_id,power)
    VALUES ($1,$2,$3,$4) ON CONFLICT DO NOTHING`, [realm, rid, actor, power]);
}

export async function createAllianceService({ pool, redis, realmId, notify, profile, fence, contest = process.env.DRAVIO_REALM_CONTEST === '1',
  schedule = process.env.DRAVIO_REALM_CONTEST_SCHEDULE ?? 'continuous',
  governance = process.env.DRAVIO_REALM_GOVERNANCE === '1', online = () => [] }) {
  const freeChat = process.env.DRAVIO_REALM_CHAT === 'private';
  const topic = realmKey(realmId, 'guild', 'changed');
  validateSchedule(schedule);
  if (!contest && schedule !== 'continuous') throw Error('Timetable requires the existing contest gate');
  await initialize(pool, contest, realmId, schedule, governance);
  await prune(pool, realmId, fence, contest, governance);
  const sub = redis.duplicate();
  sub.on('error', () => {}); // Short interruptions are recovered on the next snapshot.
  await sub.connect();
  try { await sub.subscribe(topic, () => notify()); }
  catch (e) { sub.destroy(); throw e; }
  async function invalidate(){
    if(redis.isReady)await redis.publish(topic,'1').catch(()=>notify());
    else notify();
  }
  // Internal worker hook only. Every operation shares the fenced lock.
  async function governanceTick() {
    if(!governance)return;
    const changed=await transaction(pool,async db=>{
      await ensureOwner(db,realmId,fence);
      await govLock(db,realmId);
      return sweepGovernance(db,realmId,online());
    });
    if(changed)await invalidate();
  }
  async function observe(id,power){
    if(!governance)return;
    const changed=await transaction(pool,async db=>{
      await ensureOwner(db,realmId,fence);
      await govLock(db,realmId);
      await recordPresence(db,realmId,[{id,power}]);
      // A real returning worker revives dormant guild immediately.
      const w=await db.query(`UPDATE dravio_guilds g SET dormant=false FROM dravio_members m
        WHERE g.realm_id=$1 AND g.realm_id=m.realm_id AND m.guild_id=g.guild_id AND m.account_id=$2 AND g.dormant
        RETURNING g.guild_id`,[realmId,id]);
      for(const row of w.rows)await recordAudit(db,realmId,row.guild_id,null,null,'wake');
      return w.rowCount;
    });
    if(changed)await invalidate();
  }
  let cleaning;
  const cleanup = setInterval(() => {
    if (!cleaning) cleaning=prune(pool,realmId,fence,contest,governance).then(governanceTick).catch(() => {
      process.stderr.write('Realm alliance retention pass deferred.\n');
    }).finally(()=>{ cleaning=null; });
  },60000);
  cleanup.unref();

  async function snapshot(id) {
    const p = profile(id);
    if (!p || !(p.hq >= 5))
      return { guildId: '', guildName: '', guilds: [], members: [], chat: [], unread: 0, guildLog: [], blocked: [], rallyReports: [], rally: null, freeChat: false };
    async function read(db){
      const result=await db.query(view,[realmId,id,freeChat,fence]);
      if(!result.rowCount)deny('Phiên máy chủ đã hết hạn.');
      return {...result.rows[0],...(governance?await governanceView(db,realmId,id,fence):{}),
        freeChat,contest:contest?await contestView(db,realmId,id,fence,schedule):null};
    }
    if(!governance)return read(pool);
    const db=await pool.connect();
    try{
      await db.query('BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY');
      const result=await read(db);
      await db.query('COMMIT');
      return result;
    }catch(e){await db.query('ROLLBACK').catch(()=>{});throw e;}
    finally{db.release();}
  }

  async function action(id, command) {
    await transaction(pool, async db => {
      // Lock order is always host fence, member, then guild. Two joins racing
      // for seat 30 and two commands by one account serialize independently.
      await ensureOwner(db, realmId, fence);
      if(governance)await govLock(db,realmId);
      const keys = [realmId, id];
      await db.query(`INSERT INTO dravio_members (realm_id,account_id) VALUES ($1,$2)
        ON CONFLICT DO NOTHING`, keys);
      const member = (await db.query(`SELECT *, rejoin_at>clock_timestamp() AS wait,
        promoted_at<=clock_timestamp()-interval '48 hours' AS "probationDone" FROM dravio_members WHERE realm_id=$1 AND account_id=$2 FOR UPDATE`, keys)).rows[0];
      const p = profile(id);
      if (!p || !(p.hq >= 5)) deny('Liên minh mở từ Nhà chính cấp 5.');
      const name = nickname(p.name);
      const op = command?.op;
      let replay;
      if(govOps.has(op)){
        if(!governance)deny('Quản trị liên minh chưa được bật.');
        replay=await replayGov(db,realmId,id,command);
        if(replay.done)return;
      }
      if(governance)await recordPresence(db,realmId,[{id,power:p.power}]);
      if (op === 'create' || op === 'join')
        return joinGuild(db, realmId, id, name, command, member, governance);
      if (op === 'unblock') {
        if (typeof command.id !== 'string' || !uuid.test(command.id)) deny('Người chơi không hợp lệ.');
        await db.query('DELETE FROM dravio_chat_blocks WHERE realm_id=$1 AND actor=$2 AND target=$3',
          [...keys, command.id]);
        return;
      }
      const gid = member.guild_id;
      if (!gid) deny('Bạn chưa tham gia liên minh.');
      await lockGuild(db, realmId, gid);
      if(replay)return govAction(db,realmId,gid,member,command,replay.fingerprint);
      if (op === 'leave') {
        if(governance&&member.rank===5&&(await db.query(
          'SELECT 1 FROM dravio_members WHERE realm_id=$1 AND guild_id=$2 AND account_id<>$3 LIMIT 1',[realmId,gid,id])).rowCount)
          deny('Bang chủ cần chuyển quyền trước khi rời.');

        // Write the event in the very same transaction as membership change.
        // Keep the bounded retention log of a disbanded guild for operators.
        await db.query(`INSERT INTO dravio_guild_log(realm_id,guild_id,actor,nickname,action)
          VALUES($1,$2,$3,$4,'leave')`,[realmId,gid,id,name]);
        // Release a pending seat. Finalized raid teams stay immutable.
        await removeMember(db,realmId,gid,id);
        await db.query(`DELETE FROM dravio_guilds WHERE realm_id=$1 AND guild_id=$2 AND NOT EXISTS
          (SELECT 1 FROM dravio_members WHERE realm_id=$1 AND guild_id=$2)`, [realmId, gid]);
      } else if (op === 'block') {
        if (typeof command.id !== 'string' || !uuid.test(command.id) || command.id === id)
          deny('Người chơi không hợp lệ.');
        const visible = await db.query('SELECT 1 FROM dravio_members WHERE realm_id=$1 AND guild_id=$2 AND account_id=$3',
          [realmId, gid, command.id]);
        if (!visible.rowCount) deny('Người chơi không thuộc liên minh.');
        const already = await db.query('SELECT 1 FROM dravio_chat_blocks WHERE realm_id=$1 AND actor=$2 AND target=$3',
          [...keys, command.id]);
        if (already.rowCount) return;
        const count = await db.query('SELECT count(*)::int AS n FROM dravio_chat_blocks WHERE realm_id=$1 AND actor=$2', keys);
        if (count.rows[0].n >= 100) deny('Danh sách chặn đã đầy.');
        await db.query('INSERT INTO dravio_chat_blocks (realm_id,actor,target) VALUES ($1,$2,$3) ON CONFLICT DO NOTHING',
          [...keys, command.id]);
      } else if (op === 'report') {
        if (typeof command.id !== 'string' || !uuid.test(command.id)) deny('Tin nhắn không hợp lệ.');
        // Capture the actual visible message, never client-supplied body or target.
        const existing = await db.query('SELECT 1 FROM dravio_chat_reports WHERE realm_id=$1 AND reporter=$2 AND message_id=$3',
          [...keys, command.id]);
        if (existing.rowCount) return;
        const reports = await db.query(`SELECT count(*)::int AS n FROM dravio_chat_reports
          WHERE realm_id=$1 AND reporter=$2 AND created_at>now()-interval '24 hours'`, keys);
        if (reports.rows[0].n >= 10) deny('Đã đạt giới hạn báo cáo hôm nay.');
        const recorded = await db.query(`INSERT INTO dravio_chat_reports (realm_id,reporter,message_id,target,body)
          SELECT m.realm_id,$2,m.message_id,m.sender,m.body FROM dravio_messages m
          JOIN dravio_members a ON a.realm_id=m.realm_id AND a.account_id=$2
          WHERE m.realm_id=$1 AND m.message_id=$3 AND m.guild_id=a.guild_id AND m.sender<>$2
            AND m.sent_at>=a.joined_at AND m.sent_at>now()-interval '30 days'
            AND (m.preset OR $4)
            AND NOT EXISTS (SELECT 1 FROM dravio_chat_blocks b WHERE b.realm_id=$1 AND b.actor=$2 AND b.target=m.sender)
          ON CONFLICT DO NOTHING`, [...keys, command.id, freeChat]);
        if (!recorded.rowCount) deny('Không tìm thấy tin nhắn có thể báo cáo.');
      } else if (op === 'chat') {
        await sendMessage(db, realmId, id, gid, name, cleanText(command.text, { freeChat }));
      } else if (op === 'beacon' && contest) {
        await contribute(db, realmId, id, gid, command.id, p.power, schedule);
      } else if (op === 'rally' || op === 'support' || op === 'resolve') {
        if(governance&&op==='rally'){
          if(!canRally(member))deny('Cần quyền phát động tập kết.');
          if((await db.query('SELECT 1 FROM dravio_guilds WHERE realm_id=$1 AND guild_id=$2 AND disband_at IS NOT NULL',[realmId,gid])).rowCount)
            deny('Liên minh đang chờ giải tán.');
        }
        await raid(db, realmId, id, gid, command, p.power);
      } else deny('Thao tác không hợp lệ.');
    });
    // Invalidate only after commit. No names, IDs or chat contents on Redis.
    await invalidate();
  }
  // One fenced statement, no guild lock and no broadcast: only the reader's
  // own row moves, and only forward to a message visible to them.
  async function markRead(id, messageId) {
    if (typeof messageId !== 'string' || !uuid.test(messageId)) deny('Tin nhắn không hợp lệ.');
    await pool.query(`UPDATE dravio_members a SET chat_read_at=m.sent_at
      FROM dravio_messages m
      WHERE a.realm_id=$1 AND a.account_id=$2 AND m.realm_id=$1 AND m.message_id=$3
        AND m.guild_id=a.guild_id AND m.sent_at>=a.joined_at AND m.sent_at>now()-interval '30 days'
        AND m.sent_at>COALESCE(a.chat_read_at,'-infinity')
        AND EXISTS (SELECT 1 FROM dravio_realms WHERE realm_id=$1 AND fence=$4)`,
      [realmId, id, messageId, fence]);
  }
  return { snapshot, action, markRead, observe, governanceTick, async close() {
    clearInterval(cleanup);
    await cleaning;
    if (sub.isOpen) sub.destroy();
  } };
}
