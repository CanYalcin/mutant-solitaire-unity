import { eye, hand, head, legs, torso, tube } from './bodies.mjs';
import { COLORS, INK, PAPER, ellipse, flat, group, line, outline, path, rect } from './shapes.mjs';
import { SYMBOLS } from './icons.mjs';

// The heroes and the shopkeeper on a canvas of 240 x 270.

const belt = (c) => path('M80 218Q120 228 160 218L160 232Q120 242 80 232Z', c, 4) + path('M110 220h20v16h-20z', '#f3c544', 4);
const brows = (y, tilt, width) =>
  line(`M81 ${y - tilt}L109 ${y + tilt}`, width) + line(`M159 ${y - tilt}L131 ${y + tilt}`, width);
const sword = (x, y, r) =>
  group(
    `translate(${x} ${y}) rotate(${r})`,
    path('M-8 -14V-82L0 -98L8 -82V-14Z', '#cfd8e3', 4) +
      line('M0 -80V-20', 3, '#93a1b5') +
      path('M-20 -16H20V-6H-20Z', '#e8b23a', 4) +
      path('M-5 -6H5V14H-5Z', '#7a4b2c', 4),
  );
const knife = (x, y, r) =>
  group(`translate(${x} ${y}) rotate(${r})`, path('M-6 -10V-46Q8 -44 8 -28V-10Z', '#dfe6ee', 4) + path('M-6 -10H8V12H-6Z', '#d9534f', 4));
const card = (x, y, r) =>
  group(`translate(${x} ${y}) rotate(${r})`, rect(-15, -21, 30, 42, 5, PAPER, 4) + `<g transform="scale(.5)" fill="${COLORS.mask}">${SYMBOLS.mask}</g>`);

function warrior() {
  const s = '#f2b98a';
  return (
    path('M62 112Q34 62 66 34Q68 56 84 52Q78 14 118 -4Q112 26 134 32Q148 24 146 4Q186 24 178 54Q190 50 192 40Q204 78 178 112Z', '#f4662d') +
    path('M80 100Q62 70 82 60Q90 72 100 64Q98 38 118 26Q118 48 138 52Q146 48 148 38Q168 56 160 100Z', '#ffcf3f', 0) +
    legs('#51617d') +
    tube('M88 180Q58 188 54 208', s) +
    sword(196, 190, 18) +
    tube('M152 180Q178 182 194 196', s) +
    hand(54, 210, s) +
    hand(196, 196, s) +
    torso('#b8433d') +
    belt('#5b3b2c') +
    head(s) +
    eye(97, 106, 15, s, 0.4, 3) +
    eye(143, 106, 15, s, 0.4, -3) +
    brows(86, 6, 8) +
    path('M100 132Q120 126 140 132Q138 146 120 146Q102 146 100 132Z', '#fff', 4) +
    line('M112 131V145M128 131V145', 3)
  );
}

function rogue() {
  const s = '#a3a9b8',
    dark = '#4a4a5e';
  return (
    tube('M150 226Q214 236 206 160', s, 30) +
    `<path d="M150 226Q214 236 206 160" fill="none" stroke="${dark}" stroke-width="30" stroke-dasharray="11 13" stroke-dashoffset="-22"/>` +
    card(204, 138, 14) +
    legs('#4a4458') +
    tube('M88 182Q58 190 56 210', '#3f7a5c') +
    torso('#3f7a5c') +
    belt('#33294d') +
    knife(52, 204, -20) +
    hand(56, 212, dark) +
    path('M66 78Q54 30 72 32Q96 38 104 62Z', s) +
    path('M174 78Q186 30 168 32Q144 38 136 62Z', s) +
    path('M76 66Q70 46 78 46Q88 50 92 60Z', dark, 0) +
    path('M164 66Q170 46 162 46Q152 50 148 60Z', dark, 0) +
    head(s, 120, 106, 60, 49) +
    `<path d="M62 112Q66 84 96 88Q116 92 120 104Q124 92 144 88Q174 84 178 112Q172 130 146 128Q126 124 120 112Q114 124 94 128Q68 130 62 112Z" fill="${dark}"/>` +
    flat(120, 134, 24, 16, '#eef0f5') +
    eye(95, 108, 13, dark, 0.4, 4) +
    eye(145, 108, 13, dark, 0.4, 4) +
    ellipse(120, 125, 8, 6, INK, 2) +
    line('M120 132Q122 142 136 137', 4)
  );
}

export const HEROES = { Warrior: warrior(), Rogue: rogue() };

// Behind the counter: a cash register with an apron. The counter hides the rest, so it ends at 172.
const skin = '#8fb7a0';
export const SHOPKEEPER =
  tube('M74 168Q40 150 44 118', skin) +
  tube('M166 168Q206 160 204 128', skin) +
  rect(104, 100, 32, 34, 0, '#557f6b', 5) +
  ellipse(44, 114, 12, 12, skin) +
  ellipse(204, 124, 12, 12, skin) +
  path('M68 180Q66 124 120 124Q174 124 172 180Z', '#e8963a') +
  path('M92 180V138H148V180Z', PAPER) +
  rect(66, 30, 108, 66, 13, '#6fa58a', 5) +
  rect(82, 4, 76, 30, 8, '#6fa58a', 5) +
  '<rect x="91" y="10" width="58" height="18" rx="4" fill="#33406b"/>' +
  line('M102 14V24M112 14V24M128 14V24M138 14V24', 3.5, '#9cf07a') +
  ellipse(98, 56, 13, 13, '#fff') +
  ellipse(142, 56, 13, 13, '#fff') +
  flat(101, 58, 5, 5.5, INK) +
  flat(139, 58, 5, 5.5, INK) +
  path('M83 50Q98 34 113 52Z', '#6fa58a', 4) +
  path('M127 52Q142 34 157 50Z', '#6fa58a', 4) +
  rect(60, 80, 120, 30, 8, '#557f6b', 5) +
  `<rect x="72" y="86" width="96" height="16" rx="4" fill="${INK}"/>` +
  [84, 100, 116, 132, 148].map((x, i) => ellipse(x + 2, 97 - (i % 2) * 2, 6.5, 6.5, '#ffc83d', 3)).join('') +
  line('M178 52L196 40', 7) +
  ellipse(199, 37, 6, 6, '#e4525e', 4);
