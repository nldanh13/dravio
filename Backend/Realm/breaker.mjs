// Circuit breaker for calls to services outside the realm (Play Integrity,
// alert webhooks, later payment receipts or push). Every outbound call
// already has its own AbortSignal.timeout; the breaker stops a dead service
// from costing each request that full timeout. After `threshold` failures in
// a row it opens and fails fast for `cooldownMs`, then lets one probe
// through (half-open). A success closes it again.
export class BreakerOpenError extends Error {
  constructor(name) { super('Circuit open: ' + name); this.code = 'CIRCUIT_OPEN'; }
}

export function createBreaker(name, { threshold = 5, cooldownMs = 30_000, now = Date.now, log = () => {} } = {}) {
  let failures = 0, openedAt = 0, state = 'closed', probing = false, rejected = 0;
  const open = () => {
    if (state !== 'open') log(JSON.stringify({ msg: 'circuit open', name, failures }));
    state = 'open'; openedAt = now();
  };
  return {
    name,
    async run(fn) {
      if (state === 'open') {
        if (now() - openedAt < cooldownMs || probing) { rejected++; throw new BreakerOpenError(name); }
        state = 'half-open';
      }
      if (state === 'half-open') {
        if (probing) { rejected++; throw new BreakerOpenError(name); }
        probing = true;
      }
      try {
        const result = await fn();
        if (state !== 'closed') log(JSON.stringify({ msg: 'circuit closed', name }));
        failures = 0; state = 'closed';
        return result;
      } catch (e) {
        failures++;
        if (state === 'half-open' || failures >= threshold) open();
        throw e;
      } finally { probing = false; }
    },
    stats: () => ({ name, state, failures, rejected }),
  };
}
