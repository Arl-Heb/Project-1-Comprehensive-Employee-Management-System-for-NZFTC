// The old work computer in the README, and the pretend system that runs on it.

// ─── Drawing ──────────────────────────────────────────────────────────────────
export const n = v => +(+v).toFixed(2);
const extra = more => (more ? ` ${more}` : '');
export const shape = (d, fill, more) => `<path d="${d}" fill="${fill}"${extra(more)}/>`;
export const line = (d, colour, width, more) => shape(d, 'none', `stroke="${colour}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round"${extra(more)}`);
export const box = (x, y, w, h, fill, round = 0, more = '') => `<rect x="${n(x)}" y="${n(y)}" width="${n(w)}" height="${n(h)}" fill="${fill}"${round ? ` rx="${round}"` : ''}${extra(more)}/>`;
export const dot = (x, y, r, fill, more) => `<circle cx="${n(x)}" cy="${n(y)}" r="${n(r)}" fill="${fill}"${extra(more)}/>`;
const oval = (x, y, rx, ry, fill, more) => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}"${extra(more)}/>`;
export const at = (x, y, what, more = '') => `<g transform="translate(${n(x)} ${n(y)})${more}">${what}</g>`;
export const text = (x, y, words, size, fill, font = 'Window', anchor = 'start', more = '') => `<text x="${n(x)}" y="${n(y)}" font-size="${size}" fill="${fill}" font-family="${font}"${anchor === 'start' ? '' : ` text-anchor="${anchor}"`}${extra(more)}>${String(words).replace(/&/g, '&amp;').replace(/</g, '&lt;')}</text>`;
export const range = count => Array.from({ length: count }, (_, i) => i);
export const mix = (a, b, u) => a + (b - a) * u;
export const clamp = u => Math.max(0, Math.min(1, u));
export const ease = u => { u = clamp(u); return u * u * (3 - 2 * u); };
export const spring = u => { u = clamp(u); return 1 + 2.9 * (u - 1) ** 3 + 1.9 * (u - 1) ** 2; };

export const INK = '#1d1b17';
export const GREY = '#c9c5b8';
export const PAPER = '#fffdf4';
export const NAVY = '#24407c';
export const RED = '#c23a2a';
export const GREEN = '#3f7d3a';
export const DESKTOP = '#4d8078';
const LIGHT = '#f6f3e8';
const DARK = '#77736a';
const PLASTIC_DARK = '#a3926a';
const SHADOW = '#2a1609';
const PEN = '#2b2a55';

export const defs = `<linearGradient id="plastic" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ece0bf"/><stop offset=".55" stop-color="#dccda5"/><stop offset="1" stop-color="#bfae83"/></linearGradient>
<linearGradient id="case" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#e3d6b1"/><stop offset="1" stop-color="#c4b38a"/></linearGradient>
<linearGradient id="desk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7d5231"/><stop offset="1" stop-color="#5a3820"/></linearGradient>
<radialGradient id="tube" cx=".5" cy=".5" r=".72"><stop offset=".55" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity=".62"/></radialGradient>
<radialGradient id="glow"><stop offset="0" stop-color="#ffe6a8" stop-opacity=".55"/><stop offset="1" stop-color="#ffe6a8" stop-opacity="0"/></radialGradient>
<radialGradient id="room" cx=".5" cy=".42" r=".75"><stop offset=".5" stop-color="#1c0f06" stop-opacity="0"/><stop offset="1" stop-color="#1c0f06" stop-opacity=".5"/></radialGradient>
<pattern id="scan" width="4" height="4" patternUnits="userSpaceOnUse"><rect width="4" height="1.6" fill="#000" opacity=".2"/></pattern>
<clipPath id="glass"><path d="M14 4Q193 -8 372 4Q383 6 384 18Q392 145 384 272Q383 284 372 286Q193 298 14 286Q3 284 2 272Q-6 145 2 18Q3 6 14 4z"/></clipPath>`;

// ─── Windows ──────────────────────────────────────────────────────────────────
export const bevel = (x, y, w, h, fill = GREY, sunk = false) => box(x, y, w, h, fill)
  + shape(`M${x} ${y + h}V${y}H${x + w}l-3 3H${x + 3}V${y + h - 3}z`, sunk ? DARK : LIGHT) + shape(`M${x + w} ${y}V${y + h}H${x}l3 -3H${x + w - 3}V${y + 3}z`, sunk ? LIGHT : DARK);
export const windowBox = (x, y, w, h, title, colour = NAVY) => box(x + 5, y + 5, w, h, '#000', 0, 'opacity=".28"') + bevel(x, y, w, h) + box(x + 5, y + 5, w - 10, 23, colour)
  + text(x + 11, y + 23, title, 20.5, '#fff') + bevel(x + w - 25, y + 8, 17, 17) + line(`M${x + w - 20} ${y + 13}l7 7m0 -7l-7 7`, INK, 2.2);
const pushButton = (x, y, w, words) => bevel(x, y, w, 28) + text(x + w / 2, y + 20, words, 20.5, INK, 'Window', 'middle');
export const taskbar = (w, h) => box(0, h - 30, w, 30, GREY) + box(0, h - 30, w, 2, LIGHT) + bevel(4, h - 26, 68, 23) + text(38, h - 9, 'Start', 20.5, INK, 'Window', 'middle') + bevel(w - 86, h - 26, 82, 23, GREY, true) + text(w - 45, h - 9, '4:59 PM', 19.5, INK, 'Window', 'middle');
export const wallpaper = (w, h) => box(0, 0, w, h, DESKTOP) + range(Math.ceil(h / 32)).map(j => range(Math.ceil(w / 34)).map(i => box(i * 34 + (j % 2) * 17, j * 32, 3, 3, '#5d9188')).join('')).join('');
export const stamp = (words, colour, w) => text(1, 8, words, 17, colour, 'Big', 'middle') + box(-w / 2, -18, w, 34, 'none', 4, `stroke="${colour}" stroke-width="4"`);

// The frog from the app's profile pictures, in pixels
const FROG = ['..gg....gg..', '.gwwg..gwwg.', '.gwkg..gkwg.', '.gggggggggg.', 'gggggggggggg', 'ggkggggggkgg', 'gggkkkkkkggg', '.gggrrrrggg.', '..llllllll..', '.gllllllllg.', 'gg.llllll.gg'];
const FROG_COLOURS = { g: '#5f9e3c', w: '#fff', k: '#17240f', r: '#c8604f', l: '#a9cf6e' };
export const frog = size => FROG.flatMap((row, y) => [...row].map((c, x) => (c === '.' ? '' : box(x * size, y * size, size + 0.4, size + 0.4, FROG_COLOURS[c])))).join('');

// Little pictures, 40 wide and 40 tall, for the desktop and the buttons
export const ICONS = {
  lock: line('M12 20V13a8 8 0 0 1 16 0v7', DARK, 5) + box(6, 18, 28, 20, '#e0b04a', 3) + dot(20, 26, 3.4, INK) + box(18.6, 26, 2.8, 8, INK),
  pay: box(4, 4, 32, 32, '#f4eed9') + box(4, 4, 32, 8, '#7f9a56') + text(20, 33, '$', 27, '#3a2c22', 'Window', 'middle'),
  leave: box(3, 28, 34, 9, '#e8cf8a') + shape('M20 5q18 2 18 15h-36q0 -13 18 -15z', '#d9603a') + shape('M20 5q6 6 6 15h-12q0 -9 6 -15z', '#f0c869') + box(18.6, 18, 3, 16, '#6a4c36'),
  training: shape('M8 24h24l-3 13h-6l-3 -6l-3 6h-6z', RED) + dot(20, 17, 14, '#e0b04a') + dot(20, 17, 10, '#f3cf74') + line('M14 17l4 5l8 -10', '#6a4c36', 3.4),
  staff: dot(13, 13, 7, '#c98d62') + shape('M1 36q0 -15 12 -15t12 15z', NAVY) + dot(28, 16, 7, '#a86f49') + shape('M16 39q0 -15 12 -15t12 15z', RED),
  holidays: box(4, 6, 32, 31, PAPER) + box(4, 6, 32, 9, RED) + box(10, 2, 4, 8, INK) + box(26, 2, 4, 8, INK) + range(6).map(i => box(8 + (i % 3) * 9, 19 + Math.floor(i / 3) * 9, 6, 6, i === 4 ? '#e0b04a' : GREY)).join(''),
  forms: shape('M3 5h34v23H19l-9 9v-9H3z', PAPER, `stroke="${INK}" stroke-width="2"`) + box(18, 9, 4, 10, RED) + box(18, 21, 4, 4, RED),
};

// ─── What happens, in seconds ─────────────────────────────────────────────────
const ON = 0.7;
const BOOT = 1.1;
const SPLASH = 3.5;
const DESK = 4.4;
const PASSWORDS = [['password', 1.7], ['password1', 1.45], ['PASSWORD', 1.2], ['mittens', 1.05], ['mittens2', 0.95]];
let next = DESK + 0.35;
const TRIES = PASSWORDS.map(([word, length]) => {
  const from = next;
  next += length;
  return { word, from, fail: from + length * 0.62, end: next };
});
const LOCK = TRIES.at(-1).fail + 0.25;
const OPEN = LOCK + 3.6;
const LIFT = LOCK + 2.1;
const IN = OPEN + 1.3;
const OFF = IN + 3.6;
const FOUND = { word: 'admin123', from: OPEN + 0.15, fail: IN - 0.15, end: IN };
export const LENGTH = Math.round((OFF + 0.7) * 10) / 10;
export const STILL = LOCK + 1.2;

const show = (moves, from, to, what) => moves(t => ({ see: t >= from && t < to ? 1 : 0 }), what);
const pop = (moves, from, to, x, y, what) => moves(t => { const u = 0.5 + 0.5 * clamp((t - from) / 0.12); return { x, y, wide: u, tall: u, see: t >= from && t < to ? 1 : 0 }; }, what);
const power = t => (t >= ON && t < OFF ? 1 : 0);
// The lockout counts from 30 to 0
const countdown = (moves, draw) => {
  const tick = (OPEN - LOCK - 0.45) / 31;
  return range(31).map(i => show(moves, i ? LOCK + 0.35 + tick * i : LOCK, i === 30 ? OPEN : LOCK + 0.35 + tick * (i + 1), draw(30 - i))).join('');
};
// Hands in the air and everything rattling, after each wrong password
const argh = t => TRIES.reduce((sum, { fail }) => { const u = (t - fail) / 0.3; return sum + (u > 0 && u < 1 ? Math.sin(u * Math.PI) : 0); }, 0);
const shake = t => argh(t) * Math.sin(t * 70) * 4;
// Looking under the keyboard
const lift = t => ease((t - LIFT) / 0.35) * (1 - ease((t - OPEN + 0.35) / 0.3));

// ─── On the screen, 386 wide and 290 tall ─────────────────────────────────────
const AMBER = '#ffb84a';
function booting(moves) {
  const lines = ['NZFTC BIOS  (C) 1994', '', 'Memory test', 'Keyboard ......... found', 'Mouse ............ found', 'Coffee ........... missing', '', 'Starting staff system'];
  const memory = [128, 256, 384, 512, 640];
  return lines.map((words, i) => (words ? show(moves, BOOT + i * 0.2, SPLASH, text(18, 34 + i * 29, words, 28, AMBER, 'Terminal')) : '')).join('')
    + memory.map((k, i) => show(moves, BOOT + 0.4 + i * 0.12, i === 4 ? SPLASH : BOOT + 0.52 + i * 0.12, text(160, 92, i === 4 ? `${k}K OK` : `${k}K`, 28, AMBER, 'Terminal'))).join('')
    + range(12).map(i => show(moves, BOOT + 1.55 + i * 0.06, SPLASH, box(20 + i * 29, 250, 24, 18, AMBER))).join('');
}
const splash = () => box(0, 0, 386, 290, '#e4dcc4') + ['#7f9a56', '#e0b04a', '#d9803a', '#b9482f', '#6a3b34'].map((colour, i) => box(0, 60 + i * 9, 386, 9, colour)).join('')
  + text(193, 186, 'NZFTC', 62, '#3a2c22', 'Big', 'middle') + text(193, 224, 'Employee Management System', 27, '#6a4c36', 'Window', 'middle') + text(193, 268, 'Loading...', 24, '#8a6e52', 'Window', 'middle');
function signIn(moves) {
  const dots = [...TRIES, FOUND].map(({ word, from, fail, end }) => [...word].map((_, i) => show(moves, from + (fail - from - 0.1) * (i + 1) / word.length, end, dot(186 + i * 15, 158, 4.6, INK))).join('')).join('');
  return windowBox(76, 30, 292, 206, 'NZFTC sign in') + bevel(90, 70, 68, 68, '#e9d9a8', true) + at(94, 78, frog(5)) + text(124, 166, 'Hello', 19.5, INK, 'Window', 'middle')
    + text(172, 82, 'User name', 20.5, INK) + bevel(170, 88, 186, 28, PAPER, true) + text(179, 109, 'admin', 22, INK) + text(172, 138, 'Password', 20.5, INK) + bevel(170, 144, 186, 28, PAPER, true) + pushButton(170, 190, 88, 'Sign in') + pushButton(268, 190, 88, 'Cancel') + dots;
}
const oops = i => windowBox(0, 0, 262, 112, `Oops ${i + 1} of 5`, i > 2 ? RED : NAVY) + dot(32, 62, 16, RED) + line('M25 55l14 14m0 -14l-14 14', '#fff', 4) + text(60, 58, 'Invalid user name', 22, INK) + text(60, 79, 'or password.', 22, INK);
const padlock = shape('M14 34V20a20 20 0 0 1 40 0v14h-9V21a11 11 0 0 0 -22 0v13z', DARK) + box(4, 33, 60, 48, '#e0b04a', 4) + box(4, 68, 60, 13, '#b9862c', 4) + dot(34, 52, 7, INK) + box(31, 54, 6, 15, INK);
const locked = moves => windowBox(0, 0, 326, 186, 'Locked out', RED) + at(18, 48, padlock) + text(98, 62, 'Too many wrong attempts.', 22, INK) + text(98, 85, 'Please wait', 22, INK)
  + countdown(moves, left => text(204, 146, left, 48, RED, 'Big', 'middle')) + text(204, 172, 'seconds', 22, INK, 'Window', 'middle');
const signedIn = moves => [
  [8, 8, 184, 116, 'Payroll', '#5f7a3a', box(14, 38, 156, 66, PAPER) + text(22, 58, 'Payslip', 20.5, INK) + text(162, 95, '$$$', 32, '#5f7a3a', 'Window', 'end') + line('M22 70h80M22 82h60', '#b8b2a0', 3)],
  [198, 24, 180, 112, 'Leave', '#b9602f', text(14, 56, 'Two weeks off?', 20.5, INK) + at(90, 82, stamp('APPROVED', GREEN, 148), ' rotate(-6)')],
  [22, 130, 176, 108, 'Training', '#7a4a86', text(14, 54, 'Fire safety', 20.5, INK) + bevel(14, 64, 148, 24, PAPER, true) + range(8).map(i => show(moves, IN + 1.1 + i * 0.12, OFF + 1, box(19 + i * 17.5, 69, 14, 14, '#7a4a86'))).join('')],
  [204, 142, 174, 108, 'Holidays', '#2f6f86', range(18).map(i => box(14 + (i % 6) * 25, 36 + Math.floor(i / 6) * 22, 21, 18, i === 10 ? '#e0b04a' : PAPER)).join('') + line('M112 54q12 -8 26 4t-8 22t-24 -8t6 -20', RED, 3)],
].map(([x, y, w, h, title, colour, inside], i) => pop(moves, IN + 0.25 + i * 0.3, OFF + 1, x, y, windowBox(0, 0, w, h, title, colour) + inside)).join('');

const screen = moves => box(0, 0, 386, 290, '#120d06') + booting(moves) + show(moves, SPLASH, DESK, splash())
  + show(moves, DESK, OFF + 1, wallpaper(386, 290) + [['pay', 'Payroll'], ['leave', 'Leave'], ['forms', 'Forms']].map(([icon, name], i) => at(14, 12 + i * 68, ICONS[icon] + text(20, 55, name, 17, '#fff', 'Window', 'middle'))).join('') + taskbar(386, 290)
    + show(moves, DESK + 0.15, IN, signIn(moves)) + TRIES.map(({ fail }, i) => pop(moves, fail, OPEN, 16 + i * 17, 20 + i * 20, oops(i))).join('')
    + moves(t => ({ see: t >= LOCK && t < OPEN ? 0.45 : 0 }), box(0, 0, 386, 290, '#2a0d08')) + pop(moves, LOCK, OPEN, 30, 46, locked(moves)) + signedIn(moves));

// ─── The computer ─────────────────────────────────────────────────────────────
// An old tube opens from a bright line in the middle, and shrinks back to one
function tube(t) {
  const [on, off] = [t - ON, t - OFF];
  const tall = off > 0 ? mix(1, 0.012, clamp(off / 0.14)) : mix(0.012, 1, ease((on - 0.12) / 0.16));
  const wide = off > 0.14 ? 1 - clamp((off - 0.14) / 0.16) : clamp(on / 0.12);
  return { x: 193, y: 145, wide: Math.max(wide, 0.001), tall, see: t < ON || off > 0.32 ? 0 : 1 };
}
const flash = t => ({ see: t > OFF ? 1 : 1 - clamp((t - ON - 0.2) / 0.2) });
export const glass = inside => `<g clip-path="url(#glass)">${box(-8, -8, 402, 306, '#1b1c18')}${inside}${box(-8, -8, 402, 306, 'url(#scan)')}${box(-8, -8, 402, 306, 'url(#tube)')}${shape('M20 16Q90 6 170 8L70 130Q24 160 16 200Q8 90 20 16z', '#fff', 'opacity=".09"')}</g>`;
const monitorCase = shape('M50 148H476Q498 148 500 170L504 552Q504 578 478 580H48Q22 578 22 552L26 170Q28 148 50 148z', 'url(#plastic)') + shape('M50 148H476Q498 148 500 170L500.3 176Q498 158 476 157H50Q28 158 25.7 176L26 170Q28 148 50 148z', '#fbf3da')
  + shape('M60 176H466Q478 176 478 190V486Q478 500 466 500H60Q48 500 48 486V190Q48 176 60 176z', '#a89870') + shape('M66 182H460Q472 182 472 194V482Q472 494 460 494H66Q54 494 54 482V194Q54 182 66 182z', '#3a3226')
  + range(9).map(i => box(196 + i * 15, 160, 9, 5, '#bfae83', 2)).join('') + box(52, 520, 150, 34, '#c9b98e', 3, `stroke="${PLASTIC_DARK}" stroke-width="2"`) + text(127, 545, 'Rangitira IT', 27, '#5a4a2a', 'Window', 'middle')
  + range(3).map(i => dot(330 + i * 40, 538, 13, PLASTIC_DARK) + dot(330 + i * 40, 536, 12, '#e9ddba') + line(`M${330 + i * 40} 536l${[-5, 2, 6][i]} -9`, '#8f7f58', 3)).join('') + box(444, 528, 28, 18, PLASTIC_DARK, 4);

const monitor = moves => box(150, 574, 226, 34, PLASTIC_DARK, 6) + box(120, 592, 286, 16, '#c4b38a', 6)
  + moves(t => ({ x: shake(t) }), monitorCase + at(70, 193, glass(moves(tube, at(-193, -145, screen(moves)) + moves(flash, box(-193, -145, 386, 290, '#fff6d8'))) + moves(t => ({ y: (t * 70) % 400 - 60, see: power(t) * 0.1 }), box(0, 0, 386, 44, '#fff')))));

const base = moves => oval(270, 712, 275, 16, SHADOW, 'opacity=".5"') + box(12, 604, 506, 106, 'url(#case)', 8) + box(12, 604, 506, 7, '#f4ead0', 4) + box(12, 696, 506, 14, PLASTIC_DARK, 6)
  + at(34, 628, box(0, 0, 190, 54, '#d2c398', 4, `stroke="${PLASTIC_DARK}" stroke-width="2.5"`) + box(14, 20, 162, 9, INK, 2) + box(80, 14, 30, 21, '#bfae83', 3) + box(150, 38, 22, 8, '#b5a47a', 2) + moves(t => ({ see: t > BOOT && t < DESK && t * 5 % 1 > 0.4 ? 1 : 0 }), dot(24, 42, 4, '#8fe060')))
  + range(8).map(i => box(244 + i * 12, 630, 5, 50, '#8f7f58', 2)).join('')
  + at(350, 628, box(0, 0, 84, 52, INK, 4) + countdown(moves, left => text(42, 41, left, 50, '#ff5a36', 'Terminal', 'middle')) + moves(t => ({ see: power(t) && (t < LOCK || t >= OPEN) ? 1 : 0 }), text(42, 41, '66', 50, '#ff5a36', 'Terminal', 'middle')))
  + moves(t => ({ y: Math.abs(t - ON) < 0.12 ? 3 : 0 }), dot(478, 656, 22, PLASTIC_DARK) + dot(478, 653, 20, '#e9ddba') + line('M478 644v9M471 648a9 9 0 1 0 14 0', '#8f7f58', 3)) + moves(t => ({ see: power(t) }), dot(448, 654, 5, '#8fe060'));

// ─── The desk ─────────────────────────────────────────────────────────────────
// Which finger presses which key, and when
const SPOTS = [150, 390, 210, 340, 250, 430, 180, 370];
const PRESSES = [...TRIES, FOUND].flatMap(({ word, from, fail }) => [
  ...[...word].map((_, i) => ({ time: from + (fail - from - 0.1) * (i + 1) / word.length, x: SPOTS[(i * 3 + word.length) % 8], y: [786, 804, 822][i % 3] })),
  { time: fail - 0.03, x: 470, y: 812 },
]).map(press => ({ ...press, right: press.x >= 300 }));

const paperNote = (words, colour, size) => box(-62, -36, 128, 82, '#000', 0, 'opacity=".3"') + box(-66, -40, 128, 82, colour) + box(-66, -40, 128, 14, '#000', 0, 'opacity=".07"') + text(-2, 18, words, size, PEN, 'Hand', 'middle');
const stickyNotes = moves => TRIES.map(({ word, from, fail }, i) => {
  const colour = ['#f2dc6b', '#f0b7a4', '#b9d08a', '#f2dc6b', '#a9cbd0'][i];
  return moves(t => {
    const size = Math.max(0.01, spring((t - from + 0.2) / 0.25));
    const fall = Math.max(0, t - IN - 0.3 - i * 0.09);
    return { x: 566 + (i % 2 ? 5 : -5) + shake(t) * 0.6, y: 196 + i * 84 + fall * fall * 900, turn: [-5, 4, -3, 6, -4][i] + fall * (i % 2 ? 90 : -90), wide: size, tall: size, see: t < from - 0.2 || fall > 1.1 ? 0 : 1 };
  }, box(-52, -36, 110, 80, '#000', 0, 'opacity=".25"') + shape('M-56 -40H54V30L42 42H-56z', colour) + shape('M54 30L42 42V30z', '#000', 'opacity=".2"') + box(-56, -40, 110, 14, '#000', 0, 'opacity=".07"') + text(0, 8, word, 25, PEN, 'Hand', 'middle')
    + moves(t => ({ x: -46, wide: Math.max(0.01, clamp((t - fail) / 0.15)), see: t >= fail ? 1 : 0 }), line('M0 8L30 -6L52 10L92 -5', RED, 5)));
}).join('');

const mug = moves => at(582, 706, moves(t => ({ x: shake(t) * 0.5, y: -Math.abs(shake(t)) }), oval(2, 42, 42, 9, SHADOW, 'opacity=".5"') + line('M28 -12q26 -4 24 16t-28 18', '#e6dcc2', 9) + shape('M-34 -34H32L28 34Q26 42 -2 42T-30 34z', '#f3ead0') + shape('M12 -34H32L28 34Q26 41 10 42z', '#c9bb95')
    + oval(-1, -34, 33, 9, '#d9ccaa') + oval(-1, -32, 28, 6.5, '#4a2a16') + text(-4, 2, 'I hate', 17, RED, 'Window', 'middle') + text(-4, 19, 'Mondays', 16, RED, 'Window', 'middle')))
  + range(2).map(i => moves(t => { const u = (t * 9 / LENGTH + i * 0.5) % 1; return { x: 572 + i * 18 + 6 * Math.sin(u * 7 + i * 2), y: 664 - u * 52, see: Math.sin(u * Math.PI) * 0.4, tall: 0.7 + u * 0.5 }; }, line('M0 0q-9 -12 0 -22t0 -22', '#fff', 5))).join('');
const mouse = line('M596 802Q600 768 560 758T520 716', '#b5a47a', 5) + at(596, 846, oval(4, 8, 34, 46, SHADOW, 'opacity=".45"') + shape('M-30 -8Q-30 -44 0 -44T30 -8V14Q30 44 0 44T-30 14z', 'url(#plastic)') + line('M-29 -8H29M0 -43V-8', PLASTIC_DARK, 3));

function keyboard(moves) {
  const keys = [...range(4).flatMap(row => range(13).map(i => [66 + i * 33 + row * 4, 768 + row * 22, i === 12 ? 70 - row * 4 : 29, i > 10 || i < 1])), ...[[66, 30], [100, 30], [134, 300], [438, 44], [486, 46]].map(([x, w]) => [x, 856, w, w > 60])];
  const outline = y => `M44 ${750 + y}H556Q564 ${750 + y} 565 ${758 + y}L574 ${878 + y}Q574 ${888 + y} 562 ${888 + y}H38Q26 ${888 + y} 26 ${878 + y}L35 ${758 + y}Q36 ${750 + y} 44 ${750 + y}z`;
  const key = ([x, y, w, dark]) => {
    const art = box(x, y, w, 20, PLASTIC_DARK, 3) + box(x + 2, y, w - 4, 15, dark ? '#cdbd93' : '#f1e7ca', 3);
    const mine = PRESSES.filter(p => p.x >= x && p.x < x + w + 4 && p.y >= y - 1 && p.y < y + 21);
    return mine.length && y < 850 ? moves(t => ({ y: mine.some(p => Math.abs(t - p.time) < 0.06) ? 4 : 0 }), art) : art;
  };
  return moves(t => ({ x: 300, y: 878 - 78 * lift(t), tall: 1 - 0.3 * lift(t), turn: argh(t) * Math.sin(t * 60) * 1.5 }), at(-300, -878, shape(outline(12), SHADOW, 'opacity=".45"') + shape(outline(0), 'url(#case)') + shape('M44 750H556Q564 750 565 758H35Q36 750 44 750z', '#f4ead0') + box(54, 762, 492, 118, '#8f7f58', 4) + keys.map(key).join('')));
}

// A left hand with one finger out. Its fingertip is at 0,0
const SKIN = '#c98d62';
const CREASE = '#a86f49';
const hand = shape('M-58 128Q-66 60 -44 50Q-20 40 14 52Q30 74 14 128z', SKIN) + box(-10, 0, 21, 76, SKIN, 10) + shape('M-6 6q7 -6 13 0v8q-6 5 -13 0z', '#efc3a0') + line('M-6 34h12M-6 40h12', CREASE, 1.8) + line('M-27 48q-4 14 0 28M-43 53q-5 12 -1 26M-10 70q3 8 1 18', CREASE, 2.4)
  + shape('M12 64q22 0 20 22t-22 26z', SKIN) + line('M12 66q18 2 17 20', CREASE, 2.2) + shape('M-64 122H22L30 150H-70z', '#f4eedd') + line('M-66 146H26', '#c9bfa5', 2) + dot(12, 136, 4, '#c9bfa5') + shape('M-72 150H32L52 330H-92z', '#8fa7b8') + line('M-52 152l-8 170M-32 152l-4 170M-12 152v170M8 152l6 170', '#7890a3', 4);

function handAt(right, t) {
  const mine = PRESSES.filter(p => p.right === right);
  const home = { x: right ? 400 : 200, y: 838 };
  const towards = (a, b, u) => ({ x: mix(a.x, b.x, u), y: mix(a.y, b.y, u) });
  const i = mine.findIndex(p => p.time > t);
  const [last, now] = [i < 0 ? mine.at(-1) : mine[i - 1], mine[i]];
  let spot;
  if (now && last && now.time - last.time <= 0.6) spot = towards(last, now, ease((t - last.time) / ((now.time - last.time) * 0.85)));
  else {
    spot = last ? towards(last, home, ease((t - last.time - 0.1) / 0.35)) : home;
    if (now) spot = towards(spot, now, ease((t - now.time + 0.35) / 0.33));
  }
  let { x, y } = spot;
  if (!mine.some(p => Math.abs(t - p.time) < 0.07)) y += 12;
  if (right && t > LOCK + 0.3 && t < LIFT) y -= Math.max(0, Math.sin(t * 16)) * 9;
  const under = lift(t);
  x = mix(x, right ? 528 : 72, under);
  y = mix(y, 792, under) - 75 * under;
  if (right) {
    const start = ease((t - 0.05) / 0.4) * (1 - ease((t - ON - 0.05) / 0.45));
    x = mix(x, 478, start);
    y = mix(y, 664, start);
  }
  const side = right ? 1 : -1;
  y += 230 * ease((t - IN - 0.2) / 0.5) * (1 - ease((t - LENGTH + 0.45) / 0.45)) - argh(t) * 70;
  return { x: x + side * argh(t) * 26, y, turn: side * (argh(t) * 22 + under * 14) };
}
const hands = moves => [false, true].map(right => moves(t => handAt(right, t), `<g transform="scale(${right ? -0.95 : 0.95} .95)">${hand}</g>`)).join('');

export const workstation = moves => moves(t => ({ x: 263, y: 350, see: power(t) * (t < DESK ? 0.7 : 1) }), oval(0, 0, 400, 330, 'url(#glow)')) + base(moves) + monitor(moves) + stickyNotes(moves)
  + at(300, 838, paperNote(FOUND.word, '#f2dc6b', 32), ' rotate(-3)') + mug(moves) + mouse + keyboard(moves) + hands(moves);

// ─── The room ─────────────────────────────────────────────────────────────────
export const room = (w, h, desk) => box(0, 0, w, desk, '#8b8a5c') + range(Math.ceil(w / 64) + 1).map(i => box(i * 64 - 8, 0, 30, desk, '#96946a')).join('')
  + range(Math.ceil(desk / 118)).map(j => range(Math.ceil(w / 64)).map(i => at(i * 64 + 39, 40 + j * 118 + (i % 2) * 59, shape('M0 -20q14 12 0 26q-14 -14 0 -26z', '#b98a3c') + shape('M0 -8q7 6 0 13q-7 -7 0 -13z', '#7a5a2a'))).join('')).join('')
  + box(0, desk - 34, w, 34, '#6b452a') + box(0, desk - 34, w, 5, '#8a5d3b') + box(0, desk, w, h - desk, 'url(#desk)') + range(9).map(i => line(`M${-20 + i * 13} ${desk + 28 + i * 36}Q${n(w * 0.32)} ${desk + 14 + i * 36} ${n(w * 0.62)} ${desk + 30 + i * 36}T${w + 20} ${desk + 22 + i * 36}`, '#4a2c17', 2, 'opacity=".5"')).join('') + box(0, desk, w, 5, '#95653f');
export const evening = (w, h) => box(0, 0, w, h, 'url(#room)') + range(Math.round(w * h / 5500)).map(i => dot((i * 137.5) % w, (i * 89.3) % h, 0.7 + (i % 4) * 0.3, i % 3 ? '#fff4d8' : SHADOW, 'opacity=".26"')).join('');

const plaque = (w, h) => box(4 - w / 2, 6 - h / 2, w, h, '#3b2a18', 6, 'opacity=".35"') + box(-w / 2, -h / 2, w, h, '#4a2f1c', 6);
export const sign = () => at(0, 3, plaque(224, 82) + box(-104, -33, 208, 66, '#d2a54a', 3) + box(-100, -29, 200, 58, 'none', 2, 'stroke="#8a6420" stroke-width="2"')) + text(3, 6, 'NZFTC', 25, '#3b2412', 'Big', 'middle') + text(0, 26, 'STAFF SYSTEM', 21, '#5a3a18', 'Window', 'middle', 'letter-spacing="2"');
export function clock(moves) {
  const start = Math.floor(LOCK) * 6;
  const second = t => (t < LOCK ? Math.floor(t) * 6 : start + 180 * clamp((t - LOCK - 0.35) / (OPEN - LOCK - 0.45)) + (t > OPEN ? Math.floor(t - OPEN) * 6 : 0));
  return dot(4, 6, 58, '#000', 'opacity=".25"') + dot(0, 0, 58, '#5a3820') + dot(0, 0, 49, '#f3ead0') + range(12).map(i => `<g transform="rotate(${i * 30})">${box(-2, -45, 4, i % 3 ? 7 : 12, INK)}</g>`).join('') + line('M0 0L14 23', INK, 6) + line('M0 0L-4 -36', INK, 4) + moves(t => ({ turn: second(t) }), line('M0 10V-41', RED, 2.6)) + dot(0, 0, 5, RED);
}
export const calendar = () => box(-52, -50, 112, 118, '#000', 2, 'opacity=".25"') + box(-56, -54, 112, 118, '#f3ead0', 2) + box(-56, -54, 112, 30, RED, 2) + text(0, -32, 'FRIDAY', 25, '#fff', 'Window', 'middle') + text(2, 28, '31', 40, INK, 'Big', 'middle') + text(0, 54, 'Pay day!', 24, NAVY, 'Hand', 'middle') + line('M-40 -14q40 -18 78 4q8 40 -38 46q-52 0 -40 -50', NAVY, 3);

// Counts the days since anyone was locked out. It was going so well
export const lockoutBoard = moves => plaque(200, 168) + box(-92, -76, 184, 152, '#e9dcb6', 3) + box(-92, -76, 184, 30, GREEN, 3) + text(0, -53, 'WELL DONE TEAM', 23, '#fff', 'Window', 'middle')
  + box(-46, -36, 92, 58, INK, 4) + [['12', t => t < LOCK], ['0', t => t >= LOCK]].map(([days, when]) => moves(t => ({ see: when(t) ? 1 : 0, y: t >= LOCK && t < LOCK + 0.15 ? -5 : 0 }), text(2, 11, days, 38, '#ffb84a', 'Big', 'middle'))).join('') + line('M-46 -7H46', '#000', 2) + text(0, 44, 'days without', 23, INK, 'Window', 'middle') + text(0, 64, 'a lockout', 23, INK, 'Window', 'middle');

// In tray, plant and filing cabinet, for the wide picture
export const trays = () => oval(4, 128, 106, 12, SHADOW, 'opacity=".5"') + [['LEAVE', 4], ['PAY', 3], ['COMPLAINTS', 6]].map(([name, sheets], i) => {
  const y = i * 48;
  return range(sheets).map(k => box(-78 + (k * 7) % 9, y + 4 - k * 3.4, 146, 3, k % 2 ? '#e2d8ba' : '#f8f1da')).join('') + shape(`M-94 ${y - 6}l6 32H90l6 -32l-8 12H-86z`, '#77756a') + box(-90, y + 6, 180, 24, '#98958a', 3) + box(-52, y + 9, 104, 18, '#f3ead0', 2) + text(0, y + 24, name, 19, INK, 'Window', 'middle');
}).join('') + box(-92, 0, 5, 128, '#5c5a52', 2) + box(87, 0, 5, 128, '#5c5a52', 2);
export const plant = moves => oval(4, 98, 60, 12, SHADOW, 'opacity=".5"') + [-62, -38, -14, 12, 36, 60].map((lean, i) => moves(t => ({ y: 10, turn: lean + 2 * Math.sin(2 * Math.PI * 4 * t / LENGTH + i) + shake(t) * 0.6 }), shape(`M0 6Q-20 -50 0 ${-118 - (i % 3) * 22}Q20 -50 0 6z`, ['#4a6b35', '#5d8040', '#3f5e2e'][i % 3]) + line(`M0 0V${-96 - (i % 3) * 20}`, '#7d9c55', 2))).join('')
  + shape('M-46 4H46L36 98H-36z', '#b0603a') + shape('M18 4H46L36 98H10z', SHADOW, 'opacity=".22"') + box(-52, -6, 104, 20, '#c4734a', 3);
