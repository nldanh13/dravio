// Connection keepalive and periodic work for the realm host.
//
// Mobile carriers drop idle NAT mappings after roughly 30–60 s without
// telling either end, while a ping every few seconds keeps the phone's radio
// out of its idle state and drains the battery. Colyseus' WebSocket
// transport defaults to a 3 s ping; the realm uses 25 s instead, inside the
// shortest common NAT timeout. A client that misses PING_RETRIES pings in a
// row (about 50–75 s) is terminated and resumes from its last durable receipt.
export const PING_SECONDS = 25;
export const PING_RETRIES = 2;

export function keepalive(seconds = PING_SECONDS) {
  if (!Number.isInteger(seconds) || seconds < 10 || seconds > 55) throw Error('ping interval');
  return { pingInterval: seconds * 1000, pingMaxRetries: PING_RETRIES };
}

// setInterval for async work that must never overlap itself. If a pass is
// still running when the next tick fires, that tick is skipped (and counted)
// rather than started on top of it. stop() clears the timer and resolves
// once the pass in flight, if any, has finished.
export function everyExclusive(task, periodMs, { unref = true } = {}) {
  let running = null, skipped = 0, stopped = false;
  const tick = () => {
    if (stopped) return;
    if (running) { skipped++; return; }
    running = Promise.resolve().then(task).catch(() => {}).finally(() => { running = null; });
  };
  const timer = setInterval(tick, periodMs);
  if (unref) timer.unref?.();
  return {
    tick,
    get skipped() { return skipped; },
    get running() { return running !== null; },
    async stop() {
      stopped = true;
      clearInterval(timer);
      await running;
    },
  };
}
