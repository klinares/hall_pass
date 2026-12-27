// Stage 12.5 (STREETB): heap per street. For each venue: in and out of the street 3 times by clicking the gates, wasm and JS heap (after a GC) and the game's own WT_MEM numbers sampled in the street and back in the venue; frame gaps over 100 ms counted for 3 s after each arrival. node Tests/Web/world_streets125_heap.mjs --dir <site> --venues club,theater --gpu d3d11 --out heap.json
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
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'streets125-shots')));
const outFile = opt('--out', '');
// STREETB: add your four here ({ id }); the gate and back spots come from the build's streets125.json
const VENUES = ['coffee', 'records', 'rec', 'rooftop', 'club', 'theater', 'festival', 'arena'];
const venues = opt('--venues', 'coffee,records,rec,rooftop').split(',').filter(v => VENUES.includes(v));
// Crew_1's spot in each street (STREETB: add yours; unknown venues walk to the WT_WORLD_ROUTES crew1 spot if the game logs one)
const CREW1 = { coffee: [-3.4, 1.2], records: [-3.0, 2.0], rec: [-4.6, -1.0], rooftop: [-3.2, 3.0], club: [-5.8, 2.5], theater: [-12.0, 2.7], arena: [-6.6, 2.4], festival: [-0.4, 2.4] };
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
      { const [rx, fz] = await camTurn(page, lines, dx, dz, down, 0.4); await set('KeyD', rx > 0.4); await set('KeyA', rx < -0.4); await set('KeyW', fz > 0.4); await set('KeyS', fz < -0.4); }   // CAM37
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
const MB = v => (v / 1048576).toFixed(1);
const sample = async label => {
  await sleep(2500);
  const s = await page.evaluate(() => { if (window.gc) window.gc(); const inst = window.__wtInstance; return { jsHeap: (performance.memory || {}).usedJSHeapSize || 0, wasmHeap: inst && inst.Module && inst.Module.HEAPU8 ? inst.Module.HEAPU8.length : 0 }; });
  const m0 = lines.length;
  await page.evaluate(t => window.__wtInstance.SendMessage('WorldGame', 'TestMem', t), label);
  const mi = await wait(/^WT_MEM tag=/, 5000, m0);
  if (mi >= 0) for (const kv of lines[mi].matchAll(/ (\w+)=(\d+)/g)) s['u_' + kv[1]] = +kv[2];
  s.label = label;
  console.log(`  ${label.padEnd(22)} wasm ${MB(s.wasmHeap).padStart(6)} MB  js ${MB(s.jsHeap).padStart(6)} MB | mono ${s.u_mono}/${s.u_monoHeap} native ${s.u_native} reserved ${s.u_reserved} objects ${s.u_objects} meshes ${s.u_meshes} tex ${s.u_textures}`);
  return s;
};
const gaps = async (t0) => { await sleep(3000); return await page.evaluate(t => window.__gaps.filter(g => g[0] > t).map(g => Math.round(g[1])), t0); };
for (const v of venues) {
  console.log('venue ' + v);
  const e = entry(v);
  if (!check(!!e, v + ': entry')) continue;
  await arrive(v, v);
  const out = { street: [], venue: [], gaps: [] };
  out.venue.push(await sample(v + ' venue start'));
  for (let k = 1; k <= 3; k++) {
    const m = lines.length;
    await sleep(500);
    const tIn = await page.evaluate(() => performance.now());
    if (!(await clickGate('venue', v, v + ' in ' + k))) break;
    if (!check((await wait(new RegExp('^WT_STREET125 enter venue=' + v), 30000, m)) >= 0, v + ' enter ' + k)) break;
    const g = await gaps(tIn); out.gaps.push(g);
    out.street.push(await sample(v + ' street ' + k));
    const m2 = lines.length;
    if (!(await clickGate('street', v, v + ' out ' + k))) break;
    if (!check((await wait(new RegExp('^WT_STREET125 exit venue=' + v), 30000, m2)) >= 0, v + ' exit ' + k)) break;
    await sleep(1500);
    out.venue.push(await sample(v + ' venue ' + k));
  }
  results.venues[v] = out;
  const st = out.street.map(s => s.wasmHeap); const mono = out.street.map(s => s.u_mono || 0);
  const big = Math.max(...out.street.map(s => (s.u_mono || 0) + (s.u_native || 0)));
  check(st.length === 3 && st[2] <= st[1] + 1048576, v + ': wasm heap flat on the second and third visit (' + st.map(MB).join(', ') + ' MB)');
  check(out.street.length === 3 && Math.max(...out.street.map(s => s.u_native || 0)) - Math.min(...out.street.map(s => s.u_native || 0)) <= 8, v + ': native MB spread under 8 across visits');
  check(st.every(h => h <= 330 * 1048576), v + ': wasm heap at most 330 MB');
}
const bad = errs.filter(x => !/ERROR: Shader/.test(x));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(outFile, JSON.stringify(results, null, 1));
await browser.close(); world.close();
console.log(fails.length ? `heap: ${fails.length} FAILED` : 'heap: all passed');
process.exit(fails.length ? 1 : 0);
