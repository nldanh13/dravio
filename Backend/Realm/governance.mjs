import { applySchema } from './schema.mjs';
// Invitation-only governance. No territory, assets, paid items or production
// gate changes. All mutators run under the existing host fence AND a common
// realm transaction lock (small closed realms; shard/guild-lock before scale).
const uuid=/^[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}$/;
const req=/^[a-f0-9]{32}$/;
export const KICK=1, RALLY=2, OFFICER=KICK|RALLY;
export const govOps=new Set(['set_rank','set_mask','kick','transfer','disband','cancel_disband']);
function denied(code,message){
  throw Object.assign(Error(message),{publicMessage:message,publicCode:code});
}
const deny=(text='Không có quyền quản trị.')=>denied('ERR_ALLIANCE_PERMISSION',text);
export async function govLock(db,realm){
  await db.query('SELECT pg_advisory_xact_lock(93423,hashtext($1))',[realm]);
}
export async function initializeGovernance(db,realm,enabled){
  await applySchema(db, `
    ALTER TABLE dravio_members ADD COLUMN IF NOT EXISTS rank smallint NOT NULL DEFAULT 1 CHECK(rank BETWEEN 1 AND 5);
    ALTER TABLE dravio_members ADD COLUMN IF NOT EXISTS promoted_at timestamptz;
    ALTER TABLE dravio_members ADD COLUMN IF NOT EXISTS perm_mask smallint NOT NULL DEFAULT 0 CHECK(perm_mask BETWEEN 0 AND 3);
    ALTER TABLE dravio_guilds ADD COLUMN IF NOT EXISTS disband_at timestamptz;
    ALTER TABLE dravio_guilds ADD COLUMN IF NOT EXISTS dormant boolean NOT NULL DEFAULT false;
    ALTER TABLE dravio_rally_reports ADD COLUMN IF NOT EXISTS guild_id uuid;
    CREATE TABLE IF NOT EXISTS dravio_governed_realms (
      realm_id text PRIMARY KEY REFERENCES dravio_realms
    );
    CREATE UNIQUE INDEX IF NOT EXISTS dravio_gov_unique_leader ON dravio_members(realm_id,guild_id) WHERE rank=5 AND guild_id IS NOT NULL;
    CREATE TABLE IF NOT EXISTS dravio_gov_presence (
      realm_id text NOT NULL, account_id uuid NOT NULL, seen_at timestamptz NOT NULL,
      power integer NOT NULL CHECK(power>=0), PRIMARY KEY(realm_id,account_id),
      FOREIGN KEY(realm_id,account_id) REFERENCES dravio_profiles
    );
    CREATE TABLE IF NOT EXISTS dravio_gov_audit (
      realm_id text NOT NULL REFERENCES dravio_realms,guild_id uuid NOT NULL,
      event_id uuid NOT NULL DEFAULT gen_random_uuid(),actor_id uuid, actor_name text,
      target_id uuid,target_name text,action text NOT NULL, detail integer,
      request_id text, fingerprint text, at timestamptz NOT NULL DEFAULT clock_timestamp(),
      PRIMARY KEY(realm_id,event_id), UNIQUE(realm_id,actor_id,request_id),
      CHECK(action IN ('set_rank','set_mask','kick','transfer','disband','cancel_disband','auto_successor','dormant','wake','disband_done')),
      CHECK((request_id IS NULL)=(fingerprint IS NULL)),
      CHECK(request_id IS NULL OR request_id ~ '^[a-f0-9]{32}$')
    );
    CREATE INDEX IF NOT EXISTS dravio_gov_audit_time ON dravio_gov_audit(realm_id,guild_id,at DESC);
    CREATE INDEX IF NOT EXISTS dravio_gov_kick_actor ON dravio_gov_audit(realm_id,guild_id,actor_id,at) WHERE action='kick' AND detail=4;
    CREATE INDEX IF NOT EXISTS dravio_gov_audit_expiry ON dravio_gov_audit(realm_id,at)
  `);
  const saved=await db.query('SELECT 1 FROM dravio_governed_realms WHERE realm_id=$1',[realm]);
  if(saved.rowCount&&!enabled)throw Error('Governed realm cannot fall back to legacy permissions');
  if(!saved.rowCount&&enabled){
    if((await db.query('SELECT 1 FROM dravio_guilds WHERE realm_id=$1 LIMIT 1',[realm])).rowCount)
      throw Error('Governance requires a new realm or reviewed legacy membership migration');
    await db.query('INSERT INTO dravio_governed_realms VALUES($1)',[realm]);
  }
}
export async function recordPresence(db,realm,entries){
  // Server projection map, never a client-supplied identity or time.
  if(!entries.length)return;
  const ids=entries.map(x=>x.id), powers=entries.map(x=>Number.isSafeInteger(x.power)&&x.power>=0&&x.power<=2147483647?x.power:0);
  await db.query(`INSERT INTO dravio_gov_presence(realm_id,account_id,seen_at,power)
    SELECT $1,x.id,clock_timestamp(),x.power FROM unnest($2::uuid[],$3::int[]) x(id,power)
      JOIN dravio_profiles p ON p.realm_id=$1 AND p.account_id=x.id
    ON CONFLICT(realm_id,account_id) DO UPDATE SET seen_at=excluded.seen_at,power=excluded.power`,[realm,ids,powers]);
}
export async function recordAudit(db,realm,gid,actor,target,action,detail=null,request=null,fingerprint=null){
  await db.query(`INSERT INTO dravio_gov_audit(realm_id,guild_id,actor_id,actor_name,target_id,target_name,action,detail,request_id,fingerprint)
    VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10)`,[realm,gid,actor?.account_id??null,actor?.nickname??null,target?.account_id??null,target?.nickname??null,action,detail,request,fingerprint]);
}
function shape(command){
  const op=command?.op;
  if(!govOps.has(op)||typeof command.requestId!=='string'||!req.test(command.requestId))deny('Yêu cầu không hợp lệ.');
  const needsTarget=['set_rank','set_mask','kick','transfer'].includes(op);
  const key=op==='set_rank'?'rank':op==='set_mask'?'mask':null;
  const needsConfirm=['kick','transfer','disband'].includes(op);
  const keys=['op','requestId',...(needsTarget?['id']:[]),...(key?[key]:[]),...(needsConfirm?['confirmed']:[])];
  if(Object.keys(command).some(k=>!keys.includes(k))||
    (needsTarget&&(typeof command.id!=='string'||!uuid.test(command.id)))||
    (key&&(!Number.isInteger(command[key])||(key==='rank'?(command[key]<1||command[key]>4):(command[key]<0||command[key]>OFFICER))))||
    (needsConfirm&&command.confirmed!==true))deny('Yêu cầu không hợp lệ.');
  return JSON.stringify([op,needsTarget?command.id:null,key?command[key]:null]);
}
export async function replayGov(db,realm,id,command){
  const fingerprint=shape(command);
  const previous=await db.query('SELECT fingerprint FROM dravio_gov_audit WHERE realm_id=$1 AND actor_id=$2 AND request_id=$3',[realm,id,command.requestId]);
  if(previous.rowCount&&previous.rows[0].fingerprint!==fingerprint)
    denied('ERR_REQUEST_CONFLICT','Mã yêu cầu đã dùng.');
  return {done:previous.rowCount>0,fingerprint};
}
export function canRally(member){
  return member.rank===5||(member.rank===4&&(member.perm_mask&RALLY)!==0);
}
export async function removeMember(db,realm,gid,id){
  await db.query(`DELETE FROM dravio_raid_teams t USING dravio_rallies r
    WHERE t.realm_id=$1 AND t.account_id=$2 AND r.guild_id=$3 AND r.realm_id=t.realm_id
      AND r.raid_id=t.raid_id AND r.result IS NULL AND r.ends_at>clock_timestamp()`,[realm,id,gid]);
  await db.query(`UPDATE dravio_members SET guild_id=NULL,nickname=NULL,joined_at=NULL,rank=1,perm_mask=0,promoted_at=NULL,
    rejoin_at=clock_timestamp()+interval '24 hours' WHERE realm_id=$1 AND account_id=$2 AND guild_id=$3`,[realm,id,gid]);
}
async function transfer(db,realm,gid,actor,target){
  // Unique partial index guarantees exactly one R5. Demote then promote in
  // this transaction, invisible until commit. Old R5 re-enters probation.
  await db.query(`UPDATE dravio_members SET rank=4,perm_mask=$4,promoted_at=clock_timestamp()
    WHERE realm_id=$1 AND guild_id=$2 AND account_id=$3 AND rank=5`,[realm,gid,actor.account_id,OFFICER]);
  await db.query(`UPDATE dravio_members SET rank=5,perm_mask=0,promoted_at=clock_timestamp()
    WHERE realm_id=$1 AND guild_id=$2 AND account_id=$3`,[realm,gid,target.account_id]);
  // A new leader must explicitly re-request any disband.
  await db.query('UPDATE dravio_guilds SET disband_at=NULL,dormant=false WHERE realm_id=$1 AND guild_id=$2',[realm,gid]);
}
export async function govAction(db,realm,gid,member,command,fingerprint){
  const op=command.op, leader=member.rank===5;
  let target=null, detail=null;
  if(command.id){
    target=(await db.query(`SELECT *, joined_at<=clock_timestamp()-interval '7 days' AS seasoned
      FROM dravio_members WHERE realm_id=$1 AND guild_id=$2 AND account_id=$3 FOR UPDATE`,[realm,gid,command.id])).rows[0];
    if(!target||target.account_id===member.account_id)deny('Thành viên không hợp lệ.');
  }
  if(op==='kick'){
    if(!leader){
      if(member.rank!==4||!(member.perm_mask&KICK)||target.rank>=4)deny();
      if(!member.probationDone)denied('ERR_PROBATION_ACTIVE','Sĩ quan cần đủ 48 giờ thử việc.');
      const {rows:[q]}=await db.query(`SELECT count(*)::int AS total,count(*) FILTER(WHERE actor_id=$3)::int AS actor
        FROM dravio_gov_audit WHERE realm_id=$1 AND guild_id=$2 AND action='kick' AND detail=4
          AND at>clock_timestamp()-interval '24 hours'`,[realm,gid,member.account_id]);
      if(q.total>=10||q.actor>=3)denied('ERR_DAILY_KICK_QUOTA','Đã đạt hạn mức trục xuất 24 giờ.');
    } else if(target.rank===5)deny();
    detail=member.rank;
    await removeMember(db,realm,gid,target.account_id);
  } else {
    if(!leader)deny();
    if(op==='set_rank'){
      if(target.rank===5||target.rank===command.rank)deny('Cấp bậc không thay đổi.');
      detail=command.rank;
      await db.query(`UPDATE dravio_members SET rank=$4,perm_mask=$5,promoted_at=clock_timestamp()
        WHERE realm_id=$1 AND guild_id=$2 AND account_id=$3`,[realm,gid,target.account_id,detail,detail===4?OFFICER:0]);
    } else if(op==='set_mask'){
      if(target.rank!==4||target.perm_mask===command.mask)deny('Quyền hạn không thay đổi.');
      detail=command.mask;
      await db.query('UPDATE dravio_members SET perm_mask=$4 WHERE realm_id=$1 AND guild_id=$2 AND account_id=$3',[realm,gid,target.account_id,detail]);
    } else if(op==='transfer'){
      if(target.rank!==4||!target.seasoned)deny('Chỉ chuyển quyền cho R4 đã vào bang đủ 7 ngày.');
      await transfer(db,realm,gid,member,target);
    } else if(op==='disband'){
      // A single conservative 72-hour window even for small groups.
      const result=await db.query(`UPDATE dravio_guilds SET disband_at=clock_timestamp()+interval '72 hours'
        WHERE realm_id=$1 AND guild_id=$2 AND disband_at IS NULL`,[realm,gid]);
      if(!result.rowCount)deny('Đã có yêu cầu giải tán.');
    } else if(op==='cancel_disband'){
      const result=await db.query('UPDATE dravio_guilds SET disband_at=NULL WHERE realm_id=$1 AND guild_id=$2 AND disband_at IS NOT NULL',[realm,gid]);
      if(!result.rowCount)deny('Không có yêu cầu giải tán.');
    } else deny();
  }
  await recordAudit(db,realm,gid,member,target,op,detail,command.requestId,fingerprint);
}
export async function governanceView(db,realm,id,fence){
  // One snapshot: authority, personal limits, list projections and sensitive
  // audit never rely on client role. No presence timestamps of other members.
  const {rows:[r]}=await db.query(`WITH me AS (
    SELECT * FROM dravio_members WHERE realm_id=$1 AND account_id=$2 AND guild_id IS NOT NULL
  ), g AS (SELECT * FROM dravio_guilds WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM me)),
  leader AS (SELECT coalesce(p.seen_at,m.joined_at) AS seen FROM dravio_members m LEFT JOIN dravio_gov_presence p USING(realm_id,account_id)
    WHERE m.realm_id=$1 AND m.guild_id=(SELECT guild_id FROM g) AND m.rank=5),
  quotas AS (SELECT count(*)::int total,count(*) FILTER(WHERE a.actor_id=$2)::int personal FROM dravio_gov_audit a
    WHERE a.realm_id=$1 AND a.guild_id=(SELECT guild_id FROM g) AND action='kick' AND detail=4 AND a.at>now()-interval '24 hours')
  SELECT (SELECT json_build_object('enabled',true,'guildId',m.guild_id,'rank',m.rank,'mask',m.perm_mask,
    'probationUntil',CASE WHEN m.rank=4 THEN ceil(extract(epoch FROM m.promoted_at+interval '48 hours')) ELSE 0 END,
    'kicksLeft',greatest(0,3-q.personal),'guildKicksLeft',greatest(0,10-q.total),
    'leaderAway',coalesce((SELECT seen<=now()-interval '5 days' FROM leader),false),
    'disbandAt',coalesce(ceil(extract(epoch FROM g.disband_at)),0),'dormant',g.dormant)
      FROM me m JOIN g USING(guild_id) CROSS JOIN quotas q) AS governance,
    coalesce((SELECT json_agg(json_build_object('id',account_id,'name',nickname,'rank',rank,'mask',perm_mask,
      'probationUntil',CASE WHEN rank=4 THEN ceil(extract(epoch FROM promoted_at+interval '48 hours')) ELSE 0 END,
      'seasoned',joined_at<=now()-interval '7 days')
      ORDER BY rank DESC,joined_at,account_id) FROM dravio_members
      WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM g)),'[]') AS members,
    coalesce((SELECT json_agg(x ORDER BY x.at DESC,x.id) FROM (
      SELECT event_id AS id,actor_name AS actor,target_name AS target,action,detail,
        floor(extract(epoch FROM at)) AS at FROM dravio_gov_audit
      WHERE realm_id=$1 AND guild_id=(SELECT guild_id FROM g) AND (SELECT rank FROM me)>=4
        AND at>now()-interval '30 days' ORDER BY at DESC,event_id LIMIT 20) x),'[]') AS audit
    FROM dravio_realms WHERE realm_id=$1 AND fence=$3`,[realm,id,fence]);
  if(!r)deny('Phiên máy chủ đã hết hạn.');
  return {governance:r.governance??{enabled:true},members:r.members,governanceAudit:r.audit};
}
export async function sweepGovernance(db,realm,online){
  await recordPresence(db,realm,online);
  // Wake dormant guilds if any member really returns; no auto rewards.
  const waking=await db.query(`UPDATE dravio_guilds g SET dormant=false WHERE realm_id=$1 AND dormant=true
    AND EXISTS(SELECT 1 FROM dravio_members m JOIN dravio_gov_presence p USING(realm_id,account_id)
      WHERE m.realm_id=g.realm_id AND m.guild_id=g.guild_id AND p.seen_at>now()-interval '30 days')
    RETURNING guild_id`,[realm]);
  for(const row of waking.rows)await recordAudit(db,realm,row.guild_id,null,null,'wake');
  const due=await db.query(`SELECT guild_id FROM dravio_guilds WHERE realm_id=$1 AND disband_at<=now()
    ORDER BY disband_at LIMIT 100 FOR UPDATE`,[realm]);
  for(const row of due.rows){
    const gid=row.guild_id;
    await recordAudit(db,realm,gid,null,null,'disband_done');
    await db.query(`UPDATE dravio_members SET guild_id=NULL,nickname=NULL,joined_at=NULL,rank=1,perm_mask=0,promoted_at=NULL,
      rejoin_at=clock_timestamp()+interval '24 hours' WHERE realm_id=$1 AND guild_id=$2`,[realm,gid]);
    await db.query('DELETE FROM dravio_guilds WHERE realm_id=$1 AND guild_id=$2',[realm,gid]);
  }
  const candidates=await db.query(`SELECT g.guild_id,leader.account_id,leader.nickname
    FROM dravio_guilds g JOIN dravio_members leader ON leader.realm_id=g.realm_id AND leader.guild_id=g.guild_id AND leader.rank=5
    LEFT JOIN dravio_gov_presence p ON p.realm_id=leader.realm_id AND p.account_id=leader.account_id
    WHERE g.realm_id=$1 AND coalesce(p.seen_at,leader.joined_at)<=now()-interval '7 days'
      AND EXISTS(SELECT 1 FROM dravio_members m JOIN dravio_gov_presence v USING(realm_id,account_id)
        WHERE m.realm_id=g.realm_id AND m.guild_id=g.guild_id AND m.rank<5 AND v.seen_at>now()-interval '72 hours')
    ORDER BY g.guild_id LIMIT 100 FOR UPDATE OF g`,[realm]);
  for(const leader of candidates.rows){
    // Proxy contribution: number of *resolved* closed-realm raids for this
    // guild since joining and within 14 days; no new economic contribution.
    const {rows:[successor]}=await db.query(`SELECT m.account_id,m.nickname FROM dravio_members m
      JOIN dravio_gov_presence p USING(realm_id,account_id)
      WHERE m.realm_id=$1 AND m.guild_id=$2 AND m.rank<5 AND p.seen_at>now()-interval '72 hours'
      ORDER BY m.rank DESC,(SELECT count(*) FROM dravio_rally_report_refs f
        JOIN dravio_rally_reports r USING(realm_id,report_id) WHERE f.realm_id=m.realm_id AND f.account_id=m.account_id
          AND r.guild_id=m.guild_id AND f.resolved_at>=m.joined_at AND f.resolved_at>now()-interval '14 days') DESC,
        m.joined_at ASC,p.power DESC,m.account_id LIMIT 1 FOR UPDATE OF m`,[realm,leader.guild_id]);
    if(successor){
      await transfer(db,realm,leader.guild_id,leader,successor);
      await recordAudit(db,realm,leader.guild_id,null,successor,'auto_successor');
    }
  }
  const dormant=await db.query(`UPDATE dravio_guilds g SET dormant=true WHERE realm_id=$1 AND NOT dormant AND disband_at IS NULL
    AND NOT EXISTS(SELECT 1 FROM dravio_members m LEFT JOIN dravio_gov_presence p USING(realm_id,account_id)
      WHERE m.realm_id=g.realm_id AND m.guild_id=g.guild_id AND coalesce(p.seen_at,m.joined_at)>now()-interval '30 days')
    RETURNING guild_id`,[realm]);
  for(const row of dormant.rows)await recordAudit(db,realm,row.guild_id,null,null,'dormant');
  await db.query(`DELETE FROM dravio_gov_audit WHERE ctid IN(SELECT ctid FROM dravio_gov_audit WHERE realm_id=$1
    AND at<now()-interval '30 days' ORDER BY at LIMIT 1000 FOR UPDATE SKIP LOCKED)`,[realm]);
  await db.query(`DELETE FROM dravio_gov_presence WHERE ctid IN(SELECT p.ctid FROM dravio_gov_presence p
    WHERE p.realm_id=$1 AND p.seen_at<now()-interval '30 days' AND NOT EXISTS(
      SELECT 1 FROM dravio_members m WHERE m.realm_id=p.realm_id AND m.account_id=p.account_id AND m.guild_id IS NOT NULL)
    ORDER BY p.seen_at LIMIT 1000 FOR UPDATE OF p SKIP LOCKED)`,[realm]);
  return waking.rowCount+due.rowCount+candidates.rowCount+dormant.rowCount;
}
