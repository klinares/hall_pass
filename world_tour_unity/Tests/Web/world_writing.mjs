// Phase 11C: the songwriter's notebook, in the real browser.
//   node Tests/Web/world_writing.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>]
// Needs a build made after 11C (--dir points at another build folder, default <repo>/world). The page opens with ?wt_test&wt_goto=notebook
// (the test entry until the home desk and the hub studio are in), on the real old save (no notebook key: an empty notebook).
// By mouse and keyboard, as she would: pick a short prompt (kind tab, then the row), type planning notes, start writing and TYPE a piece
// (with w, a, s and d in it: she must not walk), autosave fires, a reload keeps the text, the self-check boxes are clicked, finish pays the
// prompt's coins once (save coins go up by exactly that); a second piece on the same prompt the same day pays nothing; a pasted repeat
// of her first piece on another prompt pays nothing; the notebook pages page back and forth; a parent star with a typed note is saved;
// "print or save as a page" opens a page holding her text; close gives the world back.
// Shots (--shots, default Temp/writing-shots): 11C_notebook_pick.png, 11C_writing.png, 11C_selfcheck.png, 11C_notebook_pages.png, 11C_print.png.
// Log lines it reads: WT_NOTE_DESK, WT_NOTE_OPEN, WT_NOTE_VIEW, WT_NOTE_BUTTONS, WT_NOTE_STATE, WT_NOTE_AUTOSAVE, WT_NOTE_FINISH, WT_NOTE_STAR,
// WT_NOTE_PRINT, WT_NOTE_PRINT_OPENED, WT_NOTE_CLOSE, WT_HUB_WHERE (hook WorldGame.TestHub "where", any place).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'writing-shots')));
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1366, H = 768;

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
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
const coinsNow = async () => { const s = await saved(); return s && s.fans ? (s.fans.coins || 0) : 0; };
const shot = name => page.screenshot({ path: path.join(shots, name) });

/** The named control's centre in page pixels, from a fresh WT_NOTE_BUTTONS. */
async function where(name) {
  await sleep(250);
  const m0 = lines.length;
  await send('NotebookDesk', 'TestNotebook', 'where');
  const i = await wait(/^WT_NOTE_BUTTONS/, 3000, m0);
  if (i < 0) return null;
  const re = new RegExp(`(?:^WT_NOTE_BUTTONS |\\|)${name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}:(-?\\d+):(-?\\d+)`);
  const m = re.exec(lines[i]);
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
const notebook = s => s && s.notebook ? s.notebook : null;

const PIECE1 = 'Dear Sam,\nToday I sang at the corner coffee shop. A small dog sat by the door and wagged at every song. ' +
  'I was nervous, but the crowd clapped and smiled. Then we shared warm cocoa and walked home under the stars. ' +
  'I hope you can come to the next show!';
const PIECE2 = 'Hi Jo! The rooftop was windy and bright tonight. City lights blinked like tiny drums below us. ' +
  'Riff wore his red bandana and danced near the speakers. We played four new songs, and everyone sang the last chorus. ' +
  'Wish you were here with us.';
const words = t => t.split(/\s+/).filter(w => /[A-Za-z0-9]/.test(w)).length;

/** Into the write view of a prompt: kind tab, the row, a note, start. */
async function openPrompt(kind, id, note) {
  check((await press('Tab_' + kind, /^WT_NOTE_VIEW view=pick/)) >= 0, `the "${kind}" tab lists the ${kind} prompts`);
  check((await press('Prompt_' + id, /^WT_NOTE_VIEW view=(plan|write)/)) >= 0, `a click on ${id} opens it`);
  if (/view=plan/.test(last(/^WT_NOTE_VIEW/))) {
    if (note) {
      const f = await where('Note1');
      if (f) { await click(f); await page.keyboard.type(note, { delay: 25 }); }
    }
    check((await press('Start', /^WT_NOTE_VIEW view=write/)) >= 0, '"start writing" opens the writing box');
  }
  await sleep(500);
}
async function tickAndFinish() {
  check((await press('CheckWork', /^WT_NOTE_VIEW view=check/)) >= 0, '"check my work" opens the self-check');
  for (let i = 1; i <= 5; i++) { const p = await where('Tick' + i); if (p) await click(p); }
  await sleep(300);
  const m0 = lines.length;
  await press('Finish');
  const i = await wait(/^WT_NOTE_FINISH/, 5000, m0);
  return i >= 0 ? lines[i] : '';
}

// ---------------------------------------------------------------- open, pick, plan
await page.goto(world.url + '?wt_test=1&wt_goto=notebook', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
check((await wait(/^WT_NOTE_DESK goto=notebook/, 20000)) >= 0, 'the notebook desk is up with the test entry');
check((await wait(/^WT_NOTE_PROMPTS count=(3\d|[4-9]\d) skipped=0 refused=false/, 30000)) >= 0, `writing.json loads from StreamingAssets (${last(/^WT_NOTE_PROMPTS/)})`);
check((await wait(/^WT_NOTE_OPEN .*pages=0/, 10000)) >= 0, 'the notebook opens, empty, on the old save');
check((await wait(/^WT_NOTE_VIEW view=pick/, 5000)) >= 0, 'it opens on the prompt list');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1500);
await shot('11C_notebook_pick.png');
const startCoins = +(await state()).coins;   // in memory: the old save's one-time coin grant may not be written yet
const before = await pos();
check(before && before.mode === 'Dialog', `the world waits while the notebook is open (${before && before.mode})`);

console.log('a short piece, typed');
await openPrompt('short', 'wr.short.001', 'my friend Sam');
await sleep(300);
await page.keyboard.type(PIECE1.split('\n')[0], { delay: 18 });
await page.keyboard.press('Enter');
await page.keyboard.type(PIECE1.split('\n')[1], { delay: 18 });
for (const k of ['w', 'a', 's', 'd']) { await page.keyboard.down(k); await sleep(250); await page.keyboard.up(k); }
await page.keyboard.press('Backspace'); await page.keyboard.press('Backspace'); await page.keyboard.press('Backspace'); await page.keyboard.press('Backspace');
await sleep(400);
let st = await state();
check(+st.words === words(PIECE1), `typing shows in the box: ${st.words} words (typed ${words(PIECE1)})`);
const afterTyping = await pos();
check(afterTyping && before && Math.hypot(afterTyping.x - before.x, afterTyping.z - before.z) < 0.01, 'w, a, s and d typed in the box do not walk her');
await shot('11C_writing.png');
check((await wait(/^WT_NOTE_AUTOSAVE why=auto .*words=4\d/, 8000)) >= 0, `autosave within a few seconds (${last(/^WT_NOTE_AUTOSAVE/)})`);
let nb = notebook(await saved());
check(nb && nb.p && nb.p[0] && nb.p[0].text === PIECE1, 'the save holds exactly what she typed (capitals and the line break kept)');
check(nb && nb.p && nb.p[0] && nb.p[0].plan && nb.p[0].plan[0] === 'my friend Sam', 'the planning note is saved');

// ---------------------------------------------------------------- reload keeps it
console.log('reload');
let mark = lines.length;
await page.reload({ waitUntil: 'load' });
check((await wait(/^WT_NOTE_OPEN .*pages=1/, 150000, mark)) >= 0, 'after a reload the notebook opens with the page');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1500);
await openPrompt('short', 'wr.short.001');
st = await state();
check(st.view === 'write' && +st.words === words(PIECE1) && st.piece === '1', `the started piece comes back in the box (${st.view}, ${st.words} words)`);

// ---------------------------------------------------------------- finish: coins once
console.log('finish and coins');
await press('CheckWork', /^WT_NOTE_VIEW view=check/);
for (let i = 1; i <= 5; i++) { const p = await where('Tick' + i); if (p) await click(p); }
await sleep(400);
await shot('11C_selfcheck.png');
st = await state();
check(st.checks === '15', `four self-check boxes ticked by clicks (${st.checks})`);
let m0 = lines.length;
await press('Finish');
let fin = lines[await wait(/^WT_NOTE_FINISH/, 5000, m0)] || '';
check(/outcome=Paid coins=10 /.test(fin), `finish pays 10 coins for a short piece (${fin})`);
await sleep(800);
check(await coinsNow() === startCoins + 10, `the save's coins went up by 10 (${startCoins} -> ${await coinsNow()})`);
nb = notebook(await saved());
check(nb && nb.paid && nb.paid['wr.short.001'], 'the save remembers the prompt paid today');

console.log('same prompt again today');
await press('Another', /^WT_NOTE_VIEW view=pick/);
await openPrompt('short', 'wr.short.001');
await page.keyboard.type(PIECE2, { delay: 12 });
fin = await tickAndFinish();
check(/outcome=AlreadyPaidToday coins=0 /.test(fin), `a second piece on the same prompt the same day pays nothing (${fin})`);
check(await coinsNow() === startCoins + 10, 'coins unchanged');

console.log('a pasted repeat');
await press('Another', /^WT_NOTE_VIEW view=pick/);
await openPrompt('short', 'wr.short.002');
await send('NotebookDesk', 'TestNotebook', 'paste:' + PIECE1.toUpperCase());
await sleep(400);
fin = await tickAndFinish();
check(/outcome=Repeat coins=0 /.test(fin), `a pasted repeat of her first piece pays nothing (${fin})`);
check(await coinsNow() === startCoins + 10, 'coins unchanged');

// ---------------------------------------------------------------- pages, parent star, print
console.log('notebook pages');
check((await press('Pages', /^WT_NOTE_VIEW view=pages page=3\/3/)) >= 0, '"my notebook" opens on the newest page (3 of 3)');
check((await press('Prev', /^WT_NOTE_VIEW view=pages page=2\/3/)) >= 0, '"prev" pages back');
check((await press('Prev', /^WT_NOTE_VIEW view=pages page=1\/3/)) >= 0, '"prev" again: page 1');
check((await press('Next', /^WT_NOTE_VIEW view=pages page=2\/3/)) >= 0, '"next" pages forward');
await press('Prev', /^WT_NOTE_VIEW view=pages page=1\/3/);

console.log('parent star');
check((await press('Star', /^WT_NOTE_VIEW view=star/)) >= 0, '"parent star" opens the grown-up card');
await sleep(500);
const note = await where('Note');
if (note) await click(note);
await page.keyboard.type('Lovely details. Proud of you!', { delay: 20 });
check((await press('MarkRead', /^WT_NOTE_STAR piece=1 read=true/)) >= 0, '"mark read" stars the piece');
await sleep(600);
nb = notebook(await saved());
const p1 = nb && nb.p ? nb.p.find(x => x.id === 1) : null;
check(p1 && p1.star && p1.star.note === 'Lovely details. Proud of you!', `the star and the note are in the save (${p1 && JSON.stringify(p1.star)})`);
await shot('11C_notebook_pages.png');

console.log('print');
const popupP = ctx.waitForEvent('page', { timeout: 15000 }).catch(() => null);
m0 = lines.length;
await press('Print');
check((await wait(/^WT_NOTE_PRINT pieces=3 /, 5000, m0)) >= 0, '"print or save as a page" builds the page of all three pieces');
const popup = await popupP;
const opened = last(/^WT_NOTE_PRINT_OPENED/);
check(!!popup || /mode=frame/.test(opened || ''), `the print page opens (${opened})`);
if (popup) {
  await popup.waitForLoadState('load').catch(() => {});
  await popup.setViewportSize({ width: 1000, height: 760 }).catch(() => {});
  const html = await popup.content();
  check(html.includes('Today I sang at the corner coffee shop') && html.includes('Lovely details. Proud of you!'), 'the page holds her writing and the parent note');
  check(!/<script[\s>]/i.test(html) && !/src=|https?:\/\//i.test(html.replace(/http-equiv/g, '')), 'the page loads nothing from anywhere');
  await popup.screenshot({ path: path.join(shots, '11C_print.png') });
  await popup.close();
}

// ---------------------------------------------------------------- close
m0 = lines.length;
await page.bringToFront();
await press('Close', /^WT_NOTE_CLOSE/);
await sleep(800);
const free = await pos();
check(free && free.mode === 'Free', `closing gives the world back (${free && free.mode})`);
const final = await saved();
check(final && final.v === seed.v || (final && final.v >= 3), 'the save keeps its version');
check(final && notebook(final) && notebook(final).p.length === 3, 'three pages in the saved notebook');

const bad = errs.filter(e => !/favicon|404/.test(e));
check(bad.length === 0, `no console errors (${bad.slice(0, 3).join(' | ')})`);
await browser.close();
world.close && world.close();
console.log(fails.length ? `\nFAILED: ${fails.length}\n- ` + fails.join('\n- ') : '\nall writing checks passed');
process.exit(fails.length ? 1 : 0);
