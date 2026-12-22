// Draws the old computer at the top of the README, and writes the windows under it.
// Run with: node scripts/readme.mjs
// GitHub doesn't run scripts in a README, so everything that moves is CSS animation inside a picture.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { DESKTOP, INK, LENGTH, PAPER, STILL, at, bevel, box, calendar, clock, defs, evening, glass, line, lockoutBoard, mix, n, plant, range, room, shape, sign, taskbar, text, trays, wallpaper, windowBox, workstation } from './readme/computer.mjs';
import { LOOP, PROGRAMS, cursor, cursorAt, tickTime } from './readme/programs.mjs';

mkdirSync('readme', { recursive: true });

const FONTS = { Window: 'jersey', Terminal: 'vt323', Big: 'press-start', Hand: 'patrick-hand' };
const fontsFor = art => Object.entries(FONTS).filter(([name]) => art.includes(`font-family="${name}"`))
  .map(([name, file]) => `@font-face{font-family:'${name}';src:url(data:font/woff2;base64,${readFileSync(`scripts/readme/${file}.woff2`).toString('base64')}) format('woff2')}`).join('\n');

// ─── Animation ────────────────────────────────────────────────────────────────
// Turns "where is it at time t" into CSS keyframes, leaving out the ones a straight line would cover
const STEP = 0.04;
const KEYS = ['x', 'y', 'turn', 'wide', 'tall', 'see'];
const REST = [0, 0, 0, 1, 1, 1];
const CLOSE = [0.35, 0.35, 0.35, 0.006, 0.006, 0.03];
const css = ([x, y, turn, wide, tall, see]) => `transform:translate(${n(x)}px,${n(y)}px) rotate(${n(turn)}deg) scale(${+wide.toFixed(3)},${+tall.toFixed(3)});opacity:${n(see)}`;

function animator(length, still) {
  const rules = [];
  const moves = (where, what) => {
    const pose = t => { const p = where(t); return KEYS.map((key, i) => +(p[key] ?? REST[i])); };
    const count = Math.round(length / STEP);
    const list = range(count + 1).map(i => pose(Math.min(i * STEP, length - 0.0001)));
    // Nobody sees where a hidden piece is, so it waits where it's needed next
    for (let i = count - 1; i >= 0; i--) if (list[i][5] === 0) list[i] = [...list[i + 1].slice(0, 5), 0];
    const kept = [0];
    while (kept.at(-1) < count) {
      const from = kept.at(-1);
      let to = from + 1;
      const straight = end => range(end - from - 1).every(k => list[from + 1 + k].every((v, i) => Math.abs(v - mix(list[from][i], list[end][i], (k + 1) / (end - from))) <= CLOSE[i]));
      while (to < count && straight(to + 1)) to += 1;
      kept.push(to);
    }
    if (kept.length === 2 && css(list[0]) === css(list[count])) return list[0][5] === 0 ? '' : `<g style="${css(list[0])}">${what}</g>`;
    const name = `m${rules.length}`;
    rules.push(`.${name}{${css(pose(still))};animation:${name} ${length}s linear infinite}@keyframes ${name}{${kept.map(i => `${n(i / count * 100)}%{${css(list[i])}}`).join('')}}`);
    return `<g class="${name}">${what}</g>`;
  };
  return { moves, styles: () => rules.join('\n') };
}
const picture = ({ w, h, title, art, styles = '', corner = 6 }) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" role="img">
<title>${title}</title>
<style>${fontsFor(art)}
${styles}
@media (prefers-reduced-motion:reduce){*{animation:none!important}}</style>
<defs>${defs}<clipPath id="edge"><rect width="${w}" height="${h}" rx="${corner}"/></clipPath></defs>
<g clip-path="url(#edge)">${art}</g>
</svg>
`;

// ─── The old computer ─────────────────────────────────────────────────────────
const STORY = 'An old beige computer on an office desk starts up. Someone tries five passwords from sticky notes, gets locked out for 30 seconds, finds the right password under the keyboard and signs in.';
function office({ w, h, desk, spot: [x, y, size], wall }) {
  const { moves, styles } = animator(LENGTH, STILL);
  const art = room(w, h, desk) + wall(moves) + at(x, y, workstation(moves), ` scale(${size})`) + evening(w, h);
  return picture({ w, h, art, styles: styles(), title: `NZFTC staff system. ${STORY}` });
}
writeFileSync('readme/computer.svg', office({
  w: 1000, h: 740, desk: 470, spot: [212, -112, 0.92],
  wall: moves => at(110, 68, sign(), ' scale(.86)') + at(110, 220, lockoutBoard(moves), ' scale(.92)') + at(902, 82, clock(moves)) + at(900, 226, calendar()) + at(108, 502, trays(), ' scale(.98)') + at(896, 500, plant(moves), ' scale(1.05)'),
}));
writeFileSync('readme/m-computer.svg', office({
  w: 640, h: 950, desk: 632, spot: [0, 0, 1],
  wall: moves => at(320, 66, sign()) + at(92, 78, clock(moves)) + at(548, 72, calendar()),
}));

// ─── One window at a time ─────────────────────────────────────────────────────
function closeUp({ name, colour, list, scene }) {
  const [w, h] = [560, 420];
  const { moves, styles } = animator(LOOP, LOOP - 1);
  const rows = list.map((words, i) => ({ words, y: 82 + i * 41 }));
  const notes = windowBox(180, 24, 200, 222, 'What it does', colour) + rows.map(({ words, y }, i) => bevel(190, y - 15, 20, 20, PAPER, true) + moves(t => ({ see: t >= tickTime(i) && t < LOOP - 0.1 ? 1 : 0 }), line(`M194 ${y - 6}l4 5l8 -10`, INK, 3.4)) + text(217, y + 1, words, 19.5, INK)).join('');
  const inside = wallpaper(386, 290) + taskbar(386, 290) + windowBox(8, 12, 166, 236, name, colour) + `<svg x="13" y="42" width="156" height="200">${scene(moves)}</svg>` + notes + moves(t => cursorAt(t, rows.map(({ y }) => ({ x: 201, y: y - 4 }))), cursor);
  const art = box(0, 0, w, h, 'url(#plastic)', 6) + box(0, 0, w, 6, '#fbf3da') + box(12, 10, w - 24, h - 22, '#a89870', 14) + box(18, 14, w - 36, h - 30, '#3a3226', 12) + at(29, 21, glass(inside), ' scale(1.3)');
  return picture({ w, h, art, styles: styles(), title: `${name}: ${list.join('. ')}.` });
}

// Buttons that look like an old drop-down
function button({ name, hint, icon }) {
  const art = box(4, 5, 376, 79, '#000', 0, 'opacity=".35"') + bevel(0, 0, 376, 80) + bevel(9, 9, 62, 62, DESKTOP, true) + at(16, 16, icon, ' scale(1.2)') + text(84, 37, name, 32, INK) + text(84, 62, hint, 21, '#55524a') + bevel(328, 20, 36, 40) + shape('M337 36h18l-9 10z', INK);
  return picture({ w: 380, h: 84, art, title: `${name}: ${hint}`, corner: 0 });
}
for (const program of PROGRAMS) {
  writeFileSync(`readme/${program.file}.svg`, closeUp(program));
  writeFileSync(`readme/${program.file}-button.svg`, button(program));
}

// ─── The windows in the README ────────────────────────────────────────────────
const windows = PROGRAMS.map(({ file, name, hint, list, more }) => `<details>
<summary><picture><img src="./readme/${file}-button.svg" height="66" align="middle" alt="${name}: ${hint}"></picture></summary>
<br>

<picture><img src="./readme/${file}.svg" width="560" alt="${name}. ${list.join('. ')}."></picture>

${more}

</details>
`).join('\n');
const readme = readFileSync('README.md', 'utf8');
const [START, END] = ['<!-- windows: written by scripts/readme.mjs -->', '<!-- end of windows -->'];
if (!readme.includes(START) || !readme.includes(END)) throw new Error('README.md is missing the windows markers');
writeFileSync('README.md', `${readme.split(START)[0]}${START}\n${windows}${END}${readme.split(END)[1]}`);
