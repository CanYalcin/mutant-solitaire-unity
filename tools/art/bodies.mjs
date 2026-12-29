import { INK, ellipse, flat, line, path } from './shapes.mjs';

// What heroes and enemies have in common, on a canvas of 240 x 270.

// tube: outlined thick line, used for arms, tails and tentacles
export const tube = (d, c, w = 16) => line(d, w + 10) + line(d, w, c);
export const hand = (x, y, c) => ellipse(x, y, 11, 11, c);
// eye with a half-closed lid (lid 0 = wide open)
export function eye(x, y, r, skin, lid = 0.35, px = 0, py = 1) {
  let s = ellipse(x, y, r, r, '#fff', 4) + flat(x + px, y + py + r * 0.15, r * 0.42, r * 0.42, INK);
  if (lid) {
    const h = y - r + 2 * r * lid,
      w = Math.sqrt(r * r - (h - y) ** 2);
    s += path(`M${x - w} ${h}A${r} ${r} 0 0 1 ${x + w} ${h}Z`, skin, 4);
  }
  return s;
}
export const legs = (c, boot = '#5b4a63') =>
  tube('M103 228V250', c, 15) +
  tube('M137 228V250', c, 15) +
  path('M88 266Q86 250 102 250Q116 250 116 266Z', boot) +
  path('M124 266Q124 250 138 250Q154 250 152 266Z', boot);
export const torso = (c) => path('M80 236Q78 160 120 160Q162 160 160 236Q120 246 80 236Z', c);
export const head = (c, x = 120, y = 105, rx = 57, ry = 51) =>
  ellipse(x, y, rx, ry, c) + flat(x - rx * 0.35, y - ry * 0.55, rx * 0.28, ry * 0.16, '#fff', 0.35);
