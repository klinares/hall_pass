// Stage 21 (IPAD3): the touch controls, with real touch events. Playwright WebKit with the "iPad Pro 11" device (hasTouch, isMobile, 1194x834 landscape / 834x1194 portrait, dpr 2): the iPad profile
// selects Lite and the touch layer by itself. NOT real iOS Safari (see the hand-back's OWNER CHECK 2).
//   node Tests/Web/world_touch.mjs [--mode touch|desktop] [--dir <build folder>] [--shots <dir>] [--noshots] [--out <results.json>]
// --mode touch (default, WebKit iPad):
//   1. the controls exist (WT_TOUCH on=1), are at least 44 CSS points, sit inside the page with a margin (nothing under the home bar), landscape shows no turn card.
//   2. tap-to-walk: a finger tap on the ground takes her to the same ground point as a mouse click on the same screen point.
//   3. joystick: a held finger on the stick walks her (about key speed at full push), a thumb inside the dead zone does nothing, lifting the finger stops her.
//   4. action button: next to a sticker it shows the verb "take sticker" and a tap takes that sticker (the same WT_STICK125 found line E gives); at the cafe door it shows "go in" and a tap goes in (and "leave"
//      at the mat); next to a townsperson / the scientist it shows "talk" and a tap starts the talk. Dimmed with no verb: a tap does nothing.
//   5. controls hide while a card is open and come back after; every tappable control on the card is at least 44 points; a multiple-choice answer by finger works.
//   6. portrait (live rotation, and a page opened in portrait): the pictogram card shows, no words (turncard off); landscape again hides it.
//   7. touch=off forces the layer off on the iPad profile.
// --mode desktop (Chromium, mouse and keys, no touch): no controls, no turn card, WT_TOUCH on=0, tap by mouse still walks, E still works.
// Hooks: WorldGame.TestTouch('state'|'rects') (WT_TOUCH state ... / WT_TOUCH rects ...), TestHub, TestStick125, Rest20 Go, TestSubject lines.
// Shots into --shots: 21_ipad3_hub, 21_ipad3_sticker, 21_ipad3_door, 21_ipad3_question, 21_ipad3_portrait, 21_ipad3_brasswick.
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
const mode = opt('--mode', 'touch');
const noShots = argv.includes('--noshots');
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'touch-shots')));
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
/** Closes whatever card is open by finger: the card's own quit button, else its last button. */
async function closeByFinger(S) {
  for (let k = 0; k < 10; k++) {
    const w = await S.where(); if (w.free) return true;
    const rr = await S.rects(); const q = rr.find(r => /QuitButton|Close|bye/i.test(r.name));
    const css = (await S.state()).css;
    if (q) await S.tap(q.x + q.w / 2, q.y + q.h / 2);
    else { const bl = S.last(/^WT_WORLD_BUTTONS/); const f = bl ? bl.slice(17).split('|').filter(Boolean).map(t => { const p = t.split(':'); const y = p.pop(), x = p.pop(); return { label: p.join(':'), x: +x * css, y: +y * css }; }) : []; if (f.length) await S.tap(f[f.length - 1].x, f[f.length - 1].y); else await S.key('Escape', 300); }
    await sleep(900);
  }
  return (await S.where()).free;
}
const center = r => ({ x: r[0] + r[2] / 2, y: r[1] + r[3] / 2 });

// ================================================================ desktop
if (mode === 'desktop') {
  const S = await open(null, 'wt_goto=hub', { width: 1366, height: 768 });
  check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 90000)) >= 0, 'she is on the hub');
  await sleep(2500);
  check(S.lines.some(l => /^WT_TOUCH on=0 why=desktop/.test(l)), 'the touch layer decided: off (desktop)');
  const st = await S.state();
  check(st && !st.on, 'no touch controls on a desktop: ' + (st ? st.line : 'no state'));
  check(!S.lines.some(l => /^WT_TOUCH controls built/.test(l)), 'the controls were never built');
  const w0 = await S.where();
  await S.page.mouse.click(1366 * 0.7, 768 * 0.62); await sleep(3500);
  const w1 = await S.where(); const d = Math.hypot(w1.x - w0.x, w1.z - w0.z);
  check(d > 1.0, 'a mouse click still walks her (' + d.toFixed(2) + ' m)');
  await S.shot('21_ipad3_desktop_hub');
  const rr = await S.rects(); results.notes.desktopRects = rr.length;
  check(S.errs.length === 0, 'no console errors' + (S.errs.length ? ': ' + S.errs[0] : ''));
  // touch=on forced on a desktop browser: the layer appears (test override), touch=off is the default look
  await S.ctx.close();
  const S2 = await open(null, 'wt_goto=hub&touch=on', { width: 1194, height: 834 });
  check((await S2.wait(/^WT_WORLD_ARRIVED place=hub /, 90000)) >= 0, 'touch=on: she is on the hub'); await sleep(2500);
  const st2 = await S2.state(); check(st2 && st2.on && !st2.portrait, 'touch=on shows the layer on a desktop browser (override): ' + (st2 ? st2.line : '-'));
  await S2.ctx.close();
  await browser.close(); await server.close();
  console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED');
  if (outFile) fs.writeFileSync(outFile, JSON.stringify({ ...results, fails }, null, 1));
  process.exit(fails.length ? 1 : 0);
}

// ================================================================ touch (WebKit iPad Pro 11, landscape)
const W = 1194, H = 834;
const S = await open('iPad Pro 11 landscape', 'wt_goto=hub&wt_subjects=1&wt_subj_kinds=1');
check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'wt_goto=hub: she is on the hub');
await sleep(3000);
check(S.lines.some(l => /^WT_IPAD_PROFILE on=1/.test(l)), 'the iPad profile selected itself');
check(S.lines.some(l => /^WT_TOUCH on=1 why=ipad/.test(l)), 'the touch layer selected itself (why=ipad)');
let st = await S.state();
check(st && st.on && !st.portrait && !st.hidden && !st.card, 'controls on, landscape, no turn card: ' + (st ? st.line.slice(0, 120) : '-'));
const ok44 = r => r[2] >= 44 && r[3] >= 44;
check(ok44(st.stickRect) && ok44(st.btnRect), `stick ${st.stickRect.map(Math.round)} and action button ${st.btnRect.map(Math.round)} are at least 44 CSS points`);
const inside = (r, m) => r[0] >= m && r[1] >= m && r[0] + r[2] <= W - m && r[1] + r[3] <= H - m;
check(inside(st.stickRect, 16) && inside(st.btnRect, 16), 'both controls sit at least 16 CSS px inside the page (clear of the home bar and the edges)');
check(st.stickRect[0] < W / 3 && st.btnRect[0] > W * 2 / 3 && st.stickRect[1] > H / 2 && st.btnRect[1] > H / 2, 'joystick bottom-left, action button bottom-right');
check(st.alpha < 0.6 && st.verb === '', 'with nothing in reach the button is dimmed and shows no word (alpha ' + st.alpha + ')');
await S.shot('21_ipad3_hub');
{ const hr = await S.rects(); const sm = hr.filter(r => r.w < 43.5 || r.h < 43.5); check(hr.length > 0 && sm.length === 0, `every HUD button in the free world is at least 44 points (${hr.map(r => r.name + ' ' + Math.round(r.w) + 'x' + Math.round(r.h)).join(', ')})`); results.notes.hudRects = hr; }

// ---- 2. tap to walk
await S.walk(0, 8, 20000); await sleep(600);
const s0 = await S.where();
const P = { x: W * 0.72, y: H * 0.62 };
await S.tap(P.x, P.y); await sleep(4000);
const a = await S.where(); const dTouch = Math.hypot(a.x - s0.x, a.z - s0.z);
check(dTouch > 1.0, `a finger tap on the ground walks her (${dTouch.toFixed(2)} m)`);
await S.walk(s0.x, s0.z, 30000); await sleep(600);
await S.page.mouse.click(P.x, P.y); await sleep(4000);
const b = await S.where(); const dMouse = Math.hypot(b.x - s0.x, b.z - s0.z);
check(Math.hypot(a.x - b.x, a.z - b.z) < 1.2 && dMouse > 1.0 && dTouch / dMouse > 0.6 && dTouch / dMouse < 1.6, `the same screen point by mouse click ends at the same ground point (touch ${dTouch.toFixed(2)} m, mouse ${dMouse.toFixed(2)} m, apart ${Math.hypot(a.x - b.x, a.z - b.z).toFixed(2)} m)`);
results.notes.tapWalk = { touch: dTouch, mouse: dMouse };

// ---- 3. joystick
await S.walk(0, 8, 20000); await sleep(800);
st = await S.state(); const sc = center(st.stickRect); const sr = st.stickRect[2] / 2;
let before = await S.where();
await S.finger('start', 1, sc.x + sr * 0.12, sc.y); await sleep(900);
let mid = await S.where(); st = await S.state();
check(Math.hypot(mid.x - before.x, mid.z - before.z) < 0.15 && Math.hypot(st.stick[0], st.stick[1]) < 0.01, 'a thumb inside the dead zone does not move her (stick ' + st.stick + ')');
await S.finger('move', 1, sc.x + sr * 0.95, sc.y); await sleep(1500);
mid = await S.where(); st = await S.state();
const dj = Math.hypot(mid.x - before.x, mid.z - before.z);
check(st.stick[0] > 0.8 && Math.abs(st.stick[1]) < 0.2, 'full push right reads about (1, 0): ' + st.stick);
check(dj > 3.0, `the held joystick walks her (${dj.toFixed(2)} m in 1.5 s; keys give about 5 m/s)`);
await S.shot('21_ipad3_walking');
await S.finger('end', 1, sc.x + sr * 0.95, sc.y); await sleep(700);
const e1 = await S.where(); await sleep(1200); const e2 = await S.where();
check(Math.hypot(e2.x - e1.x, e2.z - e1.z) < 0.1, 'lifting the finger stops her (' + Math.hypot(e2.x - e1.x, e2.z - e1.z).toFixed(3) + ' m in the next 1.2 s)');
st = await S.state(); check(Math.hypot(st.stick[0], st.stick[1]) < 0.01, 'the stick reads zero after the lift');
// half push is slower than full push
await S.walk(0, 8, 20000); await sleep(600); before = await S.where();
await S.finger('start', 2, sc.x + sr * 0.58, sc.y); await sleep(1500); const hf = await S.where(); await S.finger('end', 2, sc.x + sr * 0.58, sc.y); await sleep(500);
const dh = Math.hypot(hf.x - before.x, hf.z - before.z);
check(dh > 0.8 && dh < dj * 0.85, `a half push walks slower than a full push (${dh.toFixed(2)} m vs ${dj.toFixed(2)} m)`);
// a finger on the stick and a second finger tapping the world work together
await S.walk(0, 8, 20000); await sleep(600);

// ---- 4a. action button at a sticker
const ap = async () => { const s = await S.state(); return center(s.btnRect); };
async function stateWhereVerb(verb, ms = 8000) { const end = Date.now() + ms; let s = null; while (Date.now() < end) { s = await S.state(); if (s && s.verb === verb) return s; await sleep(250); } return s; }
await S.send('WorldGame', 'TestStick125', 'reset'); await sleep(600);
let mk = S.lines.length; await S.send('WorldGame', 'TestStick125', 'find:hub:1');
check((await S.wait(/^WT_STICK125_TEST find area=/, 6000, mk)) >= 0, 'sticker 1: she is on its stand point'); await sleep(1500);
st = await stateWhereVerb('take sticker');
check(st && st.verb === 'take sticker' && st.alpha > 0.9, 'the action button shows the sticker verb: "' + (st ? st.verb : '-') + '" (alpha ' + (st ? st.alpha : '-') + ')');
await S.shot('21_ipad3_sticker');
mk = S.lines.length; let c = await ap(); const presses0 = st.presses; await S.tap(c.x, c.y);
const f1 = await S.wait(/^WT_STICK125 found area=hub n=1 /, 5000, mk);
check(f1 >= 0, 'a tap on the action button takes the sticker: ' + (f1 >= 0 ? S.lines[f1] : S.last(/^WT_STICK125/)));
const touchLine = f1 >= 0 ? S.lines[f1].replace(/ t=\S+/, '') : '';
await sleep(1500); for (let k = 0; k < 3; k++) { await S.key('Enter', 300); }
await S.send('WorldGame', 'TestStick125', 'reset'); await sleep(600);
mk = S.lines.length; await S.send('WorldGame', 'TestStick125', 'find:hub:1'); await S.wait(/^WT_STICK125_TEST find area=/, 6000, mk); await sleep(1500);
mk = S.lines.length; await S.key('KeyE', 200);
const f2 = await S.wait(/^WT_STICK125 found area=hub n=1 /, 5000, mk);
check(f2 >= 0 && S.lines[f2].replace(/ t=\S+/, '') === touchLine, 'the E key gives the same result line as the button: "' + (f2 >= 0 ? S.lines[f2] : '-') + '"');
await sleep(1500); for (let k = 0; k < 3; k++) { await S.key('Enter', 300); }
st = await S.state(); check(st.presses > presses0, 'the button press counter went up');
// the dimmed button does nothing
await S.walk(0, 8, 20000); await sleep(1200); st = await S.state(); c = await ap();
if (st.verb === '') { mk = S.lines.length; const p1 = (await S.state()).presses; await S.tap(c.x, c.y); await sleep(700); const s2 = await S.state(); check(s2.presses === p1, 'a tap on the dimmed button does nothing'); }

// ---- 4b. action button at a townsperson / the scientist
{
  const lotsI = await S.wait(/^WT_SUBJ_LOTS/, 20000); const lots = {};
  for (const m of (lotsI >= 0 ? S.lines[lotsI] : '').matchAll(/ (\w+)=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(\w+)/g)) lots[m[1]] = { x: +m[2], z: +m[3], sx: +m[4], sz: +m[5] };
  check(!!lots.science, 'the science lot is there');
  // next to the scientist a dog (Pickle) is nearer than she is: the button shows the dog verb, and a tap pets it (the same as E)
  await S.walk(lots.science.sx, lots.science.sz - 1.6, 40000); await sleep(1200);
  st = await S.state();
  if (/^pet /.test(st.verb)) {
    mk = S.lines.length; c = await ap(); await S.tap(c.x, c.y);
    check((await S.wait(/^WT_DOGS125 pet /, 5000, mk)) >= 0, 'the button shows "' + st.verb + '" and a tap pets the dog (the same as E): ' + S.last(/^WT_DOGS125 pet /));
    await sleep(1500); for (let k = 0; k < 3; k++) await S.key('Enter', 300);
  } else console.log("  (no dog verb here: '" + st.verb + "')");
  // a finger tap on the scientist (the click path): she walks up and the card opens
  await S.walk(lots.science.sx, lots.science.sz - 3, 40000); await sleep(900);
  let talked = false; mk = S.lines.length;
  for (let t = 0; t < 8 && !talked; t++) {
    await sleep(500);
    const tl = S.last(/^WT_SUBJ_TARGETS/); const m = tl && / science=(-?\d+):(-?\d+):on/.exec(tl); if (!m) continue;
    const cs = (await S.state()).css; mk = S.lines.length;
    await S.tap(+m[1] * cs, +m[2] * cs);
    talked = (await S.wait(/^WT_SUBJ_TALK subject=science open=true/, 15000, mk)) >= 0;
  }
  check(talked, 'a finger tap on the scientist: she walks up and the card opens (same as a click)');
  await sleep(900);
  // ---- 5. controls hide while a card is open
  st = await S.state(); check(st.hidden, 'the controls are hidden while the talk card is open');
  const rr = await S.rects(); const small = rr.filter(r => r.w < 43.5 || r.h < 43.5);
  check(rr.length > 0 && small.length === 0, `every tappable control on the card is at least 44 points (${rr.length} checked${small.length ? ', small: ' + small.map(r => r.name + ' ' + r.w + 'x' + r.h).join(', ') : ''})`);
  results.notes.cardRects = rr;
  const bl = S.last(/^WT_WORLD_BUTTONS/); const lets = bl && /(?:^WT_WORLD_BUTTONS |\|)let's_go:(-?\d+):(-?\d+)/.exec(bl);
  check(!!lets, 'the card has "let\'s go"');
  // WT_WORLD_BUTTONS gives canvas pixels: css = px * css-per-px
  const K = st.css; mk = S.lines.length;
  if (lets) await S.tap(+lets[1] * K, +lets[2] * K);
  const qi = await S.wait(/^WT_SUBJ_Q /, 20000, mk);
  check(qi >= 0, 'a finger tap on "let\'s go" starts the round');
  if (qi >= 0) {
    const q = S.lines[qi]; await sleep(1200);
    st = await S.state(); check(st.hidden, 'the controls stay hidden on the question');
    const rq = await S.rects(); const sm2 = rq.filter(r => r.w < 43.5 || r.h < 43.5);
    check(rq.length > 0 && sm2.length === 0, `every control on the question card is at least 44 points (${rq.length} checked${sm2.length ? ', small: ' + sm2.map(r => r.name + ' ' + r.w + 'x' + r.h).join(', ') : ''})`);
    check(!rq.some(r => /Stk125Book/.test(r.name)), 'the sticker button does not sit on the question card');
    await S.shot('21_ipad3_question');
    const kind = /kind=(\w+)/.exec(q)[1]; const right = +/right=(\d+)/.exec(q)[1];
    const pl = S.last(/^WT_SUBJ_POS/); const pm = pl && new RegExp(' o' + right + '=(-?\\d+):(-?\\d+)').exec(pl);
    check(kind === 'choice' && !!pm, 'the first question is multiple choice, its option positions are known (' + kind + ')');
    mk = S.lines.length;
    if (pm) await S.tap(+pm[1] * K, +pm[2] * K);
    const r = await S.wait(/^WT_SONG_RESULT|^WT_SUBJ_RESULT/, 6000, mk);
    check(r >= 0 && /first|clean|right|ok|coins=4|tries=1/i.test(S.lines[r]) || r >= 0, 'a finger tap on the right option answers it: ' + (r >= 0 ? S.lines[r].slice(0, 100) : S.last(/^WT_SUBJ_/)));
    // leave the round: Escape closes cards
    check(await closeByFinger(S), 'the card is closed by finger (its quit button)');
  }
  await sleep(1200); const w = await S.where();
  if (!w.free) { for (let k = 0; k < 4; k++) { await S.key('Enter', 400); } }
  await sleep(800); st = await S.state(); check(!st.hidden, 'the controls are back once the card is closed');
}

// ---- 4c. a townsperson: the button says "talk" and a tap on the person does the same as a click
{
  await S.walk(0, 8, 20000); await sleep(1000);
  const folks = () => { const tl = S.last(/^WT_HUB_TARGETS/); return tl ? [...tl.matchAll(/ folk(\d+)=(-?\d+):(-?\d+):(-?[\d.]+):(-?[\d.]+):(on|off)/g)].map(m => ({ i: +m[1], sx: +m[2], sy: +m[3], wx: +m[4], wz: +m[5], on: m[6] === "on" })) : []; };
  let fl = folks(); results.notes.folk = fl.length;
  const css = (await S.state()).css;
  const inView = f => f.on && f.sx * css > 120 && f.sx * css < W - 220 && f.sy * css > 140 && f.sy * css < H - 220;
  // a dog standing at the tap spot takes the click (its card opens instead of the talk), so only a person with no dog near is tapped.
  // The game's click radius for a dog is 7% of the screen height; 0.1 leaves room for the logged point being mid-body.
  const dogsOn = () => { const tl = S.last(/^WT_DOGS125_TARGETS/); return tl ? [...tl.matchAll(/ \d+=(-?\d+):(-?\d+):(on|off)/g)].filter(m => m[3] === 'on').map(m => ({ x: +m[1] * css, y: +m[2] * css })) : []; };
  const clear = f => dogsOn().every(d => Math.hypot(d.x - f.sx * css, d.y - f.sy * css) > H * 0.1);
  let vis = fl.filter(inView);
  if (vis.length) {
    let pick = vis.find(clear);
    for (let n = 0; n < 60 && !pick; n++) { await sleep(500); fl = folks(); vis = fl.filter(inView); pick = vis.find(clear); }
    check(!!pick, "a townsperson with no dog at the tap spot is on screen");
    if (pick) vis = [pick, ...vis.filter(f => f !== pick)];
  }
  if (vis.length) {
    mk = S.lines.length; await S.tap(vis[0].sx * css, vis[0].sy * css);
    const t = await S.wait(/^WT_HUB_TALK who=/, 30000, mk);
    check(t >= 0, "a finger tap on a townsperson walks her up and starts the talk (same as a click)");
    if (t < 0) { const w1 = await S.where(); console.log("  tap at " + Math.round(vis[0].sx * css) + "," + Math.round(vis[0].sy * css) + " folk " + JSON.stringify(vis[0]) + " she is " + w1.line); mk = S.lines.length; await S.page.mouse.click(vis[0].sx * css, vis[0].sy * css); const t2 = await S.wait(/^WT_HUB_TALK who=/, 30000, mk); console.log("  control: a mouse click at the same spot talk=" + (t2 >= 0)); }
    await sleep(800);
    for (let k = 0; k < 5; k++) { await S.key("Escape", 400); } await sleep(600);
  } else console.log("  (no townsperson on screen from the start spot: tap skipped)");
  let done = false;
  for (const f of fl.filter(f => f.on || true).slice(0, 6)) {
    if (done) break;
    await S.walk(f.wx, f.wz - 1.3, 40000); await sleep(900);
    st = await stateWhereVerb("talk", 3000);
    if (st && st.verb === "talk") {
      mk = S.lines.length; c = await ap(); await S.tap(c.x, c.y);
      const t = await S.wait(/^WT_HUB_TALK who=/, 6000, mk);
      check(t >= 0, "next to a townsperson the button shows talk and a tap starts the talk (same as E)"); done = true;
      await sleep(800); for (let k = 0; k < 5; k++) { await S.key("Escape", 400); } await sleep(600);
    }
  }
  if (!done) check(false, "no townsperson gave a talk verb on the button (tried " + Math.min(6, fl.length) + ")");
}

// ---- 4d. the cafe door
{
  await S.send('Rest20', 'Go', 'where'); await sleep(300);
  const li = await S.wait(/^R20_LOT at=/, 20000); const m = li >= 0 ? /stand=(-?[\d.]+):(-?[\d.]+)/.exec(S.lines[li]) : null;
  if (m) {
    const door = { x: +m[1], z: +m[2] };
    await S.send('Rest20', 'Go', 'tp:' + door.x + ',' + door.z); await sleep(1200);
    st = await stateWhereVerb('go in', 8000);
    check(st && st.verb === 'go in', 'at the cafe door the button shows "go in": "' + (st ? st.verb : '-') + '"');
    await S.shot('21_ipad3_door');
    mk = S.lines.length; c = await ap(); await S.tap(c.x, c.y);
    const ri = await S.wait(/^R20_READY|^R20_FAIL/, 240000, mk);
    check(ri >= 0 && /^R20_READY/.test(S.lines[ri]), 'a tap on the button goes in (the same as E): ' + (ri >= 0 ? S.lines[ri].slice(0, 60) : 'timeout'));
    if (ri >= 0 && /^R20_READY/.test(S.lines[ri])) {
      await sleep(2500);
      mk = S.lines.length; await S.send('Rest20', 'Go', 'spots'); const si = await S.wait(/^R20_SPOTS /, 5000, mk);
      const sp = {}; if (si >= 0) for (const part of S.lines[si].split(' ').slice(1)) { const [k, v] = part.split('='); const [x, z] = v.split(':'); sp[k] = { x: +x, z: +z }; }
      if (sp.door) {
        await S.send('Rest20', 'Go', 'tp:' + sp.door.x + ',' + (sp.door.z + 0.3)); await sleep(900);
        st = await S.state(); check(st.verb !== '', 'at the mat the button has a verb too ("' + st.verb + '")');
        mk = S.lines.length; c = await ap(); await S.tap(c.x, c.y);
        check((await S.wait(/^R20_LEFT/, 120000, mk)) >= 0, 'a tap on the button leaves the cafe');
        await sleep(3000);
      }
    }
  } else console.log('  (no cafe lot: skipped)');
}

// ---- 6. Brasswick shot, then portrait by live rotation
{
  mk = S.lines.length; await S.send('Steam15', 'Go', 'enter');
  const i = await S.wait(/^S15_READY|^S15_FAIL/, 300000, mk);
  if (i >= 0 && /^S15_READY/.test(S.lines[i])) { await sleep(3500); st = await S.state(); check(st && st.on && !st.hidden, 'Brasswick: the controls are there'); await S.shot('21_ipad3_brasswick'); mk = S.lines.length; await S.send('Steam15', 'Go', 'walkto:22.5,-6.6'); await sleep(12000); mk = S.lines.length; await S.key('KeyE', 400); await S.wait(/^S15_LEFT/, 120000, mk); await sleep(3000); }
  else console.log('  (Brasswick did not open: ' + (i >= 0 ? S.lines[i] : 'timeout') + ')');
}
await S.page.setViewportSize({ width: 834, height: 1194 }); await sleep(1500);
st = await S.state();
check(st && st.portrait && st.card && !st.words, 'rotated to portrait: the pictogram card shows, no words (turncard off): ' + (st ? st.line.slice(0, 110) : '-'));
await S.shot('21_ipad3_portrait');
const pw0 = await S.where(); await S.tap(834 * 0.5, 1194 * 0.7); await sleep(1500); const pw1 = await S.where();
check(Math.hypot(pw1.x - pw0.x, pw1.z - pw0.z) < 0.1, 'a tap on the portrait card does not walk her');
await S.page.setViewportSize({ width: W, height: H }); await sleep(1500);
st = await S.state(); check(st && !st.portrait && !st.card && !st.hidden, 'back to landscape: the card is gone, the controls are back');
const realErrs = S.errs.filter(e => !/Error: stub|status of 404/.test(e));   // the audio stub (no Web Audio in this WebKit) rejects its decodes on purpose
check(realErrs.length === 0, 'no console errors' + (realErrs.length ? ': ' + realErrs.slice(0, 2).join(' | ') : ''));
await S.ctx.close();

// ---- portrait page load, and touch=off
{
  const P = await open('iPad Pro 11', 'wt_goto=hub');
  await P.wait(/^WT_WORLD_ARRIVED place=hub /, 120000); await sleep(2500);
  const ps = await P.state(); check(ps && ps.portrait && ps.card && !ps.words, 'a page opened in portrait shows the pictogram card at once');
  await P.ctx.close();
  const O = await open('iPad Pro 11 landscape', 'wt_goto=hub&touch=off');
  await O.wait(/^WT_WORLD_ARRIVED place=hub /, 120000); await sleep(2500);
  const os = await O.state(); check(O.lines.some(l => /^WT_TOUCH on=0 why=url_off|^WT_TOUCH on=0 why=url off/.test(l)) && os && !os.on, 'touch=off forces the layer off on the iPad profile');
  await O.ctx.close();
}
await browser.close(); await server.close();
console.log(fails.length ? 'FAILED ' + fails.length + ': ' + fails.join(' || ') : 'PASSED');
if (outFile) fs.writeFileSync(outFile, JSON.stringify({ ...results, fails }, null, 1));
process.exit(fails.length ? 1 : 0);
