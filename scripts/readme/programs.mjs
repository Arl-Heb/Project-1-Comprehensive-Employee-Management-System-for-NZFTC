// The seven windows under the picture. Each one shows a part of the staff system, on a loop.
import { GREEN, GREY, ICONS, INK, NAVY, PAPER, RED, at, bevel, box, clamp, dot, ease, frog, line, mix, range, shape, spring, stamp, text } from './computer.mjs';

export const LOOP = 6;
const middle = (x, y, words, size, colour, font = 'Window') => text(x, y, words, size, colour, font, 'middle');
const during = (moves, from, to, what) => moves(t => ({ see: t >= from && t < to ? 1 : 0 }), what);
const fall = (t, from) => 1 - spring((t - from) / 0.25);

// Every scene is 156 wide and 196 tall
const SCENES = {
  lock(moves) {
    const wrong = t => range(5).some(i => t > 0.5 + i * 0.4 && t < 0.68 + i * 0.4);
    const big = (shackle) => `<g transform="translate(-51 -8) scale(1.5)">${shackle}${box(4, 33, 60, 48, '#e0b04a', 4)}${box(4, 68, 60, 13, '#b9862c', 4)}</g>`;
    return at(78, 26, moves(t => ({ x: wrong(t) ? 5 * Math.sin(t * 60) : 0 }), big(moves(t => ({ y: t > 2.4 && t < 5.2 ? 0 : -10 }), shape('M14 40V20a20 20 0 0 1 40 0v20h-9V21a11 11 0 0 0 -22 0v19z', '#77736a'))) + during(moves, 0, 2.4, middle(0, 92, '?', 34, INK, 'Big'))
      + range(3).map(i => during(moves, 2.4 + i * 0.93, 2.4 + (i + 1) * 0.93, middle(2, 88, 30 - i * 10, 26, RED, 'Big'))).join('') + during(moves, 5.2, LOOP + 1, line('M-16 78l12 13l22 -26', GREEN, 9))))
      + range(5).map(i => at(26 + i * 26, 170, bevel(-10, -10, 20, 20, PAPER, true) + during(moves, 0.5 + i * 0.4, 5.2, line('M-5 -5l10 10m0 -10l-10 10', RED, 4)))).join('');
  },
  pay(moves) {
    const slip = box(0, 0, 116, 150, PAPER) + range(10).map(i => dot(6, 8 + i * 15, 2.4, GREY) + dot(110, 8 + i * 15, 2.4, GREY)).join('') + middle(58, 24, 'PAYSLIP', 24, INK) + line('M16 32H100', INK, 2)
      + [['Pay', '$1000', INK], ['Tax', '-$175', RED], ['Net', '$825', GREEN]].map(([name, money, colour], i) => text(16, 56 + i * 26, name, 21, colour) + text(100, 56 + i * 26, money, 21, colour, 'Window', 'end')).join('') + line('M16 90H100', GREY, 2);
    const jolt = t => (t < 3 ? 1.5 * Math.sin(t * 45) : 0);
    return `<svg width="156" height="146">${moves(t => ({ x: 20, y: 146 - 140 * Math.min(1, Math.floor(t / 3 * 10 + 0.5) / 10) - 190 * ease((t - 5.2) / 0.6) }), slip)}</svg>`
      + moves(t => ({ x: jolt(t) }), shape('M8 140H148L156 156V190H0V156z', '#e3d6b1') + shape('M0 156H156V190H0z', '#c4b38a') + box(16, 143, 124, 7, INK, 3) + dot(136, 172, 5, '#5fae3c') + box(14, 166, 70, 12, '#a3926a', 2));
  },
  leave(moves) {
    const form = words => box(12, 14, 132, 164, '#000', 0, 'opacity=".2"') + box(8, 10, 132, 164, PAPER) + middle(74, 36, 'TIME OFF', 24, INK) + line('M20 44H128', INK, 2) + text(20, 70, words, 22, NAVY, 'Window') + line('M20 82H120M20 94H98', GREY, 3);
    return [['Two weeks?', 'APPROVED', GREEN, 0], ['Two years?', 'REJECTED', RED, 3]].map(([words, answer, colour, from]) => during(moves, from, from + 3, form(words)
      + moves(t => ({ x: 74, y: 134, turn: -10, wide: 0.86 + 1.2 * Math.max(0, fall(t, from + 1)), tall: 0.86 + 1.2 * Math.max(0, fall(t, from + 1)), see: t > from + 1 ? 1 : 0 }), stamp(answer, colour, 148)))).join('');
  },
  training(moves) {
    const done = t => clamp((t - 0.4) / 2.8);
    const flame = shape('M0 0C-34 0 -40 -30 -22 -52C-20 -40 -14 -38 -12 -40C-16 -66 4 -78 6 -92C22 -74 40 -52 34 -26C30 -6 16 0 0 0z', '#e4743a') + shape('M0 0C-18 0 -20 -18 -8 -32C-4 -24 2 -26 4 -44C16 -32 22 -18 16 -8C12 -2 8 0 0 0z', '#ffd36b');
    return middle(78, 26, 'Fire safety', 25, INK) + moves(t => { const u = 1 - done(t); return { x: 78, y: 134, wide: (0.94 + 0.06 * Math.sin(t * 13)) * u + 0.001, tall: (0.94 + 0.09 * Math.sin(t * 9)) * u + 0.001, see: u > 0 ? 1 : 0 }; }, flame)
      + moves(t => { const u = Math.max(0.01, spring((t - 3.4) / 0.35)); return { x: 78, y: 90, wide: u, tall: u, see: t > 3.4 ? 1 : 0 }; }, shape('M-24 20h48l10 38l-20 -8l-14 -12l-14 12l-20 8z', RED) + dot(0, 0, 36, '#e0b04a') + dot(0, 0, 27, '#f3cf74') + line('M-13 1l9 11l17 -22', '#6a4c36', 6))
      + bevel(8, 154, 140, 28, PAPER, true) + range(8).map(i => during(moves, 0.4 + (i + 1) * 0.35, LOOP + 1, box(13 + i * 16.4, 159, 14, 18, '#7a4a86'))).join('');
  },
  staff(moves) {
    return box(12, 12, 140, 178, '#000', 0, 'opacity=".2"') + box(8, 8, 140, 178, PAPER) + box(8, 8, 140, 26, NAVY) + middle(78, 28, 'NZFTC STAFF', 23, '#fff') + bevel(42, 42, 72, 68, '#e9d9a8', true) + at(48, 48, moves(t => ({ y: -5 * Math.abs(Math.sin(Math.PI * t)) * (t % 2 < 1 ? 1 : 0) }), frog(5)))
      + middle(78, 131, 'Frog', 24, INK) + bevel(20, 142, 116, 30, '#fff', true) + bevel(110, 146, 22, 22) + shape('M115 154h12l-6 7z', INK) + ['IT', 'HR', 'Finance'].map((name, i) => during(moves, i * 2, i * 2 + 2, text(29, 164, name, 23, INK))).join('');
  },
  holidays(moves) {
    const star = (x, y, r) => shape(`M${x} ${y - r}L${x + r * 0.28} ${y - r * 0.28}L${x + r} ${y}L${x + r * 0.28} ${y + r * 0.28}L${x} ${y + r}L${x - r * 0.28} ${y + r * 0.28}L${x - r} ${y}L${x - r * 0.28} ${y - r * 0.28}z`, '#fff4d8');
    const poppy = range(4).map(i => `<g transform="rotate(${i * 90 + 45})">${shape('M0 0C-34 -8 -30 -42 0 -40C30 -42 34 -8 0 0z', i % 2 ? RED : '#d9503c')}</g>`).join('') + dot(0, 0, 9, INK);
    const pages = [['ANZAC Day', '#dfe6d0', at(66, 60, poppy)], ['Matariki', '#1d3354', [[40, 34, 10], [66, 24, 8], [92, 40, 13], [56, 58, 9], [82, 68, 9], [34, 74, 8], [104, 82, 10], [66, 90, 12], [22, 52, 6]].map(([x, y, r]) => star(x, y, r)).join('')],
      ['Christmas Day', '#cfe3e6', shape('M66 14L96 56H82L108 92H24L50 56H36z', GREEN) + box(59, 92, 14, 14, '#6a4c36') + [[66, 40], [54, 62], [78, 66], [44, 82], [68, 84], [90, 84]].map(([x, y], i) => dot(x, y, 5, i % 2 ? '#ffd36b' : RED)).join('') + star(66, 14, 11)]];
    return box(16, 24, 132, 162, '#000', 0, 'opacity=".2"') + pages.map(([name, colour, art], i) => [i, i - 3].map(k => moves(t => { const u = ease((t - k * 2 - 1.75) / 0.25); return { x: 12, y: 32, tall: Math.max(0.01, 1 - u), see: t >= k * 2 - (k ? 0.25 : 0) && t < k * 2 + 2 ? 1 : 0 }; }, box(0, 0, 132, 150, PAPER) + box(0, 0, 132, 112, colour) + art + middle(66, 138, name, 24, INK))).reverse().join('')).reverse().join('')
      + box(12, 14, 132, 22, RED) + box(36, 6, 8, 18, INK, 3) + box(112, 6, 8, 18, INK, 3);
  },
  forms(moves) {
    const bubble = (y, w, words, colour, left) => at(left ? 6 : 150 - w, y, box(0, 0, w, 30, colour, 6) + shape(left ? 'M12 28l-2 14l16 -14z' : `M${w - 12} 28l2 14l-16 -14z`, colour) + middle(w / 2, 22, words, 21, colour === PAPER ? INK : '#fff'));
    const states = [['Open', RED, 0], ['In progress', '#a8741c', 2], ['Closed', GREEN, 4]];
    return moves(t => { const u = Math.max(0.01, spring((t - 0.3) / 0.25)); return { y: 10 * (1 - u), see: t > 0.3 ? 1 : 0 }; }, bubble(8, 138, 'The fridge smells.', PAPER, true)) + moves(t => ({ see: t > 2.3 ? 1 : 0 }), bubble(56, 116, 'Looking into it.', NAVY, false)) + moves(t => ({ see: t > 4.2 ? 1 : 0 }), bubble(104, 122, 'It was the fish.', NAVY, false))
      + states.map(([name, colour, from]) => during(moves, from, from + 2, box(8, 158, 140, 30, colour, 3) + middle(78, 180, name, 24, '#fff'))).join('');
  },
};

export const PROGRAMS = [
  { file: 'lock', name: 'Sign in', hint: 'Five tries, then you wait', colour: RED, list: ['Five tries', 'Then wait 30 seconds', 'Caps Lock warning', 'Scrambled passwords'],
    more: 'Passwords are hashed with BCrypt, so nobody can read them in the database. The lockout is in [`LoginThrottle.cs`](NZFTC_EmployeeSystem/NZFTC_EmployeeSystem/LoginThrottle.cs).' },
  { file: 'pay', name: 'Payroll', hint: 'A payslip every week', colour: '#5f7a3a', list: ['One for every week', 'Works out the tax', 'Click for details', 'Makes a spreadsheet'],
    more: 'Admins make payslips and can see everyone\'s. Everyone else only sees their own, under My Pay.' },
  { file: 'leave', name: 'Leave', hint: 'Ask for time off', colour: '#b9602f', list: ['Annual, sick, unpaid', 'Admin says yes or no', 'Takes off the days', 'See your requests'],
    more: 'New staff start with 20 days of annual leave and 10 sick days.' },
  { file: 'training', name: 'Training', hint: 'Fire safety, first aid and more', colour: '#7a4a86', list: ['Eight kinds to pick', 'Mark it as started', 'Trainer signs it off', 'Save your records'],
    more: 'Admins and workplace trainers give people training and sign it off. Staff see theirs under My Training.' },
  { file: 'staff', name: 'Staff', hint: 'Everyone who works here', colour: NAVY, list: ['Add and edit people', 'Sort by department', 'Photo or animal pic', 'Makes a spreadsheet'],
    more: 'The animals are a bee, a frog, a hamster and a panda. A department can\'t be deleted while people are still in it.' },
  { file: 'holidays', name: 'Holidays', hint: 'Matariki, ANZAC Day and more', colour: '#2f6f86', list: ['NZ public holidays', 'Local anniversaries', 'Add your own', 'Repeat every year'],
    more: 'Staff can go straight from a holiday to the leave form.' },
  { file: 'forms', name: 'Complaints', hint: 'Say what went wrong', colour: '#8a4a3a', list: ['Ten kinds to pick', 'Say when it happened', 'Admin writes back', 'Watch it get sorted'],
    more: 'The app calls these grievances. They go from open, to in progress, to closed.' },
].map(program => ({ ...program, icon: ICONS[program.file], scene: SCENES[program.file] }));

export const cursor = shape('M0 0V25L6 20L10 30L15 28L11 18H19z', '#fff', `stroke="${INK}" stroke-width="2" stroke-linejoin="round"`);
export const tickTime = i => 0.9 + i * 0.65;
// The mouse goes down the list and ticks each thing
export function cursorAt(t, spots) {
  const stops = [{ time: 0, x: 200, y: 262 }, ...spots.map((spot, i) => ({ ...spot, time: tickTime(i) })), { time: tickTime(3) + 0.5, x: 330, y: 250 }, { time: LOOP - 0.7, x: 330, y: 250 }, { time: LOOP, x: 200, y: 262 }];
  const i = Math.max(1, stops.findIndex(stop => stop.time > t));
  const [a, b] = [stops[i - 1], stops[i]];
  const u = ease((t - a.time - 0.12) / (b.time - a.time - 0.12));
  return { x: mix(a.x, b.x, u), y: mix(a.y, b.y, u) };
}
