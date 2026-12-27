// LOOK1: the mouse (and finger) look, in the real browser.
//   node Tests/Web/world_look.mjs [--mode desktop|touch] [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--places hub,park,home,cafe,shop,dog,brass] [--noshots] [--q "&wt_gfx=lite"]
// Needs a build with LOOK1 (and -rest20 on -dog16 on -steam15 on for the cafe, the dog club and Brasswick).
// Per place (desktop, Chromium, real mouse): nothing dragged = not turned; a right and a left drag change the angle; eight directions across the place's arc (screenshots: LOOK AT THEM for void,
// mirrored signs and see-through walls), she is on screen and the line to the lens is free of the wall map in each; W walks away from the lens; a click still walks; a double right click comes back.
// Hub: a card returns the standard view and closing it brings hers back. Cafe and dog club are entered with E from a turned view (a prompt still works).
// Home: decorating shows the standard view and hers returns. --mode touch (WebKit, iPad): a finger drag turns, a tap walks, joystick plus drag, pinch, two-finger tap.
// Hooks: SendMessage('LookHook','Cmd','state'|'set:yaw:pitch:zoom'|'home'|'pin:x:z'). Lines: WT_LOOK state ..., WT_LOOK_PIN x:y.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { webkit, chromium, devices } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const mode = opt('--mode', 'desktop');
const gpu = opt('--gpu', 'd3d11') === 'd3d11';
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'look-shots')));
const places = opt('--places', 'hub,park,home,cafe,shop,dog,brass').split(',');
const noShots = argv.includes('--noshots');
const extra = opt('--q', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const W = 1366, H = 768;
const server = await startServer(dir);
const browser = mode === 'touch' ? await webkit.launch({ headless: true }) : await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 400 };
// WebKit on Windows has no Web Audio: the suites' no-op stub (as world_touch.mjs)
const initScript = text => {
  try { if (!sessionStorage.getItem('lk_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('lk_seeded', '1'); } } catch (e) {}
  if (typeof window.AudioContext === 'undefined') { const mk = () => new Proxy(function () {}, { get: (t, k) => (k === 'value' ? 1 : (k === Symbol.toPrimitive ? () => 0 : mk())), set: () => true, apply: () => mk(), construct: () => mk() });
    class FakeAC { constructor() { this.sampleRate = 48000; this.state = 'running'; this.currentTime = 0; this.destination = mk(); this.listener = mk(); }
      createBuffer(c, l, sr) { return { length: l, sampleRate: sr, numberOfChannels: c, duration: l / sr, getChannelData: () => new Float32Array(l), copyToChannel() {}, copyFromChannel() {} }; }
      resume() { return Promise.resolve(); } suspend() { return Promise.resolve(); } close() { return Promise.resolve(); } decodeAudioData(data, done) { const b = this.createBuffer(1, 1, 22050); if (done) done(b); return Promise.resolve(b); }   // recordings are decoded at load: hand back silence
      addEventListener() {} removeEventListener() {} createGain() { return mk(); } createBufferSource() { return mk(); } createPanner() { return mk(); } createBiquadFilter() { return mk(); } createScriptProcessor() { return mk(); } createAnalyser() { return mk(); } createMediaStreamSource() { return mk(); } }
    window.AudioContext = FakeAC; window.webkitAudioContext = FakeAC; }
};

async function open(query, device) {
  const ctx = await browser.newContext(device ? { ...devices[device] } : { viewport: { width: W, height: H } });
  await ctx.addInitScript(initScript, JSON.stringify(seed));
  const page = await ctx.newPage();
  const S = { ctx, page, lines: [], errs: [] };
  page.on('console', m => { S.lines.push(m.text().trim()); if (m.type() === 'error') S.errs.push(m.text()); });
  page.on('pageerror', e => S.errs.push(String(e)));
  S.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < S.lines.length; i++) if (re.test(S.lines[i])) return i; await sleep(60); } return -1; };
  S.last = re => { for (let i = S.lines.length - 1; i >= 0; i--) if (re.test(S.lines[i])) return S.lines[i]; return null; };
  S.send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
  await page.goto(server.url + '?wt_test=1&cam37=off' + (query ? '&' + query : '') + extra, { waitUntil: 'load' });
  check((await S.wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready (' + query + ')');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  S.shot = async name => { if (!noShots) await page.screenshot({ path: path.join(shots, name + '.png') }); };
  S.key = async (k, ms = 130, after = 250) => { await page.keyboard.down(k); await sleep(ms); await page.keyboard.up(k); await sleep(after); };
  S.look = async () => {
    const m = S.lines.length; await S.send('LookHook', 'Cmd', 'state');
    const i = await S.wait(/^WT_LOOK state/, 5000, m); if (i < 0) return null;
    const l = S.lines[i];
    const g = k => { const r = new RegExp(' ' + k + '=(\\S+)').exec(l); return r ? r[1] : ''; };
    const v = k => { const a = g(k).split(':').map(Number); return { x: a[0], y: a[1], z: a[2] }; };
    return { line: l, live: g('live') === '1', turned: g('turned') === '1', yaw: +g('yaw'), pitch: +g('pitch'), zoom: +g('zoom'), place: g('place'), arc: +g('arc'), cam: v('cam'), fwd: v('fwd'), her: v('her'), scr: v('scr'), front: g('front') === '1', clear: g('clear') === '1', saved: g('saved') === '1', sw: +g('sw'), sh: +g('sh') };
  };
  S.set = async (yaw, pitch = 0, zoom = 1) => { await S.send('LookHook', 'Cmd', `set:${yaw}:${pitch}:${zoom}`); await sleep(1300); return S.look(); };
  S.drag = async (dx, dy, button = 'right', from = { x: W * 0.5, y: H * 0.38 }) => {
    await page.mouse.move(from.x, from.y); await sleep(120); await page.mouse.down({ button }); await sleep(120);
    for (let i = 1; i <= 12; i++) { await page.mouse.move(from.x + dx * i / 12, from.y + dy * i / 12); await sleep(60); }
    await sleep(120); await page.mouse.up({ button }); await sleep(700);
  };
  S.click = async (x, y, button = 'left') => { await page.mouse.move(x, y); await sleep(120); await page.mouse.down({ button }); await sleep(90); await page.mouse.up({ button }); };
  return S;
}
const onScreen = s => s.front && s.scr.x > 0 && s.scr.x < s.sw && s.scr.y > 0 && s.scr.y < s.sh;
const d2 = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
const angle = a => ((a + 180) % 360 + 360) % 360 - 180;

/** The checks every place gets. She must be standing still and free. */
async function inPlace(S, name) {
  console.log('-- ' + name);
  await sleep(1500);
  let s = await S.look();
  if (!check(!!s, name + ': the look reports')) return;
  check(s.live && !s.turned && s.yaw === 0 && s.zoom === 1, `${name}: nothing dragged, nothing turned (place ${s.place}, arc ${s.arc})`);
  await S.shot(name + '_0_standard');
  const still = s.her;
  await S.drag(300, 0, 'right');
  let a = await S.look();
  const least = Math.min(40, s.arc - 8);
  check(a.turned && Math.abs(a.yaw) >= least && Math.abs(a.yaw) <= s.arc + 0.1, `${name}: a right drag turns the view (${a.yaw.toFixed(0)} of ${s.arc})`);
  check(d2(a.her, still) < 0.1, `${name}: the drag did not walk her (${d2(a.her, still).toFixed(2)} m)`);
  await S.send('LookHook', 'Cmd', 'home'); await sleep(1500);
  await S.drag(-300, 60, 'left');
  a = await S.look();
  check(a.yaw <= -least && a.pitch !== 0, `${name}: a left drag turns and tilts (${a.yaw.toFixed(0)}, ${a.pitch.toFixed(0)})`);
  check(d2(a.her, still) < 0.1, `${name}: a left drag is not a click (${d2(a.her, still).toFixed(2)} m)`);
  // eight directions over the arc
  const full = s.arc >= 179.5;
  for (let i = 0; i < 8; i++) {
    const yaw = full ? angle(i * 45) : Math.round(-s.arc + i * (2 * s.arc / 7));
    const t = await S.set(yaw);
    check(t && onScreen(t) && t.clear, `${name}: at ${yaw} she is on screen and the lens line is clear` + (t && (!onScreen(t) || !t.clear) ? ' :: ' + t.line : ''));
    await S.shot(`${name}_${i + 1}_yaw${yaw}`);
  }
  for (const [pitch, zoom, tag] of [[-99, 0, 'lowest'], [99, 99, 'wide']]) {
    const t = await S.set(Math.min(90, s.arc), pitch, zoom);
    check(t && onScreen(t) && t.clear, `${name}: ${tag}: on screen and clear`);
    await S.shot(`${name}_9_${tag}`);
  }
  // W walks away from the lens
  s = await S.set(Math.min(110, s.arc));
  await S.key('KeyW', 500, 900);
  let b = await S.look();
  const along = e => { const fl = Math.hypot(s.fwd.x, s.fwd.z) || 1; return ((e.her.x - s.her.x) * s.fwd.x + (e.her.z - s.her.z) * s.fwd.z) / fl; };
  if (d2(b.her, s.her) < 0.25) { await S.key('KeyS', 500, 900); b = await S.look(); check(d2(b.her, s.her) > 0.25 && along(b) < -0.7 * d2(b.her, s.her), `${name}: (W was blocked) S walks toward the lens (${along(b).toFixed(2)} of ${d2(b.her, s.her).toFixed(2)} m)`); }
  else check(along(b) > 0.7 * d2(b.her, s.her), `${name}: W walks away from the lens (${along(b).toFixed(2)} of ${d2(b.her, s.her).toFixed(2)} m, view ${s.yaw.toFixed(0)})`);
  // a click still walks, from the turned view
  let walked = 0;
  for (const [dx, dy] of [[220, 40], [-220, 40], [0, 150], [0, -90]]) {
    const c = await S.look(); const k = W / c.sw;
    await S.click(Math.max(150, Math.min(W - 150, c.scr.x * k + dx)), Math.max(120, Math.min(H - 80, (c.sh - c.scr.y) * k + dy))); await sleep(1800);
    const e = await S.look(); walked = d2(e.her, c.her);
    if (walked > 0.4) break;
    await S.page.keyboard.press('Escape'); await sleep(500);
  }
  check(walked > 0.4, `${name}: a click walks from the turned view (${walked.toFixed(2)} m)`);
  // the one gesture back: double right click
  await sleep(600);
  await S.click(W * 0.5, H * 0.38, 'right'); await sleep(40); await S.click(W * 0.5, H * 0.38, 'right'); await sleep(1800);
  const h = await S.look();
  check(!h.turned && h.yaw === 0, `${name}: a double right click puts the view back (${h.yaw.toFixed(1)})`);
}

const hubArrive = async S => { const m = S.lines.length; await S.send('WorldGame', 'TestHub', 'go'); check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 180000, m)) >= 0, 'she is in the hub'); await sleep(3000); };
const hubWalk = async (S, x, z, ms = 45000) => { await S.send('WorldGame', 'TestHub', `walk:${x}:${z}`); const end = Date.now() + ms; let prev = null; while (Date.now() < end) { await sleep(600); const s = await S.look(); if (s && prev && d2(s.her, prev) < 0.02) return s; if (s) prev = s.her; } return null; };
const noErrors = (S, name) => { const bad = S.errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e)); check(bad.length === 0, name + ': no console errors' + (bad.length ? ': ' + bad[0] : '')); };

if (mode === 'desktop') {
  if (places.includes('hub') || places.includes('park')) {
    const S = await open('');
    await hubArrive(S);
    if (places.includes('hub')) {
      await inPlace(S, 'hub');
      // a card: the standard view while it is up, hers when it closes
      console.log('-- hub: a card');
      const tl = S.last(/^WT_HUB_TARGETS/); const m = tl && / ExitSpot=(-?[\d.]+):(-?[\d.]+)/.exec(tl);
      if (check(!!m, 'the bus stop is known')) {
        await hubWalk(S, +m[1] - 5, +m[2]);
        await S.set(100);
        const mark = S.lines.length;
        await S.send('WorldGame', 'TestHub', `walk:${m[1]}:${m[2]}`);
        if (check((await S.wait(/^WT_WORLD_MAP place=hub/, 60000, mark)) >= 0, 'the map card opens')) {
          await sleep(1800);
          const u = await S.look();
          check(Math.abs(u.yaw) < 1 && u.saved, `card up: the standard view, hers remembered (${u.yaw.toFixed(1)})`);
          await S.drag(250, 0, 'right');
          check(Math.abs((await S.look()).yaw) < 1, 'card up: a drag does nothing');
          await S.shot('hub_card');
          await S.page.keyboard.press('Escape'); await sleep(2200);
          const v = await S.look();
          check(Math.abs(angle(v.yaw - 100)) < 3, `card closed: her view is back (${v.yaw.toFixed(1)})`);
        }
      }
    }
    if (places.includes('park')) {
      await S.send('LookHook', 'Cmd', 'home'); await sleep(800);
      await hubWalk(S, -20, -10);
      await inPlace(S, 'park');
    }
    noErrors(S, 'hub'); await S.ctx.close();
  }
  if (places.includes('home')) {
    const S = await open('wt_goto=home');
    check((await S.wait(/^WT_WORLD_ARRIVED place=\S+ interior=home|^WT_HOME_STATE|^WT_WORLD_GOTO place=home/, 90000)) >= 0, 'she is at home'); await sleep(4000);
    await inPlace(S, 'home');
    await S.set(30);
    await S.send('WorldGame', 'TestHome', 'deco'); await sleep(2000);
    const u = await S.look(); check(Math.abs(u.yaw) < 1 && u.saved, `decorating: the whole-room view (${u.yaw.toFixed(1)})`); await S.shot('home_decorate');
    await S.drag(250, 0, 'right'); check(Math.abs((await S.look()).yaw) < 1, 'decorating: a drag does not turn');
    await S.page.keyboard.press('Escape'); await sleep(2200);
    const v = await S.look(); check(Math.abs(v.yaw - 30) < 3, `decorating closed: her view is back (${v.yaw.toFixed(1)})`);
    noErrors(S, 'home'); await S.ctx.close();
  }
  if (places.includes('shop')) {
    for (const id of ['boutique', 'furniture', 'music', 'pets']) {
      const S = await open('wt_goto=' + id + '&wt_coins=400');
      check((await S.wait(new RegExp(`^WT_WORLD_ARRIVED place=\\S+ interior=${id}`), 90000)) >= 0, id + ': inside'); await sleep(2500);
      await inPlace(S, 'shop_' + id);
      noErrors(S, id); await S.ctx.close();
    }
  }
  for (const [key, host, ready, lot] of [['cafe', 'Rest20', /^R20_READY/, /^R20_LOT at=.* stand=(-?[\d.]+):(-?[\d.]+)/], ['dog', 'Dog16', /^D16_READY/, /^D16_LOT at=.* stand=(-?[\d.]+):(-?[\d.]+)/]]) {
    if (!places.includes(key)) continue;
    const S = await open('');
    await hubArrive(S);
    const i = await S.wait(lot, 30000);
    if (!check(i >= 0, key + ': its door is on the hub')) { await S.ctx.close(); continue; }
    const m = lot.exec(S.lines[i]);
    await S.send(host, 'Go', `tp:${+m[1]},${+m[2]}`); await sleep(1500);
    const t = await S.set(60); check(t && Math.abs(t.yaw - 60) < 1, key + ': the view is turned at the door');
    await S.shot(key + '_door_turned');
    const mark = S.lines.length; await S.key('KeyE', 400);
    check((await S.wait(ready, 240000, mark)) >= 0, key + ': the prompt works from a turned view (E: inside)'); await sleep(3000);
    await inPlace(S, key);
    noErrors(S, key); await S.ctx.close();
  }
  if (places.includes('brass')) {
    const S = await open('');
    await hubArrive(S);
    const mark = S.lines.length; await S.send('Steam15', 'Go', 'enter');
    if (check((await S.wait(/^S15_READY/, 240000, mark)) >= 0, 'brass: the place is up')) {
      await sleep(3000);
      await inPlace(S, 'brass');
      await S.send('Steam15', 'Go', 'tp:30,-7'); await sleep(2000);
      for (const yaw of [0, 90, 180, -90]) { const t = await S.set(yaw); check(t && onScreen(t) && t.clear, `brass east street at ${yaw}: clear`); await S.shot(`brass_east_yaw${yaw}`); }
    }
    noErrors(S, 'brass'); await S.ctx.close();
  }
} else {
  // ---------------------------------------------------------------- the iPad (WebKit): real touch events
  const S = await open('wt_goto=hub', 'iPad Pro 11 landscape');
  check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 120000)) >= 0, 'she is on the hub'); await sleep(3000);
  const VW = 1194, VH = 834;
  S.finger = (type, id, x, y) => S.page.evaluate(([type, id, x, y]) => {
    const c = document.getElementById('unity-canvas'); window.__fg = window.__fg || {};
    const mkT = (i, px, py) => ({ identifier: i, target: c, clientX: px, clientY: py, pageX: px, pageY: py, screenX: px, screenY: py, radiusX: 8, radiusY: 8, rotationAngle: 0, force: 1 });
    if (type === 'start' || type === 'move') window.__fg[id] = [x, y];
    const t = mkT(id, x, y);
    if (type === 'end') delete window.__fg[id];
    const list = Object.entries(window.__fg).map(([i, p]) => mkT(+i, p[0], p[1]));
    const e = new Event('touch' + type, { bubbles: true, cancelable: true });
    Object.defineProperties(e, { touches: { value: list }, targetTouches: { value: list }, changedTouches: { value: [t] } });
    c.dispatchEvent(e);
  }, [type, id, x, y]);
  const swipe = async (id, x0, y0, x1, y1) => { await S.finger('start', id, x0, y0); await sleep(150); for (let i = 1; i <= 10; i++) { await S.finger('move', id, x0 + (x1 - x0) * i / 10, y0 + (y1 - y0) * i / 10); await sleep(80); } await S.finger('end', id, x1, y1); await sleep(900); };
  const tap = async (x, y) => { await S.finger('start', 7, x, y); await sleep(150); await S.finger('end', 7, x, y); };
  let s = await S.look(); check(s && !s.turned, 'standard view on arrival');
  const still = s.her;
  await swipe(1, VW * 0.45, VH * 0.4, VW * 0.75, VH * 0.4);
  let a = await S.look();
  check(a.turned && Math.abs(a.yaw) > 40, `a finger drag turns the view (${a.yaw.toFixed(0)})`);
  check(d2(a.her, still) < 0.1, `a finger drag does not walk (${d2(a.her, still).toFixed(2)} m)`);
  await S.shot('touch_turned');
  { const k = VW / a.sw; await tap(a.scr.x * k + 180, (a.sh - a.scr.y) * k + 30); await sleep(2500); const b = await S.look(); check(d2(b.her, a.her) > 0.5, `a tap still walks from the turned view (${d2(b.her, a.her).toFixed(2)} m)`); }
  // the joystick and a second finger
  const m0 = S.lines.length; await S.send('WorldGame', 'TestTouch', 'state');
  const i = await S.wait(/^WT_TOUCH state /, 4000, m0); const r = i >= 0 && / stickRect=([\d.,-]+)/.exec(S.lines[i]);
  if (check(!!r, 'the joystick is there')) {
    const [x, y, w, h] = r[1].split(',').map(Number); const sx = x + w / 2, sy = y + h / 2;
    const before = await S.look();
    await S.finger('start', 2, sx, sy); await sleep(150); await S.finger('move', 2, sx, sy - 50); await sleep(400);
    await swipe(3, VW * 0.6, VH * 0.35, VW * 0.4, VH * 0.35);
    await S.finger('end', 2, sx, sy - 50); await sleep(600);
    const after = await S.look();
    check(Math.abs(angle(after.yaw - before.yaw)) > 20 && d2(after.her, before.her) > 1, `walking on the joystick while a second finger turns (${angle(after.yaw - before.yaw).toFixed(0)} deg, ${d2(after.her, before.her).toFixed(1)} m)`);
  }
  // pinch
  const z0 = (await S.look()).zoom;
  await S.finger('start', 4, VW * 0.45, VH * 0.4); await S.finger('start', 5, VW * 0.55, VH * 0.4); await sleep(200);
  for (let k = 1; k <= 8; k++) { await S.finger('move', 4, VW * (0.45 - 0.015 * k), VH * 0.4); await S.finger('move', 5, VW * (0.55 + 0.015 * k), VH * 0.4); await sleep(90); }
  await S.finger('end', 4, VW * 0.33, VH * 0.4); await S.finger('end', 5, VW * 0.67, VH * 0.4); await sleep(900);
  const z1 = (await S.look()).zoom; check(z1 < z0 - 0.08, `two fingers apart zooms in (${z0.toFixed(2)} -> ${z1.toFixed(2)})`);
  // two-finger tap
  const h0 = (await S.look()).her;
  await S.finger('start', 4, VW * 0.45, VH * 0.4); await S.finger('start', 5, VW * 0.55, VH * 0.4); await sleep(150);
  await S.finger('end', 4, VW * 0.45, VH * 0.4); await S.finger('end', 5, VW * 0.55, VH * 0.4); await sleep(1800);
  const t = await S.look(); check(!t.turned && d2(t.her, h0) < 0.1, `a two-finger tap puts the view back and walks nowhere (${t.yaw.toFixed(1)}, ${d2(t.her, h0).toFixed(2)} m)`);
  await S.shot('touch_back');
  noErrors(S, 'touch'); await S.ctx.close();
}
await browser.close(); await server.close();
console.log(fails.length ? 'FAILED ' + fails.length + '\n  ' + fails.join('\n  ') : 'PASSED');
process.exit(fails.length ? 1 : 0);
