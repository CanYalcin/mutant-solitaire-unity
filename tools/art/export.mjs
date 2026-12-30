// Draws every picture of the game into Game/Assets/_Project/Art. Run: npm install, npm run export
import { mkdirSync, rmSync, readdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { Resvg } from '@resvg/resvg-js';
import { ACTIONS } from './actions.mjs';
import * as enemies from './enemies.mjs';
import { KING, KING_CUT, RAYS } from './icon.mjs';
import { SKILLS, SYMBOLS } from './icons.mjs';
import { ITEMS } from './items.mjs';
import { HEROES, SHOPKEEPER } from './people.mjs';
import { COLORS, FONT, INK, PAPER, ellipse, flat, group, line, outline, path, rect, text } from './shapes.mjs';

const project = fileURLToPath(new URL('../../Game/Assets/_Project/', import.meta.url));
const font = { fontFiles: [`${project}Fonts/Baloo2-ExtraBold.ttf`], loadSystemFonts: false, defaultFontFamily: FONT };
const capital = (word) => word[0].toUpperCase() + word.slice(1);
const written = new Set();

/** Draws the box x, y, w, h of the canvas into a picture that is `pixels` wide. */
function save(name, [x, y, w, h], pixels, content) {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${x} ${y} ${w} ${h}" width="${w}" height="${h}">${content}</svg>`;
  const file = `${project}Art/${name}.png`;
  mkdirSync(file.slice(0, file.lastIndexOf('/')), { recursive: true });
  writeFileSync(file, new Resvg(svg, { font, fitTo: { mode: 'width', value: pixels } }).render().asPng());
  written.add(`${name}.png`);
}

// ---- cards: canvas 52 x 74, 280 pixels wide, the big card in the hand is shown at about that size
const CARD = [0, 0, 52, 74];
const cardPixels = (units) => Math.round((units * 280) / 52);
const RANKS = ['A', '2', '3', '4', '5', '6', '7', '8', '9', '10', 'J', 'Q', 'K'];
const symbol = (type, x, y, size, color) => `<g transform="translate(${x} ${y}) scale(${size / 44})" fill="${color}">${SYMBOLS[type]}</g>`;
const card = (fill) => `<rect x="1.5" y="1.5" width="49" height="71" rx="9" fill="${fill}" ${outline(3)}/>`;
const face = (rank, type) =>
  card(PAPER) +
  `<path d="M3 57H49V65a6 6 0 0 1 -6 6H9a6 6 0 0 1 -6 -6Z" fill="${COLORS[type]}"/>` +
  (rank === '10' ? group('translate(26 0) scale(.92 1)', text(rank, 0, 36.5, 32)) : text(rank, 26, 36.5, 32)) +
  `<circle cx="26" cy="54" r="12" fill="${COLORS[type]}" stroke="${PAPER}" stroke-width="2.5"/>` +
  symbol(type, 26, 54, 14.5, PAPER);
const back = (color, content = '') =>
  card(color) + `<rect x="7" y="7" width="38" height="60" rx="5" fill="none" stroke="#fff" stroke-opacity=".3" stroke-width="2"/>${content}`;

for (const type of Object.keys(COLORS)) RANKS.forEach((rank, i) => save(`Cards/Card_${capital(type)}_${i}`, CARD, 280, face(rank, type)));
// the card in the hand while the next one can be anything
for (const type of Object.keys(COLORS)) save(`Cards/Card_${capital(type)}_Any`, CARD, 280, face('?', type));
save('Cards/Back_Enemy', CARD, 280, back('#c4574a'));
save('Cards/Back_Sword', CARD, 280, back(COLORS.sword, symbol('sword', 26, 37, 31, PAPER)));
save('Cards/Back_Mask', CARD, 280, back(COLORS.mask, symbol('mask', 26, 37, 31, PAPER)));
save(
  'Cards/Target',
  [-4, -4, 60, 82],
  cardPixels(60),
  '<rect x="0" y="0" width="52" height="74" rx="10" fill="none" stroke="#ff7a3d" stroke-width="5"/>',
);

// The tape and the key lie on the symbol of a card, its number and its colour stay visible.
const stripes = [-22, -8, 12].map((x) => path(`M${x} 6.2L${x + 7} -6.2H${x + 13}L${x + 6} 6.2Z`, INK, 0)).join('');
save(
  'Cards/Lock',
  [-31, -13, 62, 26],
  cardPixels(62),
  `<rect x="-28" y="-7.5" width="56" height="15" rx="4" fill="#ffd34d" ${outline(2.8)}/>${stripes}${ellipse(0, 0, 10.5, 10.5, PAPER, 2.8)}`,
);
const key = line('M0 -2V14M0 8H6M0 13.5H6', 3.8) + ellipse(0, -7, 5.5, 5.5, 'none', 3.8);
save(
  'Cards/Key',
  [-14, -14, 28, 28],
  cardPixels(28),
  ellipse(0, 0, 11.8, 11.8, '#ffd34d', 2.6) + group('translate(1 -.6) rotate(-45) scale(.7)', key),
);

// ---- everything else of the fight: 4 pixels for one unit of the stage, which is 350 units wide
const ui = (name, box, content, units = box[2]) => save(`Ui/${name}`, box, Math.round(units * 4), content);
const skillFrame = (type) =>
  `<rect x="1.5" y="1.5" width="49" height="65" rx="11" fill="${PAPER}"/><path d="M1.5 43H50.5V55.5a11 11 0 0 1 -11 11H12.5a11 11 0 0 1 -11 -11Z" fill="${COLORS[type]}"/>` +
  `<rect x="1.5" y="1.5" width="49" height="65" rx="11" fill="none" ${outline(3)}/>`;
for (const type of Object.keys(COLORS)) {
  ui(`Symbol_${capital(type)}`, [-23, -23, 46, 46], `<g fill="${COLORS[type]}">${SYMBOLS[type]}</g>`, 24);
  ui(`SymbolWhite_${capital(type)}`, [-23, -23, 46, 46], `<g fill="${PAPER}">${SYMBOLS[type]}</g>`, 24);
  ui(`SkillFrame_${capital(type)}`, [0, 0, 52, 68], skillFrame(type));
}
ui(
  'SkillEmpty',
  [0, 0, 52, 68],
  `<rect x="1.5" y="1.5" width="49" height="65" rx="11" fill="${PAPER}" fill-opacity=".2" stroke="${INK}" stroke-opacity=".4" stroke-width="3" stroke-dasharray="7 6"/>`,
);
for (const [id, icon] of Object.entries(SKILLS)) ui(`Skill_${id}`, [-24, -24, 48, 48], icon, 36);
for (const [id, picture] of Object.entries(ITEMS))
  ui(`Item_${id}`, [-26, -26, 52, 52], rect(-24.5, -24.5, 49, 49, 11, PAPER, 3) + group('scale(.82)', picture));
// what the cards of the enemies show; the frame is drawn once
for (const [id, picture] of Object.entries(ACTIONS)) ui(`Action_${id}`, [-26, -26, 52, 52], picture);
const small = (fill) => rect(-20.5, -24.5, 41, 49, 8, fill, 3);
ui('ActionFront', [-22, -26, 44, 52], small(PAPER));
ui('ActionBack', [-22, -26, 44, 52], small('#5b4a86') + '<rect x="-16.5" y="-20.5" width="33" height="41" rx="4.5" fill="none" stroke="#7d6cab" stroke-width="2.5"/>' + text('!', 0, 10, 29, '#ffd34d'));

ui('Heart', [-4, 0, 76, 68], path('M34 62C-14 28 2 2 20 5Q31 7 34 18Q37 7 48 5C66 2 82 28 34 62Z', '#d23a55', 4));
ui('Shield', [-17, -18, 34, 40], path('M-14 -15H14V1Q12 13 0 18Q-12 13 -14 1Z', '#c3cfdf', 3.5));
ui(
  'Clock',
  [0, 0, 64, 38],
  `<rect x="1.5" y="1.5" width="61" height="35" rx="17.5" fill="#ffb27a" ${outline(3)}/>` +
    group(
      'translate(20 19) scale(.83)',
      path('M-8 -12H8V-8Q8 -3 2 0Q8 3 8 8V12H-8V8Q-8 3 -2 0Q-8 -3 -8 -8Z', PAPER, 2.5) +
        '<path d="M-5 10Q0 2 5 10ZM-4 -6H4L0 -1Z" fill="#e8963a"/>' +
        line('M-10 -12H10M-10 12H10', 4),
    ),
);
ui('Pill', [0, 0, 32, 32], `<rect width="32" height="32" rx="10" fill="${PAPER}" fill-opacity=".92"/>`);
ui('Bubble', [0, 0, 48, 48], `<rect x="1.5" y="1.5" width="45" height="45" rx="15" fill="${PAPER}" ${outline(3)}/>`);
// points to the left; its open side covers the outline of the bubble
ui('BubbleTail', [0, 0, 16, 22], `<path d="M16 2L3 11L16 20Z" fill="${PAPER}"/>${line('M14 2.5L2.5 11L14 19.5', 3)}`);

// element button: four quarters light up with the chain
const ELEMENTS = {
  Poison: [
    '#6fb53a',
    path('M0 -13Q11 1 9 8Q6 15 0 15Q-6 15 -9 8Q-11 1 0 -13Z', '#d8f5a8', 2.5) + ellipse(-3, 7, 1.8, 2.4, INK, 1) + ellipse(4, 7, 1.8, 2.4, INK, 1),
  ],
  Electricity: ['#f2b51d', path('M4 -15L-9 3H-1L-5 16L10 -4H2L7 -15Z', '#fff6c9', 2.5)],
};
for (const [id, [color, picture]] of Object.entries(ELEMENTS)) {
  const button = (fill) => `<circle r="18" fill="${fill}"/>${group('scale(.86)', picture)}`;
  ui(`Element_${id}`, [-20, -20, 40, 40], button(color));
  ui(`ElementOff_${id}`, [-20, -20, 40, 40], button('#8d84a3'));
}
const at = (turn, r = 24) => `${r * Math.sin((turn * Math.PI) / 2)} ${-r * Math.cos((turn * Math.PI) / 2)}`;
ui('ElementRing', [-32, -32, 64, 64], `<circle r="29" fill="${INK}"/>`);
ui('ElementQuarter', [0, -32, 32, 32], `<path d="M${at(0.09)}A24 24 0 0 1 ${at(0.91)}" fill="none" stroke="#fff" stroke-width="5.5"/>`);
ui('Coin', [-12, -12, 24, 24], ellipse(0, 0, 10.2, 10.2, '#ffc83d', 2.8) + '<circle r="6.2" fill="none" stroke="#e39a1c" stroke-width="2"/>' + line('M0 -2.5V2.5', 2.6), 20);
// comes down on the player
ui(
  'Fist',
  [-22, -22, 44, 44],
  path('M-12 -7Q-17 3 -14 10Q-10 19 1 19Q14 19 15 8Q16 -2 11 -7Z', '#e4525e', 3) +
    path('M-10 -5Q-20 -4 -19 4Q-17 11 -10 9Q-6 7 -7 1Z', '#e4525e', 3) +
    `<rect x="-12" y="-19" width="24" height="12" rx="4" fill="${PAPER}" ${outline(3)}/>` +
    flat(5, 11, 5, 3, '#fff', 0.35),
  38,
);
ui('Badge', [-13, -13, 26, 26], ellipse(0, 0, 11, 11, PAPER, 3));

// ---- menus
ui(
  'ItemEmpty',
  [0, 0, 52, 52],
  `<rect x="1.5" y="1.5" width="49" height="49" rx="11" fill="${PAPER}" fill-opacity=".2" stroke="${INK}" stroke-opacity=".4" stroke-width="3" stroke-dasharray="7 6"/>`,
);
ui('Picked', [0, 0, 48, 48], '<rect x="2" y="2" width="44" height="44" rx="14" fill="none" stroke="#ff7a3d" stroke-width="4"/>');
ui('Tag', [0, 0, 24, 22], `<rect x="1.25" y="1.25" width="21.5" height="19.5" rx="9.5" fill="${PAPER}" ${outline(2.5)}/>`);
ui('Arrow', [-12, -16, 24, 32], line('M-5 -10L6 0L-5 10', 6));
ui(
  'Gear',
  [-13, -13, 26, 26],
  `<g fill="${INK}"><circle r="8"/>${[0, 60, 120].map((a) => `<rect x="-2.5" y="-12" width="5" height="24" rx="1.5" transform="rotate(${a})"/>`).join('')}</g><circle r="3.5" fill="${PAPER}"/>`,
);
ui(
  'ShopTab',
  [-24, -24, 48, 48],
  `<g ${outline(2.5)}><path d="M-17 -5V20H17V-5" fill="${PAPER}"/><path d="M-20 -19H20L22 -6H-22Z" fill="#e4525e"/>` +
    '<path d="M-22 -6Q-22 0 -16.5 0Q-11 0 -11 -6Q-11 0 -5.5 0Q0 0 0 -6Q0 0 5.5 0Q11 0 11 -6Q11 0 16.5 0Q22 0 22 -6" fill="#ffd34d"/>' +
    '<rect x="-11" y="6" width="12" height="9" rx="1" fill="#a9dcf5"/><path d="M6 20V6H13V20" fill="#b9834f"/></g>',
);
ui(
  'SkillsTab',
  [-34, -34, 68, 68],
  group('translate(-26 -34)', skillFrame('sword')) + group('translate(0 -12) scale(.7)', SKILLS.Smash) + text('3', -8, 26, 17, PAPER) + symbol('sword', 10, 20.5, 14, PAPER),
  48,
);
ui('Licences', [-21, -21, 42, 42], `<g ${outline(3)}><path d="M0 -16L13 -11V0Q12 11 0 17Q-12 11 -13 0V-11Z" fill="#c3cfdf"/><path d="M0 -1V8"/></g><circle cy="-6.5" r="2.3" fill="${INK}"/>`, 58);
ui('Credits', [-21, -21, 42, 42], `<g ${outline(3)}><circle r="15" fill="#a9dcf5"/><path d="M0 -1V8"/></g><circle cy="-7" r="2.3" fill="${INK}"/>`, 58);
ui('Sound', [-26, -26, 52, 52], `<g fill="none" ${outline(4)}><path d="M-19 -6H-10L2 -16V16L-10 6H-19Z" fill="#a9dcf5"/><path d="M9 -7Q14 0 9 7M15 -13Q25 0 15 13"/></g>`);
ui('Vibration', [-26, -26, 52, 52], `<g fill="none" ${outline(4)}><rect x="-9" y="-18" width="18" height="36" rx="4" fill="#ffd34d"/><path d="M-17 -8V8M17 -8V8M-23 -3V3M23 -3V3"/></g>`);

// ---- people and background
for (const [id, draw] of Object.entries(enemies))
  [0, 1, 2].forEach((mood) => save(`Enemies/Enemy_${capital(id)}_${mood}`, [-6, -10, 252, 288], 560, draw(mood)));
for (const [id, picture] of Object.entries(HEROES)) save(`People/Hero_${id}`, [-6, -10, 252, 288], 560, picture);
save('People/Shopkeeper', [24, 0, 192, 172], 560, SHOPKEEPER);
const bush = (x, y) =>
  `<path d="M${x - 4} ${y + 26}V${y}H${x + 4}V${y + 26}Z" fill="#7a9355"/><ellipse cx="${x}" cy="${y - 6}" rx="18" ry="15" fill="#7a9355"/>`;
save(
  'Background/Street',
  [0, 0, 350, 730],
  1080,
  '<rect width="350" height="730" fill="#b9a5dc"/><circle cx="262" cy="92" r="62" fill="#ffe2a6"/>' +
    '<path d="M0 470V250H40V190H88V270H124V150L168 166V280H206V220H250V270H282V180H326V240H350V470Z" fill="#a893cf"/>' +
    '<path d="M0 470Q100 410 200 440T350 420V730H0Z" fill="#9fb873"/><path d="M0 560Q120 500 230 540T350 530V730H0Z" fill="#8aa562"/>' +
    bush(34, 486) +
    bush(300, 468),
);

// ---- app icon: 432 pixels are 108 units on the sharpest phones
for (const [name, layer] of Object.entries({ Background: RAYS, Foreground: KING, Monochrome: KING_CUT })) save(`Icon/${name}`, [0, 0, 108, 108], 432, layer);

// pictures that are no longer drawn
for (const file of readdirSync(`${project}Art`, { recursive: true }).map((f) => f.replaceAll('\\', '/')))
  if (file.endsWith('.png') && !written.has(file)) [file, `${file}.meta`].forEach((f) => rmSync(`${project}Art/${f}`, { force: true }));
console.log(`${written.size} pictures`);
