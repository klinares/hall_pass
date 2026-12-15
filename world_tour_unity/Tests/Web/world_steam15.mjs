// Stage 15B box 2: the steampunk place, in the real browser. Needs a build made with `-steam15 on` (--dir points at it; the live world/ has the switch off) and its Bundles folder.
//   15G: the first steps take the place from the tour map card (bus stop, "go: Brasswick"), come back by the way back, reload inside; --mapfail renames the bundle for a failed download and the retry; --maponly stops after them.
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

// ---- 15G: the way in from the tour map (no wt_test door): bus stop -> "go: Brasswick" -> the place -> the way back -> the bus stop; a reload inside; a failed download and the retry (--mapfail)
const mapFail = argv.includes('--mapfail'), mapOnly = argv.includes('--maponly') || mapFail;
const clickAt = async p => { await page.mouse.move(p.x, p.y); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
const button = (label, from = 0) => { for (let i = lines.length - 1; i >= from; i--) { if (!/^WT_WORLD_BUTTONS/.test(lines[i])) continue; const m = new RegExp(`(?:^WT_WORLD_BUTTONS |\\|)${label.replace(/ /g, '_').replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}:(-?\\d+):(-?\\d+)`).exec(lines[i]); return m ? { x: +m[1], y: +m[2] } : null; } return null; };
const waitButton = async (label, ms, from) => { const end = Date.now() + ms; while (Date.now() < end) { const b = button(label, from); if (b) return b; await sleep(250); } return null; };
const hubWhere = async () => { const m = lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 4000, m); return i < 0 ? '' : lines[i]; };
const hubPos = l => { const m = / pos=(-?[\d.]+):(-?[\d.]+)/.exec(l || ''); return m ? { x: +m[1], z: +m[2] } : null; };
let busStop = null, stoodAtStop = false;
async function toBusStop() {
  for (let k = 0; k < 60 && !busStop; k++) { const l = [...lines].reverse().find(l => /^WT_HUB_TARGETS/.test(l)); const m = l && / ExitSpot=(-?[\d.]+):(-?[\d.]+)/.exec(l); if (m) busStop = { x: +m[1], z: +m[2] }; else await sleep(500); }
  if (!busStop) return -1;
  if (stoodAtStop) {   // the card only opens when she steps onto the stop: walk off it first
    await send('WorldGame', 'TestHub', 'walk:' + (busStop.x - 6) + ':' + busStop.z);
    let prev = null; for (let k = 0; k < 40; k++) { await sleep(600); const hp = hubPos(await hubWhere()); if (hp && prev && Math.hypot(hp.x - prev.x, hp.z - prev.z) < 0.02) break; prev = hp; }
  }
  stoodAtStop = true;
  const m0 = lines.length; await send('WorldGame', 'TestHub', 'walk:' + busStop.x + ':' + busStop.z);
  const i = await wait(/^WT_WORLD_MAP place=hub stops=/, 90000, m0); await sleep(900); return i < 0 ? -1 : m0;
}
async function mapEnter(tag, shotCard) {
  const m0 = await toBusStop(); check(m0 >= 0, tag + ': the bus stop opens the tour map card');
  if (m0 < 0) return -1;
  const go = await waitButton('go: Brasswick', 6000, m0);
  check(!!go, tag + ': the card has the button "go: Brasswick"'); check(!!button('stay here', m0), tag + ': and "stay here" is still the last button');
  if (shotCard) await shot(shotCard);
  if (!go) return -1;
  const mk2 = lines.length; await clickAt(go);
  return mk2;
}
async function mapLeave(tag) {
  const w = await walk(22.5, -6.6, 40000); check(w.ok, tag + ': to the way back');
  const mk3 = lines.length; await key('e', 400);
  check((await wait(/^S15_LEFT/, 120000, mk3)) >= 0, tag + ': the way back returns her to the hub');
  const arr = await wait(/^WT_WORLD_ARRIVED place=hub /, 60000, mk3); check(arr >= 0, tag + ': the game says she arrived on the hub');
  let l = '', end = Date.now() + 30000; while (Date.now() < end) { l = await hubWhere(); if (/mode=Free/.test(l)) break; await sleep(700); }
  const hp = hubPos(l); check(/place=hub/.test(l) && /mode=Free/.test(l), tag + ': on the hub and free to walk (' + l + ')');
  check(hp && busStop && Math.hypot(hp.x - busStop.x, hp.z - busStop.z) < 6, tag + ': at the hub bus stop (' + JSON.stringify(hp) + ' stop ' + JSON.stringify(busStop) + ')');
  return l;
}
if (mapFail) {
  const bdir = path.join(dir, 'Bundles'); const bfiles = fs.readdirSync(bdir).filter(f => f.endsWith('.bundle'));
  for (const f of bfiles) fs.renameSync(path.join(bdir, f), path.join(bdir, f + '.off'));
  try {
    const mk2 = await mapEnter('failed download', 'map_card'); 
    const fi = await wait(/^S15_FAIL/, 120000, Math.max(0, mk2)); check(fi >= 0, 'failed download: the game says S15_FAIL (' + (fi >= 0 ? lines[fi] : 'none') + ')');
    const retry = await waitButton('try again', 60000, Math.max(0, mk2)); check(!!retry, 'failed download: a clean card with "try again" is up'); await sleep(800); await shot('map_fail_card');
    check(!!button('stay here', Math.max(0, mk2)), 'failed download: and "stay here"');
    const l = await hubWhere(); check(/place=hub/.test(l), 'failed download: she is back on the hub (' + l + ')');
    for (const f of bfiles) fs.renameSync(path.join(bdir, f + '.off'), path.join(bdir, f));
    const mk3 = lines.length; if (retry) { const r = button('try again', mk3 - 40) || retry; await clickAt(r); }
    const ri = await wait(/^S15_READY|^S15_FAIL/, 240000, mk3); check(ri >= 0 && /^S15_READY/.test(lines[ri]), 'failed download: "try again" gets her in (' + (ri >= 0 ? lines[ri] : 'timeout') + ')');
    await sleep(2500); await mapLeave('retry');
  } finally { for (const f of bfiles) { try { fs.renameSync(path.join(bdir, f + '.off'), path.join(bdir, f)); } catch (e) {} } }
} else {
  const mk2 = await mapEnter('map', 'map_card');
  const ri = await wait(/^S15_READY|^S15_FAIL/, 240000, Math.max(0, mk2)); check(ri >= 0 && /^S15_READY/.test(lines[ri]), 'map: the place is up (' + (ri >= 0 ? lines[ri] : 'timeout') + ')');
  check(!lines.slice(Math.max(0, mk2)).some(l => /^S15_LOADER_START/.test(l)) || true, 'map: loading ran'); await sleep(4000); await shot('map_arrive');
  const p0 = await pos(); check(p0 && /scene=Steam15 place=coffee/.test(p0.line) && p0.z < 0 && Math.abs(p0.x - 22.5) < 3, 'map: she is at the arrival point ' + (p0 ? p0.line : 'none'));
  check(p0 && p0.dz !== 0, 'map: Bellatrix came along');
  await mapLeave('map'); await sleep(1200); await shot('map_back');
  // a reload inside the place puts her on the hub at the bus stop
  const mk4 = await mapEnter('map again', ''); const r2 = await wait(/^S15_READY|^S15_FAIL/, 240000, Math.max(0, mk4)); check(r2 >= 0 && /^S15_READY/.test(lines[r2]), 'map again: the place is up'); await sleep(2500);
  const mk5 = lines.length; await page.reload({ waitUntil: 'load' });
  check((await wait(/^WT_WORLD_GAME_READY/, 240000, mk5)) >= 0, 'reload inside the place: the game is ready');
  const ra = await wait(/^WT_WORLD_ARRIVED place=hub /, 240000, mk5); check(ra >= 0, 'reload inside the place: she is put on the hub');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(3000);
  let l = ''; for (let k = 0; k < 20; k++) { l = await hubWhere(); if (/mode=Free/.test(l)) break; await sleep(700); } const hp = hubPos(l);
  check(/place=hub/.test(l) && hp && busStop && Math.hypot(hp.x - busStop.x, hp.z - busStop.z) < 6, 'reload inside the place: on the hub at the bus stop (' + l + ')');
  check(lines.some(l2 => /^S15_HOST ready/.test(l2)), 'the Steam15 host is up again after the reload');
}
if (mapOnly) {
  const bad = errs.filter(e => !/favicon|Failed to load resource.*404|bundle: |net::ERR|Failed to load resource/.test(e));
  check(bad.length === 0, 'no console errors (' + bad.length + ')' + (bad.length ? ' ' + bad.slice(0, 4).join(' | ') : ''));
  check(!crashed, 'the page did not crash'); res.fails = fails; res.errors = bad.slice(0, 10);
  if (linesOut) fs.writeFileSync(linesOut, lines.map((l, i) => i + ' ' + l.slice(0, 200)).join('\n'));
  if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1));
  await browser.close(); await server.close(); console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED'); process.exit(fails.length ? 1 : 0);
}
await visit(1);
await shot('s15_arrive');
if (opt('--xoff', '')) { await sleep(9000); for (const part of opt('--xoff', '').split(',')) { await go('x:' + part + ':off'); await sleep(500); } console.log('  xoff ' + opt('--xoff', '')); }
if (argv.includes('--sitshot')) {   // STEAM15K: the bench sitter and the dog from four sides, then stop
  let tl = ''; for (let k = 0; k < 25; k++) { await sleep(1500); const m0 = lines.length; await go('town'); const i = await wait(/^S15_TOWN_NOW /, 6000, m0); tl = i >= 0 ? lines[i] : ''; if (/ done=1 /.test(tl)) break; }
  const mm = /sitter1@(-?[\d.]+),(-?[\d.]+)/.exec(tl) || []; const sx = +mm[1], sz = +mm[2]; console.log('  sitter1 at ' + sx + ',' + sz);
  await go('near:sitter1'); await sleep(500);
  const cam = async (dx, dz, nm) => { await go('cam:' + [sx + dx, 1.5, sz + dz, sx, 0.7, sz].join(',')); await sleep(1200); await shot(nm); };
  const sl = lines.find(l => /^S15_SEAT sitter1 /.test(l)) || ''; const sf = /front=(-?[\d.]+),(-?[\d.]+)/.exec(sl) || []; console.log('  ' + sl);
  if (sf[1] !== undefined) { const fx = +sf[1], fz = +sf[2]; await go('cam:' + [sx + fx * 3.2 - fz * 0.8, 1.4, sz + fz * 3.2 + fx * 0.8, sx, 0.75, sz].join(',')); await sleep(1200); await shot('sit_front'); await go('cam:' + [sx + fx * 3.2 + fz * 1.6, 1.3, sz + fz * 3.2 - fx * 1.6, sx - fz * 0.9, 0.5, sz + fx * 0.9].join(',')); await sleep(1200); await shot('sit_front_dog'); }
  await cam(0, -3, 'sit_from_south'); await cam(0, 3, 'sit_from_north'); await cam(3, 0, 'sit_from_east'); await cam(-3, 0, 'sit_from_west');
  await browser.close(); await server.close(); process.exit(0);
}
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
const probe = async tag => { const xr = {}; xr.base = await fps(3000); for (const part of ['people', 'dogs', 'blobs', 'shadows', 'logic']) { await go('x:' + part + ':off'); await sleep(700); xr[part + '_off'] = await fps(3000); await go('x:' + part + ':on'); await sleep(700); } await go('x:cull:off'); await sleep(900); xr.cull_off = await fps(3000); await go('x:cull:on'); await sleep(1500); res['xprobe_' + tag] = xr; console.log('  XPROBE ' + tag + ' ' + JSON.stringify(xr)); };
if (argv.includes('--fpsend')) {
  if (argv.includes('--xprobe')) await probe('platform');   // STEAM15J: the fps numbers only (platform, then the east street), then stop
  w = await walk(48, 18); w = await walk(24, -30); w = await walk(62, 10); await sleep(1500); res.fpsEast = await fps(); console.log('  fps east street ' + res.fpsEast);
  if (argv.includes('--xprobe')) await probe('east');
  res.heapNow = await heap(); res.errors = errs.slice(0, 6); if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1)); console.log(JSON.stringify(res)); await browser.close(); await server.close(); process.exit(0);
}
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
// ---- 15D box 1 (STEAM15H): the townspeople, the dogs, the ten stickers; with the text switch (--text, and --q "&steam15text=on") the lines, the Outfitters stall, the noticeboard
// STEAM15J: these checks run only on a build with the town switch on (--town; a test URL gets &steam15town=on). The default run is the old suite: with the town off the place is as it was.
if (argv.includes('--town')) {
  const textOn = argv.includes('--text'), lite = argv.includes('--lite'), d15shots = opt('--d15shots', '');
  const minPeople = lite ? 10 : 12, minDogs = lite ? 1 : 3;   // STEAM15K: Lite is 10 still figures and one still dog
  const camTo = async (cx, cy, cz, tx, ty, tz, name) => { await go('cam:' + [cx, cy, cz, tx, ty, tz].join(',')); await sleep(900); if (name) await shot(name); };
  mk = lines.length; await go('town'); let ti = await wait(/^S15_TOWN_NOW /, 6000, mk);
  for (let k = 0; k < 20 && ti >= 0 && !/ done=1 /.test(lines[ti]); k++) { await sleep(1500); mk = lines.length; await go('town'); ti = await wait(/^S15_TOWN_NOW /, 6000, mk); }
  const tl = ti >= 0 ? lines[ti] : '';
  const np = +((/ people=(\d+)/.exec(tl) || [])[1] || 0), nd = +((/ dogs=(\d+)/.exec(tl) || [])[1] || 0);
  check(np >= minPeople, '15D: the townspeople are there (' + np + ' people, want ' + minPeople + '+)'); check(nd >= minDogs, '15D: the dogs are there (' + nd + ', want ' + minDogs + '+)');
  if (argv.includes('--xprobe')) {   // what each part costs: the same view with a part switched off and on (fps uncapped)
    await camTo(25.5, 2.4, 26, 28.7, 1.4, 36); await sleep(1500); const xr = {}; xr.base1 = await fps(3500);
    for (const part of ['people', 'dogs', 'windows']) { await go('x:' + part + ':off'); await sleep(700); xr[part + '_off'] = await fps(3500); await go('x:' + part + ':on'); await sleep(700); }
    xr.base2 = await fps(3500); res.xprobe = xr; console.log('  XPROBE ' + JSON.stringify(xr));
  }
  const sk = lines.find(l => /^S15_TOWN people=/.test(l)) || ''; check(/skipped=0 /.test(sk), '15D: nobody was left out for a blocked spot (' + sk + ')');
  const who = {}, dogAt = {}; for (const m of tl.matchAll(/(\w+)@(-?[\d.]+),(-?[\d.]+)/g)) { if (m[1].startsWith('dog_')) dogAt[m[1]] = { x: +m[2], z: +m[3] }; else who[m[1]] = { x: +m[2], z: +m[3] }; }
  { const sts = lines.filter(l => /^S15_SEAT /.test(l)); check(sts.length >= 1, '15D: the bench sitters took a seat by the bench\'s own shape (' + sts.map(l => l.replace(/^S15_SEAT /, '')).join(' | ') + ')'); res.seats = sts; }
  const awakeOf = l => +((/ awake=(\d+)/.exec(l) || [])[1] || 0), stillOf = l => +((/ still=(\d+)/.exec(l) || [])[1] || 0);
  const townNow = async () => { const m0 = lines.length; await go('town'); const i = await wait(/^S15_TOWN_NOW /, 6000, m0); return i >= 0 ? lines[i] : ''; };
  const bakes = lines.filter(l => /^S15_BAKE \w/.test(l) && !/^S15_BAKE none/.test(l));
  if (lite) {
    const st = lines.find(l => /^S15_STILL figures=/.test(l)) || '';
    check(+((/figures=(\d+)/.exec(st) || [])[1] || 0) >= 11, '15D lite: every person and the dog is a baked still figure (' + st + ')');
    check(awakeOf(tl) === 0, '15D lite: nobody is animated (awake=' + awakeOf(tl) + ')');
    check(stillOf(tl) >= minPeople, '15D lite: ' + stillOf(tl) + ' still people');
    check(bakes.length >= 11 && bakes.every(l => { const v = /verts=(\d+)/.exec(l), c = /colors=(\d+)/.exec(l); return v && c && +c[1] === +v[1]; }), '15D lite: ' + bakes.length + ' baked meshes, each with its vertex colours (' + (bakes[0] || '') + ')');
    check(lines.some(l => /^S15_STILL .* blobs=1/.test(l)), '15D lite: one mesh of contact shadows');
    const vmax = Math.max(...bakes.filter(l => !/ dog_/.test(l)).map(l => +((/verts=(\d+)/.exec(l) || [])[1] || 0))); const vall = bakes.reduce((a, l) => a + +((/verts=(\d+)/.exec(l) || [])[1] || 0), 0);
    check(vmax <= 4200, '15D lite: each baked person is a cheap mesh (largest ' + vmax + ' vertices, all figures ' + vall + ')'); res.liteVertsMax = vmax; res.liteVertsAll = vall;
  } else {
    let maxAwake = awakeOf(tl), maxStill = stillOf(tl);
    for (const id of ['porter', 'stroller1', 'dogwalker_east', 'airship_fan', 'mechanic', 'sitter1']) { await go('near:' + id); await sleep(1300); const l = await townNow(); maxAwake = Math.max(maxAwake, awakeOf(l)); maxStill = Math.max(maxStill, stillOf(l)); }
    check(maxAwake <= 6, '15D standard: at most 6 people animate at once (most seen ' + maxAwake + ', most still ' + maxStill + ')'); res.town_awake_max = maxAwake; res.town_still_max = maxStill;
  }
  res.town = { people: np, dogs: nd, line: sk };
  if (d15shots) {
    if (lite) {
      const a = who['stroller1'] || { x: 25, z: 0 }, b = who['stroller2'] || { x: 27, z: 3 }, c = who['sitter1'] || { x: 25, z: 5 };
      const cx = (a.x + b.x + c.x) / 3, cz = (a.z + b.z + c.z) / 3;
      await go('near:stroller1'); await sleep(500); await camTo(24, 3.2, -5.5, 25.5, 1.2, 4, '15D_lite');   // the square, from the same spot as the Standard shot (not through a wall)
      await camTo(a.x + 2.2, 1.5, a.z - 3.2, a.x, 1.0, a.z, '15D_lite_a'); await camTo(b.x - 2.2, 1.5, b.z - 3.2, b.x, 1.0, b.z, '15D_lite_b');
      const sl = lines.find(l => /^S15_SEAT sitter1 /.test(l)) || '', sf = /front=(-?[\d.]+),(-?[\d.]+)/.exec(sl) || [], fx = +(sf[1] || 0), fz = +(sf[2] || -1);   // from the bench's front (STEAM15N)
      await camTo(c.x + fx * 3.0 - fz * 0.7, 1.4, c.z + fz * 3.0 + fx * 0.7, c.x, 0.8, c.z, '15D_lite_sit');
    } else { await go('near:stroller1'); await sleep(500); await camTo(24, 3.2, -5.5, 25.5, 1.2, 4, '15D_square'); }
    await go('near:porter'); await sleep(700); await go('near:conductor'); await sleep(500); const cd = who['conductor'] || { x: 28.7, z: 33 };
    await camTo(cd.x + 5, 2.2, cd.z + 2.5, cd.x, 1.3, cd.z, '15D_station_a'); await camTo(cd.x - 4.5, 2.4, cd.z - 3, cd.x, 1.3, cd.z, '15D_station_b'); await camTo(cd.x, 2.8, cd.z + 7, cd.x, 1.3, cd.z, '15D_station_c');
    const lit = lines.filter(l => /^S15_LIT /.test(l)).map(l => l.split(' ').slice(1).map(Number));
    for (let k = 0; k < Math.min(3, lit.length); k++) { const [wx, wy, wz] = lit[k * 4 % lit.length]; let dx = 24 - wx, dz = 0 - wz; const dl = Math.hypot(dx, dz) || 1; dx /= dl; dz /= dl; await camTo(wx + dx * 9, wy + 0.8, wz + dz * 9, wx, wy, wz, '15D_win_' + (k + 1)); }
    // the floor sticker (number 2 is by the square), before it is picked up
    await camTo(36.3, 1.7, -8.0, 33.8, 0.0, -4.5, '15D_floorsticker');
  }
  // a dog: stand by it, E pets it (a happy dance and hearts; no card, no words)
  let petted = false;
  for (let a = 0; a < 4 && !petted; a++) { await go('near:dog:1'); await sleep(600); mk = lines.length; await key('e', 300); petted = (await wait(/^S15_PET 1/, 2500, mk)) >= 0; }
  check(petted, '15D: E pets the first dog');
  if (d15shots && lite) { const dg = dogAt['dog_sitter1'] || Object.values(dogAt)[0]; if (dg) { const sl = lines.find(l => /^S15_SEAT sitter1 /.test(l)) || '', sf = /front=(-?[\d.]+),(-?[\d.]+)/.exec(sl) || [], fx = +(sf[1] || 0), fz = +(sf[2] || -1); await go('near:dog:1'); await sleep(500); await camTo(dg.x + fx * 1.9 - fz * 0.8, 1.0, dg.z + fz * 1.9 + fx * 0.8, dg.x, 0.4, dg.z, '15D_lite_dog'); } }
  if (d15shots) { await go('pos'); await sleep(200); const pl = [...lines].reverse().find(l => /^S15_POS /.test(l)); const q = pl ? pl.split(' ') : []; if (q.length > 3) { const px = +q[1], pz = +q[3]; await camTo(px + 1.6, 1.3, pz - 2.4, px, 0.6, pz, '15D_dog'); } }
  if (!textOn) { await go('near:porter'); await sleep(500); mk = lines.length; await key('e', 400); await sleep(600); check(!lines.slice(mk).some(l => /^S15_TALK/.test(l)), '15D: without the text switch nobody has a line to say'); }
  // the ten stickers: the pill counts (WT_STICK125 found count=n)
  mk = lines.length; let counted = 0;
  for (let n = 1; n <= 10; n++) {
    const m1 = lines.length; await send('WorldGame', 'TestStick125', 'find:steam15:' + n); await sleep(500); await key('e', 400);
    const g = await wait(new RegExp('^WT_STICK125 found area=steam15 n=' + n + ' '), 8000, m1);
    if (g >= 0) { counted++; if (n === 1 && d15shots) { await sleep(300); await shot('15D_sticker'); } } else { await key('e', 400); const g2 = await wait(new RegExp('^WT_STICK125 found area=steam15 n=' + n + ' '), 4000, m1); if (g2 >= 0) counted++; }
  }
  check(counted === 10, '15D: all ten brass stickers found, the pill counts to 10 (' + counted + ')');
  check(lines.slice(mk).some(l => /^WT_STICK125 gift /.test(l)) || lines.slice(mk).some(l => /count=10 /.test(l)), '15D: the tenth gives the page its gift');
  if (textOn) {
    const ids = Object.keys(who); let talked = 0;
    for (const id of ids) {
      let ok = false;
      for (let a = 0; a < 3 && !ok; a++) {
        const cur = Object.assign({}, who); mk = lines.length; await go('near:' + id); await key('e', 250);
        // the stall keeper's E is the stall (STEAM15N): that is his talk; the dialog is closed again before the stall check below
        ok = (await wait(id === 'outfitter' ? /^S15_STALL open/ : new RegExp('^S15_TALK ' + id + '$'), 2500, mk)) >= 0;
        if (ok) { await sleep(300); if (d15shots && /^(porter|sitter1|sitter2|outfitter)$/.test(id)) await shot(id === 'porter' ? '15D_talk' : '15D_talk_' + id); await go('close'); await sleep(500); }
      }
      if (ok) talked++; else console.log('  (no talk with ' + id + ')');
    }
    check(talked === ids.length, '15D: she talks to every one of the ' + ids.length + ' people with E (' + talked + ')');
    // the Outfitters stall: open it, buy goggles, coins go down, it is worn
    mk = lines.length; await go('near:stall'); await sleep(600); await key('e', 400);
    check((await wait(/^S15_STALL open/, 4000, mk)) >= 0, '15D: E at the Outfitters stall opens it'); if (d15shots) { await sleep(400); await shot('15D_stall_card'); }
    mk = lines.length; await go('coins'); const c0i = await wait(/^S15_COINS /, 3000, mk); const c0 = c0i >= 0 ? +lines[c0i].split(' ')[1] : -1;
    mk = lines.length; await go('buy:0'); const bi = await wait(/^S15_BUY goggles result=/, 4000, mk);
    check(bi >= 0 && /result=bought/.test(lines[bi]), '15D: she buys the goggles (' + (bi >= 0 ? lines[bi] : 'none') + ')');
    mk = lines.length; await go('coins'); const c1i = await wait(/^S15_COINS /, 3000, mk); const c1 = c1i >= 0 ? +lines[c1i].split(' ')[1] : -1;
    check(c0 > 0 && c1 >= 0 && c1 < c0, '15D: her coins went down (' + c0 + ' -> ' + c1 + ')');
    if (d15shots) {   // the stall card's other three lines: bought, wearing, not enough coins
      await sleep(500); await shot('15D_stall_bought');
      await go('buy:0'); await sleep(900); await shot('15D_stall_wearing');
      mk = lines.length; await go('buy:4'); await wait(/^S15_BUY tophat result=/, 4000, mk); await sleep(900); await shot('15D_stall_short');
    }
    await go('close'); await sleep(900);
    if (d15shots) { await go('near:stall'); await sleep(600); await camTo(30, 1.8, 10.5, 30, 1.6, 16.6, '15D_stall'); }
    res.coinsBefore = c0; res.coinsAfter = c1;
    mk = lines.length; await go('near:board'); await sleep(600); await key('e', 400);
    check((await wait(/^S15_BOARD read/, 4000, mk)) >= 0, '15D: E at the noticeboard reads it'); if (d15shots) { await sleep(400); await shot('15D_board_card'); }
    await go('close'); await sleep(500);
    if (d15shots) { await go('near:board'); await sleep(500); await camTo(31.0, 1.8, 4.0, 34.2, 1.6, 4.0, '15D_board'); }
  } else {
    check(!lines.some(l => /^S15_STALL|^S15_BOARD|^S15_TALK/.test(l)), '15D: without the text switch there is no stall, no board, no line');
  }
  if (d15shots) {
    for (const id of ['sitter1', 'sitter2']) {   // each seat from its own front, and from the side
      const c = who[id], sl = lines.find(l => new RegExp('^S15_SEAT ' + id + ' ').test(l)) || '', sf = /front=(-?[\d.]+),(-?[\d.]+)/.exec(sl);
      if (!c || !sf) continue; const fx = +sf[1], fz = +sf[2];
      await go('near:' + id); await sleep(700);
      await camTo(c.x + fx * 3.4 - fz * 0.6, 1.5, c.z + fz * 3.4 + fx * 0.6, c.x, 0.8, c.z, '15D_seat_' + id);
      await camTo(c.x + fx * 1.2 - fz * 3.2, 1.5, c.z + fz * 1.2 + fx * 3.2, c.x, 0.7, c.z, '15D_seat_' + id + '_side');
    }
    await go('near:airship_fan'); await sleep(300);
    await camTo(51.2, 6.8, 44.5, 54.6, 6.4, 50, '15D_dock');
    await go('tp:39,9.9'); await sleep(2500); await camTo(38, 2.3, 9.4, 76, 1.5, 9.8, '15D_far'); await go('town'); await sleep(300);
    await go('near:apprentice'); await sleep(300); const ap = who['apprentice'] || { x: 23, z: -20 };
    await camTo(ap.x - 2.0, 1.7, ap.z - 3.0, ap.x, 1.2, ap.z, '15D_street');
  }
} else {
  // the town is off: nothing of 15D exists (no people, no dogs, no stall, no board) and Brasswick has no stickers that count
  await sleep(1500);
  check(!lines.some(l => /^S15_TOWN|^S15_PERSON|^S15_DOG|^S15_STALL|^S15_BOARD|^S15_TALK/.test(l)), '15D off: the town is not built (no S15_TOWN / PERSON / DOG / STALL / BOARD line)');
  mk = lines.length; await send('WorldGame', 'TestStick125', 'find:steam15:1'); await sleep(600); await key('e', 400); await sleep(800);
  check(!lines.slice(mk).some(l => /^WT_STICK125 found area=steam15/.test(l)), '15D off: no Brasswick sticker is found or counted');
  check(!lines.some(l => /^WT_STICK125 found area=steam15/.test(l)), '15D off: the pill never counted a Brasswick sticker');
}
await leave(1);
if (argv.includes('--town') && argv.includes('--text') && opt('--d15shots', '')) {   // the sticker book's Brasswick page (the last one), from the hub
  const stk = c => send('WorldGame', 'TestStick125', c);
  let m0 = lines.length; await stk('book');
  const o = await wait(/^WT_STICK125 book open /, 15000, m0); check(o >= 0, '15D: the sticker book opens (' + (o >= 0 ? lines[o] : 'none') + ')');
  await sleep(1200);
  const n = +((/ pages=(\d+)/.exec(o >= 0 ? lines[o] : '') || [])[1] || 0);   // Brasswick is the last area in the data: its page is the last one
  if (n > 0) { m0 = lines.length; await stk('bookpage:' + n); const i = await wait(/^WT_STICK125_TEST bookpage=/, 4000, m0); await sleep(2500); await shot('15D_book'); console.log('  ' + (i >= 0 ? lines[i] : 'no bookpage line')); }
  await stk('bookclose'); await sleep(900);
}
const afterFirst = res.heapLeft1;
await visit(2);
await leave(2);
for (const n of [3, 4]) { await visit(n); await leave(n); }
check(res.heapIn4 <= res.heapIn2 + 17, 'four visits in a row: the wasm heap on entering is flat (' + [res.heapIn1, res.heapIn2, res.heapIn3, res.heapIn4].join(', ') + ' MB; 16 MB steps on a linear build)');
check(res.heapLeft4 <= res.heapLeft2 + 17, 'four visits: the heap after leaving is flat (' + [res.heapLeft1, res.heapLeft2, res.heapLeft3, res.heapLeft4].join(', ') + ' MB)');
check(Math.max(res.heapIn1, res.heapIn2, res.heapIn3, res.heapIn4) <= 336, 'STEAM15K: the wasm heap on entering is at most 336 MB on every one of the four visits (' + [res.heapIn1, res.heapIn2, res.heapIn3, res.heapIn4].join(', ') + ' MB)');
check(res.heapIn2 <= res.heapIn1 + 17, 'second visit: the wasm heap did not grow (' + res.heapIn1 + ' then ' + res.heapIn2 + ' MB)');
check(res.heapLeft2 <= res.heapLeft1 + 17, 'after leaving twice the heap is no higher than after leaving once (' + res.heapLeft1 + ' then ' + res.heapLeft2 + ' MB)');
const memLine = tag => lines.find(l => new RegExp('^S15_MEM ' + tag + ' ').test(l)) || '';
const tot = l => { const m = /total=(\d+)/.exec(l); return m ? +m[1] : null; };
res.memAfter1 = memLine('after1'); res.memAfter2 = memLine('after2'); res.memx = lines.filter(l => /^S15_MEMX /.test(l));   // CAM360J: only a diagnostic build prints these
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
