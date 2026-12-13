// Current-checkout disposable integration. No extra food, backdated birth,
// direct XP/level edits or synthetic gear admission are used by this account.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { careExpectations } from './care-expectations.mjs';
import { disposableDatabase, literal, startLocalHttp } from '../../../Backend/vs1/tests/local-http-fixture.mjs';
import { provisionLocalTutorial } from '../../../Backend/vs1/tests/local-tutorial-account.mjs';

const dll = process.env.DRAVIO_E2E_DLL;
assert.ok(dll?.endsWith('/TutorialE2E.dll'));
const expected = careExpectations();
const db = await disposableDatabase();
const account = await provisionLocalTutorial(db);
const uid = literal(account.identity.uid);
const server = await startLocalHttp(db);
try {
  const output = await new Promise((resolve, reject) => {
    const child = spawn('dotnet', [dll, '--care-fixture'], { stdio: ['pipe', 'pipe', 'inherit'] });
    let captured = '', timedOut = false, oversized = false;
    const timer = setTimeout(() => { timedOut = true; child.kill(); }, 240000);
    child.stdout.setEncoding('utf8');
    child.stdout.on('data', chunk => {
      captured += chunk;
      if (Buffer.byteLength(captured) > 1024 * 1024) { oversized = true; child.kill(); }
    });
    child.on('error', () => { clearTimeout(timer); reject(Error('Cannot start C# manual care fixture')); });
    child.on('close', code => {
      clearTimeout(timer);
      if (code !== 0 || timedOut || oversized) reject(Error('C# manual care fixture failed'));
      else resolve(captured);
    });
    child.stdin.on('error', () => child.kill());
    child.stdin.end(JSON.stringify({
      origin: server.base + '/', auth_base: db.auth.base, auth_public_key: db.auth.apiKey,
      email: account.credentials.email, password: account.credentials.password,
      uid: account.identity.uid, initial_food: account.opening.food,
    }));
  });
  const report = output.split(/\r?\n/).filter(line => line.startsWith('{')).map(line => JSON.parse(line))
    .find(row => row.status === 'PASS' && row.csharp_tutorial && row.care);
  assert.ok(report, 'Expected the completed C# care report');
  assert.equal(report.care.food_qty, expected.food_qty);
  assert.equal(report.care.target_level, expected.target_level);
  assert.equal(report.care.rejected, 3);
  for (const key of ['earned_progression', 'committed_process_recovered', 'explicit_takeover', 'old_session_denied',
    'original_identity_preserved', 'exact_receipt_replay', 'payload_conflict', 'insufficient_food',
    'unowned_dragon', 'unadmitted_stale_reconciled', 'tutorial_receipt_preserved']) assert.equal(report.care[key], true, key);

  const actual = JSON.parse(await db.sql(`select jsonb_build_object(
    'tutorial_claims',(select count(*) from game.reward_claims where uid=${uid} and claim_key like 'tutorial:%'),
    'tutorial_feeds',(select count(*) from game.request_registry where uid=${uid} and endpoint='tutorial.feed' and state='committed'),
    'manual_receipts',(select count(*) from game.request_registry where uid=${uid} and endpoint='dragon.feed' and state='committed'),
    'manual_rejections',(select count(*) from game.request_registry where uid=${uid} and endpoint='dragon.feed' and state='rejected'),
    'journal_count',(select count(*) from game.local_manual_feeds where uid=${uid}),
    'journal_food',(select coalesce(sum(food_qty),0) from game.local_manual_feeds where uid=${uid}),
    'journal_xp_before',(select min(xp_before) from game.local_manual_feeds where uid=${uid}),
    'journal_version',(select bool_and(history_version=1 and ordinal=1) from game.local_manual_feeds where uid=${uid}),
    'debit_count',(select count(*) from game.ledger_entries where uid=${uid} and ref_type='dragon_feed'),
    'debit_total',(select coalesce(-sum(delta),0) from game.ledger_entries where uid=${uid} and resource='food' and ref_type='dragon_feed'),
    'level',(select level from game.local_starter_dragons where uid=${uid}),
    'xp_total',(select xp_total from game.local_starter_dragons where uid=${uid}),
    'food',(select amount from game.balances where uid=${uid} and resource='food'),
    'wallet_mismatches',(select count(*) from game.balances b where b.uid=${uid} and b.amount <>
      (select coalesce(sum(l.delta),0) from game.ledger_entries l where l.uid=b.uid and l.resource=b.resource)),
    'epoch',(select epoch from game.sessions where uid=${uid}))`));
  assert.deepEqual(actual, {
    tutorial_claims: 11, tutorial_feeds: 1, manual_receipts: 1, manual_rejections: 3,
    journal_count: 1, journal_food: expected.food_qty, journal_xp_before: expected.initial_xp, journal_version: true,
    debit_count: 1, debit_total: expected.food_qty, level: expected.target_level, xp_total: expected.target_xp,
    food: report.care.food_after, wallet_mismatches: 0, epoch: report.csharp_tutorial.epoch,
  });
  console.log(JSON.stringify({ status: 'PASS', manual_care_csharp: report.care, manual_care_database: actual,
    inputs: 'ordinary tutorial provisioning; no injected food, XP, level or backdated clock',
    limits: 'Disposable Auth/HTTP/PostgreSQL/.NET; not Windows DPAPI, Unity or Android execution.' }));
} finally {
  await server.close();
}
