import test from 'node:test';
import assert from 'node:assert/strict';
import { createBreaker } from '../breaker.mjs';
import { playIntegrityDecoder } from '../attestation.mjs';
import { createAlerts } from '../alerts.mjs';

test('breaker opens after threshold, fails fast, then probes once', async () => {
  let t = 0, calls = 0;
  const b = createBreaker('x', { threshold: 2, cooldownMs: 1000, now: () => t });
  const fail = () => { calls++; return Promise.reject(Error('down')); };
  await assert.rejects(b.run(fail), /down/);
  await assert.rejects(b.run(fail), /down/);
  assert.equal(b.stats().state, 'open');
  await assert.rejects(b.run(fail), { code: 'CIRCUIT_OPEN' });
  assert.equal(calls, 2, 'open breaker does not call the service');
  t = 1000;
  await assert.rejects(b.run(fail), /down/);           // half-open probe fails
  assert.equal(b.stats().state, 'open');
  t = 2000;
  assert.equal(await b.run(async () => 'ok'), 'ok');     // probe succeeds
  assert.equal(b.stats().state, 'closed');
});

test('half-open allows a single concurrent probe', async () => {
  let t = 0, release;
  const b = createBreaker('x', { threshold: 1, cooldownMs: 10, now: () => t });
  await assert.rejects(b.run(() => Promise.reject(Error('down'))));
  t = 10;
  const probe = b.run(() => new Promise(r => { release = r; }));
  await assert.rejects(b.run(async () => 'second'), { code: 'CIRCUIT_OPEN' });
  release('ok');
  assert.equal(await probe, 'ok');
});

test('Play Integrity: 5xx trips the breaker, a bad client token does not', async () => {
  let status = 400, calls = 0;
  const fetch = async () => { calls++; return { ok: status < 300, status, json: async () => ({ tokenPayloadExternal: { a: 1 } }) }; };
  const breaker = createBreaker('pi', { threshold: 2, cooldownMs: 60_000 });
  const decode = playIntegrityDecoder({ packageName: 'com.wingstolight.game', accessToken: async () => 't', fetch, breaker });
  for (let i = 0; i < 5; i++) await assert.rejects(decode('tok'), /400/);
  assert.equal(breaker.stats().state, 'closed');
  status = 503;
  await assert.rejects(decode('tok'), /503/);
  await assert.rejects(decode('tok'), /503/);
  await assert.rejects(decode('tok'), { code: 'CIRCUIT_OPEN' });
  assert.equal(calls, 7);
});

test('alerts: one dead destination does not block delivery or other destinations', async () => {
  const sent = [];
  const fetchImpl = async url => { sent.push(url); if (url.includes('hooks.slack.com')) throw Error('down'); return { ok: true }; };
  const alerts = createAlerts({ WINGS_ALERT_SLACK_WEBHOOK: 'https://hooks.slack.com/services/x',
    WINGS_ALERT_TELEGRAM_TOKEN: '123:abcdefghijklmnopqrstuvwxyz', WINGS_ALERT_TELEGRAM_CHAT: '-1' }, { fetchImpl, log: () => {} });
  for (let i = 0; i < 5; i++) assert.deepEqual(await alerts.send('m'), { delivered: 1, failed: 1 });
  assert.equal(sent.filter(u => u.includes('slack')).length, 3, 'slack skipped once its breaker opens');
  assert.equal(sent.filter(u => u.includes('telegram')).length, 5);
});
