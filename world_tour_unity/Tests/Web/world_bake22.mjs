// BAKE22: the French bakery in the real browser, with real clicks, taps and keys. Needs a build made with `-bake22 on -bake22http` (--dir) and its Bundles folder with the bake22 entry in places.json.
//   node Tests/Web/world_bake22.mjs --dir <site> [--gpu d3d11] [--shots <dir>] [--out <results.json>] [--lines <file>] [--offcheck]
// Run in parts, each its own browser and save, each well inside 10 minutes (use --gpu d3d11):  --part door|baguette|croissant|tart|leaving|save
//   door       an old save (no bake22 key), E at the bakery door, the room is up and warmed, E out, a tap (touch) on the door enters again
//   baguette, croissant, tart   one free bake with EVERY step played by real clicks and pointer drags; free bake pays nothing; its pieces are in the case (tart: the save is given 4 stars first)
//   leaving    leaving mid-bake asks first (Escape and the button); with touch=on, portrait in the oven step stops the oven and the pointer, and turning back goes on
//   save       an order (steps by the test hook "skip") pays and leaves the case when served, a free bake, the street window, and both still there after a reload
//   eclair, macaron, madeleine, dog   (BAKES31) one free bake of each later bake with every step played by hand (the save is given the stars it opens at); add --finger for one finger
//   dogorder   (BAKES31) an order of dog biscuits comes from the customer with a dog
// --offcheck: a build with the switch off: no B22 lines, no bundle request, no bake22 key.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const dir = path.resolve(opt('--dir', 'D:/repos/scratchbuild/bake22/site'));
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const shots = opt('--shots', ''), part = opt('--part', ''), outFile = opt('--out', ''), linesOut = opt('--lines', ''), offcheck = argv.includes('--offcheck');
const finger = argv.includes('--finger');   // an 11-inch iPad's size, and every press is a touch (CDP)
const PARTS = ['door', 'baguette', 'croissant', 'tart', 'leaving', 'save', 'eclair', 'macaron', 'madeleine', 'dog', 'dogorder'];
// BAKES31: part -> recipe id, stars it opens at, its button on the free bake card (the recipes open at those stars, by the stars they need: POL33), steps, pieces
const LATER = { eclair: ['eclair', 10, 3, 5, 4], madeleine: ['madeleine', 16, 4, 5, 8], macaron: ['macaron', 22, 5, 5, 4], dog: ['dog_biscuit', 28, 6, 4, 8] };
if (!offcheck && !PARTS.includes(part)) { console.log('give --part ' + PARTS.join('|') + ' (or --offcheck)'); process.exit(2); }
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
if (part === 'tart') seed.bake22 = { stars: 4 };   // the tart opens at 4 stars
if (LATER[part]) seed.bake22 = { stars: LATER[part][1] };
if (part === 'dogorder') seed.bake22 = { stars: 28, bakes: 6 };   // the seventh order is the seventh recipe
const W = finger ? 1194 : 1280, H = finger ? 834 : 720, S = Math.min(W / 1194, H / 834);
const res = { dir, gpu };

async function open(touch) {
  const ctx = await browser.newContext({ viewport: { width: W, height: H }, hasTouch: touch || finger });
  await ctx.addInitScript(t => { try { if (!sessionStorage.getItem('b22_seeded')) { localStorage.setItem('worldtour.v1', t); sessionStorage.setItem('b22_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
  const page = await ctx.newPage();
  const lines = [], errs = [], reqs = [];
  page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text().slice(0, 240)); });
  page.on('pageerror', e => errs.push('PAGEERR ' + String(e).slice(0, 240)));
  page.on('request', r => reqs.push(r.url()));
  if (finger) {   // the mouse calls below become one finger
    const cdp = await ctx.newCDPSession(page); let at = { x: 0, y: 0 }, down = false;
    const send = type => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x: at.x, y: at.y, id: 1 }] });
    Object.defineProperty(page, 'mouse', { value: { move: async (x, y) => { at = { x, y }; if (down) await send('touchMove'); }, down: async () => { down = true; await send('touchStart'); }, up: async () => { down = false; await send('touchEnd'); } } });
  }
  return { ctx, page, lines, errs, reqs };
}

let g = await open(false);
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < g.lines.length; i++) if (re.test(g.lines[i])) return i; await sleep(60); } return -1; };
const send = (o, f, v) => g.page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
const go = cmd => send('Bake22', 'Go', cmd);
const ask = async (cmd, re) => { const mk = g.lines.length; await go(cmd); const i = await wait(re, 5000, mk); return i >= 0 ? g.lines[i] : ''; };
const fields = l => Object.fromEntries(l.split(' ').slice(1).map(p => { const i = p.indexOf('='); return [p.slice(0, i), p.slice(i + 1)]; }));
const shot = async n => { if (!shots) return; fs.mkdirSync(shots, { recursive: true }); await g.page.screenshot({ path: path.join(shots, n + '.png') }); };
const key = async (k, after = 300) => { await g.page.keyboard.down(k); await sleep(130); await g.page.keyboard.up(k); await sleep(after); };
const clickXY = async (x, y, after = 300) => { await g.page.mouse.move(x, y); await sleep(120); await g.page.mouse.down(); await sleep(90); await g.page.mouse.up(); await sleep(after); };
const unit = (ux, uy) => clickXY(W / 2 + ux * S, H - uy * S);   // bench canvas units, from the middle of the bottom edge
// the buttons of the last card, in the order they were given (labels are in [brackets] until approved, so the order is what the test uses)
const buttons = () => { for (let i = g.lines.length - 1; i >= 0; i--) if (/^WT_WORLD_BUTTONS /.test(g.lines[i])) return g.lines[i].slice(17).split('|').filter(Boolean).map(s => { const f = s.split(':'); const y = +f.pop(), x = +f.pop(); return { label: f.join(':'), x, y }; }); return []; };
const press = async i => { await sleep(500); const b = buttons(); const t = b[i < 0 ? b.length + i : i]; if (!check(!!t, 'card button ' + i + ' of ' + b.length)) return; await clickXY(t.x, t.y, 500); };
const saveText = () => g.page.evaluate(() => localStorage.getItem('worldtour.v1'));
const coins = async () => JSON.parse(await saveText()).fans.coins;
const state = async () => fields(await ask('state', /^B22_STATE /));

// ---- the bench by real pointer: bench points are metres (x right, z away, h above the marble), turned into page pixels by the game's own camera (hook "proj")
const spot = async (cmd) => { const l = await ask(cmd, /^B22_PROJ /); const d = l.split(' ').slice(1).map(Number); return { x: d[0] * W / d[2], y: d[1] * H / d[3] }; };
const bench = (x, z, h) => spot('proj:' + [x, z, h].map(v => v.toFixed(3)).join(','));
const probe = async () => fields(await ask('probe', /^B22_PROBE /));
/** One press that goes through the bench points; stops early (and lets go) when done() says so. */
async function drag(points, h, done = () => false) {
  const px = []; for (const [x, z] of points) px.push(await bench(x, z, h));
  await g.page.mouse.move(px[0].x, px[0].y); await sleep(150); await g.page.mouse.down(); await sleep(220);
  for (let i = 1; i < px.length && !done(); i++)
    for (let k = 1; k <= 6; k++) { await g.page.mouse.move(px[i - 1].x + (px[i].x - px[i - 1].x) * k / 6, px[i - 1].y + (px[i].y - px[i - 1].y) * k / 6); await sleep(70); }
  await sleep(120); await g.page.mouse.up(); await sleep(350);
}
const tapBench = async (x, z, h) => { const p = await bench(x, z, h); await clickXY(p.x, p.y, 500); };
/** Where the Shape step lays its pieces (ShapeModel). */
function pieces(n) {
  const perRow = n <= 4 ? n : Math.floor((n + 1) / 2), rows = n <= 4 ? 1 : 2, pitch = Math.min(0.4, 1.5 / perRow), hd = rows === 1 ? 0.26 : 0.17, out = [];
  for (let i = 0; i < n; i++) { const row = Math.floor(i / perRow), inRow = row === rows - 1 ? n - perRow * row : perRow; out.push({ x: (i % perRow - (inRow - 1) * 0.5) * pitch, z: rows === 1 ? 0 : (row === 0 ? 0.2 : -0.2), hd }); }
  return out;
}

async function playStep(recipe, i, from) {
  const si = await wait(new RegExp('^B22_STEP i=' + i + ' '), 15000, from);
  if (!check(si >= 0, recipe + ': step ' + i + ' starts')) return false;
  const s = fields(g.lines[si]);
  const doneRe = new RegExp('^B22_STEP_DONE i=' + i + ' ');
  const over = () => g.lines.slice(si).some(l => doneRe.test(l));
  await sleep(2200); await shot('22_' + recipe + '_' + i + '_' + s.kind);
  check((await probe()).kind === s.kind && s.bench === '1', recipe + ': the hand step ' + s.kind + ' is on the bench');
  const n = +s.count;
  const later = (await probe()).step;
  if (later && !/^-?\d+$/.test(later)) await playLater(recipe, later, n, over);   // a usual step shows only the step number here
  else if (s.kind === 'Measure') {
    const [tn, td] = s.target.split('/').map(Number), [un, ud] = s.tool.split('/').map(Number);
    if (un === 10) {   // pouring: held until the line, where it waits a moment
      await g.page.mouse.move(W / 2, H - 76 * S); await sleep(150); await g.page.mouse.down();
      for (let k = 0; k < 150; k++) { const p = await probe(); if (+p.amount >= +p.target) break; await sleep(60); }
      await g.page.mouse.up(); await sleep(500);
    } else for (let k = 0; k < Math.round(tn * ud / (td * un)); k++) { await unit(0, 76); await sleep(500); }
    const p = await probe(); check(p.amount === p.target, recipe + ': measured to the line (' + p.amount + ' of ' + p.target + ')');
    await unit(270, 70);
  } else if (s.kind === 'Knead') {
    const pts = [[0, -0.12]]; for (let k = 0; k < 20; k++) pts.push([0, 0.25], [0, -0.12]);
    await drag(pts, 0.1, over);
  } else if (s.kind === 'Fold') {
    for (let f = 0; f < n; f++) { await drag([[-0.45, 0], [0.3, 0]], 0.06); await sleep(500); await drag([[0.45, 0], [-0.3, 0]], 0.06); await sleep(900); }
  } else if (s.kind === 'Cut') {
    for (let k = 1; k < n; k++) { const x = k / n * 1.3 - 0.65; await drag([[x, 0.27], [x, -0.27]], 0.035); }
    check((await probe()).cuts === String(n - 1), recipe + ': ' + (n - 1) + ' cuts by drags');
    await unit(270, 70);
  } else if (s.kind === 'Shape') {
    if (recipe === 'strawberry_tart') await drag([[-0.2, 0], [0.2, 0], [-0.2, 0], [0.2, 0], [-0.2, 0], [0.2, 0]], 0.05, over);
    else {
      const at = pieces(n);
      for (const a of at) await drag([[a.x, a.z - a.hd * 0.8], [a.x, a.z + a.hd * 0.8], [a.x, a.z - a.hd * 0.8], [a.x, a.z + a.hd * 0.8]], 0.05);
      if (recipe === 'baguette') for (const a of at) for (let k = -1; k <= 1; k++) { const z = a.z + k * a.hd * 0.55; await drag([[a.x - 0.1, z - 0.05], [a.x + 0.1, z + 0.05]], 0.05); }
    }
  } else if (s.kind === 'Bake') {
    let level = 0; for (let k = 0; k < 400 && level < 100; k++) { level = +(await probe()).level; await sleep(250); }
    check(level >= 100, recipe + ': golden in the oven (' + level + ')'); await shot('22_' + recipe + '_golden');
    const door = await spot('oven'); await clickXY(door.x, door.y, 800);
  } else if (s.kind === 'Decorate') {
    const top = +(await probe()).top;
    if (s.ing === 'strawberry') for (let k = 0; k < 6; k++) await tapBench(0.15 * Math.cos(k * Math.PI / 3), 0.15 * Math.sin(k * Math.PI / 3), top);
    else await tapBench(0, 0, top);
    const mine = +(await probe()).mine; check(mine >= (s.ing === 'strawberry' ? 6 : 1), recipe + ': ' + mine + ' ' + s.ing + ' put on by taps'); await shot('22_' + recipe + '_deco_' + s.ing);
    await unit(220, 200);
  }
  const di = await wait(doneRe, 12000, si);
  return check(di >= 0 && /q=[23]/.test(g.lines[di]), recipe + ': step ' + i + ' ' + s.kind + ' finished by hand (' + (g.lines[di] || 'timeout') + ')');
}

/** BAKES31: the new hand steps, by real presses and drags (places as in LaterModels.cs). */
async function playLater(recipe, step, count, over) {
  const lane = (i, n) => (i - (n - 1) / 2) * Math.min(0.3, 1.36 / n);
  if (step === 'stir') {
    const pts = []; for (let k = 0; k <= 64; k++) pts.push([0.2 * Math.cos(k * Math.PI / 6), 0.2 * Math.sin(k * Math.PI / 6)]);
    await drag(pts, 0.12, over);
  } else if (step === 'pipe') {
    for (let i = 0; i < count; i++) await drag([[lane(i, count), -0.18], [lane(i, count), 0.18]], 0.03);
    check((await probe()).piped === String(count), recipe + ': ' + count + ' piped by drags'); await shot('22_' + recipe + '_piped');
    await unit(220, 70);
  } else if (step === 'spots') {
    for (let i = 0; i < 8; i++) {
      const c = i % 4, x = recipe === 'macaron' ? (c - 1.5) * 0.25 + (c < 2 ? -0.09 : 0.09) : (c - 1.5) * 0.3;
      await tapBench(x, i < 4 ? 0.17 : -0.13, 0.04);
      if (i === 3) await shot('22_' + recipe + '_filling_half');
    }
  } else if (step === 'sandwich') {
    for (let i = 0; i < 4; i++) { const x = (i - 1.5) * 0.36; await tapBench(x, -0.02, 0.06); if (i === 1) await shot('22_' + recipe + '_filled'); await tapBench(x, -0.02, 0.06); }
  } else if (step === 'spread') {
    for (let i = 0; i < 4; i++) { await drag([[lane(i, 4), -0.18], [lane(i, 4), 0.18]], 0.07); if (i === 1) await shot('22_' + recipe + '_spread_half'); }
  } else if (step === 'sugar') {
    const top = +(await probe()).top;
    await drag([[-0.18, 0], [0.18, 0]], top);
    check(+(await probe()).mine >= 1, recipe + ': sugar shaken on'); await shot('22_' + recipe + '_sugar');
    await unit(220, 70);
  } else check(false, recipe + ': unknown step ' + step);
}

async function freeBake(index, recipe, steps, pieces) {
  await tp(sp.bench); await key('e', 700); await press(1); await shot('22_free_' + recipe);
  const from = g.lines.length; await press(index);
  if (!check((await wait(new RegExp('^B22_BAKE_START recipe=' + recipe + ' '), 6000, from)) >= 0, 'free bake: ' + recipe + ' starts')) await end();
  const st = await state(); check(st.atBench === '1' && st.frozen === '1' && +st.hidden > 0, 'at the bench: camera held, her figure and dog hidden');
  for (let i = 0; i < steps; i++) if (!(await playStep(recipe, i, from))) await end();
  const di = await wait(/^B22_BAKE_DONE /, 8000, from); check(di >= 0 && /paid=0/.test(g.lines[di]), recipe + ': the bake ends, free bake pays nothing (' + (g.lines[di] || 'timeout') + ')');
  check(di >= 0 && g.lines[di].includes(' pieces=' + pieces + ' case=' + pieces + ' '), recipe + ': ' + pieces + ' made and ' + pieces + ' in the case');
  await sleep(1800); await shot('22_case_' + recipe);
  await press(-1); const s2 = await state(); check(s2.atBench === '0' && s2.frozen === '0' && s2.free === '1' && s2.hidden === '0', 'closed: camera, figure, dog and walking are back');
}

async function boot(extra = '') {
  await g.page.goto(server.url + '?wt_test=1' + extra, { waitUntil: 'load' });
  check((await wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready');
  await g.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(1200);
  const mk = g.lines.length; await send('WorldGame', 'TestHub', 'go');
  check((await wait(/^WT_WORLD_ARRIVED place=hub /, 180000, mk)) >= 0, 'she arrives in the hub'); await sleep(3500);
}
const end = async () => {
  const bad = g.errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e));
  check(bad.length === 0, 'no console errors (' + bad.length + ')' + (bad.length ? ' ' + bad.slice(0, 4).join(' | ') : ''));
  res.fails = fails;
  if (linesOut) fs.writeFileSync(linesOut, g.lines.map((l, i) => i + ' ' + l.slice(0, 220)).join('\n'));
  if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1));
  await browser.close(); await server.close(); console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED'); process.exit(fails.length ? 1 : 0);
};

await boot(part === 'leaving' || finger ? '&touch=on' : '');
if (offcheck) {
  check(!g.lines.some(l => /^B22_/.test(l)), 'switch off: no B22 line');
  check(!g.reqs.some(u => /bake22/i.test(u)), 'switch off: no bundle request');
  check(!/bake22/.test(await saveText()), 'switch off: no bake22 key in the save');
  await end();
}
check(g.lines.some(l => /^B22_HOST ready/.test(l)), 'the host is there'); check(!g.lines.some(l => /^B22_DATA_PROBLEM/.test(l)), 'bakery.json reads with no problem');
check((await wait(/^B22_DOOR /, 20000)) >= 0, 'the door is found on the hub');
const where = fields(await ask('where', /^B22_WHERE /)); const [sx, sz] = (where.stand || '-3:20.55').split(':').map(Number);
const sp = {};
const tp = async s => { await go('tp:' + s.x + ',' + s.z); await sleep(900); };
/** Into the room: by E at the door (the door part), else by the test hook. */
async function enter(byKey) {
  const mk = g.lines.length;
  if (byKey) { await go('tp:' + sx + ',' + sz); await sleep(1500); await shot('22_door'); await key('e', 400); } else await go('enter');
  const ri = await wait(/^B22_READY|^B22_FAIL/, 240000, mk);
  if (!check(ri >= 0 && /^B22_READY/.test(g.lines[ri]), 'the bakery is up (' + (g.lines[ri] || 'timeout') + ')')) await end();
  check((await wait(/^B22_ROOM ready/, 20000, mk)) >= 0, 'the room has its bench, meshes and steps (' + (g.lines.find(l => /^B22_ROOM /.test(l)) || '') + ')');
  check((await wait(/^WT_POL34_BAKER worn/, 8000, mk)) >= 0, "the baker's hat and apron are put on her in the room");
  const w = g.lines.slice(mk).find(l => /^B22_WARM /.test(l)); check(/materials=\d+ ms=\d+/.test(w || ''), 'the bench materials were drawn behind the cover (' + w + ')');
  await sleep(2000); await shot('22_room');
  for (const [k, v] of Object.entries(fields(await ask('spots', /^B22_SPOTS /)))) { const [x, z] = v.split(':').map(Number); sp[k] = { x, z }; }
  return mk;
}
async function leaveByDoor() {
  await tp(sp.door); const mk = g.lines.length; await key('e', 500);
  check((await wait(/^B22_LEFT/, 120000, mk)) >= 0, 'E at the door: back on the hub');
  return mk;
}
/** Every step by the test hook, until the bake is done. */
async function skipBake(from) {
  for (let i = 0; i < 8 && !g.lines.slice(from).some(l => /^B22_BAKE_DONE/.test(l)); i++) { await sleep(900); await go('skip'); await sleep(900); }
  const di = await wait(/^B22_BAKE_DONE /, 8000, from); check(di >= 0, 'the bake ends'); return di >= 0 ? g.lines[di] : '';
}
/** Free bake of the first recipe (baguette): from the bench card to the first step. */
async function startBaguette() {
  await tp(sp.bench); await key('e', 700); await press(1); const mk = g.lines.length; await press(0);
  check((await wait(/^B22_STEP i=0 /, 6000, mk)) >= 0, 'a baguette is started'); await sleep(800); return mk;
}

if (part === 'door') {
  check(!/bake22/.test(await saveText()), 'the old save has no bake22 key');
  const mk = await enter(true);
  check(!g.lines.slice(mk).some(l => /^WT_DOGS125 .*pet/i.test(l)), 'that E did not also pet the dog');
  await tp(sp.bench); await key('e', 700); check((await state()).dialog === '1', 'E at the bench opens the card'); await shot('22_start'); await press(-1);
  await leaveByDoor();
  check(!/bake22/.test(await saveText()), 'looking round adds no bake22 key');
  await g.ctx.close();
  g = await open(true); await boot();
  await go('tp:' + sx + ',' + sz); await sleep(2500);
  const d = (await ask('doorat', /^B22_DOOR_SCREEN /)).split(' ').slice(1).map(Number);
  const tk = g.lines.length; await g.page.touchscreen.tap(d[0] * W / d[2], d[1] * H / d[3]);
  const ri = await wait(/^B22_READY|^B22_FAIL/, 240000, tk); check(ri >= 0 && /^B22_READY/.test(g.lines[ri]), 'a finger tap on the door enters (' + (g.lines[ri] || 'timeout') + ')');
}

if (part === 'baguette' || part === 'croissant' || part === 'tart') {
  await enter(false);
  const c0 = await coins();
  if (part === 'baguette') await freeBake(0, 'baguette', 4, 2);
  else if (part === 'croissant') await freeBake(1, 'croissant', 5, 4);
  else await freeBake(2, 'strawberry_tart', 5, 1);
  check((await coins()) === c0, 'the purse did not change');
  const saved = JSON.parse(await saveText()).bake22; check(saved && saved.bakes === 1 && saved.window.length === 1, 'the save holds the bake: ' + JSON.stringify(saved));
}

if (LATER[part]) {
  const [recipe, , index, steps, pieces] = LATER[part];
  await enter(false);
  const c0 = await coins();
  await freeBake(index, recipe, steps, pieces);
  check((await coins()) === c0, 'the purse did not change');
  const saved = JSON.parse(await saveText()).bake22; check(saved && saved.bakes === 1 && saved.window.length === 1 && saved.window[0].r === recipe, 'the save holds the bake: ' + JSON.stringify(saved));
  const out = await leaveByDoor(); check((await wait(/^B22_WINDOW pastries=1/, 30000, out)) >= 0, 'it stands in the street window');
  await go('tp:' + sx + ',' + (sz - 1)); await sleep(2500); await shot('22_window_' + recipe);
}

if (part === 'dogorder') {
  await enter(false);
  await tp(sp.bench); await key('e', 700); const mk = g.lines.length; await press(0);
  check((await wait(/^B22_ORDER recipe=dog_biscuit size=8 customer=c10/, 5000, mk)) >= 0, 'dog biscuits are ordered by the customer with a dog'); await sleep(5000); await shot('22_order_dog'); await press(0);
  const line = await skipBake(mk); check(/ pieces=8 /.test(line), 'eight biscuits'); await sleep(1200);
  await press(0); await sleep(700); await shot('22_handover_dog'); await sleep(1500); await press(0);
}

if (part === 'leaving') {
  await enter(false);
  await startBaguette();
  let mk = g.lines.length; await key('Escape', 700); check((await wait(/^B22_LEAVE_ASK/, 4000, mk)) >= 0, 'Escape mid-bake asks first'); await shot('22_leaveask');
  await press(-1); let st = await state(); check(st.atBench === '1' && st.dialog === '0' && st.free === '0' && st.s === 'Bench', 'stay: the card closes and the bake goes on');
  mk = g.lines.length; await clickXY(100 * S, 150 * S, 700); check((await wait(/^B22_LEAVE_ASK/, 4000, mk)) >= 0, 'the leave button asks too');
  await press(0); st = await state(); check(st.atBench === '0' && st.frozen === '0' && st.free === '1' && st.hidden === '0', 'leave: everything is back');

  // portrait in the oven: nothing moves and nothing is heard; turned back, it goes on
  const from = await startBaguette();
  for (let i = 0; i < 3; i++) { await go('skip'); await sleep(1500); }
  check((await wait(/^B22_STEP i=3 kind=Bake /, 8000, from)) >= 0, 'in the oven step'); await sleep(1500);
  await g.page.setViewportSize({ width: 834, height: 1194 }); await sleep(2000);
  check((await state()).turned === '1', 'the turn card is up'); await shot('22_portrait');
  const a = +(await probe()).level; await clickXY(417, 600, 600); await clickXY(417, 900, 600); await sleep(3000);
  const b = +(await probe()).level;
  check(a > 0 && a < 100 && b === a, 'the oven waited (' + a + ' then ' + b + ')');
  check(!g.lines.slice(from).some(l => /^B22_STEP_DONE i=3 /.test(l)), 'no press got through');
  await g.page.setViewportSize({ width: W, height: H }); await sleep(2500);
  check((await state()).turned === '0', 'turned back'); const c = +(await probe()).level; check(c > b, 'the oven goes on (' + c + ')'); await shot('22_turnedback');
  let level = c; for (let k = 0; k < 200 && level < 100; k++) { level = +(await probe()).level; await sleep(250); }
  const door = await spot('oven'); await clickXY(door.x, door.y, 800);
  check((await wait(/^B22_BAKE_DONE /, 12000, from)) >= 0, 'the door opens and the bake ends'); await sleep(1500); await shot('22_turned_case');
}

if (part === 'save') {
  await enter(false);
  const c1 = await coins(); await tp(sp.bench); await key('e', 700); let mk = g.lines.length; await press(0);
  check((await wait(/^B22_ORDER recipe=baguette size=2 /, 5000, mk)) >= 0, 'an order comes: 2 baguettes'); await sleep(5000); await shot('22_order'); await press(0);
  check((await wait(/^B22_BAKE_START .*order=1/, 6000, mk)) >= 0, 'the order bake starts');
  const line = await skipBake(mk); const paid = +(/paid=(\d+)/.exec(line) || [0, -1])[1];
  check(/ pieces=2 case=2 /.test(line), 'two made, two in the case'); check(paid === 20, 'the order pays 20 for three stars (' + paid + ')'); await sleep(1200);
  mk = g.lines.length; await press(0); check((await wait(/^B22_SERVE /, 5000, mk)) >= 0, 'served'); await sleep(600); await shot('22_handover');
  check((await wait(/^WT_WORLD_BUTTONS /, 6000, mk)) >= 0, 'the thank-you card comes after the hand-over'); await sleep(900); await shot('22_serve');
  check((await state()).case === '0', 'the order left the case'); await press(0);
  check((await coins()) === c1 + paid, 'the purse went up by exactly what was paid');
  const fb = await startBaguette(); await skipBake(fb); await sleep(1500); await press(-1);
  check((await state()).case === '2', 'the free bake stands in the case');
  const out = await leaveByDoor();
  check((await wait(/^B22_WINDOW pastries=2/, 30000, out)) >= 0, 'her two bakes are in the street window');
  await go('tp:' + sx + ',' + (sz - 1)); await sleep(2500); await shot('22_window');
  const before = await saveText(); const saved = JSON.parse(before).bake22;
  check(saved && saved.bakes === 2 && saved.window.length === 2 && saved.window[0].look.startsWith('1|100|'), 'the save holds both, baked golden: ' + JSON.stringify(saved));
  await g.ctx.close();
  g = await open(false); await g.ctx.addInitScript(t => { try { localStorage.setItem('worldtour.v1', t); } catch (e) {} }, before);
  await boot();
  check((await wait(/^B22_WINDOW pastries=2/, 30000)) >= 0, 'after a reload the window still has them');
}
await end();
