// What the cards of the enemies show, by their id. Canvas -24 to 24.
import { INK, PAPER, ellipse, flat, group, line, outline, path, rect, text } from './shapes.mjs';

const coin = (x, y, r = 6) => ellipse(x, y, r, r, '#ffc83d', 2.2) + line(`M${x} ${y - r * 0.35}V${y + r * 0.35}`, 2);
const bubble = (fill) => path('M-16 -19H16Q21 -19 21 -14V6Q21 11 16 11H0L-9 20V11H-16Q-21 11 -21 6V-14Q-21 -19 -16 -19Z', fill, 2.5);
const burst = (r1, r2, n, fill) =>
  path(
    'M' +
      Array.from({ length: n * 2 }, (_, i) => {
        const a = (i * Math.PI) / n - Math.PI / 2,
          r = i % 2 ? r2 : r1;
        return `${(r * Math.cos(a)).toFixed(1)} ${(r * Math.sin(a)).toFixed(1)}`;
      }).join('L') +
      'Z',
    fill,
    2.5,
  );

export const ACTIONS = {
  // Queue Cutter
  QuickQuestion: bubble(PAPER) + text('?', 0, 6, 27, '#d23a55'),
  HereFirst: group('rotate(-10)', path('M-9 20V2Q-9 -3 -4 -3V-17Q-4 -21 0 -21Q4 -21 4 -17V-3Q12 -3 12 4V20Z', '#ffd34d', 2.5) + text('1', 1.5, 15, 15)),
  SavedMyPlace:
    line('M-11 -20V20M11 1V20', 6) +
    line('M-11 -20V20M11 1V20', 1.8, '#c98a4b') +
    rect(-14, 0, 28, 6, 2, '#c98a4b') +
    path('M-14 -17H-5Q4 -15 5 -2L7 9H-4L-8 1H-14Z', '#5aa9d6', 2.5),
  // Sales Staff
  SuitsYou:
    path('M-9 -17L-20 -9L-15 0L-10 -3V18H10V-3L15 0L20 -9L9 -17Q0 -9 -9 -17Z', '#ff7f92', 2.5) +
    group('translate(9 9) rotate(20)', rect(-6, -5, 14, 11, 2, '#ffd34d', 2) + text('%', 1, 3.8, 9)),
  NeedABag: path('M-14 -7H14L17 19H-17Z', '#ffd34d', 2.5) + line('M-7 -3V-11Q-7 -19 0 -19Q7 -19 7 -11V-3', 2.8) + coin(0, 7, 7),
  CanIHelp:
    rect(-19, -10, 38, 25, 4, PAPER) +
    `<path d="M-17.7 -8.7H17.7V-2H-17.7Z" fill="#d9463e"/>` +
    line('M-5 -10V-16H5V-10', 2.8) +
    flat(-6, 3, 1.8, 2.3, INK) +
    flat(6, 3, 1.8, 2.3, INK) +
    line('M-8 7Q0 14 8 7', 2.5),
  OfferEndsToday: burst(22, 16, 12, '#e4525e') + text('-50', -1, 3, 14, PAPER) + text('%', 0, 13, 11, '#ffd34d'),
  // Landlord
  RentDay:
    rect(-17, -14, 34, 33, 4, PAPER) +
    path('M-17 -10Q-17 -14 -13 -14H13Q17 -14 17 -10V-5H-17Z', '#e4525e', 2.5) +
    line('M-9 -19V-11M9 -19V-11', 3.5) +
    coin(0, 7, 8),
  RentIncrease:
    path('M-20 -1L-6 -14L8 -1V18H-20Z', '#f0ead8', 2.5) +
    path('M-22 0L-6 -16L10 0', 'none', 3.5) +
    rect(-10, 6, 8, 12, 1, '#b9834f', 2) +
    path('M15 12V-6H10L16.5 -17L23 -6H18V12Z', '#e4525e', 2.2),
  SonMovesIn:
    path('M-19 -5H19V19H-19Z', '#d9a066', 2.5) +
    path('M-19 -5L-13 -13H13L19 -5Z', '#b9834f', 2.5) +
    path('M-4 -5H4V4H-4Z', '#f0dfae', 2) +
    line('M8 11H14M8 14.5H12', 2) +
    group('translate(0 -14)', line('M-6 0L-9 -7M5 0L8 -7', 5) + line('M-6 0L-9 -7', 2, '#ff7f92') + line('M5 0L8 -7', 2, '#5aa9d6')),
  DepositDeduction:
    path('M-21 -7H1L-3 -2L2 2L-3 6L1 11H-21Z', '#9fd08a', 2.5) +
    ellipse(-11, 2, 4, 4, '#eef7d6', 2) +
    group(
      'translate(9 2)',
      line('M-9 -8L6 5M-9 8L6 -5', 5.5) +
        line('M-9 -8L6 5M-9 8L6 -5', 2, '#dfe6ee') +
        ellipse(9.5, 8, 4.2, 4.2, 'none', 5.5) +
        ellipse(9.5, -8, 4.2, 4.2, 'none', 5.5) +
        '<g fill="none" stroke="#e4525e" stroke-width="2"><circle cx="9.5" cy="8" r="4.2"/><circle cx="9.5" cy="-8" r="4.2"/></g>',
    ),
  NailInTheWall:
    rect(-20, -18, 40, 37, 3, '#e8c9a0') +
    line('M-20 -6H-8M4 -6H20M-20 7H-2M9 7H20M-9 -18V-6M10 -6V7M-10 7V19', 2, '#b58a5c') +
    line('M-2 3L-8 9M1 5L2 14M-3 -1L-11 -1M4 2L12 6', 2.2) +
    line('M0 1L12 -12', 7) +
    line('M0 1L12 -12', 2.8, '#c3cfdf') +
    line('M7 -17L17 -7', 6),
  // Traffic Officer
  RedLight:
    rect(-10, -21, 20, 42, 6, '#4a4458') +
    ellipse(0, -12, 5.5, 5.5, '#ff4d5e', 2) +
    ellipse(0, 0, 5.5, 5.5, '#6b6148', 2) +
    ellipse(0, 12, 5.5, 5.5, '#45604f', 2) +
    line('M-15 -16L-20 -19M-15 -11H-21M15 -16L20 -19M15 -11H21', 2.5, '#ff4d5e'),
  RoadClosed:
    line('M-13 6V20M13 6V20', 6) +
    rect(-21, -8, 42, 15, 3, PAPER) +
    [-15, -3, 9].map((x) => `<path d="M${x} 5.7L${x + 6} -6.7H${x + 12}L${x + 6} 5.7Z" fill="#e4525e"/>`).join('') +
    `<rect x="-21" y="-8" width="42" height="15" rx="3" fill="none" ${outline(2.5)}/>` +
    ellipse(-13, -13, 4, 4, '#ffb13d', 2.2) +
    ellipse(13, -13, 4, 4, '#ffb13d', 2.2),
  Ticket: group('rotate(7)', path('M-13 -20H13V19L8.7 15L4.3 19L0 15L-4.3 19L-8.7 15L-13 19Z', PAPER, 2.5) + line('M-8 -14H8M-8 -9H3', 2.5) + coin(0, 3, 7)),
  PullOver: group(
    'rotate(12)',
    line('M0 6V22', 6.5) +
      line('M0 6V22', 2.5, '#dfe6ee') +
      path('M-7 -21H7L16 -12V1L7 10H-7L-16 1V-12Z', '#e4525e', 2.5) +
      rect(-10, -9, 20, 7, 1.5, PAPER, 1.5),
  ),
  SpeedCamera:
    line('M-4 4V21', 7) +
    line('M-4 4V21', 2.8, '#c3cfdf') +
    rect(-19, -15, 27, 20, 4, '#8d9ab0') +
    ellipse(-6, -5, 6.5, 6.5, '#33406b', 2.2) +
    flat(-8, -7, 2, 2, '#fff') +
    path('M11 -12L22 -17L18 -9L23 -4L17 -3L18 5L10 -2Z', '#ffd34d', 2.2),
  // Angry Customer
  GetTheManager:
    path('M-16 10Q-16 -10 0 -10Q16 -10 16 10Z', '#ffc83d', 2.5) +
    rect(-20, 10, 40, 7, 3, '#5b4a63') +
    ellipse(0, -13, 3.5, 3.5, '#e4525e', 2.2) +
    line('M-10 3Q-9 -4 -3 -5', 2.5, '#fff') +
    line('M-17 -12L-21 -16M17 -12L21 -16M-9 -17L-11 -22M9 -17L11 -22', 2.5),
  LostTheReceipt:
    path('M-13 -19L-8 -16L-4 -20L1 -16L6 -20L12 -17L10 -6L14 3L10 11L12 19L5 16L-1 20L-6 16L-13 18L-10 7L-14 -2L-11 -10Z', PAPER, 2.5) +
    text('?', 0, 9, 24, '#d23a55'),
  PostAboutThis:
    rect(-13, -21, 26, 42, 5, '#33406b') +
    rect(-9.5, -16, 19, 29, 2, PAPER, 1.8) +
    path('M0 -13L2.5 -7.5L8 -7L4 -3L5 2.5L0 0L-5 2.5L-4 -3L-8 -7L-2.5 -7.5Z', '#ffd34d', 1.8) +
    line('M-5 6H5M-5 9.5H1', 2) +
    flat(0, 17, 1.8, 1.8, PAPER),
  IAmTheCustomer:
    path('M-18 13L-21 -11L-10 -1L0 -18L10 -1L21 -11L18 13Z', '#ffc83d', 2.5) +
    rect(-18, 11, 36, 7, 2, '#e39a1c') +
    ellipse(-21, -12, 2.6, 2.6, '#e4525e', 2) +
    ellipse(0, -19, 2.6, 2.6, '#e4525e', 2) +
    ellipse(21, -12, 2.6, 2.6, '#e4525e', 2),
  BoughtAYearAgo:
    rect(-19, -8, 34, 26, 6, '#c3cfdf') +
    path('M-11 -8V-14Q-11 -17 -7 -16L4 -13V-8Z', '#d9a066', 2.2) +
    line('M-12 1H4', 3) +
    line('M15 -2H20V6', 3.2) +
    line('M7 18Q3 10 9 5Q5 2 8 -8', 2) +
    line('M-19 18L-9 11M-19 10L-13 18M-16 13Q-13 13 -13 16', 1.6, '#fff') +
    line('M12 -13q-3 -3 0 -6M18 -11q-3 -3 0 -6', 2.4, '#8d84a3'),
  ExchangeThis:
    line('M-15 -4Q-13 -17 1 -17Q10 -17 13 -10', 7) +
    line('M-15 -4Q-13 -17 1 -17Q10 -17 13 -10', 3, '#59c08d') +
    path('M7 -8L19 -15L19 -2Z', '#59c08d', 2.2) +
    line('M15 5Q13 18 -1 18Q-10 18 -13 11', 7) +
    line('M15 5Q13 18 -1 18Q-10 18 -13 11', 3, '#ff7a3d') +
    path('M-7 9L-19 16L-19 3Z', '#ff7a3d', 2.2) +
    rect(-6, -6, 12, 13, 2, PAPER, 2.2) +
    text('7', 0, 4, 11),
  Unbelievable: bubble('#e4525e') + text('!?!', 0, 4, 19, PAPER),
};
