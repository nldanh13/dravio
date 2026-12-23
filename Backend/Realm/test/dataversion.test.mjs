import test from 'node:test';
import assert from 'node:assert/strict';
import { createHash, randomUUID } from 'node:crypto';
import { mkdtemp, rename, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import pg from 'pg';
import { BASELINE_VERSION, GRACE_SECONDS, baseline, createConfigChannel, createConfigWindow, freezeDigest, parseDescriptor } from '../config.mjs';
import { SchemaError, createMigrator, migrator } from '../migrate.mjs';
import { ensureAccounts, leaseRealm, openProfile, provision } from '../accounts.mjs';
import { createDuels } from '../battle.mjs';
import { applyRestore, parseAccounts, planRestore, undoRestore } from '../restore.mjs';
import { MailError, createMailbox, ensureMail, mailBody, parseSegment, sendCampaign } from '../mail.mjs';

const freeze = freezeDigest();
const hex = s => createHash('sha256').update(s).digest('hex');
const descriptor = (version, body = 'bundle-' + version) => ({ schema_ver: 1, config_version: version, freeze_sha256: freeze,
  bundle_sha256: hex(body), bundle_bytes: body.length, url: 'https://cdn.example.invalid/config/' + version + '.json' });

test('config window keeps old and new versions for 15 minutes, then only the new one', () => {
  let clock = 1_800_000_000;
  const w = createConfigWindow({ now: () => clock });
  assert.equal(GRACE_SECONDS, 900);
  assert.deepEqual(w.heartbeat(), { config_version: BASELINE_VERSION, config_sha256: freeze, config_bytes: 0, config_url: null });
  assert.equal(w.publish(parseDescriptor(JSON.stringify(descriptor(2)))), true);
  assert.equal(w.accepts(1), true);
  assert.equal(w.accepts(2), true);
  assert.equal(w.accepts(3), false);
  assert.equal(w.heartbeat().config_previous, 1);
  assert.equal(w.heartbeat().config_grace_until, clock + 900);
  clock += 899;
  assert.equal(w.accepts(1), true);
  clock += 1;
  assert.equal(w.accepts(1), false);
  assert.equal(w.heartbeat().config_previous, undefined);
  // Same descriptor again is a no-op; reusing a version for other bytes or going back is refused.
  assert.equal(w.publish(parseDescriptor(JSON.stringify(descriptor(2)))), false);
  assert.throws(() => w.publish(parseDescriptor(JSON.stringify(descriptor(2, 'other')))), /reused/);
  assert.throws(() => w.publish(baseline()), /increase/);
  // A second publish inside the grace window retires the oldest at once.
  w.publish(parseDescriptor(JSON.stringify(descriptor(3))));
  w.publish(parseDescriptor(JSON.stringify(descriptor(4))));
  assert.equal(w.accepts(2), false);
  assert.equal(w.accepts(3), true);
});

test('config descriptor is closed and pinned to the P1 freeze lock', () => {
  const ok = descriptor(2);
  assert.equal(parseDescriptor(JSON.stringify(ok)).config_version, 2);
  const bad = patch => assert.throws(() => parseDescriptor(JSON.stringify({ ...ok, ...patch })));
  bad({ freeze_sha256: hex('another lock') });
  bad({ schema_ver: 2 });
  bad({ extra: 1 });
  bad({ url: 'http://cdn.example.invalid/2.json' });
  bad({ url: 'https://user:pw@cdn.example.invalid/2.json' });
  bad({ url: 'https://cdn.example.invalid/2.json?sig=1' });
  bad({ config_version: 0 });
  bad({ config_version: 1 });
  bad({ bundle_bytes: 0 });
  assert.throws(() => parseDescriptor('{'));
  assert.throws(() => parseDescriptor(JSON.stringify(ok), hex('host built from other lock')), /freeze/);
});

test('config channel hot-reloads an atomically replaced descriptor and keeps the live one on error', async t => {
  const dir = await mkdtemp(join(tmpdir(), 'dravio-config-'));
  t.after(() => rm(dir, { recursive: true, force: true }));
  const path = join(dir, 'config.json'), errors = [], changes = [];
  let clock = 1_800_000_000;
  const channel = await createConfigChannel({ path, now: () => clock, interval: 3600000,
    onChange: h => changes.push(h.config_version), onError: m => errors.push(m) });
  t.after(() => channel.close());
  assert.equal(channel.heartbeat().config_version, 1);
  const put = async text => { await writeFile(path + '.next', text); await rename(path + '.next', path); };
  await put(JSON.stringify(descriptor(2)));
  assert.equal(await channel.reload(), true);
  assert.deepEqual(changes, [2]);
  assert.equal(channel.accepts(1), true);
  await put(JSON.stringify({ ...descriptor(3), freeze_sha256: hex('unreviewed price table') }));
  assert.equal(await channel.reload(), false);
  assert.equal(channel.heartbeat().config_version, 2);
  assert.match(errors.at(-1), /freeze/);
  assert.doesNotMatch(errors.join(), /unreviewed/);
  clock += GRACE_SECONDS;
  assert.equal(channel.accepts(1), false);
  // A host starting with an invalid descriptor refuses to start.
  await assert.rejects(createConfigChannel({ path, interval: 3600000 }), /freeze/);
});

test('lazy migration reads 1.0 blobs, upgrades step by step and refuses newer releases', () => {
  assert.deepEqual(migrator.upgrade('duel_replay', { id: 'a', win: true }),
    { value: { id: 'a', win: true, schema_ver: 1 }, from: 1, changed: true });
  assert.equal(migrator.upgrade('duel_replay', { id: 'a', schema_ver: 1 }).changed, false);
  // A synthetic 1.5 release: v2 renames `win` to `won`, v3 adds a worker trait.
  const future = createMigrator({ duel_replay: [
    v => { const { win, ...rest } = v; return { ...rest, won: win }; },
    v => ({ ...v, traits: v.traits ?? [] }),
  ] });
  const legacy = { id: 'a', win: false, rounds: [{ left: 1, right: 2 }], custom: 'kept' };
  const up = future.upgrade('duel_replay', legacy);
  assert.deepEqual(up.value, { id: 'a', won: false, rounds: [{ left: 1, right: 2 }], custom: 'kept', traits: [], schema_ver: 3 });
  assert.equal(up.from, 1);
  assert.deepEqual(legacy, { id: 'a', win: false, rounds: [{ left: 1, right: 2 }], custom: 'kept' });
  assert.deepEqual(future.upgrade('duel_replay', up.value).value, up.value);
  assert.equal(future.upgrade('duel_replay', { ...legacy, schema_ver: 2, won: true }).value.won, true);
  assert.throws(() => migrator.upgrade('duel_replay', up.value), SchemaError);
  assert.throws(() => migrator.upgrade('duel_replay', { schema_ver: 'x' }), SchemaError);
  assert.throws(() => migrator.upgrade('unknown', {}), SchemaError);
  assert.equal(migrator.stamp('mail_body', { template: 'x' }).schema_ver, 1);
});

test('mail segments are closed filters and attachments are blocked', () => {
  const a = randomUUID();
  assert.deepEqual(parseSegment({ accounts: [a, a] }), { accounts: [a] });
  assert.throws(() => parseSegment({ sql: 'true' }), MailError);
  assert.throws(() => parseSegment({ accounts: [a], restore_id: a }), MailError);
  assert.throws(() => parseSegment({ updated_from: '2026-12-21T00:00:00Z', updated_to: '2027-01-21T00:00:00Z' }), MailError);
  assert.throws(() => mailBody('restore_notice', { rewards: [{ id: 'gems', n: 100 }] }), /attachments/);
  assert.throws(() => mailBody('restore_notice', { attachments: [] }), /attachments/);
  assert.throws(() => mailBody('free_text', {}), MailError);
  assert.deepEqual(mailBody('restore_notice', { restored_to: '2026-12-21T10:00:00Z' }),
    { template: 'restore_notice', params: { restored_to: '2026-12-21T10:00:00Z' }, schema_ver: 1 });
  assert.equal(parseAccounts(`# S1\n${a.toUpperCase()}\n\n${a}\n`).length, 1);
  assert.throws(() => parseAccounts('player-1\n'));
});

// A valid DSI1 archive whose payload is just a marker (accounts.mjs validates the frame).
function archive(marker) {
  const payload = Buffer.from(marker), out = Buffer.alloc(40 + payload.length);
  out.writeUInt32LE(0x31495344); out.writeUInt32LE(payload.length, 4);
  createHash('sha256').update(payload).digest().copy(out, 8); payload.copy(out, 40);
  return out;
}

const database = process.env.DRAVIO_TEST_DATABASE_URL;
test('selective restore, undo, segment mail and duel write-back on PostgreSQL', { skip: !database, timeout: 30000 }, async t => {
  const id = randomUUID().replaceAll('-', '');
  const liveSchema = 'restore_live_' + id, stagingSchema = 'restore_stage_' + id;
  const admin = new pg.Pool({ connectionString: database });
  await admin.query(`CREATE SCHEMA ${liveSchema}; CREATE SCHEMA ${stagingSchema}`);
  const live = new pg.Pool({ connectionString: database, options: '-c search_path=' + liveSchema });
  const staging = new pg.Pool({ connectionString: database, options: '-c search_path=' + stagingSchema + ' -c default_transaction_read_only=on' });
  const stagingWriter = new pg.Pool({ connectionString: database, options: '-c search_path=' + stagingSchema });
  const leases = [];
  t.after(async () => {
    await Promise.all(leases.map(l => l.release()));
    await Promise.all([live.end(), staging.end(), stagingWriter.end()]);
    try { await admin.query(`DROP SCHEMA ${liveSchema} CASCADE; DROP SCHEMA ${stagingSchema} CASCADE`); } finally { await admin.end(); }
  });
  const realm = 's1';
  await ensureAccounts(live, realm, 5000);
  const accounts = [];
  for (let i = 0; i < 4; i++) accounts.push((await provision(live, realm, archive('good-' + i))).accountId);
  const late = (await provision(live, realm, archive('late'))).accountId;
  // "Backup" = staging copy taken before the incident (late account did not exist yet).
  await ensureAccounts(stagingWriter, realm, 5000);
  const { rows } = await live.query('SELECT * FROM dravio_profiles WHERE account_id <> $1', [late]);
  for (const r of rows) await stagingWriter.query(`INSERT INTO dravio_profiles (realm_id,account_id,token_digest,snapshot,version,updated_at)
    VALUES ($1,$2,$3,$4,$5,$6)`, [r.realm_id, r.account_id, r.token_digest, r.snapshot, r.version, r.updated_at]);
  await assert.rejects(staging.query("UPDATE dravio_profiles SET version=0"), /read-only/);

  // Incident: accounts 0 and 1 are corrupted while a live session for account 0 is open.
  const lease = await leaseRealm(live, realm, assert.fail); leases.push(lease);
  const session = await openProfile(live, realm, lease.fence, accounts[0]);
  await session.commit(archive('corrupt-0'));
  await (await openProfile(live, realm, lease.fence, accounts[1])).commit(archive('corrupt-1'));
  await (await openProfile(live, realm, lease.fence, accounts[3])).commit(archive('new-progress-3'));
  // Rotated credential after the backup must survive the restore.
  await live.query('UPDATE dravio_profiles SET token_digest=$2 WHERE account_id=$1', [accounts[1], createHash('sha256').update('rotated').digest()]);

  const targets = [accounts[0], accounts[1], accounts[2], late];
  const plan = await planRestore({ live, source: staging, realmId: realm, accounts: targets });
  assert.deepEqual(plan.restore.sort(), [accounts[0], accounts[1]].sort());
  assert.deepEqual(plan.unchanged, [accounts[2]]);
  assert.deepEqual(plan.missingInStaging, [late]);
  await assert.rejects(applyRestore({ live, source: staging, realmId: realm, accounts: targets, reason: 'Bad Reason!' }), /short code/);

  const applied = await applyRestore({ live, source: staging, realmId: realm, accounts: targets, reason: 's1_dragon_vault' });
  assert.ok(applied.restoreId);
  const snap = async a => (await live.query('SELECT snapshot, token_digest FROM dravio_profiles WHERE account_id=$1', [a])).rows[0];
  assert.equal((await snap(accounts[0])).snapshot.subarray(40).toString(), 'good-0');
  assert.equal((await snap(accounts[1])).snapshot.subarray(40).toString(), 'good-1');
  assert.ok((await snap(accounts[1])).token_digest.equals(createHash('sha256').update('rotated').digest()));
  // Accounts outside the list keep their newer progress.
  assert.equal((await snap(accounts[3])).snapshot.subarray(40).toString(), 'new-progress-3');
  // The live session holding the damaged island can no longer commit it.
  await assert.rejects(session.commit(archive('corrupt-0-again')), /Stale profile/);
  const reopened = await openProfile(live, realm, lease.fence, accounts[0]);
  assert.equal(reopened.snapshot.subarray(40).toString(), 'good-0');

  // Segment mail to exactly the restored accounts, idempotent per restore id.
  await ensureMail(live);
  const params = { restored_to: '2026-12-21T10:00:00Z' };
  const dry = await sendCampaign(live, realm, { template: 'restore_notice', params, segment: { restore_id: applied.restoreId }, campaignId: applied.restoreId });
  assert.deepEqual([dry.dryRun, dry.recipients], [true, 2]);
  assert.equal((await live.query('SELECT count(*)::int AS n FROM dravio_mail')).rows[0].n, 0);
  const sent = await sendCampaign(live, realm, { template: 'restore_notice', params, segment: { restore_id: applied.restoreId }, campaignId: applied.restoreId, dryRun: false });
  assert.equal(sent.recipients, 2);
  const again = await sendCampaign(live, realm, { template: 'restore_notice', params, segment: { restore_id: applied.restoreId }, campaignId: applied.restoreId, dryRun: false });
  assert.equal(again.retried, true);
  assert.equal((await live.query('SELECT count(*)::int AS n FROM dravio_mail')).rows[0].n, 2);
  await assert.rejects(sendCampaign(live, realm, { template: 'maintenance_notice', params: {}, segment: { restore_id: applied.restoreId }, campaignId: applied.restoreId, dryRun: false }), /already used/);
  const box = createMailbox({ pool: live, realmId: realm, fence: lease.fence });
  const inbox = await box.list(accounts[0]);
  assert.deepEqual(inbox.map(m => [m.template, m.restoredTo, m.read]), [['restore_notice', params.restored_to, false]]);
  assert.deepEqual(await box.list(accounts[3]), []);
  await box.read(accounts[0], inbox[0].id);
  assert.equal((await box.list(accounts[0]))[0].read, true);
  await assert.rejects(box.read(accounts[3], inbox[0].id), MailError);

  // Undo puts back the pre-restore snapshot only where nobody has played since.
  await reopened.commit(archive('played-after-restore-0'));
  const undo = await undoRestore({ live, realmId: realm, restoreId: applied.restoreId });
  assert.deepEqual(undo.undone, [accounts[1]]);
  assert.deepEqual(undo.playedSince, [accounts[0]]);
  assert.equal((await snap(accounts[1])).snapshot.subarray(40).toString(), 'corrupt-1');
  assert.equal((await snap(accounts[0])).snapshot.subarray(40).toString(), 'played-after-restore-0');
  assert.deepEqual((await undoRestore({ live, realmId: realm, restoreId: applied.restoreId })).undone, []);

  // Duel replay saved by Realm 1.0 (no schema_ver) is upgraded and written back once.
  const duels = await createDuels({ pool: live, realmId: realm, fence: lease.fence, profile: () => null, online: () => false });
  await live.query('INSERT INTO dravio_last_duel (realm_id,account_id,replay) VALUES ($1,$2,$3)',
    [realm, accounts[2], { id: 'm1', enemy: 'Bảo An', win: true, rounds: [], at: 1 }]);
  const loaded = await duels.load(accounts[2]);
  assert.equal(loaded.schema_ver, 1);
  assert.equal(loaded.enemy, 'Bảo An');
  const stored = (await live.query('SELECT replay FROM dravio_last_duel WHERE account_id=$1', [accounts[2]])).rows[0].replay;
  assert.equal(stored.schema_ver, 1);
  // A replay from a newer release is refused instead of being truncated.
  await live.query('UPDATE dravio_last_duel SET replay=$2 WHERE account_id=$1', [accounts[2], { ...stored, schema_ver: 9 }]);
  await assert.rejects(duels.load(accounts[2]), SchemaError);
  assert.equal((await live.query('SELECT replay FROM dravio_last_duel WHERE account_id=$1', [accounts[2]])).rows[0].replay.schema_ver, 9);
});
