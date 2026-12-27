// REALKEYS: one short round of every game with real keys, clicks and touches only. The other suites answer through test hooks, which hid the dog club typing fault for weeks.
// Hooks are used ONLY to travel (wt_goto, TestHub walk/go, Rest20/Dog16 tp, Steam15 enter/near, sticker find, gremlin spot) and to read state (where, spots, state, cell). Never to answer, buy, save or open.
//   node Tests/Web/world_realkeys.mjs [--mode desktop|ipad] [--only gig,show,...] [--dir <site>] [--out results.json] [--no-probe] [--shots <dir>]
//   desktop = Chromium 1366x768, mouse and keyboard. ipad = WebKit, "iPad Pro 11 landscape", finger taps (typing goes into the page's own input boxes, as the iPad keyboard does).
// Each part is its own page with its own seeded save, so any part runs alone. --probe (on by default on desktop) presses Tab, Escape, Space, Enter and E on cards and writes what each did.
// NEVER RUN when written (offline). Read a first failure as a harness question until the shot says otherwise.
import { createRequire } from 'node:module';
import path from 'node:path';
import fs from 'node:fs';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const { webkit, chromium, devices } = createRequire(path.join(here, 'package.json'))('playwright');
const project = path.resolve(here, '..', '..'), repo = path.resolve(project, '..');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 ? argv[i + 1] : d; };
const mode = opt('--mode', 'desktop'), ipad = mode === 'ipad';
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'realkeys-shots')));
const outFile = opt('--out', '');
const probing = !ipad && !argv.includes('--no-probe');
const only = opt('--only', '').split(',').filter(Boolean);
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const esc = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

const server = await startServer(dir);
const browser = ipad ? await webkit.launch({ headless: true })
  : await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] });
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 300 };
// WebKit on Windows has no Web Audio: the suites' no-op stub
const initScript = text => {
  try { if (!sessionStorage.getItem('rk_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('rk_seeded', '1'); } } catch (e) {}
  if (typeof window.AudioContext === 'undefined') { const mk = () => new Proxy(function () {}, { get: (t, k) => (k === 'value' ? 1 : (k === Symbol.toPrimitive ? () => 0 : mk())), set: () => true, apply: () => mk(), construct: () => mk() });
    class FakeAC { constructor() { this.sampleRate = 48000; this.state = 'running'; this.currentTime = 0; this.destination = mk(); this.listener = mk(); }
      createBuffer(c, l, sr) { return { length: l, sampleRate: sr, numberOfChannels: c, duration: l / sr, getChannelData: () => new Float32Array(l), copyToChannel() {}, copyFromChannel() {} }; }
      resume() { return Promise.resolve(); } suspend() { return Promise.resolve(); } close() { return Promise.resolve(); } decodeAudioData() { return Promise.reject(new Error('stub')); }
      addEventListener() {} removeEventListener() {} createGain() { return mk(); } createBufferSource() { return mk(); } createPanner() { return mk(); } createBiquadFilter() { return mk(); } createScriptProcessor() { return mk(); } createAnalyser() { return mk(); } createMediaStreamSource() { return mk(); } }
    window.AudioContext = FakeAC; window.webkitAudioContext = FakeAC; }
};

const results = { mode, dir, parts: {}, keys: [] };
let part = '';
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(part + ': ' + msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const note = msg => console.log('  note ' + msg);
class Stop extends Error {}
const need = (ok, msg) => { if (!check(ok, msg)) throw new Stop(msg); return ok; };

// ---------------------------------------------------------------- one page
async function open(query) {
  const ctx = await browser.newContext(ipad ? { ...devices['iPad Pro 11 landscape'] } : { viewport: { width: 1366, height: 768 } });
  await ctx.addInitScript(initScript, JSON.stringify(seed));
  const page = await ctx.newPage();
  const S = { ctx, page, lines: [], errs: [], K: 1 };
  page.on('console', m => { S.lines.push(m.text().trim()); if (m.type() === 'error') S.errs.push(m.text()); });
  page.on('pageerror', e => S.errs.push(String(e)));
  S.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; for (;;) { for (let i = from; i < S.lines.length; i++) if (re.test(S.lines[i])) return i; if (Date.now() > end) return -1; await sleep(60); } };
  S.line = async (re, ms, from = 0) => { const i = await S.wait(re, ms, from); return i < 0 ? null : S.lines[i]; };
  S.last = (re, from = 0) => { for (let i = S.lines.length - 1; i >= from; i--) if (re.test(S.lines[i])) return S.lines[i]; return null; };
  S.send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
  S.save = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
  S.shot = name => page.screenshot({ path: path.join(shots, `${mode}_${part}_${name}.png`) }).catch(() => {});

  // ---- real input. x,y in the game's canvas pixels (what the log lines give)
  S.click = async (x, y) => {
    // the canvas's backing size can change while she plays (the game lowers it on a slow machine), so the scale is read at each press
    S.K = await page.evaluate(() => { const c = document.getElementById('unity-canvas'); return c.getBoundingClientRect().width / c.width; });
    if (ipad) await page.touchscreen.tap(x * S.K, y * S.K);
    else { await page.mouse.move(x * S.K, y * S.K); await sleep(120); await page.mouse.down(); await sleep(90); await page.mouse.up(); }
  };
  S.tapCss = async (x, y) => { if (ipad) await page.touchscreen.tap(x, y); else await page.mouse.click(x, y); };
  S.key = async (k, after = 200) => { if (k.includes('+')) await page.keyboard.press(k, { delay: 110 }); else { await page.keyboard.down(k); await sleep(110); await page.keyboard.up(k); } await sleep(after); };
  S.touchState = async () => { const m = S.lines.length; await S.send('WorldGame', 'TestTouch', 'state'); const l = await S.line(/^WT_TOUCH state /, 4000, m); if (!l) return null; const r = / btnRect=([\d.,-]+)/.exec(l); return { line: l, btn: r ? r[1].split(',').map(Number) : null }; };
  /** The E key on a desktop, the round action button on the iPad. */
  S.act = async (after = 500) => {
    if (!ipad) return S.key('e', after);
    const t = await S.touchState(); need(!!(t && t.btn && t.btn.length === 4), 'the action button is on screen');
    await page.touchscreen.tap(t.btn[0] + t.btn[2] / 2, t.btn[1] + t.btn[3] / 2); await sleep(after);
  };
  /** A held finger (WebKit has no Touch constructor: the plain events with touch lists that world_touch uses). */
  S.finger = (type, x, y) => page.evaluate(([type, x, y]) => {
    const c = document.getElementById('unity-canvas');
    const t = { identifier: 7, target: c, clientX: x, clientY: y, pageX: x, pageY: y, screenX: x, screenY: y, radiusX: 8, radiusY: 8, rotationAngle: 0, force: 1 };
    const list = type === 'end' ? [] : [t];
    const e = new Event('touch' + type, { bubbles: true, cancelable: true });
    Object.defineProperties(e, { touches: { value: list }, targetTouches: { value: list }, changedTouches: { value: [t] } });
    c.dispatchEvent(e);
  }, [type, x, y]);

  // ---- cards (WT_WORLD_BUTTONS label:x:y|...)
  const parse = l => l.slice('WT_WORLD_BUTTONS '.length).split('|').filter(Boolean).map(s => { const f = s.split(':'); const y = +f.pop(), x = +f.pop(); return { label: f.join(':'), x, y }; });
  S.norm = s => String(s).replace(/[_\s]+/g, ' ').trim().toLowerCase();
  /** The buttons as logged after line `from` (they are logged again every fraction of a second while a card is up). */
  S.card = async (from = S.lines.length, ms = 2500) => { const i = await S.wait(/^WT_WORLD_BUTTONS /, ms, from); if (i < 0) return null; await sleep(250); return parse(S.last(/^WT_WORLD_BUTTONS /, i)); };
  S.find = (card, re) => card && card.find(b => re.test(S.norm(b.label)));
  S.press = async (re, what, ms = 8000) => {
    const end = Date.now() + ms; let c = null, b = null;
    while (Date.now() < end && !b) { c = await S.card(S.lines.length, 1500); b = S.find(c, re); }
    need(!!b, `the card has ${what || re} (${c ? c.map(x => x.label).join(' / ') : 'no card'})`);
    await S.click(b.x, b.y); await sleep(350); return b;
  };

  // ---- the page's own input boxes (touch)
  S.boxes = () => page.evaluate(() => [...document.querySelectorAll('input.wt-line')].filter(t => t.style.display !== 'none').map(t => { const r = t.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2, value: t.value }; }));
  S.area = () => page.evaluate(() => { const t = document.getElementById('wt-writing-box'); if (!t || t.style.display === 'none') return null; const r = t.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2, value: t.value, focused: document.activeElement === t }; });
  /** Puts `text` into the answer box in play (tap it first on the iPad; a desktop box already has the focus) without sending it. */
  S.typeIn = async (text) => {
    if (ipad) {
      let b = []; for (let n = 0; n < 40 && !b.length; n++) { await sleep(200); b = await S.boxes(); }
      need(b.length >= 1, 'a page input lies over the answer box (without one the iPad raises no keyboard)');
      await page.touchscreen.tap(b[0].x, b[0].y); await sleep(350);
    }
    await page.keyboard.press('Control+A'); await page.keyboard.type(text, { delay: 45 }); await sleep(150);
  };

  await page.goto(server.url + '?wt_test=1' + (query ? '&' + query : ''), { waitUntil: 'load' });
  need((await S.wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  S.K = await page.evaluate(() => { const c = document.getElementById('unity-canvas'); return c.getBoundingClientRect().width / c.width; });
  S.W = await page.evaluate(() => window.innerWidth); S.H = await page.evaluate(() => window.innerHeight);
  await sleep(2500);
  return S;
}

// ---------------------------------------------------------------- what one key does on the card in play
const NOISE = /TARGETS|BUTTONS|_ROUTE|WT_CAM|_WHERE|_POS\b|WT_MEM|WT_FPS|WT_PLAYTIME|WT_TOUCH|^S15_POS/;
async function probe(S, card, key, expect) {
  const m = S.lines.length;
  await S.key(key, 900);
  const after = await S.card(S.lines.length, 1200);
  const said = S.lines.slice(m).filter(l => /^(WT_|D16_|R20_|S15)/.test(l) && !NOISE.test(l)).slice(0, 4).map(l => l.slice(0, 90));
  const rec = { part, card, key, open: !!after, buttons: after ? after.map(b => b.label).join(' / ') : '', said };
  results.keys.push(rec);
  console.log(`  key  [${card}] ${key}: ${after ? 'card up (' + rec.buttons + ')' : 'no card'}${said.length ? ' | ' + said.join(' ; ') : ''}`);
  if (expect === 'open') check(!!after, `${key} on ${card} leaves the card up`);
  return rec;
}

// ---------------------------------------------------------------- walking by the game's own targets (a click or a tap, as she does)
const inside = (S, x, y) => x * S.K > 50 && x * S.K < S.W - 50 && y * S.K > 90 && y * S.K < S.H - 90;
async function goTo(S, name, done, ms = 60000) {
  const m = S.lines.length, end = Date.now() + ms;
  while (Date.now() < end) {
    const hit = await S.wait(done, 200, m); if (hit >= 0) return S.lines[hit];
    // the way there can pass her own front door, whose card stops the walk: say no and walk on, as she would
    const door = await S.card(S.lines.length, 300);
    if (S.find(door, /^go in$/)) { const no = S.find(door, /^not now$/); if (no) { await S.click(no.x, no.y); await sleep(700); continue; } }
    const t = S.last(/^WT_WORLD_TARGETS/), r = S.last(/^WT_WORLD_ROUTE/);
    let p = t && new RegExp(' ' + name + '=(-?\\d+):(-?\\d+)').exec(t);
    if (!p || !inside(S, +p[1], +p[2])) p = r && new RegExp(' click_' + name + '=(-?\\d+):(-?\\d+)').exec(r);
    if (p && inside(S, +p[1], +p[2])) { await S.click(+p[1], +p[2]); const h = await S.wait(done, 5000, m); if (h >= 0) return S.lines[h]; }
    else await sleep(500);
  }
  return null;
}

// ---------------------------------------------------------------- songs (a gig, the show, a battle): spelling words and math
const answerOf = l => { const r = /answer=([0-9./ -]+?)(?: right=| builder=| kind=|\s*$)/.exec(l.trim()); return r ? r[1].replace(/[^0-9./ -]/g, '').trim() : null; };
// BUILD37: a card moves up about a second after it appears, and the keys are read where they came to rest: the newest line, unchanged for 1.2 s
async function settled(S, re, from, ms = 6000) {
  const end = Date.now() + ms; let last = S.last(re, from), since = Date.now();
  while (Date.now() < end) { await sleep(100); const l = S.last(re, from); if (l !== last) { last = l; since = Date.now(); } else if (l && Date.now() - since >= 1200) break; }
  return last;
}
async function mathAnswer(S, hit) {
  const l = S.lines[hit], right = +((/ right=(-?\d+)/.exec(l) || [])[1] ?? -1), ans = answerOf(l);
  await sleep(900);
  if (right >= 0) {
    const c = (await S.wait(/^WT_CHOICES pos=/, 3000, hit)) >= 0 ? await settled(S, /^WT_CHOICES pos=/, hit) : null;
    if (c) { const pts = [...c.matchAll(/(\d+):(\d+)/g)].map(x => [+x[1], +x[2]]); need(pts.length > right, 'the right choice is on screen'); await S.click(pts[right][0], pts[right][1]); return; }
  }
  need(ans !== null, 'the log gives the answer: ' + l);
  if (/mode=truck kind=build/.test(l)) {
    const sp = await S.line(/^WT_TRUCK_SPOTS /, 4000, hit);
    const pts = sp ? [...sp.matchAll(/\d+,\d+=(-?[\d.]+):(-?[\d.]+)/g)].map(x => [+x[1], +x[2]]) : [], load = sp && /load=(-?[\d.]+):(-?[\d.]+)/.exec(sp);
    if (pts.length && load) { for (const p of pts) for (let n = 0; n < +ans; n++) { await S.click(p[0], p[1]); await sleep(80); } await S.click(+load[1], +load[2]); return; }
  }
  if (ipad) {   // the pad's own keys by finger
    need((await S.wait(/^WT_KEYPAD pos=/, 3000, hit)) >= 0, 'the number pad is logged'); await sleep(400); const k = await settled(S, /^WT_KEYPAD pos=/, hit);   // the newest: where the keys came to rest
    const keys = {}; for (const x of k.slice('WT_KEYPAD pos='.length).split(',')) { const [n, px, py] = x.split(':'); keys[n] = [+px, +py]; }
    for (const ch of ans) { const n = ch === ' ' ? 'and' : ch === '.' ? 'dot' : ch === '/' ? 'frac' : ch; need(!!keys[n], 'the pad has the key ' + n); await S.click(keys[n][0], keys[n][1]); await sleep(180); }
    need(!!keys.go, 'the pad has its go key'); await S.click(keys.go[0], keys.go[1]);
  } else { await page_type(S, ans); await S.key('Enter', 100); }
}
const page_type = (S, t) => S.page.keyboard.type(t, { delay: 60 });
const caps = w => w.charAt(0).toUpperCase() + w.slice(1);

/** Plays until `done`. Spelling: song 1 gets one wrong try with an e, a space, a capital, an apostrophe and a digit; song 2 the right word with a capital and spaces round it (it must grade clean). */
async function songs(S, done, from, o = {}) {
  let m = from, n = 0, words = 0;
  // keys tried during math songs only (a choice is clicked afterwards whatever they did; on a typed pad only Escape, the others would change the answer or move the focus off the pad)
  const probes = o.probes ? ['Escape', 'e', 'Space', 'Enter', 'Tab'] : [];
  for (let guard = 0; guard < 30; guard++) {
    const end = Date.now() + 30000; let song = -1, math = -1;
    while (Date.now() < end) {
      if (S.lines.slice(m).some(l => done.test(l))) return { songs: n, words };
      song = await S.wait(/^WT_SONG i=\d+ word=/, 1, m); math = await S.wait(/^WT_MATH mode=/, 1, m);
      if (math >= 0 || (song >= 0 && (await S.wait(/^WT_MATH mode=/, 2500, m)) < 0)) { math = await S.wait(/^WT_MATH mode=/, 1, m); break; }
      const nx = S.last(/^WT_NEXT pos=/, m); if (nx) { const p = /(\d+):(\d+)/.exec(nx); if (p) { await S.click(+p[1], +p[2]); m = S.lines.length; } }
      await sleep(150);
    }
    need(song >= 0 || math >= 0, `song ${n + 1} comes (or the end)`);
    const at = Math.max(song, math);
    if (!ipad && probes.length && math >= 0 && (probes[0] === 'Escape' || / right=\d/.test(S.lines[math]))) {   // what a key does in the middle of a song
      const k = probes.shift(); const mk = S.lines.length; await S.key(k, 700);
      const said = S.lines.slice(mk).filter(l => /^WT_/.test(l) && !NOISE.test(l)).slice(0, 3);
      results.keys.push({ part, card: 'a song in play', key: k, open: !S.lines.slice(mk).some(l => done.test(l)), buttons: '', said }); console.log(`  key  [a song] ${k}: ${said.join(' ; ') || 'nothing logged'}`);
    }
    // a probe's Enter (or Space) can answer a choice song outright: then there is nothing left to answer
    const answered = await S.wait(/^WT_SONG_RESULT/, 1, at + 1);
    if (answered >= 0) { n++; m = answered + 1; if (o.stopAfter && n >= o.stopAfter) return { songs: n, words }; continue; }
    const before = S.lines.length;
    if (math >= 0) await mathAnswer(S, math);
    else {
      const word = /word=(.+)$/.exec(S.lines[song])[1]; words++;
      await sleep(900);
      if (words === 1) {
        await S.typeIn("It's 3 Eggs"); await page_key_enter(S); await sleep(1600);
        check(!S.lines.slice(before).some(l => /^WT_SONG_RESULT .*kind=clean/.test(l)), 'a wrong try with e, space, capital, apostrophe and digit is taken as one wrong try');
        await S.typeIn(word);
      } else await S.typeIn(words === 2 ? ' ' + caps(word) + ' ' : word);
      await page_key_enter(S);
    }
    const r = await S.wait(/^WT_SONG_RESULT|^WT_GREM13 hit |^WT_GREM13 boss|^WT_GREM13 battle end|^WT_SHOW_DONE|^WT_GIG_DONE/, 12000, before);
    if (r < 0) { await S.shot('stuck'); need(false, `song ${n + 1}: the answer was taken (${S.lines[at]})`); }
    if (math < 0 && words === 2) check(/kind=clean/.test(S.lines[r]), 'the right word typed with a capital and spaces grades clean: ' + S.lines[r]);
    n++; m = done.test(S.lines[r]) ? r : r + 1;   // the line that ends it can be the one that answered the wait (a probe's Space had already answered the last song)
    if (o.stopAfter && n >= o.stopAfter) return { songs: n, words };
  }
  return { songs: n, words };
}
const page_key_enter = S => S.key('Enter', 150);

async function offerGig(S, crewName, wanted) {
  const talk = await goTo(S, crewName, new RegExp('^WT_WORLD_TALK crew=Crew_' + crewName.slice(4) + ' '));
  need(!!talk, `she walks to ${crewName} and the talk card opens`);
  await sleep(700);
  const modeNow = () => { const t = S.last(/^WT_WORLD_TARGETS/); const r = t && new RegExp(' ' + crewName + '=-?\\d+:-?\\d+;(\\w*)').exec(t); return r ? r[1] : ''; };
  for (let g = 0; g < 10; g++) {
    await sleep(600);
    if (wanted.includes(modeNow())) return modeNow();
    await S.press(/^another gig$/, 'another gig');
  }
  return null;
}

// ---------------------------------------------------------------- the parts
const PARTS = {
  async gig() {
    const S = await open('wt_goto=coffee');
    let m = null;
    for (const c of ['crew2', 'crew1', 'crew3']) { m = await offerGig(S, c, ['slots', 'vowels', 'studio']); if (m) break; const card = await S.card(); const no = S.find(card, /^not now$/); if (no) { await S.click(no.x, no.y); await sleep(600); const ok = S.find(await S.card(), /^ok$/); if (ok) await S.click(ok.x, ok.y); await sleep(600); } }
    need(!!m, 'a crew member offers a typed spelling gig');
    if (probing) { await probe(S, 'the talk card', 'Tab', 'open'); await probe(S, 'the talk card', 'Shift+Tab', 'open'); }
    const mk = S.lines.length;
    if (ipad) await S.press(/^play$/, 'play'); else { await S.key('Enter', 300); }
    need((await S.wait(/^WT_GIG_START .*mode=(slots|vowels|studio)/, 8000, mk)) >= 0, (ipad ? 'a tap on play' : 'Enter on play') + ' starts the gig');
    const r = await songs(S, /^WT_GIG_DONE/, mk, { probes: probing });
    check((await S.wait(/^WT_GIG_DONE/, 15000, mk)) >= 0, `the gig ends (${r.songs} songs)`);
    return S;
  },

  async soundcheck() {
    const S = await open('wt_goto=coffee');
    const m = await offerGig(S, 'crew3', ['soundcheck']);
    need(!!m, 'crew 3 offers soundcheck (GigPlan: coffee deals it to the third crew member)');
    if (probing) await probe(S, 'the talk card', 'Escape');   // closes; then she asks again
    if (probing) need(!!(await offerGig(S, 'crew3', ['soundcheck'])), 'after Escape she can talk again');
    const mk = S.lines.length; await S.press(/^play$/, 'play');
    need((await S.wait(/^WT_GIG_START .*mode=soundcheck/, 8000, mk)) >= 0, 'soundcheck starts');
    await songs(S, /^WT_GIG_DONE/, mk, { probes: probing });
    check((await S.wait(/^WT_GIG_DONE/, 15000, mk)) >= 0, 'soundcheck ends');
    return S;
  },

  async show() {
    const S = await open('wt_goto=coffee');
    need(!!(await goTo(S, 'stage', /^WT_WORLD_STAGE_OFFER/)), 'she walks to the stage and the crowd asks');
    await sleep(800);
    if (probing) { await probe(S, 'the stage offer', 'Tab', 'open'); await probe(S, 'the stage offer', 'Shift+Tab', 'open'); }
    const mk = S.lines.length;
    if (ipad) await S.press(/^play the show$/, 'play the show'); else await S.key('e', 300);
    need((await S.wait(/^WT_SHOW_START/, 15000, mk)) >= 0, (ipad ? 'a tap on' : 'E on') + ' play the show starts it');
    const r = await songs(S, /^WT_SHOW_DONE/, mk, { probes: probing });
    check((await S.wait(/^WT_SHOW_DONE/, 20000, mk)) >= 0, `the show ends (${r.songs} songs)`);
    return S;
  },

  async scientist() {
    const S = await open('wt_goto=hub&wt_subjects=1&wt_subj_kinds=1');
    need((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(2500);
    const lots = await S.line(/^WT_SUBJ_LOTS/, 20000); const lm = lots && / science=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):/.exec(lots); need(!!lm, 'the science lot is there');
    await S.send('WorldGame', 'TestHub', `walk:${lm[3]}:${+lm[4] - 3}`);   // travel
    let talked = false;
    for (let t = 0; t < 30 && !talked; t++) {
      await sleep(1000);
      await S.send('Cam37Hook', 'Cmd', 'home'); await sleep(800);   // BUILD37: the walk turns the view; a point read with the scientist behind the lens is a mirrored one
      const p = / science=(-?\d+):(-?\d+):on/.exec(S.last(/^WT_SUBJ_TARGETS/) || ''); if (!p) continue;
      const mk = S.lines.length; await S.click(+p[1], +p[2]);
      talked = (await S.wait(/^WT_SUBJ_TALK subject=science open=true/, 12000, mk)) >= 0;
    }
    need(talked, 'the scientist\'s card opens');
    await sleep(700);
    if (probing) await probe(S, "the scientist's card", 'Tab', 'open');
    if (probing) await probe(S, "the scientist's card", 'Shift+Tab', 'open');
    let mark = S.lines.length; await S.press(/^let.?s go$/, "let's go");
    const keys = probing ? ['Escape', 'Space', 'e', 'Enter'] : [];
    let asked = 0, typed = 0;
    for (let guard = 0; guard < 16; guard++) {
      const qi = await S.wait(/^WT_SUBJ_Q |^WT_SUBJ_DONE/, 25000, mark); need(qi >= 0, 'the next question, or the end');
      if (/^WT_SUBJ_DONE/.test(S.lines[qi])) break;
      const q = S.lines[qi]; mark = qi + 1; asked++; await sleep(1100);
      const get = k => { const r = new RegExp(` ${k}=(\\S+)`).exec(q); return r ? r[1] : null; };
      const kind = get('kind');
      const pos = () => S.last(/^WT_SUBJ_POS/, qi) || '';
      const spot = async name => { for (let n = 0; n < 20; n++) { const r = new RegExp(` ${name}=(\\d+):(\\d+)`).exec(pos()); if (r) return r; await sleep(150); } need(false, 'on screen: ' + name); };
      const pick = async i => { if (ipad) { const r = await spot('o' + i); await S.click(+r[1], +r[2]); await sleep(500); } else await S.key(String(i + 1), 500); };
      if (kind === 'fill_in') {
        const answer = get('answer').replace(/_/g, ' '); typed++;
        await S.typeIn("Bellatrix's 2 big ears"); await S.key('Enter', 900);
        check(S.lines.slice(qi).some(l => /^WT_SUBJ_PICK typed=/.test(l)), 'a typed wrong answer with e, spaces, a capital, an apostrophe and a digit is sent: ' + (S.last(/^WT_SUBJ_PICK typed=/, qi) || 'nothing'));
        if (!S.lines.slice(qi).some(l => /^WT_SUBJ_RESULT/.test(l))) { await S.typeIn(caps(answer)); await S.key('Enter', 600); }
      } else {
        if (keys.length) { const k = keys.shift(); await probe(S, `a ${kind} question`, k); if (S.lines.slice(qi).some(l => /^WT_SUBJ_RESULT/.test(l))) note(k + ' answered the question'); }
        if (!S.lines.slice(qi).some(l => /^WT_SUBJ_RESULT/.test(l))) {
          if (kind === 'choice') await pick(+get('right'));
          else if (kind === 'true_false_reason') { const v = get('value') === 'true'; if (S.lines.slice(qi).some(l => new RegExp(`^WT_SUBJ_PICK value=${!v}`).test(l))) { const r = await spot(v ? 't' : 'f'); await S.click(+r[1], +r[2]); await sleep(600); } if (!S.lines.slice(qi).some(l => /^WT_SUBJ_PICK value=/.test(l))) { if (ipad) { const r = await spot(v ? 't' : 'f'); await S.click(+r[1], +r[2]); await sleep(600); } else await S.key(v ? '1' : '2', 600); } await pick(+get('right')); }   // a probe's Space may already have chosen true or false
          else for (let go = 0; go < 2 && !S.lines.slice(qi).some(l => /^WT_SUBJ_RESULT/.test(l)); go++) { for (const i of get('seq').split(',')) await pick(+i); await sleep(900); }   // a probe's Space takes the focused step as her first pick: the cards go back and she orders them again
        }
      }
      check((await S.wait(/^WT_SUBJ_RESULT/, 8000, qi)) >= 0, `a ${kind} question is answered`);
      await sleep(1000);
      const nx = S.last(/^WT_NEXT /, qi), p = nx && /(\d+):(\d+)/.exec(nx);
      if (p) await S.click(+p[1], +p[2]); else await S.key('Enter', 300);
    }
    check((await S.wait(/^WT_SUBJ_DONE/, 10000)) >= 0, `the round ends (${asked} questions, ${typed} typed)`);
    return S;
  },

  async notebook() {
    const S = await open('wt_goto=notebook');
    need((await S.wait(/^WT_NOTE_VIEW view=pick/, 90000)) >= 0, 'the notebook opens'); await sleep(1500);
    const btn = async (name, then, ms = 8000) => {
      const m0 = S.lines.length; await S.send('NotebookDesk', 'TestNotebook', 'where');   // read where the buttons are
      const l = await S.line(/^WT_NOTE_BUTTONS/, 4000, m0); const r = l && new RegExp(`(?:^WT_NOTE_BUTTONS |\\|)${esc(name)}:(-?\\d+):(-?\\d+)`).exec(l);
      need(!!r, `"${name}" is on screen`);
      const mk = S.lines.length; await S.click(+r[1], +r[2]); if (then) need((await S.wait(then, ms, mk)) >= 0, `"${name}" does its job`); await sleep(700);
    };
    await btn('Tab_short', /^WT_NOTE_VIEW view=pick/);
    await btn('Prompt_wr.short.003', /^WT_NOTE_VIEW view=(plan|write)/);
    if (/view=plan/.test(S.last(/^WT_NOTE_VIEW/))) await btn('Start', /^WT_NOTE_VIEW view=write/);
    let a = null; for (let n = 0; n < 20 && !a; n++) { await sleep(300); a = await S.area(); }
    need(!!a, 'the writing box is there');
    await S.tapCss(a.x, a.y); await sleep(500);
    const text = "We've seen 3 red Elephants. Each one had big ears and a long nose. My dog Eve barked at them 12 times! I didn't want to leave the zoo, so we stayed until the gates closed at 5.";
    await S.page.keyboard.type(text, { delay: 14 }); await sleep(600);
    a = await S.area(); check(a && a.value === text, 'every character typed is in the box (e, spaces, capitals, apostrophes, digits): ' + (a && a.value !== text ? JSON.stringify(a.value) : 'same'));
    if (probing) for (const k of ['Escape', 'Tab']) {
      const m = S.lines.length; await S.key(k, 700); const b = await S.area();
      const said = S.lines.slice(m).filter(l => /^WT_NOTE/.test(l) && !/BUTTONS/.test(l));
      results.keys.push({ part, card: 'the writing box', key: k, open: !!b, buttons: b ? (b.focused ? 'box still focused' : 'box lost the focus') : 'box gone', said });
      console.log(`  key  [writing box] ${k}: ${b ? (b.focused ? 'still focused' : 'focus left the box') : 'box gone'} ${said.join(' ; ')}`);
      check(!!b && b.value === text, k + ' in the box loses none of her words');
    }
    check((await S.wait(/^WT_NOTE_AUTOSAVE .*kept=true/, 20000)) >= 0, 'it is saved: ' + (S.last(/^WT_NOTE_AUTOSAVE/) || 'no save'));
    await btn('CheckWork', /^WT_NOTE_VIEW view=check/);
    await btn('Tick1'); await btn('Tick2');
    await btn('Finish', /^WT_NOTE_FINISH/);
    note(S.last(/^WT_NOTE_FINISH/));
    check(JSON.stringify(await S.save()).includes('Elephants'), 'her writing is in the save');
    return S;
  },

  async cafe() {
    const S = await open('wt_goto=hub');
    need((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(2500);
    const go = c => S.send('Rest20', 'Go', c);
    const lot = await S.line(/^R20_LOT at=/, 20000); const d = lot && /stand=(-?[\d.]+):(-?[\d.]+)/.exec(lot); need(!!d, 'the cafe lot is there');
    await go('tp:' + d[1] + ',' + d[2]); await sleep(900);
    let mk = S.lines.length; await S.act();
    need((await S.wait(/^R20_READY/, 240000, mk)) >= 0, 'at the door the room opens'); await sleep(2000);
    mk = S.lines.length; await go('spots'); const sl = await S.line(/^R20_SPOTS /, 5000, mk); need(!!sl, 'the spots');
    const sp = {}; for (const p of sl.split(' ').slice(1)) { const [k, v] = p.split('='); const [x, z] = v.split(':'); sp[k] = [x, z]; }
    const tp = async k => { await go('tp:' + sp[k][0] + ',' + sp[k][1]); await sleep(600); };
    const state = async () => { const m = S.lines.length; await go('state'); const l = await S.line(/^R20_STATE /, 4000, m); const f = {}; for (const p of (l || '').split(' ').slice(1)) { const [k, v] = p.split('='); f[k] = v; } return f; };
    await tp('open'); mk = S.lines.length; await S.act();
    need((await state()).dialog === '1', 'the shift card opens at the sign');
    if (probing) { await probe(S, 'the shift card', 'Tab', 'open'); await probe(S, 'the shift card', 'Escape'); if ((await state()).dialog !== '1') { await S.act(); } }
    await S.press(/^calm$/, 'Calm');
    need((await S.wait(/^R20_SHIFT_START/, 8000, mk)) >= 0, 'a calm shift starts');
    const keys = probing ? ['Escape', 'Space', 'e', 'Enter'] : [];
    const end = Date.now() + 150000; const norm = x => x.replace(/[_\/ ]/g, '');
    while (Date.now() < end && !S.lines.slice(mk).some(l => /^R20_SHIFT_DONE/.test(l))) {
      const st = await state();
      if (st.dialog === '1') {
        let card = await S.card(); if (!card) continue;
        const q = S.last(/^R20_Q /, mk), right = q && norm((/label=(\S+)/.exec(q) || [])[1] || ''), isQ = right && card.some(b => norm(b.label) === right);
        if (isQ) {
          if (keys.length) { const k = keys.shift(); await probe(S, 'a cafe question', k); if ((await state()).dialog !== '1') continue; card = await S.card(); if (!card) continue; }
          const b = card.find(x => norm(x.label) === right) || card.find(x => x.label !== 'Hint'); await S.click(b.x, b.y);
        } else await S.click(card[0].x, card[0].y);
        await sleep(500); continue;
      }
      const c = S.last(/^R20_CUSTOMER /, mk), tbl = c ? /table=(\d+)/.exec(c)[1] : '0';
      const where = st.s === 'AwaitOrder' || st.s === 'AwaitServe' ? 't' + tbl : st.s === 'AwaitCook' ? 'cook' : st.s === 'AwaitTill' ? 'till' : null;
      if (!where) { await sleep(400); continue; }
      await tp(where); await S.act();
    }
    check(S.lines.slice(mk).some(l => /^R20_SHIFT_DONE/.test(l)), 'the shift ends: ' + (S.last(/^R20_SHIFT_DONE/, mk) || 'not ended'));
    const card = await S.card(); const ok = S.find(card, /^ok$/); if (ok) await S.click(ok.x, ok.y);
    return S;
  },

  async dogclub() {
    const data = JSON.parse(fs.readFileSync(path.join(project, 'Assets', 'World', 'Dog16', 'Data', 'dog16_scratch.json'), 'utf8'));
    const byId = new Map(data.items.map(x => [x.id, x]));
    const S = await open('wt_goto=hub');
    need((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(2500);
    const go = c => S.send('Dog16', 'Go', c);
    const lot = await S.line(/^D16_LOT at=/, 20000); const d = lot && /stand=(-?[\d.]+):(-?[\d.]+)/.exec(lot); need(!!d, 'the club booth is there');
    await go('tp:' + d[1] + ',' + d[2]); await sleep(900);
    let mk = S.lines.length; await S.act();
    need((await S.wait(/^D16_READY/, 240000, mk)) >= 0, 'at the door the club opens'); await sleep(2000);
    mk = S.lines.length; await go('spots'); const sl = await S.line(/^D16_SPOTS /, 5000, mk); const ld = sl && / leader=(-?[\d.]+)[:,](-?[\d.]+)/.exec(sl); need(!!ld, 'the leader\'s spot: ' + sl);
    await go('tp:' + ld[1] + ',' + ld[2]); await sleep(700);
    await S.act(700);
    if (probing) { await probe(S, 'the practice card', 'Tab', 'open'); await probe(S, 'the practice card', 'Shift+Tab', 'open'); }
    await S.press(/^practice$/, 'Practice'); await S.press(/^junior$/, 'Junior');
    mk = S.lines.length; await S.press(/^mixed/, 'Mixed');
    need((await S.wait(/^D16_ROUND_START/, 8000, mk)) >= 0, 'a practice round starts');
    const keys = probing ? ['Escape', 'Space', 'e', 'Enter', 'Tab'] : [];
    let from = mk, typed = 0, seen = 0;
    for (let i = 0; i < 20; i++) {
      const ii = await S.wait(new RegExp('^D16_ITEM |^D16_ROUND_DONE'), 15000, from); need(ii >= 0, 'the next item, or the end');
      if (/^D16_ROUND_DONE/.test(S.lines[ii])) break;
      from = ii + 1; seen++; await sleep(600);
      const id = /id=(\S+)/.exec(S.lines[ii])[1], q = byId.get(id); need(!!q, 'the item is in the data file: ' + id);
      const answered = () => S.lines.slice(ii).some(l => /^D16_CHECK .* ok=1/.test(l));
      const press = async text => { const want = S.norm(text); const card = await S.card(); const b = card && card.find(x => S.norm(x.label) === want); if (b) { await S.click(b.x, b.y); await sleep(450); return true; } return false; };
      if (q.kind === 'fill_in') {
        const ans = q.answer[0]; typed++;
        const send = async text => {
          if (ipad) await S.typeIn(text);
          else await S.page.keyboard.type(text, { delay: 45 });   // the card starts an empty answer each time it is shown
          await sleep(300);
        };
        if (typed === 1) {
          const m2 = S.lines.length;
          await send("Eve's 2 big ears");
          check(!S.lines.slice(m2).some(l => /^D16_CHECK/.test(l)), 'typing e, spaces, a capital, an apostrophe and a digit presses nothing on the card');
          await S.shot('typed'); await S.key('Enter', 800);
          check(S.lines.slice(m2).some(l => /^D16_CHECK kind=fill_in ok=0/.test(l)), 'Enter sends it and it is graded wrong');
          if (probing) for (const k of ['Escape', 'Tab']) await probe(S, 'a typed item', k, 'open');
        }
        await send(caps(ans)); await S.key('Enter', 800);
        check(answered(), 'the typed answer "' + caps(ans) + '" is taken as right');
      } else {
        if (keys.length) { const k = keys.shift(); await probe(S, `a ${q.kind} item`, k); }
        for (let n = 0; n < 3 && !answered(); n++) {
          if (q.kind === 'choice') await press(q.answer);
          else if (q.kind === 'match') for (const p of q.answer) await press(p.right);
          else for (const step of q.answer) await press(step);
          await sleep(300);
        }
        check(answered(), `a ${q.kind} item is answered through its buttons`);
      }
      await S.press(/^next$/, 'Next');
    }
    check((await S.wait(/^D16_ROUND_DONE/, 10000, mk)) >= 0, `the round ends (${seen} items, ${typed} typed): ` + (S.last(/^D16_ROUND_DONE/, mk) || ''));
    return S;
  },

  async station() { return brasswick('dispatch', 'S15D', 6); },
  async gear() { return brasswick('gear', 'S15G', 6); },

  async airship() {
    const S = await enterBrasswick();
    const go = c => S.send('Steam15', 'Go', c);
    need((await S.wait(/^S15A_READY /, 30000)) >= 0, 'the airship run is built');
    await go('airship:near'); await sleep(900);
    let mk = S.lines.length; await S.act(700);
    need((await S.wait(/^S15A_START_CARD/, 6000, mk)) >= 0, 'at the chart board the start card opens');
    if (probing) { await probe(S, 'the flight card', 'Tab', 'open'); await probe(S, 'the flight card', 'Shift+Tab', 'open'); }
    mk = S.lines.length; await S.press(/calm/, 'calm');
    need((await S.wait(/^S15A_FLIGHT_START/, 8000, mk)) >= 0, 'the flight starts');
    const lat = async () => { const m = S.lines.length; await go('airship:flight'); const l = await S.line(/S15A_FLIGHT flying=|FLIGHT flying=/, 4000, m); const r = l && / lat=(-?[\d.]+)/.exec(l); return r ? +r[1] : NaN; };   // read only
    await sleep(2000); const l0 = await lat();
    const hold = async side => {
      if (ipad) { const x = side < 0 ? S.W * 0.15 : S.W * 0.85; await S.finger('start', x, S.H * 0.45); await sleep(1800); const v = await lat(); await S.finger('end', x, S.H * 0.45); return v; }
      const k = side < 0 ? 'ArrowLeft' : 'd'; await S.page.keyboard.down(k); await sleep(1800); const v = await lat(); await S.page.keyboard.up(k); return v;
    };
    const l1 = await hold(-1); check(l1 < l0 - 0.3, `${ipad ? 'a finger held on the left' : 'the left arrow'} steers left (${l0} to ${l1})`);
    const l2 = await hold(1); check(l2 > l1 + 0.3, `${ipad ? 'a finger held on the right' : 'the D key'} steers right (${l1} to ${l2})`);
    need((await S.wait(/^S15A_FLIGHT_END/, 90000, mk)) >= 0, 'the flight ends by itself'); await sleep(1500);
    note(S.last(/^S15A_FLIGHT_END/, mk));
    const card = await S.card(); need(!!card, 'the landing card'); await S.click(card[0].x, card[0].y);
    await rounds(S, 'S15A', 5, mk);
    return S;
  },

  async boutique() {
    const S = await open('wt_goto=boutique');
    need((await S.wait(/^WT_BOUTIQUE_SPOTS /, 90000)) >= 0, 'she is in the boutique'); await sleep(2000);
    const spot = () => / mirror=(-?\d+):(-?\d+);d=([\d.]+)/.exec(S.last(/^WT_BOUTIQUE_TARGETS/) || '');
    let mk = S.lines.length;
    if (ipad) { const p = spot(); need(!!p, 'the mirror is on screen'); await S.click(+p[1], +p[2]); }
    else {
      await S.page.keyboard.down('ArrowUp'); for (let n = 0; n < 150; n++) { const p = spot(); if (p && +p[3] <= 2.4) break; await sleep(100); } await S.page.keyboard.up('ArrowUp'); await sleep(200);
      mk = S.lines.length; await S.key('e', 500);
    }
    need((await S.wait(/^WT_BOUTIQUE_OPEN/, 20000, mk)) >= 0, 'the store opens at the mirror'); await sleep(900);
    if (probing) { await probe(S, 'the rack card', 'Tab', 'open'); await probe(S, 'the rack card', 'Shift+Tab', 'open'); }
    const coins0 = (await S.save()).fans.coins;
    mk = S.lines.length; if (ipad) await S.press(/^look/, 'look'); else await S.key('Space', 500);
    need((await S.wait(/^WT_BOUTIQUE_ITEM /, 8000, mk)) >= 0, (ipad ? 'a tap' : 'Space') + ' on look shows an item');
    for (let n = 0; n < 12 && !/state=CanBuy/.test(S.last(/^WT_BOUTIQUE_ITEM /, mk) || ''); n++) await S.press(/^next/, 'next');
    need(/state=CanBuy/.test(S.last(/^WT_BOUTIQUE_ITEM /, mk) || ''), 'an item she can buy');
    mk = S.lines.length; await S.press(/^buy/, 'buy');
    check((await S.wait(/^WT_BOUTIQUE_BUY .*result=ok/, 8000, mk)) >= 0, 'bought: ' + (S.last(/^WT_BOUTIQUE_BUY/, mk) || 'no line'));
    await sleep(900);
    check((await S.save()).fans.coins < coins0, 'the coins went down');
    if (probing) { await probe(S, 'the bought card', 'Escape'); await probe(S, 'the rack card', 'Escape'); }
    return S;
  },

  async home() {
    const S = await open('wt_goto=home');
    need((await S.wait(/^WT_WORLD_ARRIVED place=coffee interior=home/, 90000)) >= 0, 'she is at home'); await sleep(2000);
    const cmd = c => S.send('WorldGame', 'TestHome', c);
    const state = () => { const l = S.last(/^WT_HOME_STATE/); if (!l) return {}; const g = k => (new RegExp(` ${k}=(\\S+)`).exec(l) || [])[1]; return { held: g('held'), rot: +g('rot'), x: +g('x'), check: g('check') }; };
    const target = k => new RegExp(` ${k}=(-?\\d+):(-?\\d+)`).exec(S.last(/^WT_HOME_TARGETS/) || '');
    const layout = async () => { const m = S.lines.length; await cmd('layout'); const l = await S.line(/^WT_HOME_LAYOUT /, 4000, m); return l ? JSON.parse(l.slice('WT_HOME_LAYOUT '.length)) : null; };
    let mk = S.lines.length;
    if (ipad) { let d = null; for (let n = 0; n < 20 && !(d = target('decorate')); n++) await sleep(300); need(!!d, 'the decorate button is on screen'); await S.click(+d[1], +d[2]); }
    else await S.key('e', 500);
    need((await S.wait(/^WT_HOME_DECO open/, 6000, mk)) >= 0, 'decorating opens'); await sleep(900);
    if (ipad) {
      const l0 = await layout(); const i = (l0.put || []).findIndex(p => p[0] === 'furn:riff_bed'); need(i >= 0, 'riff\'s bed is in the room');
      let it = null; for (let n = 0; n < 20 && !(it = target('item' + i)); n++) await sleep(300); need(!!it, 'it has a place on screen');
      // POL35: opening decorating glides the camera out to the whole room, and the lists are 0.4 s apart: aim when two fresh lists agree (RK_HOMESETTLE=0: as before)
      if (process.env.RK_HOMESETTLE !== '0') {
        const early = it[1] + ':' + it[2];
        for (let n = 0; n < 40; n++) {
          if ((await S.wait(/^WT_HOME_TARGETS/, 5000, S.lines.length)) < 0) break;
          const now = target('item' + i), same = !!now && Math.abs(now[1] - it[1]) <= 2 && Math.abs(now[2] - it[2]) <= 2;
          it = now || it; if (same) break;
        }
        note(`the piece: first read at ${early}, settled at ${it[1]}:${it[2]}`);
      }
      mk = S.lines.length; await S.click(+it[1], +it[2]);
      need((await S.wait(/^WT_HOME_DECO lift id=furn:riff_bed/, 5000, mk)) >= 0, 'a tap on a piece picks it up'); await sleep(500);
      const m2 = S.lines.length; await cmd('cell:8:3'); const c = (await S.line(/^WT_HOME_CELL /, 4000, m2) || '').split(' '); need(c.length >= 5, 'where the free cell is');   // read only
      mk = S.lines.length; await S.click(+c[3], +c[4]);
      check((await S.wait(/^WT_HOME_DROP result=Ok id=furn:riff_bed/, 5000, mk)) >= 0, 'a tap on the floor puts it down: ' + (S.last(/^WT_HOME_DROP/, mk) || 'no drop'));
      const done = target('bar_done'); if (done) await S.click(+done[1], +done[2]);
    } else {
      await S.key('Tab'); await S.key('Tab', 500);
      mk = S.lines.length; await S.key('ArrowRight', 600);
      check(!!state().held && state().held !== '-', 'an arrow lifts the selected piece: ' + state().held);
      await S.key('ArrowDown'); await S.key('ArrowDown', 500);
      mk = S.lines.length; await S.key('Enter', 700);
      check((await S.wait(/^WT_HOME_DROP result=Ok/, 4000, mk)) >= 0, 'Enter puts it down: ' + (S.last(/^WT_HOME_DROP/, mk) || 'no drop'));
      const look = async k => { const m = S.lines.length; await S.key(k, 700); const said = S.lines.slice(m).filter(l => /^WT_HOME_(DECO|DROP)/.test(l)).slice(0, 3); const s = state(); results.keys.push({ part, card: 'decorating', key: k, open: true, buttons: 'held=' + s.held + ' rot=' + s.rot, said }); console.log(`  key  [decorating] ${k}: held=${s.held} rot=${s.rot} ${said.join(' ; ')}`); };
      for (const k of ['Space', 'r', 'Space', 'e', 'Escape', 'Escape']) await look(k);
    }
    await sleep(800);
    check(!!(await S.save()).home, 'the room is in the save');
    return S;
  },

  async sticker() {
    const S = await open('wt_goto=hub');
    need((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(2500);
    need((await S.wait(/^WT_STICK125 spawn area=hub /, 30000)) >= 0, 'stickers are out');
    let mk = S.lines.length; await S.send('WorldGame', 'TestStick125', 'find:hub:1');   // travel: stands beside it
    need((await S.wait(/^WT_STICK125_TEST find area=/, 6000, mk)) >= 0, 'she is beside the sticker'); await sleep(1500);
    mk = S.lines.length; await S.act(800);
    check((await S.wait(/^WT_STICK125 found area=hub n=1 /, 8000, mk)) >= 0, (ipad ? 'the action button' : 'E') + ' takes the sticker: ' + (S.last(/^WT_STICK125 found/, mk) || 'not taken'));
    return S;
  },

  async gremlin() {
    const S = await open('wt_goto=hub');
    need((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(3000);
    let mk = S.lines.length; await S.send('WorldGame', 'TestGrem13', 'spot:hub:1');   // travel
    need((await S.wait(/^WT_GREM13_SPOT id=/, 8000, mk)) >= 0, 'she is beside a gremlin'); await sleep(1500);
    mk = S.lines.length; let started = -1;
    for (let n = 0; n < 4 && started < 0; n++) {
      if (!ipad) await S.key('e', 300);
      started = await S.wait(/^WT_GREM13 battle start id=hub:1 /, 1500, mk); if (started >= 0) break;
      const p = / hub:1=(-?\d+):(-?\d+):on/.exec(S.last(/^WT_GREM13_TARGETS/) || ''); if (p) await S.click(+p[1], +p[2]);
      started = await S.wait(/^WT_GREM13 battle start id=hub:1 /, 6000, mk);
    }
    need(started >= 0, 'the battle starts');
    const r = await songs(S, /^WT_GREM13 battle end id=hub:1 /, mk, { probes: false });
    check(/reason=won/.test(S.last(/^WT_GREM13 battle end/) || ''), `the battle is won (${r.songs} answers): ` + (S.last(/^WT_GREM13 battle end/) || 'not ended'));
    return S;
  },
};

async function enterBrasswick() {
  const S = await open('wt_goto=hub');
  need((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(2500);
  need((await S.wait(/^S15_HOST ready/, 20000)) >= 0, 'Brasswick can be entered');
  const mk = S.lines.length; await S.send('Steam15', 'Go', 'enter');   // travel
  need((await S.wait(/^S15_READY/, 240000, mk)) >= 0, 'she is in Brasswick'); await sleep(2500);
  return S;
}
/** The question cards of a Brasswick job round: the right button is in the log; the round ends with <prefix>_DONE. */
async function rounds(S, prefix, jobs, from) {
  const keys = probing ? ['Escape', 'Space', 'e', 'Enter', 'Tab'] : [];
  let m = from;
  for (let job = 1; job <= jobs; job++) {
    const qi = await S.wait(new RegExp('^' + prefix + '_Q '), 20000, m); need(qi >= 0, `job ${job} shows a question`);
    await sleep(600);
    if (keys.length) { const k = keys.shift(); await probe(S, 'a job card', k); }
    for (let n = 0; n < 4 && !S.lines.slice(qi).some(l => new RegExp('^' + prefix + '_ANSWER ok=1').test(l)); n++) {
      const q = S.last(new RegExp('^' + prefix + '_Q '), qi), right = +/right=(\d+)/.exec(q)[1];
      const card = await S.card(); need(!!card && card.length > right, 'the right choice is on the card'); await S.click(card[right].x, card[right].y); await sleep(600);
    }
    check(S.lines.slice(qi).some(l => new RegExp('^' + prefix + '_ANSWER ok=1').test(l)), `job ${job} is answered`);
    if (job < jobs) { const card = await S.card(); need(!!card, 'the card after job ' + job); m = S.lines.length; await S.click(card[0].x, card[0].y); await sleep(300); }
  }
  check((await S.wait(new RegExp('^' + prefix + '_DONE '), 10000, from)) >= 0, 'the round ends: ' + (S.last(new RegExp('^' + prefix + '_DONE ')) || 'not ended'));
  await sleep(600); const card = await S.card(); if (card && card.length === 1) await S.click(card[0].x, card[0].y);
}
async function brasswick(name, prefix, jobs) {
  const S = await enterBrasswick();
  await S.send('Steam15', 'Go', name + ':near'); await sleep(900);   // travel
  let mk = S.lines.length; await S.act(700);
  need((await S.wait(new RegExp('^' + prefix + '_START_CARD'), 6000, mk)) >= 0, 'the start card opens');
  if (probing) { await probe(S, 'the start card', 'Tab', 'open'); await probe(S, 'the start card', 'Escape'); if (!(await S.card(S.lines.length, 1500))) await S.act(700); }
  mk = S.lines.length; await S.press(/calm/, 'calm');
  need((await S.wait(new RegExp('^' + prefix + '_ROUND_START '), 8000, mk)) >= 0, 'a calm round starts');
  await rounds(S, prefix, jobs, mk);
  return S;
}

// ---------------------------------------------------------------- run
const names = only.length ? only : Object.keys(PARTS);
for (const name of names) {
  if (!PARTS[name]) { console.log('no such part: ' + name + ' (' + Object.keys(PARTS).join(', ') + ')'); process.exit(2); }
  part = name; const t0 = Date.now(), before = fails.length;
  console.log(`\n== ${name} (${mode})`);
  const made = new Set(browser.contexts());
  let S = null;
  try { S = await PARTS[name](); }
  catch (e) {
    if (!(e instanceof Stop)) { fails.push(name + ': ' + (e && e.message || e)); console.log('  FAIL ' + (e && e.stack || e)); }
    for (const c of browser.contexts()) if (!made.has(c)) for (const p of c.pages()) await p.screenshot({ path: path.join(shots, `${mode}_${name}_stopped.png`) }).catch(() => {});
  }
  if (S) { const bad = S.errs.filter(e => !/Error: stub|status of 404|favicon/.test(e)); check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad[0] : '')); }
  for (const c of browser.contexts()) if (!made.has(c)) await c.close().catch(() => {});
  results.parts[name] = { seconds: Math.round((Date.now() - t0) / 1000), fails: fails.slice(before) };
  console.log(`== ${name}: ${fails.length === before ? 'ok' : 'FAILED'} in ${results.parts[name].seconds} s`);
}
await browser.close(); await server.close();
console.log('\nkeys pressed on cards:'); for (const k of results.keys) console.log(`  ${k.part} | ${k.card} | ${k.key} | ${k.open ? 'card up' : 'card closed'} | ${k.said.join(' ; ')}`);
console.log(fails.length ? '\nFAILED ' + fails.length + '\n  ' + fails.join('\n  ') : '\nPASSED');
if (outFile) fs.writeFileSync(outFile, JSON.stringify(results, null, 1));
process.exit(fails.length ? 1 : 0);
