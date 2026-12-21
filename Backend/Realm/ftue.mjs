import { ensureSchema } from './schema.mjs';
// Closed-realm first-observed funnel, not installs or device tracking.
// Only durable worker projections are accepted; never accept client events.
const milestones = ['intro','hatch','harvest','tutorial','hq3','coreTended'];
export async function ensureFtue(pool) {
  await ensureSchema(pool, `CREATE TABLE IF NOT EXISTS dravio_ftue (
    realm_id text NOT NULL, account_id uuid NOT NULL, first_at timestamptz NOT NULL DEFAULT clock_timestamp(),
    eligible boolean NOT NULL,
    intro boolean NOT NULL DEFAULT false, hatch boolean NOT NULL DEFAULT false,
    harvest boolean NOT NULL DEFAULT false, tutorial boolean NOT NULL DEFAULT false,
    hq3 boolean NOT NULL DEFAULT false, core_tended boolean NOT NULL DEFAULT false,
    PRIMARY KEY(realm_id,account_id), FOREIGN KEY(realm_id,account_id) REFERENCES dravio_profiles
  )`);
}
export async function observeFtue(pool, realm, fence, id, state) {
  if (!state || typeof state.newTutorial !== 'boolean' || milestones.some(k => typeof state[k] !== 'boolean'))
    return;
  // Preserve the first encounter, exclude already-progressed imports, never
  // count retries or late milestones. Fence prevents a stale host recording.
  await pool.query(`INSERT INTO dravio_ftue AS f
    (realm_id,account_id,eligible,intro,hatch,harvest,tutorial,hq3,core_tended)
    SELECT realm_id,$3,$4,$5,$6,$7,$8,$9,$10 FROM dravio_realms
    WHERE realm_id=$1 AND fence=$2
    ON CONFLICT(realm_id,account_id) DO UPDATE SET
      intro=f.intro OR excluded.intro, hatch=f.hatch OR excluded.hatch,
      harvest=f.harvest OR excluded.harvest, tutorial=f.tutorial OR excluded.tutorial,
      hq3=f.hq3 OR excluded.hq3, core_tended=f.core_tended OR excluded.core_tended
    WHERE f.eligible AND clock_timestamp()<f.first_at+interval '30 minutes'
      AND (NOT f.intro AND excluded.intro OR NOT f.hatch AND excluded.hatch
      OR NOT f.harvest AND excluded.harvest OR NOT f.tutorial AND excluded.tutorial
      OR NOT f.hq3 AND excluded.hq3 OR NOT f.core_tended AND excluded.core_tended)`,
    [realm,fence,id,state.newTutorial,...milestones.map(k=>state[k])]);
}
export async function ftueSummary(db, realm) {
  // Report only matured cohorts (full 30-minute opportunity), last 30 days.
  const { rows } = await db.query(`SELECT count(*)::int AS opened,
    count(*) FILTER(WHERE intro)::int AS intro,
    count(*) FILTER(WHERE hatch)::int AS hatch,
    count(*) FILTER(WHERE harvest)::int AS harvest,
    count(*) FILTER(WHERE tutorial)::int AS tutorial,
    count(*) FILTER(WHERE hq3)::int AS hq3,
    count(*) FILTER(WHERE core_tended)::int AS "coreTended"
    FROM dravio_ftue WHERE realm_id=$1 AND eligible
      AND first_at BETWEEN now()-interval '30 days' AND now()-interval '30 minutes'`, [realm]);
  return rows[0];
}
