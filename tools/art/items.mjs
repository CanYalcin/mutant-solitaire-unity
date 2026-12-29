// The items, by their id. Canvas -24 to 24.
import { INK, PAPER, ellipse, flat, group, line, outline, path, rect } from './shapes.mjs';

const slice = path('M-9 9V-3Q-14 -5 -12 -10Q-9 -15 0 -15Q9 -15 12 -10Q14 -5 9 -3V9Z', '#f6dfae', 2.5);
const handle = (x, y, w) =>
  path(`M${x} ${y - 4}H${x + w}Q${x + w + 3} ${y} ${x + w} ${y + 4}H${x}Z`, '#3f69a8', 2.5) +
  flat(x + w * 0.3, y, 1.4, 1.4, PAPER) +
  flat(x + w * 0.7, y, 1.4, 1.4, PAPER);
const zzz = (x, y, c) => `<g transform="translate(${x} ${y})">${line('M0 0H6L0 7H6', 2.6, c)}${line('M9 -7H14L9 -1.5H14', 2.3, c)}</g>`;
const hanger = (fill) =>
  `<path fill-rule="evenodd" d="M-12 -10Q-12 -19 0 -19Q12 -19 12 -10V18Q12 21 9 21H-9Q-12 21 -12 18ZM-5.5 -9.5a5.5 5.5 0 1 0 11 0a5.5 5.5 0 1 0 -11 0Z" fill="${fill}" ${outline(2.5)}/>`;
const toe = (x, y, r) =>
  ellipse(x, y, r, r * 0.85, '#f2b98a', 2.2) +
  `<path d="M${x + r * 0.25} ${y - r * 0.6}Q${x + r * 0.95} ${y - r * 0.4} ${x + r * 0.8} ${y + r * 0.25}Q${x + r * 0.3} ${y} ${x + r * 0.25} ${y - r * 0.6}Z" fill="#fff"/>`;

export const ITEMS = {
  BluntBreadKnife:
    group('translate(-6 3) scale(1.05)', slice) +
    group(
      'rotate(-50) translate(1 9)',
      path('M-20 -4H4V5H-20Q-25 1 -20 -4Z', '#dfe6ee', 2.5) +
        line('M-18 5q1.5 -3.5 3 0q1.5 -3.5 3 0q1.5 -3.5 3 0q1.5 -3.5 3 0q1.5 -3.5 3 0', 1.6) +
        handle(4, 0, 15),
    ),
  BrokenSelfieStick:
    line('M-17 20L-6 5L-9 1L2 -8', 7) +
    line('M-17 20L-6 5', 3, '#b98cf0') +
    line('M-9 1L2 -8', 3, '#b98cf0') +
    group('translate(9 -10) rotate(20)', rect(-8, -12, 16, 23, 3, '#33406b') + rect(-5, -9, 10, 15, 1, '#a9dcf5', 1.5) + line('M-4 -8L1 -2L-2 1L4 6', 1.8)) +
    line('M-14 -1L-19 -4M-11 -6L-13 -12', 2.5),
  LastSipOfCoughSyrup: group(
    'rotate(12) scale(1.05)',
    path('M-6 -14H6V-9Q13 -6 13 1V16Q13 20 9 20H-9Q-13 20 -13 16V1Q-13 -6 -6 -9Z', '#c98a5b', 2.5) +
      '<path d="M-11.6 13H11.6V16Q11.6 18.6 9 18.6H-9Q-11.6 18.6 -11.6 16Z" fill="#d23a55"/>' +
      rect(-8, -19.5, 16, 6, 2, PAPER, 2.5) +
      path('M-9 -4H9V9H-9Z', PAPER, 2) +
      flat(-3.2, 0.5, 1.4, 1.7, INK) +
      flat(3.2, 0.5, 1.4, 1.7, INK) +
      ellipse(0, 5, 2, 1.8, '#d23a55', 1.5) +
      // it has run down from the cap and dried there
      path('M1 -13.5H6.5V-5.5a2.75 2.75 0 0 1 -5.5 0Z', '#d23a55', 2),
  ),
  WornOutShoe:
    path('M-19 -13H-3Q-1 -5 6 -3L14 0Q20 2 20 9V11H-19Z', '#2f8f62', 2.5) +
    rect(-21, 10, 40, 7, 3, PAPER) +
    path('M10 -1L20 3Q22 8 19 10H11Q14 5 10 -1Z', '#1d4f38', 2) +
    toe(18, 5, 5.5) +
    line('M-4 -8L-9 -5M0 -4L-5 -1M5 -2L0 2', 2.4, PAPER) +
    line('M-19 -7H-13', 2.4, '#59c08d'),
  LastToiletRoll:
    path('M-12 -12H9V17H-12Z', '#fff', 2.5) +
    path('M9 -12H18V12L15 9L12 13L9 10Z', '#eef0f5', 2.5) +
    ellipse(-1.5, -12, 10.5, 5.5, '#fff', 2.5) +
    ellipse(-1.5, -12, 4, 2, '#b9834f', 2) +
    path('M-12 17Q-1.5 22 9 17', '#fff', 2.5) +
    line('M-8 -2V10', 2, '#c3cfdf'),
  DoNotDisturbSign:
    `<rect x="-23" y="-23" width="46" height="46" rx="7" fill="#d9a066"/>` +
    line('M-16 -23V23', 2, '#b9834f') +
    ellipse(4, -13, 4.5, 4.5, '#ffc83d', 2.5) +
    group('translate(4 1) scale(.92)', hanger('#e4525e') + zzz(-7, 6, PAPER)) +
    path('M4 -16H20Q22 -13 20 -10H4Z', '#ffc83d', 2.5),
};
