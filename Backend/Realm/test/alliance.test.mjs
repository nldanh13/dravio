import test from 'node:test';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
import { setTimeout as delay } from 'node:timers/promises';
import pg from 'pg';
import { createClient } from 'redis';
import { ensureAccounts, leaseRealm, provision } from '../accounts.mjs';
import { cleanText, createAllianceService, raidResult } from '../alliance.mjs';

test('preset chat is closed to arbitrary input and private chat removes unsafe content', () => {
  for (const text of ['Xin chào!', 'Cùng tập kết nhé!', 'Tôi sẵn sàng!', 'Cảm ơn!'])
    assert.equal(cleanText(text), text);
  assert.throws(() => cleanText('Custom message'));
  assert.equal(cleanText('  Hẹn  gặp lại!  ', { freeChat: true }), 'Hẹn gặp lại!');
  for (const text of ['a'.repeat(201), 'A\nB', 'a\u202Eb', '<b>É</b>', 'a@b.vn', 'h t t p s : abc',
    'a . vn', 'xin chào 012 345 6789', 'Z a l o', 'a dm in', 'x.y.org'])
    assert.throws(() => cleanText(text, { freeChat: true }));
  for (const name of ['12', '🍀🍀🍀', 'Hội\u200bTrưởng', 'z'.repeat(25), 'Admin'])
    assert.throws(() => cleanText(name, { guild: true }));
});

test('sentry raid requires allies and sufficient combined attack', () => {
  assert.match(raidResult([2000]), /hai đội/);
  assert.match(raidResult([249, 200]), /5 HP/);
  assert.match(raidResult([249, 201]), /Chiến thắng.*5 lượt/);
  assert.match(raidResult([1260, 1100]), /Chiến thắng.*1 lượt/);
});

const connectionString = process.env.DRAVIO_TEST_DATABASE_URL;
const redisUrl = process.env.DRAVIO_TEST_REDIS_URL;

test('private guilds persist and isolate membership, chat and rallies across reconnects',
  { skip: !connectionString || !redisUrl, timeout: 45000 }, async t => {
    // Use an isolated schema even on a shared CI test database. No production
    // table or in-progress realm can be modified by these tests.
    const schema = 'g' + randomUUID().replaceAll('-', '');
    const admin = new pg.Pool({ connectionString });
    await admin.query('CREATE SCHEMA ' + schema);
    const pool = new pg.Pool({ connectionString, options: '-c search_path=' + schema });
    const redis = createClient({ url: redisUrl });
    const leases = [], services = [];
    t.after(async () => {
      await Promise.all(services.map(s => s.close()));
      await Promise.all(leases.map(lease => lease.release()));
      if (redis.isOpen) redis.destroy();
      await pool.end();
      await admin.query('DROP SCHEMA ' + schema + ' CASCADE');
      await admin.end();
    });
    await redis.connect();
    const profiles = new Map();
    const profile = id => profiles.get(id);
    async function account(realmId, entry) {
      const { accountId } = await provision(pool, realmId);
      profiles.set(accountId, entry);
      return accountId;
    }
    const realmId = schema, other = schema + 'b';
    async function launch(realmId, notify) {
      await ensureAccounts(pool, realmId, 5000);
      const lease = await leaseRealm(pool, realmId, assert.fail);
      leases.push(lease);
      const args = { pool, redis, realmId, profile, notify, fence: lease.fence };
      const service = await createAllianceService(args);
      services.push(service);
      return { ...service, args };
    }
    let changed = 0, leaked = 0;
    const { action, snapshot, args } = await launch(realmId, () => changed++);
    const second = await launch(other, () => leaked++);
    const p = { name: 'Đảo Xanh', hq: 5, power: 240 };
    const a = await account(realmId, p);
    const b = await account(realmId, { ...p, name: 'Bình An' });
    const c = await account(realmId, { ...p, hq: 4 });
    const d = await account(other, p);
    const create = { op: 'create', name: 'Bình Minh' };
    await assert.rejects(action(c, create), /Nhà chính/);
    await action(a, create);
    for (let i = 0; !changed && i < 30; i++) await delay(10);
    assert.ok(changed > 0);
    assert.equal(leaked, 0);
    const guild = await snapshot(a);
    assert.equal(guild.guildName, 'Bình Minh');
    assert.deepEqual(guild.guildLog.map(x=>x.action),['create']);
    assert.deepEqual((await second.snapshot(d)).guildLog,[]);
    assert.deepEqual(guild.guilds, [{ id: guild.guildId, name: 'Bình Minh', count: 1 }]);
    assert.deepEqual(guild.members, [{ id: a, name: p.name }]);
    assert.deepEqual((await snapshot(c)).guilds, []);
    assert.deepEqual((await second.snapshot(d)).guilds, []);
    const join = { op: 'join', id: guild.guildId };
    await assert.rejects(second.action(d, join), /Không tìm thấy/);
    await second.action(d, create); // Same name is valid in a separate realm.
    await assert.rejects(action(b, { op: 'create', name: 'BINH MINH' }), /sử dụng/);
    const message = { op: 'chat', text: 'Xin chào!' };
    await assert.rejects(action(b, message), /chưa tham gia/);
    await action(a, message);
    await assert.rejects(action(a, message), /quá nhanh/);
    assert.deepEqual((await snapshot(b)).chat, []);
    assert.deepEqual((await snapshot(b)).members, []);
    const joins = await Promise.allSettled([action(b, join), action(b, join)]);
    assert.equal(joins.filter(r => r.status === 'fulfilled').length, 1);
    assert.deepEqual((await snapshot(b)).chat, []); // No history before joining.
    await action(b, { op: 'chat', text: 'Cảm ơn!' });
    const channel = await snapshot(a);
    assert.deepEqual(channel.chat.map(m => m.text), ['Xin chào!', 'Cảm ơn!']);
    assert.ok(channel.chat.every(m => Number.isInteger(m.at)));
    const incoming = channel.chat.find(m=>m.sender===b);
    const own = channel.chat.find(m=>m.sender===a);
    await assert.rejects(action(a,{op:'report',id:own.id}),/Không tìm thấy/);
    await action(a,{op:'report',id:incoming.id,body:'forged'});
    await action(a,{op:'report',id:incoming.id});
    await assert.rejects(second.action(d,{op:'report',id:incoming.id}),/Không tìm thấy/);
    const savedReport = await pool.query('SELECT body,target FROM dravio_chat_reports');
    assert.deepEqual(savedReport.rows,[{body:'Cảm ơn!',target:b}]);
    await assert.rejects(action(a,{op:'block',id:a}),/không hợp lệ/);
    await assert.rejects(action(a,{op:'block',id:d}),/không thuộc/);
    await action(a,{op:'block',id:b});
    assert.deepEqual((await snapshot(a)).blocked,[b]);
    assert.deepEqual((await snapshot(a)).chat.map(m=>m.text),['Xin chào!']);
    assert.deepEqual((await snapshot(b)).chat.map(m=>m.text),['Cảm ơn!']);
    await action(a,{op:'unblock',id:b});
    assert.equal((await snapshot(a)).chat.length,2);
    assert.deepEqual((await second.snapshot(d)).chat, []);
    // Unread = messages after the reader's own mark. Sending writes no
    // per-member counter; only the reader's mark moves, and never backwards.
    const { markRead } = services[0];
    assert.equal((await snapshot(a)).unread, 1, 'own message is never unread');
    assert.equal((await snapshot(b)).unread, 0, 'history before joining is not unread');
    const members = async () => (await pool.query('SELECT account_id,chat_read_at FROM dravio_members ORDER BY account_id')).rows;
    const marksBefore = await members();
    await delay(5100); // chat cooldown
    await action(b, { op: 'chat', text: 'Tôi sẵn sàng!' });
    assert.deepEqual(await members(), marksBefore, 'sending does not touch other members');
    assert.equal((await snapshot(a)).unread, 2);
    await assert.rejects(markRead(a, 'x'), /không hợp lệ/);
    await markRead(a, incoming.id);
    assert.equal((await snapshot(a)).unread, 1);
    const latest = (await snapshot(a)).chat.at(-1);
    await markRead(a, latest.id);
    assert.equal((await snapshot(a)).unread, 0);
    await markRead(a, incoming.id); // older mark is ignored
    assert.equal((await snapshot(a)).unread, 0);
    await second.markRead(d, latest.id); // another realm cannot move it
    assert.equal((await second.snapshot(d)).unread, 0);
    await action(a, { op: 'rally', power: 99999 });
    const { rally } = await snapshot(b);
    assert.equal(rally.count, 1);
    assert.equal(rally.joined, false);
    assert.ok(Number.isInteger(rally.endsAt));
    const support = { op: 'support', id: rally.id, power: 0 };
    const resolve = { op: 'resolve', id: rally.id };
    await assert.rejects(second.action(d, support), /hiệu lực/);
    await assert.rejects(action(b, resolve), /Chưa đến/);
    await Promise.all([action(b, support), action(b, support)]);
    assert.equal((await snapshot(b)).rally.count, 2);
    await assert.rejects(action(a, { op: 'rally' }), /Đã có/);
    await pool.query("UPDATE dravio_rallies SET ends_at=clock_timestamp()-interval '1 second' WHERE raid_id=$1",
      [rally.id]);
    await assert.rejects(action(b, support), /hết thời gian/);
    const resolves = await Promise.allSettled([action(a, resolve), action(b, resolve)]);
    assert.equal(resolves.filter(r => r.status === 'fulfilled').length, 1);
    await pool.query("UPDATE dravio_messages SET sent_at=now()-interval '31 days' WHERE sender=$1", [a]);
    const resumed = await createAllianceService(args);
    services.push(resumed);
    const finished = (await resumed.snapshot(b)).rally;
    assert.equal(finished.finished, true);
    assert.match(finished.result, /Chiến thắng.*5 lượt/);
    const report=(await resumed.snapshot(b)).rallyReports;
    assert.equal(report.length,1);
    assert.deepEqual(report[0],{id:rally.id,at:report[0].at,win:true,turns:5,hp:0,teams:2});
    assert.deepEqual((await resumed.snapshot(a)).rallyReports,report);
    assert.deepEqual((await second.snapshot(d)).rallyReports,[]);
    assert.equal((await pool.query('SELECT 1 FROM dravio_rally_reports WHERE realm_id=$1',[realmId])).rowCount,1);
    assert.equal((await pool.query('SELECT 1 FROM dravio_rally_report_refs WHERE realm_id=$1',[realmId])).rowCount,2);

    assert.equal((await pool.query('SELECT 1 FROM dravio_messages WHERE sender=$1', [a])).rowCount, 0);
    await action(a, { op: 'rally' });
    const nextRaid = (await snapshot(b)).rally;
    await action(b, { op: 'support', id: nextRaid.id });
    assert.equal((await snapshot(a)).rally.count, 2);
    await action(b, { op: 'leave' });
    assert.equal((await snapshot(a)).guildLog[0].action,'leave');
    assert.deepEqual((await snapshot(b)).guildLog,[]);
    assert.ok(!(await second.snapshot(d)).guildLog.some(x=>x.name==='Bình An'));
    assert.equal((await snapshot(a)).rally.count, 1);
    assert.deepEqual((await snapshot(b)).rallyReports,report); // Participant's archive survives departure.

    assert.deepEqual((await snapshot(b)).chat, []);
    await assert.rejects(action(b, join), /24 giờ/);
    await assert.rejects(action(b, message), /chưa tham gia/);
    // Contest is an independent opt-in prototype and remains gated by default.
    assert.equal((await snapshot(a)).contest, null);
    await assert.rejects(action(a, { op: 'beacon', id: '1' }), /không hợp lệ/);
    const experimental = await createAllianceService({ ...args, contest: true });
    services.push(experimental);
    const enemy = await account(realmId, { ...p, name: 'Gió Biển' });
    await experimental.action(enemy, { op: 'create', name: 'Hải Vân' });
    const supporter = await account(realmId, p);
    await experimental.action(supporter, join);
    let live = (await experimental.snapshot(a)).contest;
    if (live.endsAt - Date.now() / 1000 < 3) {
      await delay(Math.max(0, live.endsAt * 1000 - Date.now()) + 100);
      live = (await experimental.snapshot(a)).contest;
    }
    const round = live.id;
    const order = { op: 'beacon', id: round, power: 999999 };
    await assert.rejects(experimental.action(c, order), /Nhà chính/);
    await assert.rejects(experimental.action(b, order), /chưa tham gia/);
    await assert.rejects(experimental.action(a, { ...order, id: String(Number(round) - 1) }), /đã đổi/);
    await Promise.all([experimental.action(a, order), experimental.action(a, order)]);
    await experimental.action(enemy, order);
    assert.equal((await experimental.snapshot(a)).contest.joined, true);
    assert.deepEqual((await experimental.snapshot(a)).contest.scores.map(x => x.count), [1, 1]);
    await experimental.action(supporter, order);
    const board = (await experimental.snapshot(enemy)).contest;
    assert.deepEqual(board.scores.map(x => x.count), [2, 1]);
    assert.equal(board.scores[0].name, 'Bình Minh');
    assert.equal((await second.snapshot(d)).contest, null);
    // Move only this isolated test's rows to the preceding round.
    await pool.query('UPDATE dravio_beacon_teams SET round=round-1 WHERE realm_id=$1', [realmId]);
    const afterRound = (await experimental.snapshot(a)).contest;
    assert.equal(afterRound.winner, 'Bình Minh');
    assert.equal(afterRound.joined, false);
    assert.deepEqual(afterRound.scores, []);
    await pool.query('DELETE FROM dravio_beacon_teams WHERE realm_id=$1 AND account_id=$2', [realmId,supporter]);
    assert.equal((await experimental.snapshot(a)).contest.winner, 'Hòa');
    await experimental.action(supporter, { op: 'leave' });
    const again = await createAllianceService({ ...args, contest: true });
    services.push(again);
    assert.equal((await again.snapshot(a)).contest.winner, 'Hòa');
    await assert.rejects(createAllianceService({...args,contest:true,schedule:'rotating-v1'}), /differs/);
    // A separate disposable realm chooses rotation on first use; server UTC
    // decides whether a real DB contribution is allowed.
    const rotating = await createAllianceService({...second.args,contest:true,schedule:'rotating-v1'});
    services.push(rotating);
    const window = (await rotating.snapshot(d)).contest;
    const attempt = rotating.action(d,{op:'beacon',id:window.id});
    if (window.closed) {
      await assert.rejects(attempt,/Chưa đến giờ|đã đổi/);
      assert(window.nextOpensAt > Date.now()/1000);
      assert.equal((await pool.query('SELECT 1 FROM dravio_beacon_teams WHERE realm_id=$1',[other])).rowCount,0);
    } else {
      await attempt;
      assert.equal((await rotating.snapshot(d)).contest.joined,true);
    }
    // Last available seat: one concurrent join succeeds, the other fails.
    const newcomers = await Promise.all(Array.from({ length: 30 }, () => account(realmId, p)));
    const attempts = await Promise.allSettled(newcomers.map(id => action(id, join)));
    assert.equal(attempts.filter(r => r.status === 'fulfilled').length, 29);
    const full=(await snapshot(a)).members;
    assert.equal(full.length,30);
    assert.deepEqual((await snapshot(newcomers.find(id=>full.some(m=>m.id===id)))).rallyReports,[]);
    // 50 overlapping supports, including repeats, against the same rally.
    const crowd=full.filter(m=>m.id!==a).map(m=>m.id);
    await Promise.all([...crowd,...crowd.slice(0,21)].map(id=>action(id,{op:'support',id:nextRaid.id})));
    assert.equal((await snapshot(a)).rally.count,30);
    await pool.query("UPDATE dravio_rallies SET ends_at=now()-interval '1 second' WHERE realm_id=$1 AND raid_id=$2",[realmId,nextRaid.id]);
    const finalizers=await Promise.allSettled(full.map(m=>action(m.id,{op:'resolve',id:nextRaid.id})));
    assert.equal(finalizers.filter(r=>r.status==='fulfilled').length,1);
    assert.equal((await pool.query('SELECT 1 FROM dravio_rally_reports WHERE realm_id=$1 AND report_id=$2',[realmId,nextRaid.id])).rowCount,1);
    assert.equal((await pool.query('SELECT 1 FROM dravio_rally_report_refs WHERE realm_id=$1 AND report_id=$2',[realmId,nextRaid.id])).rowCount,30);
    assert.equal((await snapshot(crowd[0])).rallyReports[0].teams,30);
    assert.deepEqual((await snapshot(b)).rallyReports,report);
    // Expiry filters immediately and the next retention pass cascades refs.
    await pool.query("UPDATE dravio_rally_reports SET resolved_at=now()-interval '14 days 1 second' WHERE realm_id=$1 AND report_id=$2",[realmId,rally.id]);
    assert.deepEqual((await snapshot(b)).rallyReports,[]);
    const cleaned=await createAllianceService(args);
    services.push(cleaned);
    assert.equal((await pool.query('SELECT 1 FROM dravio_rally_report_refs WHERE realm_id=$1 AND report_id=$2',[realmId,rally.id])).rowCount,0);
    // Archived report stays accessible after the last guild member leaves.
    await second.action(d,{op:'rally'});
    const solo=(await second.snapshot(d)).rally;
    await pool.query("UPDATE dravio_rallies SET ends_at=now()-interval '1 second' WHERE realm_id=$1 AND raid_id=$2",[other,solo.id]);
    await second.action(d,{op:'resolve',id:solo.id});
    await second.action(d,{op:'leave'});
    assert.equal((await second.snapshot(d)).guildId,'');
    assert.equal((await second.snapshot(d)).rallyReports[0].id,solo.id);
    assert.ok(!(await snapshot(a)).rallyReports.some(r=>r.id===solo.id));
    await pool.query('UPDATE dravio_realms SET fence=NULL WHERE realm_id=$1', [realmId]);
    await assert.rejects(action(a, { op: 'leave' }), /hết hạn/);
    await assert.rejects(snapshot(a), /hết hạn/);
    assert.equal((await pool.query('SELECT 1 FROM dravio_members WHERE guild_id=$1', [guild.guildId])).rowCount, 30);
  });
