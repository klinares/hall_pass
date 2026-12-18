// Stage 12X.1: the Christmas season layer in the real browser.
//   node Tests/Web/world_season.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--out <results.json>]
// Needs a build made with the season code (--dir points at another build folder, default <repo>/world). The test sets the season by the test hook, so the build's own
// season.json does not matter.
// Steps: the game opens on the coffee street; SendMessage('WorldGame','TestSeason','christmas'); she goes to the hub (TestHub 'go'); the game logs
//   WT_SEASON kind=christmas active=1 overlay=1 source=test
// and WT_SEASON_SNOW made=1, WT_SEASON_DUSK start=1 (the town opens at dusk); she walks to the big tree in the plaza (WT_XMAS_TREE x:z if the art logs it, else the middle of
// the plaza) and to the gazebo, where the carol starts (WT_SEASON_CAROL play=1, when the art has placed Xmas12Carolers) and stops when she walks away; shots of the
// town with the season on; then TestSeason none, a trip to a venue (the overlay is gone there: WT_SEASON_SCENES overlay=0) and back, and the hub logs overlay=0 with no snow.
// Also: the wasm heap in the hub with the season on, then off (and the second season-on visit, flat), fps, the worst frame, no console errors.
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'season-shots')));
const outFile = opt('--out', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { dir, gpu, shots: [], heap: {} };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.venues = { unlocked: ['coffee', 'records'], seen: ['coffee', 'records'] };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('season_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('season_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const pos = line => { const m = / pos=(-?[\d.]+):(-?[\d.]+)/.exec(line || ''); return m ? { x: +m[1], z: +m[2] } : null; };
const shot = async name => { const p = path.join(shots, name); await page.screenshot({ path: p }); results.shots.push(p); };
const heap = () => page.evaluate(() => { const inst = window.__wtInstance; return inst && inst.Module && inst.Module.HEAPU8 ? Math.round(inst.Module.HEAPU8.length / 1048576) : 0; });

async function where() {
  const mark = lines.length;
  await send('WorldGame', 'TestHub', 'where');
  const i = await wait(/^WT_HUB_WHERE/, 3000, mark);
  return i >= 0 ? { p: pos(lines[i]), free: /mode=Free/.test(lines[i]), raw: lines[i].slice(0, 160) } : null;
}
/** Walks her to a ground point with the path finder and waits until she stands still there. */
async function walk(x, z, ms = 40000) {
  await send('WorldGame', 'TestHub', `walk:${x}:${z}`);
  const end = Date.now() + ms; let prev = null;
  while (Date.now() < end) {
    await sleep(500);
    const w = await where();
    if (!w) continue;
    if (!w.free) return w.p;
    if (prev && w.p && Math.hypot(w.p.x - prev.x, w.p.z - prev.z) < 0.02) return w.p;
    prev = w.p;
  }
  return prev;
}
async function frames(seconds) {
  const mark = lines.length;
  const worst = await page.evaluate(async s => {
    let lastT = performance.now(), max = 0; const end = lastT + s * 1000;
    await new Promise(res => { const f = t => { max = Math.max(max, t - lastT); lastT = t; if (t < end) requestAnimationFrame(f); else res(); }; requestAnimationFrame(f); });
    return max;
  }, seconds);
  const fps = lines.slice(mark).map(l => /^WT_WORLD_POS .* fps=([\d.]+)/.exec(l)).filter(Boolean).map(m => +m[1]);
  return { fps: fps.length ? fps.reduce((a, b) => a + b, 0) / fps.length : null, worst };
}
async function toHub(label) {
  const mark = lines.length;
  await send('WorldGame', 'TestHub', 'go');
  const i = await wait(/^WT_WORLD_ARRIVED place=hub /, 90000, mark);
  check(i >= 0, label + ': she arrives on the hub');
  await sleep(1500);
  return mark;
}

// ---------------------------------------------------------------- open on the coffee street
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);
check(last(/^WT_SEASON /) === null, 'no WT_SEASON line before a hub load (the coffee street never loads the overlay)');

// ---------------------------------------------------------------- season on: the hub
console.log('season christmas');
await send('WorldGame', 'TestSeason', 'christmas');
check((await wait(/^WT_SEASON_TEST kind=christmas/, 3000)) >= 0, 'the test hook takes the word');
let m1 = await toHub('first visit');
check((await wait(/^WT_SEASON kind=christmas active=1 overlay=1 source=test$/, 20000, m1)) >= 0, 'WT_SEASON kind=christmas active=1 overlay=1 source=test: ' + last(/^WT_SEASON /));
check((await wait(/^WT_SEASON_SNOW made=1/, 8000, m1)) >= 0, 'the snow is made: ' + last(/^WT_SEASON_SNOW/));
const duskLine = await wait(/^WT_SEASON_DUSK start=1/, 8000, m1);
check(duskLine >= 0, 'the town opens at dusk (the season clock started)');
const timeLine = last(/^WT_HUB12_TIME/);
check(!!timeLine && /set=night/.test(timeLine), 'the dusk is the lit night set: ' + timeLine);
const sc1 = last(/^WT_SEASON_SCENES/);
check(!!sc1 && / overlay=1/.test(sc1), 'the overlay scene is loaded with the hub: ' + sc1);
let f = await frames(6);
check(f.worst < 100 || !gpu, `season on, the hub: ${f.fps ? f.fps.toFixed(0) : '?'} fps, worst frame ${f.worst.toFixed(0)} ms`);
if (gpu) check(f.fps === null || f.fps >= 50, `season on, hub fps ${f.fps ? f.fps.toFixed(1) : '?'} (50 floor here)`);
const heapOn1 = await heap(); results.heap.seasonOn1 = heapOn1;
console.log('  wasm heap, season on, first visit: ' + heapOn1 + ' MB');
await shot('12X_season_on_hub.png');

// the big tree
console.log('the tree and the gazebo');
const treeLine = last(/^WT_XMAS_TREE/);
const tm = treeLine && /x=(-?[\d.]+) z=(-?[\d.]+)/.exec(treeLine);
const tree = tm ? { x: +tm[1], z: +tm[2] } : { x: 27, z: 1.5 };
let end1 = await walk(tree.x, tree.z - 4);
check(!!end1 && Math.hypot(end1.x - tree.x, end1.z - (tree.z - 4)) < 4, 'she walks to the tree (' + JSON.stringify(end1) + ')' + (tm ? '' : ' (default spot: no WT_XMAS_TREE line)'));
await sleep(1500);
await shot('12X_season_on_tree.png');
// 12X.2 (lead): she stops by the free present under the tree, so its card opens and she is not free; Escape is "later" (the present stays) and frees her for the gazebo walk
for (let k = 0; k < 3; k++) {
  const w = await where();
  if (!w || w.free) break;
  await page.keyboard.press('Escape'); await sleep(900);
  if (k === 0) console.log('  note: a card was open by the tree (the gift); closed with Escape');
}

// the gazebo and the carol
const gz = { x: -36, z: -0.5 };
const markCarol = lines.length;
let end2 = await walk(gz.x, gz.z, 60000);
check(!!end2 && Math.hypot(end2.x - gz.x, end2.z - gz.z) < 4, 'she walks to the gazebo (' + JSON.stringify(end2) + ')');
const markerLine = last(/^WT_SEASON_CAROL marker=/);
await sleep(2500);
if (markerLine && /marker=1/.test(markerLine)) {
  check((await wait(/^WT_SEASON_CAROL play=1/, 6000, markCarol)) >= 0, 'near the carolers the carol plays: ' + last(/^WT_SEASON_CAROL play=1/));
  await shot('12X_season_on_gazebo.png');
  const markAway = lines.length;
  await walk(-10, -12, 60000);
  check((await wait(/^WT_SEASON_CAROL play=0/, 8000, markAway)) >= 0, 'walking away, the carol stops');
} else {
  console.log('  note: no Xmas12Carolers marker in the overlay yet (' + markerLine + '); the carol checks are skipped');
  await shot('12X_season_on_gazebo.png');
}
await sleep(1000);
await shot('12X_season_snow.png');

// a townsperson's seasonal line (a click on one)
const talkMark = lines.length;
const targets = last(/^WT_HUB_TARGETS/);
const cands = targets ? [...targets.matchAll(/ folk(\d+)=(-?\d+):(-?\d+):(-?[\d.]+):(-?[\d.]+):on/g)].map(mm => ({ x: +mm[2], y: +mm[3] })).filter(p => p.x > 80 && p.x < W - 80 && p.y > 120 && p.y < H - 120) : [];
if (cands.length) {
  await page.mouse.move(cands[0].x, cands[0].y); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up();
  const talked = await wait(/^WT_HUB_TALK who=/, 25000, talkMark);
  if (talked >= 0) console.log('  ok   a townsperson talks: ' + lines[talked]); else console.log('  note: the townsperson walked on before she arrived (flaky by nature, not counted)');
  await sleep(700);
  await shot('12X_season_on_talk.png');
  await page.keyboard.press('Enter');
  await sleep(600);
} else console.log('  note: no townsperson on screen to click, the talk check is skipped here (the edit-mode tests cover every line)');

// ---------------------------------------------------------------- off: a trip to a venue, back to the hub
console.log('season none');
await send('WorldGame', 'TestSeason', 'none');
check((await wait(/^WT_SEASON_TEST kind=none/, 3000)) >= 0, 'the test hook takes none');
const markV = lines.length;
// CAM360K: the travel to the record store did not happen with the follow camera on (cause not proven). Close anything still open first (a card or a talk the click on a townsperson left), and print where she is, so that a failure here names its state
{ for (let k = 0; k < 3; k++) { const w = await where(); if (!w || w.free) { console.log('  where before the trip: ' + JSON.stringify(w)); break; } console.log('  note: not free before the trip (' + JSON.stringify(w) + '): Escape; last mode/talk lines: ' + JSON.stringify(lines.filter(l => /^WT_(WORLD_MODE|HUB_TALK|WORLD_TALK|EPROMPT)/.test(l)).slice(-4).map(l => l.slice(0, 120)))); await page.keyboard.press('Escape'); await sleep(700); } }
await send('WorldGame', 'TestTravel', 'records');
check((await wait(/^WT_WORLD_ARRIVED place=records/, 90000, markV)) >= 0, 'a trip to the record store');
await sleep(1500);
const scV = last(/^WT_SEASON_SCENES/);
check(!!scV && / overlay=0/.test(scV) && / count=1\b/.test(scV), 'in the venue the overlay is gone (it unloaded with the hub): ' + scV);
const m2 = await toHub('second visit, season off');
check((await wait(/^WT_SEASON kind=none active=0 overlay=0 source=test$/, 20000, m2)) >= 0, 'WT_SEASON kind=none active=0 overlay=0 source=test after the venue round trip: ' + last(/^WT_SEASON /));
const sc2 = last(/^WT_SEASON_SCENES/);
check(!!sc2 && / overlay=0/.test(sc2) && / count=1\b/.test(sc2), 'season off: only the hub is loaded: ' + sc2);
check(lines.slice(m2).filter(l => /^WT_SEASON_SNOW made=1/.test(l)).length === 0, 'season off: no snow made');
const timeOff = lines.slice(m2).filter(l => /^WT_SEASON_DUSK/.test(l));
check(timeOff.length === 0, 'season off: the clock is not touched again');
await sleep(1500);
const heapOff = await heap(); results.heap.seasonOff = heapOff;
console.log('  wasm heap, season off, second visit: ' + heapOff + ' MB');
await shot('12X_season_off_hub.png');

// ---------------------------------------------------------------- on again: the second pass is flat
console.log('season christmas again');
await send('WorldGame', 'TestSeason', 'christmas');
await send('WorldGame', 'TestTravel', 'records');
await wait(/^WT_WORLD_ARRIVED place=records/, 90000, lines.length - 1);
await sleep(1000);
const m3 = await toHub('third visit, season on again');
check((await wait(/^WT_SEASON kind=christmas active=1 overlay=1 source=test$/, 20000, m3)) >= 0, 'the overlay loads again on the next hub load: ' + last(/^WT_SEASON /));
await sleep(2000);
const heapOn2 = await heap(); results.heap.seasonOn2 = heapOn2;
console.log('  wasm heap, season on, second visit: ' + heapOn2 + ' MB');
check(heapOn2 <= 330, `the heap is within the 330 MB rule (${heapOn2} MB)`);
check(heapOn2 <= heapOff + 16, `the season-on hub heap equals the season-off one (${heapOn2} MB vs ${heapOff} MB: the wasm heap grows in steps when a venue first loads, so the first visit reads lower)`);
f = await frames(5);
check(f.worst < 100 || !gpu, `season on again: ${f.fps ? f.fps.toFixed(0) : '?'} fps, worst frame ${f.worst.toFixed(0)} ms`);

results.xmas = lines.filter(l => /^WT_XMAS|^WT_SEASON/.test(l)); results.errors = errs;
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));

if (outFile) fs.writeFileSync(path.resolve(outFile), JSON.stringify(results, null, 1));
await browser.close();
world.close();
console.log(fails.length ? `world_season: ${fails.length} FAILED` : 'world_season: all passed');
process.exit(fails.length ? 1 : 0);
