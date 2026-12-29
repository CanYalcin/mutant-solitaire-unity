import { INK, PAPER, ellipse, group, line, outline, path } from './shapes.mjs';

// The four card types, white on transparent needs a fill around them. Canvas -23 to 23.
export const SYMBOLS = {
  sword:
    '<g transform="rotate(45)"><path d="M-3.8 5V-15L0 -22L3.8 -15V5Z"/><rect x="-9.5" y="6.5" width="19" height="4.2" rx="2"/><rect x="-2.2" y="12" width="4.4" height="6"/><circle cy="20" r="3"/></g>',
  staff:
    '<g transform="rotate(28)"><rect x="-2.3" y="1" width="4.6" height="22" rx="2.3"/><path d="M0 -25Q2.4 -13.4 13 -11Q2.4 -8.6 0 3Q-2.4 -8.6 -13 -11Q-2.4 -13.4 0 -25Z"/></g>',
  potion:
    '<path fill-rule="evenodd" d="M-7 -22H7V-17H4.5V-9.3A15 15 0 1 1 -4.5 -9.3V-17H-7ZM-9 1.5a3.4 3.4 0 1 0 6.8 0a3.4 3.4 0 1 0 -6.8 0ZM2.2 1.5a3.4 3.4 0 1 0 6.8 0a3.4 3.4 0 1 0 -6.8 0ZM-8 9Q0 12 8 9Q6 16.5 0 16.5Q-6 16.5 -8 9Z"/>',
  mask: '<path fill-rule="evenodd" d="M-22 -9C-13 -13 -6 -10 0 -5C6 -10 13 -13 22 -9C22 5 16 12 8 11C4 10.5 2 7 0 4C-2 7 -4 10.5 -8 11C-16 12 -22 5 -22 -9ZM-15.5 -1.5a5 3.6 0 1 0 10 0a5 3.6 0 1 0 -10 0ZM5.5 -1.5a5 3.6 0 1 0 10 0a5 3.6 0 1 0 -10 0Z"/>',
};

const bolt = 'M14 -12L6 4H12L9 17L20 0H14L18 -12Z';

// One icon per skill, named like SkillId. Canvas -24 to 24.
export const SKILLS = {
  AnyCard:
    `<g fill="#2f8f62" transform="scale(.9)">${SYMBOLS.mask}</g>` +
    path('M12 -20L15 -13L22 -12L17 -7L18 0L12 -4L6 0L7 -7L2 -12L9 -13Z', '#ffd34d', 2),
  Smash:
    path('M-13 -19H11Q14 -19 14 -16V-6L4 0L10 6L-2 19H-13Q-16 19 -16 16V-16Q-16 -19 -13 -19Z', '#f0ead8', 2.5) +
    path('M19 -3L21 14Q21 19 16 19H6L15 8L10 1Z', '#ff7a3d', 2.5),
  Headbutt: path('M0 -20L5 -8L17 -13L11 -2L21 6L8 7L6 20L-3 9L-15 16L-11 4L-21 -3L-9 -6L-11 -18Z', '#ff7a3d', 2.5) + ellipse(0, 0, 4, 4, '#fff', 2),
  ShuffleAndHope:
    line('M-17 -8H-6L6 9H16M-17 9H-6L6 -8H16', 7) +
    line('M-17 -8H-6L6 9H16M-17 9H-6L6 -8H16', 3, '#b98cf0') +
    path('M13 -15L22 -8L13 -1Z', '#b98cf0', 2) +
    path('M13 2L22 9L13 16Z', '#b98cf0', 2),
  Plaster: group(
    'rotate(-40)',
    `<rect x="-20" y="-8" width="40" height="16" rx="8" fill="#f2b98a" ${outline(2.5)}/><rect x="-7" y="-8" width="14" height="16" fill="#fde7cf" ${outline(2)}/>`,
  ),
  BackDoor:
    path('M-14 -19H8V19H-14Z', '#b9834f', 2.5) +
    ellipse(2, 1, 2, 2, '#ffd34d', 1.5) +
    line('M12 -8Q22 0 12 9', 6.5) +
    line('M12 -8Q22 0 12 9', 2.5, '#59c08d') +
    path('M15 3L8 12L18 14Z', '#59c08d', 2),
  ThrownSlipper: group(
    'rotate(-35)',
    path('M-8 18Q-13 6 -9 -8Q-7 -20 1 -20Q10 -20 10 -7Q11 6 7 18Q0 23 -8 18Z', '#7fc6e8', 2.5) +
      path('M-10 -2Q0 -14 11 -2L10 6Q0 -3 -10 6Z', '#e4525e', 2.5),
  ),
  ExpiredMilk:
    path('M-11 -8L-6 -19H6L11 -8V19H-11Z', '#fff', 2.5) +
    path('M-11 2H11V13H-11Z', '#7fc24a', 2) +
    line('M-11 -8H11', 2.5) +
    line('M-18 -12q-3 -4 0 -8M18 -12q3 -4 0 -8', 2.5, '#7fc24a'),
  ShockingDoorHandle:
    path('M-18 -14H-6V16H-18Z', '#b9c6d8', 2.5) +
    path('M-13 -6H9Q14 -6 14 -1Q14 3 9 3H-13Z', '#e8b23a', 2.5) +
    group('translate(-4 4) scale(.9)', path(bolt, '#ffd34d', 2)),
  CoffeeFortune:
    path('M-15 -4H9V8Q9 17 -3 17Q-15 17 -15 8Z', '#fff', 2.5) +
    line('M9 0Q18 0 16 7Q14 11 8 11', 2.5) +
    path('M-13 -4H7Q5 2 -3 2Q-11 2 -13 -4Z', '#7a4b2c', 2) +
    line('M-9 -10q-3 -4 0 -9M-1 -10q-3 -4 0 -9M7 -10q-3 -4 0 -9', 2.5, '#8a5cc9'),
  UncoveredSneeze:
    ellipse(-9, 0, 10, 10, '#f2b98a', 2.5) +
    [
      [8, -11, 4],
      [17, -3, 3.5],
      [9, 0, 3],
      [17, 9, 4],
      [7, 11, 3.5],
    ]
      .map(([x, y, r]) => ellipse(x, y, r, r, '#7fc24a', 2))
      .join('') +
    line('M-14 -3L-9 -1M-6 5H-3', 2.5),
  ForkInTheSocket:
    group(
      'translate(-5 0)',
      line('M0 20V-2M-8 -18V-8Q-8 -2 0 -2Q8 -2 8 -8V-18M0 -18V-2', 6.5) +
        line('M0 20V-2M-8 -18V-8Q-8 -2 0 -2Q8 -2 8 -8V-18M0 -18V-2', 2.5, '#dfe6ee'),
    ) + path(bolt, '#ffd34d', 2),
  Vaccine: group(
    'rotate(45)',
    line('M0 -12V-22', 2.5) +
      `<rect x="-6" y="-12" width="12" height="22" rx="2" fill="#9be0c4" ${outline(2.5)}/>` +
      line('M0 10V18M-7 18H7M-9 10H9', 2.5),
  ),
  DetoxTea:
    path('M-14 -6H8L5 17H-11Z', '#dff0c8', 2.5) +
    line('M7 -2Q17 -1 14 6Q12 10 6 9', 2.5) +
    path('M-8 2H4V11H-8Z', '#7fc24a', 2) +
    line('M-2 2Q0 -14 12 -16', 2.5) +
    path('M9 -20H17V-12H9Z', '#7fc24a', 2),
  JumpStart:
    path('M-17 -8H17V15H-17Z', '#e4525e', 2.5) +
    path('M-12 -14H-5V-8H-12ZM5 -14H12V-8H5Z', '#b9c6d8', 2.5) +
    line('M-12 3H-5M5 3H12M8.500 -.500V6.500', 3, '#fff'),
  Peek:
    path('M-13 -19H13V19H-13Z', '#b9834f', 2.5) + ellipse(0, -3, 6, 7, '#fff', 2.5) + ellipse(0, -3, 2.5, 3, INK, 1) + path('M-3 9H3V14H-3Z', INK, 1),
  MicrowavedFish:
    path('M-19 -13H19V14H-19Z', '#c3cfdf', 2.5) +
    path('M-15 -9H9V10H-15Z', '#5b6478', 2) +
    ellipse(-4, 0, 7, 4.5, '#7fc24a', 2) +
    path('M2 0L8 -5V5Z', '#7fc24a', 2) +
    ellipse(14, -5, 1.5, 1.5, '#e4525e', 1) +
    ellipse(14, 3, 1.5, 1.5, '#e4525e', 1),
  FakeCharger:
    path('M-12 -10H8V8H-12Z', '#fff', 2.5) +
    line('M-7 -10V-18M3 -10V-18', 3.5) +
    line('M-2 8Q-2 18 8 17Q18 16 16 6', 5.5) +
    line('M-2 8Q-2 18 8 17Q18 16 16 6', 2, '#59c08d') +
    group('translate(-13 -1) scale(.75)', path(bolt, '#ffd34d', 2)),
};
