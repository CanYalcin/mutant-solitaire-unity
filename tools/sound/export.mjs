// Makes every sound of the game from formulas, so nothing is recorded or taken from a library.
// Mouth noises and toys: pops, boings and a kazoo. Run: npm run export
import { mkdirSync, rmSync, readdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const folder = fileURLToPath(new URL('../../Game/Assets/_Project/Audio/', import.meta.url));
const RATE = 22050;
const TAU = Math.PI * 2;
const FADE = 0.02; // seconds at the end, so that nothing clicks
const TAKES = 10; // the note of a taken card rises with the chain

/** The same noise every time. */
function random(seed) {
  let a = (seed * 2654435761) >>> 0;
  return () => (a = (a * 1664525 + 1013904223) >>> 0) / 2 ** 32;
}

const WAVES = {
  sine: Math.sin,
  triangle: (phase) => Math.asin(Math.sin(phase)) * 0.64,
  kazoo: (phase) => Math.tanh(3 * Math.sin(phase) + 1.2 * Math.sin(2 * phase) + 0.8 * Math.sin(3 * phase)) * 0.6,
};

/**
 * Adds a tone. All times are in seconds, all pitches in Hz.
 * @param glide how long the pitch takes from `pitch` to `to`
 * @param hold how long it stays loud before it dies away in about `decay`
 * @param wobble how far the pitch trembles, `wobbles` times a second
 */
function tone(sound, start, pitch, volume, decay, { to = pitch, glide = 0.1, wave = 'sine', hold = 0, wobble = 0, wobbles = 6 } = {}) {
  let phase = 0;
  for (let i = Math.round(start * RATE), n = 0; i < sound.length; i++, n++) {
    const t = n / RATE;
    phase += (TAU * pitch * (to / pitch) ** Math.min(1, t / glide) * (1 + wobble * Math.sin(TAU * wobbles * t))) / RATE;
    sound[i] += volume * Math.min(1, t / 0.003) * Math.exp(-Math.max(0, t - hold) / decay) * WAVES[wave](phase);
  }
}

/** Adds noise around a pitch. `shape` gives its loudness from 0 to 1 of its length and may use the same random numbers. */
function noise(sound, start, length, pitch, volume, seed, shape, { to = pitch, damping = 0.5 } = {}) {
  const next = random(seed);
  const count = Math.round(length * RATE);
  const from = Math.round(start * RATE);
  let low = 0;
  let band = 0;
  for (let i = 0; i < count && from + i < sound.length; i++) {
    const k = i / count;
    const loudness = volume * shape(k, next);
    const step = 2 * Math.sin((Math.PI * Math.min(5000, pitch * (to / pitch) ** k)) / RATE);
    low += step * band;
    band += step * (next() * 2 - 1 - low - damping * band);
    sound[from + i] += loudness * band;
  }
}

/** Paper rubs over paper: rough, not smooth noise. */
function rub(sound, length, volume) {
  let grip = 1;
  let i = 0;
  noise(
    sound,
    0,
    length,
    2200,
    volume,
    33,
    (k, next) => {
      if (i++ % Math.round(RATE / 160) === 0) grip = 1 - 0.5 * next();
      return grip * Math.min(1, k * 8) * (0.35 + 0.65 * k) * Math.min(1, (1 - k) * 12);
    },
    { to: 4400, damping: 0.9 },
  );
}

/** The corner of a card jumps off the pile. */
function snap(sound, start, volume) {
  noise(sound, start, 0.014, 4200, volume * 1.3, 41, (k) => (1 - k) ** 2, { damping: 0.9 });
  tone(sound, start, 1900, volume * 0.35, 0.006);
  tone(sound, start, 820, volume * 0.4, 0.012);
}

const PENTATONIC = [0, 2, 4, 7, 9];
const note = (i) => 523.25 * 2 ** ((PENTATONIC[i % 5] + 12 * Math.floor(i / 5)) / 12);

/** Name: length in seconds, loudness, what is heard. The names belong to the enum Sound of the game. */
const SOUNDS = {
  Draw: [0.28, 0.5, (s) => {
    rub(s, 0.11, 0.9);
    snap(s, 0.108, 0.6);
    tone(s, 0.112, 420, 0.6, 0.035, { to: 1150, glide: 0.06 });
  }],
  Enemy: [0.45, 0.6, (s) => {
    tone(s, 0, 320, 0.55, 0.05, { to: 400, glide: 0.08, wave: 'kazoo', hold: 0.1 });
    tone(s, 0.17, 420, 0.55, 0.06, { to: 330, glide: 0.12, wave: 'kazoo', hold: 0.12 });
  }],
  Hit: [0.6, 0.8, (s) => {
    tone(s, 0, 900, 0.8, 0.04, { to: 260, glide: 0.05 });
    tone(s, 0.04, 330, 0.6, 0.14, { wave: 'triangle', wobble: 0.22, wobbles: 13 });
  }],
  Shield: [0.6, 0.6, (s) => tone(s, 0, 520, 0.8, 0.16, { wave: 'triangle', wobble: 0.16, wobbles: 19 })],
  Ring: [0.75, 0.65, (s) => {
    tone(s, 0, 420, 0.5, 0.1, { to: 1500, glide: 0.42, hold: 0.4, wobble: 0.02, wobbles: 9 });
    tone(s, 0.47, 1200, 0.7, 0.04, { to: 2100, glide: 0.04 });
  }],
  Poison: [0.75, 0.6, (s) => {
    for (let i = 0; i < 7; i++) tone(s, i * 0.07, 300 + 60 * ((i * 3) % 4), 0.7, 0.035, { to: 720 + 80 * ((i * 5) % 4), glide: 0.05 });
    tone(s, 0.52, 520, 0.5, 0.08, { to: 240, glide: 0.16, wave: 'kazoo' });
  }],
  Electricity: [0.6, 0.6, (s) => {
    tone(s, 0, 640, 0.5, 0.03, { wave: 'kazoo', wobble: 0.4, wobbles: 31, hold: 0.3 });
    tone(s, 0.36, 1300, 0.7, 0.05, { to: 600, glide: 0.06 });
  }],
  Lock: [0.5, 0.6, (s) => {
    tone(s, 0, 520, 0.5, 0.03, { to: 1050, glide: 0.2, wave: 'kazoo', hold: 0.17 });
    tone(s, 0.24, 700, 0.9, 0.04, { to: 300, glide: 0.05 });
  }],
  Gold: [0.4, 0.5, (s) => [0, 0.08].forEach((at, i) => tone(s, at, 1050 + 380 * i, 0.7, 0.05, { to: 1500 + 500 * i, glide: 0.04 }))],
  Button: [0.1, 0.4, (s) => tone(s, 0, 560, 0.8, 0.02, { to: 900, glide: 0.03 })],
  No: [0.4, 0.5, (s) => [0, 0.15].forEach((at, i) => tone(s, at, 400 - 70 * i, 0.5, 0.03, { wave: 'kazoo', hold: 0.08 }))],
  Win: [1.5, 0.8, (s) => {
    [0, 2, 4, 5].forEach((n, i) => tone(s, i * 0.13, note(n), 0.45, 0.04, { wave: 'kazoo', hold: 0.08 }));
    tone(s, 0.56, note(5), 0.45, 0.1, { wave: 'kazoo', hold: 0.5, wobble: 0.025, wobbles: 7 });
  }],
  Lose: [1.9, 0.75, (s) => {
    [0, -1, -2].forEach((n, i) => tone(s, i * 0.3, 466 * 2 ** (n / 12), 0.5, 0.04, { wave: 'kazoo', hold: 0.2 }));
    tone(s, 0.9, 466 * 2 ** (-3 / 12), 0.5, 0.1, { to: 300, glide: 0.8, wave: 'kazoo', hold: 0.6, wobble: 0.04, wobbles: 6 });
  }],
};
for (let i = 0; i < TAKES; i++)
  SOUNDS[`Take_${i}`] = [0.2, 0.5, (s) => tone(s, 0, note(i) * 0.56, 0.9, 0.035, { to: note(i) * 1.2, glide: 0.045 })];

/** As loud as the others at its loudest 30 ms, which is what the ear compares. */
function gain(sound, loudness) {
  const window = Math.round(0.03 * RATE);
  let sum = 0;
  let most = 0;
  let peak = 0;
  for (let i = 0; i < sound.length; i++) {
    sum += sound[i] ** 2 - (i >= window ? sound[i - window] ** 2 : 0);
    most = Math.max(most, sum / window);
    peak = Math.max(peak, Math.abs(sound[i]));
  }
  return Math.min(0.95 / peak, (0.42 * loudness) / Math.sqrt(most));
}

/** One channel, 16 bits. */
function wav(sound, loudness) {
  const bytes = sound.length * 2;
  const file = Buffer.alloc(44 + bytes);
  file.write('RIFF', 0);
  file.writeUInt32LE(36 + bytes, 4);
  file.write('WAVEfmt ', 8);
  file.writeUInt32LE(16, 16);
  file.writeUInt16LE(1, 20);
  file.writeUInt16LE(1, 22);
  file.writeUInt32LE(RATE, 24);
  file.writeUInt32LE(RATE * 2, 28);
  file.writeUInt16LE(2, 32);
  file.writeUInt16LE(16, 34);
  file.write('data', 36);
  file.writeUInt32LE(bytes, 40);
  const volume = gain(sound, loudness) * 32767;
  sound.forEach((sample, i) => file.writeInt16LE(Math.round(sample * volume * Math.min(1, (sound.length - i) / (FADE * RATE))), 44 + i * 2));
  return file;
}

mkdirSync(folder, { recursive: true });
for (const [name, [seconds, loudness, fill]] of Object.entries(SOUNDS)) {
  const sound = new Float32Array(Math.round(seconds * RATE));
  fill(sound);
  writeFileSync(`${folder}${name}.wav`, wav(sound, loudness));
}
for (const file of readdirSync(folder)) if (file.endsWith('.wav') && !(file.slice(0, -4) in SOUNDS)) rmSync(folder + file);
console.log(`${Object.keys(SOUNDS).length} sounds`);
