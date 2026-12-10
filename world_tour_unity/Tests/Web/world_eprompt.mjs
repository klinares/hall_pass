// Stage 12.5 part 3 (EPROMPT): the one E key and the one "E: verb" prompt, in the real browser. Needs a build with `-streets125 on -stickers125 on -dogs125 on` (--dir points at it).
//   node Tests/Web/world_eprompt.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--noshots] [--out <results.json>]
// Checks (season none, a seeded old save):
//   1-4. The four part 2 conflict spots: town sticker 1 (Waffles naps beside it), town sticker 5 (the scientist's desk), records sticker 2 (crew 3), festival sticker 2 (inside the boss's range).
//        At each stand point exactly one prompt is on screen, "E: take sticker"; one E press takes that sticker (WT_STICK125 found) and starts nothing else (no dog pet, no desk, crew or townsperson talk,
//        no battle).
//   5.   A gremlin tie: a gremlin 2.0 m away and a dog 0.15 m further: the dog wins ("E: pet <dog>"), E pets it and no battle starts. With the dog moved out of reach the gremlin has E:
//        "E: jam battle", and E starts the battle.
//   6.   A walk past the town's people, desks, dogs and stickers: never more than one "E:" prompt on screen at any sample.
// Hook: SendMessage('WorldGame', 'TestEPrompt', 'state') logs WT_EPROMPT state winner= verb= d= shown= texts=.
// Shots into --shots: 125_eprompt_sticker, 125_eprompt_dog, 125_eprompt_gremlin. No console errors.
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
const noShots = argv.includes('--noshots');
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'eprompt-shots')));
const outFile = opt('--out', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { dir, gpu, shots: [], spots: {} };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.shows = [];
seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
const initSeed = text => { try { if (!sessionStorage.getItem('ep_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('ep_seeded', '1'); } } catch (e) {} };
await ctx.addInitScript(initSeed, JSON.stringify(seed));
const page = await ctx.newPage();
let lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const stk = cmd => send('WorldGame', 'TestStick125', cmd);
const dogs = cmd => send('WorldGame', 'TestDogs125', cmd);
const grem = cmd => send('WorldGame', 'TestGrem13', cmd);
const key = async (k, after = 160) => { await page.keyboard.down(k); await sleep(120); await page.keyboard.up(k); await sleep(after); };
const shot = async name => { if (noShots) return; const p = path.join(shots, name.endsWith('.png') ? name : name + '.png'); await page.screenshot({ path: p }); results.shots.push(p); };
const num = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+)').exec(l || ''); return m ? +m[1] : null; };
const sval = (l, k) => { const m = new RegExp(' ' + k + '=(\\S+)').exec(l || ''); return m ? m[1] : null; };

/** One state sample: { winner, verb, d, shown, texts[] } from the hook. */
async function state() {
  const mk = lines.length;
  await send('WorldGame', 'TestEPrompt', 'state');
  const i = await wait(/^WT_EPROMPT state /, 3000, mk);
  if (i < 0) return null;
  const l = lines[i];
  const t = sval(l, 'texts');
  return { winner: sval(l, 'winner'), verb: (sval(l, 'verb') || '').replace(/_/g, ' '), d: num(l, 'd'), shown: num(l, 'shown'), texts: t && t !== 'none' ? t.split('|').map(x => x.replace(/_/g, ' ')) : [], line: l };
}
/** Waits (up to ms) until the winner is `id`, then returns that sample (or the last one seen). */
async function stateWhere(id, ms = 6000) {
  const end = Date.now() + ms; let s = null;
  while (Date.now() < end) { s = await state(); if (s && s.winner === id) return s; await sleep(200); }
  return s;
}
const FORBIDDEN = /^WT_(DOGS125 pet |SUBJ_TALK|HUB_TALK|WORLD_TALK|GREM13 battle start|GREM battle|STREET125 enter|WORLD_TRAVEL)/;

async function arrive(place) {
  const mark = lines.length;
  if (place === 'hub') await send('WorldGame', 'TestHub', 'go'); else await send('WorldGame', 'TestTravel', place);
  const i = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + place + ' '), 90000, mark);
  check(i >= 0, place + ': she arrives');
  await wait(new RegExp('^WT_STICK125 spawn area=' + place + ' '), 25000, mark);
  await sleep(1500);
  return mark;
}
async function closeCards() { for (let k = 0; k < 3; k++) { await key('Enter', 300); await sleep(300); } }

/** One conflict spot: stand on sticker n's stand point, one prompt "E: take sticker", one E takes it and nothing else happens. */
async function spot(area, n, why, extra) {
  console.log('-- ' + area + ' sticker ' + n + ' (' + why + ')');
  await stk('reset'); await sleep(500);
  if (extra) await extra();
  const mk0 = lines.length;
  await stk('find:' + area + ':' + n);
  const f = await wait(/^WT_STICK125_TEST find area=/, 5000, mk0);
  check(f >= 0, area + ':' + n + ' she is put on the stand point: ' + (f >= 0 ? lines[f] : last(/^WT_STICK125_TEST/)));
  await sleep(1500);
  const s = await stateWhere('sticker', 6000);
  results.spots[area + ':' + n] = s;
  check(!!s && s.winner === 'sticker', area + ':' + n + ' the sticker is the E winner: ' + (s ? s.line : 'no state'));
  check(!!s && s.shown === 1 && s.texts.length === 1 && /^e: take sticker$/i.test(s.texts[0]), area + ':' + n + ' exactly one prompt on screen, "E: take sticker": ' + (s ? s.shown + ' ' + JSON.stringify(s.texts) : '-'));
  if (area === 'hub' && n === 1) await shot('125_eprompt_sticker');
  const mk = lines.length;
  await key('KeyE', 100);
  const got = await wait(new RegExp('^WT_STICK125 found area=' + area + ' n=' + n + ' '), 4000, mk);
  check(got >= 0, area + ':' + n + ' E takes that sticker: ' + (got >= 0 ? lines[got] : last(/^WT_STICK125/)));
  await sleep(1600);
  const bad = lines.slice(mk).filter(l => FORBIDDEN.test(l));
  check(bad.length === 0, area + ':' + n + ' E did exactly that one thing' + (bad.length ? ': also ' + bad.slice(0, 3).join(' | ') : ''));
  const after = await state();
  console.log('  note after the E: ' + (after ? after.line : '-'));
  await closeCards();
}

// ================================================================ the page
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);
await send('WorldGame', 'TestSeason', 'none');
check((await wait(/^WT_STICK125 data /, 30000)) >= 0, 'the sticker data loads: ' + last(/^WT_STICK125 data /));
check((await wait(/^WT_DOGS125 data dogs=/, 30000)) >= 0, 'the dog data loads: ' + last(/^WT_DOGS125 data/));

// ---- 1, 2, 3, 4: the part 2 conflict spots
await arrive('hub');
await dogs('reset'); await sleep(300);
await spot('hub', 1, 'Waffles naps beside it');
await spot('hub', 5, "by the scientist's desk");
await arrive('records');
await spot('records', 2, 'by crew 3');
await arrive('festival');
await spot('festival', 2, "inside the boss's range", async () => {
  await grem('reset'); await sleep(600);
  const m = lines.length; await grem('boss:festival');
  const b = await wait(/^WT_GREM13_TEST boss id=|^WT_GREM13_SPOT/, 5000, m);
  console.log('  boss placed: ' + (b >= 0 ? lines[b] : last(/^WT_GREM13_TEST/)));
});

// ---- 5: a gremlin tie, in the hub
console.log('-- gremlin tie (hub)');
await arrive('hub');
await stk('reset'); await grem('reset'); await dogs('reset'); await sleep(800);
const whereMark = lines.length; await dogs('where');
const wi = await wait(/^WT_DOGS125_WHERE/, 4000, whereMark);
const w0 = wi >= 0 ? lines[wi] : '';
const dm = /\| (\d+) ([a-z_]+) [a-z_]+ Run /.exec(w0);   // a park dog (role Run): the place hook keeps it where it is put
const dogN = dm ? +dm[1] : 1;
console.log('  dog used for the tie: ' + (dm ? dm[1] + ' ' + dm[2] : 'none (first)'));
let tied = false;
for (let spotN = 1; spotN <= 4 && !tied; spotN++) {
  const m = lines.length;
  await grem('spot:hub:' + spotN + ':2.0');
  const si = await wait(/^WT_GREM13_SPOT id=/, 5000, m);
  if (si < 0) { console.log('  no spot ' + spotN); continue; }
  const sp = /g=(-?[\d.]+):(-?[\d.]+) player=(-?[\d.]+):(-?[\d.]+) free=(\d)/.exec(lines[si]);
  if (!sp) continue;
  const g = { x: +sp[1], z: +sp[2] }, p = { x: +sp[3], z: +sp[4] };
  const dg = Math.hypot(g.x - p.x, g.z - p.z);
  await sleep(600);
  // the dog 0.15 m further than the gremlin, on the side away from it
  const ux = (p.x - g.x) / (dg || 1), uz = (p.z - g.z) / (dg || 1);
  const dd = dg + 0.15;
  const m2 = lines.length;
  await dogs('place:' + dogN + ':' + (p.x + ux * dd).toFixed(2) + ':' + (p.z + uz * dd).toFixed(2));
  await wait(/^WT_DOGS125_PLACE /, 3000, m2);
  await sleep(900);
  const s = await stateWhere('dog', 4000);
  console.log('  spot ' + spotN + ': gremlin ' + dg.toFixed(2) + ' m, dog ' + dd.toFixed(2) + ' m: ' + (s ? s.line : 'no state'));
  if (!s || s.winner !== 'dog') continue;   // something else was nearer here: try the next spot
  tied = true;
  check(s.shown === 1 && /^e: pet /i.test(s.texts[0] || ''), 'tie: the dog is the winner and the only prompt: ' + JSON.stringify(s.texts));
  await shot('125_eprompt_dog');
  const mk = lines.length;
  await key('KeyE', 100);
  const pet = await wait(/^WT_DOGS125 pet /, 4000, mk);
  check(pet >= 0, 'tie: E pets the dog: ' + (pet >= 0 ? lines[pet] : 'no pet'));
  await sleep(1500);
  const bad = lines.slice(mk).filter(l => /^WT_GREM13 battle start/.test(l));
  check(bad.length === 0, 'tie: no battle started');
  await closeCards();
  // the control: the dog out of reach: the gremlin has E
  await grem('spot:hub:' + spotN + ':2.0'); await sleep(700);
  const m3 = lines.length;
  await dogs('place:' + dogN + ':' + (p.x + ux * 5).toFixed(2) + ':' + (p.z + uz * 5).toFixed(2));
  await wait(/^WT_DOGS125_PLACE /, 3000, m3);
  await sleep(900);
  const c = await stateWhere('grem13', 5000);
  console.log('  control: ' + (c ? c.line : 'no state'));
  check(!!c && c.winner === 'grem13' && c.shown === 1 && /^e: jam battle$/i.test(c.texts[0] || ''), 'control: alone, the gremlin offers "E: jam battle": ' + (c ? JSON.stringify(c.texts) : '-'));
  await shot('125_eprompt_gremlin');
  const m4 = lines.length;
  await key('KeyE', 100);
  const bs = await wait(/^WT_GREM13 battle start/, 5000, m4);
  check(bs >= 0, 'control: E starts the battle: ' + (bs >= 0 ? lines[bs] : 'no battle'));
}
check(tied, 'a spot was found where the gremlin and a dog (0.15 m further) were both in reach');

// ---- 6: never two prompts, on a walk past the hub's people, desks, dogs and stickers
console.log('-- a walk past the hub');
await grem('reset'); await stk('reset'); await dogs('reset'); await sleep(2500);   // reset abandons the battle the control started
{
  const m = lines.length; await send('WorldGame', 'TestHub', 'where'); await sleep(300);
  // walk targets: the folk of the target line, then each dog
  const tl = last(/^WT_HUB_TARGETS/) || '';
  const stops = [...tl.matchAll(/folk\d+=-?\d+:-?\d+:(-?[\d.]+):(-?[\d.]+):on/g)].slice(0, 6).map(x => ({ x: +x[1], z: +x[2] }));
  const wm = /\| \d+ [a-z_]+ [a-z_]+ [A-Za-z]+ (-?[\d.]+):(-?[\d.]+) vis=1/g;
  const wl = await (async () => { const mk = lines.length; await dogs('where'); const i = await wait(/^WT_DOGS125_WHERE/, 4000, mk); return i >= 0 ? lines[i] : ''; })();
  for (const x of wl.matchAll(wm)) stops.push({ x: +x[1], z: +x[2] });
  console.log('  stops: ' + stops.length);
  let samples = 0, maxShown = 0, withOne = 0; const seen = new Set();
  for (const st of stops.slice(0, 10)) {
    await send('WorldGame', 'TestHub', 'walk:' + st.x.toFixed(2) + ':' + st.z.toFixed(2));
    const end = Date.now() + 14000;
    while (Date.now() < end) {
      const s = await state();
      if (s) { samples++; if (s.shown > maxShown) maxShown = s.shown; if (s.shown === 1) { withOne++; seen.add(s.winner); } if (s.shown > 1) { console.log('  two prompts: ' + s.line); break; } }
      await sleep(150);
      // an E-less walk can end in a card (a townsperson talk, a gate): none opens by itself here, but close one if it did
    }
  }
  check(samples >= 30, 'the walk was sampled (' + samples + ' samples)');
  check(maxShown <= 1, 'never more than one "E:" prompt on screen (max ' + maxShown + ', one shown in ' + withOne + ' samples; winners seen: ' + [...seen].join(',') + ')');
  check(withOne >= 1, 'a prompt did show on the walk');
}

const bad0 = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad0.length === 0, 'no console errors' + (bad0.length ? ': ' + bad0.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(outFile, JSON.stringify(results, null, 1));
await browser.close(); world.close();
console.log(fails.length ? 'world_eprompt: ' + fails.length + ' FAILED\n  ' + fails.join('\n  ') : 'world_eprompt: all passed');
process.exit(fails.length ? 1 : 0);
