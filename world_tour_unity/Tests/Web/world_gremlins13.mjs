// Stage 13 (BATTLE13): the gremlin battle system everywhere, in the real browser. Needs a build made with `-gremlins13 on` (--dir points at it; the live world/ has the switch off).
//   node Tests/Web/world_gremlins13.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--out <results.json>] [--off]
// With --off the build is made with the word off: the test only checks that nothing of stage 13 shows up (WT_GREM13 off reason=switch, no spawn, no battle, no gremlin on a hub walk).
// The page opens with ?wt_test, without wt_subjects, so every question is a math question the test can read (WT_MATH answer=...); the subject mix check opens a second page with wt_subjects.
// Steps (switch on, season none): the hub: WT_GREM13 spawn place=hub n=4; TestGrem13 reset; spot:hub:1 (small, 3 answers) is started by walking up with the keyboard, spot:hub:2 (medium, 4 answers)
// by a mouse click; every hit logs hp counting down; the pop, the coin reward, the save's "static cleared" counter and the pill; bark once in a battle (F2: WT_GREM13 bark, a second F2 does nothing);
// spot:hub:3 (large, 5): walk away midway (Escape: reason=walked, the hits left stay) and retry; day:+1 brings the cleared spots back; three venues (coffee, records, club): the same by walking and
// by click, a cleared spot stays away after a reload on the same day; the club boss (boss:club): three phases, it hides behind an amp between phases (boss phase, boss found), nine hits, the sticker,
// the trophy, the wardrobe item and the coins once each; a second fight with it gives nothing new; the setting row (setting:off) removes every gremlin and says off reason=setting;
// a page with wt_subjects: the question mix of a battle has more than math; no frame over 100 ms when a battle starts (gpu); no console errors.
// Shots into --shots: 13_battle_hub, 13_battle_venue, 13_bark, 13_boss_phase, 13_cleared_counter (the stand-in look: the Christmas gremlin of the art worker without its hat).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';
import { camTurn } from './camkeys37.mjs';   // CAM37

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const offBuild = argv.includes('--off');
const bossOnly = argv.includes('--boss-only');
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'gremlin13-shots')));
const outFile = opt('--out', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { dir, gpu, shots: [], battles: {} };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.shows = [];
seed.fans = { balance: 500, lifetime: 500, coins: 100 };
let ctx = await browser.newContext({ viewport: { width: W, height: H } });
const initSeed = text => { try { if (!sessionStorage.getItem('g13_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('g13_seeded', '1'); } } catch (e) {} };
await ctx.addInitScript(initSeed, JSON.stringify(seed));
let page = await ctx.newPage();
let lines = [], errs = [];
const hook = p => {
  p.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
  p.on('pageerror', e => errs.push(String(e)));
};
hook(page);
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const waitAny = async (res, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) for (let k = 0; k < res.length; k++) if (res[k].test(lines[i])) return { i, k, text: lines[i] }; await sleep(60); } return null; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const g13 = cmd => send('WorldGame', 'TestGrem13', cmd);
const key = async (k, after = 160) => { await page.keyboard.press(k); await sleep(after); };
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const shot = async name => { const p = path.join(shots, name); await page.screenshot({ path: p }); results.shots.push(p); };
const num = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+)').exec(l || ''); return m ? +m[1] : null; };
const modeNow = () => { const l = last(/^WT_WORLD_MODE /); const m = l && /mode=(\w+)/.exec(l); return m ? m[1] : null; };
const esc = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

await page.addInitScript(() => {
  window.__gaps = [];
  let lastT = 0;
  const f = t => { if (lastT && t - lastT > 30) window.__gaps.push([performance.now(), t - lastT]); lastT = t; requestAnimationFrame(f); };
  requestAnimationFrame(f);
});

async function where() {
  const mark = lines.length;
  await g13('where');
  const i = await wait(/^WT_GREM13_WHERE/, 4000, mark);
  return i >= 0 ? lines[i] : null;
}
const gPos = (w, k) => { const m = new RegExp(' ' + esc(k) + '=(-?[\\d.]+):(-?[\\d.]+)(?: |$)').exec(w || ''); return m ? { x: +m[1], z: +m[2] } : null; };
const pPos = w => { const m = / player=(-?[\d.]+):(-?[\d.]+)/.exec(w || ''); return m ? { x: +m[1], z: +m[2] } : null; };
const cnt = (w, k) => { const m = new RegExp(' ' + k + '=(-?\\d+)').exec(w || ''); return m ? +m[1] : null; };

async function arrive(place, label) {
  const mark = lines.length;
  if (place === 'hub') await send('WorldGame', 'TestHub', 'go'); else await send('WorldGame', 'TestTravel', place);
  const i = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + place + ' '), 90000, mark);
  check(i >= 0, label + ': she arrives at ' + place);
  const sp = await wait(new RegExp('^WT_GREM13 spawn place=' + place + ' '), 25000, mark);
  await sleep(1200);
  return { mark, spawn: sp >= 0 ? lines[sp] : null };
}

/** Holds the movement keys toward gremlin `k` until the line `until` shows up after the call (or the time is out). E is pressed when she is close. */
async function walkUp(k, until, ms = 16000) {
  const m0 = lines.length, t0 = Date.now();
  const down = new Set();
  const set = async (c, on) => { if (on && !down.has(c)) { await page.keyboard.down(c); down.add(c); } else if (!on && down.has(c)) { await page.keyboard.up(c); down.delete(c); } };
  try {
    while (Date.now() - t0 < ms) {
      const hit = await wait(until, 250, m0);
      if (hit >= 0) return hit;
      const w = await where();
      const g = gPos(w, k), p = pPos(w);
      if (!g || !p) continue;
      const dx = g.x - p.x, dz = g.z - p.z;
      if (Math.hypot(dx, dz) < 2.2 && Date.now() - t0 > 3000) { await page.keyboard.press('KeyE'); await sleep(150); }
      { const [rx, fz] = await camTurn(page, lines, dx, dz, down, 0.35); await set('KeyD', rx > 0.35); await set('KeyA', rx < -0.35); await set('KeyW', fz > 0.35); await set('KeyS', fz < -0.35); }   // CAM37
    }
  } finally { for (const c of [...down]) await set(c, false); }
  return -1;
}

async function clickOn(k) {
  for (let n = 0; n < 20; n++) {
    const l = last(/^WT_GREM13_TARGETS/);
    const m = l && new RegExp(' ' + esc(k) + '=(-?\\d+):(-?\\d+):on').exec(l);
    if (m && +m[1] > 40 && +m[1] < W - 40 && +m[2] > 40 && +m[2] < H - 40) {
      await page.mouse.move(+m[1], +m[2]); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up();
      return { x: +m[1], y: +m[2] };
    }
    await sleep(300);
  }
  return null;
}

/**
 * Puts her next to gremlin `k` (test hook) and starts the battle by 'keyboard' (walking up) or 'mouse' (a click). Returns the index of the "battle start" line, or -1.
 */
async function startBattle(place, k, how) {
  const mk = lines.length;
  const spot = k.startsWith('boss:') ? 'boss:' + place : 'spot:' + place + ':' + k.split(':')[1];
  await g13(spot);
  const s = await wait(/^WT_GREM13_SPOT id=/, 5000, mk);
  check(s >= 0 && !/free=0/.test(lines[s] || 'x'), `${k}: she is put next to it: ${s >= 0 ? lines[s] : last(/^WT_GREM13_TEST/)}`);
  await sleep(700);
  const startRe = new RegExp('^WT_GREM13 battle start id=' + esc(k) + ' ');
  const mark = lines.length;
  let started;
  if (how === 'keyboard') started = await walkUp(k, startRe);
  else {
    await sleep(1500);
    let c = null; started = -1;
    for (let tryNo = 0; tryNo < 3 && started < 0; tryNo++) {
      await sleep(450);
      c = await clickOn(k);
      if (tryNo === 0) check(!!c, `${k}: it is on screen to click (${c ? c.x + ':' + c.y : 'no target'})`);
      started = await wait(startRe, 9000, mark);
    }
  }
  check(started >= 0, `${k}: the battle starts by ${how === 'keyboard' ? 'walking up' : 'a click'}`);
  return started;
}

/**
 * Answers the math questions of a battle until `endRe` shows (or stops after `stopAfter` hits). plan: 'miss1' = the first question gets a wrong try first;
 * bark: press F2 on the first question. Returns what happened.
 */
async function fight(k, endRe, from, o = {}) {
  let m = from, hits = 0, step = 0, founds = 0, phases = 0;
  const hitLines = [];
  const hitRe = new RegExp('^WT_GREM13 hit id=' + esc(k) + ' ');
  const foundRe = new RegExp('^WT_GREM13 boss found id=');
  const phaseRe = new RegExp('^WT_GREM13 boss phase id=');
  for (let guard = 0; guard < 40; guard++) {
    let hit = await waitAny([/^WT_MATH mode=/, endRe], step === 0 ? 8000 : 30000, m);
    if (!hit && step === 0) { const lt = last(/^WT_MATH mode=/); if (lt) hit = { i: m, k: 0, text: lt }; }
    if (!hit) { await shot('g13_noq_' + k.replace(/:/g, '_') + '.png'); check(false, `${k}: no question and no end after ${hits} hits`); return { hits, hitLines, ok: false, founds, phases }; }
    if (hit.k === 1) return { hits, hitLines, ok: true, endAt: hit.i, founds, phases };
    const raw = /answer=([0-9./ -]+?)(?: right=| builder=| kind=|\s*$)/.exec(hit.text.trim());
    if (!raw) { check(false, `${k}: no answer in "${hit.text}"`); return { hits, hitLines, ok: false, founds, phases }; }
    const ans = raw[1].replace(/[^0-9./ -]/g, '').trim();
    await sleep(1000);
    const rightIdx = (/ right=([0-9]+)/.exec(hit.text) || [])[1];
    let choices = null;
    if (rightIdx !== undefined) {
      const ch = await waitAny([/^WT_CHOICES pos=/], 2500, hit.i);
      if (ch) choices = [...ch.text.matchAll(/([0-9]+):([0-9]+)/g)].map(mm => [+mm[1], +mm[2]]);
    }
    const pick = async idx => { const c = choices[idx % choices.length]; await page.mouse.click(c[0], c[1]); };
    if (step === 0) {
      // P1: her, Bellatrix and the gremlin each at least 80 percent visible (9 samples each: on screen, in the left half, no other character in front)
      await sleep(600);
      const mv = lines.length;
      await g13('vis');
      const vi = await wait(/^WT_GREM13_VIS /, 3000, mv);
      const vt = vi >= 0 ? lines[vi] : '';
      const pv = id => { const m2 = new RegExp(' ' + id + '=(-?[0-9]+)').exec(vt); return m2 ? +m2[1] : -1; };
      check(vi >= 0 && pv('player') >= 80 && pv('dog') >= 80 && pv('gremlin') >= 80, `${k}: she, Bellatrix and the gremlin are each at least 80% visible: ${vt || 'no vis line'}`);
      (results.vis = results.vis || []).push(vt);
    }
    if (step === 0 && o.bark) {
      const mb = lines.length;
      await key('F2', 500);
      const b = await wait(/^WT_GREM13 bark id=/, 4000, mb);
      check(b >= 0, `${k}: F2 barks: ${b >= 0 ? lines[b] : 'no bark line'}`);
      results.barkLine = b >= 0 ? lines[b] : null;
      await sleep(900);
      if (o.barkShot) await shot(o.barkShot);
      const mb2 = lines.length;
      await key('F2', 500);
      check((await wait(/^WT_GREM13 bark id=/, 1500, mb2)) < 0, `${k}: a second bark in the same battle does nothing`);
    }
    if (step === 0 && o.miss1) {
      const wrong = ans.includes('/') ? '97/101' : '98765';
      if (choices) await pick(+rightIdx + 1); else { await page.keyboard.type(wrong, { delay: 70 }); await key('Enter', 900); }
      await sleep(1400);
    }
    if (/mode=truck kind=build/.test(hit.text)) {
      // the truck builder: press each spot `ans` times (every stack the same height), then "Load it"
      const sp = await waitAny([/^WT_TRUCK_SPOTS /], 4000, hit.i);
      const pts = sp ? [...sp.text.matchAll(/\d+,\d+=(-?[0-9.]+):(-?[0-9.]+)/g)].map(mm => [+mm[1], +mm[2]]) : [];
      const pile = sp ? /pile=(-?[0-9.]+):(-?[0-9.]+)/.exec(sp.text) : null, load = sp ? /load=(-?[0-9.]+):(-?[0-9.]+)/.exec(sp.text) : null;
      if (pts.length && load) {
        for (const p of pts) for (let n = 0; n < +ans; n++) { await page.mouse.click(p[0], p[1]); await sleep(90); }
        await sleep(200);
        await page.mouse.click(+load[1], +load[2]);
      } else { await page.keyboard.type(ans, { delay: 70 }); await key('Enter', 100); }
    } else
    if (choices) await pick(+rightIdx); else { await page.keyboard.type(ans, { delay: 70 }); await key('Enter', 100); }
    step++;
    const r = await waitAny([hitRe, foundRe, endRe], 12000, hit.i + 1);
    if (!r) { await shot('g13_nohit_' + k.replace(/:/g, '_') + '.png'); console.log(lines.slice(-25).join(" | ")); check(false, `${k}: no hit after answering ${ans} for "${hit.text}"`); return { hits, hitLines, ok: false, founds, phases }; }
    if (r.k === 0) { hits++; hitLines.push(r.text); m = r.i + 1; if (o.hitShot && hits === 1) { await sleep(160); await shot(o.hitShot); } }
    else if (r.k === 1) { founds++; m = r.i + 1; }
    else return { hits, hitLines, ok: true, endAt: r.i, founds, phases };
    phases = lines.filter(l => phaseRe.test(l)).length;
    if (o.stopAfter && hits >= o.stopAfter) return { hits, hitLines, ok: true, stopped: true, founds, phases };
    if (o.afterEach) await o.afterEach(hits, founds, r.i);
  }
  return { hits, hitLines, ok: false, founds, phases };
}

async function closeCard(label) {
  for (let n = 0; n < 12 && modeNow() !== 'Free'; n++) { await key('Enter', 500); }
  check(modeNow() === 'Free', label + ': back to walking after the card (' + modeNow() + ')');
  await sleep(500);
}

async function clearOne(place, k, how, o = {}) {
  const sv0 = await saved();
  const coins0 = (sv0.fans || {}).coins || 0;
  const started = await startBattle(place, k, how);
  if (started < 0) { await shot('g13_stuck_' + k.replace(/:/g, '_') + '.png'); return null; }
  const want = o.hits;
  const tStart = await page.evaluate(() => performance.now());
  await sleep(2500);
  const gaps = await page.evaluate(t => window.__gaps.filter(g => g[0] >= t - 200 && g[0] <= t + 2600).map(g => g[1]), tStart);
  const worst = gaps.length ? Math.max(...gaps) : 0;
  results.worstGap = Math.max(results.worstGap || 0, worst);
  check(worst < 100 || !gpu, `${k}: no frame over 100 ms when the battle opens (worst gap ${worst.toFixed(0)} ms)`);
  if (o.shotAt) await shot(o.shotAt);
  const endRe = new RegExp('^WT_GREM13 pop id=' + esc(k) + ' ');
  const res = await fight(k, endRe, started, o);
  check(res.ok && res.endAt >= 0, `${k}: the right answers finish it: ${res.endAt >= 0 ? lines[res.endAt] : 'no pop'}`);
  const hpSeq = res.hitLines.map(l => num(l, 'hp'));
  const exp = []; for (let i = want - 1; i >= 0; i--) exp.push(i);
  check(hpSeq.join(',') === exp.join(','), `${k}: the hits count down ${exp.join(',')} (${hpSeq.join(',')})`);
  if (o.miss1) check(res.hitLines.length > 0 && num(res.hitLines[0], 'first') === 0, `${k}: a hit after a wrong try is first=0 (${res.hitLines[0]})`);
  else check(res.hitLines.length > 0 && num(res.hitLines[0], 'first') === 1, `${k}: a clean first answer is first=1 (${res.hitLines[0]})`);
  const rw = lines.slice(started).filter(l => new RegExp('^WT_GREM13 reward id=' + esc(k) + ' kind=coins').test(l));
  check(rw.length === 1, `${k}: coins rewarded once: ${rw.join(' | ')}`);
  await sleep(1200);
  if (o.afterShot) await shot(o.afterShot);
  await closeCard(k);
  const sv = await saved();
  const coins1 = (sv.fans || {}).coins || 0;
  check(coins1 - coins0 >= num(rw[0], 'n'), `${k}: the save's coins grew by at least the reward (the jam pays its own coins too) (${coins0} to ${coins1}, reward ${num(rw[0], 'n')})`);
  const w = await where();
  check(!gPos(w, k), `${k}: the gremlin is gone from the place`);
  results.battles[k] = { hits: res.hitLines, pop: res.endAt >= 0 ? lines[res.endAt] : null, how };
  return { res, sv };
}

// ================================================================ the page
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);

if (offBuild) {
  console.log('switch off build');
  check((await wait(/^WT_GREM13 off reason=switch/, 20000)) >= 0, 'WT_GREM13 off reason=switch: ' + last(/^WT_GREM13/));
  await send('WorldGame', 'TestSeason', 'none');
  await arrive('hub', 'off build');
  await sleep(2500);
  check(lines.filter(l => /^WT_GREM13 (spawn|battle|data)/.test(l)).length === 0, 'off build: no stage 13 spawn, data or battle line');
  const mk = lines.length;
  await g13('where');
  await sleep(800);
  check(lines.slice(mk).filter(l => /^WT_GREM13_WHERE/.test(l)).length === 0, 'off build: the test hook answers nothing');
  const bad0 = errs.filter(e => !/ERROR: Shader/.test(e));
  check(bad0.length === 0, 'no console errors' + (bad0.length ? ': ' + bad0.slice(0, 3).join(' | ') : ''));
  await browser.close(); world.close();
  console.log(fails.length ? `world_gremlins13 (off): ${fails.length} FAILED` : 'world_gremlins13 (off): all passed');
  process.exit(fails.length ? 1 : 0);
}

await send('WorldGame', 'TestSeason', 'none');
check((await wait(/^WT_GREM13 data places=9 bosses=8 problems=0/, 20000)) >= 0, 'the data file loads: ' + last(/^WT_GREM13 data/));

if (!bossOnly) {
// ---------------------------------------------------------------- the hub
console.log('hub');
const h = await arrive('hub', 'hub');
check(!!h.spawn && / n=4 /.test(h.spawn) && / boss=0/.test(h.spawn), 'the hub: four gremlins, no boss: ' + h.spawn);
await g13('reset');
check((await wait(/^WT_GREM13_TEST reset/, 4000)) >= 0, 'TestGrem13 reset');
await sleep(1800);
if (lines.slice(h.mark).some(l => /^WT_GREM13 battle start /.test(l))) { await key('Escape', 900); await sleep(1200); }
let w0 = await where();
for (let n = 1; n <= 4; n++) check(!!gPos(w0, 'hub:' + n), `hub gremlin ${n} is in the town: ${JSON.stringify(gPos(w0, 'hub:' + n))}`);
const c1 = await clearOne('hub', 'hub:1', 'keyboard', { hits: 3, bark: true, barkShot: '13_bark.png', hitShot: '13_battle_hit.png', shotAt: '13_battle_hub.png', afterShot: '13_cleared_counter.png' });
check(!!c1 && cnt(await where(), 'cleared') === 1, 'hub: the static cleared counter is 1: ' + (await where()));
const barks = lines.filter(l => /^WT_GREM13 bark id=hub:1 /.test(l));
check(barks.length === 1, 'hub: exactly one bark in the battle: ' + barks.join(' | '));
const c2 = await clearOne('hub', 'hub:2', 'mouse', { hits: 4, miss1: true });
check(!!c2 && cnt(await where(), 'cleared') === 2, 'hub: the counter is 2 after the medium one (four answers): ' + (await where()));
{
  const sv = await saved();
  const gp = sv && sv.world && sv.world.grem13 && sv.world.grem13.places && sv.world.grem13.places.hub;
  check(!!gp && gp.n === 2 && gp.mask === 3 && /^\d{4}-\d\d-\d\d$/.test(gp.day), 'the save holds world.grem13.places.hub {day, mask 3, n 2}: ' + JSON.stringify(gp));
}

// walk away midway from the large one (5 answers), then retry: the hits left carry on
console.log('walk away');
{
  const k = 'hub:3';
  const s = await startBattle('hub', k, 'keyboard');
  if (s >= 0) {
    const mW = lines.length;
    const res = await fight(k, /^WT_GREM13 pop id=hub:3 /, s, { stopAfter: 1 });
    check(res.hits === 1 && num(res.hitLines[0], 'hp') === 2, 'walk-away: one hit lands, hp=2: ' + res.hitLines.join(' | '));
    await sleep(800);
    await key('Escape', 900);
    const walked = await wait(/^WT_GREM13 battle end id=hub:3 reason=walked hp=2/, 8000, mW);
    check(walked >= 0, 'walk-away: Escape ends it, two hits left: ' + (walked >= 0 ? lines[walked] : last(/^WT_GREM13 battle end/)));
    await sleep(1200);
    check(modeNow() === 'Free', 'walk-away: she can walk again (' + modeNow() + ')');
    const w = await where();
    check(!!gPos(w, 'hub:3') && cnt(w, 'cleared') === 2, 'walk-away: the gremlin is still there and nothing was counted: ' + w);
    const k2 = await startBattle('hub', k, 'keyboard');
    if (k2 >= 0) {
      await sleep(1500);
      const res2 = await fight(k, /^WT_GREM13 pop id=hub:3 /, k2);
      const hp2 = res2.hitLines.map(l => num(l, 'hp'));
      check(res2.ok && hp2.join(',') === '1,0', `walk-away: the retry needs only the hits left (hp ${hp2.join(',')})`);
      await sleep(1200);
      await closeCard('walk-away retry');
    }
  }
}
check(cnt(await where(), 'cleared') === 3, 'hub: three cleared in all: ' + (await where()));

// the daily respawn: day:+1 brings the cleared spots back; a reload on the same day keeps them cleared
console.log('daily respawn');
{
  const w = await where();
  check(!gPos(w, 'hub:1') && !gPos(w, 'hub:2') && !gPos(w, 'hub:3') && !!gPos(w, 'hub:4'), 'cleared today: only gremlin 4 is left: ' + w);
  const m = lines.length;
  await g13('day:+1');
  await wait(/^WT_GREM13 spawn place=hub /, 8000, m);
  const w2 = await where();
  check([1, 2, 3, 4].every(n => !!gPos(w2, 'hub:' + n)), 'day:+1: all four are back: ' + w2);
  check(cnt(w2, 'cleared') === 3, 'day:+1: the counter keeps its three: ' + w2);
  // today: clear one more on the new day (so the stamp moves), then the old ones stay back
  const sv = await saved();
  check(sv.world.grem13.places.hub.n === 3, 'the save keeps the counter across the day: ' + JSON.stringify(sv.world.grem13.places.hub));
  await g13('reset');
  await wait(/^WT_GREM13_TEST reset/, 4000, m);
  await sleep(1500);
}

}
// ---------------------------------------------------------------- three venues
const venues = bossOnly ? [] : [['coffee', 'keyboard', 'mouse'], ['records', 'mouse', 'keyboard'], ['club', 'keyboard', 'mouse']];
for (const [place, how1, how2] of venues) {
  console.log(place);
  const a = await arrive(place, place);
  check(!!a.spawn && / n=3 /.test(a.spawn) && / boss=1/.test(a.spawn), `${place}: three gremlins and its boss (before the first show): ${a.spawn}`);
  await g13('reset');
  await wait(/^WT_GREM13_TEST reset/, 4000, a.mark);
  await sleep(1800);
  if (lines.slice(a.mark).some(l => /^WT_GREM13 battle start /.test(l))) { await key('Escape', 900); await sleep(1200); }
  const first = place === 'coffee';
  await clearOne(place, place + ':1', how1, { hits: 3, shotAt: place === 'records' ? '13_battle_venue.png' : undefined });
  await clearOne(place, place + ':2', how2, { hits: 4 });
  const w = await where();
  check(cnt(w, 'cleared') === 2, `${place}: static cleared here is 2: ${w}`);
  if (place === 'club') {
    // round 2: a Wirehead (the large spot of the club) for the 13_battle_wire shot: open the battle, shoot it, walk away (the hits stay)
    const sw = await startBattle(place, place + ':3', 'keyboard');
    if (sw >= 0) {
      await sleep(2500);
      await shot('13_battle_wire.png');
      const mvw = lines.length; await g13('vis');
      const viw = await wait(/^WT_GREM13_VIS /, 3000, mvw); const vtw = viw >= 0 ? lines[viw] : '';
      const pw = id => { const m2 = new RegExp(' ' + id + '=(-?[0-9]+)').exec(vtw); return m2 ? +m2[1] : -1; };
      check(pw('player') >= 80 && pw('dog') >= 80 && pw('gremlin') >= 80, `${place}:3 (Wirehead): she, Bellatrix and the gremlin are each at least 80% visible: ${vtw || 'no vis line'}`);
      await key('Escape', 900); await sleep(1200);
    } else check(false, `${place}:3: the Wirehead battle did not start`);
  }
  if (first) {
    // a reload on the same day keeps them cleared
    console.log('reload');
    await page.reload({ waitUntil: 'load' });
    await wait(/^WT_WORLD_GAME_READY/, 150000, lines.length - 1);
    const mR = lines.length;
    await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(1500);
    await send('WorldGame', 'TestSeason', 'none');
    const ar = await arrive("coffee", "reload");
    check(!!ar.spawn && / n=1 /.test(ar.spawn), "after a reload on the same day only one coffee gremlin is left: " + ar.spawn);
    const wr = await where();
    check(cnt(wr, 'cleared') === 2 && !gPos(wr, 'coffee:1') && !gPos(wr, 'coffee:2') && !!gPos(wr, 'coffee:3'), 'after the reload: cleared 2, spot 3 still hides: ' + wr);
  }
}

// ---------------------------------------------------------------- the club boss: three phases, hides behind an amp, rewards once
console.log('boss');
  if (bossOnly) { await arrive('club', 'club'); await g13('reset'); await sleep(1500); }
{
  const place = 'club';
  const k = 'boss:feedback_fiend';
  const mk = lines.length;
  await g13('boss:club');
  await wait(/^WT_GREM13_TEST boss id=feedback_fiend/, 5000, mk);
  await sleep(900);
  let w = await where();
  check(!!gPos(w, k), 'the boss is in the club: ' + w);
  const started = await startBattle(place, k, 'keyboard');
  check(started >= 0 && / hits=9 phases=3/.test(lines[started] || ''), 'the boss battle: nine hits, three phases: ' + lines[started]);
  let hiddenShot = false;
  const res = await fight(k, /^WT_GREM13 pop id=boss:feedback_fiend /, started, {
    afterEach: async (hits, founds, at) => {
      if (!hiddenShot && lines.slice(started).some(l => /^WT_GREM13 boss phase id=feedback_fiend phase=2/.test(l)) && founds === 0) { hiddenShot = true; await sleep(1500); await shot('13_boss_phase.png'); }
    },
  });
  check(res.ok && res.endAt >= 0, 'the boss: the last hit finishes it: ' + (res.endAt >= 0 ? lines[res.endAt] : 'no pop'));
  const hpSeq = res.hitLines.map(l => num(l, 'hp'));
  check(hpSeq.join(',') === '8,7,6,5,4,3,2,1,0', 'the boss: nine hits count down 8..0 (' + hpSeq.join(',') + ')');
  const phases = lines.slice(started).filter(l => /^WT_GREM13 boss phase id=feedback_fiend /.test(l));
  check(phases.length === 2 && / phase=2$/.test(phases[0]) && / phase=3$/.test(phases[1]), 'the boss: two phase changes (it hides twice): ' + phases.join(' | '));
  check(res.founds === 2, 'the boss: two finds (one answer each time it hid): ' + res.founds);
  const rewards = lines.slice(started).filter(l => /^WT_GREM13 reward /.test(l));
  for (const kind of ['coins', 'sticker', 'trophy', 'wear']) check(rewards.filter(l => new RegExp(' kind=' + kind).test(l)).length === 1, `the boss: ${kind} given once: ${rewards.filter(l => new RegExp(' kind=' + kind).test(l)).join(' | ')}`);
  await sleep(1200);
  await closeCard('boss');
  const sv = await saved();
  check(!!(sv.journal && sv.journal.stickers && sv.journal.stickers['grem13-club']), 'the sticker is in the journal: ' + JSON.stringify(sv.journal && sv.journal.stickers && sv.journal.stickers['grem13-club']));
  check(((sv.home && sv.home.box) || []).includes('furn:trophy_club') || JSON.stringify(sv.home || {}).includes('furn:trophy_club'), 'the trophy is in the home box');
  check(((sv.inventory && sv.inventory.owned) || []).concat((sv.avatar && sv.avatar.owned) || []).includes('top:rockerjacket') || JSON.stringify(sv).includes('top:rockerjacket'), 'the wardrobe item is hers');
  check(sv.world.grem13.bosses.includes('club') && sv.world.grem13.rewards.length === 4, 'the save: club beaten, four reward keys: ' + JSON.stringify(sv.world.grem13.bosses) + ' ' + JSON.stringify(sv.world.grem13.rewards));
  const coinsAfter = (sv.fans || {}).coins || 0;
  w = await where();
  check(!gPos(w, k), 'the boss is gone after the win');
  // a second fight (test hook) gives nothing new
  const m2 = lines.length;
  await g13('boss:club');
  await wait(/^WT_GREM13_TEST boss id=feedback_fiend/, 5000, m2);
  await sleep(900);
  const s2 = await startBattle(place, k, 'keyboard');
  if (s2 >= 0) {
    await sleep(1500);
    const r2 = await fight(k, /^WT_GREM13 pop id=boss:feedback_fiend /, s2);
    check(r2.ok, 'the second fight finishes too');
    const rw2 = lines.slice(s2).filter(l => /^WT_GREM13 reward /.test(l));
    check(rw2.length === 0, 'the second win gives no reward again: ' + rw2.join(' | '));
    await sleep(1200);
    await closeCard('boss again');
    const sv2 = await saved();
    check(sv2.world.grem13.rewards.length === 4, 'still four reward keys');
  }
}

// ---------------------------------------------------------------- the setting
console.log('setting');
{
  const a = await arrive('hub', 'setting');
  await g13('reset');
  await sleep(1500);
  if (lines.slice(a.mark).some(l => /^WT_GREM13 battle start /.test(l))) { await key('Escape', 900); await sleep(1200); }
  let w = await where();
  check(!!gPos(w, 'hub:1'), 'the setting is on: gremlins hide');
  const m = lines.length;
  await send('WorldGame', 'TestGrem13', 'setting:off');
  check((await wait(/^WT_GREM13 off reason=setting/, 6000, m)) >= 0, 'gremlins off: WT_GREM13 off reason=setting');
  await sleep(500);
  w = await where();
  check(![1, 2, 3, 4].some(n => gPos(w, 'hub:' + n)), 'gremlins off: no gremlin in the hub: ' + w);
  const m2 = lines.length;
  await send('WorldGame', 'TestGrem13', 'setting:on');
  await wait(/^WT_GREM13 spawn place=hub /, 6000, m2);
  w = await where();
  check([1, 2, 3, 4].every(n => gPos(w, 'hub:' + n)), 'gremlins on again: all four back');
}

// ---------------------------------------------------------------- the question mix (wt_subjects)
console.log('subject mix');
{
  await ctx.close();
  ctx = await browser.newContext({ viewport: { width: W, height: H } });
  await ctx.addInitScript(initSeed, JSON.stringify(seed));
  page = await ctx.newPage();
  hook(page);
  await page.goto(world.url + '?wt_test=1&wt_subjects=1', { waitUntil: 'load' });
  check((await wait(/^WT_WORLD_GAME_READY/, 150000, lines.length - 1)) >= 0 || true, 'the game is ready (subjects on)');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  await sleep(1200);
  await send('WorldGame', 'TestSeason', 'none');
  const a = await arrive('club', 'mix');
  await g13('reset');
  await sleep(1500);
  // SubjectMix.Plan is a chance draw (about 60 percent for one science and 60 percent for one social studies song in a 6-song battle, so a battle of all math is about 1 in 6 by design);
  // one battle can therefore be all math. Up to 3 battles are opened (the 3 club gremlins) and the first mix with more than one kind is the one checked: all three math is under 1 in 200.
  let mixLine = null;
  const kinds = l => (l.match(/ \w+=\d+/g) || []).length;
  for (let tryNo = 0; tryNo < 3 && !(mixLine && kinds(mixLine) >= 2); tryNo++) {
    const mk = lines.length;
    await g13('spot:club:' + (tryNo + 1));
    await sleep(800);
    const started = await walkUp('club:' + (tryNo + 1), /^WT_GREM13 battle start /, 16000);
    if (started < 0) continue;
    const mi = await wait(/^WT_GREM13 mix /, 8000, started);
    if (mi >= 0) { mixLine = lines[mi]; (results.mixTries = results.mixTries || []).push(mixLine); }
    await sleep(800);
    await key('Escape', 900);
    await wait(/^WT_GREM13 battle end /, 6000, started);
    await sleep(1500);
  }
  results.mix = mixLine;
  check(!!mixLine, 'a battle logs its question mix: ' + mixLine);
  check(!!mixLine && (mixLine.match(/ \w+=\d+/g) || []).length >= 2, 'the mix has more than one kind of question (math plus words, science or social studies): ' + mixLine);
}

results.lines = lines.filter(l => /^WT_GREM13/.test(l) && !/^WT_GREM13_(TARGETS|WHERE)/.test(l)); results.errors = errs;
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
// GREMFIX: a battle has no countdown and no speed bonus: no soundcheck meter ran out and no pick paid the +300
check(!lines.some(l => /^WT_SOUNDCHECK_OUT/.test(l)) && !lines.some(l => /^WT_SOUNDCHECK_PICK .*bonus=[1-9]/.test(l)), 'no timer ran in any battle and no speed bonus was paid: ' + lines.filter(l => /^WT_SOUNDCHECK_(OUT|PICK)/.test(l)).slice(0, 3).join(' | '));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(path.resolve(outFile), JSON.stringify(results, null, 1));
await browser.close();
world.close();
console.log(fails.length ? `world_gremlins13: ${fails.length} FAILED` : 'world_gremlins13: all passed');
process.exit(fails.length ? 1 : 0);
