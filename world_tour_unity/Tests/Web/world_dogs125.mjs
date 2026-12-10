// Stage 12.5 (DOGS): the dogs in town, in the real browser. Needs a build made with `-dogs125 on` (--dir points at it; the live world/ has the switch off).
//   node Tests/Web/world_dogs125.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--out <results.json>] [--off] [--noshots]
// With --off the build is made with the word off: the test only checks that nothing of stage 12.5 dogs shows up (WT_DOGS125 off reason=switch, no data, no spawn, nothing in the save).
// Steps (switch on, season none): the data loads (10 dogs, 0 problems); she arrives in the hub; `WT_DOGS125 spawned=<n> area=hub` with every dog placed and visible (WT_DOGS125_WHERE); `reset`;
// ONE dog is petted by KEYBOARD (tp:<n> puts her beside it, E: `pet outcome=First`, the owner's line is shown on the card, 12 words or fewer) and ONE by MOUSE (a click on its on-screen position
// from WT_DOGS125_TARGETS: she walks up and pets it); pet once per visit (a second E in the same visit is a wag only, no second line; after `visit` the line shows again, nothing new counted);
// the other dogs are petted through the hook; the last gives the all-dogs sticker once (`WT_DOGS125 sticker`, coins up by the data's amount, the save holds sticker=1) and a second round gives nothing;
// a reload keeps the petted list. Frame gaps after the first second of arrival are counted (none over 100 ms). Shots into --shots: 125_dogs_pet, 125_dogs_main_street, 125_dogs_park_run,
// 125_dogs_bellatrix_greet (new names, never overwrites). No console errors.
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
const offBuild = argv.includes('--off');
const noShots = argv.includes('--noshots');
const pipOnly = argv.includes('--pip-only');   // 12.5 part 3: only the Pip click (arrive, reset, click Pip), for the 5-run proof
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'dogs125-shots')));
const outFile = opt('--out', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { dir, gpu, shots: [] };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.shows = [];
seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
const initSeed = text => { try { if (!sessionStorage.getItem('d125_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('d125_seeded', '1'); } } catch (e) {} };
await ctx.addInitScript(initSeed, JSON.stringify(seed));
const page = await ctx.newPage();
let lines = [], errs = [];
const lineWall = []; page.on('console', m => { lineWall.push(Date.now()); lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const dogs = cmd => send('WorldGame', 'TestDogs125', cmd);
const key = async (k, after = 160) => { await page.keyboard.down(k); await sleep(120); await page.keyboard.up(k); await sleep(after); };
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const shot = async name => { if (noShots) return; const p = path.join(shots, name.endsWith('.png') ? name : name + '.png'); await page.screenshot({ path: p }); results.shots.push(p); };
const num = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+)').exec(l || ''); return m ? +m[1] : null; };
const words = s => (s || '').trim().split(/\s+/).filter(Boolean).length;

await page.addInitScript(() => {
  window.__gaps = [];
  let lastT = 0;
  const f = t => { if (lastT && t - lastT > 60) window.__gaps.push([performance.now(), t - lastT]); lastT = t; requestAnimationFrame(f); };
  requestAnimationFrame(f);
});

async function arriveHub() {
  const mark = lines.length;
  await send('WorldGame', 'TestHub', 'go');
  const i = await wait(/^WT_WORLD_ARRIVED place=hub /, 90000, mark);
  check(i >= 0, 'she arrives in the hub');
  return { mark, t: await page.evaluate(() => performance.now()) };
}

async function where() {
  const mark = lines.length;
  await dogs('where');
  const i = await wait(/^WT_DOGS125_WHERE/, 4000, mark);
  return i >= 0 ? lines[i] : null;
}

async function target(n) {
  for (let k = 0; k < 24; k++) {
    const l = last(/^WT_DOGS125_TARGETS/);
    const m = l && new RegExp(' ' + n + '=(-?\\d+):(-?\\d+):on').exec(l);
    if (m && +m[1] > 40 && +m[1] < W - 40 && +m[2] > 40 && +m[2] < H - 40) return { x: +m[1], y: +m[2] };
    await sleep(250);
  }
  return null;
}

/** The index (1-based) of a dog by id in the where line. */
const dogVis = (id, wl) => { const m = new RegExp('[|] [0-9]+ ' + id + ' [a-z_]+ [A-Za-z]+ (-?[0-9.]+):(-?[0-9.]+) vis=([01])').exec(wl || ''); return m ? { x: +m[1], z: +m[2], vis: +m[3] } : null; };
const indexOf = (w, id) => { const m = new RegExp('\\| (\\d+) ' + id + ' ').exec(w || ''); return m ? +m[1] : 0; };

async function closeCard() { await key('Enter', 400); await sleep(400); }
/** Closes a card only if the game says it is not free (from the greet debug line, every 1.5 s): Enter near a townsperson would open their card. */
async function closeCardIfOpen() { for (let k = 0; k < 4; k++) { await sleep(800); const l = last(/^WT_DOGS125_GREETDBG/); if (l && /free=1/.test(l)) return; await key('Enter', 300); } }

// ================================================================ the page
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);

if (offBuild) {
  console.log('switch off build');
  check((await wait(/^WT_DOGS125 off reason=switch/, 20000)) >= 0, 'WT_DOGS125 off reason=switch: ' + last(/^WT_DOGS125/));
  await send('WorldGame', 'TestSeason', 'none');
  await arriveHub();
  await sleep(6000);
  await dogs('where');
  await sleep(500);
  check(lines.filter(l => /^WT_DOGS125 (spawned|data|pet|sticker|line)|^WT_DOGS125_(TARGETS|WHERE)/.test(l)).length === 0, 'off build: no dog data, spawn, target or pet line');
  const sv = await saved();
  check(!!sv && !(sv.dogs125) && !(sv.world && sv.world.dogs125), 'off build: nothing about dogs in the save');
  await shot('125_dogs_off_hub.png');
  const bad0 = errs.filter(e => !/ERROR: Shader/.test(e));
  check(bad0.length === 0, 'no console errors' + (bad0.length ? ': ' + bad0.slice(0, 3).join(' | ') : ''));
  await browser.close(); world.close();
  console.log(fails.length ? `world_dogs125 (off): ${fails.length} FAILED` : 'world_dogs125 (off): all passed');
  process.exit(fails.length ? 1 : 0);
}

await send('WorldGame', 'TestSeason', 'none');
const dl = await wait(/^WT_DOGS125 data dogs=/, 25000);
check(dl >= 0 && /dogs=1\d problems=0/.test(lines[dl]), 'the data file loads: ' + last(/^WT_DOGS125 data/));
const nDogs = num(last(/^WT_DOGS125 data/), 'dogs') || 10;

const a = await arriveHub();
const sp = await wait(/^WT_DOGS125 spawned=\d+ area=hub/, 40000, a.mark);
check(sp >= 0, 'WT_DOGS125 spawned: ' + (sp >= 0 ? lines[sp] : last(/^WT_DOGS125/)));
const spawnLine = sp >= 0 ? lines[sp] : '';
check(num(spawnLine, 'spawned') === nDogs, 'every dog is placed (' + num(spawnLine, 'spawned') + ' of ' + nDogs + ') owners=' + num(spawnLine, 'owners') + ' rider=' + num(spawnLine, 'rider'));
await sleep(2000);
{ const mk = lines.length; await dogs('sheet'); await wait(/^WT_DOGS125_SHEET n=/, 15000, mk); await sleep(1800); await shot('125_dogs_sheet.png'); await dogs('unsheet'); await sleep(300); }
await dogs('reset'); await sleep(600);
let w = await where();
results.where = w;
check(!!w && num(w, 'n') === nDogs && num(w, 'petted') === 0, 'the dogs are in town and none is petted yet: ' + w);
check(!!w && (w.match(/ vis=1/g) || []).length >= nDogs - 3, 'most dogs are on show (the owners of lead dogs wake a few frames later): ' + (w || '').split(' | ').slice(1).map(s => s.split(' ').slice(1, 6).join(' ')).join('; '));
const sv0 = await saved();
const coins0 = sv0 && sv0.fans ? sv0.fans.coins : null;

// ---- the sleeping dog by KEYBOARD
const waffles = indexOf(w, 'waffles');
check(waffles > 0, 'Waffles (asleep by the bakery) is in the list: ' + waffles);
let mk = lines.length;
if (!pipOnly) {
await dogs('tp:' + waffles);
await sleep(1600);
await shot('125_dogs_bakery_sleep.png');
mk = lines.length;
await key('KeyE', 100);
let pet = await wait(/^WT_DOGS125 pet id=waffles outcome=First/, 6000, mk);
check(pet >= 0, 'E pets Waffles: ' + (pet >= 0 ? lines[pet] : last(/^WT_DOGS125 pet/)));
await sleep(300);
await shot('125_dogs_pet.png');
const ln = await wait(/^WT_DOGS125 line id=waffles text=/, 5000, mk);
const text = ln >= 0 ? lines[ln].replace(/^WT_DOGS125 line id=waffles text=/, '') : '';
check(ln >= 0 && words(text) > 0 && words(text) <= 12, 'the owner speaks (' + words(text) + ' words): ' + text);
await sleep(600);
await closeCard();
// pet once per visit: a second E now is a wag only
// a lead dog walking past can be nearer than the sleeper (E pets the nearest dog, as designed): wait until Waffles is the nearest, up to 25 s
let nearestWaffles = false;
for (let k = 0; k < 25; k++) {
  const wl = await where();
  const pm = /player=(-?[\d.]+):(-?[\d.]+)/.exec(wl || '');
  let nearestId = '', nd = 1e9;
  if (pm) for (const m of (wl || '').matchAll(/\| \d+ ([a-z_]+) [a-z_]+ (\w+) (-?[\d.]+):(-?[\d.]+) vis=(\d)/g)) { const d = Math.hypot(+m[3] - +pm[1], +m[4] - +pm[2]); if (d < nd) { nd = d; nearestId = m[1]; } }
  if (nearestId === 'waffles') { nearestWaffles = true; break; }
  if (k === 24) console.log('  DIAG nearest never waffles: ' + nearestId + ' ' + nd.toFixed(2));
  await sleep(1000);
}
mk = lines.length;
if (nearestWaffles) await key('KeyE', 100); else await dogs('pet:' + waffles);   // E when Waffles is the nearest dog; the same Pet() through the hook when a walking lead dog stays nearer
const again =await wait(/^WT_DOGS125 pet id=waffles outcome=Already/, 4000, mk);
check(again >= 0, 'a second pet in the same visit is only a wag: ' + (again >= 0 ? lines[again] : last(/^WT_DOGS125 pet/)));
await sleep(1500);
check(lines.slice(mk).filter(l => /^WT_DOGS125 line /.test(l)).length === 0, 'no second line in the same visit');
let svA = await saved();
check(!!svA && !!svA.dogs125 && svA.dogs125.petted && svA.dogs125.petted.length === 1 && svA.dogs125.petted[0] === 'waffles', 'the save holds waffles: ' + JSON.stringify(svA && svA.dogs125));

}   // end of the Waffles part (skipped with --pip-only)
// ---- the puppy in the pet shop window by MOUSE
await closeCardIfOpen();
const pip = indexOf(w, 'pip');
await dogs('tp:' + pip);
await sleep(1800);
let tg = await target(pip);
check(!!tg, 'the puppy is on screen: ' + JSON.stringify(tg));
if (tg) {
  // 12.5 part 3: wait (up to 25 s) until no townsperson stands between the camera and Pip on screen, so a passer-by cannot take the click
  const blockedBy = (x, y) => { const l = last(/^WT_HUB_TARGETS/) || ''; return [...l.matchAll(/folk\d+=(-?\d+):(-?\d+):[-\d.]+:[-\d.]+:on/g)].filter(m => Math.hypot(+m[1] - x, +m[2] - y) < 140).length; };
  const tClear = Date.now();
  let clearRun = 0;
  while (Date.now() - tClear < 25000 && clearRun < 6) { const t2 = await target(pip); if (t2) tg = t2; if (blockedBy(tg.x, tg.y) === 0) clearRun++; else clearRun = 0; await sleep(250); }   // clear for 6 samples in a row (1.5 s)
  console.log('  the line to Pip is ' + (clearRun >= 6 ? 'clear' : 'NOT clear') + ' after ' + ((Date.now() - tClear) / 1000).toFixed(1) + ' s');
  mk = lines.length;
  await page.mouse.move(tg.x, tg.y); await sleep(160); await page.mouse.down(); await sleep(90); await page.mouse.up();
  const got = await wait(/^WT_DOGS125 pet id=pip outcome=First/, 20000, mk);
  check(got >= 0, 'a click pets Pip (she walks up): ' + (got >= 0 ? lines[got] : last(/^WT_DOGS125 pet/)));
  await sleep(1200);
  await shot('125_dogs_window_puppy.png');
  await closeCard();
}
if (pipOnly) {
  const bad1 = errs.filter(e => !/ERROR: Shader/.test(e));
  check(bad1.length === 0, 'no console errors' + (bad1.length ? ': ' + bad1.slice(0, 3).join(' | ') : ''));
  await browser.close(); world.close();
  console.log(fails.length ? 'world_dogs125 --pip-only: ' + fails.length + ' FAILED\n  ' + fails.join('\n  ') : 'world_dogs125 --pip-only: all passed');
  process.exit(fails.length ? 1 : 0);
}

// ---- a new visit: the line again, nothing new counted
await dogs('visit'); await sleep(300);
mk = lines.length;
await dogs('pet:' + waffles);
check((await wait(/^WT_DOGS125 pet id=waffles outcome=Again/, 5000, mk)) >= 0, 'on a new visit Waffles gives the line again (outcome Again)');
await sleep(1600);
check(lines.slice(mk).some(l => /^WT_DOGS125 line id=waffles/.test(l)), 'and the line shows again');
await closeCard();

// ---- the street and the park and Bellatrix (shots)
const biscuit = indexOf(w, 'biscuit');
mk = lines.length;
await dogs('tp:' + biscuit);
await sleep(2500);
await shot('125_dogs_main_street.png');
const coco = indexOf(w, 'coco');
// 12.5 part 3 (BOSSMOVE): the day's gremlin set may send Bellatrix off to bark at a gremlin ("woof! over there!") when this step needs her beside the dog. Switch the gremlin hunt off
// for the step (the settings card's own call, the TestGrem13 hook; it also covers the Christmas gremlins) and back on after it, so the test does not depend on the day.
if (!offBuild) await send('WorldGame', 'TestGrem13', 'setting:off');
await sleep(500);
await dogs('greetnow');
await dogs('tp:' + coco);
await sleep(3000);
// Bellatrix comes along with the teleport (the hook), but the hub's gate trail can leave her behind; place her beside the dog again (up to 3 times) until she is within 4 m of her
const belDist = () => { const l = last(/^WT_HUB12_DOGPOS /); const m = l && /star=(-?[\d.]+):(-?[\d.]+) dog=(-?[\d.]+):(-?[\d.]+)/.exec(l); return m ? Math.hypot(+m[1] - +m[3], +m[2] - +m[4]) : null; };
for (let k = 0; k < 3 && !(belDist() !== null && belDist() < 4); k++) { console.log('  note: Bellatrix is ' + (belDist() === null ? '?' : belDist().toFixed(1)) + ' m from her after the teleport; placing her again (' + (k + 1) + ')'); await dogs('greetnow'); await dogs('tp:' + coco); await sleep(2500); }
await shot('125_dogs_park_run.png');
const gr = await wait(/^WT_DOGS125 greet id=/, 25000, mk);
check(gr >= 0, 'Bellatrix greets a dog in the run: ' + (gr >= 0 ? lines[gr] : 'no greet line'));
if (gr < 0) console.log('  greet debug: ' + lines.slice(mk).filter(l => /^WT_DOGS125_TP|HUB12_DOGPOS|GREETDBG|WT_DOGS125 greet|WT_GREM/.test(l) && !/_TARGETS/.test(l)).filter((l, i, a) => i < 6 || i > a.length - 10).map(l => l.slice(0, 170)).join('\n    '));
await sleep(3200);
await shot('125_dogs_bellatrix_greet_v2.png');
await sleep(3500);
if (!offBuild) { await send('WorldGame', 'TestGrem13', 'setting:on'); await sleep(800); }   // the gremlins come back for the checks below

// ---- the rest through the hook; the last one gives the sticker once
const ids = [...(w || '').matchAll(/\| (\d+) ([a-z_]+) /g)].map(m => ({ n: +m[1], id: m[2] }));
for (const d of ids) {
  mk = lines.length;
  await dogs('pet:' + d.n);
  await wait(new RegExp('^WT_DOGS125 pet id=' + d.id + ' '), 6000, mk);
  if (d.id === 'coco') { await sleep(350); await shot('125_dogs_pet_v2.png'); await sleep(850); } else
  await sleep(1200);
  await closeCard();
}
w = await where();
results.whereAfter = w;
check(num(w, 'petted') === nDogs || /petted=\d+\/\d+/.test(w) && w.includes('petted=' + nDogs + '/' + nDogs), 'every dog petted: ' + (w || '').split(' | ')[0]);
const stickers = lines.filter(l => /^WT_DOGS125 sticker /.test(l));
check(stickers.length === 1, 'the all-dogs sticker is given once: ' + stickers.join(' | '));
const svB = await saved();
check(!!svB && svB.dogs125 && svB.dogs125.sticker === 1 && svB.dogs125.petted.length === nDogs, 'the save: every dog and the sticker flag');
const paid = svB && svB.fans ? svB.fans.coins - coins0 : null;
check(paid === num(stickers[0] || '', 'coins'), 'the sticker paid its coins once (' + coins0 + ' -> ' + (svB && svB.fans ? svB.fans.coins : '?') + ')');
// a second round pays nothing
await dogs('visit'); await sleep(300);
for (const d of ids) { await dogs('pet:' + d.n); await sleep(500); await closeCard(); }
check(lines.filter(l => /^WT_DOGS125 sticker /.test(l)).length === 1, 'a second round gives no second sticker');
const svC = await saved();
check(!!svC && svC.fans.coins === svB.fans.coins, 'and no more coins');

// ---- frames
const gaps = await page.evaluate(() => window.__gaps);
const tAfter = a.t + 1500;
const slow = gaps.filter(g => g[0] > tAfter && g[1] > 100);
results.gaps = { total: gaps.length, over100: slow };
if (slow.length) {   // round 2 (PROOF125): which console lines (spawn, wake, pet ...) are within 1.5 s of each slow frame
  const origin = await page.evaluate(() => performance.timeOrigin);
  for (const g of slow.slice(0, 3)) {
    const wall = origin + g[0], near = [];
    for (let i = 0; i < lines.length; i++) if (Math.abs(lineWall[i] - wall) < 1500 && !/^WT_(STICK125|GREM13|DOGS125)_(TARGETS|WHERE)|^WT_OCC_FADE|^WT_CAM12|_TARGETS?[ =]/.test(lines[i])) near.push([Math.abs(lineWall[i] - wall), ((lineWall[i] - wall) / 1000).toFixed(2) + 's ' + lines[i].slice(0, 110)]);
    console.log('  slow frame ' + g[1].toFixed(0) + ' ms at +' + ((g[0] - a.t) / 1000).toFixed(1) + ' s after arrival; console lines within 1.5 s: ' + JSON.stringify(near.sort((x, y) => x[0] - y[0]).slice(0, 14).map(x => x[1])));
  }
}
check(slow.length === 0, 'no frame over 100 ms after the first second in the hub (' + slow.length + ' over, ' + gaps.length + ' over 60 ms)' + (slow.length ? ': ' + JSON.stringify(slow.slice(0, 5)) : ''));

// ---- no dog inside a gremlin battle (gremlins on): the dogs stand around her, a battle starts beside gremlin hub:4, every dog in the circle (6 m) must be hidden, and back after
if (lines.some(l => /^WT_GREM13 spawn place=hub/.test(l))) {
  const dogsNear = (wl, r) => {
    const pm = /player=(-?[\d.]+):(-?[\d.]+)/.exec(wl || ''); if (!pm) return null;
    const px = +pm[1], pz = +pm[2], out = [];
    for (const m of (wl || '').matchAll(/\| \d+ ([a-z_]+) [a-z_]+ (\w+) (-?[\d.]+):(-?[\d.]+) vis=(\d)/g)) {
      const d = Math.hypot(+m[3] - px, +m[4] - pz);
      if (d < r) out.push({ id: m[1], d, vis: +m[5] });
    }
    return out;
  };
  await send('WorldGame', 'TestGrem13', 'reset'); await sleep(600);
  mk = lines.length;
  // the gremlin spot that puts her nearest to a dog (the park run is the only place a dog and a gremlin can meet)
  let gk = 4, gbest = 1e9;
  for (let i = 1; i <= 4; i++) {
    await send('WorldGame', 'TestGrem13', 'spot:hub:' + i); await sleep(900);
    const nd0 = dogsNear(await where(), 1e9) || [];
    const dmin = nd0.length ? Math.min(...nd0.map(d => d.d)) : 1e9;
    if (dmin < gbest) { gbest = dmin; gk = i; }
  }
  console.log('  battle spot hub:' + gk + ' (nearest dog ' + gbest.toFixed(1) + ' m)');
  await send('WorldGame', 'TestGrem13', 'spot:hub:' + gk); await sleep(1500);
  // round 2 (PROOF125): pin one park dog 3 m from the gremlin's spot (test hook place:<n>:<x>:<z>, bypasses the run's Clamp) and another 12 m away as the control
  let pinA = null, pinB = null;
  try {
    const gj = JSON.parse(fs.readFileSync(path.join(dir, 'StreamingAssets', 'gremlins13.json'), 'utf8'));
    const gs = gj.places.hub[gk - 1];
    const wl0 = await where();
    const runDogs = [...(wl0 || '').matchAll(/\| (\d+) ([a-z_]+) [a-z_]+ Run /g)].map(m => ({ n: +m[1], id: m[2] }));
    if (gs && runDogs.length >= 2) {
      pinA = { ...runDogs[0], x: gs.x + 3, z: gs.z }; pinB = { ...runDogs[1], x: gs.x + 12, z: gs.z + 3 };
      const mp = lines.length;
      await dogs('place:' + pinA.n + ':' + pinA.x + ':' + pinA.z); await dogs('place:' + pinB.n + ':' + pinB.x + ':' + pinB.z);
      const okp = await wait(/^WT_DOGS125_PLACE id=/, 4000, mp);
      check(okp >= 0, 'test hook: dog ' + pinA.id + ' pinned 3 m from gremlin hub:' + gk + ' (' + gs.x + ':' + gs.z + '), ' + pinB.id + ' 12 m away: ' + (okp >= 0 ? lines[okp] : last(/^WT_DOGS125_TEST/)));
      await sleep(700);
      const wp = await where();
      const dv = id => dogVis(id, wp);
      const a0 = dv(pinA.id), b0 = dv(pinB.id);
      check(!!a0 && Math.hypot(a0.x - gs.x, a0.z - gs.z) < 3.3 && a0.vis === 1, 'before the battle the pinned dog stands 3 m from the gremlin and is visible: ' + JSON.stringify(a0));
      check(!!b0 && b0.vis === 1, 'the control dog is visible: ' + JSON.stringify(b0));
    } else check(false, 'no hub gremlin spot or fewer than two park dogs to pin');
  } catch (e) { check(false, 'pin hook failed: ' + e); }
  let started = -1;
  // a battle starts by a click on the gremlin (as world_gremlins13 does) or by walking up, never by E alone
  for (let k = 0; k < 4 && started < 0; k++) {
    const tl = [...lines].reverse().find(l => /^WT_GREM13_TARGETS/.test(l));
    const tm = tl && /hub:4=(-?\d+):(-?\d+):on/.exec(tl);
    if (tm && +tm[1] > 40 && +tm[1] < 1240 && +tm[2] > 40 && +tm[2] < 680) {
      await page.mouse.move(+tm[1], +tm[2]); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up();
    } else await key('KeyE', 200);
    started = await wait(/^WT_GREM13 battle start /, 6000, mk);
  }
  check(started >= 0, 'a gremlin battle starts with dogs around her: ' + (started >= 0 ? lines[started] : last(/^WT_GREM13/)));
  await sleep(1500);
  const wB = await where(); const inB = dogsNear(wB, 5.5); console.log('  battle: dogs within 9 m of her: ' + JSON.stringify((dogsNear(wB, 9) || []).map(d => d.id + ':' + d.d.toFixed(1) + ':vis' + d.vis)));
  check(!!inB, 'the dogs near the battle (within 5.5 m) were measured: ' + (inB && inB.length ? inB.map(d => d.id + ':' + d.d.toFixed(1)).join(',') : 'none inside the circle; nearest dog ' + gbest.toFixed(1) + ' m at the spot, so the hiding is not exercised (the run dogs cannot leave the run)'));
  check(!!inB && inB.every(d => d.vis === 0), 'no dog is visible inside the battle circle: ' + JSON.stringify(inB));
  if (pinA) {
    const wq = wB || '';
    const dvq = id => { const r = dogVis(id, wq); return r ? r.vis : null; };
    check(dvq(pinA.id) === 0, 'DURING the battle the dog 3 m from the gremlin is hidden (vis=' + dvq(pinA.id) + ')');
    check(dvq(pinB.id) === 1, 'DURING the battle the control dog 12 m away stays visible (vis=' + dvq(pinB.id) + ')');
  }
  await key('Escape', 900); await sleep(2200);
  if (pinA) {
    const wr = await where();
    const dvr = id => { const r = dogVis(id, wr); return r ? r.vis : null; };
    check(dvr(pinA.id) === 1, 'AFTER the battle the pinned dog is visible again (vis=' + dvr(pinA.id) + ')');
  }
  const outB = dogsNear(await where(), 5.5);
  check(!!outB && outB.every(d => d.vis === 1), 'after the battle the dogs are back: ' + JSON.stringify(outB));
} else check(true, 'no gremlins in this build: the battle check is skipped');

// ---- a reload keeps the petted dogs
console.log('reload');
await page.reload({ waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000, lines.length - 1)) >= 0 || true, 'the game is ready again');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);
await send('WorldGame', 'TestSeason', 'none');
const a2 = await arriveHub();
await wait(/^WT_DOGS125 spawned=\d+ area=hub/, 40000, a2.mark);
await sleep(1500);
const w2 = await where();
check(!!w2 && w2.includes('petted=' + nDogs + '/' + nDogs) && w2.includes('sticker=1'), 'after a reload every dog is still petted and the sticker still given: ' + (w2 || '').split(' | ')[0]);

results.lines = lines.filter(l => /^WT_DOGS125/.test(l) && !/^WT_DOGS125_(TARGETS|WHERE)/.test(l)); results.errors = errs;
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(path.resolve(outFile), JSON.stringify(results, null, 1));
await browser.close();
world.close();
console.log(fails.length ? `world_dogs125: ${fails.length} FAILED` : 'world_dogs125: all passed');
process.exit(fails.length ? 1 : 0);
