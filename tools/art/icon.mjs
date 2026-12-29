import { INK, ellipse, flat, group, line, outline, path, text } from './shapes.mjs';

// The app icon on the canvas Android wants: 108 x 108, the phone shows a shape of 72 x 72 and moves the two layers a little.
// Round is the smallest shape, so the points of the crown stay inside a circle of 72.

const SKIN = '#4fb79a',
  SHADE = '#36927a',
  MOUTH = '#7a2340',
  TONGUE = '#ff7f96',
  LETTER = '#ffd34d';

const both = (half) => half + group('scale(-1 1)', half);
const arm = (d) => line(d, 27) + line(d, 16, SKIN);
const eye = (x, y, r, dx, dy) =>
  ellipse(x, y, r, r, '#fff', 6) + flat(x + dx, y + dy, r * 0.5, r * 0.5, INK) + flat(x + dx - r * 0.17, y + dy - r * 0.2, r * 0.17, r * 0.17, '#fff') + flat(x + dx + r * 0.17, y + dy + r * 0.17, r * 0.08, r * 0.08, '#fff');
const crown =
  path('M-70 0L-84 -66L-44 -38L0 -78L44 -38L84 -66L70 0Q0 -20 -70 0Z', '#ffc832', 7) +
  '<path d="M-66 -6Q0 -26 66 -6L63 -18Q0 -36 -63 -18Z" fill="#e89a1c"/>' +
  ellipse(0, -38, 10, 11, '#d23a55', 5) +
  both(ellipse(-48, -27, 7, 8, '#59b9ff', 4));
const head =
  path('M0 -66C56 -68 82 -36 80 2C78 44 46 62 0 62C-46 62 -78 44 -80 2C-82 -36 -56 -68 0 -66Z', SKIN, 7) +
  `<path d="M-74 22C-66 48 -40 59 0 59C40 59 66 48 74 22C50 42 -50 42 -74 22Z" fill="${SHADE}"/>` +
  group('translate(0 -46)', crown) +
  eye(-42, -14, 20, 5, 2) +
  eye(42, -14, 20, -5, 2) +
  eye(0, -24, 27, 0, 3) +
  group('translate(0 17)', path('M-32 0Q0 9.9 32 0Q28.8 33 0 33Q-28.8 33 -32 0Z', MOUTH, 6) + flat(0, 27, 14.4, 5.3, TONGUE));
// the closed deck of the enemy, with a K
const card =
  `<rect x="26" y="65" width="56" height="60" rx="7" fill="#5b4a86" ${outline(2.2)}/>` +
  '<rect x="30.2" y="69.2" width="47.6" height="60" rx="4.5" fill="none" stroke="#7d6cab" stroke-width="2.2"/>' +
  text('K', 54, 88, 27, LETTER);

export const KING = group(
  'translate(5.4 5.7) scale(.9)',
  group('translate(54 52) scale(.265)', head) + card + group('translate(54 65.5) scale(.265)', both(arm('M-72 -16Q-88 -6 -80 14Q-72 34 -86 48') + arm('M-46 -8Q-52 8 -46 24'))),
);

// Android colours this one itself and only looks at what is transparent, so the dark parts are cut out.
const CUT = [INK, MOUTH, TONGUE, LETTER];
export const KING_CUT = `<mask id="cut" maskUnits="userSpaceOnUse" x="0" y="0" width="108" height="108">${KING.replace(/#[0-9a-f]{3,6}\b/g, (color) => (CUT.includes(color) ? '#000' : '#fff'))}</mask><rect width="108" height="108" fill="#fff" mask="url(#cut)"/>`;

const ray = (i) => {
  const point = (turn) => [Math.cos, Math.sin].map((f) => (54 + 90 * f((i * Math.PI) / 5 + 0.1 + turn)).toFixed(1)).join(' ');
  return `<path d="M54 54L${point(-0.15)}L${point(0.15)}Z" fill="#ffc3cf" opacity=".35"/>`;
};
export const RAYS =
  '<radialGradient id="pink" cx=".5" cy=".45" r=".6"><stop offset="0" stop-color="#ff9db0"/><stop offset="1" stop-color="#ea5c7c"/></radialGradient><rect width="108" height="108" fill="url(#pink)"/>' +
  Array.from({ length: 10 }, (_, i) => ray(i)).join('');
