import test from 'node:test';
import assert from 'node:assert/strict';
import {mkdtemp, rm} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join, resolve} from 'node:path';
import {once} from 'node:events';
import {execFileSync, spawn} from 'node:child_process';
import {randomBytes, randomUUID} from 'node:crypto';
import {createClient} from 'redis';
import {streamKey} from '../events.mjs';
import pg from 'pg';
import {nearby} from '../area.mjs';
import {simulate} from '../battle.mjs';
import {loadBattleInput} from '../battle-inputs.mjs';
import {replayInput} from '../replay-battle.mjs';

test('neighbouring cells include a passing formation but omit the private route', () => {
  const flights = [{x:12, y:4, toX:16, toY:4, startAt:10, endAt:20, cargo:100}];
  const players = new Map([['a', {name:'D', flights}]]);
  assert.equal(nearby(players, {x:4, y:4}, 11).length, 0);
  const actors = nearby(players, {x:8, y:4}, 15);
  assert.equal(actors.length, 1);
  assert.equal('cargo' in actors[0], false);
  assert.equal(nearby(players, {x:16,y:4}, 21).length, 0);
});

test('friendly battles repeat from the same snapshot and respect primary affinity', () => {
  const dragon = {hp:500, atk:50, def:35, factors:{ice:130,fire:70}};
  const a = [{...dragon,element:'fire'}], b = [{...dragon,element:'ice'}];
  const result = simulate('1', a, b);
  assert.deepEqual(result, simulate('1', a, b));
  assert.equal(a[0].hp, 500);
  assert.equal(result.leftWins, true);
  assert.equal(result.rounds.at(-1).right, 0);
});

const {DRAVIO_TEST_DATABASE_URL: database, DRAVIO_TEST_REDIS_URL: redis,
  DRAVIO_REALM_TEST_DLL: dll, DRAVIO_ISLAND_SERVER: worker} = process.env;

test('Unity C# transports play two real islands, AOI, consent, alliance, chat, raid and resume',
  {skip: !database || !redis || !dll || !worker, timeout: 55000}, async t => {
    const cwd = resolve(import.meta.dirname, '..');
    const root = await mkdtemp(join(tmpdir(), 'realm-test-'));
    const admin = new pg.Client({connectionString:database});
    const realm = 'journey-' + randomUUID();
    const schema = 'journey_' + randomUUID().replaceAll('-','');
    await admin.connect();
    await admin.query('CREATE SCHEMA ' + schema);
    t.after(async () => {
      try { await admin.query('DROP SCHEMA ' + schema + ' CASCADE'); }
      finally { await admin.end(); await rm(root, {recursive:true,force:true}); }
    });
    const scoped = new URL(database);
    scoped.searchParams.set('options','-c search_path=' + schema);
    const env = {...process.env, DATABASE_URL:scoped.href, REDIS_URL:redis,
      DRAVIO_REALM_ID:realm, DRAVIO_REALM_PORT:'0', DRAVIO_REALM_SOCIAL_PORT:'0', DRAVIO_REALM_WORKERS:'2',
      DRAVIO_REALM_MIN_CLIENT:'2', DRAVIO_REALM_AMBIENT:'1', DRAVIO_REALM_FTUE:'1', DRAVIO_REALM_SUPPORT:'1', DRAVIO_REALM_GOVERNANCE:'1',
      DRAVIO_REALM_ECONOMY:'1', DRAVIO_ECONOMY_FLUSH_SECONDS:'1', DRAVIO_REALM_ANALYTICS:'1',
      DRAVIO_ANALYTICS_SALT:randomBytes(32).toString('hex'), DRAVIO_REALM_MAIL:'1'};
    const game = config => execFileSync('dotnet', [resolve(dll), '--realm-test'],
      {cwd,input:JSON.stringify(config)+'\n',timeout:25000,encoding:'utf8'});
    game({seed:root});
    const issue = dir => JSON.parse(execFileSync(process.execPath,
      ['host.mjs','--provision',join(root,dir,'island.sav')],{cwd,env})).token;
    const a = issue('one'), b = issue('two');
    // Third account cannot acquire a worker; no imported save or profile data.
    const c = JSON.parse(execFileSync(process.execPath,['host.mjs','--provision'],{cwd,env})).token;
    const host = spawn(process.execPath,['host.mjs'],{cwd,env});
    const exited = once(host,'exit');
    try {
      const [ready] = await Promise.race([once(host.stdout,'data'),exited]);
      assert.ok(Buffer.isBuffer(ready),'Host startup');
      const {port,socialPort} = JSON.parse(ready);
      const origin = 'http://127.0.0.1:' + port;
      const social = 'ws://127.0.0.1:' + socialPort + '/';
      const obsolete = await fetch(origin+'/matchmake/create/island', {
        method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify({token:a})});
      assert.equal(obsolete.status,426);
      assert.match(game({origin,social,a,b,c}), /Realm journey passed/);
      const res = await fetch('http://127.0.0.1:' + socialPort + '/healthz');
      const health = await res.json();
      assert.equal(health.duels, 1);
      assert.deepEqual(health.paused, []);
      assert.ok(health.analytics.emitted > 0 && health.analytics.dropped === 0);
      // Imported HQ5 fixtures must not inflate the new-user cohort.
      const check = await admin.query('SELECT eligible FROM '+schema+'.dravio_ftue');
      assert.equal(check.rowCount,2);
      assert.ok(check.rows.every(row=>!row.eligible));
      const tickets=await admin.query('SELECT category,wire_version,count(*)::int AS n FROM '+schema+'.dravio_support_tickets GROUP BY category,wire_version');
      assert.deepEqual(tickets.rows,[{category:'progress',wire_version:2,n:1}]);
      // The friendly duel left an input that replays to the same rounds.
      // So did the PvE battle, replayed by the same C# build.
      const inputs = await admin.query('SELECT input_id,kind FROM '+schema+'.dravio_battle_inputs ORDER BY kind');
      assert.deepEqual(inputs.rows.map(r => r.kind), ['duel','pve']);
      await admin.query('SET search_path=' + schema);
      for (const {input_id} of inputs.rows) {
        const input = await loadBattleInput(admin, input_id);
        assert.equal((await replayInput(input, {executable:worker})).same, true, input.kind);
      }
      await admin.query('RESET search_path');
      host.kill();
      await exited;
      // Economy marks are the baseline for both islands; analytics stayed in
      // Redis and never carried a token.
      const marks = await admin.query('SELECT count(*)::int AS n FROM '+schema+'.dravio_economy_marks');
      assert.equal(marks.rows[0].n, 2);
      const store = createClient({url:redis});
      await store.connect();
      try {
        const entries = await store.xRange(streamKey(realm),'-','+');
        const types = new Set(entries.map(e => JSON.parse(e.message.e).type));
        for (const type of ['session.open','session.close']) assert.ok(types.has(type), type);
        assert.ok(entries.every(e => !e.message.e.includes(a) && !e.message.e.includes(b) && !e.message.e.includes(c)), 'token in analytics');
        await store.del(streamKey(realm));
      } finally { store.destroy(); }
    } finally {
      host.kill();
      await exited;
    }
  });
