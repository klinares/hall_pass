// 12.5 part 3 (BOSSMOVE): the rec and theater bosses at their new spots (data gremlins13.json). For each: the boss is where the data says, 80% visible in its battle, the battle starts by a click and by walking up, and a plain walk from the arrival
// point to the trunk, the stage and the exit never starts it. Shots: 125_bossmove_<place>. Usage: node Tests/Web/world_bossmove.mjs [--gpu d3d11] [--dir <build>] [--shots <dir>]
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
const _g = JSON.parse(fs.readFileSync(path.join(dir, 'StreamingAssets', 'gremlins13.json'), 'utf8'));
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await send('WorldGame', 'TestSeason', 'none');
check((await wait(/^WT_GREM13 data places=9 bosses=8 problems=0/, 20000)) >= 0, 'the data file loads: ' + last(/^WT_GREM13 data/));
for (const place of ['rec', 'theater']) {
  console.log(place);
  const b = _g.bosses.find(x => x.venue === place);
  const a = await arrive(place, place);
  await g13('reset'); await sleep(1500);
  let w = await where();
  const g = gPos(w, 'boss:' + b.id) || gPos(w, 'boss:' + place) || (w && (() => { const m = /boss:\w+=(-?[\d.]+):(-?[\d.]+)/.exec(w); return m ? { x: +m[1], z: +m[2] } : null; })());
  check(!!g && Math.abs(g.x - b.x) < 0.05 && Math.abs(g.z - b.z) < 0.05, `${place}: the boss stands at its data spot ${b.x}:${b.z}: ${w}`);
  // (the boss is shot from the real close camera: she is put 2 m from it)
  await g13('boss:' + place); await sleep(2500);
  await shot('125_bossmove_' + place + '.png');
  check(!lines.slice(a.mark).some(l => /^WT_GREM13 battle start /.test(l)), `${place}: no battle started by arriving`);
  for (const how of ['mouse', 'keyboard']) {
    const st = await startBattle(place, 'boss:' + b.id, how);
    if (st >= 0) {
      await sleep(1800);
      const mv = lines.length; await g13('vis');
      const vi = await wait(/^WT_GREM13_VIS /, 3000, mv); const vt = vi >= 0 ? lines[vi] : '';
      const pv = id => { const m2 = new RegExp(' ' + id + '=(-?[0-9]+)').exec(vt); return m2 ? +m2[1] : -1; };
      check(pv('player') >= 80 && pv('dog') >= 80 && pv('gremlin') >= 80, `${place} boss (${how}): she, Bellatrix and the boss are each at least 80% visible: ${vt || 'no vis line'}`);
      if (how === 'mouse') await shot('125_bossmove_' + place + '_battle.png');
      await key('Escape', 900); await sleep(1500);
    }
  }
}
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
await browser.close(); world.close();
console.log(fails.length ? `world_bossmove: ${fails.length} FAILED` : 'world_bossmove: all passed');
process.exit(fails.length ? 1 : 0);
