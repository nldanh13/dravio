// Tổng hợp toàn bộ âm thanh của game bằng mã: không mẫu thu, không thư viện, không tệp của người khác.
// Cùng một mã thì ra cùng một bản phối. Cần ffmpeg có libvorbis.
//   node Client/tools/build-audio.mjs            ghi lại mọi tệp trong Client/assets/audio
//   node Client/tools/build-audio.mjs harvest    chỉ ghi các tệp có tên nêu ra
import { spawnSync } from 'node:child_process';
import { mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const RATE = 44100;
const TAU = Math.PI * 2;
const output = fileURLToPath(new URL('../assets/audio/', import.meta.url));

let seed = 1;
const random = () => {
  seed = (seed + 0x6d2b79f5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
};
const noise = () => random() * 2 - 1;

const STEPS = { C: 0, D: 2, E: 4, F: 5, G: 7, A: 9, B: 11 };
/** 'F#5' → Hz */
const hz = name => {
  const [, letter, sharp, octave] = /^([A-G])(#?)(\d)$/.exec(name);
  return 440 * 2 ** ((STEPS[letter] + (sharp ? 1 : 0) + (octave - 4) * 12 - 9) / 12);
};

/** Bản phối stereo. Vòng lặp thì đuôi nốt quấn về đầu nên không có vết nối. */
class Mix {
  constructor(seconds, loop = false) {
    this.length = Math.round(seconds * RATE);
    this.loop = loop;
    this.left = new Float32Array(this.length);
    this.right = new Float32Array(this.length);
    this.sendLeft = new Float32Array(this.length);
    this.sendRight = new Float32Array(this.length);
  }

  /** voice(t, i) trả mẫu mono tại giây t. */
  add(start, seconds, voice, { gain = 1, pan = 0, send = 0.2 } = {}) {
    const first = Math.round(start * RATE), count = Math.round(seconds * RATE);
    const l = gain * Math.cos((pan + 1) * Math.PI / 4), r = gain * Math.sin((pan + 1) * Math.PI / 4);
    const fade = Math.min(count, 200);
    for (let i = 0; i < count; i++) {
      let at = first + i;
      if (at >= this.length) {
        if (!this.loop) break;
        at %= this.length;
      }
      const value = voice(i / RATE, i) * Math.min(1, (count - i) / fade);
      this.left[at] += value * l;
      this.right[at] += value * r;
      this.sendLeft[at] += value * l * send;
      this.sendRight[at] += value * r * send;
    }
  }

  /** Vang phòng kiểu Schroeder. Vòng lặp chạy hai lượt để đuôi vang có sẵn ở đầu. */
  reverb(feedback = 0.8, damp = 0.35) {
    for (const [send, out, spread] of [[this.sendLeft, this.left, 0], [this.sendRight, this.right, 23]]) {
      const combs = [1116, 1188, 1277, 1356, 1422, 1491].map(n => ({ line: new Float32Array(n + spread), at: 0, low: 0 }));
      const passes = [556, 441, 341].map(n => ({ line: new Float32Array(n + spread), at: 0 }));
      for (let turn = this.loop ? 0 : 1; turn < 2; turn++) {
        for (let i = 0; i < this.length; i++) {
          let wet = 0;
          for (const comb of combs) {
            const old = comb.line[comb.at];
            comb.low = old * (1 - damp) + comb.low * damp;
            comb.line[comb.at] = send[i] + comb.low * feedback;
            comb.at = (comb.at + 1) % comb.line.length;
            wet += old;
          }
          for (const pass of passes) {
            const old = pass.line[pass.at];
            pass.line[pass.at] = wet + old * 0.5;
            pass.at = (pass.at + 1) % pass.line.length;
            wet = old - wet * 0.5;
          }
          if (turn === 1) out[i] += wet * 0.22;
        }
      }
    }
    return this;
  }

  /** Đưa đỉnh về mức cho trước (0 đến 1). */
  peak(level) {
    let top = 1e-9;
    for (const side of [this.left, this.right]) for (const v of side) top = Math.max(top, Math.abs(v));
    for (const side of [this.left, this.right]) for (let i = 0; i < this.length; i++) side[i] *= level / top;
    return this;
  }
}

// ── Nhạc cụ: mỗi hàm trả một voice(t) ───────────────────────────────────────

const strike = (t, seconds) => Math.min(1, t * 400) * Math.exp(-t / seconds);
const swell = (t, seconds, attack, release) => Math.min(1, t / attack) * Math.min(1, Math.max(0, seconds - t) / release);

/** Kalimba: thân ấm, tiếng gảy ngắn. */
const kalimba = f => t => strike(t, 0.55) * Math.sin(TAU * f * t) + 0.25 * strike(t, 0.18) * Math.sin(TAU * 2 * f * t) + 0.12 * strike(t, 0.05) * Math.sin(TAU * 5.4 * f * t);
/** Mộc cầm. */
const marimba = f => t => strike(t, 0.28) * Math.sin(TAU * f * t) + 0.3 * strike(t, 0.06) * Math.sin(TAU * 3.93 * f * t);
/** Hộp nhạc cho ban đêm. */
const musicBox = f => t => strike(t, 1.1) * Math.sin(TAU * f * t) + 0.35 * strike(t, 0.5) * Math.sin(TAU * 2.004 * f * t) + 0.1 * strike(t, 0.12) * Math.sin(TAU * 6.3 * f * t);
const bass = f => t => strike(t, 0.7) * (Math.sin(TAU * f * t) + 0.35 * Math.sin(TAU * 2 * f * t) + 0.1 * Math.sin(TAU * 3 * f * t));

/** Sáo: rung nhẹ sau khi vào nốt, có hơi thở. */
const flute = (f, seconds) => {
  let phase = 0, breath = 0;
  return t => {
    phase += TAU * f * (1 + 0.004 * Math.min(1, t * 2) * Math.sin(TAU * 5.1 * t)) / RATE;
    breath += (noise() - breath) * 0.12;
    return swell(t, seconds, 0.06, 0.14) * (Math.sin(phase) + 0.22 * Math.sin(2 * phase) + 0.09 * Math.sin(3 * phase) + 0.12 * breath);
  };
};

/** Nền êm: hai lớp lệch cao độ rất nhẹ. */
const pad = (f, seconds) => t => {
  let v = 0;
  for (let n = 1; n <= 5; n++) v += (Math.sin(TAU * f * n * 1.0015 * t) + Math.sin(TAU * f * n * 0.9985 * t + n)) / n ** 1.9;
  return 0.5 * v * swell(t, seconds, seconds * 0.3, seconds * 0.35);
};

/** Dây kéo ngắn cho trận đánh. */
const strings = f => t => {
  let v = 0;
  for (let n = 1; n <= 9; n++) v += Math.sin(TAU * f * n * t) / n * Math.exp(-n * t * 3);
  return v * Math.min(1, t * 120) * Math.exp(-t / 0.16);
};

const drum = (from, to, seconds) => {
  let phase = 0;
  return t => {
    phase += TAU * (to + (from - to) * Math.exp(-t * 28)) / RATE;
    return strike(t, seconds) * Math.sin(phase) + 0.25 * noise() * Math.exp(-t * 90);
  };
};

/** Nhiễu lọc dải, tần số cắt đổi theo t. */
const hiss = (low, high, shape) => {
  let a = 0, b = 0;
  return t => {
    const x = noise();
    a += (x - a) * Math.min(1, TAU * (typeof high === 'function' ? high(t) : high) / RATE);
    b += (a - b) * Math.min(1, TAU * (typeof low === 'function' ? low(t) : low) / RATE);
    return (a - b) * shape(t);
  };
};

/** Tiếng trượt cao độ, dùng cho chim, rồng và bong bóng. */
const glide = (from, to, seconds, { bright = 0.15, wobble = 0, speed = 0 } = {}) => {
  let phase = 0;
  return t => {
    const u = Math.min(1, t / seconds);
    phase += TAU * (from + (to - from) * u + wobble * Math.sin(TAU * speed * t)) / RATE;
    return Math.sin(Math.PI * u) ** 0.7 * (Math.sin(phase) + bright * Math.sin(2 * phase) + bright * 0.5 * Math.sin(3 * phase));
  };
};

// ── Bản nhạc ────────────────────────────────────────────────────────────────

/** 'D5:1 r:.5' → gọi play(nốt, phách bắt đầu, số phách). Dấu | chỉ để dễ đọc. */
function tune(text, from, play) {
  let beat = from;
  for (const token of text.replaceAll('|', ' ').trim().split(/\s+/)) {
    const [note, length] = token.split(':');
    if (note !== 'r') play(note, beat, Number(length));
    beat += Number(length);
  }
}

const CHORDS = {
  G: ['G2', 'G3', 'B3', 'D4'], Em: ['E2', 'E3', 'G3', 'B3'], C: ['C3', 'C4', 'E4', 'G4'], D: ['D3', 'D4', 'F#4', 'A4'],
  Am: ['A2', 'A3', 'C4', 'E4'], Bm: ['B2', 'B3', 'D4', 'F#4'], A: ['A2', 'A3', 'C#4', 'E4'], B: ['B2', 'B3', 'D#4', 'F#4'],
};

function islandDay() {
  const beat = 60 / 84, mix = new Mix(96 * beat, true);
  const themeA = 'D5:1 G5:1 B5:1.5 A5:.5 | G5:2 E5:1 G5:1 | E5:1.5 D5:.5 C5:1 E5:1 | D5:3 r:1 | D5:1 G5:1 B5:1.5 D6:.5 | B5:2 A5:1 G5:1 | E5:1 G5:1 A5:1 F#5:1 | G5:3 r:1';
  const themeB = 'E5:.5 G5:.5 C6:2 B5:1 | B5:1 D6:.5 B5:.5 G5:2 | A5:1 C6:1 E6:1 C6:1 | B5:3 r:1 | G5:.5 A5:.5 C6:1.5 B5:.5 A5:1 | B5:1.5 G5:.5 D5:2 | E5:1 A5:1 C6:1 B5:1 | A5:3 r:1';
  const chords = ['G Em C D G Em C G', 'C G Am Em C G Am D', 'G Em C D G Em C G'].join(' ').split(' ');
  chords.forEach((name, bar) => {
    const [low, ...notes] = CHORDS[name], at = bar * 4;
    mix.add(at * beat, 2, bass(hz(low)), { gain: 0.3, send: 0.05 });
    mix.add((at + 2.5) * beat, 1.4, bass(hz(low)), { gain: 0.2, send: 0.05 });
    notes.forEach((note, i) => mix.add(at * beat, 5 * beat, pad(hz(note), 5 * beat), { gain: 0.055, pan: (i - 1) * 0.5, send: 0.5 }));
    [0, 1, 2, 1, 0, 2, 1, 2].forEach((pick, i) =>
      mix.add((at + i / 2) * beat, 0.9, marimba(hz(notes[pick]) * (i === 5 ? 2 : 1)), { gain: 0.13 + (i % 4 === 0 ? 0.04 : 0), pan: -0.35, send: 0.25 }));
    if (bar >= 8) for (const i of [1, 3]) mix.add((at + i) * beat, 0.09, hiss(5000, 11000, t => strike(t, 0.03)), { gain: 0.09, pan: 0.45, send: 0.1 });
  });
  const pluck = (note, at, length) => mix.add(at * beat, 1.6, kalimba(hz(note)), { gain: 0.36, pan: 0.12, send: 0.35 });
  const blow = (note, at, length) => mix.add(at * beat, length * beat + 0.08, flute(hz(note), length * beat + 0.08), { gain: 0.13, pan: 0.2, send: 0.5 });
  tune(themeA, 0, pluck);
  tune(themeB, 32, blow);
  tune(themeA, 64, pluck);
  tune(themeA, 64, blow);
  // Chim đảo, thưa và nhỏ.
  for (const [at, base] of [[14.6, 2900], [29.2, 3400], [30.1, 3200], [47, 2700], [61.4, 3300], [79, 3000], [93, 2800]])
    for (let i = 0; i < 3; i++) mix.add(at * beat + i * 0.13, 0.09, glide(base * (1 + i * 0.05), base * 1.25, 0.09, { bright: 0.05 }), { gain: 0.022, pan: base > 3000 ? 0.7 : -0.7, send: 0.6 });
  return mix.reverb(0.8);
}

function islandNight() {
  const beat = 60 / 66, mix = new Mix(64 * beat, true);
  const theme = 'F#5:2 A5:1 D6:1 | B5:3 A5:1 | F#5:1 A5:1 D5:2 | E5:4 | D5:1 F#5:1 B5:2 | A5:1 G5:1 B5:2 | G5:1 E5:1 B4:2 | E5:3 r:1 | '
    + 'D6:2 C#6:1 B5:1 | B5:2 D6:2 | A5:3 F#5:1 | E5:2 C#5:2 | D5:1 F#5:1 A5:2 | G5:2 B5:2 | A5:1 G5:1 E5:1 C#5:1 | D5:4';
  'Bm G D A Bm G Em A Bm G D A Bm G A D'.split(' ').forEach((name, bar) => {
    const [low, ...notes] = CHORDS[name], at = bar * 4;
    mix.add(at * beat, 3, bass(hz(low)), { gain: 0.2, send: 0.1 });
    notes.forEach((note, i) => mix.add(at * beat, 5.5 * beat, pad(hz(note), 5.5 * beat), { gain: 0.085, pan: (i - 1) * 0.6, send: 0.6 }));
    [0, 1, 2, 1].forEach((pick, i) => mix.add((at + i) * beat, 1.6, kalimba(hz(notes[pick])), { gain: 0.09, pan: -0.4, send: 0.45 }));
  });
  tune(theme, 0, (note, at) => mix.add(at * beat, 3.2, musicBox(hz(note)), { gain: 0.2, pan: 0.15, send: 0.5 }));
  // Dế: từng chùm ngắn, rất nhỏ.
  for (let at = 1; at < 62; at += 4.5)
    for (let i = 0; i < 4; i++) mix.add(at * beat + i * 0.07, 0.045, glide(4300, 4350, 0.045, { bright: 0 }), { gain: 0.008, pan: at % 9 === 1 ? 0.8 : -0.8, send: 0.4 });
  return mix.reverb(0.86, 0.45);
}

function battle() {
  const beat = 60 / 126, mix = new Mix(128 * beat, true);
  const themeA = 'E5:1.5 G5:.5 B5:2 | A5:1 G5:1 F#5:1 E5:1 | G5:1.5 E5:.5 C5:2 | D5:1 F#5:1 A5:2 | E5:1.5 G5:.5 B5:2 | D6:1 B5:1 A5:1 G5:1 | E5:1 G5:1 C6:1 B5:1 | B5:3 r:1';
  const themeB = 'C6:1.5 B5:.5 A5:2 | B5:1.5 A5:.5 G5:2 | G5:1 C6:1 E6:1 D6:1 | D6:2 B5:2 | C6:1.5 B5:.5 A5:2 | B5:1 G5:1 E5:2 | F#5:1 A5:1 D6:1 C6:1 | B5:3 r:1';
  const verse = 'Em Em C D Em Em C B';
  [verse, verse, 'Am Em C G Am Em D B', verse].join(' ').split(' ').forEach((name, bar) => {
    const [low, root, third, fifth] = CHORDS[name], at = bar * 4;
    [root, root, fifth, root, third, root, fifth, third].forEach((note, i) =>
      mix.add((at + i / 2) * beat, 0.5, strings(hz(note)), { gain: i % 4 === 0 ? 0.17 : 0.12, pan: -0.3, send: 0.2 }));
    for (const i of [0, 1.5, 2]) mix.add((at + i) * beat, 0.9, bass(hz(low)), { gain: 0.26, send: 0.05 });
    for (const i of [0, 2.5]) mix.add((at + i) * beat, 0.5, drum(150, 52, 0.17), { gain: 0.42, send: 0.12 });
    for (const i of [1, 3]) mix.add((at + i) * beat, 0.35, drum(260, 130, 0.09), { gain: 0.24, pan: 0.2, send: 0.25 });
    if (bar >= 8) for (let i = 0; i < 8; i++) mix.add((at + i / 2) * beat, 0.06, hiss(6000, 12000, t => strike(t, 0.018)), { gain: i % 2 ? 0.1 : 0.06, pan: 0.5, send: 0.05 });
    if (bar % 8 === 7) [2, 2.5, 3, 3.25, 3.5, 3.75].forEach((i, n) => mix.add((at + i) * beat, 0.4, drum(230 - n * 18, 110 - n * 8, 0.12), { gain: 0.26, pan: n / 5 - 0.5, send: 0.25 }));
    if (bar >= 16) [third, fifth].forEach((note, i) => mix.add(at * beat, 4.4 * beat, pad(hz(note), 4.4 * beat), { gain: 0.05, pan: i - 0.5, send: 0.4 }));
  });
  const lead = (note, at, length) => {
    mix.add(at * beat, length * beat + 0.05, flute(hz(note), length * beat + 0.05), { gain: 0.15, pan: 0.15, send: 0.35 });
    mix.add(at * beat, 0.8, marimba(hz(note)), { gain: 0.15, pan: 0.15, send: 0.25 });
  };
  tune(themeA, 32, lead);
  tune(themeB, 64, lead);
  tune(themeA, 96, lead);
  return mix.reverb(0.74);
}

/** Ra khơi: nhịp ba đong đưa như mạn thuyền, sáo gọi rồi kalimba đáp. */
function explore() {
  const beat = 60 / 108, mix = new Mix(96 * beat, true);
  const call = 'D5:2 A5:1 | B5:2 A5:1 | F#5:1.5 E5:.5 D5:1 | E5:3 | D5:2 A5:1 | B5:1 D6:1 B5:1 | A5:1.5 F#5:.5 E5:1 | D5:3';
  const answer = 'G5:1 B5:1 D6:1 | C#6:2 A5:1 | B5:1 A5:1 F#5:1 | A5:3 | G5:1 B5:1 D6:1 | E6:2 D6:1 | C#6:1 B5:1 A5:1 | A5:3';
  const chords = ['D G D A D G A D', 'G A Bm D G Em A A', 'D G D A D G A D', 'G A Bm D G Em A A'].join(' ').split(' ');
  chords.forEach((name, bar) => {
    const [low, ...notes] = CHORDS[name], at = bar * 3;
    mix.add(at * beat, 1.6, bass(hz(low)), { gain: 0.3, send: 0.06 });
    if (bar % 2) mix.add((at + 2) * beat, 0.8, bass(hz(low)), { gain: 0.16, send: 0.06 });
    notes.forEach((note, i) => mix.add(at * beat, 3.8 * beat, pad(hz(note), 3.8 * beat), { gain: 0.06, pan: (i - 1) * 0.55, send: 0.5 }));
    [0, 1, 2, 1, 2, 1].forEach((pick, i) => mix.add((at + i / 2) * beat, 0.8, marimba(hz(notes[pick])), { gain: i === 0 ? 0.16 : 0.11, pan: -0.35, send: 0.25 }));
    // Tay chèo: phách một nặng, phách ba nhẹ.
    mix.add(at * beat, 0.4, drum(140, 60, 0.13), { gain: 0.24, send: 0.15 });
    if (bar >= 8) mix.add((at + 2) * beat, 0.09, hiss(4500, 10000, t => strike(t, 0.03)), { gain: 0.08, pan: 0.45, send: 0.1 });
  });
  const blow = (note, at, length) => mix.add(at * beat, length * beat + 0.08, flute(hz(note), length * beat + 0.08), { gain: 0.15, pan: 0.18, send: 0.5 });
  const pluck = (note, at) => mix.add(at * beat, 1.6, kalimba(hz(note)), { gain: 0.32, pan: 0.1, send: 0.35 });
  tune(call, 0, blow);
  tune(answer, 24, pluck);
  tune(call, 48, blow);
  tune(call, 48, pluck);
  tune(answer, 72, blow);
  return mix.reverb(0.82);
}

/** Gió bão: nền gào trầm, thêm những cơn rít lên xuống. Liền hai đầu như tiếng sóng. */
function storm() {
  const seconds = 24, mix = new Mix(seconds, true);
  for (const [side, shift] of [[mix.left, 0], [mix.right, 0.9]]) {
    const raw = Float32Array.from({ length: mix.length }, noise);
    let low = 0, deep = 0, band = 0, slow = 0;
    for (let turn = 0; turn < 2; turn++) for (let i = 0; i < mix.length; i++) {
      const t = i / RATE + shift;
      const gust = (0.5 - 0.5 * Math.cos(TAU * 3 * t / seconds)) ** 2 + 0.6 * (0.5 - 0.5 * Math.cos(TAU * 5 * t / seconds + 1)) ** 3;
      low += (raw[i] - low) * 0.03;
      deep += (low - deep) * 0.008;
      // Lọc cộng hưởng: tần số tiếng rít trôi theo cơn gió.
      const f = 2 * Math.sin(Math.PI * (420 + 520 * gust) / RATE);
      slow += f * band;
      band += f * (raw[i] - slow - 0.09 * band);
      side[i] = (low - deep) * (0.7 + 0.8 * gust) + band * 0.035 * (0.15 + gust);
    }
  }
  return mix;
}

/** Sóng và gió. Nhiễu dài đúng một vòng và chạy hai lượt nên hai đầu liền nhau. */
function sea() {
  const seconds = 32, mix = new Mix(seconds, true);
  for (const [side, shift] of [[mix.left, 0], [mix.right, 0.6]]) {
    const raw = Float32Array.from({ length: mix.length }, noise);
    let a = 0, b = 0, c = 0, wind = 0;
    for (let turn = 0; turn < 2; turn++) for (let i = 0; i < mix.length; i++) {
      const t = i / RATE + shift;
      const wave = (0.5 - 0.5 * Math.cos(TAU * 4 * t / seconds)) ** 2 + 0.55 * (0.5 - 0.5 * Math.cos(TAU * 3 * t / seconds + 2)) ** 3;
      a += (raw[i] - a) * (0.03 + 0.09 * wave);
      b += (a - b) * 0.01;
      c += (raw[i] - c) * 0.018;
      wind += (c - wind) * 0.006;
      side[i] = (a - b) * (0.12 + wave) + (c - wind) * 0.5 * (0.6 + 0.4 * Math.sin(TAU * 2 * t / seconds));
    }
  }
  return mix;
}

/** Đêm trên đảo: hai con dế đối nhau, lá xào xạc và một loài chim đêm gọi rất thưa. */
function night() {
  const seconds = 28, mix = new Mix(seconds, true);
  const cricket = (start, pitch, pan, gain) => {
    for (let i = 0; i < 5; i++) mix.add(start + i * 0.062, 0.042, glide(pitch, pitch * 1.012, 0.042, { bright: 0.04 }), { gain, pan, send: 0.3 });
  };
  for (let at = 0.3; at < seconds; at += 1.4) cricket(at + random() * 0.18, 3650, -0.7, 0.11 + random() * 0.04);
  for (let at = 0.95; at < seconds; at += 2) if (random() < 0.75) cricket(at + random() * 0.25, 4120, 0.75, 0.07 + random() * 0.03);
  for (const [at, pan] of [[3, -0.4], [11.5, 0.5], [20, 0.1]])
    mix.add(at, 3.6, hiss(700, 2600, t => Math.sin(Math.PI * Math.min(1, t / 3.6)) ** 2), { gain: 0.32, pan, send: 0.2 });
  for (const [at, pan] of [[7.2, 0.6], [22.6, -0.5]]) {
    mix.add(at, 0.34, glide(430, 400, 0.34, { bright: 0.06 }), { gain: 0.24, pan, send: 0.8 });
    mix.add(at + 0.5, 0.62, glide(415, 350, 0.62, { bright: 0.06, wobble: 5, speed: 7 }), { gain: 0.26, pan, send: 0.8 });
  }
  return mix.reverb(0.84, 0.5);
}

// ── Hiệu ứng ────────────────────────────────────────────────────────────────

const sfx = (seconds, build, room = 0.7) => () => {
  const mix = new Mix(seconds);
  build((start, length, voice, options) => mix.add(start, length, voice, { send: 0.15, ...options }));
  return mix.reverb(room, 0.4);
};
const chime = (add, notes, step, gain = 0.5) => notes.forEach((note, i) => add(i * step, 1.1, kalimba(hz(note)), { gain, pan: (i % 2) * 0.3 - 0.15, send: 0.35 }));

/** Tên tệp trùng tên cue trong scripts/core/audio_manager.gd. Số thứ hai là đỉnh âm. */
const SFX = {
  tap: [0.28, sfx(0.14, add => add(0, 0.1, marimba(620), { gain: 1 }))],
  primary: [0.36, sfx(0.4, add => { add(0, 0.3, marimba(hz('G4'))); add(0.05, 0.32, kalimba(hz('D5')), { gain: 0.8 }); })],
  panel_open: [0.26, sfx(0.4, add => { add(0, 0.22, hiss(300, t => 900 + 6000 * t, t => Math.sin(Math.PI * Math.min(1, t / 0.22))), { gain: 1.2 }); add(0.05, 0.3, marimba(hz('E5')), { gain: 0.4 }); })],
  panel_close: [0.24, sfx(0.35, add => { add(0, 0.18, hiss(250, t => 2400 - 9000 * t, t => Math.sin(Math.PI * Math.min(1, t / 0.18))), { gain: 1.2 }); add(0.02, 0.25, marimba(hz('B4')), { gain: 0.35 }); })],
  denied: [0.32, sfx(0.45, add => { add(0, 0.25, marimba(hz('E4'))); add(0.1, 0.3, marimba(hz('C4')), { gain: 0.9 }); })],
  chirp: [0.34, sfx(0.5, add => { add(0, 0.13, glide(620, 980, 0.13, { bright: 0.35, wobble: 30, speed: 34 })); add(0.14, 0.2, glide(900, 640, 0.2, { bright: 0.4, wobble: 45, speed: 30 }), { gain: 0.9 }); })],
  feed: [0.42, sfx(0.75, add => { for (const at of [0, 0.13, 0.26]) add(at, 0.07, hiss(500, 2600, t => strike(t, 0.02)), { gain: 1.6 }); add(0.36, 0.2, glide(520, 860, 0.2, { bright: 0.3, wobble: 25, speed: 28 }), { gain: 0.6 }); })],
  build_start: [0.5, sfx(0.75, add => { for (const at of [0, 0.17, 0.34]) { add(at, 0.2, drum(420, 190, 0.05), { gain: 0.9 }); add(at, 0.1, marimba(900 + at * 300), { gain: 0.35 }); } })],
  egg_start: [0.42, sfx(1.4, add => { add(0, 0.5, glide(300, 440, 0.5, { bright: 0.1 }), { gain: 0.35 }); chime(add, ['G4', 'D5', 'G5'], 0.14, 0.4); }, 0.8)],
  battle_start: [0.6, sfx(1.5, add => { add(0, 0.7, drum(170, 55, 0.25)); add(0.2, 0.7, drum(170, 55, 0.25), { gain: 0.9 }); for (const n of ['E4', 'B4', 'E5']) add(0.4, 0.8, flute(hz(n), 0.8), { gain: 0.22, send: 0.4 }); add(0.4, 0.8, drum(190, 60, 0.3)); }, 0.8)],
  hit: [0.5, sfx(0.35, add => { add(0, 0.25, drum(320, 85, 0.07)); add(0, 0.08, hiss(700, 5000, t => strike(t, 0.02)), { gain: 1.2 }); })],
  skill: [0.5, sfx(0.9, add => { add(0, 0.5, hiss(400, t => 1200 + 9000 * t, t => Math.sin(Math.PI * Math.min(1, t / 0.5)) ** 2), { gain: 1.4 }); chime(add, ['E5', 'B5', 'E6'], 0.06, 0.35); }, 0.78)],
  heal: [0.4, sfx(1.1, add => chime(add, ['C5', 'E5', 'G5', 'C6'], 0.08, 0.4), 0.82)],
  shield: [0.42, sfx(0.9, add => { for (const f of [392, 587, 1046]) add(0, 0.7, musicBox(f), { gain: 0.35, send: 0.4 }); add(0, 0.15, drum(260, 140, 0.06), { gain: 0.5 }); }, 0.78)],
  down: [0.42, sfx(0.8, add => { add(0, 0.4, glide(520, 230, 0.4, { bright: 0.25, wobble: 18, speed: 16 })); add(0.36, 0.3, drum(140, 60, 0.09), { gain: 0.7 }); })],
  harvest: [0.46, sfx(1.0, add => { add(0, 0.12, hiss(900, 5000, t => strike(t, 0.04)), { gain: 0.8 }); chime(add, ['D5', 'G5', 'B5', 'D6'], 0.055, 0.4); }, 0.76)],
  build_done: [0.55, sfx(1.7, add => { add(0, 0.2, drum(420, 190, 0.05), { gain: 0.7 }); chime(add, ['G4', 'B4', 'D5', 'G5'], 0.12, 0.45); for (const n of ['G4', 'B4', 'D5']) add(0.36, 1.1, pad(hz(n), 1.1), { gain: 0.16, send: 0.4 }); }, 0.8)],
  level_up: [0.55, sfx(1.8, add => { chime(add, ['C5', 'E5', 'G5', 'C6', 'E6'], 0.085, 0.42); add(0.34, 0.9, flute(hz('C6'), 0.9), { gain: 0.16, send: 0.5 }); }, 0.82)],
  hatch: [0.55, sfx(2.2, add => {
    for (const at of [0, 0.16, 0.28]) add(at, 0.09, hiss(1500, 7000, t => strike(t, 0.014)), { gain: 1.8, pan: at - 0.1 });
    add(0.46, 0.16, glide(700, 1150, 0.16, { bright: 0.35, wobble: 35, speed: 34 }), { gain: 0.55 });
    add(0.64, 0.24, glide(1100, 820, 0.24, { bright: 0.35, wobble: 45, speed: 30 }), { gain: 0.5 });
    ['G5', 'B5', 'D6', 'G6'].forEach((n, i) => add(0.9 + i * 0.08, 1.1, kalimba(hz(n)), { gain: 0.3, send: 0.45 }));
  }, 0.83)],
  hatch_rare: [0.58, sfx(3.0, add => {
    for (const at of [0, 0.14, 0.24]) add(at, 0.09, hiss(1500, 7000, t => strike(t, 0.014)), { gain: 1.6, pan: at - 0.1 });
    ['D5', 'G5', 'B5', 'D6', 'G6', 'B6'].forEach((n, i) => add(0.34 + i * 0.075, 1.6, musicBox(hz(n)), { gain: 0.24, pan: i / 5 - 0.5, send: 0.5 }));
    for (const n of ['G3', 'D4', 'B4', 'G4']) add(0.8, 1.9, pad(hz(n), 1.9), { gain: 0.17, send: 0.5 });
    [['D5', 0.8, 0.24], ['G5', 1.04, 0.24], ['B5', 1.28, 1.1]].forEach(([n, at, long]) => add(at, long, flute(hz(n), long), { gain: 0.24, send: 0.45 }));
    add(0.8, 0.6, drum(150, 55, 0.25), { gain: 0.6 });
  }, 0.86)],
  evolve: [0.56, sfx(2.8, add => {
    add(0, 0.9, glide(220, 880, 0.9, { bright: 0.2, wobble: 10, speed: 9 }), { gain: 0.3, send: 0.4 });
    add(0, 0.9, hiss(500, t => 1500 + 7000 * t, t => Math.min(1, t / 0.8) ** 2 * Math.max(0, 1 - Math.max(0, t - 0.8) * 10)), { gain: 0.7 });
    for (const n of ['D4', 'A4', 'D5', 'F#5']) add(0.86, 1.6, pad(hz(n), 1.6), { gain: 0.17, send: 0.5 });
    ['A5', 'D6', 'F#6'].forEach((n, i) => add(0.86 + i * 0.1, 1.2, kalimba(hz(n)), { gain: 0.34, send: 0.45 }));
    add(0.86, 0.6, drum(150, 55, 0.25), { gain: 0.7 });
  }, 0.86)],
  research_start: [0.4, sfx(1.1, add => { for (const at of [0, 0.09]) add(at, 0.12, hiss(1200, 5200, t => Math.sin(Math.PI * Math.min(1, t / 0.12))), { gain: 0.8, pan: at * 4 - 0.2 }); chime(add, ['A4', 'E5'], 0.16, 0.42); }, 0.8)],
  reaction: [0.4, sfx(0.9, add => { add(0, 0.05, hiss(2400, 900, t => 1 - t / 0.05), { gain: 0.7 }); chime(add, ['E5', 'B5'], 0.07, 0.42); }, 0.8)],
  research_done: [0.5, sfx(1.7, add => { chime(add, ['A4', 'C#5', 'E5', 'A5'], 0.1, 0.4); add(0.4, 1.1, musicBox(hz('E6')), { gain: 0.26, send: 0.5 }); }, 0.84)],
  loss: [0.46, sfx(2.2, add => { ['B4', 'G4', 'E4'].forEach((n, i) => add(i * 0.24, 1.2, kalimba(hz(n)), { gain: 0.45, send: 0.4 })); for (const n of ['E3', 'G3', 'B3']) add(0.48, 1.5, pad(hz(n), 1.5), { gain: 0.16, send: 0.4 }); }, 0.82)],
  win: [0.62, sfx(2.8, add => {
    add(0, 0.5, drum(170, 60, 0.2), { gain: 0.8 });
    [['G4', 0], ['G4', 0.16], ['G4', 0.32], ['D5', 0.48], ['B4', 0.8], ['D5', 0.96], ['G5', 1.12]].forEach(([n, at], i) => { add(at, i === 6 ? 1.1 : 0.22, flute(hz(n), i === 6 ? 1.1 : 0.22), { gain: 0.32, send: 0.4 }); add(at, 1, kalimba(hz(n)), { gain: 0.32, send: 0.35 }); });
    for (const n of ['G3', 'B3', 'D4']) add(1.12, 1.4, pad(hz(n), 1.4), { gain: 0.16, send: 0.4 });
    add(1.12, 0.6, drum(170, 60, 0.25), { gain: 0.9 });
  }, 0.82)],
};

/**
 * Giọng rồng theo nguyên tố, cao độ của rồng thiếu niên cỡ vừa. Tuổi, cỡ và loài chỉ đổi cao độ lúc phát,
 * xem AudioManager.dragon_pitch.
 */
const VOICES = {
  fire: add => { add(0, 0.16, glide(430, 640, 0.16, { bright: 0.75, wobble: 60, speed: 42 })); add(0.12, 0.22, hiss(500, 3200, t => strike(t, 0.07)), { gain: 0.8 }); add(0.17, 0.24, glide(600, 380, 0.24, { bright: 0.7, wobble: 55, speed: 38 }), { gain: 0.8 }); },
  water: add => { for (const [at, f] of [[0, 480], [0.1, 620], [0.2, 800]]) add(at, 0.11, glide(f, f * 1.5, 0.11, { bright: 0.1 }), { gain: 0.9, send: 0.3 }); },
  wood: add => { add(0, 0.12, glide(560, 760, 0.12, { bright: 0.3, wobble: 25, speed: 26 })); add(0.13, 0.2, glide(720, 540, 0.2, { bright: 0.3, wobble: 30, speed: 22 }), { gain: 0.9 }); add(0.02, 0.2, marimba(380), { gain: 0.4 }); },
  wind: add => { add(0, 0.42, flute(740, 0.42), { gain: 0.8, send: 0.4 }); add(0.14, 0.26, glide(780, 1120, 0.26, { bright: 0.1, wobble: 20, speed: 12 }), { gain: 0.5, send: 0.4 }); },
  earth: add => { add(0, 0.2, glide(260, 330, 0.2, { bright: 0.6, wobble: 28, speed: 24 })); add(0.18, 0.28, glide(320, 210, 0.28, { bright: 0.55, wobble: 26, speed: 20 }), { gain: 0.9 }); add(0, 0.2, drum(180, 90, 0.08), { gain: 0.5 }); },
  ice: add => { add(0, 0.15, glide(880, 1180, 0.15, { bright: 0.15, wobble: 18, speed: 40 }), { gain: 0.8 }); add(0.08, 0.6, musicBox(1760), { gain: 0.3, send: 0.5 }); add(0.16, 0.2, glide(1150, 960, 0.2, { bright: 0.15, wobble: 18, speed: 40 }), { gain: 0.6 }); },
  lightning: add => { for (const at of [0, 0.08, 0.16]) add(at, 0.07, glide(620 + at * 1500, 1000 + at * 1500, 0.07, { bright: 0.8, wobble: 80, speed: 60 })); add(0.02, 0.1, hiss(2500, 9000, t => strike(t, 0.015)), { gain: 0.8 }); },
  light: add => { add(0, 0.2, glide(660, 880, 0.2, { bright: 0.15, wobble: 12, speed: 18 }), { gain: 0.8 }); add(0.1, 0.6, kalimba(hz('A5')), { gain: 0.35, send: 0.5 }); add(0.2, 0.24, glide(880, 990, 0.24, { bright: 0.15, wobble: 12, speed: 18 }), { gain: 0.6 }); },
  dark: add => { add(0, 0.42, glide(360, 270, 0.42, { bright: 0.45, wobble: 45, speed: 14 }), { send: 0.4 }); add(0.05, 0.36, glide(545, 400, 0.36, { bright: 0.2, wobble: 30, speed: 11 }), { gain: 0.45, send: 0.4 }); },
};
for (const [element, build] of Object.entries(VOICES)) SFX['voice_' + element] = [0.36, sfx(0.7, build)];

/** Tiếng nhỏ quanh người và rồng ở gần camera, xem scripts/world/near_sounds.gd. */
const soft = (seconds, low, high) => hiss(low, high, t => Math.sin(Math.PI * Math.min(1, t / seconds)) ** 1.5);
const NEAR = {
  shoe: [0.3, sfx(0.16, add => { add(0, 0.08, drum(190, 95, 0.025), { gain: 0.8 }); add(0.005, 0.09, soft(0.09, 900, 3200), { gain: 0.9 }); }, 0.5)],
  paw: [0.3, sfx(0.18, add => { add(0, 0.1, drum(150, 80, 0.03), { gain: 0.9 }); add(0.01, 0.12, soft(0.12, 500, 1900), { gain: 0.8 }); }, 0.5)],
  stomp: [0.42, sfx(0.34, add => { add(0, 0.28, drum(110, 48, 0.08)); add(0.01, 0.16, soft(0.16, 250, 1200), { gain: 0.8 }); }, 0.6)],
  slither: [0.24, sfx(0.45, add => add(0, 0.42, soft(0.42, 700, 2600)), 0.5)],
  hammer: [0.4, sfx(0.3, add => { add(0, 0.16, drum(520, 240, 0.035), { gain: 0.9 }); add(0, 0.12, marimba(760), { gain: 0.45 }); add(0, 0.03, hiss(1500, 6000, t => strike(t, 0.008)), { gain: 0.8 }); }, 0.62)],
  splash: [0.5, sfx(0.95, add => { add(0, 0.2, drum(170, 60, 0.07), { gain: 0.8 }); add(0, 0.5, hiss(500, 5200, t => strike(t, 0.13)), { gain: 1 }); add(0.1, 0.7, hiss(1400, 6500, t => strike(t, 0.2)), { gain: 0.4, send: 0.2 }); for (const [at, f] of [[0.3, 420], [0.4, 610], [0.52, 500], [0.62, 760]]) add(at, 0.08, glide(f, f * 1.6, 0.08, { bright: 0.1 }), { gain: 0.35 }); }, 0.6)],
  shake: [0.3, sfx(1.1, add => { for (let i = 0; i < 9; i++) add(i * 0.095, 0.1, soft(0.1, 700, 3600), { gain: 0.5 + 0.5 * Math.sin(Math.PI * (i + 1) / 10) }); for (const [at, f] of [[0.35, 900], [0.55, 1150], [0.8, 980]]) add(at, 0.05, glide(f, f * 1.4, 0.05, { bright: 0.1 }), { gain: 0.2 }); }, 0.5)],
  puff: [0.34, sfx(0.8, add => { add(0, 0.7, soft(0.7, 350, 2400), { gain: 0.9 }); add(0.05, 0.4, hiss(200, 900, t => strike(t, 0.16)), { gain: 0.6 }); }, 0.6)],
  stroke: [0.24, sfx(0.4, add => add(0, 0.34, soft(0.34, 1200, 4800)), 0.5)],
};

const MUSIC = { island_day: [0.42, islandDay], island_night: [0.36, islandNight], explore: [0.42, explore], battle: [0.44, battle], sea: [0.14, sea], storm: [0.2, storm], night: [0.12, night] };

function write(file, mix, quality) {
  mkdirSync(dirname(file), { recursive: true });
  const pcm = new Float32Array(mix.length * 2);
  for (let i = 0; i < mix.length; i++) {
    pcm[i * 2] = mix.left[i];
    pcm[i * 2 + 1] = mix.right[i];
  }
  const run = spawnSync('ffmpeg', ['-v', 'error', '-y', '-f', 'f32le', '-ar', String(RATE), '-ac', '2', '-i', 'pipe:0',
    '-c:a', 'libvorbis', '-q:a', String(quality), '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', file],
  { input: Buffer.from(pcm.buffer), stdio: ['pipe', 'inherit', 'inherit'] });
  if (run.error || run.status !== 0) throw run.error ?? Error('ffmpeg lỗi với ' + file);
}

const wanted = process.argv.slice(2);
for (const name of wanted) if (!SFX[name] && !NEAR[name] && !MUSIC[name]) throw Error('Không có âm tên ' + name);
for (const [folder, set, quality] of [['sfx', SFX, 3], ['near', NEAR, 3], ['music', MUSIC, 3]]) {
  for (const [name, [level, build]] of Object.entries(set)) {
    if (wanted.length && !wanted.includes(name)) continue;
    // Hạt giống theo tên nên thêm hay bớt một âm không làm đổi âm khác.
    seed = [...name].reduce((hash, c) => Math.imul(hash, 31) + c.charCodeAt(0) | 0, 7);
    write(join(output, folder, name + '.ogg'), build().peak(level), quality);
    console.log(`${folder}/${name}.ogg`);
  }
}
