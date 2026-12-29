// SVG building blocks. Every shape has the same dark outline.
export const INK = '#2a2036';
export const PAPER = '#fffdf5';
export const FONT = 'Baloo 2 ExtraBold';
export const COLORS = { sword: '#3f69a8', staff: '#7f4fc4', potion: '#d23a55', mask: '#23845a' };

export const outline = (width = 5) => `stroke="${INK}" stroke-width="${width}" stroke-linejoin="round" stroke-linecap="round"`;
export const path = (d, fill, width) => `<path d="${d}" fill="${fill}" ${outline(width)}/>`;
export const line = (d, width = 5, color = INK) =>
  `<path d="${d}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round"/>`;
export const ellipse = (x, y, rx, ry, fill, width) => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" ${outline(width)}/>`;
export const flat = (x, y, rx, ry, fill, opacity = 1) => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" opacity="${opacity}"/>`;
export const group = (transform, content) => `<g transform="${transform}">${content}</g>`;
export const text = (value, x, y, size, color = INK) =>
  `<text x="${x}" y="${y}" text-anchor="middle" font-family="${FONT}" font-size="${size}" fill="${color}">${value}</text>`;
export const rect = (x, y, w, h, r, fill, width = 2.5) =>
  `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" ${outline(width)}/>`;
