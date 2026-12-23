// Invitations are transient, results durable. No inventory, XP, rank or
// campaign health changes are made by a friendly duel.
import { randomUUID } from 'node:crypto';
import { migrator } from './migrate.mjs';
import { ensureSchema } from './schema.mjs';

export function reject(message) {
  throw Object.assign(Error('Command refused'), { publicMessage: message });
}

// Fixed ordering, integer damage, primary affinity from the same C# catalog
// projection as the campaign. Both formations attack on each round. Alternate
// initiative on ties, seeded by the server's match id, never client input.
export function simulate(id, left, right) {
  const squads = [left, right].map(team => team.map(u => ({ ...u })));
  const health = side => squads[side].reduce((sum, u) => sum + u.hp, 0);
  const frame = () => ({ left: health(0), right: health(1) });
  const rounds = [frame()];
  const initiative = parseInt(id[0], 16) % 2;
  for (let turn = 0; turn < 90 && health(0) && health(1); turn++) {
    for (let step = 0; step < 2; step++) {
      const side = (turn + step + initiative) % 2;
      for (const fighter of squads[side]) {
        if (!fighter.hp) continue;
        const target = squads[1-side].find(u => u.hp > 0);
        if (!target) break;
        const resist = fighter.element === target.element ? 85 : 100;
        const factor = fighter.factors[target.element] ?? 100;
        const base = Math.max(1, Math.round(fighter.atk * 100 / (100 + target.def)));
        const damage = Math.max(1, Math.round(base * (600000 + 40 * factor * resist) / 1000000));
        target.hp = Math.max(0, target.hp - damage);
      }
    }
    rounds.push(frame());
  }
  const difference = health(0) * rounds[0].right - health(1) * rounds[0].left;
  return { rounds, leftWins: difference ? difference > 0 : initiative === 0 };
}

export async function createDuels({pool, realmId, fence, profile, online, battleInputs = null}) {
  await ensureSchema(pool, `CREATE TABLE IF NOT EXISTS dravio_last_duel (
    realm_id text NOT NULL, account_id uuid NOT NULL, replay jsonb NOT NULL,
    PRIMARY KEY(realm_id,account_id), FOREIGN KEY(realm_id,account_id) REFERENCES dravio_profiles)`);
  const requests = new Map(), busy = new Set(), cooldown = new Map();
  function drop(id) {
    const item = requests.get(id);
    if (item) {
      requests.delete(item.from);
      requests.delete(item.to);
    }
    cooldown.delete(id);
  }
  function current(id) {
    const item = requests.get(id);
    if (item && item.expires <= Date.now()) drop(id);
    return requests.get(id);
  }
  function offer(id) {
    const item = current(id);
    return { incoming: item?.to === id ? item.from : '', outgoing: item?.from === id ? item.to : '' };
  }
  async function load(id) {
    const { rows } = await pool.query('SELECT replay FROM dravio_last_duel WHERE realm_id=$1 AND account_id=$2',
      [realmId, id]);
    const stored = rows[0]?.replay;
    if (!stored) return null;
    // Lazy migration: upgrade a 1.0 blob in memory, then write it back once.
    // The compare-and-set never overwrites a newer duel saved meanwhile, and a
    // failed write-back still serves the upgraded view.
    const { value, changed } = migrator.upgrade('duel_replay', stored);
    if (changed) {
      await pool.query(`WITH host AS (SELECT realm_id FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE)
        UPDATE dravio_last_duel d SET replay=$5::jsonb FROM host
        WHERE d.realm_id=host.realm_id AND d.account_id=$3 AND d.replay=$4::jsonb`,
        [realmId, fence, id, stored, value]).catch(() => {});
    }
    return value;
  }
  async function act(id, {op, id: other}) {
    const mine = profile(id), theirs = profile(other);
    if (other === id || !mine || !theirs || !online(other)) reject('Thủ lĩnh đang ngoại tuyến.');
    if (busy.has(id) || busy.has(other)) reject('Đang phân xử một trận khác.');
    const item = current(id);
    if (op === 'decline') {
      if (!item || ![item.from, item.to].includes(other)) reject('Lời mời đã hết hạn.');
      drop(id);
      return;
    }
    if (!mine.power || !theirs.power) reject('Mỗi bên cần ít nhất một rồng sẵn sàng.');
    if (op === 'challenge') {
      if (item || current(other)) reject('Đã có lời mời đang chờ.');
      if (cooldown.get(id) > Date.now()) reject('Hãy đợi một lát trước khi mời lại.');
      const invite = { from: id, to: other, expires: Date.now() + 60000 };
      requests.set(id, invite);
      requests.set(other, invite);
      return;
    }
    if (op !== 'accept' || item?.to !== id || item.from !== other) reject('Lời mời đã hết hạn.');
    drop(id);
    busy.add(id);
    busy.add(other);
    try {
      const match = randomUUID(), at = Math.floor(Date.now() / 1000);
      const { rounds, leftWins } = simulate(match, mine.team, theirs.team);
      const a = migrator.stamp('duel_replay', { id: match, enemy: theirs.name, win: leftWins, rounds, at });
      const b = migrator.stamp('duel_replay', { id: match, enemy: mine.name, win: !leftWins, at,
        rounds: rounds.map(({ left, right }) => ({ left: right, right: left })) });
      // One fenced SQL statement replaces both private, mirrored views.
      const result = await pool.query(`WITH host AS (
          SELECT realm_id FROM dravio_realms WHERE realm_id=$1 AND fence=$2 FOR SHARE
        ) INSERT INTO dravio_last_duel (realm_id, account_id, replay)
          SELECT realm_id, player, log FROM host CROSS JOIN
          (VALUES ($3::uuid, $4::jsonb), ($5::uuid, $6::jsonb)) AS pair(player,log)
          ON CONFLICT (realm_id,account_id) DO UPDATE SET replay=excluded.replay`,
        [realmId, fence, id, a, other, b]);
      if (result.rowCount !== 2) reject('Phiên máy chủ đã hết hạn.');
      cooldown.set(other, Date.now() + 5000);
      battleInputs?.recordDuel(id, { match, left: mine.team, right: theirs.team, rounds });
      return new Map([[id, a], [other, b]]);
    } finally {
      busy.delete(id);
      busy.delete(other);
    }
  }
  return { drop, offer, act, load };
}
