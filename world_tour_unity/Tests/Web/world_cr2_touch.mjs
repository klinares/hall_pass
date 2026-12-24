// CR2: WebKit with the "iPad Pro 11" device (touch) and REAL typing into the page's answer box (no 'type:' or 'auto' hook on the typed questions).
//   node Tests/Web/world_cr2_touch.mjs [--dir <build folder with Bundles>] [--only typing,pause,stall] [--out <results.json>]
// typing: a dog club round; each fill in question: the box is a page <input> (16 px or more, no autocorrect or capitals, Go key), tap, type a wrong word, Go, then the right one, Go;
//         the box goes and the canvas is back in place. A round with no typed question is played again (up to 4 rounds).
// pause:  a buzzer question with the timer on stands still in portrait (the turn-your-iPad card) and runs out after turning back.
// stall:  the club's and Brasswick's bundle requests are never answered: the retry card comes, and "try again" works once they are.
// NOT real iOS Safari: whether the keyboard itself rises, and what it covers, is for the iPad.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const { webkit, devices } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const dir = path.resolve(opt('--dir', path.join(project, '..', 'world')));
const only = opt('--only', 'typing,pause,stall').split(',');
const outFile = opt('--out', '');
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = await webkit.launch({ headless: true });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };

const data = JSON.parse(fs.readFileSync(path.join(project, 'Assets', 'World', 'Dog16', 'Data', 'dog16_scratch.json'), 'utf8'));
const byId = new Map(data.items.map(q => [q.id, q]));
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
// WebKit on Windows has no Web Audio: the suites' no-op stub (real iOS has it)
const initScript = text => {
  try { if (!sessionStorage.getItem('cr2_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('cr2_seeded', '1'); } } catch (e) {}
  if (typeof window.AudioContext === 'undefined') { const mk = () => new Proxy(function () {}, { get: (t, k) => (k === 'value' ? 1 : (k === Symbol.toPrimitive ? () => 0 : mk())), set: () => true, apply: () => mk(), construct: () => mk() });
    class FakeAC { constructor() { this.sampleRate = 48000; this.state = 'running'; this.currentTime = 0; this.destination = mk(); this.listener = mk(); }
      createBuffer(c, l, sr) { return { length: l, sampleRate: sr, numberOfChannels: c, duration: l / sr, getChannelData: () => new Float32Array(l), copyToChannel() {}, copyFromChannel() {} }; }
      resume() { return Promise.resolve(); } suspend() { return Promise.resolve(); } close() { return Promise.resolve(); } decodeAudioData() { return Promise.reject(new Error('stub')); }
      addEventListener() {} removeEventListener() {} createGain() { return mk(); } createBufferSource() { return mk(); } createPanner() { return mk(); } createBiquadFilter() { return mk(); } createScriptProcessor() { return mk(); } createAnalyser() { return mk(); } createMediaStreamSource() { return mk(); } }
    window.AudioContext = FakeAC; window.webkitAudioContext = FakeAC; }
};

async function open(prepare) {
  const ctx = await browser.newContext({ ...devices['iPad Pro 11 landscape'] });
  await ctx.addInitScript(initScript, JSON.stringify(seed));
  if (prepare) await prepare(ctx);
  const page = await ctx.newPage();
  const S = { ctx, page, lines: [], errs: [] };
  page.on('console', m => { S.lines.push(m.text().trim()); if (m.type() === 'error') S.errs.push(m.text().slice(0, 240)); });
  page.on('pageerror', e => S.errs.push(String(e).slice(0, 240)));
  S.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < S.lines.length; i++) if (re.test(S.lines[i])) return i; await sleep(60); } return -1; };
  S.send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
  S.go = c => S.send('Dog16', 'Go', c);
  S.css = async () => { const m = S.lines.length; await S.send('WorldGame', 'TestTouch', 'state'); const i = await S.wait(/^WT_TOUCH state /, 4000, m); const r = i >= 0 ? / css=(\S+)/.exec(S.lines[i]) : null; return r ? +r[1] : 1; };
  await page.goto(server.url + '?wt_test=1', { waitUntil: 'load' });
  check((await S.wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready');
  const mk = S.lines.length; await S.send('WorldGame', 'TestHub', 'go');
  check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 180000, mk)) >= 0, 'she is on the hub'); await sleep(3000);
  return S;
}
/** A finger tap on a button of the newest card, by its label. */
async function tapLabel(S, label) {
  await sleep(350);
  const k = await S.css();
  for (let i = S.lines.length - 1; i >= 0; i--) if (/^WT_WORLD_BUTTONS /.test(S.lines[i])) {
    for (const s of S.lines[i].slice(17).split('|').filter(Boolean)) { const f = s.split(':'); const y = +f.pop(), x = +f.pop(); if (f.join(':').replace(/_/g, ' ') === label) { await S.page.touchscreen.tap(x * k, y * k); return true; } }
    break;
  }
  return check(false, 'the card has ' + label);
}
async function intoClub(S) {
  let mk = S.lines.length; await S.go('enter');
  const ri = await S.wait(/^D16_READY|^D16_FAIL/, 240000, mk);
  check(ri >= 0 && /^D16_READY/.test(S.lines[ri]), 'the club is up'); await sleep(2000);
  mk = S.lines.length; await S.go('spots'); const i = await S.wait(/^D16_SPOTS /, 5000, mk);
  const sp = {}; for (const part of S.lines[i].split(' ').slice(1)) { const [k, v] = part.split('='); const [x, z] = v.split(':'); sp[k] = { x: +x, z: +z }; }
  return sp;
}
/** Stands by the leader and presses E (a tablet may have a keyboard; the round's own cards are all tapped). */
async function atLeader(S, sp) { await S.go('tp:' + sp.leader.x + ',' + sp.leader.z); await sleep(900); await S.page.keyboard.down('e'); await sleep(130); await S.page.keyboard.up('e'); await sleep(700); }

const boxes = S => S.page.locator('input.wt-line');
async function typeAnswer(S, text) {
  const box = boxes(S).first(); const r = await box.boundingBox();
  await S.page.touchscreen.tap(r.x + r.width / 2, r.y + r.height / 2); await sleep(400);
  check(await box.evaluate(e => document.activeElement === e), 'a tap puts the keyboard on the box');
  await box.evaluate(e => e.select());
  await S.page.keyboard.type(text, { delay: 40 }); await sleep(300);
  check((await box.inputValue()).toLowerCase() === text.toLowerCase(), 'every letter arrived, "e" and spaces too (' + text + ')');
  await S.page.keyboard.press('Enter'); await sleep(900);
}

if (only.includes('typing')) {
  console.log('typing');
  const S = await open(); const sp = await intoClub(S);
  let typed = 0;
  for (let round = 0; round < 4 && typed < 2; round++) {
    await atLeader(S, sp); await tapLabel(S, 'Practice'); await tapLabel(S, 'Junior');
    const from = S.lines.length; await tapLabel(S, 'Mixed');
    const rs = await S.wait(/^D16_ROUND_START/, 8000, from);
    if (!check(rs >= 0, 'the round starts')) break;
    for (let n = 0; n < 10; n++) {
      const ii = await S.wait(new RegExp('^D16_ITEM i=' + n + ' '), 30000, rs); if (!check(ii >= 0, 'item ' + n)) break;
      const id = /id=(\S+)/.exec(S.lines[ii])[1], kind = /kind=(\S+)/.exec(S.lines[ii])[1]; await sleep(600);
      if (kind !== 'fill_in') {
        check((await boxes(S).count()) === 0, 'no box on a ' + kind + ' question');
        const m = S.lines.length; await S.go('auto'); await S.wait(/^D16_AUTO/, 4000, m);
      } else {
        typed++;
        await boxes(S).first().waitFor({ state: 'visible', timeout: 8000 });
        const a = await boxes(S).first().evaluate(e => ({ px: parseFloat(getComputedStyle(e).fontSize), ac: e.getAttribute('autocorrect'), cap: e.getAttribute('autocapitalize'), go: e.getAttribute('enterkeyhint'), ph: e.placeholder }));
        check(a.px >= 16 && a.ac === 'off' && a.cap === 'off' && a.go === 'go' && a.ph === '', 'the box: no zoom, no autocorrect, Go, no words (' + JSON.stringify(a) + ')');
        let m = S.lines.length; await typeAnswer(S, 'zzzz');
        check((await S.wait(/^D16_CHECK kind=fill_in ok=0/, 6000, m)) >= 0, 'Go submits a wrong word');
        check((await boxes(S).count()) === 1 && (await boxes(S).first().inputValue()) === '', 'the box stays and is empty');
        m = S.lines.length; await typeAnswer(S, byId.get(id).answer[0]);
        check((await S.wait(/^D16_CHECK kind=fill_in ok=1/, 6000, m)) >= 0, 'Go submits the right answer (' + id + ')');
        await sleep(700);
        check((await boxes(S).count()) === 0, 'the box is gone after the answer');
        const at = await S.page.evaluate(() => ({ t: document.getElementById('unity-canvas').style.transform, y: window.scrollY, z: window.visualViewport ? window.visualViewport.scale : 1 }));
        check(!at.t && at.y === 0 && at.z === 1, 'the picture is in place (' + JSON.stringify(at) + ')');
      }
      await tapLabel(S, 'Next');
    }
    await S.wait(/^D16_ROUND_DONE/, 8000, rs); await sleep(500); await tapLabel(S, 'Done'); await sleep(800);
  }
  check(typed > 0, 'typed questions were asked on touch (' + typed + ')');
  const bad = S.errs.filter(e => !/favicon|Failed to load resource|Error: stub/.test(e))   // 'stub' is the fake AudioContext above;
  check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad[0] : ''));
  await S.ctx.close();
}

if (only.includes('pause')) {
  console.log('pause');
  const S = await open(); const sp = await intoClub(S);
  await atLeader(S, sp); await tapLabel(S, 'Timer on'); await tapLabel(S, 'Buzzer'); await tapLabel(S, 'Junior');
  const mk = S.lines.length; await tapLabel(S, 'Mixed');
  check((await S.wait(/^D16_ITEM i=0 /, 30000, mk)) >= 0, 'a timed question is up'); await sleep(2000);
  const size = S.page.viewportSize();
  await S.page.setViewportSize({ width: size.height, height: size.width }); await sleep(30000);
  check(!S.lines.slice(mk).some(l => /^D16_TIMEOUT/.test(l)), '30 s under the turn card: the 20 s timer did not run out');
  await S.page.setViewportSize(size);
  check((await S.wait(/^D16_TIMEOUT/, 30000, mk)) >= 0, 'turned back, it runs on and out');
  await S.ctx.close();
}

if (only.includes('stall')) {
  for (const [go, tag] of [['Dog16', 'D16'], ['Steam15', 'S15']]) {
    console.log('stall ' + go);
    let hold = true;
    const S = await open(ctx => ctx.route(/\.bundle(\?.*)?$/, route => { if (!hold) route.continue(); }));   // held: never answered
    let mk = S.lines.length; await S.send(go, 'Go', 'enter');
    const f = await S.wait(new RegExp('^' + tag + '_(FAIL|READY)'), 150000, mk);
    check(f >= 0 && S.lines[f].startsWith(tag + '_FAIL'), 'a download that never moves is given up (' + (f >= 0 ? S.lines[f] : 'still loading after 150 s') + ')');
    await sleep(5000);
    hold = false;
    const m = S.lines.length; await S.send('WorldGame', 'TestTouch', 'rects'); const ri = await S.wait(/^WT_TOUCH rects/, 4000, m);
    const hit = ri >= 0 ? S.lines[ri].split(' | ').slice(1).map(s => { const [name, r] = s.split(' '); const [x, y, w, h] = r.split(',').map(Number); return { name: name.replace(/\[.*$/, ''), x, y, w, h }; }).find(r => r.name === 'Offer1') : null;
    if (check(!!hit, 'the retry card is up')) {
      mk = S.lines.length; await S.page.touchscreen.tap(hit.x + hit.w / 2, hit.y + hit.h / 2);
      check((await S.wait(new RegExp('^' + tag + '_READY'), 240000, mk)) >= 0, '"try again" gets her in');
    }
    await S.ctx.close();
  }
}

await browser.close(); await server.close();
console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED');
if (outFile) fs.writeFileSync(outFile, JSON.stringify({ fails }, null, 1));
process.exit(fails.length ? 1 : 0);
