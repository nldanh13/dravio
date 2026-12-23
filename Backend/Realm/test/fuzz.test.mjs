// Seeded fuzzing for everything a realm socket parses before a database call.
// Node is single-threaded, so the realm has no data race like Go's
// "concurrent map writes"; what can still take a whole realm host down is an
// exception outside a command's promise. These decoders run on every frame,
// so they must only ever return a value or throw a player-facing refusal.
//
// Seeds are fixed for CI. Run longer locally:
//   DRAVIO_FUZZ_ITERATIONS=1000000 DRAVIO_FUZZ_SEED=7 node --test test/fuzz.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import { cleanText } from '../alliance.mjs';
import { openSeal, sealKey, sealFrame } from '../seal.mjs';
import { compatible } from '../version.mjs';

const ITERATIONS = Number(process.env.DRAVIO_FUZZ_ITERATIONS ?? 20000);
const SEED = Number(process.env.DRAVIO_FUZZ_SEED ?? 20261221);

function prng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

// Rich-text tags, bidi and zero-width marks, combining marks, surrogate
// halves, emoji, NUL and the Vietnamese letters real names use.
const pieces = ['<', '>', '</', '<size=9999>', '<color=#f00>', '<voffset=-99>', '<sprite=0>', '<noparse>',
  '{', '}', '&lt;', '\u202E', '\u200B', '\u2066', '\u0301', '\uD800', '\uDC00', '🐉', '\0', '\n', '\t',
  'Đảo', 'Rồng', 'ă', 'ơ', 'ư', 'A', 'z', '0', '9', ' ', '  ', '.', ',', '!', '?', '-', ':', '(', ')',
  'Xin chào!', 'http', 'www', '.vn', '@', '#', '%', '\\', '"', "'", '`', 'ﾟ', 'Ａ', 'ｂ'];

function text(rand) {
  const n = Math.floor(rand() * 40);
  let s = '';
  for (let i = 0; i < n; i++) {
    s += rand() < 0.8 ? pieces[Math.floor(rand() * pieces.length)]
      : String.fromCharCode(Math.floor(rand() * 0x10000));
  }
  return rand() < 0.01 ? s.repeat(30) : s;
}

function value(rand, depth = 0) {
  switch (Math.floor(rand() * 9)) {
    case 0: return undefined;
    case 1: return null;
    case 2: return rand() < 0.5;
    case 3: return Math.floor((rand() - 0.5) * 2 ** 40);
    case 4: return [NaN, Infinity, -0, 1.5, 2 ** 53, -1][Math.floor(rand() * 6)];
    case 5: return depth > 2 ? 'x' : [value(rand, depth + 1)];
    case 6: return depth > 2 ? 'x' : { toString: undefined, length: 3, op: value(rand, depth + 1) };
    default: return text(rand);
  }
}

const unsafe = /[<>{}\p{Cc}\p{Cf}\p{Cs}]/u;

test('chat and name filter returns safe text or a refusal for any input', () => {
  const rand = prng(SEED);
  let accepted = 0;
  for (let i = 0; i < ITERATIONS; i++) {
    const input = rand() < 0.9 ? text(rand) : value(rand);
    for (const options of [{ guild: true }, { freeChat: true }, {}]) {
      let out;
      try { out = cleanText(input, options); }
      catch (e) {
        assert.equal(typeof e.publicMessage, 'string', `seed ${SEED} #${i}: ${JSON.stringify(input)} -> ${e.stack}`);
        continue;
      }
      accepted++;
      assert.equal(typeof out, 'string');
      assert.ok(!unsafe.test(out), `seed ${SEED} #${i}: unsafe text accepted ${JSON.stringify(out)}`);
      assert.ok(Array.from(out).length <= (options.guild ? 24 : 200));
    }
  }
  assert.ok(accepted > 0, 'generator never produced a valid message');
});

test('sealed frame decoder never throws and never replays', () => {
  const rand = prng(SEED + 1);
  const token = 'ab'.repeat(32);
  const seal = openSeal(token, 'cd'.repeat(32));
  const key = sealKey(token, seal.nonce);
  let seq = 0;
  for (let i = 0; i < ITERATIONS; i++) {
    let frame;
    const roll = rand();
    if (roll < 0.2) frame = sealFrame(key, JSON.stringify({ op: 'refresh', seq: seq + 1 }));
    else if (roll < 0.5) {
      // Flip, cut or extend a valid frame.
      const valid = sealFrame(key, JSON.stringify({ op: text(rand), seq: seq + 1 }));
      const at = Math.floor(rand() * valid.length);
      frame = rand() < 0.5 ? valid.slice(0, at) + String.fromCharCode(Math.floor(rand() * 128)) + valid.slice(at + 1)
        : rand() < 0.5 ? valid.slice(0, at) : valid + text(rand);
    } else if (roll < 0.6) frame = sealFrame(key, text(rand)); // authentic MAC, hostile JSON
    else frame = rand() < 0.8 ? text(rand) : value(rand);
    let out;
    assert.doesNotThrow(() => { out = seal.open(frame); }, `seed ${SEED} #${i}`);
    if (out === null) continue;
    assert.equal(typeof out, 'object');
    assert.ok(!Array.isArray(out));
    assert.equal(seal.seq, ++seq, 'accepted frame must advance the sequence by one');
    assert.equal(out.seq, undefined);
  }
  assert.ok(seq > 0, 'no valid frame accepted');
});

test('client version check never throws', () => {
  const rand = prng(SEED + 2);
  for (let i = 0; i < ITERATIONS; i++) {
    const v = value(rand);
    assert.equal(typeof compatible(v), 'boolean', `seed ${SEED} #${i}`);
  }
});
