// Server-side distributed tracing for island commands, exported as
// OpenTelemetry OTLP/HTTP JSON (Jaeger, Tempo, Honeycomb or an OTel
// Collector all accept it). Each request gets a W3C trace id; spans cover the
// gateway queue, the C# worker, the PostgreSQL commit and the reply. Span
// attributes never carry tokens, account ids, payloads or connection strings.
import { randomBytes } from 'node:crypto';

export const traceId = () => randomBytes(16).toString('hex');
export const spanId = () => randomBytes(8).toString('hex');
// Wall-clock epoch nanoseconds with monotonic deltas inside one process.
const epoch = BigInt(Date.now()) * 1000000n - process.hrtime.bigint();
export const nowNs = () => epoch + process.hrtime.bigint();

function attribute(key, value) {
  if (typeof value === 'number') return Number.isInteger(value)
    ? { key, value: { intValue: String(value) } } : { key, value: { doubleValue: value } };
  if (typeof value === 'boolean') return { key, value: { boolValue: value } };
  return { key, value: { stringValue: String(value) } };
}

// Span and metric labels must come from small, fixed sets. A per-player value
// (account id, guild id, trace id) as a label turns every player into a new
// time series and takes the monitoring backend down within hours. Those go
// to logs or to the trace id itself. Keys outside this list are dropped.
export const SPAN_ATTRIBUTES = Object.freeze(['dravio.endpoint', 'dravio.paused']);
const allowed = new Set(SPAN_ATTRIBUTES);

// The island endpoint name arrives in the client's request frame, so a
// modified client could invent a new one per command. Label values are
// therefore capped: well-formed names up to `max` distinct ones per process,
// everything else is reported as 'other'. Logs keep the raw value.
export function labelSet(max = 256) {
  const seen = new Set();
  return value => {
    if (typeof value !== 'string' || !/^[A-Za-z][A-Za-z0-9_.]{0,63}$/.test(value)) return 'other';
    if (seen.has(value)) return value;
    if (seen.size >= max) return 'other';
    seen.add(value);
    return value;
  };
}

export function otlpPayload(service, realmId, spans) {
  return {
    resourceSpans: [{
      resource: { attributes: [attribute('service.name', service), attribute('dravio.realm', realmId)] },
      scopeSpans: [{
        scope: { name: 'dravio-realm' },
        spans: spans.map(s => ({
          traceId: s.traceId, spanId: s.spanId, ...(s.parentSpanId ? { parentSpanId: s.parentSpanId } : {}),
          name: s.name, kind: s.parentSpanId ? 1 : 2,
          startTimeUnixNano: String(s.start), endTimeUnixNano: String(s.end),
          attributes: Object.entries(s.attributes ?? {}).filter(([k]) => allowed.has(k)).map(([k, v]) => attribute(k, v)),
          status: { code: s.error ? 2 : 1 },
        })),
      }],
    }],
  };
}

// endpoint: OTLP/HTTP base URL, e.g. http://127.0.0.1:4318 (collector on the
// same host or private network). Without one the tracer only feeds the slow
// command log and analytics events.
export function createTracer({ endpoint = '', service = 'dravio-realm', realmId = 'home',
  flushMs = 5000, max = 4096, slowMs = 1000, log = line => process.stderr.write(line + '\n') } = {}) {
  let queue = [], dropped = 0, exported = 0, failed = 0, sending = null;
  const url = endpoint ? new URL('/v1/traces', endpoint).href : null;
  const label = labelSet();
  async function flush() {
    if (!url || !queue.length || sending) return sending;
    const batch = queue;
    queue = [];
    sending = (async () => {
      try {
        const res = await fetch(url, { method: 'POST', headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(otlpPayload(service, realmId, batch)), signal: AbortSignal.timeout(4000) });
        if (!res.ok) throw Error('OTLP ' + res.status);
        exported += batch.length;
      } catch { failed += batch.length; }
      finally { sending = null; }
    })();
    return sending;
  }
  const timer = url ? setInterval(flush, flushMs) : null;
  timer?.unref?.();
  return {
    enabled: !!url,
    label,
    record(span) {
      if (!url) return;
      if (queue.length >= max) { dropped++; return; }
      queue.push(span);
    },
    // A finished root command. Slow ones are logged with the trace id so a
    // player report ("Xuất kích đơ 4 giây") can be matched to its spans.
    slow(summary) {
      if (summary.total_ms >= slowMs) log(JSON.stringify({ msg: 'slow island command', ...summary }));
    },
    stats: () => ({ exported, failed, dropped, queued: queue.length }),
    async close() { clearInterval(timer); await flush(); await sending; },
  };
}

// One island command. mark(name) closes the previous phase and opens the next.
export function commandTrace(tracer, endpoint) {
  const root = { traceId: traceId(), spanId: spanId(), start: nowNs() };
  const name = tracer.label ? tracer.label(endpoint) : 'other';
  let phase = null;
  const phases = {};
  const close = at => {
    if (!phase) return;
    phase.end = at;
    phases[phase.name] = Number(phase.end - phase.start) / 1e6;
    tracer.record(phase);
    phase = null;
  };
  return {
    traceId: root.traceId,
    mark(name) {
      const at = nowNs();
      close(at);
      phase = { traceId: root.traceId, spanId: spanId(), parentSpanId: root.spanId, name, start: at,
        attributes: { 'dravio.endpoint': name } };
    },
    end({ error = false, paused = null } = {}) {
      const at = nowNs();
      close(at);
      tracer.record({ ...root, name: 'island.command', end: at, error,
        attributes: { 'dravio.endpoint': name, ...(paused ? { 'dravio.paused': paused } : {}) } });
      const ms = k => Math.round((phases[k] ?? 0) * 100) / 100;
      const summary = { trace_id: root.traceId, endpoint, worker_ms: ms('worker.compute'),
        commit_ms: ms('pg.commit'), publish_ms: ms('realm.publish'),
        total_ms: Math.round(Number(at - root.start) / 1e4) / 100, error };
      tracer.slow(summary);
      return summary;
    },
  };
}
