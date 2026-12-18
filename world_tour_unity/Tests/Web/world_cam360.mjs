// Stage CAM360, box 1: the orbit and zoom camera in the town (hub), in the real browser.
//   node Tests/Web/world_cam360.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--camshots <dir>] [--only sweep,input,walk,panel,fps,oldsave,none]
// Needs a build made with -cam360 test (or on): the page opens with ?wt_test&wt_goto=hub&cam360=on. Hooks: SendMessage('Cam360Hook','Cmd','state'|'set:yaw:pitch:zoom'|'close'|'wide'|'sweep'|'sweep:low'|'reset'),
// WorldGame.TestHub('walk:x:z'|'where'). Log lines: WT_CAM360 state ..., WT_CAM360_SWEEP ..., WT_CAM360_SWEEP_DONE ...
// Checks: right-drag, wheel, Z/C, comma/period, +/-, R, Home and middle click move or reset the view; 36 angles x 3 zooms x 2 tilts at 3 spots: no lens inside geometry (clearance of the line from her head
// to the lens over the build's height map; the Editor half is Cam360Builder.Verify, a real raycast); click-to-walk at 4 angles; a card opened and closed brings the view back; fps at the widest zoom; an old save loads.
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'cam360-shots')));
const only = opt('--only', 'input,sweep,walk,panel,fps,oldsave').split(',');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const known = [];
const checkKnown = (ok, msg) => { if (!ok) known.push(msg); console.log((ok ? '  ok   ' : '  KNOWN (waiting on owner: PlayerController walk-key line) ') + msg); return ok; };
const W = 1366, H = 768;
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
seed.venues = { unlocked: ['coffee', 'records'], seen: ['coffee', 'records'] };

async function open(url, label) {
  const ctx = await browser.newContext({ viewport: { width: W, height: H } });
  await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('c360_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('c360_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
  const page = await ctx.newPage();
  const lines = [], errs = [];
  page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
  page.on('pageerror', e => errs.push(String(e)));
  await page.goto(world.url + url, { waitUntil: 'load' });
  return { ctx, page, lines, errs, label };
}
const S = {};
function bind(p) {
  S.page = p.page; S.lines = p.lines; S.errs = p.errs;
}
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < S.lines.length; i++) if (re.test(S.lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = S.lines.length - 1; i >= 0; i--) if (re.test(S.lines[i])) return S.lines[i]; return null; };
const send = (obj, fn, v) => S.page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const num = (l, k) => { const m = new RegExp(` ${k}=(-?[\\d.]+)`).exec(l || ''); return m ? +m[1] : NaN; };
const fld = (l, k) => { const m = new RegExp(` ${k}=(\\S+)`).exec(l || ''); return m ? m[1] : '?'; };   // CAM360H: fs (swinging:idle:steady:walking) and gait (step speed:smoothed speed:steering) for the traces
const vec = (l, k) => { const m = new RegExp(` ${k}=(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+)`).exec(l || ''); return m ? { x: +m[1], y: +m[2], z: +m[3] } : null; };
const scr = l => { const m = / scr=(-?[\d.]+):(-?[\d.]+)/.exec(l || ''); return m ? { x: +m[1], y: +m[2] } : null; };
async function state() { const mark = S.lines.length; await send('Cam360Hook', 'Cmd', 'state'); const i = await wait(/^WT_CAM360 state/, 4000, mark); return i >= 0 ? S.lines[i] : null; }
async function settle(ms = 900) { await sleep(ms); return state(); }
const ang = a => ((a + 180) % 360 + 360) % 360 - 180;
const dist2 = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
async function frames(seconds) {
  const mark = S.lines.length;
  const worst = await S.page.evaluate(async s => {
    let lastT = performance.now(), max = 0; const end = lastT + s * 1000;
    await new Promise(res => { const f = t => { max = Math.max(max, t - lastT); lastT = t; if (t < end) requestAnimationFrame(f); else res(); }; requestAnimationFrame(f); });
    return max;
  }, seconds);
  const fps = S.lines.slice(mark).map(l => /^WT_WORLD_POS .* fps=([\d.]+)/.exec(l)).filter(Boolean).map(m => +m[1]);
  return { fps: fps.length ? fps.reduce((a, b) => a + b, 0) / fps.length : null, worst };
}
async function walkTo(x, z, ms = 30000) {
  await send('WorldGame', 'TestHub', `walk:${x}:${z}`);
  const end = Date.now() + ms; let prev = null;
  while (Date.now() < end) {
    await sleep(500);
    const mark = S.lines.length;
    await send('WorldGame', 'TestHub', 'where');
    const i = await wait(/^WT_HUB_WHERE/, 3000, mark);
    if (i < 0) continue;
    const m = / pos=(-?[\d.]+):(-?[\d.]+)/.exec(S.lines[i]);
    const p = m ? { x: +m[1], z: +m[2] } : null;
    if (prev && p && dist2(p, prev) < 0.02) return p;
    prev = p;
  }
  return prev;
}
async function herPos() { const mark = S.lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 3000, mark); const m = i >= 0 && / pos=(-?[\d.]+):(-?[\d.]+)/.exec(S.lines[i]); return m ? { x: +m[1], z: +m[2] } : null; }

// ---------------------------------------------------------------- CAM360D: venues, settings, hint, saved view (each is its own mode; the town run below is unchanged)
const venueIds = opt('--venues', '');
const vshots = opt('--vshots', '');
const shotWide = [['a', 0, 0], ['b', 135, -25]];   // two views at the widest allowed zoom: from behind her, and turned round and tilted
async function venueRun() {
  const ids = venueIds.split(',').filter(Boolean);
  if (vshots) fs.mkdirSync(vshots, { recursive: true });
  const tag = opt('--vtag', '');
  for (const id of ids) {
    console.log(`== venue ${id}`);
    const p = await open(`?wt_test=1&wt_goto=${id}&cam360=on${opt('--urlextra', '')}`, id);
    bind(p);
    try {
      if (!check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, `${id}: the game is ready`)) continue;
      await p.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
      let st0 = null;
      const end = Date.now() + 90000;
      const wantScene = { coffee: 'Place_Coffee12', records: 'Place_Records12', rec: 'Place_Rec12', rooftop: 'Place_Rooftop12', club: 'Place_Club12', theater: 'Place_Theater12', festival: 'Place_Festival12', arena: 'Place_Arena12', boutique12: 'Interior12_Boutique', furniture12: 'Interior12_Furniture', music12: 'Interior12_Music', pets12: 'Interior12_Pets', home12: 'Home12' }[id] || id;
      while (Date.now() < end) { await sleep(1500); st0 = await state(); if (st0 && num(st0, 'active') === 1 && new RegExp(' scene=(?:' + wantScene + ') ').test(st0)) break; }
      check(!!st0 && new RegExp(' scene=(?:' + wantScene + ') ').test(st0), `${id}: the scene is ${wantScene}`);
      check(!!st0 && num(st0, 'active') === 1, `${id}: the orbit camera is on (${st0 ? st0.slice(0, 110) : 'no state'})`);
      if (!st0) continue;
      await sleep(1500);
      console.log(`  scene ${/ scene=(\S+)/.exec(st0)?.[1]}, zoom range ${num(st0, 'zmin')}..${num(st0, 'zmax')}, widest lens ${num(st0, 'wide')} m`);
      const sp = [await herPos()];
      if (!only.includes('nosweepwalk')) for (const [x, z] of [[4, 3], [-4, -2]]) { await walkTo(x, z, 20000); const q = await herPos(); if (q && !sp.some(a => a && dist2(a, q) < 1.5)) sp.push(q); }
      for (let s = 0; s < sp.length; s++) {
        if (s > 0) await walkTo(sp[s].x, sp[s].z, 20000);
        for (const kind of ['sweep', 'sweep:low']) {
          const mark = S.lines.length;
          await send('Cam360Hook', 'Cmd', kind);
          const di = await wait(/^WT_CAM360_SWEEP_DONE/, 120000, mark);
          const dl = di >= 0 ? S.lines[di] : null;
          check(!!dl && num(dl, 'n') === 108 && num(dl, 'inside') === 0 && num(dl, 'minClear') >= 0, `${id}: spot ${s} ${kind}: 108 views, none inside geometry or outside the room (smallest clearance ${dl ? num(dl, 'minClear') : '?'}, inside ${dl ? num(dl, 'inside') : '?'}, hemmed at the floor distance ${dl ? num(dl, 'hemmed') : '?'})`);
        }
      }
      // the widest allowed zoom: distance within the place's own limit, then the fps and two shots
      await send('Cam360Hook', 'Cmd', 'set:0:0:99'); await sleep(2500);
      const sw = await state();
      check(num(sw, 'dist') <= num(sw, 'wide') + 0.3, `${id}: at the widest zoom the lens is ${num(sw, 'dist')} m out (limit ${num(sw, 'wide')} m)`);
      const fx = await frames(5);
      console.log(`  widest zoom ${num(sw, 'zoom')} (${num(sw, 'dist')} m): ${fx.fps ? fx.fps.toFixed(1) : '?'} fps, worst ${fx.worst.toFixed(0)} ms`);
      if (gpu) check(fx.fps === null || fx.fps >= 30, `${id}: widest zoom fps ${fx.fps ? fx.fps.toFixed(1) : '?'} (30 floor)`);
      if (vshots) for (const [k, yaw, pit] of shotWide) {
        await send('Cam360Hook', 'Cmd', `set:${yaw}:${pit}:99`); await sleep(2200);
        await p.page.screenshot({ path: path.join(vshots, `17_cam360_venue_${id}_${k}${tag}.png`) });
      }
      // reset puts the usual view back
      await p.page.keyboard.press('KeyR'); const sr = await settle(1800);
      check(Math.abs(ang(num(sr, 'yaw'))) < 2 && Math.abs(num(sr, 'zoom') - 1) < 0.05, `${id}: R puts the usual view back (yaw ${num(sr, 'yaw')}, zoom ${num(sr, 'zoom')})`);
      // a shop takeover (the boutique mirror): the view she chose comes back
      if (id === 'boutique12') {
        await send('WorldGame', 'TestHub', 'walk:0:-3'); await sleep(1200);
        await p.page.keyboard.down('ArrowUp');
        const e2 = Date.now() + 15000; let opened = -1; const m0 = S.lines.length;
        await send('Cam360Hook', 'Cmd', 'set:30:10:0.9'); await sleep(1500);
        const a = await state();
        while (Date.now() < e2) { await p.page.keyboard.press('e'); await sleep(400); opened = await wait(/^WT_BOUTIQUE_OPEN/, 300, m0); if (opened >= 0) break; }
        await p.page.keyboard.up('ArrowUp');
        console.log(`  mirror ${opened >= 0 ? 'opened' : 'not opened'}`);
        if (opened >= 0) {
          await sleep(1500); await p.page.keyboard.press('Escape'); await sleep(500); await p.page.keyboard.press('Escape'); await sleep(2500);
          const b = await state();
          check(Math.abs(ang(num(b, 'yaw') - num(a, 'yaw'))) < 3 && Math.abs(num(b, 'zoom') - num(a, 'zoom')) < 0.06, `${id}: after the mirror store closes her chosen view is back (yaw ${num(a, 'yaw')} -> ${num(b, 'yaw')}, zoom ${num(a, 'zoom')} -> ${num(b, 'zoom')})`);
        } else check(false, `${id}: could not open the mirror store to test the hand-back`);
      }
      check(p.errs.length === 0, `${id}: no console errors (${p.errs.slice(0, 2).join(' | ').slice(0, 200)})`);
    } finally { await p.ctx.close(); }
  }
}

// the card's switch, the saved flag, the hint: needs a build made with -cam360 on (the camera is then off until she turns it on)
async function settingsRun() {
  const BUTTON = [1366 - 16 - 24, 16 + 24];
  const CARD_LEFT = 1366 - 16 - 280, ROW4_Y = 74 + 14 + 4 * 68 + 64 - 15;
  const bx = i => CARD_LEFT + 14 + 31.5 + i * 63;   // CAM360E: follow, free, off, reset view
  const clickAt = async (pg, x, y) => { await pg.mouse.move(x, y); await pg.mouse.down(); await pg.mouse.up(); await sleep(300); };
  const saveOf = pg => pg.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
  console.log('== settings: the look-around camera row (a build made with -cam360 on, no cam360=on in the address)');
  const p = await open('?wt_test=1&wt_goto=hub' + opt('--urlextra', ''), 'settings'); bind(p);
  try {
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready (no cam360=on in the address)');
    check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000)) >= 0, 'she is on the hub');
    await p.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(2500);
    const s0 = await saveOf(p.page);
    check(!!s0 && s0.settings.lookCam === undefined && s0.settings.orbitCamera === undefined, 'an old save has no lookCam or orbitCamera key: ' + JSON.stringify(s0 && s0.settings));
    let st = await state();
    check(!st || num(st, 'active') !== 1, 'CAM360K FALLBACK: the look-around camera is OFF by default with an old save, it is an optional setting (' + (st ? st.slice(0, 60) : 'no state') + ')');
    await shotS(p, '17_follow_settings_card_closed');
    let m = S.lines.length;
    await clickAt(p.page, ...BUTTON);
    check((await wait(/^WT_SOUND_TOGGLE open/, 3000, m)) >= 0, 'the sound button opens the card');
    await sleep(500);
    await shotS(p, '17_follow_settings_card_open');
    // CAM360K FALLBACK: she turns it on first (follow), then the rest of the row as before
    m = S.lines.length;
    await clickAt(p.page, bx(0), ROW4_Y);
    check((await wait(/^WT_ORBIT_SETTING follow/, 3000, m)) >= 0, 'the "follow" button logs (turning the optional camera on)');
    await sleep(2500);
    st = await state();
    check(!!st && num(st, 'active') === 1, 'follow turns the camera on at once');
    const sF = await saveOf(p.page);
    check(!!sF && sF.settings.lookCam === 'follow', 'the save has settings.lookCam = follow: ' + JSON.stringify(sF && sF.settings));
    m = S.lines.length;
    await clickAt(p.page, bx(1), ROW4_Y);
    check((await wait(/^WT_ORBIT_SETTING free/, 3000, m)) >= 0, 'the "free" button logs and works');
    await sleep(1500);
    let s1 = await saveOf(p.page);
    check(!!s1 && s1.settings.lookCam === 'free', 'the save has settings.lookCam = free: ' + JSON.stringify(s1 && s1.settings));
    st = await state(); check(!!st && num(st, 'active') === 1, 'free keeps the camera on (orbit only)');
    await send('Cam360Hook', 'Cmd', 'set:120:15:2'); await sleep(1500);
    m = S.lines.length;
    await clickAt(p.page, bx(3), ROW4_Y);
    check((await wait(/^WT_ORBIT_SETTING reset/, 3000, m)) >= 0, 'the "reset view" button logs');
    await sleep(2200);
    st = await state();
    check(Math.abs(ang(num(st, 'yaw'))) < 2 && Math.abs(num(st, 'zoom') - 1) < 0.05, `"reset view" puts the usual view back (yaw ${num(st, 'yaw')}, zoom ${num(st, 'zoom')})`);
    m = S.lines.length;
    await clickAt(p.page, bx(2), ROW4_Y);
    check((await wait(/^WT_ORBIT_SETTING off/, 3000, m)) >= 0, 'the "off" button logs');
    await sleep(2500);
    st = await state();
    check(!st || num(st, 'active') !== 1, 'turning it off in the card turns the camera off at once (the old fixed view)');
    await shotS(p, '17_follow_settings_card_off');
    const s2 = await saveOf(p.page);
    check(!!s2 && s2.settings.lookCam === undefined, 'off is the default: the key is dropped from the save: ' + JSON.stringify(s2 && s2.settings));
    await p.page.reload({ waitUntil: 'load' });
    p.lines.length = 0;
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'after a reload the game is ready');
    await sleep(3500);
    st = await state();
    check(!st || num(st, 'active') !== 1, 'after a reload it is still off (the setting is in the save)');
    // the card is still open after a reload? open it again and choose follow
    m = S.lines.length;
    await clickAt(p.page, ...BUTTON); await sleep(500);
    await clickAt(p.page, bx(0), ROW4_Y);
    check((await wait(/^WT_ORBIT_SETTING follow/, 3000, m)) >= 0, 'the "follow" button logs');
    await sleep(2500);
    st = await state();
    check(!!st && num(st, 'active') === 1, 'follow turns the camera back on at once');
    const s3 = await saveOf(p.page);
    check(!!s3 && s3.settings.lookCam === 'follow', 'follow is saved: ' + JSON.stringify(s3 && s3.settings));
    await p.page.reload({ waitUntil: 'load' });
    p.lines.length = 0;
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'after the second reload the game is ready');
    await sleep(3500);
    st = await state();
    check(!!st && num(st, 'active') === 1, 'after a reload follow is still on (her choice is in the save)');
    check(p.errs.length === 0, 'no console errors (' + p.errs.slice(0, 2).join(' | ').slice(0, 200) + ')');
  } finally { await p.ctx.close(); }
  // an old save that stored orbitCamera = true reads as off (CAM360K FALLBACK)
  const q = await open('?wt_test=1&wt_goto=hub' + opt('--urlextra', ''), 'oldon');
  await q.ctx.addInitScript(() => { try { const k = 'worldtour.v1'; const o = JSON.parse(localStorage.getItem(k) || '{}'); o.settings = Object.assign(o.settings || {}, { orbitCamera: true }); localStorage.setItem(k, JSON.stringify(o)); } catch (e) {} });
  bind(q);
  try {
    await q.page.reload({ waitUntil: 'load' });
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'old save (orbitCamera = true): the game is ready');
    await sleep(3000);
    const st = await state();
    check(!st || num(st, 'active') !== 1, 'an old save that stored "on" reads as off (CAM360K FALLBACK: the camera is optional now)');
  } finally { await q.ctx.close(); }
}
// --expect off: a build made with -cam360 off (go-live 1 and 2): there is no look-around camera and no camera row in the card, so nothing may log or be saved
async function settingsOffRun() {
  const BUTTON = [1366 - 16 - 24, 16 + 24];
  const CARD_LEFT = 1366 - 16 - 280, ROW4_Y = 74 + 14 + 4 * 68 + 64 - 15;
  const bx = i => CARD_LEFT + 14 + 31.5 + i * 63;
  const clickAt = async (pg, x, y) => { await pg.mouse.move(x, y); await pg.mouse.down(); await pg.mouse.up(); await sleep(300); };
  const saveOf = pg => pg.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
  console.log('== settings, switch off (a build made with -cam360 off): no camera, no camera row');
  const p = await open('?wt_test=1&wt_goto=hub' + opt('--urlextra', ''), 'settingsoff'); bind(p);
  try {
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
    check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000)) >= 0, 'she is on the hub');
    await p.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(2500);
    const st = await state();
    check(!st || num(st, 'active') !== 1, 'switch off: the look-around camera is not active (' + (st ? st.slice(0, 60) : 'no state line') + ')');
    let m = S.lines.length;
    await clickAt(p.page, ...BUTTON);
    check((await wait(/^WT_SOUND_TOGGLE open/, 3000, m)) >= 0, 'the sound button opens the card');
    m = S.lines.length;
    for (const i of [0, 1, 2, 3]) await clickAt(p.page, bx(i), ROW4_Y);
    await sleep(800);
    check(!S.lines.slice(m).some(l => /^WT_ORBIT_SETTING/.test(l)), 'switch off: no camera row in the card (nothing at its button places logs WT_ORBIT_SETTING)');
    const s1 = await saveOf(p.page);
    check(!!s1 && s1.settings.lookCam === undefined && s1.settings.orbitCamera === undefined, 'switch off: nothing about the camera is saved: ' + JSON.stringify(s1 && s1.settings));
    check(!S.lines.some(l => /^WT_CAM360_HINT shown/.test(l)), 'switch off: no camera hint');
    check(p.errs.length === 0, 'no console errors (' + p.errs.slice(0, 2).join(' | ').slice(0, 200) + ')');
  } finally { await p.ctx.close(); }
}
async function shotS(p, name) { if (vshots) { fs.mkdirSync(vshots, { recursive: true }); await p.page.screenshot({ path: path.join(vshots, name + '.png') }); } }

async function hintRun() {
  console.log('== hint: shown once, from StreamingAssets/cam360_hint.json');
  const p = await open('?wt_test=1&wt_goto=hub&cam360=on&cam360hint=on' + opt('--urlextra', ''), 'hint'); bind(p);
  try {
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
    const i = await wait(/^WT_CAM360_HINT shown/, 40000);
    check(i >= 0, 'the hint is shown the first time: ' + (i >= 0 ? p.lines[i].slice(0, 140) : 'no WT_CAM360_HINT line (' + (last(/^WT_CAM360_HINT/) || 'none') + ')'));
    if (i >= 0) { await sleep(5000); if (vshots) { fs.mkdirSync(vshots, { recursive: true }); await p.page.screenshot({ path: path.join(vshots, '17_cam360_hint.png') }); } }
    const sv = await p.page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
    check(!!sv && sv.settings.orbitHintSeen === true, 'the save has settings.orbitHintSeen: ' + JSON.stringify(sv && sv.settings));
    await sleep(9000);
    await p.page.reload({ waitUntil: 'load' });
    p.lines.length = 0;
    await wait(/^WT_WORLD_GAME_READY/, 150000);
    await sleep(9000);
    check(!p.lines.some(l => /^WT_CAM360_HINT shown/.test(l)), 'after a reload the hint does not come again');
    check(p.errs.length === 0, 'no console errors (' + p.errs.slice(0, 2).join(' | ').slice(0, 200) + ')');
  } finally { await p.ctx.close(); }
}

// the view she left each place with, kept for the session
async function savedRun() {
  console.log('== saved view per place (this session)');
  const p = await open('?wt_test=1&wt_goto=hub&cam360=on' + opt('--urlextra', ''), 'saved'); bind(p);
  try {
    check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
    check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000)) >= 0, 'she is on the hub');
    await p.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(2000);
    await send('Cam360Hook', 'Cmd', 'set:100:10:2'); await sleep(1800);
    const h1 = await state();
    let m = S.lines.length;
    await send('WorldGame', 'TestTravel', 'coffee');
    check((await wait(/^WT_WORLD_ARRIVED place=coffee/, 90000, m)) >= 0, 'she travels to the coffee shop');
    await sleep(3500);
    let c1 = await state();
    check(!!c1 && /scene=Place_Coffee/.test(c1) && Math.abs(num(c1, 'zoom') - 1) < 0.05, `the coffee shop starts at the usual view (scene ${/ scene=(\S+)/.exec(c1 || '')?.[1]}, zoom ${num(c1, 'zoom')})`);
    await send('Cam360Hook', 'Cmd', 'set:200:-10:1.5'); await sleep(1800);
    const c2 = await state();
    m = S.lines.length;
    await send('WorldGame', 'TestHub', 'go');
    check((await wait(/^WT_WORLD_ARRIVED place=hub /, 90000, m)) >= 0, 'she travels back to the hub');
    await sleep(3500);
    const h2 = await state();
    check(!!h2 && Math.abs(ang(num(h2, 'yaw') - 100)) < 3 && Math.abs(num(h2, 'zoom') - num(h1, 'zoom')) < 0.1, `the hub remembers her view (yaw ${num(h2, 'yaw')}, zoom ${num(h2, 'zoom')}; was ${num(h1, 'yaw')}, ${num(h1, 'zoom')})`);
    m = S.lines.length;
    await send('WorldGame', 'TestTravel', 'coffee');
    check((await wait(/^WT_WORLD_ARRIVED place=coffee/, 90000, m)) >= 0, 'she goes to the coffee shop again');
    await sleep(3500);
    const c3 = await state();
    check(!!c3 && Math.abs(ang(num(c3, 'yaw') - 200)) < 3 && Math.abs(num(c3, 'zoom') - num(c2, 'zoom')) < 0.1, `the coffee shop remembers hers (yaw ${num(c3, 'yaw')}, zoom ${num(c3, 'zoom')}; was ${num(c2, 'yaw')}, ${num(c2, 'zoom')})`);
    check(p.errs.length === 0, 'no console errors (' + p.errs.slice(0, 2).join(' | ').slice(0, 200) + ')');
  } finally { await p.ctx.close(); }
}


// ---------------------------------------------------------------- CAM360E: the follow camera in every walking place
//   node world_cam360.mjs --mode follow --gpu d3d11 --dir <site> [--places hub,streets,home,shops,brass] [--vshots <dir>] [--urlextra '&wt_gfx=lite']
// Per place: the keys walk four legs (W, D, S, A, 3 s each); the lens is sampled every 0.3 s (never inside a wall: clearance of the line from her head to it, or hemmed at the floor distance);
// at the end of each leg that moved her 2 m or more the lens is behind her (camera forward within 35 deg of the way she walked); a straight hold never bends into a circle; turning the view by hand wins and holds.
const placesOpt = opt('--places', 'hub,streets,home,shops,brass').split(',');
const flat = (v) => { const l = Math.hypot(v.x, v.z) || 1; return { x: v.x / l, z: v.z / l }; };
const angBetween = (a, b) => Math.abs(Math.atan2(a.x * b.z - a.z * b.x, a.x * b.x + a.z * b.z)) * 180 / Math.PI;
async function sample() { const st = await state(); if (!st) return null; const her = vec(st, 'her'), cam = vec(st, 'cam'), fwd = vec(st, 'fwd'); return { st, her, cam, fwd, clear: num(st, 'clear'), dist: num(st, 'dist'), yaw: num(st, 'yaw'), zoom: num(st, 'zoom'), wide: num(st, 'wide') }; }
// CAM360H, --diag 1 (with --trace <place>): the first hemmed sample of a leg asks the game why: the solid points on the line to the wanted lens, the renderers that made them, the map round her
async function diagLine(sm) {
  const mk = S.lines.length; await send('Cam360Hook', 'Cmd', 'line'); await wait(/^WT_CAM360_LINE_DONE/, 4000, mk);
  await send('Cam360Hook', 'Cmd', `grid:${sm.her.x.toFixed(2)}:${sm.her.z.toFixed(2)}:3`); await sleep(300);
  for (const l of S.lines.slice(mk)) if (/^WT_CAM360_(LINE|WHY|GRID)/.test(l)) console.log('    D ' + l.slice(0, 260));
}
async function legs(tag, p, vs, o = {}) {
  const keys = [['ArrowUp', 'W'], ['ArrowRight', 'D'], ['ArrowDown', 'S'], ['ArrowLeft', 'A']];
  const lim = o.room ? 60 : 40; const seconds = o.seconds || 3; let judged = 0, verified = 0, moved = 0, inside = 0, minClear = 9; const notes = [];
  for (const [k, nm] of keys) {
    const pts = []; let diagDone = false;
    await S.page.keyboard.down(k);
    const end = Date.now() + seconds * 1000;
    while (Date.now() < end) { const sm = await sample(); if (sm) { pts.push({ t: Date.now(), ...sm }); if (opt('--trace', '') === tag) console.log(`    T ${nm} her=${sm.her.x.toFixed(1)},${sm.her.z.toFixed(1)} cam=${sm.cam.x.toFixed(1)},${sm.cam.y.toFixed(1)},${sm.cam.z.toFixed(1)} yaw=${sm.yaw} dist=${sm.dist} clear=${sm.clear} fwd=${sm.fwd.x.toFixed(2)},${sm.fwd.z.toFixed(2)} fs=${fld(sm.st, 'fs')} gait=${fld(sm.st, 'gait')}`); const hem = sm.dist <= 1.45; if (hem && !diagDone && opt('--diag', '') === '1' && opt('--trace', '') === tag) { diagDone = true; await diagLine(sm); } if (sm.clear < 0 && !hem) inside++; if (!hem) minClear = Math.min(minClear, sm.clear); } await sleep(250); }
    await S.page.keyboard.up(k);
    if (o.esc) { await S.page.keyboard.press('Escape'); await sleep(300); }
    if (vs && o.shot) await shotS(p, `17_follow_${tag}_${nm}`);
    await sleep(250);
    if (pts.length >= 2) {
      // CAM360F: the leg is judged on the whole walk: the way she went (start to where she stopped) and the lens at the end of the leg
      // CAM360H: where she stopped = the first sample from which she stays within 0.6 m of where the leg ended. Before, any step over 4 cm counted as walking, so pressed against a wall
      // the push-out jitter (0.1 to 0.5 m back and forth, t_h6b Brasswick D: 2.5 m and then 4 s on the spot) read as walking on and the leg was judged as if she were still going.
      const a = pts[0], b = pts[pts.length - 1];
      let me = pts.length - 1; while (me > 0 && Math.hypot(pts[me - 1].her.x - b.her.x, pts[me - 1].her.z - b.her.z) <= 0.6) me--;
      const e = pts[me];
      const d = { x: e.her.x - a.her.x, z: e.her.z - a.her.z }, len = Math.hypot(d.x, d.z);
      const blockedEnd = (b.t - e.t) > 1000;
      if (len >= 1.5) {
        const ab = angBetween(flat(b.fwd), flat(d)); verified++;
        notes.push(`${nm} ${len.toFixed(1)} m${blockedEnd ? ' (blocked at the end)' : ''}, lens ${ab.toFixed(0)} deg off behind`);
        // CAM360H: a hemmed end (lens at the 1.3 m floor) excuses a leg only when she walked 5 m or less: a longer walk in the open has open air behind her, so a lens held in there is the camera's fault
        const hemEnd = b.dist <= 1.45 && len <= 5; const excused = blockedEnd || hemEnd; const bad = ab > lim && !excused;
        if (!excused) judged++; else notes.push(blockedEnd ? '(not judged: blocked)' : '(not judged: hemmed after a short walk)');
        if (bad) notes.push('  ^ NOT BEHIND');
        o.behindBad = (o.behindBad || 0) + (bad ? 1 : 0);
      } else notes.push(`${nm} blocked (${len.toFixed(1)} m)`);
      moved += len;
    }
  }
  console.log(`  ${tag}: ${notes.join('; ')}`);
  console.log(`  ${tag}: ${judged} of 4 legs judged for "behind her"`);
  return { verified, judged, moved, inside, minClear, bad: o.behindBad || 0 };
}
async function followPlace(label, url, wantScene, setup, o = {}) {
  console.log(`== follow: ${label}`);
  const p = await open(url + opt('--urlextra', ''), label); bind(p);
  try {
    if (!check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, `${label}: the game is ready`)) return;
    await p.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    if (setup) { const ok = await setup(p); if (!ok) { check(false, `${label}: could not get to the place`); return; } }
    let st0 = null; const end = Date.now() + 90000;
    while (Date.now() < end) { await sleep(1500); st0 = await state(); if (st0 && num(st0, 'active') === 1 && new RegExp(' scene=(?:' + wantScene + ') ').test(st0)) break; }
    check(!!st0 && new RegExp(' scene=(?:' + wantScene + ') ').test(st0) && num(st0, 'active') === 1, `${label}: the camera is on in ${wantScene} (${st0 ? st0.slice(0, 120) : 'no state'})`);
    if (!st0) return;
    await sleep(1500);
    if (o.setup) await o.setup();
    if (/lite/.test(opt('--urlextra', ''))) check(num(st0, 'wide') <= 16.01, `${label}: Lite: the widest lens is ${num(st0, 'wide')} m (limit 16)`);
    {
      const mark0 = S.lines.length;
      await send('Cam360Hook', 'Cmd', 'sweep');
      const di0 = await wait(/^WT_CAM360_SWEEP_DONE/, 120000, mark0); const dl0 = di0 >= 0 ? S.lines[di0] : null;
      check(!!dl0 && num(dl0, 'inside') === 0 && num(dl0, 'minClear') >= 0, `${label}: sweep at the arrival spot: ${dl0 ? dl0.slice(dl0.indexOf('low=')) : 'no result'}`);
    }
    // a zoom she chose stays (checked after the walk)
    await send('Cam360Hook', 'Cmd', 'set:0:0:1.4'); await sleep(1600);
    const z0 = num(await state(), 'zoom');
    const r = await legs(label, p, vsh(), { shot: true, seconds: o.seconds || 5, esc: !!o.esc, room: !!o.room });
    check(r.inside === 0, `${label}: on the walk the lens is never inside a wall (${r.inside} bad samples, smallest clearance ${r.minClear})`);
    check(r.verified >= (o.minVerified || 2), `${label}: ${r.verified} legs moved her 2 m or more (need ${o.minVerified || 2})`);
    check(r.bad === 0, `${label}: at the end of every leg the lens is behind her (${r.bad} off by more than ${o.room ? 60 : 40} deg)`);
    const z1 = num(await state(), 'zoom');
    check(Math.abs(z1 - z0) < 0.06, `${label}: the zoom stays as she set it (${z0} -> ${z1})`);
    if (o.extra) await o.extra(p);
    // and the walk keeps the lens out of walls on the way back too: the same four legs once more, then a lens sweep where she stands
    const mark = S.lines.length;
    await send('Cam360Hook', 'Cmd', 'sweep');
    const di = await wait(/^WT_CAM360_SWEEP_DONE/, 120000, mark); const dl = di >= 0 ? S.lines[di] : null;
    console.log(`  ${label}: sweep where she ended (informational, she may stand in a nook): ${dl ? dl.slice(dl.indexOf('low=')) : 'no result'}`);
    if (vshots) { await send('Cam360Hook', 'Cmd', 'reset'); await S.page.keyboard.down('ArrowUp'); await sleep(2500); await S.page.keyboard.up('ArrowUp'); await sleep(2200); await shotS(p, `17_follow_${label}_end`); }
    check(p.errs.length === 0, `${label}: no console errors (${p.errs.slice(0, 2).join(' | ').slice(0, 200)})`);
  } finally { await p.ctx.close(); }
}
const vsh = () => !!vshots;
const TR = () => opt('--trace', '') === 'town';
const trs = (tag, sm) => { if (TR() && sm) console.log(`    X ${tag} her=${sm.her.x.toFixed(2)},${sm.her.z.toFixed(2)} yaw=${sm.yaw} dist=${sm.dist} clear=${sm.clear} fwd=${sm.fwd.x.toFixed(2)},${sm.fwd.z.toFixed(2)} fs=${fld(sm.st, 'fs')} gait=${fld(sm.st, 'gait')}`); };
async function townExtras(p) {
  // CAM360H: the three checks below always start from the open plaza where she arrives (the full suite's W-walks start there), not wherever the four legs left her. They measure the
  // camera on a walk: beside a wall a held key slides along it (the path bends: that is the walk, not the camera; t_g3a_l1 "54 deg apart" came from a slide along the shop fronts
  // at 10.1,-13.9) and the lens is squeezed to 1.3 m (its direction is then the nook's). Escape first (a door card left open ignores the walk: t_g3b_l1/l3 never got there),
  // and the arrival is checked: if she is not on the plaza the checks are not run and that is a failure, not a pass.
  let q = null;
  for (let i = 0; i < 2; i++) { await S.page.keyboard.press('Escape'); await sleep(400); await walkTo(-3.13, 5.38, 40000); q = await herPos(); if (q && Math.hypot(q.x + 3.13, q.z - 5.38) < 1.5) break; }
  console.log('  plaza start at ' + (q ? q.x.toFixed(1) + ',' + q.z.toFixed(1) : '?'));
  if (!check(!!q && Math.hypot(q.x + 3.13, q.z - 5.38) < 1.5, `town extras: she reached the open plaza for the walk checks (${q ? q.x.toFixed(1) + ',' + q.z.toFixed(1) : '?'})`)) return;
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(2500);
  // a straight hold never bends into a circle: hold D (sideways) for 4 s; the way she goes at the start and at the end agree
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
  await S.page.keyboard.down('ArrowRight');
  const pts = []; const end = Date.now() + 4200;
  while (Date.now() < end) { const sm = await sample(); if (sm) { pts.push(sm.her); trs('hold', sm); } await sleep(250); }
  await S.page.keyboard.up('ArrowRight');
  if (pts.length > 8) {
    const a = { x: pts[3].x - pts[0].x, z: pts[3].z - pts[0].z }, b = { x: pts[pts.length - 1].x - pts[pts.length - 4].x, z: pts[pts.length - 1].z - pts[pts.length - 4].z };
    if (Math.hypot(a.x, a.z) > 0.5 && Math.hypot(b.x, b.z) > 0.5) check(angBetween(flat(a), flat(b)) < 25, `a held sideways key walks a straight line, not a circle (start and end ${angBetween(flat(a), flat(b)).toFixed(0)} deg apart)`);
    else check(false, '  straight-hold test: she was blocked on the open plaza, so it was not measured');   // CAM360H: from the plaza it must be measured
  }
  // turning the view by hand wins and holds: walk W, press Z for 0.6 s; 3 s later it has not moved back; later it is behind her again
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
  await S.page.keyboard.down('ArrowUp'); await sleep(1500);
  await S.page.keyboard.down('KeyZ'); await sleep(600); await S.page.keyboard.up('KeyZ');
  await sleep(400); const y1 = num(await state(), 'yaw'); trs('z', await sample());
  await sleep(2600); const y2 = num(await state(), 'yaw');
  check(Math.abs(y1) > 15, `Z turned the view while walking (yaw ${y1})`);
  check(Math.abs(ang(y2 - y1)) < 10, `after she lets go it holds the view for a few seconds (yaw ${y1} -> ${y2} over 2.6 s)`);
  await sleep(1500);
  const w0 = await sample(); trs('ease0', w0); for (let i = 0; i < 6; i++) { await sleep(500); trs('ease', await sample()); } const w1 = await sample(); trs('ease1', w1);
  await S.page.keyboard.up('ArrowUp');
  if (w0 && w1) { const d = { x: w1.her.x - w0.her.x, z: w1.her.z - w0.her.z }; if (Math.hypot(d.x, d.z) > 1.5) check(angBetween(flat(w1.fwd), flat(d)) < 45, `then it eases back behind her (${angBetween(flat(w1.fwd), flat(d)).toFixed(0)} deg off)`); else console.log('  hold test: she was blocked at the end, not counted'); }
  // a short sidestep does not swing the view: tap D for 0.25 s from the usual view
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(4800);
  const t0 = num(await state(), 'yaw');
  await S.page.keyboard.down('ArrowRight'); await sleep(250); await S.page.keyboard.up('ArrowRight'); await sleep(1200);
  const t1 = num(await state(), 'yaw');
  check(Math.abs(ang(t1 - t0)) < 6, `a small sidestep does not swing the view (yaw ${t0} -> ${t1})`);
  // the click walk: she walks to a far spot; the lens is behind her at the end
  const a0 = await herPos(); await send('WorldGame', 'TestHub', 'walk:' + (a0.x + 12) + ':' + (a0.z + 4));
  let prev = null; const ps = [];
  for (let i = 0; i < 40; i++) { await sleep(400); const sm = await sample(); if (sm) { ps.push(sm); if (prev && dist2(sm.her, prev) < 0.02) break; prev = sm.her; } }
  if (ps.length > 6) { const n = ps.length, a = ps[Math.max(0, n - 8)], b = ps[n - 3]; const d = { x: b.her.x - a.her.x, z: b.her.z - a.her.z }; if (Math.hypot(d.x, d.z) > 1.5) check(angBetween(flat(ps[n - 1].fwd), flat(d)) < 50, `after a click walk the lens is behind her (${angBetween(flat(ps[n - 1].fwd), flat(d)).toFixed(0)} deg off)`); }
  // widest zoom fps in the town on the GPU
  await send('Cam360Hook', 'Cmd', 'set:0:0:99'); await sleep(3000);
  const f = await frames(8); const sx = await state();
  console.log(`  widest zoom ${num(sx, 'zoom')} (${num(sx, 'dist')} m, limit ${num(sx, 'wide')}): ${f.fps ? f.fps.toFixed(1) : '?'} fps, worst ${f.worst.toFixed(0)} ms`);
  if (gpu) check(f.fps === null || f.fps >= 30, `town widest zoom fps ${f.fps ? f.fps.toFixed(1) : '?'} (30 floor)`);
}
async function streetSetup(venue) {
  return async p => {
    const wantG = await wait(new RegExp('^WT_STREET125 gate venue=' + venue + ' side=venue '), 60000);
    if (wantG < 0) return false;
    await sleep(1500);
    const m = S.lines.length; await send('WorldGame', 'TestStreet125', 'in');
    return (await wait(new RegExp('^WT_WORLD_ARRIVED place=' + venue + ' interior=street125_' + venue), 90000, m)) >= 0;
  };
}
async function followRun() {
  const want = x => placesOpt.includes(x);
  // CAM360H: town legs 5 s like every other place (were 2.5 s). By the design (wait 0.9 s, 1.2 s toward the lens, then an eased turn capped at 100 deg/s) a 90 deg corner needs
  // about 1.8 s and a 180 deg one about 3.0 s to come within the 40 deg limit (Cam360Follow maths; t_g2l: D ended mid-swing at yaw 69.8 of 90, S at 143 of 261). The old 2.5 s leg
  // was only ever judged when it ended blocked or hemmed; with the view no longer swinging while she stands, the legs run in the open and the short leg measured the timer, not the camera.
  if (want('hub')) await followPlace('town', '?wt_test=1&wt_goto=hub&cam360=on', 'Hub12', null, { extra: townExtras, minVerified: 2, seconds: 5, esc: true, setup: async () => { await walkTo(10, -8, 40000); const q = await herPos(); console.log('  town start at ' + (q ? q.x.toFixed(1) + ',' + q.z.toFixed(1) : '?')); return true; } });
  if (want('streets')) for (const v of opt('--streets', 'coffee,records,rooftop,arena').split(',')) await followPlace('street_' + v, `?wt_test=1&wt_goto=${v}&cam360=on`, 'Street125_' + v, await streetSetup(v), { minVerified: 2 });
  if (want('home')) await followPlace('home', '?wt_test=1&wt_goto=home12&cam360=on', 'Home12', null, { minVerified: 1, seconds: 6, esc: true, room: true });
  if (want('shops')) for (const sh of opt('--shops', 'boutique12,furniture12,music12,pets12').split(',')) await followPlace('shop_' + sh, `?wt_test=1&wt_goto=${sh}&cam360=on`, 'Interior12_' + ({ boutique12: 'Boutique', furniture12: 'Furniture', music12: 'Music', pets12: 'Pets' })[sh], null, { minVerified: 1, seconds: 6, esc: true, room: true });
  if (want('brass')) await followPlace('brasswick', '?wt_test=1&wt_goto=hub&cam360=on', 'Steam15|DontDestroyOnLoad', async p => {
    await sleep(2500);
    const m = S.lines.length; await send('Steam15', 'Go', 'enter');
    const i = await wait(/^S15_READY|^S15_FAIL/, 240000, m);
    const ok = i >= 0 && /^S15_READY/.test(S.lines[i]);
    if (ok) { const r = S.lines.find(l => /^WT_CAM360_RUNTIME/.test(l)); check(!!r, 'Brasswick: the map is made when she walks in: ' + (r || 'no WT_CAM360_RUNTIME line')); if (r) { console.log('  ' + r); check(/ mask=1 /.test(r), 'Brasswick: the walk mask was there when the map was made (big hollow things are taken from it)'); } }
    return ok;
  }, { minVerified: 2, seconds: 5 });
  // free mode: orbit only, no automatic swing
  if (want('free')) {
    console.log('== free mode: no swing');
    const p = await open('?wt_test=1&wt_goto=hub&cam360=free' + opt('--urlextra', ''), 'free'); bind(p);
    try {
      check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'free: the game is ready');
      await p.page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(3000);
      const y0 = num(await state(), 'yaw');
      await p.page.keyboard.down('ArrowRight'); await sleep(3500); await p.page.keyboard.up('ArrowRight'); await sleep(500);
      const y1 = num(await state(), 'yaw');
      check(Math.abs(ang(y1 - y0)) < 3, `free mode: the lens does not swing by itself (yaw ${y0} -> ${y1})`);
    } finally { await p.ctx.close(); }
  }
}

if (opt('--mode', '') === 'follow') { await followRun(); }
else if (venueIds) { await venueRun(); }
else if (opt('--mode', '') === 'settings') { if (opt('--expect', '') === 'off') await settingsOffRun(); else await settingsRun(); }
else if (opt('--mode', '') === 'hint') { await hintRun(); }
else if (opt('--mode', '') === 'saved') { await savedRun(); }
else if (opt('--mode', '') === 'pick') {
  const p = await open('?wt_test=1&wt_goto=hub&cam360=on' + opt('--urlextra', ''), 'pick'); bind(p);
  check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
  await sleep(3000);
  await send('Cam360Hook', 'Cmd', 'set:270:0:99'); await sleep(2500);
  const st = await state(); const k = W / num(st, 'sw');
  for (const q of opt('--pick', '695:545').split(',')) {
    const [cx2, cy2] = q.split(':').map(Number);
    const m = S.lines.length; await send('Cam360Hook', 'Cmd', `pick:${cx2 / k}:${num(st, 'sh') - cy2 / k}`); await sleep(1500);
    console.log(`pick ${q}:`); for (const l of S.lines.slice(m)) if (/^WT_CAM360_PICK/.test(l)) console.log('  ' + l.slice(0, 400));
  }
  if (vshots) { fs.mkdirSync(vshots, { recursive: true }); await p.page.screenshot({ path: path.join(vshots, 'pick_view.png') }); }
}
if (venueIds || opt('--mode', '')) {
  await browser.close();
  if (known.length) console.log(`\n${known.length} KNOWN`);
  console.log(fails.length ? `\n${fails.length} FAILED:\n - ${fails.join('\n - ')}` : '\nAll checks passed.');
  process.exit(fails.length ? 1 : 0);
}

// ---------------------------------------------------------------- open
const p0 = await open('?wt_test=1&wt_goto=hub&cam360=on&wt_subjects=1&wt_subj_kinds=1' + opt('--urlextra', ''), 'main');
bind(p0);
const page = p0.page;
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready (cam360=on)');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000)) >= 0, 'she is on the hub');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1500);
let st = await state();
check(!!st && num(st, 'active') === 1, `the orbit camera is on in the town (${st ? st.slice(0, 160) : 'no state line'})`);
if (!st) { console.log('no Cam360Hook: the build has no cam360 set'); await browser.close(); world.close && world.close(); process.exit(1); }
console.log(`zoom range ${num(st, 'zmin')}..${num(st, 'zmax')}, she is ${num(st, 'frac')} of the screen high at the usual view`);
const camshots = opt('--camshots', '');
const reach = opt('--reach', '');   // CAM360C: x:z list, e.g. 4.3:47.8,10:30 = where she ends up when told to walk there (can she reach the Verify bad spot?)
if (reach) { for (const q of reach.split(',')) { const [rx, rz] = q.split(':'); const p = await walkTo(+rx, +rz, 60000); console.log(`  REACH target ${rx},${rz}: she ends at ${p ? p.x.toFixed(1) + ',' + p.z.toFixed(1) : '?'}`); } await browser.close(); process.exit(0); }
const scan = opt('--fpsscan', '');   // CAM360C: e.g. 12,16,20,26 = fps at each widest-lens radius (m), then exit; use with --urlextra '&wt_gfx=lite'
if (scan) {
  console.log('gfx line: ' + (last(/^WT_GFX_QUALITY/) || 'none'));
  for (const r of scan.split(',')) {
    await send('Cam360Hook', 'Cmd', `wideR:${r}`); await send('Cam360Hook', 'Cmd', 'set:0:0:99'); await sleep(3000);
    const fx = await frames(8); const sx = await state();
    console.log(`  FPSSCAN radius ${r} m (zoom ${num(sx, 'zoom')}, dist ${num(sx, 'dist')} m): ${fx.fps ? fx.fps.toFixed(1) : '?'} fps, worst ${fx.worst.toFixed(0)} ms`);
  }
  await browser.close(); process.exit(0);
}
if (camshots) {
  fs.mkdirSync(camshots, { recursive: true });
  console.log('shots: four sides, close and wide');
  for (const [d, yaw] of [['s', 0], ['w', 90], ['n', 180], ['e', 270]])
    for (const [z, zz] of [['close', 0.01], ['wide', 99]]) {
      await send('Cam360Hook', 'Cmd', `set:${yaw}:0:${zz}`); await sleep(2200);
      await page.screenshot({ path: path.join(camshots, `17_cam360_town_${d}_${z}${opt('--camsuffix', '')}.png`) });
    }
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
}
const edgeshots = opt('--edgeshots', '');
if (edgeshots) {
  // box 2: the town from its four corners, widest zoom, looking inward and outward (--corner R = how far out to walk, default 60)
  fs.mkdirSync(edgeshots, { recursive: true });
  const R = +opt('--corner', '60');
  const corners = opt('--corners', '') ? opt('--corners').split(',').map(c => { const [n, x, z, a, b] = c.split(':'); return [n, +x, +z, +a, +b]; }) : [['sw', -R, -R, 45, 225], ['se', R, -R, 315, 135], ['ne', R, R, 225, 45], ['nw', -R, R, 135, 315]];
  const pOut = +opt('--pout', '-30');
  for (const [n, x, z, yin, yout] of corners) {
    const p = await walkTo(x, z, 60000);
    console.log(`corner ${n}: target ${x},${z}, reached ${p ? p.x + ',' + p.z : '?'}`);
    for (const [k, yaw] of [['in', yin], ['out', yout]]) {
      await send('Cam360Hook', 'Cmd', `set:${yaw}:${k === 'out' ? pOut : 0}:99`); await sleep(2200);
      await page.screenshot({ path: path.join(edgeshots, `17_cam360_edge_${n}_${k}.png`) });
    }
  }
  await browser.close(); world.close && world.close(); process.exit(0);
}
const cx = W / 2, cy = H / 2;
const shot = async name => page.screenshot({ path: path.join(shots, name) });
// CAM360H: a section starts with her free to walk: the game's own mode (WT_HUB_WHERE mode=) is read and a card left open by the section before is closed with Escape (logged).
// t_g2all: after the card section every W-walk "moved 0.0 m": the keys went to a card, not to her, so the walk checks measured the card, not the camera.
const modeNow = async () => { const mk = S.lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 3000, mk); const m = i >= 0 && / mode=(\w+)/.exec(S.lines[i]); return m ? m[1] : '?'; };
const freeUp = async (tag) => { for (let i = 0; i < 4; i++) { const m = await modeNow(); if (m === 'Free') { if (i) console.log(`  ${tag}: free after ${i} Escape`); return true; } console.log(`  ${tag}: mode=${m}, pressing Escape`); await page.keyboard.press('Escape'); await sleep(700); } return (await modeNow()) === 'Free'; };
const wtSince = (mk) => S.lines.slice(mk).filter(l => /^WT_/.test(l) && !/^WT_CAM360 state|^WT_WORLD_POS|^WT_HUB_WHERE|^WT_CAM12/.test(l)).map(l => l.slice(0, 140));
const holdKey = async (k, ms) => { await page.keyboard.down(k); await sleep(ms); await page.keyboard.up(k); };

if (only.includes('input')) {
  console.log('orbit and zoom by mouse');
  const y0 = num(st, 'yaw'), z0 = num(st, 'zoom');
  await page.mouse.move(cx, cy); await page.mouse.down({ button: 'right' });
  for (let i = 1; i <= 10; i++) { await page.mouse.move(cx + i * 20, cy); await sleep(30); }
  await page.mouse.up({ button: 'right' });
  st = await settle();
  check(Math.abs(num(st, 'yaw') - y0) > 20, `right-drag turns the view (yaw ${y0} -> ${num(st, 'yaw')})`);
  await page.mouse.move(cx, cy - 120); await page.mouse.down({ button: 'right' });
  for (let i = 1; i <= 8; i++) { await page.mouse.move(cx, cy - 120 + i * 15); await sleep(30); }
  await page.mouse.up({ button: 'right' });
  st = await settle();
  check(Math.abs(num(st, 'pitch')) > 3, `dragging up or down tilts it (pitch ${num(st, 'pitch')})`);
  await page.mouse.move(cx, cy); await page.mouse.wheel(0, -360); st = await settle(1200);
  const zIn = num(st, 'zoom');
  check(zIn < z0 - 0.05, `the wheel zooms in (zoom ${z0} -> ${zIn})`);
  for (let i = 0; i < 6; i++) { await page.mouse.wheel(0, 600); await sleep(120); } st = await settle(1500);
  check(num(st, 'zoom') > zIn + 0.5, `the wheel zooms out (zoom ${num(st, 'zoom')})`);
  await page.mouse.down({ button: 'middle' }); await page.mouse.up({ button: 'middle' }); st = await settle(1800);
  check(Math.abs(ang(num(st, 'yaw'))) < 2 && Math.abs(num(st, 'pitch')) < 2 && Math.abs(num(st, 'zoom') - 1) < 0.05, `a middle click resets the view (yaw ${num(st, 'yaw')} zoom ${num(st, 'zoom')})`);
  console.log('orbit and zoom by keyboard');
  let y1 = num(st, 'yaw');
  await holdKey('KeyZ', 600); st = await settle(); const yz = num(st, 'yaw'); check(Math.abs(yz - y1) > 20, `Z turns the view (${y1} -> ${yz})`);
  await holdKey('KeyC', 600); st = await settle(); const yc = num(st, 'yaw'); check(yc - yz < -20 || Math.abs(yc - yz) > 20, `C turns it back the other way (${yz} -> ${yc})`);
  await holdKey('Comma', 600); st = await settle(); const ycm = num(st, 'yaw'); check(Math.abs(ycm - yc) > 20, `comma turns the view (${yc} -> ${ycm})`);
  await holdKey('Period', 600); st = await settle(); const ypd = num(st, 'yaw'); check(Math.abs(ypd - ycm) > 20, `period turns the view (${ycm} -> ${ypd})`);
  const zk0 = num(st, 'zoom');
  await holdKey('Equal', 700); st = await settle(); const zk1 = num(st, 'zoom'); check(zk1 < zk0 - 0.05, `+ zooms in (${zk0} -> ${zk1})`);
  await holdKey('Minus', 1200); st = await settle(); check(num(st, 'zoom') > zk1 + 0.05, `- zooms out (${zk1} -> ${num(st, 'zoom')})`);
  await page.keyboard.press('KeyR'); st = await settle(1800);
  check(Math.abs(ang(num(st, 'yaw'))) < 2 && Math.abs(num(st, 'zoom') - 1) < 0.05, `R resets the view (yaw ${num(st, 'yaw')} zoom ${num(st, 'zoom')})`);
  await holdKey('KeyZ', 500); await page.keyboard.press('Home'); st = await settle(1800);
  check(Math.abs(ang(num(st, 'yaw'))) < 2, `Home resets the view (yaw ${num(st, 'yaw')})`);
  // the closest zoom: she is about half the screen high
  await send('Cam360Hook', 'Cmd', 'close'); st = await settle(1500);
  check(num(st, 'frac') > 0.42 && num(st, 'frac') < 0.58, `at the closest zoom she is about half the screen high (${num(st, 'frac')})`);
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
}

let spots = [];
if (only.includes('sweep') || only.includes('walk') || only.includes('panel')) {
  const here0 = await herPos();
  spots.push(here0);
  const tl = last(/^WT_HUB_TARGETS/);
  if (tl) for (const m of tl.matchAll(/ \w+=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+)/g)) { if (spots.length < 3) spots.push({ x: +m[3], z: +m[4] }); }
}
if (only.includes('sweep')) {
  console.log('36 angles x 3 zooms x 2 tilts at ' + spots.length + ' spots: the lens is never inside geometry');
  for (let s = 0; s < spots.length; s++) {
    if (s > 0) await walkTo(spots[s].x, spots[s].z);
    for (const kind of ['sweep', 'sweep:low']) {
      const mark = S.lines.length;
      await send('Cam360Hook', 'Cmd', kind);
      const di = await wait(/^WT_CAM360_SWEEP_DONE/, 120000, mark);
      const dl = di >= 0 ? S.lines[di] : null;
      check(!!dl && num(dl, 'n') === 108, `spot ${s} ${kind}: 108 views measured (${dl})`);
      check(!!dl && num(dl, 'inside') === 0 && num(dl, 'minClear') >= 0, `spot ${s} ${kind}: no lens inside a solid voxel (clearance -1 inside, 0 within 30 cm, 1 clear: smallest ${dl ? num(dl, 'minClear') : '?'}, inside ${dl ? num(dl, 'inside') : '?'} of 108)`);
    }
  }
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
}

if (only.includes('walk')) {
  console.log('click-to-walk and the keys at 4 angles');
  for (const yaw of [0, 90, 180, 270]) {
    await send('Cam360Hook', 'Cmd', `set:${yaw}:0:1`);
    await sleep(1200);
    st = await state();
    const sp = scr(st), sw = num(st, 'sw'), sh = num(st, 'sh');
    const k = W / sw;   // canvas css px per unity px
    const px = sp.x * k, py = (sh - sp.y) * k;   // her feet, browser coordinates (y down)
    const before = await herPos();
    const fwd = vec(st, 'fwd');
    const fl = Math.hypot(fwd.x, fwd.z) || 1, f = { x: fwd.x / fl, z: fwd.z / fl }, r = { x: f.z, z: -f.x };
    let moved = 0, toRight = 0, tried = [];
    for (const dx of [170, -170]) {
      const tx = Math.max(60, Math.min(W - 60, px + dx)), ty = Math.max(60, Math.min(H - 60, py + 25));
      const b0 = await herPos();
      await page.mouse.move(tx, ty); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up();
      await sleep(2600);
      const a0 = await herPos();
      const mv = { x: a0.x - b0.x, z: a0.z - b0.z };
      moved = Math.hypot(mv.x, mv.z); toRight = (mv.x * r.x + mv.z * r.z) * Math.sign(dx);
      tried.push(`${dx > 0 ? 'right' : 'left'} ${moved.toFixed(1)} m, ${toRight.toFixed(1)} m toward the click`);
      if (moved > 0.5) break;
    }
    check(moved > 0.5 && toRight > 0.5 * moved, `yaw ${yaw}: a click on the ground walks her toward it (${tried.join('; ')})`);
  }
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
}

if (only.includes('panel')) {
  console.log('a card opened and closed: a view she set by hand comes back; a view the follow made comes back behind her');
  // walk to the science lab front if the page has the subject desk; otherwise to the first door card
  const lots = {};
  for (const m of (last(/^WT_SUBJ_LOTS/) || '').matchAll(/ (\w+)=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(\w+)/g)) lots[m[1]] = { sx: +m[4], sz: +m[5] };
  const tr = async (tag, n) => { for (let i = 0; i < n; i++) { await sleep(300); const t = await state(); if (t && opt('--trace', '')) console.log(`    ${tag} yaw=${num(t, 'yaw')} zoom=${num(t, 'zoom')} ` + ((t.match(/fs=\S+/) || [''])[0]) + ' ' + ((t.match(/her=\S+/) || [''])[0]) + ' ' + ((t.match(/face=\S+/) || [''])[0])); } };
  const openCard = async () => { const mk = S.lines.length; await page.keyboard.press('KeyE'); await sleep(900); return (await wait(/^WT_SUBJ_TALK subject=science open=true/, 3000, mk)) >= 0; };   // CAM360H: only a line after this press counts
  // A: she turned the view by hand (Z), then a card opens and closes: the very same view is back
  if (lots.science) { await walkTo(lots.science.sx, lots.science.sz); await sleep(800); }
  await send('Cam360Hook', 'Cmd', 'hand:140:12:0.8'); await tr('A1', 6);
  let a = await state();
  const opened = lots.science ? await openCard() : false;
  const mid = await state();
  console.log(`  card ${opened ? 'open' : 'not opened (no subject desk on this page)'}; cam during ${mid ? mid.slice(mid.indexOf(' cam=')).slice(0, 60) : '?'}`);
  await page.keyboard.press('Escape'); await tr('A2', 9);
  let b = await state();
  check(Math.abs(ang(num(b, 'yaw') - num(a, 'yaw'))) < 3 && Math.abs(num(b, 'zoom') - num(a, 'zoom')) < 0.05 && Math.abs(num(b, 'pitch') - num(a, 'pitch')) < 3, `after the card closes her chosen view is back (yaw ${num(a, 'yaw')} -> ${num(b, 'yaw')}, zoom ${num(a, 'zoom')} -> ${num(b, 'zoom')})`);
  // B: she was only being followed: she walks away from the lab and back to it (the view swings behind her), the card opens and closes: the lens is behind her again, the way she faces
  console.log(`  after A: mode=${await modeNow()}`); await freeUp('panel B');
  const mkB = S.lines.length;
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(800);
  // CAM360H: away = the open plaza where she arrives (reachable for sure); the old spot (lab + 6, -6) never moved her (t_h1all B1: 15.77,18.94 before and after), so B never had a followed view
  { const p0 = await herPos(); await walkTo(-3.13, 5.38, 40000); const p1 = await herPos(); console.log(`  B: walked away ${p0 && p1 ? Math.hypot(p1.x - p0.x, p1.z - p0.z).toFixed(1) : '?'} m`); }
  await sleep(500);
  if (lots.science) { await walkTo(lots.science.sx, lots.science.sz); await sleep(800); }
  a = await state(); await tr('B1', 3);
  const opened2 = lots.science ? await openCard() : false;
  await page.keyboard.press('Escape'); await tr('B2', 9);
  b = await state();
  const fv = vec(b, 'face'); const faceYaw = Math.atan2(fv.x, fv.z) * 180 / Math.PI;
  console.log(`  B: opened=${opened2} mode=${await modeNow()} lines: ${wtSince(mkB).join(' | ').slice(0, 600)}`);
  if (opened2) check(Math.abs(ang(num(b, 'yaw') - faceYaw)) < 30, `after the card closes a followed view is behind her again (yaw ${num(a, 'yaw')} -> ${num(b, 'yaw')}, she faces ${faceYaw.toFixed(0)}; the town lens is south of her at yaw 0)`);
  else check(false, 'panel B: the science card did not open the second time, so the followed-view rule was not measured');   // CAM360H: not measured is a failure
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
}

if (only.includes('fps')) {
  console.log('fps at the widest zoom');
  if (spots.length) { await walkTo(spots[0].x, spots[0].z); await sleep(800); }
  for (const [zz, pp] of [[1, 0], [2, 0], [3.2, 0], [99, -40], [99, 40]]) {
    await send('Cam360Hook', 'Cmd', `set:0:${pp}:${zz}`); await sleep(2500);
    const fx = await frames(5); const sx = await state();
    console.log(`  zoom ${num(sx, 'zoom')} pitch ${pp} (${num(sx, 'dist')} m, hidden ${num(sx, 'hidden')}): ${fx.fps ? fx.fps.toFixed(1) : '?'} fps, worst ${fx.worst.toFixed(0)} ms`);
  }
  await send('Cam360Hook', 'Cmd', 'set:0:0:99'); await sleep(2500);
  const f = await frames(8);
  st = await state();
  console.log(`  widest zoom ${num(st, 'zoom')} (${num(st, 'dist')} m): ${f.fps ? f.fps.toFixed(1) : '?'} fps, worst frame ${f.worst.toFixed(0)} ms`);
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(1500);
  const f1 = await frames(6);
  console.log(`  usual view: ${f1.fps ? f1.fps.toFixed(1) : '?'} fps, worst frame ${f1.worst.toFixed(0)} ms`);
  if (gpu) check(f.fps === null || f.fps >= 30, `widest zoom fps ${f.fps ? f.fps.toFixed(1) : '?'} (30 floor with the GPU; the usual view runs 50 to 57)`);
  check(f.worst < 250, `widest zoom: worst frame ${f.worst.toFixed(0)} ms`);
}

if (only.includes('walk')) {
  // CAM360D: the W-walk checks run last (while the PlayerController line waits for the owner the walk keys can carry her through a shop door, which spoiled the checks after them)
  console.log('the keys at 4 angles (the owner\'s PlayerController line is in)');
  check(await freeUp('walk'), 'W-walks: she is free to walk (no card open) before the checks');
  for (const yaw of [0, 90, 180, 270]) {
    await send('Cam360Hook', 'Cmd', `set:${yaw}:0:1`); await sleep(1200);
    st = await state(); const fwd = vec(st, 'fwd'); const fl = Math.hypot(fwd.x, fwd.z) || 1, f = { x: fwd.x / fl, z: fwd.z / fl };
    // the keys: W goes away from the lens
    const b2 = await herPos();
    await holdKey('KeyW', 900);
    await sleep(300);
    const a2 = await herPos();
    const m2 = { x: a2.x - b2.x, z: a2.z - b2.z };
    const away = m2.x * f.x + m2.z * f.z;
    // the view may drift with the (disabled) keys: only walk keys, no camera input; compare with the view at the start of this step
    check(Math.hypot(m2.x, m2.z) > 0.8 && away > 0.6 * Math.hypot(m2.x, m2.z), `yaw ${yaw}: W walks away from the lens (moved ${Math.hypot(m2.x, m2.z).toFixed(1)} m, ${away.toFixed(1)} m along the view)`);
  }
  await send('Cam360Hook', 'Cmd', 'reset'); await sleep(800);
}

check(p0.errs.length === 0, `no console errors on the main page (${p0.errs.slice(0, 3).join(' | ').slice(0, 300)})`);
await p0.ctx.close();

if (only.includes('oldsave')) {
  console.log('an old save loads with the new camera on');
  const p1 = await open('?wt_test=1&cam360=on', 'oldsave');
  bind(p1);
  check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the real old save (v1) opens with cam360=on');
  await sleep(1500);
  const wl = last(/^WT_WORLD_POS/);
  check(!!wl, `the world runs (${wl ? wl.slice(0, 80) : 'no WT_WORLD_POS'})`);
  check(p1.errs.length === 0, `no console errors with the old save (${p1.errs.slice(0, 2).join(' | ').slice(0, 200)})`);
  await p1.ctx.close();
}

await browser.close();
if (known.length) console.log(`\n${known.length} KNOWN (waiting on owner, not failures):\n - ${known.join('\n - ')}`);
console.log(fails.length ? `\n${fails.length} FAILED:\n - ${fails.join('\n - ')}` : '\nAll checks passed.');
process.exit(fails.length ? 1 : 0);
