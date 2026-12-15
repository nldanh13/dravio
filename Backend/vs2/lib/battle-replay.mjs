// ENGINE_V1 replay_v1 (D13 Detail §11): compact varint stream, base64 for JSON.
// Header: magic "DRV1", strings and numbers as varints; then sorted events.
// Coordinates are milli-tiles; HP and damage are whole HP. No seed or RNG state.
const KIND = { move: 1, cast: 2, hit: 3, heal: 4, status: 5, reaction: 6, defeat: 7, end: 8 };
const KIND_NAME = Object.fromEntries(Object.entries(KIND).map(([k, v]) => [v, k]));
const idNumber = (id) => { const m = /^(?:STS|REA|SKL)_(\d{3})$/.exec(id); if (m) return Number(m[1]); if (id === 'CC') return 0; if (id === 'BOSS') return 999; return 998; };
const idKind = (id) => (id.startsWith('STS') ? 1 : id.startsWith('REA') ? 2 : id.startsWith('SKL') ? 3 : id === 'BOSS' ? 4 : 0);

class Writer {
  constructor() { this.bytes = []; }
  u(n) { if (!Number.isSafeInteger(n) || n < 0) throw new RangeError('replay varint ' + n); while (n >= 0x80) { this.bytes.push((n % 0x80) | 0x80); n = Math.floor(n / 0x80); } this.bytes.push(n); }
  s(str) { const b = new TextEncoder().encode(str); this.u(b.length); for (const x of b) this.bytes.push(x); }
  out() { return Uint8Array.from(this.bytes); }
}
class Reader {
  constructor(b) { this.b = b; this.i = 0; }
  u() { let n = 0, m = 1, x; do { if (this.i >= this.b.length) throw new RangeError('replay truncated'); x = this.b[this.i++]; n += (x & 0x7f) * m; m *= 0x80; } while (x & 0x80); return n; }
  s() { const len = this.u(); const v = new TextDecoder().decode(this.b.slice(this.i, this.i + len)); this.i += len; return v; }
}

export function encodeReplay(header, events) {
  const w = new Writer();
  for (const c of 'DRV1') w.bytes.push(c.charCodeAt(0));
  w.s(header.engine_version); w.s(header.config_version); w.s(header.battle_id); w.s(header.stage_id);
  w.u(header.ticks); w.u(header.outcome === 'win' ? 1 : 0);
  w.u(header.entities.length);
  for (const e of header.entities) { w.u(e.side === 'player' ? 0 : 1); w.u(e.position); w.s(e.ref); w.u(e.x); w.u(e.y); w.u(e.max_hp); } // max_hp in milli
  w.u(events.length);
  let last = 0;
  for (const ev of events) {
    w.u(KIND[ev.k]); w.u(ev.t - last); last = ev.t;
    switch (ev.k) {
      case 'move': w.u(ev.e); w.u(ev.x); w.u(ev.y); break;
      case 'cast': w.u(ev.e); w.u(ev.skill); w.u(ev.tgt); break;
      case 'hit': w.u(ev.src); w.u(ev.e); w.u(ev.dmg); w.u(ev.flags); w.u(ev.skill); break;
      case 'heal': w.u(ev.src); w.u(ev.e); w.u(ev.amt); w.u(ev.shield); break;
      case 'status': w.u(ev.e); w.u(idKind(ev.s)); w.u(idNumber(ev.s)); w.u(ev.on); break;
      case 'reaction': w.u(ev.e); w.u(idNumber(ev.r)); break;
      case 'defeat': w.u(ev.e); break;
      case 'end': w.u(ev.outcome); break;
      default: throw new TypeError('replay event ' + ev.k);
    }
  }
  return w.out();
}

export function decodeReplay(bytes) {
  const r = new Reader(bytes);
  const magic = String.fromCharCode(...bytes.slice(0, 4));
  if (magic !== 'DRV1') throw new TypeError('replay magic');
  r.i = 4;
  const header = { engine_version: r.s(), config_version: r.s(), battle_id: r.s(), stage_id: r.s(), ticks: r.u(), outcome: r.u() === 1 ? 'win' : 'loss', entities: [] };
  const n = r.u();
  for (let i = 0; i < n; i++) header.entities.push({ side: r.u() === 0 ? 'player' : 'enemy', position: r.u(), ref: r.s(), x: r.u(), y: r.u(), max_hp: r.u() });
  const count = r.u();
  const events = [];
  let t = 0;
  for (let i = 0; i < count; i++) {
    const k = KIND_NAME[r.u()]; t += r.u();
    const ev = { k, t };
    if (k === 'move') Object.assign(ev, { e: r.u(), x: r.u(), y: r.u() });
    else if (k === 'cast') Object.assign(ev, { e: r.u(), skill: r.u(), tgt: r.u() });
    else if (k === 'hit') Object.assign(ev, { src: r.u(), e: r.u(), dmg: r.u(), flags: r.u(), skill: r.u() });
    else if (k === 'heal') Object.assign(ev, { src: r.u(), e: r.u(), amt: r.u(), shield: r.u() });
    else if (k === 'status') Object.assign(ev, { e: r.u(), kind: r.u(), id: r.u(), on: r.u() });
    else if (k === 'reaction') Object.assign(ev, { e: r.u(), id: r.u() });
    else if (k === 'defeat') Object.assign(ev, { e: r.u() });
    else if (k === 'end') Object.assign(ev, { outcome: r.u() });
    else throw new TypeError('replay kind');
    events.push(ev);
  }
  if (r.i !== bytes.length) throw new TypeError('replay trailing bytes');
  return { header, events };
}

export function toBase64(bytes) {
  let s = '';
  for (let i = 0; i < bytes.length; i += 0x8000) s += String.fromCharCode(...bytes.subarray(i, i + 0x8000));
  return btoa(s);
}
