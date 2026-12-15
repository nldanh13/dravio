// Disposable end-to-end: real local Auth -> loopback HTTP battle.resolve ->
// transaction A -> in-process ENGINE_V1 worker -> transaction B -> receipt and
// replay over HTTP. Run only from run-local.sh --pve-e2e. Not Unity evidence.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { setTimeout as sleep } from 'node:timers/promises';
import { disposableDatabase, literal, startLocalHttp } from '../../vs1/tests/local-http-fixture.mjs';
import { provisionLocalTutorial } from '../../vs1/tests/local-tutorial-account.mjs';
import { createEngineBattleRoutes } from '../lib/engine-http.mjs';
import { decodeReplay } from '../lib/battle-replay.mjs';

let phase = 'setup';
try {
  const db = await disposableDatabase();
  const { signup, identity } = await provisionLocalTutorial(db);
  const uid = literal(identity.uid);
  const routes = createEngineBattleRoutes(db);
  const server = await startLocalHttp(db, routes.battlePlan, routes.replayPlan);
  const disabled = await startLocalHttp(db);
  const token = signup.access_token;
  const wire = async (endpoint, body, { base = server.base, status = 200 } = {}) => {
    const r = await fetch(base + '/' + endpoint, { method: 'POST', headers: { 'content-type': 'application/json', authorization: 'Bearer ' + token },
      body: JSON.stringify(body), signal: AbortSignal.timeout(30000) });
    const json = await r.json();
    assert.equal(r.status, status, endpoint + ' ' + JSON.stringify(json));
    return json;
  };
  let revision = (await wire('session.bootstrap', { protocol_version: 1, app_version: 'pve-http' })).snapshot.revision;
  const step = async (endpoint, payload = {}) => {
    phase = endpoint;
    const receipt = await wire(endpoint, { request_id: randomUUID(), session_epoch: 1, config_version: 1, expected_revision: revision, payload });
    assert.equal(receipt.status, 'committed', endpoint);
    revision = receipt.revision;
    return receipt.result;
  };
  await step('region.profile_confirm');
  await sleep(3100);
  await step('intro.complete_or_skip', { mode: 'skip' });
  await step('leader.create', { name: 'Moc Long', template: 'm' });
  const egg = await step('tutorial.find_egg');
  const hatch = await step('tutorial.place_egg', { egg_id: egg.egg_id, nest_id: 'tutorial-2' });
  // Controlled birth time (same fixture technique as stage2-local): juvenile after 4860 s.
  await db.sql(`update game.local_tutorial set hatch_end_at=date_trunc('milliseconds',clock_timestamp())-interval '4854 seconds' where uid=${uid}`);
  const { dragon_id } = await step('tutorial.hatch_complete', { job_id: hatch.job_id });
  await step('tutorial.dragon_seen', { dragon_id });
  const farm = await step('tutorial.build_farm');
  await step('building.collect', { building_id: farm.building_id });
  await step('tutorial.feed', { dragon_id });
  await step('tutorial.complete');
  const request = (stage_id) => ({ request_id: randomUUID(), session_epoch: 1, config_version: 1,
    payload: { stage_id, lineup: [{ dragon_id, position: 0 }], tactics: [{ dragon_id, target_priority: 'nearest', skill_order: [] }] } });

  phase = 'baby rejected';
  const early = await wire('battle.resolve', request('PVE_001'));
  assert.equal(early.status, 'rejected');
  assert.equal(early.error_code, 'DRAGON_INELIGIBLE');
  assert.equal((await wire('battle.resolve', request('PVE_001'), { base: disabled.base, status: 404 })).error, 'FIXTURE_ROUTE_DISABLED');
  await sleep(8000);

  phase = 'PVE_001 over HTTP';
  const e = request('PVE_001');
  const pending = await wire('battle.resolve', e);
  assert.equal(pending.status, 'pending');
  let receipt = pending;
  for (let i = 0; i < 40 && receipt.status === 'pending'; i++) { await sleep(250); receipt = await wire('battle.resolve', e); }
  assert.equal(receipt.status, 'committed');
  assert.deepEqual(await wire('battle.resolve', e), receipt, 'exact retry returns the stored receipt');
  assert.equal(receipt.result.battle_id, pending.battle_id);
  assert.equal(receipt.result.replay.codec_version, 'replay_v1');

  phase = 'replay';
  const replay = await wire('battle.replay', { battle_id: pending.battle_id });
  assert.equal(replay.status, 'ok');
  const bytes = Uint8Array.from(Buffer.from(replay.replay_base64, 'base64'));
  assert.equal(bytes.length, receipt.result.replay.bytes);
  const decoded = decodeReplay(bytes);
  assert.equal(decoded.header.outcome, receipt.result.outcome);
  assert.equal(decoded.header.ticks, receipt.result.summary.ticks);
  assert.equal((await wire('battle.replay', { battle_id: randomUUID() })).status, 'not_found');
  assert.equal((await wire('battle.replay', { battle_id: 'x' }, { status: 400 })).error, 'FIXTURE_MALFORMED');
  assert.equal(await db.sql(`select count(*) from game.local_battle_replays where uid=${uid}`), '1');
  const outcome = receipt.result.outcome;
  console.log(JSON.stringify({ status: 'PASS', route: 'battle.resolve', engine: 'ENGINE_V1', outcome, ticks: receipt.result.summary.ticks,
    replay_bytes: bytes.length, events: decoded.events.length, grants: receipt.result.grants.resources,
    limits: 'Disposable loopback only; not Unity, Android or balance evidence' }));
  await server.close(); await disabled.close();
} catch (error) {
  console.error('PvE HTTP failure at ' + phase + ': ' + error.name + ' ' + (error.message?.slice(0, 300) ?? ''));
  process.exitCode = 1;
}
