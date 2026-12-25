import { FONT, INK, ellipse, flat, group, line, outline, path } from './shapes.mjs';

// The enemies on a canvas of 240 x 270. The parameter m is the mood: 0 normal, 1 laughing, 2 crying.

// tube: outlined thick line, used for arms, tails and tentacles
const tube = (d, c, w = 16) => line(d, w + 10) + line(d, w, c);
const hand = (x, y, c) => ellipse(x, y, 11, 11, c);
// eye with a half-closed lid (lid 0 = wide open)
function eye(x, y, r, skin, lid = 0.35, px = 0, py = 1) {
  let s = ellipse(x, y, r, r, '#fff', 4) + flat(x + px, y + py + r * 0.15, r * 0.42, r * 0.42, INK);
  if (lid) {
    const h = y - r + 2 * r * lid,
      w = Math.sqrt(r * r - (h - y) ** 2);
    s += path(`M${x - w} ${h}A${r} ${r} 0 0 1 ${x + w} ${h}Z`, skin, 4);
  }
  return s;
}
const legs = (c, boot = '#5b4a63') =>
  tube('M103 228V250', c, 15) +
  tube('M137 228V250', c, 15) +
  path('M88 266Q86 250 102 250Q116 250 116 266Z', boot) +
  path('M124 266Q124 250 138 250Q154 250 152 266Z', boot);
const torso = (c) => path('M80 236Q78 160 120 160Q162 160 160 236Q120 246 80 236Z', c);
const head = (c, x = 120, y = 105, rx = 57, ry = 51) =>
  ellipse(x, y, rx, ry, c) + flat(x - rx * 0.35, y - ry * 0.55, rx * 0.28, ry * 0.16, '#fff', 0.35);
// face in three moods: 0 normal, 1 laughing, 2 crying
function face(m, { x = 120, y = 106, g = 23, r = 14, s, my = 134, w = 15, mouth = true } = {}) {
  const both = (f) => f(x - g, -1) + f(x + g, 1);
  if (m === 1)
    return (
      both((X) => line(`M${X - r + 1} ${y + 5}Q${X} ${y - r - 3} ${X + r - 1} ${y + 5}`, 6)) +
      (mouth
        ? path(
            `M${x - w - 4} ${my - 7}Q${x} ${my - 1} ${x + w + 4} ${my - 7}Q${x + w} ${my + 15} ${x} ${my + 15}Q${x - w} ${my + 15} ${x - w - 4} ${my - 7}Z`,
            '#8c2f45',
            4,
          ) + flat(x, my + 9, w * 0.55, 4, '#ff8fa3')
        : '')
    );
  if (m === 2)
    return (
      both(
        (X, d) =>
          path(`M${X - 5} ${y + r - 3}V${y + r + 24}Q${X} ${y + r + 34} ${X + 5} ${y + r + 24}V${y + r - 3}Z`, '#8fd3ff', 3) +
          eye(X, y, r, s, 0) +
          flat(X, y + 2, r * 0.62, r * 0.62, INK) +
          flat(X + r * 0.25, y - r * 0.15, r * 0.24, r * 0.24, '#fff') +
          line(`M${X - d * 9} ${y - r - 10}L${X + d * 9} ${y - r - 3}`, 5),
      ) +
      (mouth ? path(`M${x - w + 3} ${my + 11}Q${x} ${my - 15} ${x + w - 3} ${my + 11}Q${x} ${my + 5} ${x - w + 3} ${my + 11}Z`, '#8c2f45', 4) : '')
    );
  return both((X, d) => eye(X, y, r, s, 0.42, -d * 2)) + (mouth ? line(`M${x - w + 3} ${my + 3}Q${x} ${my - 5} ${x + w - 2} ${my}`, 5) : '');
}
const arms = (c, h, l = [54, 208], r = [186, 208]) =>
  tube(`M88 182Q${l[0] + 4} ${(182 + l[1]) / 2 - 6} ${l[0]} ${l[1]}`, c) +
  tube(`M152 182Q${r[0] - 4} ${(182 + r[1]) / 2 - 6} ${r[0]} ${r[1]}`, c) +
  hand(...l, h) +
  hand(...r, h);
const paper = (x, y, r, s, w = 30, h = 38) =>
  group(
    `translate(${x} ${y}) rotate(${r})`,
    `<rect x="${-w / 2}" y="${-h / 2}" width="${w}" height="${h}" rx="3" fill="#fffdf5" ${outline(4)}/>` +
      (s
        ? `<text y="7" text-anchor="middle" font-family="${FONT}" font-size="19" fill="${INK}">${s}</text>`
        : line(`M${-w / 2 + 7} -8H${w / 2 - 7}M${-w / 2 + 7} 0H${w / 2 - 7}M${-w / 2 + 7} 8H${w / 2 - 12}`, 3, '#9a93a3')),
  );

export function queueCutter(m) {
  const s = '#f4c95d';
  return (
    legs('#54708f') +
    arms('#5f9e8f', s, [58, 214], [190, 190]) +
    paper(198, 166, 10, '99') +
    torso('#5f9e8f') +
    tube('M116 178Q104 130 134 84', s, 28) +
    flat(116, 150, 7, 6, '#b9772f') +
    flat(126, 126, 6, 7, '#b9772f') +
    flat(117, 104, 5, 6, '#b9772f') +
    flat(130, 168, 5, 5, '#b9772f') +
    group(
      'translate(54 -22) scale(.72)',
      tube('M96 62V34', s, 9) +
        tube('M144 62V34', s, 9) +
        ellipse(96, 30, 9, 9, '#b9772f') +
        ellipse(144, 30, 9, 9, '#b9772f') +
        path('M68 84Q40 70 38 92Q46 106 70 102Z', s) +
        path('M172 84Q200 70 202 92Q194 106 170 102Z', s) +
        head(s) +
        face(m, { s, my: 136 }),
    )
  );
}

export function salesStaff(m) {
  const s = '#8fc4e8';
  return (
    legs('#39415a') +
    arms('#fff', s, [52, 206], [188, 206]) +
    [52, 188]
      .map(
        (x) =>
          path(`M${x - 19} 218H${x + 19}L${x + 23} 256H${x - 23}Z`, x < 99 ? '#ffd34d' : '#ff7f8f', 4) +
          line(`M${x - 9} 218Q${x} 200 ${x + 9} 218`, 4),
      )
      .join('') +
    torso('#d8453f') +
    path('M90 180H116V194H90Z', '#fff', 3) +
    path('M66 92Q64 40 122 44Q178 42 176 90Q150 66 120 70Q90 68 66 92Z', '#3b2f52') +
    head(s) +
    path('M68 82Q90 50 172 78Q150 48 120 50Q80 50 68 82Z', '#3b2f52', 0) +
    face(m, { s, y: 98, mouth: false }) +
    ((k) =>
      path(`M${120 - 13 * k} 118L${120 - 38 * k} 146H${120 + 38 * k}L${120 + 13 * k} 118Z`, '#e9e4d8', 4) +
      ellipse(120, 146, 40 * k, 25 * k, '#e9e4d8') +
      ellipse(120, 146, 30 * k, 17 * k, '#8c2f45', 4) +
      ellipse(120, 146, 10 * k, 7 * k, '#e9e4d8', 4))([0.85, 1.1, 0.6][m]) +
    (m === 1 ? line('M70 166L56 176M170 166L184 176M66 148H50M174 148H190', 5, '#d8453f') : '')
  );
}

export function landlord(m) {
  const s = '#ee6a4d';
  return (
    path('M122 226V26H222V226Z', '#d9c39a') +
    path('M116 28L172 2L228 28Z', '#8f5b4a') +
    [44, 76, 108, 140, 172]
      .map((y, i) => [178, 202].map((x, j) => path(`M${x - 8} ${y}H${x + 8}V${y + 18}H${x - 8}Z`, (i + j) % 3 ? '#7fb6d6' : '#ffe07a', 3)).join(''))
      .join('') +
    group(
      'translate(-22 0)',
      tube('M92 222L70 256', s, 9) +
        tube('M148 222L170 256', s, 9) +
        tube('M104 228L98 260', s, 9) +
        tube('M136 228L142 260', s, 9) +
        tube('M88 186Q52 190 48 170', s) +
        tube('M152 186Q182 188 190 206', s) +
        path('M48 172Q18 158 26 126Q34 112 48 116L42 136L60 120Q76 134 66 158Q60 170 48 172Z', s) +
        path('M190 200Q214 196 218 218Q216 236 200 238L204 222L188 232Q172 222 178 208Z', s) +
        torso('#e9dfc7') +
        path('M108 161L120 176L132 161Z', s, 4) +
        line('M120 176V232', 4) +
        group('translate(100 206)', ellipse(0, 0, 8, 8, '#f3c544', 4) + line('M0 8V24M0 18H7', 5)) +
        head(s, 120, 108, 55, 47) +
        path('M70 88Q120 44 170 88Q160 60 120 58Q80 60 70 88Z', '#7a6a5a', 4) +
        face(m, { s, my: 137 }),
    )
  );
}

export function trafficOfficer(m) {
  const c = ['#ff5f57', '#ffcf3f', '#4fc06a'];
  return (
    legs('#33415f') +
    arms('#33415f', '#f0c29b', [52, 180], [190, 200]) +
    paper(200, 184, 12) +
    torso('#d9ef4a') +
    path('M81 206Q120 214 159 206V218Q120 226 81 218Z', '#cfd8e3', 4) +
    line('M52 176V150', 11) +
    line('M52 176V150', 4, '#d8d8d8') +
    ellipse(52, 134, 19, 19, '#ff5f57') +
    line('M42 134H62', 6, '#fff') +
    `<rect x="78" y="26" width="84" height="138" rx="24" fill="#4a5064" ${outline()}/>` +
    path('M70 40Q72 4 120 2Q168 4 170 40Q120 26 70 40Z', '#33415f') +
    path('M64 42Q120 22 176 42Q172 54 120 44Q68 54 64 42Z', '#1f2740', 4) +
    c
      .map((k, i) => {
        const y = [62, 92, 122][i];
        return m === 1
          ? ellipse(120, y, 15, 14, k, 4) + line(`M109 ${y + 4}Q120 ${y - 12} 131 ${y + 4}`, 5)
          : (m === 2 ? path(`M${i % 2 ? 128 : 104} ${y + 6}v18q4 8 8 0v-18z`, '#8fd3ff', 3) : '') +
              ellipse(120, y, 15, 14, k, 4) +
              flat(120, y + 2, m === 2 ? 8 : 6, m === 2 ? 8 : 6, INK) +
              (m === 2 ? flat(123, y - 1, 3, 3, '#fff') : path(`M106 ${y - 5}A15 14 0 0 1 134 ${y - 5}Z`, '#4a5064', 4));
      })
      .join('') +
    (m === 1
      ? path('M102 142Q120 147 138 142Q134 160 120 160Q106 160 102 142Z', '#8c2f45', 4)
      : m === 2
        ? line('M108 154Q120 140 132 154', 5, '#fff')
        : line('M108 149H132', 5, '#fff'))
  );
}

export function angryCustomer(m) {
  const s = '#f6c042',
    k = m === 2 ? 0.8 : 1;
  const sp = [];
  for (let a = -200; a <= 20; a += 22) sp.push(group(`translate(120 134) rotate(${a})`, path('M88 -11L108 0L88 11Z', '#e58a2f', 4)));
  return (
    legs('#54708f') +
    group(
      `translate(${120 * (1 - k)} ${240 * (1 - k)}) scale(${k})`,
      sp.join('') +
        path('M34 134Q4 118 8 150Q14 172 40 158Z', '#e58a2f') +
        path('M206 134Q232 112 234 142Q230 168 202 158Z', '#e58a2f') +
        ellipse(120, 134, 94, 96, s) +
        `<path d="M34 164Q120 196 206 164Q186 229 120 229Q54 229 34 164Z" fill="#fff3d0"/>` +
        flat(76, 72, 20, 9, '#fff', 0.45) +
        (m ? '' : line('M70 82L104 98M170 82L136 98', 9)) +
        face(m, { s, y: 122, g: 34, r: 21, my: 168, w: 24 }),
    ) +
    paper(222, 176, 12, '', 30, 56)
  );
}
