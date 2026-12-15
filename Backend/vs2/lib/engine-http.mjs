// Disposable Editor PvE routes for ENGINE_V1. Loopback fixture only: never deploy.
// battle.resolve: transaction A (prepare) answers pending; an in-process worker
// then claims, runs the engine and finalizes (transaction B). Retrying the same
// request returns pending until the receipt exists, then the stored receipt.
// battle.replay: fixture-only read of the stored replay_v1 bytes for one UID.
import { decodeSliceResponse } from '../../vs1/lib/slice-contract.mjs';
import { literal } from '../../vs1/tests/local-http-fixture.mjs';
import { prepareBattle, claimBattle, finalizeBattle, runEngine } from './stage2-db.mjs';
import { battleFixtureIdentity } from './battle-http-fixture.mjs';

const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;

function* resolveSteps(identity, raw) {
  const { envelope } = battleFixtureIdentity(raw);
  const out = yield* prepareBattle(identity, raw, { engineVersion: 'ENGINE_V1' });
  if (out.status !== 'ineligible') return out;
  const meta = yield `select jsonb_build_object('revision',revision,'server_time',game.wire_time(date_trunc('milliseconds',clock_timestamp())))
    from game.accounts where uid=${literal(identity.uid)}`;
  return { request_id: envelope.request_id, status: 'rejected', error_code: out.error_code, error_params: {}, revision: meta.revision, server_time: meta.server_time };
}

export function createEngineBattleRoutes(db, { log = () => {} } = {}) {
  const running = new Set();
  const settled = [];
  async function work(uid, battleId) {
    const key = uid + ':' + battleId;
    if (running.has(key)) return;
    running.add(key);
    try {
      const claim = await db.transact(claimBattle(uid, battleId), (b) => JSON.parse(b));
      if (!claim.ticket) return; // receipt already stored or another live lease
      const result = runEngine(claim);
      const receipt = await db.transact(finalizeBattle(claim.ticket, result), (b) => JSON.parse(b));
      settled.push({ battle_id: battleId, outcome: receipt.result?.outcome });
      log('battle settled');
    } catch {
      log('battle worker failed; a retry of the same request schedules it again');
    } finally { running.delete(key); }
  }
  const battlePlan = (identity, endpoint, raw) => {
    if (endpoint !== 'battle.resolve') throw new TypeError('route');
    battleFixtureIdentity(raw); // typed decode before any SQL
    return {
      statement: resolveSteps(identity, raw),
      validate: (body) => decodeSliceResponse('battle.resolve', body),
      after: (result, who) => { if (result.status === 'pending') setImmediate(() => work(who.uid, result.battle_id)); },
    };
  };
  const replayPlan = (identity, endpoint, raw) => {
    if (endpoint !== 'battle.replay') throw new TypeError('route');
    let body;
    try { body = JSON.parse(raw.toString('utf8')); } catch { throw new TypeError('json'); }
    if (!body || Object.keys(body).length !== 1 || typeof body.battle_id !== 'string' || !uuid.test(body.battle_id)) throw new TypeError('battle_id');
    return {
      statement: `select coalesce((select jsonb_build_object('status','ok','battle_id',battle_id,'codec_version',codec_version,
        'bytes',octet_length(bytes),'replay_base64',replace(encode(bytes,'base64'),chr(10),''))
        from game.local_battle_replays where uid=${literal(identity.uid)} and battle_id=${literal(body.battle_id)}::uuid),
        jsonb_build_object('status','not_found'))`,
      validate: (b) => JSON.parse(b.toString('utf8')),
    };
  };
  return { battlePlan, replayPlan, settled };
}
