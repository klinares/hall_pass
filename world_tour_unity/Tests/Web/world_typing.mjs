// Stage 21 box 4 (IPAD4): typed answers on an iPad. Playwright WebKit, "iPad Pro 11" (1194x834, then turned to 834x1194 and back).
//   node Tests/Web/world_typing.mjs [--dir <build folder>] [--shots <dir>] [--noshots] [--out <results.json>]
// Emulation has NO on-screen keyboard: the keyboard is faked by shrinking window.visualViewport. What only a real iPad can prove is in the ipad4 CHECKLIST (owner check).
//   1. science round, questions 1 to 4 by number keys; at the fill-in a page <input> lies over the box (16 px or more, no autocorrect), not focused until tapped;
//   2. a tap focuses it; the faked keyboard slides the page so the box stays above it; letters (w a s d e too) reach the box; turning to portrait hides it, landscape brings it back;
//   3. a wrong answer by the Check button gets its line, a right one by Enter is graded; the input goes, the page has no offset, scroll or zoom left;
//   4. the notebook: a plan note (input) and the writing box (textarea): tap, type, Enter / leave, saved; page back to normal;
//      then the grown-up's note on the parent star page: tap, type, Enter, mark read, saved.
//   5. the spelling songs in a venue gig (missing letters or vowels, and the studio): the input lies over the box, the word typed and Enter is graded clean.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { webkit, chromium, devices } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const mode = 'touch';
const noShots = argv.includes('--noshots');
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'typing-shots')));
const outFile = opt('--out', '');
const extraQ = opt('--extra', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = mode === 'desktop' ? await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] }) : await webkit.launch({ headless: true });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const results = { mode, dir, shots: [], notes: {} };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
// WebKit on Windows has no Web Audio: the suites' no-op stub (real iOS has it)
const initScript = text => {
  try { if (!sessionStorage.getItem('tc_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('tc_seeded', '1'); } } catch (e) {}
  if (typeof window.AudioContext === 'undefined') { const mk = () => new Proxy(function () {}, { get: (t, k) => (k === 'value' ? 1 : (k === Symbol.toPrimitive ? () => 0 : mk())), set: () => true, apply: () => mk(), construct: () => mk() });
    class FakeAC { constructor() { this.sampleRate = 48000; this.state = 'running'; this.currentTime = 0; this.destination = mk(); this.listener = mk(); }
      createBuffer(c, l, sr) { return { length: l, sampleRate: sr, numberOfChannels: c, duration: l / sr, getChannelData: () => new Float32Array(l), copyToChannel() {}, copyFromChannel() {} }; }
      resume() { return Promise.resolve(); } suspend() { return Promise.resolve(); } close() { return Promise.resolve(); } decodeAudioData() { return Promise.reject(new Error('stub')); }
      addEventListener() {} removeEventListener() {} createGain() { return mk(); } createBufferSource() { return mk(); } createPanner() { return mk(); } createBiquadFilter() { return mk(); } createScriptProcessor() { return mk(); } createAnalyser() { return mk(); } createMediaStreamSource() { return mk(); } }
    window.AudioContext = FakeAC; window.webkitAudioContext = FakeAC; window.__audioStub = true; }
};

/** One page session: { page, lines, errs, wait, last, send, ... } */
async function open(device, query, viewport) {
  const ctx = await browser.newContext(device ? { ...devices[device] } : { viewport: viewport || { width: 1366, height: 768 } });
  await ctx.addInitScript(initScript, JSON.stringify(seed));
  const page = await ctx.newPage();
  const S = { ctx, page, lines: [], errs: [] };
  page.on('console', m => { S.lines.push(m.text().trim()); if (m.type() === 'error') S.errs.push(m.text()); });
  page.on('pageerror', e => S.errs.push(String(e)));
  S.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < S.lines.length; i++) if (re.test(S.lines[i])) return i; await sleep(60); } return -1; };
  S.last = re => { for (let i = S.lines.length - 1; i >= 0; i--) if (re.test(S.lines[i])) return S.lines[i]; return null; };
  S.send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
  await page.goto(server.url + '?wt_test=1' + (query ? '&' + query : '') + (extraQ ? '&' + extraQ : ''), { waitUntil: 'load' });
  check((await S.wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready (' + query + ')');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  S.shot = async name => { if (noShots) return; const p = path.join(shots, name + '.png'); await page.screenshot({ path: p }); results.shots.push(p); };
  S.key = async (k, after = 200) => { await page.keyboard.down(k); await sleep(130); await page.keyboard.up(k); await sleep(after); };
  S.state = async () => { const m = S.lines.length; await S.send('WorldGame', 'TestTouch', 'state'); const i = await S.wait(/^WT_TOUCH state /, 4000, m); if (i < 0) return null; const l = S.lines[i]; const g = k => { const r = new RegExp(' ' + k + '=(\\S+)').exec(l); return r ? r[1] : null; }; const rect = k => (g(k) || '').split(',').map(Number); return { line: l, on: g('on') === '1', portrait: g('portrait') === '1', hidden: g('hidden') === '1', verb: (g('verb') || '').replace(/_/g, ' '), card: g('card') === '1', words: g('words') === '1', stick: (g('stick') || '0,0').split(',').map(Number), presses: +g('presses'), css: +g('css'), alpha: +g('alpha'), stickRect: rect('stickRect'), btnRect: rect('btnRect') }; };
  S.rects = async () => { const m = S.lines.length; await S.send('WorldGame', 'TestTouch', 'rects'); const i = await S.wait(/^WT_TOUCH rects/, 4000, m); if (i < 0) return []; return S.lines[i].split(' | ').slice(1).map(s => { const [name, r] = s.split(' '); const [x, y, w, h] = r.split(',').map(Number); return { name, x, y, w, h }; }); };
  S.where = async () => { const m = S.lines.length; await S.send('WorldGame', 'TestHub', 'where'); const i = await S.wait(/^WT_HUB_WHERE/, 4000, m); const r = i >= 0 ? / pos=(-?[\d.]+):(-?[\d.]+)/.exec(S.lines[i]) : null; return { line: i >= 0 ? S.lines[i] : null, x: r ? +r[1] : null, z: r ? +r[2] : null, free: i >= 0 && /mode=Free/.test(S.lines[i]) }; };
  S.walk = async (x, z, ms = 30000) => { await S.send('WorldGame', 'TestHub', `walk:${x}:${z}`); const end = Date.now() + ms; let prev = null; while (Date.now() < end) { await sleep(500); const w = await S.where(); if (w.x === null) continue; if (!w.free) return w; if (prev && Math.hypot(w.x - prev.x, w.z - prev.z) < 0.02) return w; prev = w; } return prev; };
  /** Real finger events held across time (Playwright's touchscreen only taps): Touch + TouchEvent on the canvas. */
  S.finger = async (type, id, x, y) => page.evaluate(([type, id, x, y]) => {
    // WebKit has no Touch constructor to call: a plain Event carrying the touch lists the page code reads (identifier, client/page/screen x y, target).
    const c = document.getElementById("unity-canvas"); window.__fg = window.__fg || {};
    const mkT = (i, px, py) => ({ identifier: i, target: c, clientX: px, clientY: py, pageX: px, pageY: py, screenX: px, screenY: py, radiusX: 8, radiusY: 8, rotationAngle: 0, force: 1 });
    if (type === "start" || type === "move") window.__fg[id] = [x, y];
    const t = mkT(id, x, y);
    if (type === "end") delete window.__fg[id];
    const list = Object.entries(window.__fg).map(([i, p]) => mkT(+i, p[0], p[1]));
    const e = new Event("touch" + type, { bubbles: true, cancelable: true });
    Object.defineProperties(e, { touches: { value: list }, targetTouches: { value: list }, changedTouches: { value: [t] } });
    c.dispatchEvent(e);
    return true;
  }, [type, id, x, y]);
  S.tap = (x, y) => page.touchscreen.tap(x, y);
  return S;
}

const W = 1194, H = 834, KB_H = 420;
const keyboardUp = (S, h) => S.page.evaluate(h => { const v = window.visualViewport; Object.defineProperty(v, 'height', { configurable: true, get: () => h }); v.dispatchEvent(new Event('resize')); }, h);
const keyboardDown = S => S.page.evaluate(() => { const v = window.visualViewport; delete v.height; v.dispatchEvent(new Event('resize')); });
const pageState = S => S.page.evaluate(() => ({ transform: document.getElementById('unity-canvas').style.transform, x: window.scrollX, y: window.scrollY, scale: window.visualViewport.scale,
  canvasTop: Math.round(document.getElementById('unity-canvas').getBoundingClientRect().top), active: document.activeElement && (document.activeElement.id || document.activeElement.tagName) }));
const normal = async (S, what) => { await sleep(900); const p = await pageState(S); check(p.transform === '' && p.x === 0 && p.y === 0 && p.canvasTop === 0 && Math.abs(p.scale - 1) < 0.01, `${what}: the page is back (no offset, scroll or zoom): ${JSON.stringify(p)}`); };
const lineBoxes = S => S.page.evaluate(() => [...document.querySelectorAll('input.wt-line')].map(t => { const r = t.getBoundingClientRect(); return { id: t.id, shown: t.style.display !== 'none', focused: document.activeElement === t, value: t.value,
  font: parseFloat(t.style.fontSize), x: r.left + r.width / 2, y: r.top + r.height / 2, top: r.top, bottom: r.bottom, selected: t.selectionEnd - t.selectionStart,
  ac: t.getAttribute('autocorrect'), cap: t.getAttribute('autocapitalize'), spell: t.getAttribute('spellcheck'), hint: t.getAttribute('enterkeyhint') }; }));
const canvasScale = S => S.page.evaluate(() => { const c = document.getElementById('unity-canvas'); return c.getBoundingClientRect().width / c.width; });

// the audio stub (no Web Audio in this WebKit) rejects its decodes on purpose (world_touch filters the same)
const realErrs = list => list.filter(e => !/Error: stub|status of 404/.test(e));

const S = await open('iPad Pro 11 landscape', 'wt_goto=hub&wt_subjects=1&wt_subj_kinds=1');
check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub');
await sleep(3000);
const K = await canvasScale(S);
const tapPx = async (x, y) => { await S.tap(x * K, y * K); };

// ---- the scientist's card
const lotsI = await S.wait(/^WT_SUBJ_LOTS/, 20000);
const lm = lotsI >= 0 && / science=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):/.exec(S.lines[lotsI]);
check(!!lm, 'the science lot is there');
await S.walk(+lm[3], +lm[4] - 3, 40000); await sleep(900);
let talked = false;
// CAM37: the camera comes round behind her as she walks; the card is tapped in the place's own view
await S.send('Cam37Hook', 'Cmd', 'home'); await sleep(1500);
for (let t = 0; t < 8 && !talked; t++) {
  await sleep(600);
  const tl = S.last(/^WT_SUBJ_TARGETS/); const m = tl && / science=(-?\d+):(-?\d+):on/.exec(tl); if (!m) continue;
  const mk = S.lines.length; await tapPx(+m[1], +m[2]);
  talked = (await S.wait(/^WT_SUBJ_TALK subject=science open=true/, 15000, mk)) >= 0;
}
check(talked, 'the card opens by finger'); await sleep(900);
const bl = S.last(/^WT_WORLD_BUTTONS/); const lets = bl && /(?:^WT_WORLD_BUTTONS |\|)let's_go:(-?\d+):(-?\d+)/.exec(bl);
let mark = S.lines.length;
if (lets) await tapPx(+lets[1], +lets[2]);

// ---- questions 1..4 by keys, to reach the fill-in
let fill = null, qi = -1;
for (let guard = 0; guard < 8 && !fill; guard++) {
  qi = await S.wait(/^WT_SUBJ_Q |^WT_SUBJ_DONE/, 25000, mark);
  if (qi < 0 || /^WT_SUBJ_DONE/.test(S.lines[qi])) break;
  const q = S.lines[qi]; mark = qi + 1; await sleep(1000);
  const get = k => { const m = new RegExp(` ${k}=(\\S+)`).exec(q); return m ? m[1] : null; };
  const kind = get('kind');
  if (kind === 'fill_in') { fill = { answer: get('answer').replace(/_/g, ' '), qi }; break; }
  if (kind === 'choice') await S.key(String(+get('right') + 1), 300);
  else if (kind === 'true_false_reason') { await S.key(get('value') === 'true' ? '1' : '2', 600); await S.key(String(+get('right') + 1), 300); }
  else for (const i of get('seq').split(',')) await S.key(String(+i + 1), 500);
  check((await S.wait(/^WT_SUBJ_RESULT/, 5000, qi)) >= 0, `question of kind ${kind} answered`);
  await sleep(1200);
  const n = S.last(/^WT_NEXT/); const nm = n && /(-?\d+):(-?\d+)/.exec(n);
  if (nm) await tapPx(+nm[1], +nm[2]); else await S.key('Enter', 300);
}
check(!!fill, 'the fill-in question came');
if (fill) {
  await sleep(1500);
  let boxes = await lineBoxes(S); let b = boxes[0];
  check(boxes.length === 1 && b.shown, 'one page input lies over the answer box: ' + JSON.stringify(boxes));
  check(b && b.ac === 'off' && b.cap === 'off' && b.spell === 'false' && b.hint === 'go' && b.font >= 16, `no autocorrect, capitals or spell check, Go key, ${b && b.font} px`);
  check(b && !b.focused, 'it is not focused until she taps it');
  await S.shot('21_ipad4_fill_before');
  await S.tap(b.x, b.y); await sleep(500);
  b = (await lineBoxes(S))[0];
  check(b.focused, 'a tap focuses it (on a real iPad this raises the keyboard)');
  await keyboardUp(S, KB_H); await sleep(700);
  b = (await lineBoxes(S))[0];
  check(b.top >= 0 && b.bottom <= KB_H, `with the keyboard up (faked, ${KB_H} px left) the box is above it: ${Math.round(b.top)} to ${Math.round(b.bottom)}`);
  await S.shot('21_ipad4_fill_keyboard');   // the question's place above the box is judged from this shot
  await S.page.keyboard.type('wasde', { delay: 60 }); await sleep(400);
  check((await lineBoxes(S))[0].value === 'wasde', 'walking and action letters are typed, not taken by the game');
  await S.page.keyboard.press('Backspace'); await sleep(200);
  check((await lineBoxes(S))[0].value === 'wasd', 'delete works');
  await keyboardDown(S);
  // turned upright: the turn card covers the game and the input hides with the box; turned back it returns with her text
  await S.page.setViewportSize({ width: H, height: W }); await sleep(2000);
  let st = await S.state(); boxes = await lineBoxes(S);
  check(st.card && boxes.every(x => !x.shown), 'upright (834x1194): the turn card shows and no input sits on top of it');
  await S.shot('21_ipad4_fill_portrait');
  await S.page.setViewportSize({ width: W, height: H }); await sleep(2000);
  b = (await lineBoxes(S))[0];
  check(b && b.shown && b.value === 'wasd', 'landscape again: the input is back with her text');
  await normal(S, 'after turning');
  // wrong, by the Check button
  await S.tap(b.x, b.y); await sleep(300);
  await S.page.keyboard.press('Control+A'); await S.page.keyboard.press('Meta+A'); await S.page.keyboard.press('Backspace'); await S.page.keyboard.type('zzz', { delay: 60 }); await sleep(400);
  const pl = S.last(/^WT_SUBJ_POS/); const cm = pl && / check=(-?\d+):(-?\d+)/.exec(pl);
  let mk = S.lines.length; if (cm) await tapPx(+cm[1], +cm[2]);
  check((await S.wait(/^WT_SUBJ_WHY/, 5000, mk)) >= 0, 'the Check button grades a wrong answer');
  await sleep(600); b = (await lineBoxes(S))[0];
  // wrong once more by Enter: all of it is selected, so typing replaces it
  await S.tap(b.x, b.y); await sleep(300);
  await S.page.keyboard.press('Control+A'); await S.page.keyboard.press('Meta+A'); await S.page.keyboard.type('qqq', { delay: 60 }); await sleep(300);
  mk = S.lines.length; await S.page.keyboard.press('Enter');
  check((await S.wait(/^WT_SUBJ_WHY/, 5000, mk)) >= 0, 'Enter submits');
  await sleep(600); b = (await lineBoxes(S))[0];
  check(b && b.focused && b.selected === b.value.length, 'after a wrong try the keyboard stays and the try is selected');
  await keyboardUp(S, KB_H); await sleep(500);
  await S.page.keyboard.type(fill.answer, { delay: 60 }); await sleep(300);
  mk = S.lines.length; await S.page.keyboard.press('Enter');
  const r = await S.wait(/^WT_SUBJ_RESULT/, 6000, mk);
  check(r >= 0 && /result=(right|late|hinted)/.test(S.lines[r]), 'the right answer is graded: ' + (r >= 0 ? S.lines[r] : 'none'));
  await sleep(500);
  check((await lineBoxes(S)).length === 0, 'the input is gone once the answer is in (the keyboard closes)');
  await keyboardDown(S);
  await normal(S, 'after the answer');
  await S.shot('21_ipad4_fill_after');
}
check(realErrs(S.errs).length === 0, 'no console errors' + (realErrs(S.errs).length ? ': ' + realErrs(S.errs)[0] : ''));
await S.ctx.close();

// ================================================================ the notebook
const N = await open('iPad Pro 11 landscape', 'wt_goto=notebook');
check((await N.wait(/^WT_NOTE_VIEW view=pick/, 60000)) >= 0, 'the notebook opens');
await sleep(1500);
const NK = await canvasScale(N);
const press = async (name, then) => {
  const m0 = N.lines.length; await N.send('NotebookDesk', 'TestNotebook', 'where');
  const i = await N.wait(/^WT_NOTE_BUTTONS/, 3000, m0);
  const m = i >= 0 && new RegExp(`(?:^WT_NOTE_BUTTONS |\\|)${name}:(-?\\d+):(-?\\d+)`).exec(N.lines[i]);
  if (!check(!!m, `"${name}" is on screen`)) return;
  const mk = N.lines.length; await N.tap(+m[1] * NK, +m[2] * NK); await N.wait(then, 6000, mk); await sleep(700);
};
await press('Tab_short', /^WT_NOTE_VIEW view=pick/);
await press('Prompt_wr\\.short\\.003', /^WT_NOTE_VIEW view=(plan|write)/);
if (/view=plan/.test(N.last(/^WT_NOTE_VIEW/))) {
  let ins = await lineBoxes(N);
  check(ins.length === 3 && ins.every(x => x.shown && !x.focused && x.font >= 16), 'three plan notes, three inputs: ' + ins.length);
  await N.tap(ins[2].x, ins[2].y); await sleep(400);
  await keyboardUp(N, KB_H); await sleep(700);
  ins = await lineBoxes(N);
  check(ins[2].focused && ins[2].bottom <= KB_H, `the third note is above the keyboard (bottom ${Math.round(ins[2].bottom)})`);
  await N.page.keyboard.type('a red bus', { delay: 40 });
  await N.page.keyboard.press('Enter'); await sleep(300);
  await keyboardDown(N);
  ins = await lineBoxes(N);
  check(!ins[2].focused && ins[2].value === 'a red bus', 'Enter closes the keyboard and the note stays');
  await normal(N, 'after a plan note');
  await press('Start', /^WT_NOTE_VIEW view=write/);
}
const area = () => N.page.evaluate(() => { const t = document.getElementById('wt-writing-box'); if (!t) return null; const r = t.getBoundingClientRect();
  return { value: t.value, shown: t.style.display !== 'none', focused: document.activeElement === t, ac: t.getAttribute('autocorrect'), x: r.left + r.width / 2, y: r.top + r.height / 2, top: r.top, bottom: r.bottom, font: parseFloat(t.style.fontSize) }; });
await sleep(800);
let a = await area();
check(a && a.shown && !a.focused && a.ac === 'off' && a.font >= 16, 'the writing box is there, not focused until tapped: ' + JSON.stringify(a));
if (a) {
  await N.tap(a.x, a.y); await sleep(400);
  await keyboardUp(N, KB_H); await sleep(700);
  a = await area();
  check(a.focused && a.top >= 0 && a.bottom <= KB_H, `the writing box fits above the keyboard: ${Math.round(a.top)} to ${Math.round(a.bottom)}`);
  await N.shot('21_ipad4_write_keyboard');
  await N.page.keyboard.type('We saw a dog.', { delay: 40 }); await sleep(300);
  await N.page.keyboard.press('Enter'); await N.page.keyboard.type('Then we sang.', { delay: 40 }); await sleep(4000);
  check(N.lines.some(l => /^WT_NOTE_AUTOSAVE why=auto .*words=7 /.test(l)), 'her words are counted and saved: ' + N.last(/^WT_NOTE_AUTOSAVE/));
  await N.page.evaluate(() => document.getElementById('wt-writing-box').blur());   // the iPad's close-keyboard key
  await keyboardDown(N);
  await normal(N, 'after writing');
  await N.shot('21_ipad4_write_after');
  // the grown-up's note
  await press('Pages', /^WT_NOTE_VIEW view=pages/);
  await press('Star', /^WT_NOTE_VIEW view=star/);
  await sleep(800);
  let ins = await lineBoxes(N);
  check(ins.length === 1 && ins[0].shown && !ins[0].focused && ins[0].ac === 'off' && ins[0].font >= 16, 'parent star: one page input over the note box, not focused until tapped: ' + JSON.stringify(ins));
  if (ins.length === 1) {
    await N.tap(ins[0].x, ins[0].y); await sleep(400);
    await keyboardUp(N, KB_H); await sleep(700);
    ins = await lineBoxes(N);
    check(ins[0].focused && ins[0].top >= 0 && ins[0].bottom <= KB_H, `the note is above the keyboard: ${Math.round(ins[0].top)} to ${Math.round(ins[0].bottom)}`);
    await N.page.keyboard.type('nice work', { delay: 40 }); await sleep(200);
    await N.shot('21_ipad4_note_keyboard');
    await N.page.keyboard.press('Enter'); await sleep(300);
    await keyboardDown(N);
    ins = await lineBoxes(N);
    check(!ins[0].focused && ins[0].value === 'nice work', 'Enter closes the keyboard and the note stays');
    await normal(N, 'after the grown-up note');
    const mk = N.lines.length;
    await press('MarkRead', /^WT_NOTE_STAR /);
    check((await N.wait(/^WT_NOTE_STAR piece=\d+ read=true note=9/, 4000, mk)) >= 0, 'the note is saved with the star: ' + N.last(/^WT_NOTE_STAR/));
    check((await lineBoxes(N)).length === 0, 'the input is gone after mark read');
  }
}
check(realErrs(N.errs).length === 0, 'no console errors in the notebook' + (realErrs(N.errs).length ? ': ' + realErrs(N.errs)[0] : ''));
await N.ctx.close();

// ================================================================ the spelling songs (a venue gig)
for (const [name, modes] of [['missing letters', ['slots', 'vowels']], ['studio', ['studio']]]) {
  const P = await open('iPad Pro 11 landscape', 'wt_goto=coffee&wt_fans=2000000');
  check((await P.wait(/^WT_WORLD_(ARRIVED|GAME_READY) place=coffee/, 120000)) >= 0, name + ': she is in the coffee shop');
  await sleep(3000);
  const PK = await canvasScale(P);
  const button = async label => { for (let n = 0; n < 20; n++) { const l = P.last(/^WT_WORLD_BUTTONS/); const m = l && new RegExp(`(?:^WT_WORLD_BUTTONS |\\|)${label}:(-?\\d+):(-?\\d+)`).exec(l); if (m) return { x: +m[1] * PK, y: +m[2] * PK }; await sleep(200); } return null; };
  const crew = i => { const l = P.last(/^WT_WORLD_TARGETS/); const m = l && new RegExp(` crew${i}=(-?\\d+):(-?\\d+);(\\w*)`).exec(l); return m ? { x: +m[1] * PK, y: +m[2] * PK, mode: m[3] } : null; };
  let got = null;
  for (let i = 1; i <= 3 && !got; i++) {
    const c = crew(i);
    if (!c || c.x < 60 || c.x > W - 60 || c.y < 100 || c.y > H - 100) continue;
    const mk = P.lines.length; await P.tap(c.x, c.y);
    if ((await P.wait(new RegExp(`^WT_WORLD_TALK crew=Crew_${i} `), 30000, mk)) < 0) continue;
    await sleep(900);
    for (let g = 0; g < 10; g++) {
      const cur = crew(i);
      if (cur && modes.includes(cur.mode)) { got = cur.mode; break; }
      const b = await button('another_gig'); if (!b) break;
      await P.tap(b.x, b.y); await sleep(900);
    }
    if (!got) { const b = await button('not_now'); if (b) { await P.tap(b.x, b.y); await sleep(700); const ok = await button('ok'); if (ok) await P.tap(ok.x, ok.y); await sleep(900); } }
  }
  check(!!got, name + ': a crew member offers it: ' + got);
  if (got) {
    const play = await button('play'); const mk = P.lines.length;
    if (play) await P.tap(play.x, play.y);
    const si = await P.wait(/^WT_SONG i=1 word=/, 30000, mk);
    const word = si >= 0 ? /word=(.+)$/.exec(P.lines[si])[1] : null;
    check(!!word, name + ': the gig starts with a word');
    let ins = [];
    for (let n = 0; n < 60 && !(ins.length === 1 && ins[0].shown); n++) { await sleep(250); ins = await lineBoxes(P); }
    check(ins.length === 1 && ins[0].shown && !ins[0].focused, name + ': one page input over the answer box, not focused until tapped: ' + JSON.stringify(ins));
    if (word && ins.length === 1) {
      const b = ins[0];
      check(b.ac === 'off' && b.cap === 'off' && b.spell === 'false' && b.hint === 'go' && b.font >= 16, `${name}: no autocorrect, capitals or spell check, Go key, ${b.font} px`);
      await sleep(800);
      ins = await lineBoxes(P);
      await P.tap(ins[0].x, ins[0].y); await sleep(400);
      await keyboardUp(P, KB_H); await sleep(700);
      ins = await lineBoxes(P);
      check(ins[0].focused && ins[0].top >= 0 && ins[0].bottom <= KB_H, `${name}: the box is above the keyboard: ${Math.round(ins[0].top)} to ${Math.round(ins[0].bottom)}`);
      await P.page.keyboard.type(word.toLowerCase(), { delay: 60 }); await sleep(300);
      await P.shot('21_ipad4_spell_' + got + '_keyboard');
      const m2 = P.lines.length; await P.page.keyboard.press('Enter');
      const r = await P.wait(/^WT_SONG_RESULT i=1 /, 8000, m2);
      check(r >= 0 && /kind=clean/.test(P.lines[r]), name + ': the word is graded clean: ' + (r >= 0 ? P.lines[r] : 'none'));
      await keyboardDown(P);
      await normal(P, name + ': after the answer');
    }
  }
  check(realErrs(P.errs).length === 0, name + ': no console errors' + (realErrs(P.errs).length ? ': ' + realErrs(P.errs)[0] : ''));
  await P.ctx.close();
}
await browser.close(); await server.close();
console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED');
if (outFile) fs.writeFileSync(outFile, JSON.stringify({ ...results, fails }, null, 1));
process.exit(fails.length ? 1 : 0);
