// Phase 11A: the neighborhood hub in the real browser.
//   node Tests/Web/world_hub.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--hubshots <dir>]
// Needs a build of world/ made after the hub went in (--dir points at another build folder, default <repo>/world).
// Steps: the tour map's "neighborhood" button (a mouse click) takes her from the coffee street to the hub; she walks to the bus stop and takes the bus to the record store
// (the card by mouse: "other stop", then "go"); at the record store's exit the map's "neighborhood" brings her back; she talks to a townsperson (click, then Enter);
// she walks to her home's door on the hub and goes in (Enter on the door card), leaves (back at the hub door), the same for the boutique; a reload opens on the hub again.
// Also: the hub has 10 to 15 townspeople, fps and the worst frame after arriving, no console errors.
// Test hooks (page URL with wt_test): SendMessage('WorldGame','TestHub','walk:x:z'|'where'), TestHome('out'), TestBoutique('out'). The game logs WT_WORLD_ARRIVED place=... pos=x:z,
// WT_WORLD_MAP, WT_WORLD_BUTTONS label:x:y|..., WT_HUB_FOLK, WT_HUB_TARGETS (townspeople on screen, doors as x:z:standx:standz), WT_HUB_TALK, WT_WORLD_ROUTE (the way to the exit).
// --hubshots <dir> also writes 11A_hub_wide.png, 11A_hub_park.png, 11A_hub_busstop.png and sign close-ups there.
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'hub-shots')));
const hubshots = opt('--hubshots', '');
fs.mkdirSync(shots, { recursive: true });
if (hubshots) fs.mkdirSync(hubshots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1366, H = 768;

// a save with the coffee shop and the record store open: the real old-save fixture, trimmed (no world key, so she starts on the coffee street)
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.venues = { unlocked: ['coffee', 'records'], seen: ['coffee', 'records'] };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('hub_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('hub_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const click = async p => { await page.mouse.move(p.x, p.y); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
const button = label => { const l = last(/^WT_WORLD_BUTTONS/); if (!l) return null; const m = new RegExp(`(?:^WT_WORLD_BUTTONS |\\|)${label.replace(/ /g, '_').replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}:(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
const pos = line => { const m = / pos=(-?[\d.]+):(-?[\d.]+)/.exec(line || ''); return m ? { x: +m[1], z: +m[2] } : null; };
const door = name => { const l = last(/^WT_HUB_TARGETS/); const m = l && new RegExp(` ${name}=(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+)`).exec(l); return m ? { x: +m[1], z: +m[2], sx: +m[3], sz: +m[4] } : null; };
const near = (a, b, r) => a && b && Math.hypot(a.x - b.x, a.z - b.z) <= r;
const shot = async (name, toHub) => { await page.screenshot({ path: path.join(shots, name) }); if (toHub && hubshots) await page.screenshot({ path: path.join(hubshots, name) }); };

/** Walks her to a ground point with the path finder (as a click on the ground does) and waits until she stands still there or a card opens. */
async function walk(x, z, ms = 30000) {
  await send('WorldGame', 'TestHub', `walk:${x}:${z}`);
  const end = Date.now() + ms; let prev = null;
  while (Date.now() < end) {
    await sleep(500);
    const mark = lines.length;
    await send('WorldGame', 'TestHub', 'where');
    const i = await wait(/^WT_HUB_WHERE/, 3000, mark);
    if (i < 0) continue;
    const p = pos(lines[i]);
    if (!/mode=Free/.test(lines[i])) return p;   // a card opened (a door, the bus stop)
    if (prev && p && Math.hypot(p.x - prev.x, p.z - prev.z) < 0.02) return p;
    prev = p;
  }
  return prev;
}

/** Frames per second from the game's once-a-second WT_WORLD_POS lines, and the worst frame from requestAnimationFrame, over a few seconds. */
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

async function arrive(re, label) {
  const i = await wait(re, 60000, mark0);
  check(i >= 0, label);
  await sleep(900);
  return i >= 0 ? lines[i] : null;
}
let mark0 = 0;

// ---------------------------------------------------------------- open on the coffee street, a save with the record store unlocked
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);

// ---------------------------------------------------------------- the tour map's "neighborhood"
console.log('from the map to the hub');
const route = last(/^WT_WORLD_ROUTE/);
const exitM = route && / exit=\w+;([^ ]+)/.exec(route);
const exitPts = exitM ? exitM[1].split(',').map(s => s.split(':').map(Number)) : null;
check(!!exitPts, 'the coffee street has a way to its exit');
mark0 = lines.length;
if (exitPts) { const e = exitPts[exitPts.length - 1]; await walk(e[0], e[1]); }
check((await wait(/^WT_WORLD_MAP place=coffee/, 15000, mark0)) >= 0, 'the exit opens the tour map');
await sleep(700);
let b = button('neighborhood');
check(!!b, 'the tour map has a "neighborhood" button');
await shot('map_card.png');
mark0 = lines.length;
if (b) await click(b);
let arrived = await arrive(/^WT_WORLD_ARRIVED place=hub /, 'a click on "neighborhood" takes her to the hub');
check((await wait(/^WT_WORLD_TRAVEL next=hub/, 1000, mark0 - 5)) >= 0, 'by the same bus ride as a travel');
const folk = last(/^WT_HUB_FOLK/);
const nFolk = folk ? +/count=(\d+)/.exec(folk)[1] : 0;
check(nFolk >= 10 && nFolk <= 15, `10 to 15 townspeople walk on the hub (${nFolk})`);
let f = await frames(6);
check(f.worst < 100 || !gpu, `after arriving: ${f.fps ? f.fps.toFixed(0) : '?'} fps, worst frame ${f.worst.toFixed(0)} ms (budget 100 ms with the GPU)`);
if (gpu) check(f.fps === null || f.fps >= 50, `hub fps ${f.fps ? f.fps.toFixed(1) : '?'} (60 fps target, 50 floor here)`);
await shot('11A_hub_wide.png', true);

// ---------------------------------------------------------------- a townsperson, by mouse then keyboard
console.log('a townsperson');
let talked = false;
for (let tries = 0; tries < 12 && !talked; tries++) {
  // they walk, so aim at where they are now: the next list the game logs (every 0.4 s), not the last one, which is up to that much old (BUILD34: 40 px at 12 m, the whole click radius)
  const at = await wait(/^WT_HUB_TARGETS/, 3000, lines.length);
  const l = at >= 0 ? lines[at] : last(/^WT_HUB_TARGETS/);
  const cands = l ? [...l.matchAll(/ folk(\d+)=(-?\d+):(-?\d+):(-?[\d.]+):(-?[\d.]+):on/g)].map(m => ({ x: +m[2], y: +m[3] })).filter(p => p.x > 80 && p.x < W - 80 && p.y > 120 && p.y < H - 120) : [];
  if (cands.length) {
    mark0 = lines.length;
    await click(cands[0]);
    talked = (await wait(/^WT_HUB_TALK who=/, 20000, mark0)) >= 0;
  }
  if (!talked) await sleep(1000);
}
check(talked, 'a click on a townsperson: she walks up and they say their line');
await sleep(600);
await shot('townsperson_talk.png');
mark0 = lines.length;
await page.keyboard.press('Enter');
await sleep(800);
await send('WorldGame', 'TestHub', 'where');
check((await wait(/^WT_HUB_WHERE .*mode=Free/, 3000, mark0)) >= 0, 'Enter says bye and she can walk again');

// Riff sits when she stands still (a shot to look at)
await sleep(3500);
await shot('riff_sits.png');

// ---------------------------------------------------------------- signs (close-ups to read)
for (const [name, x] of [['signs_west', -12], ['signs_east', 8]]) {
  await walk(x, 15.5);
  await sleep(1500);
  await shot(`11A_hub_${name}.png`, true);
}

// ---------------------------------------------------------------- the park
await walk(-17, -25.5, 40000);
await sleep(2500);
await shot('11A_hub_park.png', true);

// ---------------------------------------------------------------- the bus stop to the record store
console.log('the bus stop');
await walk(21, 0.5, 40000);
await sleep(1500);
await shot('11A_hub_busstop.png', true);
mark0 = lines.length;
const bus = door('ExitSpot');
await walk(bus ? bus.x : 23, bus ? bus.z : 3.4);
const mapLine = await wait(/^WT_WORLD_MAP place=hub stops=/, 15000, mark0);
check(mapLine >= 0, 'the bus stop opens the bus card');
check(mapLine >= 0 && /stops=coffee,records/.test(lines[mapLine]), 'it offers the stops she has opened: ' + (mapLine >= 0 ? lines[mapLine] : ''));
await sleep(700);
b = button('other stop');
if (b) { await click(b); await sleep(600); }
b = button('go: record store');
check(!!b, '"other stop" steps to the record store');
mark0 = lines.length;
if (b) await click(b);
if (!(await arrive(/^WT_WORLD_ARRIVED place=records /, 'the bus takes her to the record store'))) { await page.keyboard.press('Escape'); await sleep(600); }

// ---------------------------------------------------------------- back from the record store
const r2 = last(/^WT_WORLD_ROUTE/);
const ex2 = r2 && / exit=\w+;([^ ]+)/.exec(r2);
mark0 = lines.length;
if (ex2) { const pts = ex2[1].split(','); const e = pts[pts.length - 1].split(':').map(Number); await walk(e[0], e[1], 40000); }
check((await wait(/^WT_WORLD_MAP place=records/, 15000, mark0)) >= 0, 'the record store exit opens the tour map');
await sleep(700);
b = button('neighborhood');
mark0 = lines.length;
if (b) await click(b);
await arrive(/^WT_WORLD_ARRIVED place=hub /, 'the map\'s "neighborhood" brings her back to the hub');

// ---------------------------------------------------------------- home and boutique from the hub
for (const [id, interior, out] of [['home', 'home', () => send('WorldGame', 'TestHome', 'out')], ['boutique', 'boutique', () => send('WorldGame', 'TestBoutique', 'out')]]) {
  console.log(id + ' from the hub');
  { const m = lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 3000, m); if (i >= 0 && !/mode=Free/.test(lines[i])) { await page.keyboard.press('Escape'); await sleep(800); } }
  await sleep(600);
  const d = door('ShopDoor_' + id);
  check(!!d, `the hub has the ${id} door`);
  if (!d) continue;
  mark0 = lines.length;
  await walk(d.sx, d.sz);
  await sleep(500);
  await walk(d.x, d.z, 15000);   // onto the threshold: the door card opens
  await sleep(900);
  await shot(`door_${id}.png`);
  mark0 = lines.length;
  await page.keyboard.press('Enter');   // "go in" is the first button
  const inLine = await arrive(new RegExp(`^WT_WORLD_ARRIVED place=\\w+ interior=${interior}`), `Enter on the door card takes her into the ${id}`);
  if (!inLine) { await page.keyboard.press('Escape'); continue; }
  await sleep(800);
  mark0 = lines.length;
  await out();
  const back = await arrive(/^WT_WORLD_ARRIVED place=hub /, `leaving the ${id} puts her back on the hub`);
  check(near(pos(back), { x: d.sx, z: d.sz }, 1.5), `at the ${id} door (${back ? pos(back) && JSON.stringify(pos(back)) : '?'}, stand ${d.sx}:${d.sz})`);
}

// ---------------------------------------------------------------- the save remembers the hub
const save = await page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
check(save && save.world && save.world.place === 'hub', 'the save names the hub as her place: ' + JSON.stringify(save && save.world && { place: save.world.place, position: save.world.position }));
mark0 = 0; lines.length = 0;
await page.reload({ waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready again after a reload');
check((await wait(/^WT_WORLD_RESUME place=hub/, 20000)) >= 0, 'a reload goes back to the hub');
await arrive(/^WT_WORLD_ARRIVED place=hub /, 'and arrives there');

const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));

await browser.close();
world.close();
console.log(fails.length ? `world_hub: ${fails.length} FAILED` : 'world_hub: all passed');
process.exit(fails.length ? 1 : 0);
