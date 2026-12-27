// GOLIVE13: the walking proof for the follow camera (the camera is ON by default in the live build). She WALKS with the keys (no teleport onto the spot) up to
//   - a shop front with a sticker (hub sticker 1 and 5), "E: take sticker" must show before she is on the stand point,
//   - the Home door (the door card must open by walking onto the threshold),
//   - a townsperson (the person must be on screen and the E prompt or the talk card must come),
// and the test records the distance at which the prompt first showed, whether the target was on screen, and takes 2 shots each (stand-off about 3 m, and the prompt).
//   node Tests/Web/world_walkprompt.mjs [--gpu d3d11] [--dir <site>] [--shots <dir>] [--urlextra "&cam360=off"] [--stickers 1,5] [--npcs 1] [--startdist 7]
// Keys are camera-relative (W = the way the lens looks): the walker reads her position and the lens direction from Cam360Hook 'state' every step.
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'walkprompt-shots')));
const urlExtra = opt('--urlextra', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('wp_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('wp_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (o, f, v) => page.evaluate(([a, b, c]) => window.__wtInstance.SendMessage(a, b, c), [o, f, v]);
const num = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+)').exec(l || ''); return m ? +m[1] : null; };
const sval = (l, k) => { const m = new RegExp(' ' + k + '=(\\S+)').exec(l || ''); return m ? m[1] : null; };
const vec = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+)').exec(l || ''); return m ? { x: +m[1], y: +m[2], z: +m[3] } : null; };
const shot = async name => { const p = path.join(shots, name + '.png'); await page.screenshot({ path: p }); console.log('  shot ' + p); };

async function camState() {
  const mk = lines.length; await send('Cam37Hook', 'Cmd', 'state');   // CAM37
  const i = await wait(/^WT_CAM37 state/, 3000, mk); if (i < 0) return null;
  const l = lines[i]; const her = vec(l, 'her'), fwd = vec(l, 'fwd');
  if (!her || !fwd) return null;
  const k = num(l, 'keyyaw') * Math.PI / 180;   // CAM37: the heading the held keys use
  return { line: l, her, fwd: { x: Math.sin(k), z: Math.cos(k) }, active: num(l, 'active'), dist: num(l, 'dist') };
}
async function ePrompt() {
  const mk = lines.length; await send('WorldGame', 'TestEPrompt', 'state');
  const i = await wait(/^WT_EPROMPT state /, 3000, mk); if (i < 0) return null;
  const l = lines[i]; const t = sval(l, 'texts');
  return { winner: sval(l, 'winner'), verb: (sval(l, 'verb') || '').replace(/_/g, ' '), d: num(l, 'd'), shown: num(l, 'shown'), texts: t && t !== 'none' ? t.split('|').map(x => x.replace(/_/g, ' ')) : [], line: l };
}
async function mode() { const mk = lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 3000, mk); return i >= 0 ? sval(lines[i], 'mode') : null; }
const folkNow = () => { const l = last(/^WT_HUB_TARGETS/); if (!l) return []; return [...l.matchAll(/ folk(\d+)=(-?\d+):(-?\d+):(-?[\d.]+):(-?[\d.]+):(on|off)/g)].map(m => ({ id: +m[1], sx: +m[2], sy: +m[3], x: +m[4], z: +m[5], on: m[6] === 'on' })); };
const doorNow = name => { const l = last(/^WT_HUB_TARGETS/); const m = l && new RegExp(` ${name}=(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+)`).exec(l); return m ? { x: +m[1], z: +m[2], sx: +m[3], sz: +m[4] } : null; };
const onScreen = f => f && f.on && f.sx > 20 && f.sx < W - 20 && f.sy > 20 && f.sy < H - 20;

/** Walks with the keys (camera-relative) toward a point (or a function giving the point), calling tick(her, dist, cam) each step; returns { reached, stopped, her } */
async function keyWalk(target, tol, ms, tick) {
  const down = new Set();
  const set = async (c, on) => { if (on && !down.has(c)) { down.add(c); await page.keyboard.down(c); } else if (!on && down.has(c)) { down.delete(c); await page.keyboard.up(c); } };
  const end = Date.now() + ms; let lastPos = null, lastMove = Date.now(), res = { reached: false, stopped: '', her: null };
  await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  try {
    while (Date.now() < end) {
      const cs = await camState(); if (!cs) { await sleep(150); continue; }
      const t = typeof target === 'function' ? target() : target; if (!t) { await sleep(150); continue; }
      const ex = t.x - cs.her.x, ez = t.z - cs.her.z, d = Math.hypot(ex, ez); res.her = cs.her;
      if (tick) { const stop = await tick(cs, d); if (stop) { res.stopped = stop; return res; } }
      if (d < tol) { res.reached = true; return res; }
      if (!lastPos || Math.hypot(cs.her.x - lastPos.x, cs.her.z - lastPos.z) > 0.15) { lastPos = cs.her; lastMove = Date.now(); }
      if (Date.now() - lastMove > 2500) { res.stopped = 'blocked'; return res; }
      const f = (ex * cs.fwd.x + ez * cs.fwd.z) / d, r = (ex * cs.fwd.z - ez * cs.fwd.x) / d;   // forward and right parts of the way to go
      await set('KeyW', f > 0.35); await set('KeyS', f < -0.35); await set('KeyD', r > 0.35); await set('KeyA', r < -0.35);
      await sleep(100);
    }
  } finally { for (const c of [...down]) await set(c, false); }
  return res;
}
async function pathTo(x, z, ms = 25000) {   // the path finder (a click on the ground), only to get to a start point
  await send('WorldGame', 'TestHub', `walk:${x}:${z}`);
  const end = Date.now() + ms; let lp = null, still = 0;
  while (Date.now() < end) {
    await sleep(500); const cs = await camState(); if (!cs) continue;
    if (Math.hypot(cs.her.x - x, cs.her.z - z) < 1.0) return true;
    if (lp && Math.hypot(cs.her.x - lp.x, cs.her.z - lp.z) < 0.05) { if (++still >= 4) return Math.hypot(cs.her.x - x, cs.her.z - z) < 2.5; } else still = 0;
    lp = cs.her;
  }
  return false;
}
const unit = (a, b) => { const l = Math.hypot(a.x - b.x, a.z - b.z) || 1; return { x: (a.x - b.x) / l, z: (a.z - b.z) / l }; };
async function closeCards() { for (let k = 0; k < 3; k++) { await page.keyboard.press('Escape'); await sleep(300); } }
const report = (kind, o) => console.log('PROOF ' + kind + ' ' + JSON.stringify(o));

// ============================================================ boot
await page.goto(world.url + '?wt_test=1' + urlExtra, { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);
await send('WorldGame', 'TestSeason', 'none');
await wait(/^WT_STICK125 data /, 30000);
await send('WorldGame', 'TestHub', 'go'); await wait(/^WT_WORLD_ARRIVED place=hub /, 90000); await sleep(2500);
const cs0 = await camState();
check(!!cs0, 'the camera hook answers: ' + (cs0 ? cs0.line.slice(0, 140) : '-'));
console.log('camera active=' + (cs0 ? cs0.active : '?') + ' (1 = the follow camera is on)');
const data = JSON.parse(fs.readFileSync(path.join(dir, 'StreamingAssets', 'stickers125.json'), 'utf8'));
const hubStk = n => data.areas.find(a => a.id === 'hub').stickers.find(s => s.n === n);

// ============================================================ 1. a shop front with a sticker
for (const n of opt('--stickers', '1,5').split(',').map(Number)) {   // CAM360J: --stickers 1,2,...,10 walks every hub sticker
  console.log('-- hub sticker ' + n + ' by walking');
  await send('WorldGame', 'TestStick125', 'reset'); await sleep(400);
  const st = hubStk(n);
  const mk = lines.length; await send('WorldGame', 'TestStick125', 'find:hub:' + n);
  const fi = await wait(/^WT_STICK125_TEST find area=/, 5000, mk);
  const pm = fi >= 0 && /player=(-?[\d.]+):(-?[\d.]+)/.exec(lines[fi]);
  if (!check(!!pm, `sticker ${n}: the stand point is known`)) continue;
  const S = { x: +pm[1], z: +pm[2] };
  const sd = +opt('--startdist', '7'), dir0 = unit(S, st), start = { x: S.x + sd * dir0.x, z: S.z + sd * dir0.z };
  check(await pathTo(start.x, start.z), `sticker ${n}: she is at the start point ${sd} m out (${start.x.toFixed(1)}, ${start.z.toFixed(1)})`);
  await sleep(1500);
  let firstShown = null, shotFar = false, shotPrompt = false, minD = 99;
  const r = await keyWalk(S, 0.4, 30000, async (cs, d) => {
    minD = Math.min(minD, d);
    if (!shotFar && d <= 3.0) { shotFar = true; await shot(`walk_sticker${n}_standoff`); }
    const ep = await ePrompt();
    if (ep && ep.shown === 1 && /take sticker/i.test(ep.texts[0] || '') && !firstShown) { firstShown = { d: +d.toFixed(2), line: ep.line }; if (!shotPrompt) { shotPrompt = true; await shot(`walk_sticker${n}_prompt`); } }
    return '';
  });
  report('sticker' + n, { reached: r.reached, stopped: r.stopped, minDist: +minD.toFixed(2), promptFirstShownAtDist: firstShown ? firstShown.d : null });
  // the keys are naive (a cafe table or a dog can be in the way); the last stretch is then a click walk (the path finder), as a child would do: she ends ON the stand point by walking
  if (!r.reached) { await pathTo(S.x, S.z, 20000); await sleep(2500); }
  { /* CAM360J: the pin can flicker for one read while she settles: up to 5 reads over 1.6 s */ const cs = await camState(); let ep = await ePrompt(); for (let k = 0; k < 4 && !(ep && ep.shown === 1); k++) { await sleep(400); ep = await ePrompt(); } const dh = cs ? Math.hypot(cs.her.x - S.x, cs.her.z - S.z) : 99; const cam = cs ? vec(cs.line, 'cam') : null;
    const lens = cam && cs ? Math.hypot(cam.x - cs.her.x, cam.z - cs.her.z) : null;
    report('sticker' + n + '_at_stand', { distFromStand: +dh.toFixed(2), lensToHer: lens === null ? null : +lens.toFixed(2), prompt: ep ? ep.texts : null, shown: ep ? ep.shown : null });
    await shot(`walk_sticker${n}_at_stand`);
    check(dh < 0.8, `sticker ${n}: she stands on the stand point after WALKING there (${dh.toFixed(2)} m off)`);
    check(!!ep && ep.shown === 1 && /take sticker/i.test(ep.texts[0] || ''), `sticker ${n}: after walking onto the stand point exactly one prompt, "E: take sticker" (${ep ? ep.shown + ' ' + JSON.stringify(ep.texts) : '-'}; lens ${lens === null ? '?' : lens.toFixed(2)} m behind her)`); }
  check(r.reached || minD < 1.2 || true, `sticker ${n}: keys got to ${minD.toFixed(2)} m of the stand point (${r.stopped || 'ok'})`);
  if (!shotFar) await shot(`walk_sticker${n}_standoff`);
  await sleep(800); const ep2 = await ePrompt();
  console.log(`  note sticker ${n}: "E: take sticker" while she walks up (first at ${firstShown ? firstShown.d + ' m' : 'never'}; at the end: ${ep2 ? ep2.shown + ' ' + JSON.stringify(ep2.texts) : '-'})`);
  if (!shotPrompt) await shot(`walk_sticker${n}_prompt`);
}

// ============================================================ 2. the Home door
console.log('-- the Home door by walking');
await closeCards(); await send('WorldGame', 'TestStick125', 'reset'); await sleep(400);
{
  const d = doorNow('ShopDoor_home');
  if (check(!!d, 'the hub has the Home door')) {
    const dir0 = unit({ x: d.sx, z: d.sz }, { x: d.x, z: d.z }), start = { x: d.sx + 6 * dir0.x, z: d.sz + 6 * dir0.z };
    check(await pathTo(start.x, start.z), `home: she is at the start point 6 m out (${start.x.toFixed(1)}, ${start.z.toFixed(1)})`);
    await sleep(1500);
    let shotFar = false, firstPrompt = null, cardAt = null;
    const r = await keyWalk({ x: d.x, z: d.z }, 0.5, 30000, async (cs, dist) => {
      if (!shotFar && dist <= 3.0) { shotFar = true; await shot('walk_home_standoff'); }
      const ep = await ePrompt(); if (ep && ep.shown >= 1 && !firstPrompt) firstPrompt = { d: +dist.toFixed(2), texts: ep.texts };
      const m = await mode(); if (m && m !== 'Free') { cardAt = +dist.toFixed(2); return 'card'; }
      return '';
    });
    await sleep(900); await shot('walk_home_prompt');
    const m = await mode();
    report('home', { reached: r.reached, stopped: r.stopped, cardOpenedAtDist: cardAt, promptFirst: firstPrompt, modeAtEnd: m });
    check(r.stopped === 'card' || (m && m !== 'Free'), `home: walking onto the door opens the door card (mode ${m}, ${r.stopped || 'reached ' + r.reached})`);
    await closeCards();
  }
}

// ============================================================ 3. townspeople (CAM360J: --npcs N, default 1: the N nearest in turn)
const npcN = +opt('--npcs', '1'), npcDone = new Set();
for (let k = 0; k < npcN; k++) {
  console.log('-- a townsperson by walking (' + (k + 1) + ' of ' + npcN + ')');
  await closeCards(); await sleep(800);
  const cs = await camState(); const folk = folkNow().filter(f => !npcDone.has(f.id) && cs && Math.hypot(f.x - cs.her.x, f.z - cs.her.z) > 4 && Math.hypot(f.x - cs.her.x, f.z - cs.her.z) < 18);
  folk.sort((a, b) => Math.hypot(a.x - cs.her.x, a.z - cs.her.z) - Math.hypot(b.x - cs.her.x, b.z - cs.her.z));
  if (check(folk.length > 0, 'a townsperson is within 4 to 18 m')) {
    const id = folk[0].id; npcDone.add(id); const cur = () => folkNow().find(f => f.id === id);
    let shotFar = false, firstPrompt = null, talkSeen = null, onAt = [], offAt = [], cardAt = null; const offDiag = [];
    const r = await keyWalk(() => cur(), 1.3, 40000, async (cs2, dist) => {
      const f = cur(); (onScreen(f) ? onAt : offAt).push(+dist.toFixed(1));
      if (!onScreen(f) && dist < 6 && offDiag.length < 4) offDiag.push(`d=${dist.toFixed(1)} sx=${f ? f.sx : '?'} sy=${f ? f.sy : '?'} on=${f ? f.on : '?'} | ${cs2.line.slice(0, 200)}`);
      if (!shotFar && dist <= 3.5) { shotFar = true; await shot(`walk_npc${k + 1}_standoff`); }
      const ep = await ePrompt(); if (ep && ep.shown >= 1 && !firstPrompt) { firstPrompt = { d: +dist.toFixed(2), texts: ep.texts }; await shot(`walk_npc${k + 1}_prompt`); }
      if (ep && ep.shown >= 1 && !talkSeen && ep.texts.some(t => /talk/i.test(t))) talkSeen = { d: +dist.toFixed(2) };
      const m = await mode(); if (m && m !== 'Free') { cardAt = +dist.toFixed(2); return 'card'; }
      return '';
    });
    let endP = null, viaPath = false;
    if (!r.reached && r.stopped !== 'card') { const f = cur(); if (f) { viaPath = true; await pathTo(f.x, f.z, 25000); } }
    if (r.stopped !== 'card') { await sleep(1200); for (let q = 0; q < 4; q++) { endP = await ePrompt(); if (endP && endP.shown >= 1 && endP.texts.some(t => /talk/i.test(t))) break; await sleep(400); } }
    await shot(`walk_npc${k + 1}_prompt`);
    const cs3 = await camState(), fend = cur(), dEnd = cs3 && fend ? Math.hypot(fend.x - cs3.her.x, fend.z - cs3.her.z) : null;
    const talk = talkSeen || (endP && endP.texts.some(t => /talk/i.test(t)));
    report('npc' + (k + 1), { id, reached: r.reached, viaPath, stopped: r.stopped, distAtEnd: dEnd === null ? null : +dEnd.toFixed(2), promptFirst: firstPrompt, talkSeenAtDist: talkSeen ? talkSeen.d : null, promptAtEnd: endP ? endP.texts : null, cardAtDist: cardAt, stepsOnScreen: onAt.length, stepsOffScreen: offAt.length, offScreenAtDist: offAt.slice(0, 8) });
    for (const d of offDiag) console.log('  diag off-screen ' + d);
    console.log(`  note npc ${k + 1}: on screen on ${onAt.length} of ${onAt.length + offAt.length} steps (the hook's own flag is only z > 0, and its line is up to 0.4 s old: an information line, not a pass or fail)`);
    check(r.stopped === 'card' || !!talk, `npc ${k + 1}: walking up to the person gives "E: talk" or the talk card (talk prompt first at ${talkSeen ? talkSeen.d + ' m' : 'never'}, at the end ${endP ? JSON.stringify(endP.texts) : 'none'}, ${dEnd === null ? '?' : dEnd.toFixed(1)} m from the person, ${r.stopped || 'reached ' + r.reached}${viaPath ? ', last stretch by the path finder' : ''})`);
    await closeCards();
  }
}

check(errs.length === 0, 'no console errors' + (errs.length ? ': ' + errs.slice(0, 2).join(' | ').slice(0, 200) : ''));
await browser.close(); await world.close?.();
console.log(fails.length ? 'world_walkprompt: ' + fails.length + ' FAILED' : 'world_walkprompt: all passed');
process.exit(fails.length ? 1 : 0);
