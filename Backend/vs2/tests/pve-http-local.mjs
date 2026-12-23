// Disposable end-to-end: real local Auth -> loopback HTTP battle.resolve ->
// transaction A -> in-process ENGINE_V1 worker -> transaction B -> receipt and
// replay over HTTP. Run only from run-local.sh --pve-e2e. Not game client evidence.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { setTimeout as sleep } from 'node:timers/promises';
import { disposableDatabase, literal, startLocalHttp } from '../../vs1/tests/local-http-fixture.mjs';
import { provisionLocalTutorial } from '../../vs1/tests/local-tutorial-account.mjs';
import { createEngineBattleRoutes } from '../lib/engine-http.mjs';
import { exerciseHatchery } from '../../vs1/tests/hatchery-http-fixture.mjs';
import { hatcheryRules } from '../../vs1/lib/hatchery-rules.mjs';
import { localPveRules } from '../lib/local-pve-rules.mjs';
import { decodeReplay } from '../lib/battle-replay.mjs';

let phase = 'setup', server, disabled;
try {
  const db = await disposableDatabase();
  const { signup, identity } = await provisionLocalTutorial(db);
  const uid = literal(identity.uid);
  const routes = createEngineBattleRoutes(db);
  server = await startLocalHttp(db, routes.battlePlan, routes.replayPlan);
  disabled = await startLocalHttp(db);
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
  const request = (stage_id, team = [dragon_id], session_epoch = 1) => ({ request_id: randomUUID(), session_epoch, config_version: 1,
    payload: { stage_id, lineup: team.map((dragon_id, position) => ({ dragon_id, position })),
      tactics: team.map(dragon_id => ({ dragon_id, target_priority: 'nearest', skill_order: [] })) } });

  phase = 'baby rejected';
  const early = await wire('battle.resolve', request('PVE_001'));
  assert.equal(early.status, 'rejected');
  assert.equal(early.error_code, 'DRAGON_INELIGIBLE');
  assert.equal((await wire('battle.resolve', request('PVE_001'), { base: disabled.base, status: 404 })).error, 'FIXTURE_ROUTE_DISABLED');
  await sleep(8000);

  phase = 'PVE_001 over HTTP';
  const battle = async e => {
    const pending = await wire('battle.resolve', e);
    assert.equal(pending.status, 'pending');
    let receipt = pending;
    for (let i = 0; i < 40 && receipt.status === 'pending'; i++) { await sleep(250); receipt = await wire('battle.resolve', e); }
    assert.equal(receipt.status, 'committed');
    assert.deepEqual(await wire('battle.resolve', e), receipt, 'exact retry returns the stored receipt');
    assert.equal(receipt.result.battle_id, pending.battle_id);
    assert.equal(receipt.result.replay.codec_version, 'replay_v1');
    return receipt;
  };
  const receipt = await battle(request('PVE_001'));

  phase = 'replay';
  const replay = await wire('battle.replay', { battle_id: receipt.result.battle_id });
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
    limits: 'Disposable loopback only; not game client, Android or balance evidence' }));
  if (outcome === 'win' && server.supportsHatch) {
    phase = 'first-win egg and confirmed takeover';
    const stage = id => localPveRules.stages.find(s => s.id === id);
    const species = stage('PVE_001').first_win.egg_species_id;
    // Controlled clock for this test UID only. Set birth during the original
    // insert so that no immutable origin, XP or care history is rewritten.
    const age = hatcheryRules().species[species].juvenile_seconds;
    await db.sql(`create function game.fixture_juvenile() returns trigger language plpgsql as $$
      begin new.born_at:=new.born_at-make_interval(secs=>${age}); return new; end $$;
      create trigger fixture_juvenile before insert on game.local_hatched_dragons
        for each row when (new.uid=${uid}) execute function game.fixture_juvenile()`);
    try {
      await exerciseHatchery({db,uid:identity.uid,wire,species,juvenile:true});
    } finally {
      await db.sql('drop trigger fixture_juvenile on game.local_hatched_dragons; drop function game.fixture_juvenile()');
    }
    phase = 'starter remains playable with a second active dragon';
    const restored = await wire('session.bootstrap', { protocol_version: 1, app_version: 'pve-http' });
    const { dragon_id: earned } = restored.snapshot.active_dragons.find(d => d.species_id === species);
    const xp = async () => Number(await db.sql(`select game.hatched_battle_state(${uid},${literal(earned)},clock_timestamp())->>'xp_total'`));
    const before = await xp();
    const solo = {...request('PVE_001', [dragon_id], restored.session_epoch),expected_revision:restored.revision};
    // Let idle hunger cross a milli-point between the read and admission.
    // A sealed request cannot be rebased after a failed submission.
    await sleep(4100);
    const soloReceipt = await battle(solo);
    assert.ok(soloReceipt.revision >= restored.revision + 2, 'clock settlement and battle each publish once');
    const stale = await wire('battle.resolve',{...solo,request_id:randomUUID()});
    assert.equal(stale.error_code,'VERSION_MISMATCH','a different ID at the old revision is still stale');
    assert.equal(await xp(), before, 'unselected hatchling receives no XP');
    phase = 'team battle and per-participant XP';
    const team = await battle(request('PVE_002', [earned,dragon_id], restored.session_epoch));
    assert.equal(team.result.outcome,'win');
    const gain = stage('PVE_002').first_win.dragon_xp_per_participant;
    assert.equal(await xp(), before + gain, 'child receives exactly one first-win grant');
    assert.equal(await db.sql(`select count(*) from game.local_battle_reservations where uid=${uid}`),'0');
    const fed = await wire('dragon.feed',{session_epoch:restored.session_epoch,config_version:1,
      request_id:randomUUID(),payload:{dragon_id:earned,food_qty:1}});
    assert.equal(fed.status,'committed');
    assert.equal(await xp(), before + gain + 1);
    console.log(JSON.stringify({status:'PASS',after_hatch:{species,controlled_juvenile:true,starter_solo:true,team_size:2,child_battle_xp:gain}}));
  }
} catch (error) {
  console.error('PvE HTTP failure at ' + phase + ': ' + error.name + ' ' + (error.message?.slice(0, 300) ?? ''));
  process.exitCode = 1;
} finally {
  await server?.close(); await disabled?.close();
}
