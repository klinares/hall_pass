// Phase 11D: the notebook's spell-check writing box (subjects_config.json WRITING_HTML_BOX; advisor answer 32, option 2), in Chrome or Firefox.
//   node Tests/Web/world_writing_box.mjs [--browser chromium|firefox] [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--config]
// Opens the notebook with ?wt_test&wt_goto=notebook&wt_htmlbox=1 (--config: without wt_htmlbox, so the switch in the build's
// subjects_config.json decides, and the box must then be on) on the real old save, and checks, as she would use it:
//  1. typing reaches the browser's box (a <textarea spellcheck=true lang=en-US> over the game's box), the game counts the words, the 3 s
//     autosave saves exactly her text (capitals and line breaks kept), and Escape inside the box does not leave the writing view;
//  2. the walking keys (w a s d, the arrows, held) never move her while she types;
//  3. paste (Ctrl+V after Ctrl+A, Ctrl+C in the box) and the on-screen keyboard (a touch tap on the box, then text committed as a touch
//     keyboard or an IME does: input events with no key events) reach the box and the game;
//  4. Tab leaves the box for the game's buttons and Shift+Tab comes back;
//  5. the box follows the game's box when the window is resized (within 3 px of its centre, scaled with it);
//  6. leaving the writing view hides the box and gives the keys back to the game; closing the notebook returns focus to the game canvas,
//     the walking keys walk her again, and no key is left held down;
//  7. no console errors.
// Shots: 11D_spellcheck_<browser>.png (the box with a misspelling underlined, if the browser draws it headless).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { chromium, firefox } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const browserName = opt('--browser', 'chromium');
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'writing-box-shots')));
const useConfig = argv.includes('--config');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = browserName === 'firefox'
  ? await firefox.launch({ headless: true })
  : await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
const ctx = await browser.newContext({ viewport: { width: 1366, height: 768 }, hasTouch: true });
if (browserName === 'chromium') await ctx.grantPermissions(['clipboard-read', 'clipboard-write']).catch(() => {});
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('note_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('note_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const click = async p => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(80); await page.mouse.up(); await sleep(250); };
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const box = () => page.evaluate(() => {
  const t = document.getElementById('wt-writing-box');
  if (!t) return null;
  const r = t.getBoundingClientRect();
  return { value: t.value, shown: t.style.display !== 'none', focused: document.activeElement === t, spell: t.spellcheck === true && t.getAttribute('spellcheck') === 'true', lang: t.lang,
    x: r.left + r.width / 2, y: r.top + r.height / 2, w: r.width, h: r.height };
});
const active = () => page.evaluate(() => { const a = document.activeElement; return a ? (a.id || a.tagName.toLowerCase()) : 'none'; });
const words = t => t.split(/\s+/).filter(w => /[A-Za-z0-9]/.test(w)).length;
const mod = browserName === 'webkit' ? 'Meta' : 'Control';

async function where(name) {
  await sleep(250);
  const m0 = lines.length;
  await send('NotebookDesk', 'TestNotebook', 'where');
  const i = await wait(/^WT_NOTE_BUTTONS/, 3000, m0);
  if (i < 0) return null;
  const m = new RegExp(`(?:^WT_NOTE_BUTTONS |\\|)${name}:(-?\\d+):(-?\\d+)`).exec(lines[i]);
  return m ? { x: +m[1], y: +m[2] } : null;
}
async function press(name, then, ms = 5000) {
  const p = await where(name);
  if (!check(!!p, `"${name}" is on screen`)) return -1;
  const m0 = lines.length;
  await click(p);
  return then ? wait(then, ms, m0) : m0;
}
async function state() {
  const m0 = lines.length;
  await send('NotebookDesk', 'TestNotebook', 'state');
  const i = await wait(/^WT_NOTE_STATE/, 3000, m0);
  const s = {};
  if (i >= 0) for (const m of lines[i].matchAll(/ (\w+)=(\S*)/g)) s[m[1]] = m[2];
  return s;
}
async function pos() {
  const m0 = lines.length;
  await send('WorldGame', 'TestHub', 'where');
  const i = await wait(/^WT_HUB_WHERE/, 3000, m0);
  const m = i >= 0 ? / pos=(-?[\d.]+):(-?[\d.]+)/.exec(lines[i]) : null;
  return m ? { x: +m[1], z: +m[2], mode: (/mode=(\w+)/.exec(lines[i]) || [])[1] } : null;
}
const moved = (a, b) => a && b ? Math.hypot(a.x - b.x, a.z - b.z) : -1;

console.log(`browser ${browserName}${useConfig ? ' (switch from subjects_config.json)' : ' (wt_htmlbox=1)'}`);
await page.goto(world.url + '?wt_test=1&wt_goto=notebook' + (useConfig ? '' : '&wt_htmlbox=1'), { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 180000)) >= 0, 'the game is ready');
check((await wait(/^WT_NOTE_VIEW view=pick/, 40000)) >= 0, 'the notebook opens on the prompt list');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1500);
const before = await pos();
check(before && before.mode === 'Dialog', `the world waits while the notebook is open (${before && before.mode})`);

// ---------------------------------------------------------------- 1. typing
console.log('1. typing reaches the box');
await press('Tab_short', /^WT_NOTE_VIEW view=pick/);
await press('Prompt_wr\\.short\\.003', /^WT_NOTE_VIEW view=(plan|write)/);
if (/view=plan/.test(last(/^WT_NOTE_VIEW/))) await press('Start', /^WT_NOTE_VIEW view=write/);
check((await wait(/^WT_NOTE_HTMLBOX on /, 5000)) >= 0, `the browser's box is laid over the writing box (${last(/^WT_NOTE_HTMLBOX/)})`);
await sleep(600);
let b = await box();
check(b && b.shown && b.spell && /^en/i.test(b.lang), `it is a shown <textarea> with spellcheck on, lang ${b && b.lang}`);
check(b && b.focused, `it has the focus when the writing view opens (active: ${await active()})`);
const LINE1 = 'Teh dog sat by the door and waggd his tail.';
const LINE2 = 'We sang about a dragon who was scared of the dark';
await page.keyboard.type(LINE1, { delay: 15 });
await page.keyboard.press('Enter');
await page.keyboard.type(LINE2, { delay: 15 });

// ---------------------------------------------------------------- 2. walking keys
console.log('2. walking keys while typing');
for (const k of ['w', 'a', 's', 'd']) { await page.keyboard.down(k); await sleep(300); await page.keyboard.up(k); }
for (const k of ['ArrowUp', 'ArrowLeft', 'ArrowDown', 'ArrowRight']) { await page.keyboard.down(k); await sleep(300); await page.keyboard.up(k); }
await page.keyboard.press('End');
for (let i = 0; i < 4; i++) await page.keyboard.press('Backspace');
await page.keyboard.type('.', { delay: 15 });
const typedAt = lines.length;   // the autosave after the last key (one may already have fired while she was typing)
const typed = LINE1 + '\n' + LINE2 + '.';
await sleep(500);
b = await box();
check(b && b.value === typed, `the box holds exactly what she typed: ${JSON.stringify(b && b.value)}`);
let st = await state();
check(+st.words === words(typed), `the game counts it: ${st.words} words (typed ${words(typed)})`);
const after = await pos();
check(moved(before, after) >= 0 && moved(before, after) < 0.01 && after.mode === 'Dialog', `w, a, s, d and the arrows typed in the box do not move her (moved ${moved(before, after).toFixed(3)} m, ${after && after.mode})`);
let m0 = lines.length;
await page.keyboard.press('Escape');
await sleep(500);
check(!lines.slice(m0).some(l => /^WT_NOTE_VIEW/.test(l)) && (await state()).view === 'write', 'Escape in the box does not leave the writing view');
check((await wait(new RegExp(`^WT_NOTE_AUTOSAVE why=auto .*words=${words(typed)} `), 8000, typedAt)) >= 0, `autosave within a few seconds (${last(/^WT_NOTE_AUTOSAVE/)})`);
let sv = await saved();
let piece = sv && sv.notebook && sv.notebook.p ? sv.notebook.p[sv.notebook.p.length - 1] : null;
check(piece && piece.text === typed, `the save holds exactly her text: ${JSON.stringify(piece && piece.text)}`);
await page.mouse.move(10, 760);
await sleep(1200);
await page.screenshot({ path: path.join(shots, `11D_spellcheck_${browserName}.png`) });

// ---------------------------------------------------------------- 3. paste and the on-screen keyboard
console.log('3. paste and the on-screen keyboard');
await page.keyboard.press(`${mod}+A`);
await page.keyboard.press(`${mod}+C`);
await page.keyboard.press(`${mod}+End`);
await page.keyboard.press('Enter');
await page.keyboard.press(`${mod}+V`);
await sleep(600);
b = await box();
const pasted = typed + '\n' + typed;
check(b && b.value === pasted, `Ctrl+V pastes into the box (${b && b.value.length} chars, expected ${pasted.length})`);
st = await state();
check(+st.words === words(pasted), `the game takes the pasted text: ${st.words} words`);
// leave the box (Tab), then tap it as a touch screen would and commit text as an on-screen keyboard does
await page.keyboard.press('Tab');
await sleep(400);
b = await box();
check(b && !b.focused, `Tab leaves the box for the game's buttons (active: ${await active()})`);
check(/focus=game/.test(last(/^WT_NOTE_HTMLBOX focus=/) || ''), 'the game takes the keys back');
// held as a person does (Shift down first): the notebook reads Shift as held when it sees the Tab, and a 1 ms Shift+Tab can be gone within one frame
await page.keyboard.down('Shift'); await sleep(120); await page.keyboard.press('Tab'); await sleep(120); await page.keyboard.up('Shift');
await sleep(400);
b = await box();
check(b && b.focused, `Shift+Tab comes back to the box (active: ${await active()}; ${lines.filter(l => /^WT_NOTE_HTMLBOX focus=/.test(l)).slice(-3).join(', ')})`);
await page.keyboard.press('Tab');
await sleep(300);
b = await box();
await page.touchscreen.tap(b.x + b.w * 0.3, b.y + b.h * 0.4);
await sleep(400);
b = await box();
check(b && b.focused, `a touch tap focuses the box, which brings up the on-screen keyboard (active: ${await active()})`);
await page.keyboard.press(`${mod}+End`);
await page.keyboard.insertText(' Riff barked twice!');
await sleep(500);
b = await box();
const withKb = pasted + ' Riff barked twice!';
check(b && b.value === withKb, `text from the on-screen keyboard (input events, no keys) reaches the box: ${JSON.stringify(b && b.value.slice(-24))}`);
st = await state();
check(+st.words === words(withKb), `and the game: ${st.words} words`);

// ---------------------------------------------------------------- 5. resize
console.log('5. the box follows the panel');
for (const [w, h] of [[1024, 640], [1600, 900], [1366, 768]]) {
  await page.setViewportSize({ width: w, height: h });
  await sleep(1500);
  const t = await where('Text');
  b = await box();
  const dpr = await page.evaluate(() => { const c = document.getElementById('unity-canvas'); const r = c.getBoundingClientRect(); return { sx: r.width / c.width, l: r.left, t: r.top }; });
  const cx = t ? dpr.l + t.x * dpr.sx : NaN, cy = t ? dpr.t + t.y * dpr.sx : NaN;
  check(b && t && Math.abs(b.x - cx) <= 3 && Math.abs(b.y - cy) <= 3, `at ${w}x${h} the box sits on the game's box (box centre ${b && b.x.toFixed(1)},${b && b.y.toFixed(1)}; game ${cx.toFixed(1)},${cy.toFixed(1)}; ${b && b.w.toFixed(0)}x${b && b.h.toFixed(0)})`);
}

// ---------------------------------------------------------------- 6. focus back to the game
console.log('6. leaving and closing give the keys back');
m0 = lines.length;
await press('CheckWork', /^WT_NOTE_VIEW view=check/);
await sleep(400);
b = await box();
check(b && !b.shown && /^WT_NOTE_HTMLBOX off/.test(lines.slice(m0).find(l => /^WT_NOTE_HTMLBOX off/.test(l)) || ''), 'leaving the writing view hides the box');
check((await active()) === 'unity-canvas', `the game canvas has the focus again (${await active()})`);
m0 = lines.length;
await page.keyboard.press('Escape');
check((await wait(/^WT_NOTE_VIEW view=write/, 3000, m0)) >= 0, 'Escape now reaches the game (the self-check goes back to writing)');
await sleep(600);
b = await box();
check(b && b.shown && b.value === withKb, 'the box comes back with her text');
m0 = lines.length;
await press('Close', /^WT_NOTE_CLOSE/);
await sleep(800);
b = await box();
check(b && !b.shown, 'closing the notebook hides the box');
check((await active()) === 'unity-canvas', `focus is back on the game (${await active()})`);
const free = await pos();
check(free && free.mode === 'Free', `the world is back (${free && free.mode})`);
await page.keyboard.down('ArrowRight'); await sleep(900); await page.keyboard.up('ArrowRight');
await page.keyboard.down('d'); await sleep(600); await page.keyboard.up('d');
await sleep(500);
const walked = await pos();
check(moved(free, walked) > 0.3, `the walking keys walk her again (${moved(free, walked).toFixed(2)} m)`);
await sleep(700);
const still = await pos();
check(moved(walked, still) < 0.05, `no key is left held down (${moved(walked, still).toFixed(3)} m after letting go)`);
sv = await saved();
piece = sv && sv.notebook && sv.notebook.p ? sv.notebook.p[sv.notebook.p.length - 1] : null;
check(piece && piece.text === withKb, 'the save holds her whole text after closing');

const bad = errs.filter(e => !/favicon|404/.test(e));
check(bad.length === 0, `no console errors (${bad.slice(0, 3).join(' | ')})`);
await browser.close();
world.close && world.close();
console.log(fails.length ? `\nFAILED (${browserName}): ${fails.length}\n- ` + fails.join('\n- ') : `\nall writing box checks passed (${browserName})`);
process.exit(fails.length ? 1 : 0);
