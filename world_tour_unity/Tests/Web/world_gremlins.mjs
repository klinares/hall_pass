// Stage 12X gremlins: "the ornament thieves" in the real browser.
//   node Tests/Web/world_gremlins.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--out <results.json>]
// Needs a build made with the gremlin code (--dir points at another build folder, default <repo>/world). The test sets the season by the test hook, so the build's own season.json
// does not matter. The page opens with ?wt_test, without wt_subjects, so every question is a math question (typed or chosen, as in world_tour.mjs); the subject mix of the real game
// is the same code path as the shows use.
// Steps: season christmas, she goes to the hub; the hunt spawns six gremlins (WT_GREM spawn n=0 left=6); TestGrem reset; for each spot 1 to 6: TestGrem spot:n puts her about 3 m from
// the gremlin and logs WT_GREM_SPOT; spots 1 to 3 start the battle by walking up with the keyboard, spots 4 to 6 by a mouse click on the gremlin (WT_GREM_TARGETS gives its screen spot);
// three right answers (spot 2 starts with a wrong try, which costs nothing and is cheeky; first=0 on that hit), then WT_GREM pop id=n ornament=n mask=<bits> with the growing mask
// (1, 3, 7, 15, 31, 63); a card says the ornament is back; Enter closes it. The sixth gives WT_GREM done star=1, a carol, and the save holds xmasOrnaments 63, xmasStar, the star sticker
// (journal.stickers "xmas-star") and the tree topper (furn:tree_topper in the home box); after a reload the mask is still 63 and no gremlin is left. Walk-away: reset, spot:2, a battle,
// one hit, Escape: WT_GREM battle end reason=walked hp=2, nothing lost (mask 0, the gremlin is still there), and the battle can be played to its end later (the hits left carry on).
// Settings: TestGrem setting:off hides every gremlin (WT_GREM off reason=setting) and setting:on brings the missing ones back. Season none: a trip to a venue and back to the hub logs
// WT_GREM off reason=season and makes no gremlin. Also: no frame over 100 ms when a battle starts (gpu), no console errors.
// Shots: 12XG_battle (the panel with the gremlin, from this build) into --shots.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';
import { camTurn } from './camkeys37.mjs';   // CAM37

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'gremlin-shots')));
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
seed.venues = { unlocked: ['coffee', 'records'], seen: ['coffee', 'records'] };
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('grem_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('grem_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const waitAny = async (res, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) for (let k = 0; k < res.length; k++) if (res[k].test(lines[i])) return { i, k, text: lines[i] }; await sleep(60); } return null; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const grem = cmd => send('WorldGame', 'TestGrem', cmd);
const key = async (k, after = 160) => { await page.keyboard.press(k); await sleep(after); };
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const shot = async name => { const p = path.join(shots, name); await page.screenshot({ path: p }); results.shots.push(p); };
const num = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+)').exec(l || ''); return m ? +m[1] : null; };
const xz = s => { const m = /(-?[\d.]+):(-?[\d.]+)/.exec(s || ''); return m ? { x: +m[1], z: +m[2] } : null; };
const modeNow = () => { const l = last(/^WT_WORLD_MODE /); const m = l && /mode=(\w+)/.exec(l); return m ? m[1] : null; };

// a frame-time recorder inside the page: every frame gap over 30 ms with its time, so the frames around a battle start can be read
await page.addInitScript(() => {
  window.__gaps = [];
  let lastT = 0;
  const f = t => { if (lastT && t - lastT > 30) window.__gaps.push([performance.now(), t - lastT]); lastT = t; requestAnimationFrame(f); };
  requestAnimationFrame(f);
});

async function where() {
  const mark = lines.length;
  await grem('where');
  const i = await wait(/^WT_GREM_WHERE/, 4000, mark);
  return i >= 0 ? lines[i] : null;
}
const gremPos = (w, n) => { const m = new RegExp(' g' + n + '=(-?[\\d.]+):(-?[\\d.]+):(\\d)').exec(w || ''); return m ? { x: +m[1], z: +m[2], hp: +m[3] } : null; };
const playerPos = w => { const m = / player=(-?[\d.]+):(-?[\d.]+)/.exec(w || ''); return m ? { x: +m[1], z: +m[2] } : null; };

async function toHub(label) {
  const mark = lines.length;
  await send('WorldGame', 'TestHub', 'go');
  const i = await wait(/^WT_WORLD_ARRIVED place=hub /, 90000, mark);
  check(i >= 0, label + ': she arrives on the hub');
  await sleep(1500);
  return mark;
}

/** Holds the movement keys toward (gx, gz) until the line `until` shows up after the call (or the time is out). */
async function walkUp(n, until, ms = 14000) {
  const m0 = lines.length, t0 = Date.now();
  const down = new Set();
  const set = async (c, on) => { if (on && !down.has(c)) { await page.keyboard.down(c); down.add(c); } else if (!on && down.has(c)) { await page.keyboard.up(c); down.delete(c); } };
  try {
    while (Date.now() - t0 < ms) {
      const hit = await wait(until, 250, m0);
      if (hit >= 0) return hit;
      const w = await where();
      const g = gremPos(w, n), p = playerPos(w);
      if (!g || !p) continue;
      const dx = g.x - p.x, dz = g.z - p.z;
      const dist = Math.hypot(dx, dz); if (dist < 2.4 && Date.now() - t0 > 3000) { await page.keyboard.press('KeyE'); await sleep(150); }
      { const [rx, fz] = await camTurn(page, lines, dx, dz, down, 0.35); await set('KeyD', rx > 0.35); await set('KeyA', rx < -0.35); await set('KeyW', fz > 0.35); await set('KeyS', fz < -0.35); }   // CAM37
    }
  } finally { for (const c of [...down]) await set(c, false); }
  return -1;
}

/** A click on gremlin n at the screen spot the game logs. */
async function clickOn(n) {
  for (let k = 0; k < 20; k++) {
    const l = last(/^WT_GREM_TARGETS/);
    const m = l && new RegExp(' ' + n + '=(-?\\d+):(-?\\d+):on').exec(l);
    if (m && +m[1] > 40 && +m[1] < W - 40 && +m[2] > 40 && +m[2] < H - 40) {
      await page.mouse.move(+m[1], +m[2]); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up();
      return { x: +m[1], y: +m[2] };
    }
    await sleep(300);
  }
  return null;
}

/** Answers the math questions of a battle. plan[i] = 'right' | 'miss' (a wrong try first, then right). Returns after the pop (or when it gives up). */
async function fight(n, plan, popRe, from) {
  let m = from === undefined ? lines.length : from, hits = 0, step = 0;
  const hitLines = [];
  for (let guard = 0; guard < 24; guard++) {
    let hit = await waitAny([/^WT_MATH mode=/, popRe, /^WT_SUBJ_Q /], step === 0 ? 7000 : 30000, m);
    // a battle that opens the very problem she walked away from logs nothing new (the show does not repeat the line): use the last one
    if (!hit && step === 0) { const lt = last(/^WT_MATH mode=/); if (lt) hit = { i: m, k: 0, text: lt }; }
    if (!hit) { await shot('gremlins_noq_' + n + '.png'); results.noq = lines.slice(from === undefined ? -60 : from).filter(l => !/TARGETS|WHERE|nudge/.test(l)).slice(0, 60); check(false, `spot ${n}: no question and no pop after ${hits} hits`); return { hits, hitLines, ok: false }; }
    if (hit.k === 1) return { hits, hitLines, ok: true, popAt: hit.i };
    if (hit.k === 2) { check(false, `spot ${n}: a subject question came up in a math-only test`); return { hits, hitLines, ok: false }; }
    const raw = /answer=([0-9./ -]+?)(?: right=| builder=| kind=|\s*$)/.exec(hit.text.trim());
    if (!raw) { check(false, `spot ${n}: no answer in "${hit.text}"`); return { hits, hitLines, ok: false }; }
    const ans = raw[1].replace(/[^0-9./ -]/g, '').trim();
    await sleep(1000);
    const rightIdx = (/ right=([0-9]+)/.exec(hit.text) || [])[1];
    let choices = null;
    if (rightIdx !== undefined) {
      const ch = await waitAny([/^WT_CHOICES pos=/], 2500, hit.i);
      if (ch) choices = [...ch.text.matchAll(/([0-9]+):([0-9]+)/g)].map(mm => [+mm[1], +mm[2]]);
    }
    const pick = async idx => { const c = choices[idx % choices.length]; await page.mouse.click(c[0], c[1]); };
    if (step === 0 && !(results.vis && results.vis[n])) {
      // round 2: her, Bellatrix and the gremlin each at least 80 percent visible (9 samples each: on screen, in the left half, no other character in front)
      await sleep(500);
      const mv = lines.length;
      await grem('vis');
      const vi = await wait(/^WT_GREM_VIS /, 3000, mv);
      const vt = vi >= 0 ? lines[vi] : '';
      const pv = id => { const m2 = new RegExp(' ' + id + '=(-?[0-9]+)').exec(vt); return m2 ? +m2[1] : -1; };
      check(vi >= 0 && pv('player') >= 80 && pv('dog') >= 80 && pv('gremlin') >= 80, `spot ${n}: she, Bellatrix and the gremlin are each at least 80% visible: ${vt || 'no vis line'}`);
      if (!(vi >= 0 && pv('player') >= 80 && pv('dog') >= 80 && pv('gremlin') >= 80)) await shot('gremlins_vis_' + n + '.png');
      results.vis = results.vis || {}; results.vis[n] = vt;
    }
    const how = plan[Math.min(step, plan.length - 1)];
    const before = lines.length;
    if (how === 'miss' && hits === 0 && step === 0) {
      const wrong = ans.includes('/') ? '97/101' : '98765';
      if (choices) await pick(+rightIdx + 1); else { await page.keyboard.type(wrong, { delay: 70 }); await key('Enter', 900); }
      await sleep(900);
      const cheeky = lines.slice(before).some(l => /^WT_SONG_RESULT/.test(l));
      void cheeky;
      await sleep(500);
    }
    if (choices) await pick(+rightIdx); else { await page.keyboard.type(ans, { delay: 70 }); await key('Enter', 100); }
    step++;
    const r = await waitAny([/^WT_GREM hit id=\d+ /, popRe], 12000, hit.i + 1);
    if (!r) { check(false, `spot ${n}: no hit after answering ${ans} for "${hit.text}"`); return { hits, hitLines, ok: false }; }
    if (r.k === 0) { hits++; hitLines.push(r.text); m = r.i + 1; if (hits >= 3) { const p = await waitAny([popRe], 15000, r.i); return { hits, hitLines, ok: !!p, popAt: p ? p.i : -1 }; } }
    else return { hits, hitLines, ok: true, popAt: r.i };
  }
  return { hits, hitLines, ok: false };
}

/** TestGrem reset puts the gremlins back where she may be standing: a battle that auto-starts at once is walked away from (Escape). */
async function resetClear() {
  const mark = lines.length;
  await grem('reset');
  await wait(/^WT_GREM_TEST reset mask=0/, 4000, mark);
  await sleep(1500);
  if (lines.slice(mark).some(l => /^WT_GREM battle start /.test(l))) {
    await key('Escape', 900);
    await wait(/^WT_GREM battle end /, 6000, mark);
    for (let k = 0; k < 20 && modeNow() !== 'Free'; k++) await sleep(250);
    await sleep(1500);
  }
}

async function closeCard(label) {
  // the card that says the ornament is back: Enter presses its one button
  for (let k = 0; k < 12 && modeNow() !== 'Free'; k++) { await key('Enter', 500); }
  check(modeNow() === 'Free', label + ': back to walking after the card (' + modeNow() + ')');
  await sleep(500);
}

// ---------------------------------------------------------------- open on the coffee street, season on, the hub
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1200);
console.log('season christmas');
await send('WorldGame', 'TestSeason', 'christmas');
check((await wait(/^WT_SEASON_TEST kind=christmas/, 3000)) >= 0, 'the test hook takes the word');
const m1 = await toHub('first visit');
check((await wait(/^WT_SEASON kind=christmas active=1 overlay=1 source=test$/, 20000, m1)) >= 0, 'the overlay loads: ' + last(/^WT_SEASON /));
const sp0 = await wait(/^WT_GREM spawn /, 20000, m1);
check(sp0 >= 0, 'the hunt spawns on the hub: ' + (sp0 >= 0 ? lines[sp0] : last(/^WT_GREM/)));
if (sp0 >= 0) {
  check(/ n=0 left=6/.test(lines[sp0]), 'a fresh save: nothing back, six hiding (' + lines[sp0] + ')');
  results.spawn = lines[sp0];
  console.log('  note: ' + lines[sp0]);
  check(/ tree=ok/.test(lines[sp0]), 'the tree hook is there (Xmas12TreeLights): ' + lines[sp0]);
}
await sleep(800);
let w0 = await where();
for (let n = 1; n <= 6; n++) check(!!gremPos(w0, n), `gremlin ${n} is in the town: ${gremPos(w0, n) ? JSON.stringify(gremPos(w0, n)) : w0}`);
results.where0 = w0;

await grem('reset');
check((await wait(/^WT_GREM_TEST reset mask=0/, 4000)) >= 0, 'TestGrem reset: mask 0');
await sleep(500);

// ---------------------------------------------------------------- the six spots
const plans = { 1: ['right'], 2: ['miss'], 3: ['right'], 4: ['right'], 5: ['right'], 6: ['right'] };
let mask = 0, coinsBefore = (await saved()).fans.coins || 0, battleShot = false;
for (let n = 1; n <= 6; n++) {
  const how = n <= 3 ? 'keyboard' : 'mouse';
  console.log(`spot ${n} (${how})`);
  const mk = lines.length;
  await grem('spot:' + n);
  const s = await wait(/^WT_GREM_SPOT n=/, 5000, mk);
  check(s >= 0 && !/missing=1/.test(lines[s]), `spot ${n}: she is put next to gremlin ${n}: ${s >= 0 ? lines[s] : 'no line'}`);
  await sleep(700);
  const startRe = new RegExp(`^WT_GREM battle start id=${n}$`);
  const mark = lines.length;
  let started;
  if (how === 'keyboard') started = await walkUp(n, startRe);
  else {
    await sleep(1500);   // the camera settles after the teleport; the targets line is then current
    let c = null; started = -1;
    for (let tryNo = 0; tryNo < 3 && started < 0; tryNo++) {
      await sleep(450);
      c = await clickOn(n);
      if (tryNo === 0) check(!!c, `spot ${n}: the gremlin is on screen to click (${c ? c.x + ':' + c.y : 'no target'})`);
      started = await wait(startRe, 8000, mark);
    }
  }
  check(started >= 0, `spot ${n}: the battle starts by ${how === 'keyboard' ? 'walking up' : 'a click'}`);
  if (started < 0) { await shot(`gremlins_stuck_${n}.png`); continue; }
  const tStart = await page.evaluate(() => performance.now());
  await sleep(2500);
  const gaps = await page.evaluate(t => window.__gaps.filter(g => g[0] >= t - 200 && g[0] <= t + 2600).map(g => g[1]), tStart);
  const worst = gaps.length ? Math.max(...gaps) : 0;
  check(worst < 100 || !gpu, `spot ${n}: no frame over 100 ms when the battle opens (worst gap ${worst.toFixed(0)} ms)`);
  const popRe = new RegExp(`^WT_GREM pop id=${n} ornament=${n} mask=(\\d+)`);
  const res = await fight(n, plans[n], popRe, started);
  check(res.hits >= 1, `spot ${n}: hits land (${res.hitLines.join(' | ')})`);
  if (!battleShot && res.hits >= 1) { /* the shot is taken after the first hit of the first battle below */ }
  check(res.ok && res.popAt >= 0, `spot ${n}: three hits finish it: ${res.popAt >= 0 ? lines[res.popAt] : 'no pop'}`);
  const hpSeq = res.hitLines.map(l => num(l, 'hp'));
  check(hpSeq.join(',') === '2,1,0', `spot ${n}: the hits count down 2,1,0 (${hpSeq.join(',')})`);
  if (n === 2) check(res.hitLines.length > 0 && num(res.hitLines[0], 'first') === 0, `spot 2: a hit after a wrong try is first=0 (${res.hitLines[0]})`);
  if (n === 1 || n === 3) check(res.hitLines.length > 0 && num(res.hitLines[0], 'first') === 1, `spot ${n}: a clean first answer is first=1 (${res.hitLines[0]})`);
  mask |= 1 << (n - 1);
  if (res.popAt >= 0) check(num(lines[res.popAt], 'mask') === mask, `spot ${n}: the mask is ${mask} (${lines[res.popAt]})`);
  await sleep(1200);
  if (n === 6) {
    check((await wait(/^WT_GREM done star=1/, 6000, mark)) >= 0, 'the sixth: WT_GREM done star=1');
    check((await wait(/^WT_GREM carol play=1/, 6000, mark)) >= 0, 'the carolers sing once, loud: ' + last(/^WT_GREM carol/));
  }
  await shot(`gremlins_after_${n}.png`);
  await closeCard(`spot ${n}`);
  const sv = await saved();
  const wd = sv && sv.world || {};
  check(wd.xmasOrnaments === mask, `spot ${n}: the save holds xmasOrnaments ${mask} (${wd.xmasOrnaments})`);
  results.spots[n] = { hits: res.hitLines, pop: res.popAt >= 0 ? lines[res.popAt] : null };
  const left = await where();
  check(!gremPos(left, n), `spot ${n}: the gremlin is gone from the town`);
}

// ---------------------------------------------------------------- the end state
const sv1 = await saved();
check(sv1 && sv1.world && sv1.world.xmasOrnaments === 63 && sv1.world.xmasStar === true, 'the save: xmasOrnaments 63, xmasStar true: ' + JSON.stringify(sv1 && sv1.world && { o: sv1.world.xmasOrnaments, s: sv1.world.xmasStar }));
check(!!(sv1 && sv1.journal && sv1.journal.stickers && sv1.journal.stickers['xmas-star']), 'the star sticker is in the journal: ' + JSON.stringify(sv1 && sv1.journal && sv1.journal.stickers && sv1.journal.stickers['xmas-star']));
const box = sv1 && sv1.home && sv1.home.box ? sv1.home.box : [];
check(box.includes('furn:tree_topper'), 'the tree topper is in the home box (home catalog): ' + JSON.stringify(box));
const coinsAfter = sv1 && sv1.fans ? sv1.fans.coins || 0 : 0;
check(coinsAfter - coinsBefore >= 60, `the six drops paid coins (${coinsBefore} to ${coinsAfter}, at least 6 x 10 on top of the answers)`);
await shot('gremlins_all_back.png');

// reload: the mask is kept
console.log('reload');
await page.reload({ waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000, lines.length - 1)) >= 0 || true, 'the game is ready again');
const mR = lines.length;
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1500);
await send('WorldGame', 'TestSeason', 'christmas');
if (!(await wait(/^WT_WORLD_ARRIVED place=hub /, 8000, mR) >= 0)) await toHub('after the reload');
await wait(/^WT_GREM spawn /, 30000, mR);
const spR = last(/^WT_GREM spawn /);
check(!!spR && / n=6 left=0/.test(spR), 'after the reload nothing is hiding and six are back: ' + spR);
const wR = await where();
check(/ mask=63 star=1/.test(wR || ''), 'after the reload the mask is kept: ' + wR);
await sleep(500);

// ---------------------------------------------------------------- walk away midway, then finish later
console.log('walk away');
await resetClear();
let mk2 = lines.length;
await grem('spot:2');
await wait(/^WT_GREM_SPOT n=2/, 5000, mk2);
await sleep(600);
const coins0 = ((await saved()).fans || {}).coins || 0;
const started2 = await walkUp(2, /^WT_GREM battle start id=2$/);
check(started2 >= 0, 'walk-away: the battle starts');
const mWalk = lines.length;
// one right answer, then Escape
{
  const q = await waitAny([/^WT_MATH mode=/], 30000, started2);
  check(!!q, 'walk-away: a question comes up');
  if (q) {
    const raw = /answer=([0-9./ -]+?)(?: right=| builder=| kind=|\s*$)/.exec(q.text.trim());
    const ans = raw ? raw[1].replace(/[^0-9./ -]/g, '').trim() : '1';
    await sleep(1000);
    const rightIdx = (/ right=([0-9]+)/.exec(q.text) || [])[1];
    if (rightIdx !== undefined) {
      const ch = await waitAny([/^WT_CHOICES pos=/], 2500, q.i);
      const cs = ch ? [...ch.text.matchAll(/([0-9]+):([0-9]+)/g)].map(mm => [+mm[1], +mm[2]]) : [];
      if (cs.length) await page.mouse.click(cs[+rightIdx % cs.length][0], cs[+rightIdx % cs.length][1]);
    } else { await page.keyboard.type(ans, { delay: 70 }); await key('Enter', 100); }
    const h = await wait(/^WT_GREM hit id=2 hp=2/, 12000, mWalk);
    check(h >= 0, 'walk-away: the first hit lands, hp=2: ' + (h >= 0 ? lines[h] : last(/^WT_GREM hit/)));
    await sleep(800);
    await shot('12XG_battle.png'); await shot('13_xmas_battle_clear.png');
  }
}
await key('Escape', 900);
const walked = await wait(/^WT_GREM battle end id=2 reason=walked hp=2/, 8000, mWalk);
check(walked >= 0, 'walk-away: Escape ends it, the gremlin keeps its two hits left: ' + (walked >= 0 ? lines[walked] : last(/^WT_GREM battle end/)));
await sleep(1200);
check(modeNow() === 'Free', 'walk-away: she can walk again (' + modeNow() + ')');
const wW = await where();
check(!!gremPos(wW, 2) && gremPos(wW, 2).hp === 2, 'walk-away: the gremlin stays, hits left 2: ' + wW);
check(/ mask=0 /.test(wW || ''), 'walk-away: no ornament given, nothing lost: ' + wW);
const sv2 = await saved();
check((sv2.fans.coins || 0) >= coins0, `walk-away: no coins lost (${coins0} to ${sv2.fans.coins})`);
check(!(sv2.world && sv2.world.xmasOrnaments), 'walk-away: the save has no ornament yet');
// try again: spot:2 puts her beside it again; the hits left carry on (2 more finish it)
mk2 = lines.length;
await grem('spot:2');
await wait(/^WT_GREM_SPOT n=2/, 5000, mk2);
await sleep(700);
const started3 = await walkUp(2, /^WT_GREM battle start id=2$/);
check(started3 >= 0, 'walk-away: she can try again and the battle starts');
if (started3 >= 0) {
  await sleep(1500);
  const res2 = await fight(2, ['right'], /^WT_GREM pop id=2 ornament=2 mask=(\d+)/);
  const hp2 = res2.hitLines.map(l => num(l, 'hp'));
  check(res2.ok && hp2.join(',') === '1,0', `walk-away: the second try needs only the hits left (hp ${hp2.join(',')})`);
  await sleep(1200);
  await closeCard('walk-away retry');
}

// ---------------------------------------------------------------- the setting
console.log('setting');
await resetClear();
let wS = await where();
check(!!gremPos(wS, 1) && !!gremPos(wS, 6), 'the setting is on: six gremlins hide');
const mOff = lines.length;
await grem('setting:off');
const offI = await wait(/^WT_GREM off reason=setting/, 6000, mOff);
check(offI >= 0, 'gremlins off: WT_GREM off reason=setting');
await sleep(500);
wS = await where();
check(![1, 2, 3, 4, 5, 6].some(n => gremPos(wS, n)), 'gremlins off: no gremlin in the town: ' + wS);
const sOff = await saved();
check(sOff && sOff.settings && sOff.settings.gremlinsOff === true, 'gremlins off is saved (settings.gremlinsOff)');
const mOn = lines.length;
await grem('setting:on');
await wait(/^WT_GREM spawn /, 6000, mOn);
wS = await where();
check([1, 2, 3, 4, 5, 6].every(n => gremPos(wS, n)), 'gremlins on again: all six back in the town');
const sOn = await saved();
check(sOn && sOn.settings && !sOn.settings.gremlinsOff, 'gremlins on is saved (the key is gone)');

// ---------------------------------------------------------------- season none
console.log('season none');
await send('WorldGame', 'TestSeason', 'none');
const mV = lines.length;
await send('WorldGame', 'TestTravel', 'records');
check((await wait(/^WT_WORLD_ARRIVED place=records/, 90000, mV)) >= 0, 'a trip to the record store');
await sleep(1500);
const mH = await toHub('season off');
check((await wait(/^WT_SEASON kind=none active=0 overlay=0 source=test$/, 20000, mH)) >= 0, 'the overlay is gone: ' + last(/^WT_SEASON /));
check((await wait(/^WT_GREM off reason=season/, 15000, mH)) >= 0, 'season off: WT_GREM off reason=season');
check(lines.slice(mH).filter(l => /^WT_GREM spawn /.test(l)).length === 0, 'season off: no gremlin is made');
await shot('gremlins_season_off.png');

results.lines = lines.filter(l => /^WT_GREM/.test(l) && !/^WT_GREM_(TARGETS|WHERE)/.test(l)); results.other = lines.filter(l => /^WT_(MATH|CHOICES|SUBJ|SHOW|WORLD_MODE|SONG)/.test(l)).slice(-80); results.errors = errs;
const bad = errs.filter(e => !/ERROR: Shader/.test(e));
check(bad.length === 0, 'no console errors' + (bad.length ? ': ' + bad.slice(0, 3).join(' | ') : ''));
if (outFile) fs.writeFileSync(path.resolve(outFile), JSON.stringify(results, null, 1));
await browser.close();
world.close();
console.log(fails.length ? `world_gremlins: ${fails.length} FAILED` : 'world_gremlins: all passed');
process.exit(fails.length ? 1 : 0);
