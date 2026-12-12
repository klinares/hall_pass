// Stage 15B box 2: the steampunk place, in the real browser. Needs a build made with `-steam15 on` (--dir points at it; the live world/ has the switch off) and its Bundles folder.
//   node Tests/Web/world_steam15.mjs --dir <site> [--gpu d3d11] [--shots <dir>] [--out <results.json>] [--quick]   (--quick: arrive, read the wasm heap, stop)
// Steps: the game boots and she arrives in the hub; the debug door (SendMessage Steam15 Go enter, needs ?wt_test) takes her, Bellatrix and the camera into the place through an empty transition scene
// (the hub is gone before the bundle downloads); she walks (planner and mask) to the station platform, up the ramp onto the raised dock and back down, through the factory gate, along both streets;
// E at each of the three refuel stations gives `S15_REFUEL`; the way back (E at the leave spot) returns to the hub; memory after leaving is not above what it was before the first visit by more
// than a small margin and a second visit does not grow the wasm heap; no console errors.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const dir = path.resolve(opt('--dir', 'D:/repos/scratchbuild/steam15/site1'));
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const uncap = argv.includes('--uncap');
const linesOut = opt('--lines', '');
const shots = opt('--shots', '');
const outFile = opt('--out', '');
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl', '--enable-precise-memory-info', ...(uncap ? ['--disable-gpu-vsync', '--disable-frame-rate-limit'] : []), '--js-flags=--expose-gc'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--enable-precise-memory-info', '--js-flags=--expose-gc'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 } });
await ctx.addInitScript(t => { try { if (!sessionStorage.getItem('s15_seeded')) { localStorage.setItem('worldtour.v1', t); sessionStorage.setItem('s15_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = []; let crashed = false;
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text().slice(0, 240)); });
page.on('pageerror', e => errs.push('PAGEERR ' + String(e).slice(0, 240))); page.on('crash', () => { crashed = true; });
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end && !crashed) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
const go = cmd => send('Steam15', 'Go', cmd);
const heap = () => page.evaluate(() => { if (window.gc) window.gc(); const m = window.__wtInstance && window.__wtInstance.Module; return m && m.HEAPU8 ? +(m.HEAPU8.length / 1048576).toFixed(1) : null; });
const shot = async name => { if (!shots) return; fs.mkdirSync(shots, { recursive: true }); await page.screenshot({ path: path.join(shots, name + '.png') }); };
const pos = async () => { const mk = lines.length; await go('pos'); const i = await wait(/^S15_POS /, 5000, mk); if (i < 0) return null; const f = lines[i].split(' '); return { x: +f[1], y: +f[2], z: +f[3], dx: +f[5], dy: +f[6], dz: +f[7], line: lines[i] }; };
const walk = async (x, z, ms = 70000) => {
  const mk = lines.length; await go('walkto:' + x + ',' + z); await wait(/^S15_WALKTO /, 5000, mk);
  const end = Date.now() + ms; let p = null, last = 1e9, still = 0;
  while (Date.now() < end) { await sleep(700); p = await pos(); if (!p) continue; const d = Math.hypot(p.x - x, p.z - z); if (d < 1.2) return { ok: true, p, d }; if (Math.abs(d - last) < 0.05) { if (++still > 5) break; } else still = 0; last = d; }
  return { ok: false, p, d: p ? Math.hypot(p.x - x, p.z - z) : null };
};
const key = async (k, after = 200) => { await page.keyboard.down(k); await sleep(130); await page.keyboard.up(k); await sleep(after); };
const res = { dir, gpu, uncap };
const fps = async (ms = 4000) => page.evaluate(ms => new Promise(r => { let n = 0; const t0 = performance.now(); const f = () => { n++; if (performance.now() - t0 < ms) requestAnimationFrame(f); else r(+(n * 1000 / (performance.now() - t0)).toFixed(1)); }; requestAnimationFrame(f); }), ms);

const t0 = Date.now();
await page.goto(server.url + '?wt_test=1' + opt('--q', ''), { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(1200);
let mk = lines.length; await send('WorldGame', 'TestHub', 'go');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 180000, mk)) >= 0, 'she arrives in the hub'); await sleep(3000);
check(lines.some(l => /^S15_HOST ready/.test(l)), 'the Steam15 debug host is there (switch on)');
res.heapHub = await heap(); await go('mem:hub'); await sleep(400);

async function visit(n) {
  mk = lines.length; await go('enter');
  const i = await wait(/^S15_READY|^S15_FAIL/, 240000, mk);
  check(i >= 0 && /^S15_READY/.test(lines[i]), 'visit ' + n + ': the place is up (' + (i >= 0 ? lines[i] : 'timeout') + ')');
  await sleep(2500);
  const heapIn = await heap(); res['heapIn' + n] = heapIn;
  const p = await pos(); check(p && p.z < 0 && Math.abs(p.x - 22.5) < 3, 'visit ' + n + ': she is at the arrival point ' + (p ? p.line : 'none'));
  check(p && /scene=Steam15 place=coffee/.test(p.line), 'visit ' + n + ': the scene is Steam15');
  check(p && p.dz !== 0, 'visit ' + n + ': Bellatrix came along ' + (p ? p.line : ''));
  return p;
}
async function leave(n) {
  const w = await walk(22.5, -6.6, 40000); check(w.ok, 'visit ' + n + ': to the way back');
  mk = lines.length; await key('e', 400);
  check((await wait(/^S15_LEFT/, 120000, mk)) >= 0, 'visit ' + n + ': she is back in the hub (E at the leave spot)');
  await sleep(3000); res['heapLeft' + n] = await heap(); await go('mem:after' + n); await sleep(300);
}

await visit(1);
await shot('s15_arrive');
if (argv.includes('--quick')) { if (uncap) { await sleep(2500); res.fpsArrive = await fps(3500); console.log('  fps at the arrival point ' + res.fpsArrive); } res.peakWasmMB = await heap(); res.nre = lines.filter(l => /^NullReferenceException/.test(l)).length; if (linesOut) fs.writeFileSync(linesOut, lines.map((l, i) => i + ' ' + l.slice(0, /NullRef|Exception/.test(l) ? 1500 : 200)).join('\n')); res.hub = res.heapHub; console.log(JSON.stringify(res)); if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1)); await browser.close(); await server.close(); process.exit(0); }
if (argv.includes('--shotset3')) {
  await sleep(7000); await shot('15B_square');
  let q = await walk(48, 18); q = await walk(51, 50); q = await walk(54, 47, 20000); await sleep(600);
  await go('shotcam:47,7.2,53,58.5,8.2,47,62'); await sleep(900); await shot('15B_dock');
  await go('shotcam:44,9.5,40,60,9,47,58'); await sleep(900); await shot('15B_dock2');
  q = await walk(48, 18); q = await walk(46, 10, 40000); await sleep(600);
  await go('shotcam:36,2.4,9.2,52,3.2,10.5,60'); await sleep(900); await shot('15B_street_east');
  await go('shotcam:32,6,-2,52,3,12,62'); await sleep(900); await shot('15B_street_east2');
  console.log('SHOTSET3 done'); await browser.close(); await server.close(); process.exit(0);
}
if (argv.includes('--shotset2')) {
  await sleep(1000);
  let q = await walk(48, 18); q = await walk(48, 32, 30000); await sleep(800); await shot('15B_d1_ramp');
  q = await walk(51, 47); q = await walk(57, 47, 20000); await sleep(800); await shot('15B_d2_deck_east');
  q = await walk(51, 47, 20000); q = await walk(51, 56, 20000); await sleep(800); await shot('15B_d3_deck_north');
  q = await walk(48, 18); q = await walk(30, 10); q = await walk(44, 10, 30000); await sleep(800); await shot('15B_e1_east44');
  q = await walk(40, 10, 20000); await sleep(800); await shot('15B_e2_east40');
  console.log('SHOTSET2 done'); await browser.close(); await server.close(); process.exit(0);
}
if (argv.includes('--shotset')) {
  await sleep(6000); await shot('15B_square');
  let q = await walk(14.8, 38); await sleep(800); await shot('15B_station');
  q = await walk(48, 18); q = await walk(51, 50); q = await walk(55, 50, 20000); await sleep(800); await shot('15B_dock');
  q = await walk(48, 18); q = await walk(22, 6); q = await walk(13.5, 6, 20000); await sleep(800); await shot('15B_gate');
  q = await walk(24, -14); q = await walk(24, -30, 30000); await sleep(800); await shot('15B_street_south');
  q = await walk(36, 10); q = await walk(52, 10, 30000); await sleep(800); await shot('15B_street_east');
  console.log('SHOTSET done'); await browser.close(); await server.close(); process.exit(0);
}
if (argv.includes('--s15c')) {   // 15C shots: the game's own camera first, then hand-set cameras ("--cams name:x,y,z,tx,ty,tz,fov;name2:..." after "--cwalk x,z")
  await sleep(6000); await shot('15C_square');
  let q = await walk(14.8, 38); await sleep(800); await shot('15C_station');
  if (!argv.includes('--camsonly')) { q = await walk(22, 6); q = await walk(14.5, 6, 20000); await sleep(800); await shot('15C_gate'); }
  q = await walk(24, -14); q = await walk(24, -30, 30000); await sleep(800); await shot('15C_street_south');
  const cams = opt('--cams', ''); await go('cam:30,3,0,31,3,5');
  for (const c of cams.split(';').filter(Boolean)) { const [nm, v] = c.split(':'); const cw = v.split('@'); if (cw[1]) { const [wx, wz] = cw[1].split(',').map(Number); await walk(wx, wz, 40000); } await go('cam:' + cw[0].split(',').slice(0,6).join(',')); await sleep(1200); await shot(nm); }
  console.log('S15C shots done'); await browser.close(); await server.close(); process.exit(0);
}
const lm = lines.find(l => /^S15_MEM before/.test(l)), li = [...lines].reverse().find(l => /^S15_MEM in/.test(l)); res.memBefore = lm; res.memIn = li;
// the station platform
let w = await walk(14.8, 38); check(w.ok, 'walk to the station platform ' + JSON.stringify(w.p && w.p.line)); await shot('s15_platform'); res.fpsPlatform = await fps(); console.log('  fps at the platform ' + res.fpsPlatform);
// the dock: ramp foot, deck, back down
w = await walk(48, 18); check(w.ok, 'walk to the ramp foot');
w = await walk(51, 52); check(w.ok && w.p.y > 4.3, 'walk up the ramp onto the raised dock (y=' + (w.p ? w.p.y : '?') + ')'); await shot('s15_dock');
w = await walk(48, 18); check(w.ok && w.p.y < 0.6, 'and back down (y=' + (w.p ? w.p.y : '?') + ')');
// the factory gate and yard, both streets
w = await walk(2, 6); check(w.ok && w.p.x < 9, 'through the factory gate into the yard'); await shot('s15_yard');
w = await walk(24, -30); check(w.ok, 'along the south street');
w = await walk(62, 10); check(w.ok, 'along the east street'); await shot('s15_east'); res.fpsEast = await fps(); console.log('  fps east street ' + res.fpsEast);
// refuel stations
for (const [id, x, z] of [['s1', 30.8, 1.6], ['s3', 12.6, 9.2], ['s2', 27.0, 21.0]]) {
  w = await walk(x, z, 70000); check(!!w.p && Math.hypot(w.p.x - x, w.p.z - z) < 2.6, 'walk to refuel ' + id);
  mk = lines.length; await sleep(500); await key('e', 500);
  check((await wait(new RegExp('^S15_REFUEL station=' + id + ' '), 4000, mk)) >= 0, 'E at refuel ' + id + ' gives a puff and a sound');
  if (id === 's1') await shot('s15_refuel');
}
await leave(1);
const afterFirst = res.heapLeft1;
await visit(2);
await leave(2);
for (const n of [3, 4]) { await visit(n); await leave(n); }
check(res.heapIn4 <= res.heapIn2 + 17, 'four visits in a row: the wasm heap on entering is flat (' + [res.heapIn1, res.heapIn2, res.heapIn3, res.heapIn4].join(', ') + ' MB; 16 MB steps on a linear build)');
check(res.heapLeft4 <= res.heapLeft2 + 17, 'four visits: the heap after leaving is flat (' + [res.heapLeft1, res.heapLeft2, res.heapLeft3, res.heapLeft4].join(', ') + ' MB)');
check(res.heapIn2 <= res.heapIn1 + 17, 'second visit: the wasm heap did not grow (' + res.heapIn1 + ' then ' + res.heapIn2 + ' MB)');
check(res.heapLeft2 <= res.heapLeft1 + 17, 'after leaving twice the heap is no higher than after leaving once (' + res.heapLeft1 + ' then ' + res.heapLeft2 + ' MB)');
const memLine = tag => lines.find(l => new RegExp('^S15_MEM ' + tag + ' ').test(l)) || '';
const tot = l => { const m = /total=(\d+)/.exec(l); return m ? +m[1] : null; };
res.memAfter1 = memLine('after1'); res.memAfter2 = memLine('after2');
check(tot(res.memAfter2) !== null && tot(res.memAfter2) <= tot(res.memAfter1) + 12, 'managed + native total after the second leave is within 12 MB of the first (' + tot(res.memAfter1) + ' then ' + tot(res.memAfter2) + ')');
if (linesOut) fs.writeFileSync(linesOut, lines.map((l, i) => i + ' ' + l.slice(0, /NullRef|Exception/.test(l) ? 1500 : 200)).join('\n'));
const bad = errs.filter(e => !/favicon|Failed to load resource.*404/.test(e));
check(bad.length === 0, 'no console errors (' + bad.length + ')' + (bad.length ? ' ' + bad.slice(0, 4).join(' | ') : ''));
check(!crashed, 'the page did not crash');
res.errors = bad.slice(0, 10); res.fails = fails; res.seconds = Math.round((Date.now() - t0) / 1000);
if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1));
console.log(JSON.stringify(res));
await browser.close(); await server.close();
console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED');
process.exit(fails.length ? 1 : 0);
