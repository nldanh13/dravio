import test from 'node:test';
import assert from 'node:assert/strict';
import { keepalive, everyExclusive, PING_SECONDS } from '../keepalive.mjs';

test('realm pings stay inside mobile NAT timeouts without waking the radio every few seconds', () => {
  assert.deepEqual(keepalive(), { pingInterval: PING_SECONDS * 1000, pingMaxRetries: 2 });
  assert.ok(PING_SECONDS >= 20 && PING_SECONDS <= 30);
  for (const bad of [3, 9, 56, 1.5]) assert.throws(() => keepalive(bad), /ping interval/);
});

test('periodic work skips a tick instead of overlapping a slow pass', async () => {
  let active = 0, peak = 0, runs = 0, release;
  const gate = new Promise(r => { release = r; });
  const job = everyExclusive(async () => {
    active++; runs++; peak = Math.max(peak, active);
    if (runs === 1) await gate;
    active--;
  }, 60_000);
  job.tick();
  await new Promise(r => setImmediate(r));
  job.tick(); job.tick();
  assert.equal(job.skipped, 2);
  assert.ok(job.running);
  let stopped = false;
  const stopping = job.stop().then(() => { stopped = true; });
  await new Promise(r => setImmediate(r));
  assert.equal(stopped, false, 'stop waits for the pass in flight');
  release();
  await stopping;
  job.tick();
  assert.equal(runs, 1);
  assert.equal(peak, 1);
});

test('a failing pass does not stop later passes', async () => {
  let runs = 0;
  const job = everyExclusive(async () => { runs++; throw Error('boom'); }, 60_000);
  job.tick(); await new Promise(r => setTimeout(r, 5));
  job.tick(); await new Promise(r => setTimeout(r, 5));
  await job.stop();
  assert.equal(runs, 2);
});
