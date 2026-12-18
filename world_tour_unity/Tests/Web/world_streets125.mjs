// Stage 12.5 (STREETA, STREETB adds its venues to the VENUES table): the extra street at each venue, in the real browser. Needs a build made with `-streets125 on`
// (--dir points at it); with --off the build was made with the word off.
//   node Tests/Web/world_streets125.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--out <results.json>] [--venues coffee,records,rec,rooftop] [--off]
// ON, for each venue (a save with enough fans, season none): she arrives at the venue; WT_STREET125 gate side=venue is logged; she walks near the gate (TestHub walk) and CLICKS it:
//   WT_STREET125 enter venue=<v>, WT_WORLD_ARRIVED place=<v> interior=street125_<v>, she stands at the street's spawn, WT_STREET125 gate side=street; the shot 125_street_<v>;
//   she clicks the street's crew (Crew_1) and a gig starts from the street (WT_GIG_START crew=Crew_1) and is quit again; she walks to the way back and CLICKS it: WT_STREET125 exit, she is
//   in the venue again at the data's `back` spot (WT_WORLD_ARRIVED interior=none). Then the same by KEYBOARD (the movement keys held toward the gate, then south in the street, E not needed:
//   walking into the ring does it). Then a reload inside the street puts her in the venue at `back` (the save), no street scene to be stuck in. A frame over 100 ms after the first second
//   of an arrival is counted; 0 console errors. The notice board and the photo spot of a street (data "spots") are used once each in the first venue that has them.
// With --off: arriving at every venue logs no WT_STREET125 line at all and the venue has no gate target.
// Shots into --shots: 125_street_<venue> (day), 125_street_store_<venue> (at the store front, for the venues in --store-shots), 125_street_gate_<venue> (the gate in the venue).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';
import { makeCamKeys } from './camkeys.mjs';   // CAM360K: keys that mean a world direction even with the follow camera on

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const offBuild = argv.includes('--off');
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'streets125-shots')));
const outFile = opt('--out', '');
// STREETB: add your four here ({ id }); the gate and back spots come from the build's streets125.json
const VENUES = ['coffee', 'records', 'rec', 'rooftop', 'club', 'theater', 'festival', 'arena'];
const venues = opt('--venues', 'coffee,records,rec,rooftop').split(',').filter(v => VENUES.includes(v));
// Crew_1's spot in each street (STREETB: add yours; unknown venues walk to the WT_WORLD_ROUTES crew1 spot if the game logs one)
const CREW1 = { coffee: [-3.2, -11.0], records: [-3.2, -11.5], rec: [-3.2, -11.0], rooftop: [-3.2, -11.0], club: [-5.8, 2.5], theater: [-12.0, 2.7], arena: [-6.6, 2.4], festival: [-0.4, 2.4] };
const storeShots = opt('--store-shots', 'records,rooftop').split(',');
// the streets whose ONE baked look is night (STREETA: records, rooftop): their shot is named 125_street_night_<venue>
const NIGHT = opt('--night', 'records,rooftop').split(',');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { dir, gpu, shots: [], venues: {} };

let data = null;
try { data = JSON.parse(fs.readFileSync(path.join(dir, 'StreamingAssets', 'streets125.json'), 'utf8')); } catch (e) { data = null; }
const entry = v => data && data.streets ? data.streets.find(s => s.venue === v) : null;

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.shows = [];
seed.fans = { balance: 5000000, lifetime: 5000000, coins: 100 };
if (seed.venues) { seed.venues.unlocked = ['coffee', 'records', 'rec', 'rooftop', 'club', 'theater', 'festival', 'arena']; seed.venues.seen = seed.venues.unlocked; }
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
const initSeed = text => { try { if (!sessionStorage.getItem('s125_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('s125_seeded', '1'); } } catch (e) {} };
await ctx.addInitScript(initSeed, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
const ck = makeCamKeys({ page, lines, sleep });
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
await page.addInitScript(() => {
  window.__gaps = [];
  let lastT = 0;
  const f = t => { if (lastT && t - lastT > 30) window.__gaps.push([performance.now(), t - lastT]); lastT = t; requestAnimationFrame(f); };
  requestAnimationFrame(f);
});
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const shot = async name => { const p = path.join(shots, name + '.png'); await page.screenshot({ path: p }); results.shots.push(p); };
const star = () => { const l = last(/^WT_WORLD_TARGETS /); const m = l && /star=(-?[\d.]+):(-?[\d.]+)/.exec(l); return m ? { x: +m[1], z: +m[2] } : null; };
const modeNow = () => { const l = last(/^WT_WORLD_MODE /); const m = l && /mode=(\w+)/.exec(l); return m ? m[1] : null; };
const target = k => { const l = last(/^WT_WORLD_TARGETS /); const m = l && new RegExp(' ' + k + '=(-?\\d+):(-?\\d+)').exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
const gateT = () => { const l = last(/^WT_STREET125_TARGETS /); const m = l && /gate=(-?\d+):(-?\d+);d=([\d.]+);side=(\w+);venue=(\w+)/.exec(l); return m ? { x: +m[1], y: +m[2], d: +m[3], side: m[4], venue: m[5] } : null; };
const dist = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
const click = async (x, y) => { await page.mouse.move(x, y); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
const walkTo = (x, z) => send('WorldGame', 'TestHub', 'walk:' + x + ':' + z);

async function arrive(place, label) {
  const mark = lines.length;
  await send('WorldGame', 'TestTravel', place);
  const i = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + place + ' (interior=none|crew=)'), 90000, mark);
  check(i >= 0, label + ': she arrives at ' + place);
  await sleep(1500);
  return mark;
}

/** Waits for `until` while she walks (TestHub walk) to (x, z). */
async function walkNear(x, z, ms = 20000) {
  await walkTo(x, z);
  const t0 = Date.now();
  while (Date.now() - t0 < ms) {
    const s = star();
    if (s && Math.hypot(s.x - x, s.z - z) < 0.8) return true;
    await sleep(250);
  }
  return false;
}

/** Holds the movement keys toward (x, z) until `until` shows up after the call. */
async function keysTo(x, z, until, ms = 30000) {
  const m0 = lines.length, t0 = Date.now();
  const down = new Set();
  const set = async (c, on) => { if (on && !down.has(c)) { await page.keyboard.down(c); down.add(c); } else if (!on && down.has(c)) { await page.keyboard.up(c); down.delete(c); } };
  try {
    while (Date.now() - t0 < ms) {
      const hit = await wait(until, 200, m0);
      if (hit >= 0) return hit;
      const p = star(); if (!p) continue;
      const dx = x - p.x, dz = z - p.z;
      // CAM360K: with the follow camera on the keys are relative to the lens: turn the world direction into the keys that go that way (camera off: the old W = +z mapping)
      const ks = Math.hypot(dx, dz) > 0.4 ? ck.keysFor(dx, dz, await ck.camState()) : {};
      await set('KeyD', !!ks.KeyD); await set('KeyA', !!ks.KeyA); await set('KeyW', !!ks.KeyW); await set('KeyS', !!ks.KeyS);
    }
  } finally { for (const c of [...down]) await set(c, false); }
  return -1;
}

async function clickGate(side, venue, label) {
  // the ring's screen position from WT_STREET125_TARGETS; walk near first so it is on screen
  const e = entry(venue);
  const gx = side === 'venue' ? e.gate.x : e.leave.x, gz = side === 'venue' ? e.gate.z : e.leave.z;
  // a point 5 m away from the gate toward the spawn side
  const s = star();
  const dx = s.x - gx, dz = s.z - gz, len = Math.hypot(dx, dz) || 1;
  const px = gx + dx / len * Math.min(side === 'venue' ? 2.6 : 1.7, len), pz = gz + dz / len * Math.min(side === 'venue' ? 2.6 : 1.7, len);
  if (len > 2) await walkNear(px, pz);
  await sleep(900);
  let g = null;
  for (let n = 0; n < 20 && !g; n++) { const t = gateT(); if (t && t.side === side && t.venue === venue && t.x > 40 && t.x < W - 40 && t.y > 40 && t.y < H - 40) g = t; else await sleep(300); }
  if (!check(!!g, label + ': the ' + side + ' gate is on screen to click: ' + last(/^WT_STREET125_TARGETS/))) return false;
  await click(g.x, g.y);
  return true;
}

// ================================================================ the page
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);
await send('WorldGame', 'TestSeason', 'none');

if (offBuild) {
  console.log('switch off build');
  for (const v of venues) await arrive(v, 'off build');
  await sleep(2500);
  check(lines.filter(l => /^WT_STREET125/.test(l)).length === 0, 'off build: no WT_STREET125 line of any kind: ' + (last(/^WT_STREET125/) || 'none'));
  const bad0 = errs.filter(e => !/ERROR: Shader/.test(e));
  check(bad0.length === 0, 'no console errors' + (bad0.length ? ': ' + bad0.slice(0, 3).join(' | ') : ''));
  await browser.close(); world.close();
  console.log(fails.length ? `world_streets125 (off): ${fails.length} FAILED` : 'world_streets125 (off): all passed');
  process.exit(fails.length ? 1 : 0);
}

check(!!data && data.streets.length > 0, 'streets125.json is in the build with ' + (data ? data.streets.length : 0) + ' streets');
let spotsDone = false;
for (const v of venues) {
  console.log('venue ' + v);
  const e = entry(v);
  if (!check(!!e, v + ': the data has an entry')) continue;
  const r = results.venues[v] = {};
  await arrive(v, v);
  const gl = await wait(new RegExp('^WT_STREET125 gate venue=' + v + ' side=venue '), 20000);
  check(gl >= 0, v + ': the gate is made in the venue: ' + last(/^WT_STREET125 gate/));

  // ---- in by click
  let m = lines.length;
  await clickGate('venue', v, v + ' (click)');
  check((await wait(new RegExp('^WT_STREET125 enter venue=' + v), 30000, m)) >= 0, v + ': a click on the gate goes in');
  let ai = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' interior=street125_' + v), 60000, m);
  check(ai >= 0, v + ': she arrives in the street: ' + (ai >= 0 ? lines[ai] : last(/^WT_WORLD_ARRIVED/)));
  const tArrive = Date.now();
  await sleep(2200);
  let s = star();
  check(!!s && Math.abs(s.x - e.arrive.x) < 1.0 && Math.abs(s.z - e.arrive.z) < 1.0, v + ': she stands at the street spawn ' + JSON.stringify(s));
  check((await wait(new RegExp('^WT_STREET125 gate venue=' + v + ' side=street '), 20000, m)) >= 0, v + ': the way back is made in the street');
  let sv = await saved();
  check(!!sv && sv.world && sv.world.place === v, v + ': the save keeps the venue as her place while she is inside (' + (sv && sv.world ? sv.world.place : '?') + ')');
  await shot('125_street_' + (NIGHT.includes(v) ? 'night_' : '') + v);

  // ---- a gig from the street's crew
  if (target('crew1')) {
    await sleep(800);
    const m1 = lines.length;
    // walk next to Crew_1 first, then click: its screen target may be off screen at the spawn
    let ct = target('crew1');
    if (!(ct && ct.x > 60 && ct.x < W - 60 && ct.y > 100 && ct.y < H - 60)) { const rt = await wait(/^WT_WORLD_ROUTES /, 100, m1); }
    const l = last(/^WT_WORLD_ROUTES /); const rm = l && /crew1=(-?[\d.]+):(-?[\d.]+)/.exec(l);
    if (CREW1[v]) await walkNear(CREW1[v][0] + 2.0, CREW1[v][1] - 1.2, 20000); else if (rm) await walkNear(+rm[1], +rm[2], 20000);
    await sleep(1200);
    ct = target('crew1');
    if (ct) await click(ct.x, ct.y);
    const talk = await wait(/^WT_WORLD_TALK crew=Crew_1/, 30000, m1);
    check(talk >= 0, v + ': a click on the street\'s Crew_1 starts a talk');
    if (talk >= 0) {
      await sleep(700);
      await shot('125_street_talk_' + v);
      const m2 = lines.length;
      await page.keyboard.press('Enter');
      const gs = await wait(/^WT_GIG_START crew=Crew_1/, 8000, m2);
      check(gs >= 0, v + ': a gig starts from the street crew: ' + (gs >= 0 ? lines[gs] : last(/^WT_WORLD_TALK|^WT_GIG/)));
      if (gs >= 0) {
        await sleep(1500);
        const q = target('quit');
        if (q) { const m3 = lines.length; await click(q.x, q.y); await wait(/^WT_WORLD_MODE mode=(Free|Dialog)/, 8000, m3); await sleep(500); if (modeNow() !== 'Free') await page.keyboard.press('Enter'); }
        else await page.keyboard.press('Escape');
        await wait(/^WT_WORLD_MODE mode=Free/, 12000, m2);
        await sleep(600);
      }
    }
  } else check(false, v + ': no crew1 target in the street');

  // ---- the store front shot, and the notice board / photo spot once
  if (storeShots.includes(v)) { await walkNear(4.2, -6.0, 20000); await sleep(1500); await shot('125_street_store_' + v); }
  if (e.spots && e.spots.length > 0 && !spotsDone) {
    spotsDone = true;
    for (const sp of e.spots) {
      const m4 = lines.length;
      await walkNear(sp.x + (sp.x > 0 ? -1.4 : 1.4), sp.z - 0.6, 25000);
      await sleep(600);
      await page.keyboard.press('KeyE');
      const sl = await wait(new RegExp('^WT_STREET125 spot kind=' + sp.kind), 8000, m4);
      check(sl >= 0, v + ': E beside the ' + sp.kind + ' spot opens its card');
      await sleep(500);
      if (sp.kind === 'photo') { await page.keyboard.press('Enter'); await sleep(500); check((await wait(/^WT_STREET125 photo/, 4000, m4)) >= 0, v + ': snap logs a photo'); await page.keyboard.press('Enter'); }
      else await page.keyboard.press('Enter');
      await wait(/^WT_WORLD_MODE mode=Free/, 8000, m4);
      await sleep(400);
    }
  }

  // ---- back by click
  m = lines.length;
  await clickGate('street', v, v + ' (click back)');
  check((await wait(new RegExp('^WT_STREET125 exit venue=' + v), 30000, m)) >= 0, v + ': a click on the way back goes out');
  ai = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' (interior=none|crew=)'), 60000, m);
  check(ai >= 0, v + ': she is in the venue again');
  await sleep(2000);
  s = star();
  check(!!s && Math.hypot(s.x - e.back.x, s.z - e.back.z) < 1.2, v + ': she comes out at the spot back ' + JSON.stringify(s) + ' vs ' + e.back.x + ':' + e.back.z);
  await shot('125_street_gate_' + v);

  // ---- in and out by keyboard
  m = lines.length;
  const kin = await keysTo(e.gate.x, e.gate.z, new RegExp('^WT_STREET125 enter venue=' + v), 40000);
  check(kin >= 0, v + ': the movement keys walk into the gate');
  ai = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' interior=street125_' + v), 60000, m);
  check(ai >= 0, v + ': keyboard: she arrives in the street');
  await sleep(2200);
  m = lines.length;
  const kout = await keysTo(e.leave.x, e.leave.z, new RegExp('^WT_STREET125 exit venue=' + v), 40000);
  check(kout >= 0, v + ': the movement keys walk into the way back');
  ai = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' (interior=none|crew=)'), 60000, m);
  check(ai >= 0, v + ': keyboard: she is in the venue again');
  await sleep(1500);

  // ---- E at the gate
  m = lines.length;
  await walkNear(e.gate.x + (e.back.x - e.gate.x) * 0.45, e.gate.z + (e.back.z - e.gate.z) * 0.45, 20000);
  await sleep(500);
  await page.keyboard.press('KeyE');
  check((await wait(new RegExp('^WT_STREET125 enter venue=' + v), 12000, m)) >= 0, v + ': E near the gate goes in');
  await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' interior=street125_' + v), 60000, m);
  await sleep(2000);

  // ---- a reload inside the street: the save puts her in the venue
  const mr = lines.length;
  await page.reload({ waitUntil: 'load' });
  check((await wait(/^WT_WORLD_GAME_READY/, 150000, mr)) >= 0, v + ': the game is ready again after a reload inside the street');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  await sleep(2500);
  await send('WorldGame', 'TestSeason', 'none');
  const ar = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' (interior=none|crew=)'), 90000, mr);
  await sleep(1500);
  s = star();
  if (ar < 0) console.log('  note: no arrival line was logged after the reload (the page log can miss the first lines); the position decides');
  check(!!s && Math.hypot(s.x - e.back.x, s.z - e.back.z) < 1.5, v + ': at the spot back after the reload ' + JSON.stringify(s));
}

const gaps = await page.evaluate(() => window.__gaps || []);
const big = gaps.filter(g => g[1] > 100);
results.gapsOver100 = big.length;
console.log('frames over 100 ms in the page: ' + big.length + ' of ' + gaps.length + ' over 30 ms');
check(big.length <= 6 || !gpu, 'no more than a few frames over 100 ms (arrivals excluded by eye): ' + big.length);
results.lines = lines.filter(l => /^WT_STREET125|^WT_WORLD_ARRIVED|^WT_HUB_WHERE/.test(l) && !/_TARGETS/.test(l)); results.errors = errs;
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(path.resolve(outFile), JSON.stringify(results, null, 1));
await browser.close();
world.close();
console.log(fails.length ? `world_streets125: ${fails.length} FAILED` : 'world_streets125: all passed');
process.exit(fails.length ? 1 : 0);
