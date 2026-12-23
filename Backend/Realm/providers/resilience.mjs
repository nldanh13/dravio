// Ordered fallback with a per-adapter timeout and circuit breaker. A returned
// value (including null or false) is an answer and is never retried on another
// adapter. Only a throw counts as unavailability, unless the error is marked
// definitive, which propagates immediately (for example a rejected request).
export class ProviderUnavailable extends Error {
  constructor(port, causes = []) {
    super(`Provider ${port} unavailable`);
    this.port = port;
    this.causes = causes;
    this.publicCode = 'ERR_PROVIDER_UNAVAILABLE';
    this.publicMessage = 'Dịch vụ tạm thời gián đoạn, vui lòng thử lại sau.';
  }
}

// Adapters throw this when the vendor answered 429 or quota exceeded.
export class ProviderRateLimited extends Error {
  constructor(retryAfterMs = 60000) {
    super('Provider rate limited');
    this.retryAfterMs = retryAfterMs;
  }
}

export function definitive(error) {
  return Object.assign(error, { definitive: true });
}

function timeout(promise, ms, controller) {
  let timer;
  return Promise.race([
    promise,
    new Promise((_, reject) => {
      timer = setTimeout(() => { controller.abort(); reject(Error('Provider timeout')); }, ms);
    }),
  ]).finally(() => clearTimeout(timer));
}

export function withFallback(port, methods, adapters, {
  timeoutMs = 3000, failures = 3, cooldownMs = 30000, now = Date.now, onEvent = () => {},
} = {}) {
  if (!adapters.length) throw Error(`No adapter for ${port}`);
  const state = adapters.map(({ name }) => ({ name, failures: 0, openUntil: 0, calls: 0, fallbacks: 0 }));
  const facade = {};
  for (const method of methods) {
    for (const { name, impl } of adapters)
      if (typeof impl[method] !== 'function') throw Error(`${port}.${name} lacks ${method}`);
    facade[method] = async (...args) => {
      const causes = [];
      for (let i = 0; i < adapters.length; i++) {
        const s = state[i];
        if (s.openUntil > now()) { causes.push(`${s.name}: open`); continue; }
        const controller = new AbortController();
        s.calls++;
        try {
          const value = await timeout(Promise.resolve().then(() =>
            adapters[i].impl[method](...args, { signal: controller.signal })), timeoutMs, controller);
          s.failures = 0;
          if (i > 0) { state[i].fallbacks++; onEvent({ port, adapter: s.name, event: 'fallback' }); }
          return value;
        } catch (error) {
          if (error?.definitive) throw error;
          s.failures++;
          if (error instanceof ProviderRateLimited) s.openUntil = now() + error.retryAfterMs;
          else if (s.failures >= failures) s.openUntil = now() + cooldownMs;
          causes.push(`${s.name}: ${error instanceof ProviderRateLimited ? 'rate limited' : 'error'}`);
          onEvent({ port, adapter: s.name, event: s.openUntil > now() ? 'open' : 'error' });
        }
      }
      throw new ProviderUnavailable(port, causes);
    };
  }
  facade.status = () => state.map(s => ({ name: s.name, open: s.openUntil > now(), failures: s.failures, calls: s.calls, fallbacks: s.fallbacks }));
  return Object.freeze(facade);
}
