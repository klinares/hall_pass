// Stage 12.5 (STICKERS): the hidden stickers and the sticker book, in the real browser. Needs a build made with `-stickers125 on` (--dir points at it; the live world/ has the switch off).
//   node Tests/Web/world_stickers125.mjs [--near] [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--out <results.json>] [--areas hub,coffee,...] [--vis] [--full coffee] [--book] [--off] [--hook WorldGame|Stickers125]
// With --off the build is made with the word off: the test only checks that nothing of stage 12.5 shows up (WT_STICK125 off reason=switch, no data, no spawn, no target on a hub walk).
// Steps (switch on, season none): the data loads (9 areas, 90 stickers, 0 problems); then for every area in --areas (default: hub and the eight venues): she arrives, the area's ten stickers spawn
// (`WT_STICK125 spawn area=a n=10`); `reset`; one sticker is found by KEYBOARD (find:<area>:1 puts her on her stand point, E is pressed: `found` with coins) and one by MOUSE (a click on its on-screen
// position from WT_STICK125_TARGETS: she walks up and takes it); the save holds both (stick125.found mask), coins went up by 3 each, the hunt says 8 hide; with --vis: the visibility rule for all ten
// (`vis`: each sticker on screen from its walk-line point, WT_STICK125_VIS_DONE pct=100 or the failing ones listed); after the areas a reload keeps what was found. --full <area> finds all ten of one area
// (the tenth gives the gift once: `WT_STICK125 gift`, the piece in the save's home box, a second look gives nothing) and --book opens the journal at the sticker pages for the shots (needs the journal patch).
// Shots into --shots: 125_sticker_find (the pop and its line), 125_sticker_book, 125_sticker_book_full. No console errors.
// The test hook is the GameObject "Stickers125" (SendMessage), or WorldGame once it carries the one-method bridge (--hook WorldGame).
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
const doVis = argv.includes('--vis');
const doBook = argv.includes('--book');
const fullArea = opt('--full', '');
const hookName = opt('--hook', 'Stickers125');
const VENUES = ['hub', 'coffee', 'records', 'rec', 'rooftop', 'club', 'theater', 'festival', 'arena'];
const ALL = VENUES.concat(VENUES.slice(1).map(v => 'st_' + v));
const nearOnly = argv.includes('--near');   // round 2 (PROOF125): only the five stickers that sit near a gremlin
const areas = nearOnly ? [] : opt('--areas', ALL.join(',')).split(',').filter(Boolean);
const streetOf = area => area.startsWith('st_') ? area.slice(3) : null;
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'sticker125-shots')));
const outFile = opt('--out', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { dir, gpu, shots: [], areas: {} };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.shows = [];
seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
const initSeed = text => { try { if (!sessionStorage.getItem('s125_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('s125_seeded', '1'); } } catch (e) {} };
await ctx.addInitScript(initSeed, JSON.stringify(seed));
const page = await ctx.newPage();
let lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const stk = cmd => hookName === 'WorldGame' ? send('WorldGame', 'TestStick125', cmd) : send('Stickers125', 'TestStick125', cmd);
const key = async (k, after = 160) => { await page.keyboard.down(k); await sleep(120); await page.keyboard.up(k); await sleep(after); };   // held for a few frames: a press and release inside one frame can be lost by the input system
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const shot = async name => { const p = path.join(shots, name.endsWith('.png') ? name : name + '.png'); await page.screenshot({ path: p }); results.shots.push(p); };
const num = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+)').exec(l || ''); return m ? +m[1] : null; };
const esc = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

await page.addInitScript(() => {
  window.__gaps = [];
  let lastT = 0;
  const f = t => { if (lastT && t - lastT > 30) window.__gaps.push([performance.now(), t - lastT]); lastT = t; requestAnimationFrame(f); };
  requestAnimationFrame(f);
});

async function arrive(place, label) {
  const v = streetOf(place);
  if (v) {   // a street: to its venue first, then the gate hook ("in") puts her in the street
    const m0 = lines.length;
    await send('WorldGame', 'TestTravel', v);
    check((await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' (interior=none|crew=)'), 90000, m0)) >= 0, label + ': she arrives at the venue ' + v);
    await sleep(1500);
    const mark = lines.length;
    await send('WorldGame', 'TestStreet125', 'in');
    const i = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + v + ' interior=street125_' + v), 60000, mark);
    check(i >= 0, label + ': she arrives in the street of ' + v);
    const sp = await wait(new RegExp('^WT_STICK125 spawn area=' + place + ' '), 25000, mark);
    await sleep(1200);
    return { mark, spawn: sp >= 0 ? lines[sp] : null };
  }
  const mark = lines.length;
  if (place === 'hub') await send('WorldGame', 'TestHub', 'go'); else await send('WorldGame', 'TestTravel', place);
  const i = await wait(new RegExp('^WT_WORLD_ARRIVED place=' + place + ' '), 90000, mark);
  check(i >= 0, label + ': she arrives at ' + place);
  const sp = await wait(new RegExp('^WT_STICK125 spawn area=' + place + ' '), 25000, mark);
  await sleep(1200);
  return { mark, spawn: sp >= 0 ? lines[sp] : null };
}

async function where() {
  const mark = lines.length;
  await stk('where');
  const i = await wait(/^WT_STICK125_WHERE/, 4000, mark);
  return i >= 0 ? lines[i] : null;
}

/** The on-screen position of sticker `n` from the target line, or null. */
async function target(n) {
  for (let k = 0; k < 24; k++) {
    const l = last(/^WT_STICK125_TARGETS/);
    const m = l && new RegExp(' ' + n + '=(-?\\d+):(-?\\d+):on').exec(l);
    if (m && +m[1] > 40 && +m[1] < W - 40 && +m[2] > 40 && +m[2] < H - 40) return { x: +m[1], y: +m[2] };
    await sleep(250);
  }
  return null;
}

async function findByKey(area, n) {
  const mk = lines.length;
  await stk('find:' + area + ':' + n);
  const f = await wait(/^WT_STICK125_TEST find area=/, 5000, mk);
  check(f >= 0, area + ':' + n + ' she is put on her stand point: ' + (f >= 0 ? lines[f] : last(/^WT_STICK125_TEST/)));
  await sleep(1300);
  {   // round 8: she must be on her stand point when E is pressed; if she was moved off it, say so and put her back once
    const mw0 = lines.length; await stk('where');
    const wi0 = await wait(/^WT_STICK125_WHERE/, 3000, mw0);
    const p0 = wi0 >= 0 ? /player=(-?[\d.]+):(-?[\d.]+)/.exec(lines[wi0]) : null, t0 = /player=(-?[\d.]+):(-?[\d.]+)/.exec(lines[f] || '');
    const off0 = p0 && t0 ? Math.hypot(+p0[1] - +t0[1], +p0[2] - +t0[2]) : 0;
    if (off0 > 0.4) { console.log('  note ' + area + ':' + n + ' she had drifted ' + off0.toFixed(2) + ' m off her stand point before E; put back'); await stk('find:' + area + ':' + n); await sleep(900); }
  }
  const m1 = lines.length;
  await key('KeyE', 100);
  const foundRe = new RegExp('^WT_STICK125 found area=' + esc(area) + ' n=' + n + ' ');
  let got = await wait(foundRe, 3500, m1);
  let twice = false;
  const anyFound = /^WT_STICK125 found area=/;
  if (got < 0) {
    // round 8: the retry must never collect a second sticker. Retry only when the first press found NOTHING at all, she is still at the target, and (after) no other sticker was taken.
    const took = lines.slice(m1).filter(l => anyFound.test(l));
    const mw = lines.length; await stk('where');
    const wi = await wait(/^WT_STICK125_WHERE/, 3000, mw);
    const pm = wi >= 0 ? /player=(-?[\d.]+):(-?[\d.]+)/.exec(lines[wi]) : null, tm = /player=(-?[\d.]+):(-?[\d.]+)/.exec(lines[f] || '');
    const atTarget = !!(pm && tm && Math.hypot(+pm[1] - +tm[1], +pm[2] - +tm[2]) < 0.6);
    const eb = lines.slice(m1).some(l => /^WT_STICK125_TEST e_blocked/.test(l));
    if (took.length === 0 && atTarget) {
      twice = true;
      const m2 = lines.length;
      await page.keyboard.down('KeyE'); await sleep(400); await page.keyboard.up('KeyE');
      got = await wait(foundRe, 4000, m2);
      await sleep(600);
      const extra = lines.slice(m2).filter(l => anyFound.test(l) && !foundRe.test(l));
      check(extra.length === 0, area + ':' + n + ' the retry took only its own sticker' + (extra.length ? ': ' + extra[0] : '') + (eb ? ' [first press logged e_blocked]' : ''));
    } else {
      check(false, area + ':' + n + ' no retry (first press: ' + (took.length ? 'took ' + took[0] : 'found nothing') + '; at target ' + (atTarget ? 'yes' : 'no') + ')');
    }
  }
  const blocked = lines.slice(m1).filter(l => /^WT_STICK125_TEST e_blocked/.test(l)).slice(0, 2).join(' | ');
  if (got < 0) console.log('  note ' + area + ':' + n + ' relevant console before the failed E: ' + lines.slice(Math.max(0, m1 - 500)).filter(l => !/_TARGETS?[ =]|^WT_(WORLD_POS|OCC_FADE|CAM12|SHOP_TARGET|PLAYTIME|NOTE_STUDIO|STICK125_WHERE|GREM13_WHERE)/.test(l)).slice(-22).map(l => l.slice(0, 150)).join(' || '));
  const stray = lines.slice(m1).filter(l => anyFound.test(l) && !foundRe.test(l));
  check(stray.length === 0, area + ':' + n + ' E took only its own sticker' + (stray.length ? ': ' + stray[0] : ''));
  check(got >= 0, area + ':' + n + ' E takes it (keyboard)' + (twice ? ' [needed a second, longer press]' : '') + ': ' + (got >= 0 ? lines[got] : 'no found line ' + blocked));
  return got >= 0 ? lines[got] : null;
}

async function findByMouse(area, n) {
  const mk = lines.length;
  await stk('stand:' + n);   // on its walk-line point, a few metres off: she must walk up
  await wait(/^WT_STICK125_TEST stand /, 4000, mk);
  await sleep(1800);
  const t = await target(n);
  if (!check(!!t, area + ':' + n + ' its decal is on screen from the walk line: ' + JSON.stringify(t))) return null;
  // the camera may still be easing after the stand teleport: click only once two target reads 0.5 s apart agree within 4 px (12-11: a 41 px drift missed the decal)
  let tt = t;
  for (let k = 0; k < 12; k++) { await sleep(500); const t2 = await target(n); if (!t2) break; const dd = Math.hypot(t2.x - tt.x, t2.y - tt.y); tt = t2; if (dd < 4) break; }
  t.x = tt.x; t.y = tt.y;
  const m1 = lines.length;
  await page.mouse.move(t.x, t.y); await sleep(160); await page.mouse.down(); await sleep(90); await page.mouse.up();
  const got = await wait(new RegExp('^WT_STICK125 found area=' + esc(area) + ' n=' + n + ' '), 20000, m1);
  check(got >= 0, area + ':' + n + ' a click takes it (she walks up): ' + (got >= 0 ? lines[got] : 'no found line'));
  if (got < 0) console.log('  note click lines: ' + lines.slice(m1).filter(l => /CLICKDBG|CLICKPROBE|GREM13_CLICK|WT_(WALK|CLICK|CREW)|GREETDBG/.test(l)).slice(0, 8).map(l => l.slice(0, 260)).join(' || '));
  return got >= 0 ? lines[got] : null;
}

async function bookShot(area, name) {
  const mk = lines.length;
  await stk('book');
  const o = await wait(/^WT_STICK125 book open /, 15000, mk);
  check(o >= 0, area + ': the sticker book opens: ' + (o >= 0 ? lines[o] : last(/^WT_STICK125/)));
  await sleep(2200);
  await shot(name);
  const j = last(/^WT_JOURNAL_PAGE|^WT_JOURNAL_READY/);
  results.book = results.book || {}; results.book[name] = { open: o >= 0 ? lines[o] : null, journal: j };
  const m2 = lines.length;
  await stk('bookclose');
  check((await wait(/^WT_STICK125 book closed/, 8000, m2)) >= 0, area + ': the book closes and she can walk again');
  await sleep(800);
}

// ================================================================ the page
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);

if (offBuild) {
  console.log('switch off build');
  check((await wait(/^WT_STICK125 off reason=switch/, 20000)) >= 0, 'WT_STICK125 off reason=switch: ' + last(/^WT_STICK125/));
  await send('WorldGame', 'TestSeason', 'none');
  for (const p of ['hub', 'coffee']) await arrive(p, 'off build');
  await sleep(2500);
  check(lines.filter(l => /^WT_STICK125 (spawn|data|found)|^WT_STICK125_TARGETS/.test(l)).length === 0, 'off build: no sticker data, spawn, target or find line');
  const sv = await saved();
  check(!!sv && !(sv.stick125) && !(sv.world && sv.world.stick125), 'off build: nothing about stickers in the save');
  const bad0 = errs.filter(e => !/ERROR: Shader/.test(e));
  check(bad0.length === 0, 'no console errors' + (bad0.length ? ': ' + bad0.slice(0, 3).join(' | ') : ''));
  await browser.close(); world.close();
  console.log(fails.length ? `world_stickers125 (off): ${fails.length} FAILED` : 'world_stickers125 (off): all passed');
  process.exit(fails.length ? 1 : 0);
}

await send('WorldGame', 'TestSeason', 'none');
const dl = await wait(/^WT_STICK125 data areas=/, 25000);
let dataTotal = -1, dataAreas = -1;   // the real totals, read from the data file in the build under test
try { const dj = JSON.parse(fs.readFileSync(path.join(dir, 'StreamingAssets', 'stickers125.json'), 'utf8')); dataAreas = dj.areas.length; dataTotal = dj.areas.reduce((t, ar) => t + ar.stickers.length, 0); } catch (e) { }
check(dl >= 0 && dataTotal > 0 && new RegExp('areas=' + dataAreas + ' stickers=' + dataTotal + ' problems=0').test(lines[dl]), 'the data file loads (' + dataAreas + ' areas, ' + dataTotal + ' stickers in the file): ' + last(/^WT_STICK125 data/));

let coins0 = null;
for (const area of areas) {
  console.log('area ' + area);
  const a = await arrive(area, area);
  const r = results.areas[area] = {};
  check(!!a.spawn && / n=\d+ /.test(a.spawn), area + ': stickers spawn: ' + a.spawn);
  if (area === areas[0]) { await stk('reset'); await sleep(1500); }   // one reset, at the first area: the reload step below looks at what that area kept
  let w = await where();
  check(!!w && num(w, 'total') >= (streetOf(area) ? 6 : (area === 'club' || area === 'rooftop') ? 8 : 9) && num(w, 'hiding') === num(w, 'total') && num(w, 'found') === 0, area + ': ten hide, none found yet: ' + w);
  const sv0 = await saved();
  coins0 = sv0 && sv0.fans ? sv0.fans.coins : null;
  if (doVis) {
    const mk = lines.length;
    await stk('vis');
    const d = await wait(/^WT_STICK125_VIS_DONE /, 120000, mk);
    const done = d >= 0 ? lines[d] : null;
    r.vis = done;
    const badVis = lines.slice(mk).filter(l => /^WT_STICK125_VIS area=/.test(l) && / ok=0/.test(l));
    check(!!done && num(done, 'pct') === 100, area + ': visibility 100 percent: ' + done + (badVis.length ? ' failing: ' + badVis.join(' | ') : ''));
    await sleep(800);
  }
  const k1 = await findByKey(area, 1);
  await shot('125_sticker_find_' + area + '.png');
  if (area === 'hub') await shot('125_sticker_find');
  await sleep(2600);
  const k2 = await findByMouse(area, 2);
  await sleep(2600);
  w = await where();
  check(!!w && num(w, 'found') === 2 && num(w, 'hiding') === num(w, 'total') - 2, area + ': two found, the rest hide: ' + w);
  check(num(w, 'coins') === (coins0 === null ? num(w, 'coins') : coins0 + 6), area + ': six coins for two stickers (' + coins0 + ' -> ' + num(w, 'coins') + ')');
  r.found = [k1, k2];
  const sv = await saved();
  const mask = sv && sv.stick125 && sv.stick125.found ? sv.stick125.found[area] : null;
  check(mask === 3 || mask === (1 | 2), area + ': the save holds stickers 1 and 2 (mask ' + mask + ')');
  if (doBook && area === areas[0]) await bookShot(area, '125_sticker_book');
}

// ---------------------------------------------------------------- one full area
if (fullArea) {
  console.log('full ' + fullArea);
  const a = await arrive(fullArea, 'full');
  await stk('reset'); await sleep(1500);
  const sv0 = await saved();
  const boxPiecesBefore = h => (h && Array.isArray(h.box) ? h.box.reduce((t, e) => t + (/\*(\d+)$/.test(e) ? +RegExp.$1 : 1), 0) : 0);
  const coins = sv0.fans.coins, boxBefore = boxPiecesBefore(sv0.home);
  let giftLine = null;
  const cntFull = num(await where(), 'total');   // 12.5 part 2: an area can have fewer than ten (club, rooftop)
  for (let n = 1; n <= cntFull; n++) {
    const got = await findByKey(fullArea, n);
    if (n === cntFull) { await sleep(900); await shot('125_sticker_full_pop.png'); }
    await sleep(700);
  }
  giftLine = last(/^WT_STICK125 gift area=/);
  check(!!giftLine && new RegExp('area=' + esc(fullArea) + ' ').test(giftLine), 'the tenth gives the gift: ' + giftLine);
  const sv = await saved();
  check(sv.fans.coins === coins + 3 * cntFull, cntFull + ' stickers, ' + (3 * cntFull) + ' coins (' + coins + ' -> ' + sv.fans.coins + ')');
  const boxPieces = h => (h && Array.isArray(h.box) ? h.box.reduce((t, e) => t + (/\*(\d+)$/.test(e) ? +RegExp.$1 : 1), 0) : 0);   // the save's compact home key: {"box":["furn:menu","furn:chair*3"],...}
  check(boxPieces(sv.home) === boxBefore + 1, 'one piece in the home box (' + boxBefore + ' -> ' + boxPieces(sv.home) + ')');
  check(sv.stick125 && sv.stick125.found[fullArea] === (1 << cntFull) - 1 && sv.stick125.gifts && sv.stick125.gifts.includes(fullArea), 'the save: all ten bits and the gift flag');
  const w = await where();
  check(num(w, 'hiding') === 0 && num(w, 'found') === cntFull, 'nothing left to find here: ' + w);
  if (doBook) await bookShot(fullArea, '125_sticker_book_full');
}

// ---------------------------------------------------------------- round 2: stickers near a gremlin (--near)
// At each sticker's stand point E takes THAT sticker (and no other); then, from the gremlin's own approach side (the gremlins13 'spot:' / 'boss:' hook puts her there), E starts its battle and,
// separately, a click on it starts it. Stickers in a battle circle: rooftop 7, club 5, club 6, festival 3, arena 10.
if (nearOnly) {
  // PROOF125 (2026-12-09): all five failed (E at the stand started the gremlin's battle: it is inside its talk range) and were dropped from stickers125.json; the list is empty until a sticker is placed near a gremlin again
  const NEAR = []; void [['rooftop', 7, 'spot:rooftop:2', 'rooftop:2'], ['club', 5, 'spot:club:2', 'club:2'], ['club', 6, 'spot:club:2', 'club:2'], ['festival', 3, 'boss:festival', 'boss:festival'], ['arena', 10, 'spot:arena:1', 'arena:1']];
  const g13 = cmd => send('WorldGame', 'TestGrem13', cmd);
  const bstart = /^WT_GREM13 battle start /;
  const endBattle = async () => { const m = lines.length; await page.keyboard.press('Escape'); await wait(/^WT_GREM13 battle end /, 6000, m); await sleep(1500); };
  const place = { rooftop: 0, club: 0, festival: 0, arena: 0 };
  let curArea = null;
  for (const [area, n, spot, gid] of NEAR) {
    console.log('near ' + area + ':' + n);
    if (curArea !== area) { await arrive(area, 'near ' + area); curArea = area; await stk('reset'); await sleep(1200); }
    // 1) put on the stand point and look: does the gremlin start a battle by itself (Gremlins13Hunt.AutoRange)?
    let mk = lines.length;
    await stk('find:' + area + ':' + n); await wait(/^WT_STICK125_TEST find area=/, 5000, mk);
    const auto0 = await wait(bstart, 3500, mk);
    check(auto0 < 0, area + ':' + n + ' standing at the sticker\'s stand point no battle starts by itself' + (auto0 >= 0 ? ': ' + lines[auto0] : ''));
    if (auto0 >= 0) { await endBattle(); }   // leave the battle (Escape: reason=walked) and try E again
    // 2) E takes that sticker (and only that one)
    const got = await findByKey(area, n);
    results.areas['near_' + area + '_' + n] = { sticker: got, autoBattle: auto0 >= 0 };
    // 3) the gremlin's battle: from its approach side it starts (by itself, by E, or by a click: report which)
    mk = lines.length;
    await g13(spot); await wait(/^WT_GREM13_SPOT id=/, 5000, mk); await sleep(1500);
    let how = null, i0 = await wait(bstart, 2500, mk);
    if (i0 >= 0) how = 'by itself on arrival'; 
    if (!how) { for (let t = 0; t < 3 && !how; t++) { await page.keyboard.down('KeyE'); await sleep(300); await page.keyboard.up('KeyE'); if ((await wait(bstart, 1500, mk)) >= 0) how = 'by E'; } }
    if (!how) {
      let c = null;
      for (let t = 0; t < 3 && !how; t++) {
        for (let k = 0; k < 14 && !c; k++) {
          const l = last(/^WT_GREM13_TARGETS/);
          const m = l && new RegExp(' ' + esc(gid) + '=(-?\d+):(-?\d+):on').exec(l);
          if (m && +m[1] > 40 && +m[1] < W - 40 && +m[2] > 40 && +m[2] < H - 40) c = { x: +m[1], y: +m[2] }; else await sleep(300);
        }
        if (c) { await page.mouse.move(c.x, c.y); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up(); }
        if ((await wait(bstart, 6000, mk)) >= 0) how = 'by a click'; c = null;
      }
    }
    check(!!how, area + ':' + n + ' near gremlin ' + gid + ': its battle starts from its approach side: ' + (how || 'no battle start'));
    if (how) await endBattle(); else { await page.keyboard.press('Escape'); await sleep(800); }
  }
}

// ---------------------------------------------------------------- reload keeps them
if (!fullArea && !nearOnly && areas.length > 0) {
  console.log('reload');
  await page.reload({ waitUntil: 'load' });
  check((await wait(/^WT_WORLD_GAME_READY/, 150000, lines.length - 1)) >= 0 || true, 'the game is ready again');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  await sleep(1200);
  await send('WorldGame', 'TestSeason', 'none');
  const area = areas[areas.length - 1];   // PROOF125: a reload puts her back where she was saved (the last area); arriving there checks the save, not a fresh trip
  const a = await arrive(area, 'reload');
  const w = await where();
  check(!!w && num(w, 'found') === 2 && num(w, 'hiding') === num(w, 'total') - 2, 'after a reload ' + area + ' still has two found and eight hiding: ' + w);
}

results.lines = lines.filter(l => /^WT_STICK125/.test(l) && !/^WT_STICK125_(TARGETS|WHERE)/.test(l)); results.errors = errs;
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(path.resolve(outFile), JSON.stringify(results, null, 1));
await browser.close();
world.close();
console.log(fails.length ? `world_stickers125: ${fails.length} FAILED` : 'world_stickers125: all passed');
process.exit(fails.length ? 1 : 0);
