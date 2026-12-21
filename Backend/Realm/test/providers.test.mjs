import test from 'node:test';
import assert from 'node:assert/strict';
import { createProviders, PORTS } from '../providers/index.mjs';
import { withFallback, ProviderRateLimited, ProviderUnavailable, definitive } from '../providers/resilience.mjs';

const adapter = (name, impl) => ({ name, impl });

test('defaults keep realm-local identity and disabled push/translation', async () => {
  const calls = [];
  const pool = { query: async (sql, args) => { calls.push(args); return { rows: args[1] ? [{ account_id: 'a1' }] : [] }; } };
  const p = createProviders({ env: {}, pool, realmId: 'home' });
  assert.deepEqual(Object.keys(p), Object.keys(PORTS));
  assert.equal(await p.identity.verify('f'.repeat(64)), 'a1');
  assert.equal(await p.identity.verify('not-a-token'), null);
  assert.equal(calls.length, 1, 'malformed token never reaches the database');
  assert.deepEqual(await p.push.send({ accountId: 'a1', kind: 'rally' }), { delivered: false, reason: 'disabled' });
  assert.deepEqual(await p.translate.translate({ text: 'xin chào', from: 'vi', to: 'en' }), { text: 'xin chào', translated: false });
});

test('unknown or duplicate provider names stop startup', () => {
  assert.throws(() => createProviders({ env: { DRAVIO_PROVIDER_PUSH: 'vendorx' } }), /Unknown push provider/);
  assert.throws(() => createProviders({ env: { DRAVIO_PROVIDER_PUSH: 'none,none' } }), /Invalid provider chain/);
  assert.throws(() => createProviders({ env: { DRAVIO_PROVIDER_PUSH_TIMEOUT_MS: '5' } }), /TIMEOUT/);
});

test('falls back on error, opens the breaker and returns to the primary after cooldown', async () => {
  let clock = 0, primaryUp = false;
  const events = [];
  const port = withFallback('translate', ['translate'], [
    adapter('a', { async translate() { if (!primaryUp) throw Error('503'); return 'A'; } }),
    adapter('b', { async translate() { return 'B'; } }),
  ], { failures: 2, cooldownMs: 1000, now: () => clock, onEvent: e => events.push(e.event) });
  assert.equal(await port.translate(), 'B');
  assert.equal(await port.translate(), 'B');
  assert.equal(port.status()[0].open, true);
  primaryUp = true;
  assert.equal(await port.translate(), 'B', 'open breaker skips the primary');
  assert.equal(port.status()[0].calls, 2);
  clock = 1001;
  assert.equal(await port.translate(), 'A');
  assert.equal(port.status()[0].failures, 0);
  assert.ok(events.includes('open') && events.includes('fallback'));
});

test('rate limit opens for Retry-After; timeouts abort; all down is ProviderUnavailable', async () => {
  let clock = 0, aborted = false;
  const port = withFallback('push', ['send'], [
    adapter('limited', { async send() { throw new ProviderRateLimited(5000); } }),
    adapter('slow', { send: (_, { signal }) => new Promise(() => signal.addEventListener('abort', () => { aborted = true; })) }),
  ], { timeoutMs: 20, failures: 99, now: () => clock });
  await assert.rejects(port.send({}), e => e instanceof ProviderUnavailable && e.publicCode === 'ERR_PROVIDER_UNAVAILABLE'
    && e.causes.join() === 'limited: rate limited,slow: error');
  assert.ok(aborted);
  assert.equal(port.status()[0].open, true);
  clock = 4999;
  await assert.rejects(port.send({}), e => e.causes[0] === 'limited: open');
  clock = 5000;
  await assert.rejects(port.send({}), e => e.causes[0] === 'limited: rate limited');
});

test('a null answer and a definitive rejection are never retried on another adapter', async () => {
  let second = 0;
  const port = withFallback('identity', ['verify'], [
    adapter('a', { async verify(token) { if (token === 'bad') throw definitive(Error('rejected')); return null; } }),
    adapter('b', { async verify() { second++; return 'someone-else'; } }),
  ]);
  assert.equal(await port.verify('unknown'), null);
  await assert.rejects(port.verify('bad'), /rejected/);
  assert.equal(second, 0);
});
