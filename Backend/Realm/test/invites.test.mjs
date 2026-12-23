import test from 'node:test';
import assert from 'node:assert/strict';
import {randomUUID} from 'node:crypto';
import pg from 'pg';
import {ensureAccounts,leaseRealm,provision} from '../accounts.mjs';
import {createInvites,redeemer,newCode,parseCode,ACTIVE_LIMIT,DAILY_LIMIT} from '../invites.mjs';

test('invite codes: realm-prefixed 130-bit base32 and strict parsing', () => {
  const seen = new Set();
  for (let i = 0; i < 200; i++) {
    const code = newCode('s1');
    assert.match(code, /^s1\.[a-z2-7]{26}$/);
    seen.add(code);
  }
  assert.equal(seen.size, 200);
  assert.deepEqual(parseCode(' S1.ABCDEFGHIJKLMNOPQRSTUVWXYZ '), {code:'s1.abcdefghijklmnopqrstuvwxyz', realmId:'s1'});
  for (const bad of ['s1.abc', 's1.abcdefghijklmnopqrstuvwxy0', '-s1.abcdefghijklmnopqrstuvwxyz', 's1abcdefghijklmnopqrstuvwxyz', 42, null])
    assert.equal(parseCode(bad), null);
  assert.throws(() => redeemer('s1', 's2.abcdefghijklmnopqrstuvwxyz'), /realm s2/);
  assert.throws(() => redeemer('s1', 'nope'), /Invalid invite/);
});

const database = process.env.DRAVIO_TEST_DATABASE_URL;
test('invites route a new account to the inviter realm once, with limits, retries and fences',
  {skip:!database, timeout:20000}, async t => {
    const schema = 'invites_' + randomUUID().replaceAll('-', '');
    const admin = new pg.Pool({connectionString:database});
    await admin.query('CREATE SCHEMA ' + schema);
    const pool = new pg.Pool({connectionString:database, options:'-c search_path=' + schema});
    const leases = [], services = [];
    t.after(async () => {
      await Promise.all(services.map(s => s.close()));
      await Promise.all(leases.map(l => l.release()));
      await pool.end();
      try { await admin.query('DROP SCHEMA ' + schema + ' CASCADE'); } finally { await admin.end(); }
    });
    const realm = 's1', other = 's2';
    await ensureAccounts(pool, realm, 5000); await ensureAccounts(pool, other, 5000);
    const {accountId:a} = await provision(pool, realm);
    const lease = await leaseRealm(pool, realm, assert.fail); leases.push(lease);
    const invites = await createInvites({pool, realmId:realm, fence:lease.fence}); services.push(invites);
    const req = () => ({op:'invite', id:randomUUID().replaceAll('-', '')});

    await assert.rejects(invites.issue(a, req(), 2), e => /Nhà chính cấp 3/.test(e.publicMessage));
    await assert.rejects(invites.issue(a, {...req(), target:'x'}, 5), e => /không hợp lệ/.test(e.publicMessage));
    const first = req();
    const [x, y] = await Promise.all([invites.issue(a, first, 5), invites.issue(a, first, 5)]);
    assert.equal(x.code, y.code, 'a retried request returns the same code');
    assert.match(x.code, /^s1\./);
    assert.ok(x.expiresAt > Date.now() / 1000 + 6 * 86400);

    // Redeeming creates the account and the referral in one transaction.
    const joined = await provision(pool, realm, null, redeemer(realm, x.code.toUpperCase()));
    assert.equal(joined.inviter, a);
    const ref = await pool.query('SELECT inviter, neighbor_of FROM dravio_referrals WHERE realm_id=$1 AND invitee=$2', [realm, joined.accountId]);
    assert.deepEqual(ref.rows[0], {inviter:a, neighbor_of:a});
    assert.deepEqual(await invites.view(a), {active:[], joined:1});

    // Single use: a second redemption creates no account at all.
    const before = (await pool.query('SELECT count(*)::int AS n FROM dravio_profiles')).rows[0].n;
    await assert.rejects(provision(pool, realm, null, redeemer(realm, x.code)), /already used/);
    await assert.rejects(provision(pool, realm, null, redeemer(realm, newCode(realm))), /Unknown invite/);
    assert.throws(() => redeemer(other, x.code), /realm s1/);
    assert.equal((await pool.query('SELECT count(*)::int AS n FROM dravio_profiles')).rows[0].n, before);

    // Active and daily limits.
    for (let i = 0; i < ACTIVE_LIMIT; i++) await invites.issue(a, req(), 5);
    await assert.rejects(invites.issue(a, req(), 5), e => /chưa dùng/.test(e.publicMessage));
    assert.equal((await invites.view(a)).active.length, ACTIVE_LIMIT);
    await pool.query("UPDATE dravio_invites SET expires_at=now()-interval '1 second' WHERE redeemed_by IS NULL");
    const remaining = DAILY_LIMIT - 1 - ACTIVE_LIMIT;
    for (let i = 0; i < remaining; i++) await invites.issue(a, req(), 5);
    await assert.rejects(invites.issue(a, req(), 5), e => /hôm nay/.test(e.publicMessage));

    // Expired codes cannot be redeemed.
    const stale = (await pool.query('SELECT code FROM dravio_invites WHERE expires_at<now() LIMIT 1')).rows[0].code;
    await assert.rejects(provision(pool, realm, null, redeemer(realm, stale)), /expired/);

    // A replaced host fence refuses new codes from the old service.
    await lease.release();
    const replacement = await leaseRealm(pool, realm, assert.fail); leases.push(replacement);
    await pool.query("UPDATE dravio_invites SET created_at=now()-interval '2 days'");
    await assert.rejects(invites.issue(a, req(), 5), e => /hết hạn/.test(e.publicMessage));
  });
