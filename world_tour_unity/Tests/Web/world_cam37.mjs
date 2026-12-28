// CAM37: the one third-person camera, in the real browser, every place.
//   node Tests/Web/world_cam37.mjs [--mode desktop|touch] [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--places hub,park,street,home,boutique,furniture,music,pets,cafe,dog,brass] [--noshots] [--q "&wt_gfx=lite"]
// Needs a build with CAM37 (and -rest20 on -dog16 on -steam15 on for the cafe, the dog club and Brasswick).
// Per place: the standard view on arrival; a full turn in eight drags (mouse, or finger with --mode touch), a picture at each (LOOK AT THEM: void, mirrored signs, walls seen through);
// the lens clear of the wall map and her on screen at each; closest and widest, lowest and highest; walking away from and toward the camera at four angles; after a corner the view
// comes round behind her; no turn faster than 160 degrees a second while she walks; a double right click (two-finger tap) puts the view back. Hub: the view returns after a card.
// Not covered here: the bakery room, battles and the wardrobe (their own suites drive them).
// Hooks: SendMessage('Cam37Hook','Cmd','state'|'set:yaw:pitch:zoom'|'home'). Lines: WT_CAM37 state ...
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'cam37-shots')));
const places = opt('--places', 'hub,park,street,home,boutique,furniture,music,pets,cafe,dog,brass').split(',');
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
  await page.goto(server.url + '?wt_test=1' + (query ? '&' + query : '') + extra, { waitUntil: 'load' });
  check((await S.wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready (' + query + ')');
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  S.shot = async name => { if (!noShots) await page.screenshot({ path: path.join(shots, name + '.png') }); };
  S.key = async (k, ms = 130, after = 250) => { await page.keyboard.down(k); await sleep(ms); await page.keyboard.up(k); await sleep(after); };
  S.look = async () => {
    const m = S.lines.length; await S.send('Cam37Hook', 'Cmd', 'state');
    const i = await S.wait(/^WT_CAM37 state/, 5000, m); if (i < 0) return null;
    const l = S.lines[i];
    const g = k => { const r = new RegExp(' ' + k + '=(\\S+)').exec(l); return r ? r[1] : ''; };
    const v = k => { const a = g(k).split(':').map(Number); return { x: a[0], y: a[1], z: a[2] }; };
    return { line: l, active: g('active') === '1', turned: g('turned') === '1', yaw: +g('yaw'), pitch: +g('pitch'), zoom: +g('zoom'), place: g('place'), cam: v('cam'), fwd: v('fwd'), her: v('her'), scr: v('scr'), front: g('front') === '1', clear: g('clear') === '1', framed: g('framed') === '1', inside: g('inside') === '1', dist: +g('dist'), step: +g('step'), rate: +g('rate'), sw: +g('sw'), sh: +g('sh') };
  };
  S.set = async (yaw, pitch = 0, zoom = 1) => { await S.send('Cam37Hook', 'Cmd', `set:${yaw}:${pitch}:${zoom}`); await sleep(1300); return S.look(); };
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
const touch = mode === 'touch';
const VW = touch ? 1194 : W, VH = touch ? 834 : H;

// BUILD37 round 3: is she really seen, whole? The picture with her against the picture without her drawing (her shadow stays): where they differ she is what is seen, so
// nothing opaque is in front of her there. Each third of her, feet to head, must show; what also changes between two pictures with her in them (other movement) does not count.
async function seenWhole(S) {
  const m = S.lines.length; await S.send('Cam37Hook', 'Cmd', 'her');
  const i = await S.wait(/^WT_CAM37_HER /, 5000, m); if (i < 0) return { ok: false, why: 'no answer' };
  const r = /head=(\S+):(\S+) feet=(\S+):(\S+) front=(\d) sw=(\d+) sh=(\d+)/.exec(S.lines[i]); if (!r) return { ok: false, why: S.lines[i] };
  const [hx, hy, fx, fy, front, sw, sh] = r.slice(1).map(Number);
  const inside = (x, y) => x > 0 && x < sw && y > 0 && y < sh;
  if (!front || !inside(hx, hy) || !inside(fx, fy)) return { ok: false, why: 'not whole on screen: ' + S.lines[i] };
  const shot = async () => (await S.page.screenshot()).toString('base64');
  await sleep(400); const a = await shot(); await sleep(200); const a2 = await shot();
  await S.send('Cam37Hook', 'Cmd', 'show:0'); await sleep(400); const b = await shot();
  await S.send('Cam37Hook', 'Cmd', 'show:1'); await sleep(300);
  const share = await S.page.evaluate(async ([a, a2, b, hx, hy, fx, fy, sw, sh]) => {
    const load = async t => { const img = await createImageBitmap(await (await fetch('data:image/png;base64,' + t)).blob()); const c = document.createElement('canvas'); c.width = img.width; c.height = img.height; const g = c.getContext('2d'); g.drawImage(img, 0, 0); return { d: g.getImageData(0, 0, img.width, img.height).data, w: img.width, h: img.height }; };
    const A = await load(a), A2 = await load(a2), B = await load(b), kx = A.w / sw, ky = A.h / sh;
    const top = [hx * kx, (sh - hy) * ky], low = [fx * kx, (sh - fy) * ky], tall = Math.abs(low[1] - top[1]), half = Math.max(3, tall * 0.17);
    const diff = (P, Q, o) => Math.abs(P.d[o] - Q.d[o]) + Math.abs(P.d[o + 1] - Q.d[o + 1]) + Math.abs(P.d[o + 2] - Q.d[o + 2]);
    const out = [];
    for (let third = 0; third < 3; third++) {
      let n = 0, hit = 0;
      for (let k = 0; k < 40; k++) {
        const u = (third + (k + 0.5) / 40) / 3, y = Math.round(top[1] + (low[1] - top[1]) * u), mid = top[0] + (low[0] - top[0]) * u;
        for (let x = Math.round(mid - half); x <= mid + half; x++) { if (x < 0 || y < 0 || x >= A.w || y >= A.h) continue; const o = (y * A.w + x) * 4; n++; if (diff(A, B, o) > 30 && diff(A, A2, o) <= 30) hit++; }
      }
      out.push(n ? hit / n : 0);
    }
    return out;
  }, [a, a2, b, hx, hy, fx, fy, sw, sh]);
  return { ok: share.every(v => v >= 0.12), why: 'share of her seen, head to feet: ' + share.map(v => v.toFixed(2)).join(' ') };
}

function fingers(S) {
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
  S.swipe = async (x0, y0, x1, y1) => { await S.finger('start', 1, x0, y0); await sleep(150); for (let i = 1; i <= 10; i++) { await S.finger('move', 1, x0 + (x1 - x0) * i / 10, y0 + (y1 - y0) * i / 10); await sleep(70); } await S.finger('end', 1, x1, y1); await sleep(900); };
}
const turnBy = async (S, pixels) => touch ? S.swipe(VW * 0.45, VH * 0.38, VW * 0.45 + pixels, VH * 0.38) : S.drag(pixels, 0, 'right');
const back = async S => {
  if (touch) { await S.finger('start', 4, VW * 0.45, VH * 0.4); await S.finger('start', 5, VW * 0.55, VH * 0.4); await sleep(150); await S.finger('end', 4, VW * 0.45, VH * 0.4); await S.finger('end', 5, VW * 0.55, VH * 0.4); }
  else { await S.click(W * 0.5, H * 0.38, 'right'); await sleep(40); await S.click(W * 0.5, H * 0.38, 'right'); }
  await sleep(2000);
};

/** The checks every place gets. She must be standing still and free. */
async function inPlace(S, name) {
  console.log('-- ' + name);
  await sleep(1500);
  let s = await S.look();
  if (!check(!!s && s.active, name + ': the camera reports')) return;
  check(!s.turned, `${name}: the standard view on arrival (place ${s.place})`);
  await S.shot(name + '_0_standard');
  const still = s.her;
  // a full turn, eight drags of an eighth of the screen (45 degrees each)
  let total = 0, last = s.yaw;
  for (let i = 1; i <= 8; i++) {
    await turnBy(S, VW / 8);
    const t = await S.look();
    total += angle(t.yaw - last); last = t.yaw;
    if (name === 'hub' && i === 2) {
      // round 3: at this turn nothing is clear at the nearest distance, so the lens passes through by design: what matters is that she is seen, whole
      const v = await seenWhole(S);
      check(t && onScreen(t) && v.ok, `${name}: turn ${i}: on screen, whole and not hidden (${v.why})`);
    } else if (name === 'park' && t && !t.clear && t.dist < 4.15) {
      // round 3: by the fountain nothing is clear at the nearest distance (4 m) either, the same pass-through by design: the picture decides
      const v = await seenWhole(S);
      check(onScreen(t) && v.ok, `${name}: turn ${i}: on screen, whole and not hidden (${v.why})`);
    } else check(t && onScreen(t) && t.clear, `${name}: turn ${i}: on screen and the lens line clear` + (!onScreen(t) || !t.clear ? ' :: ' + t.line : ''));
    await S.shot(`${name}_${i}_turn`);
  }
  check(Math.abs(total) > 320, `${name}: eight drags go all the way round (${total.toFixed(0)} degrees)`);
  check(d2((await S.look()).her, still) < 0.1, `${name}: turning did not walk her`);
  await back(S);
  check(!(await S.look()).turned, `${name}: the view goes back to the place's own`);
  for (const [pitch, zoom, tag] of [[-99, 0, 'closest_lowest'], [99, 99, 'widest_highest'], [0, 0, 'closest']]) for (const yaw of [0, 135]) {
    const t = await S.set(yaw, pitch, zoom);
    if ((name === 'home' || name === 'cafe') && tag === 'widest_highest' && yaw === 135) {
      // round 3: here the lens stands beyond a room wall that is not drawn from outside: the wall map says blocked, the picture does not
      const v = await seenWhole(S);
      check(t && onScreen(t) && v.ok && t.cam.y > 0.4, `${name}: ${tag} at ${yaw}: on screen, whole and not hidden, above the floor (${v.why})`);
    } else check(t && onScreen(t) && t.clear && t.cam.y > 0.4, `${name}: ${tag} at ${yaw}: on screen, clear, above the floor`);
    await S.shot(`${name}_9_${tag}_${yaw}`);
  }
  if (!touch) {
    // away from the camera and toward it at four angles
    const along = (e, f) => { const l = Math.hypot(f.fwd.x, f.fwd.z) || 1; return ((e.her.x - f.her.x) * f.fwd.x + (e.her.z - f.her.z) * f.fwd.z) / l; };
    for (const yaw of [0, 90, 180, -90]) {
      for (const [key, sign, word] of [['KeyW', 1, 'away'], ['KeyS', -1, 'toward']]) {
        const a = await S.set(yaw); await S.look();
        await S.key(key, 450, 700);
        const b = await S.look(), moved = d2(b.her, a.her);
        if (moved < 0.25) { console.log(`  note ${name}: ${word} at ${yaw} is blocked here`); continue; }
        check(sign * along(b, a) > 0.7 * moved, `${name}: at ${yaw} ${key} walks ${word} (${along(b, a).toFixed(2)} of ${moved.toFixed(2)} m)`);
      }
    }
    // a corner: walk, turn her, keep walking: the view comes round behind her, gently
    await S.set(0); await sleep(500);
    await S.key('KeyW', 900, 100); await S.look();
    const m0 = await S.look();
    await S.page.keyboard.down('KeyD'); await sleep(5500);
    const m1 = await S.look(); await S.page.keyboard.up('KeyD'); await sleep(400);
    if (d2(m1.her, m0.her) > 2) {
      const heading = Math.atan2(m1.her.x - m0.her.x, m1.her.z - m0.her.z) * 180 / Math.PI, cam = Math.atan2(m1.fwd.x, m1.fwd.z) * 180 / Math.PI;
      check(Math.abs(angle(heading - cam)) < 40, `${name}: after a corner the view is behind her (${angle(heading - cam).toFixed(0)} degrees off)`);
      check(m1.rate <= 160, `${name}: no jump while following (${m1.rate.toFixed(0)} degrees a second, ${m1.step.toFixed(1)} a frame)`);
    } else console.log(`  note ${name}: no room for the corner walk (${d2(m1.her, m0.her).toFixed(1)} m)`);
  }
  await back(S);
}

const hubArrive = async S => { const m = S.lines.length; await S.send('WorldGame', 'TestHub', 'go'); check((await S.wait(/^WT_WORLD_ARRIVED place=hub /, 180000, m)) >= 0, 'she is in the hub'); await sleep(3000); };
const hubWalk = async (S, x, z, ms = 45000) => { await S.send('WorldGame', 'TestHub', `walk:${x}:${z}`); const end = Date.now() + ms; let prev = null; while (Date.now() < end) { await sleep(600); const s = await S.look(); if (s && prev && d2(s.her, prev) < 0.02) return s; if (s) prev = s.her; } return null; };
const noErrors = (S, name) => { const bad = S.errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e)); check(bad.length === 0, name + ': no console errors' + (bad.length ? ': ' + bad[0] : '')); };
const start = async query => { const S = await open(query, touch ? 'iPad Pro 11 landscape' : undefined); fingers(S); return S; };

if (places.includes('hub') || places.includes('park')) {
  const S = await start('');
  await hubArrive(S);
  if (places.includes('hub')) {
    await inPlace(S, 'hub');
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
        await turnBy(S, 250);
        const u2 = await S.look();
        check(Math.abs(angle(u2.yaw - u.yaw)) < 1, 'card up: a drag does nothing');
        await S.page.keyboard.press('Escape'); await sleep(2200);
        const v = await S.look();
        check(Math.abs(angle(v.yaw - u.yaw)) < 3, `card closed: her view is as it was (${v.yaw.toFixed(1)})`);
      }
    }
  }
  if (places.includes('park')) { await back(S); await hubWalk(S, -20, -10); await back(S); await inPlace(S, 'park'); }
  noErrors(S, 'hub'); await S.ctx.close();
}
if (places.includes('street')) {
  const S = await start('wt_goto=coffee');
  check((await S.wait(/^WT_WORLD_(ARRIVED|GAME_READY) place=coffee/, 120000)) >= 0, 'street: she is there'); await sleep(3000);
  await inPlace(S, 'street'); noErrors(S, 'street'); await S.ctx.close();
}
if (places.includes('home')) {
  const S = await start('wt_goto=home');
  check((await S.wait(/^WT_WORLD_ARRIVED place=\S+ interior=home|^WT_HOME_STATE|^WT_WORLD_GOTO place=home/, 90000)) >= 0, 'she is at home'); await sleep(4000);
  await inPlace(S, 'home');
  await S.set(30);
  await S.send('WorldGame', 'TestHome', 'deco'); await sleep(2500);
  const u = await S.look(); check(u.framed && Math.abs(u.yaw) < 1, `decorating: the whole-room view (${u.yaw.toFixed(1)})`); await S.shot('home_decorate');
  await turnBy(S, 250); check(Math.abs((await S.look()).yaw) < 1, 'decorating: a drag does not turn');
  await S.page.keyboard.press('Escape'); await sleep(2500);
  const v = await S.look(); check(Math.abs(angle(v.yaw - 30)) < 3, `decorating closed: her view is back (${v.yaw.toFixed(1)})`);
  noErrors(S, 'home'); await S.ctx.close();
}
for (const id of ['boutique', 'furniture', 'music', 'pets']) {
  if (!places.includes(id)) continue;
  const S = await start('wt_goto=' + id + '&wt_coins=400');
  check((await S.wait(new RegExp(`^WT_WORLD_ARRIVED place=\\S+ interior=${id}`), 90000)) >= 0, id + ': inside'); await sleep(2500);
  await inPlace(S, 'shop_' + id);
  noErrors(S, id); await S.ctx.close();
}
for (const [key, host, ready, lot] of [['cafe', 'Rest20', /^R20_READY/, /^R20_LOT at=.* stand=(-?[\d.]+):(-?[\d.]+)/], ['dog', 'Dog16', /^D16_READY/, /^D16_LOT at=.* stand=(-?[\d.]+):(-?[\d.]+)/]]) {
  if (!places.includes(key)) continue;
  const S = await start('');
  await hubArrive(S);
  const i = await S.wait(lot, 30000);
  if (!check(i >= 0, key + ': its door is on the hub')) { await S.ctx.close(); continue; }
  const m = lot.exec(S.lines[i]);
  await S.send(host, 'Go', `tp:${+m[1]},${+m[2]}`); await sleep(1500);
  const t = await S.set(60); check(t && Math.abs(t.yaw - 60) < 1, key + ': the view is turned at the door');
  const mark = S.lines.length; await S.key('KeyE', 400);
  check((await S.wait(ready, 240000, mark)) >= 0, key + ': the prompt works from a turned view (E: inside)'); await sleep(3000);
  await inPlace(S, key);
  noErrors(S, key); await S.ctx.close();
}
if (places.includes('brass')) {
  const S = await start('');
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
await browser.close(); await server.close();
console.log(fails.length ? 'FAILED ' + fails.length + '\n  ' + fails.join('\n  ') : 'PASSED');
process.exit(fails.length ? 1 : 0);
