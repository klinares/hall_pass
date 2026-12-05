// Stage 12X.3 (XMASLEARN): seasonal learning, in the real browser. Season on and season off with the same script.
//   node Tests/Web/world_xmas_learn.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--season on|off] [--tag _x]
// --season on (default): the test sets the season with the hook (TestSeason christmas), so the build's own season.json does not matter.
// --season off: nothing is set; run it on a site copy whose season.json says { "season": "none" } (the test checks that the page really is off).
// ON: science at the lab by KEYBOARD, one question in five is seasonal (a round of 5 holds exactly 1, WT_XMAS learn subject=science seasonal=1 of 5); social studies
// at the library by MOUSE with the test hook TestXmas('learn:force') (all 5 seasonal); a gig of math (ticket sales, the first crew member) with the hook, the first seasonal
// question typed on the keyboard and the next pressed on the keypad with the mouse; the notebook lists the six seasonal prompts first (39 prompts), one is picked by mouse.
// OFF: the same plays with the hook on prove no seasonal question or prompt is ever shown (33 prompts, no WT_XMAS lines, no mode=season).
// Both: 0 console errors. Shots (1280x720, default Temp/xmas-learn-shots): 12X_learn_science, 12X_learn_social, 12X_learn_math, 12X_learn_writing (on only).
// Log lines it reads: WT_XMAS learn, WT_SUBJ_Q (its id= field), WT_MATH mode=season, WT_KEYPAD pos=, WT_NOTE_PROMPTS, WT_NOTE_OPEN, WT_NOTE_VIEW, WT_SEASON_TEST.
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'xmas-learn-shots')));
const ON = opt('--season', 'on') !== 'off';
const TAG = opt('--tag', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;
const results = { season: ON ? 'on' : 'off' };

const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('xl_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('xl_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
let lines = [];
const errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const count = re => lines.filter(l => re.test(l)).length;
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const click = async p => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(80); await page.mouse.up(); await sleep(150); };
const key = async (k, after = 160) => { await page.keyboard.press(k); await sleep(after); };
const xy = s => { const m = /(-?\d+):(-?\d+)/.exec(s || ''); return m ? { x: +m[1], y: +m[2] } : null; };
const button = label => { const l = last(/^WT_WORLD_BUTTONS/); if (!l) return null; const m = new RegExp(`(?:^WT_WORLD_BUTTONS |\\|)${label.replace(/ /g, '_').replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}:(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
const shot = name => page.screenshot({ path: path.join(shots, name + TAG + '.png') });
const focus = () => page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
const pay = { clean: 4, hinted: 2, wrong: 0, revealed: 0 };

async function walk(x, z, ms = 30000) {
  await send('WorldGame', 'TestHub', `walk:${x}:${z}`);
  const end = Date.now() + ms; let prev = null;
  while (Date.now() < end) {
    await sleep(500);
    const mark = lines.length;
    await send('WorldGame', 'TestHub', 'where');
    const i = await wait(/^WT_HUB_WHERE/, 3000, mark);
    if (i < 0) continue;
    const m = / pos=(-?[\d.]+):(-?[\d.]+)/.exec(lines[i]); const p = m ? { x: +m[1], z: +m[2] } : null;
    if (!/mode=Free/.test(lines[i])) return p;
    if (prev && p && Math.hypot(p.x - prev.x, p.z - prev.z) < 0.02) return p;
    prev = p;
  }
  return prev;
}

// ---------------------------------------------------------------- subject rounds (as world_subjects.mjs)
async function positions(mark) {
  await sleep(600);
  await wait(/^WT_SUBJ_POS/, 3000, mark);
  return parsePos(last(/^WT_SUBJ_POS/));
}
const parsePos = l => { const p = {}; for (const m of (l || '').matchAll(/ (\w+)=(-?\d+:-?\d+)/g)) p[m[1]] = xy(m[2]); return p; };
let posAfterPick = null;
async function freshPositions(mark) {
  if (posAfterPick !== false) {
    const i = await wait(/^WT_SUBJ_POS/, posAfterPick ? 3000 : 2000, mark);
    if (i >= 0) { posAfterPick = true; await sleep(60); return parsePos(last(/^WT_SUBJ_POS/)); }
    if (posAfterPick === null) posAfterPick = false;
  }
  return parsePos(last(/^WT_SUBJ_POS/));
}
async function answer(q, right, mouse, qi, attempt = 0, posMark = null) {
  const kind = /kind=(\w+)/.exec(q)[1];
  const get = k => { const m = new RegExp(` ${k}=(\\S+)`).exec(q); return m ? m[1] : null; };
  const pos = mouse ? await positions(posMark != null ? posMark : qi) : {};
  const pick = async i => { if (mouse) { if (pos['o' + i]) await click(pos['o' + i]); else check(false, `no position for option ${i}`); } else await key(String(i + 1), 220); await sleep(120); };
  const wrongAt = () => +get('wrong').split(',')[attempt];
  if (kind === 'choice') await pick(right ? +get('right') : wrongAt());
  else if (kind === 'true_false_reason') {
    const v = get('value') === 'true';
    const m1 = lines.length;
    if (mouse) await click(pos[v ? 't' : 'f']); else await key(v ? '1' : '2', 260);
    await sleep(300);
    if (mouse) Object.assign(pos, await positions(m1));
    await pick(right ? +get('right') : wrongAt());
  } else if (kind === 'order' || kind === 'match') {
    let seq = get('seq').split(',').map(Number);
    if (!right) seq = kind === 'order' ? [...seq].reverse() : [...seq.slice(1), seq[0]];
    for (let n = 0; n < seq.length; n++) {
      const m1 = lines.length;
      await pick(seq[n]);
      let pi = mouse ? await wait(/^WT_SUBJ_PICK /, 1500, m1) : -1;
      if (mouse && pi < 0) { Object.assign(pos, parsePos(last(/^WT_SUBJ_POS/))); await pick(seq[n]); pi = await wait(/^WT_SUBJ_PICK /, 1500, m1); }
      if (mouse && n + 1 < seq.length) Object.assign(pos, await freshPositions(pi >= 0 ? pi + 1 : m1));
    }
  } else {
    const ans = right ? get('answer').replace(/_/g, ' ') : 'zzz';
    if (mouse && pos.field) { await click(pos.field); await page.keyboard.press('Control+a'); }
    await page.keyboard.type(ans, { delay: 60 });
    if (mouse && pos.check) await click(pos.check); else await key('Enter', 100);
  }
  return kind;
}

let mark = 0;
/** Plays a round of 5, every question answered right (a miss and a hint on the way when plan says so). Returns the ids asked, in order. */
async function round(label, plan, mouse, shotName) {
  const ids = [], results = [];
  let song = 0, main = 0, earned = 0, shotDone = false;
  const seenIds = new Set();
  for (let guard = 0; guard < 14; guard++) {
    const qi = await wait(/^WT_SUBJ_Q |^WT_SUBJ_DONE/, 25000, mark);
    if (qi < 0) { check(false, `${label}: no question and no end after ${song} songs`); await shot(`${label}_stuck`); break; }
    if (/^WT_SUBJ_DONE/.test(lines[qi])) break;
    const q = lines[qi];
    mark = qi + 1;
    await sleep(800);
    const id = /id=(\S+)/.exec(q)[1];
    const bonus = seenIds.has(id);
    seenIds.add(id);
    const step = bonus || main >= plan.length ? 'right' : plan[main];
    if (!bonus) { main++; ids.push(id); }
    if (shotName && !shotDone && /\.xmas\./.test(id)) { await shot(shotName); shotDone = true; }
    let hintMark = null;
    if (step === 'hint') {
      if (mouse) { const hp = xy(last(/^WT_HINT_POS/)); if (hp) await click(hp); else check(false, `${label}: no hint button position`); }
      else {
        let on = false;
        for (let n = 0; n < 24 && !on; n++) { const m1 = lines.length; await key('Tab', 140); on = lines.slice(m1).some(l => /^WT_FOCUS name=Hint/.test(l)); }
        check(on, `${label}: Tab reaches the hint button`);
        await key('Enter', 300);
      }
      const hi = await wait(/^WT_HINT mode=subject n=1/, 3000, qi);
      check(hi >= 0, `${label} song ${song + 1}: the hint shows step 1`);
      await sleep(400);
      if (mouse && hi >= 0) hintMark = hi;
    }
    const kind = /kind=(\w+)/.exec(q)[1];
    const tries = step === 'wrongright' ? 1 : 0;
    for (let t = 0; t < tries; t++) {
      const m0 = lines.length;
      await answer(q, false, mouse, qi, t);
      const why = await wait(/^WT_SUBJ_WHY/, 4000, m0);
      check(why >= 0, `${label} song ${song + 1} (${kind}): a wrong try shows its line`);
      await sleep(400);
    }
    await answer(q, true, mouse, qi, 0, hintMark != null && posAfterPick !== false ? hintMark : null);
    const ri = await wait(/^WT_SONG_RESULT/, 8000, qi);
    const kindRes = ri >= 0 ? /kind=(\w+)/.exec(lines[ri])[1] : 'none';
    const want = step === 'right' ? 'clean' : step === 'hint' ? 'hinted' : 'wrong';
    check(kindRes === want, `${label} song ${song + 1} (${id}, ${kind}, ${mouse ? 'mouse' : 'keyboard'}): ${want} (${kindRes})`);
    check((await wait(/^WT_SUBJ_RESULT/, 3000, qi)) >= 0, `${label} song ${song + 1}: the explanation shows after the answer`);
    earned += pay[kindRes] || 0;
    results.push(kindRes);
    song++;
    await sleep(700);
    if (mouse) { const np = xy(last(/^WT_NEXT/)); if (np) await click(np); else await key('Enter'); }
    else await key('Enter', 300);
  }
  return { ids, results, earned, songs: song };
}

// ---------------------------------------------------------------- hub: the lab and the library
await page.goto(world.url + '?wt_test=1&wt_goto=hub&wt_subjects=1&wt_subj_kinds=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000)) >= 0, 'wt_goto=hub takes her to the hub');
check((await wait(/^WT_SUBJ_DESK mix=on/, 20000)) >= 0, 'the subject desk is on, with the show mix (wt_subjects)');
if (ON) {
  await send('WorldGame', 'TestSeason', 'christmas');
  check((await wait(/^WT_SEASON_TEST kind=christmas/, 3000)) >= 0, 'the test hook sets the season on');
} else {
  const sl = last(/^WT_SEASON /);
  check(!sl || /active=0/.test(sl), `the page is season off (${sl || 'no WT_SEASON line: no overlay'})`);
}
const subjLine = last(/^WT_SUBJECTS /);
check(subjLine && +/science=(\d+)/.exec(subjLine)[1] >= 70 && +/social_studies=(\d+)/.exec(subjLine)[1] >= 70 && / skipped=0/.test(subjLine), `both subject files load, the seasonal items included, none skipped (${subjLine})`);
results.subjects = subjLine;
const lotsI = await wait(/^WT_SUBJ_LOTS/, 20000);
check(lotsI >= 0, 'the lab and the library fronts are on their lots');
const lots = {};
for (const m of (lotsI >= 0 ? lines[lotsI] : '').matchAll(/ (\w+)=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(\w+)/g)) lots[m[1]] = { x: +m[2], z: +m[3], sx: +m[4], sz: +m[5], open: m[6] === 'open' };
check(lots.science && lots.science.open && lots.social_studies && lots.social_studies.open, 'the lab and the library are open');
await focus();
await sleep(1500);

const isX = id => /\.xmas\./.test(id);
if (!ON) await send('WorldGame', 'TestXmas', 'learn:force');   // off: even the hook must not make anything seasonal

// ---- science by keyboard, the usual mix
console.log('science at the lab (keyboard)');
await walk(lots.science.sx, lots.science.sz);
await sleep(800);
mark = lines.length;
await key('e', 400);
check((await wait(/^WT_SUBJ_TALK subject=science open=true/, 5000, mark)) >= 0, 'E beside the scientist opens their card');
await key('Enter', 400);
check((await wait(/^WT_SUBJ_ROUND subject=science/, 5000, mark)) >= 0, 'Enter on "let\'s go" starts a round of 5');
const sci = await round('science', ['right', 'wrongright', 'hint', 'right', 'right'], false, ON ? '12X_learn_science' : null);
const sciSeasonal = sci.ids.filter(isX).length;
results.science = { ids: sci.ids, seasonal: sciSeasonal };
if (ON) {
  check(sciSeasonal === 1, `season on: a round of 5 holds exactly one seasonal question (${sci.ids.join(' ')})`);
  check(count(/^WT_XMAS learn subject=science seasonal=1 of 5$/) === 1, `WT_XMAS learn subject=science seasonal=1 of 5, once (${last(/^WT_XMAS learn subject=science/)})`);
  check(sci.results.slice(0, 5).every((r, i) => r === ['clean', 'wrong', 'hinted', 'clean', 'clean'][i]), `the answers by keyboard scored as played (${sci.results.join(', ')})`);
} else {
  check(sciSeasonal === 0, `season off: no seasonal question, even with the hook (${sci.ids.join(' ')})`);
  check(count(/^WT_XMAS learn/) === 0, 'season off: no WT_XMAS line');
}
check(sci.songs >= 5, `five songs played (${sci.songs})`);
await sleep(600);
mark = lines.length;
let b = button('bye');
if (b) await click(b); else await key('Escape', 300);
await sleep(1200);

// ---- social studies by mouse
console.log('social studies at the library (mouse)');
if (ON) await send('WorldGame', 'TestXmas', 'learn:force');
await walk(lots.social_studies.sx, lots.social_studies.sz - 3);
await sleep(900);
let talked = false;
for (let t = 0; t < 8 && !talked; t++) {
  await sleep(500);
  const tl = last(/^WT_SUBJ_TARGETS/);
  const m = tl && / social_studies=(-?\d+):(-?\d+):on/.exec(tl);
  if (!m) continue;
  mark = lines.length;
  await click({ x: +m[1], y: +m[2] });
  talked = (await wait(/^WT_SUBJ_TALK subject=social_studies open=true/, 15000, mark)) >= 0;
}
check(talked, 'a click on the librarian: she walks up and the card opens');
await sleep(700);
b = button("let's go");
check(!!b, 'the card has "let\'s go"');
if (b) await click(b);
check((await wait(/^WT_SUBJ_ROUND subject=social_studies/, 5000, mark)) >= 0, 'a click on "let\'s go" starts the round');
const ss = await round('social', ['right', 'wrongright', 'right', 'hint', 'right'], true, ON ? '12X_learn_social' : null);
const ssSeasonal = ss.ids.filter(isX).length;
results.social = { ids: ss.ids, seasonal: ssSeasonal };
if (ON) {
  check(ssSeasonal === 5, `season on, hook on: every question of the round is seasonal (${ss.ids.join(' ')})`);
  check(count(/^WT_XMAS learn subject=social_studies seasonal=5 of 5$/) === 1, `WT_XMAS learn subject=social_studies seasonal=5 of 5 (${last(/^WT_XMAS learn subject=social_studies/)})`);
  check(ss.results.slice(0, 5).every((r, i) => r === ['clean', 'wrong', 'clean', 'hinted', 'clean'][i]), `the answers by mouse scored as played (${ss.results.join(', ')})`);
} else {
  check(ssSeasonal === 0, `season off: no seasonal question (${ss.ids.join(' ')})`);
  check(count(/^WT_XMAS learn/) === 0, 'season off: still no WT_XMAS line');
}
await sleep(500);
b = button('bye');
if (b) await click(b); else await key('Escape', 300);
await sleep(1200);
await send('WorldGame', 'TestXmas', 'learn:normal');

// ---------------------------------------------------------------- the notebook
console.log('the notebook');
mark = lines.length;
await page.goto(world.url + '?wt_test=1&wt_goto=notebook', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000, mark)) >= 0, 'the game is ready again (notebook entry)');
check((await wait(/^WT_NOTE_PROMPTS /, 30000, mark)) >= 0, 'writing.json loads');
check((await wait(/^WT_NOTE_OPEN /, 15000, mark)) >= 0, 'the notebook opens');
await focus();
await sleep(800);
if (ON) {
  await send('WorldGame', 'TestSeason', 'christmas');
  await wait(/^WT_SEASON_TEST kind=christmas/, 3000, mark);
}
mark = lines.length;
await send('NotebookDesk', 'TestNotebook', 'close');
await sleep(600);
await send('NotebookDesk', 'TestNotebook', 'open');
const oi = await wait(/^WT_NOTE_OPEN /, 10000, mark);
check(oi >= 0, 'the notebook opens again');
const openLine = oi >= 0 ? lines[oi] : '';
const nPrompts = +(/prompts=(\d+)/.exec(openLine) || [0, 0])[1];
results.writing = { prompts: nPrompts };
await sleep(1200);
if (ON) {
  check(nPrompts === 39, `season on: the list holds 39 prompts, the six seasonal ones among them (${openLine})`);
  const pl = last(/^WT_NOTE_PROMPTS /);
  check(/seasonal=6$/.test(pl || ''), `six seasonal prompts are listed (${pl})`);
  await shot('12X_learn_writing');
  // the first row is a seasonal one: a click on it starts the plan page
  const m0 = lines.length;
  await send('NotebookDesk', 'TestNotebook', 'where');
  const bi = await wait(/^WT_NOTE_BUTTONS/, 3000, m0);
  const rm = bi >= 0 ? /(?:^WT_NOTE_BUTTONS |\|)Prompt_wr\.xmas\.001:(-?\d+):(-?\d+)/.exec(lines[bi]) : null;
  check(!!rm, 'the seasonal thank-you note is on the list');
  if (rm) {
    const m1 = lines.length;
    await click({ x: +rm[1], y: +rm[2] });
    check((await wait(/^WT_NOTE_VIEW view=plan/, 5000, m1)) >= 0, 'a click on a seasonal prompt opens its plan page');
    await sleep(500);
    await shot('12X_learn_writing_plan');
  }
} else {
  check(nPrompts === 33, `season off: the list holds today's 33 prompts (${openLine})`);
  check(/seasonal=0$/.test(last(/^WT_NOTE_PROMPTS /) || ''), `no seasonal prompt is listed (${last(/^WT_NOTE_PROMPTS /)})`);
  await shot('12X_learn_writing_off');
}

// ---------------------------------------------------------------- a gig of math (ticket sales), the first crew member
console.log('a gig of math');
mark = lines.length;
await page.goto(world.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000, mark)) >= 0, 'the game is ready (the first street)');
await focus();
await sleep(1500);
if (ON) { await send('WorldGame', 'TestSeason', 'christmas'); await wait(/^WT_SEASON_TEST kind=christmas/, 3000, mark); }
await send('WorldGame', 'TestXmas', 'learn:force');
const onScreen = t => !!t && t.x > 60 && t.x < W - 60 && t.y > 110 && t.y < H - 90;
const target = name => { const t = last(/^WT_WORLD_TARGETS/); const m = t && new RegExp(`${name}=(-?\\d+):(-?\\d+)(?:;(\\w*))?`).exec(t); return m ? { x: +m[1], y: +m[2], mode: m[3] || '' } : null; };
const routeClick = name => { const l = last(/^WT_WORLD_ROUTE/); const m = l && new RegExp(` click_${name}=(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
const settle = async () => {
  let from = lines.length;
  if (!lines.some(l => /^WT_CAM12 /.test(l))) await sleep(1500);
  else { const t0 = Date.now(); let ok = false; while (!ok && Date.now() - t0 < 6000) { for (let i = from; i < lines.length && !ok; i++) { const mm = /^WT_CAM12 .* move=([\d.]+)/.exec(lines[i]); if (mm && +mm[1] < 0.05) ok = true; } if (!ok) await sleep(100); } }
  from = lines.length;
  await wait(/^WT_WORLD_TARGETS/, 1200, from);
};
const crew = target('crew1');
check(!!crew && crew.mode === 'tickets', `the first crew member offers ticket sales (${crew ? crew.mode : 'no target'})`);
const mTalk = lines.length;
let talkedGig = false;
for (let t = 0; t < 12 && !talkedGig; t++) {
  await settle();
  const tg = target('crew1');
  const p = onScreen(tg) ? tg : routeClick('crew1');
  if (p) await page.mouse.click(p.x, p.y);
  talkedGig = (await wait(/^WT_WORLD_TALK crew=Crew_1/, onScreen(tg) ? 6000 : 3000, mTalk)) >= 0;
}
check(talkedGig, 'a click on the first crew member: she walks up and the talk card opens');
await sleep(700);
const m0 = lines.length;
await page.keyboard.press('Enter');
const gs = await wait(/^WT_GIG_START/, 8000, m0);
check(gs >= 0, 'Enter on the offer starts a gig');
const gigN = gs >= 0 ? +/n=(\d+)/.exec(lines[gs])[1] : 0;
let seasonalSeen = 0, byKeyboard = 0, byMouse = 0, songs = 0, mathShot = false;
let m = m0;
for (let guard = 0; guard < 12; guard++) {
  const hit = await wait(/^WT_MATH mode=|^WT_GIG_DONE/, 25000, m);
  if (hit < 0) { check(false, `gig: neither a question nor the end after ${songs} songs`); break; }
  if (/^WT_GIG_DONE/.test(lines[hit])) break;
  const text = lines[hit];
  const seasonal = /^WT_MATH mode=season /.test(text);
  const raw = /answer=([0-9./ -]+?)(?: right=| builder=| kind=|\s*$)/.exec(text);
  const ans = raw ? raw[1].replace(/[^0-9./ -]/g, '').trim() : '';
  check(!!ans, `gig song ${songs + 1}: the log has the answer (${text.slice(0, 90)})`);
  await sleep(1000);
  if (seasonal && ON && !mathShot) { await shot('12X_learn_math'); mathShot = true; }
  const useMouse = seasonal && seasonalSeen % 2 === 1;
  if (seasonal) { seasonalSeen++; if (useMouse) byMouse++; else byKeyboard++; }
  if (useMouse) {
    let pad = null;
    for (let n = 0; n < 40 && !pad; n++) { const l = lines.slice(hit).find(x => x.startsWith('WT_KEYPAD pos=')); if (l) pad = l; else await sleep(100); }
    const pos = {};
    for (const s of (pad || '').slice('WT_KEYPAD pos='.length).split(',')) { const mm = /^([^:]+):(-?\d+):(-?\d+)\s*$/.exec(s.trim()); if (mm) pos[mm[1]] = { x: +mm[2], y: +mm[3] }; }
    let okKeys = !!pad && !!pos.go;
    for (const ch of ans) { const k = ch === '/' ? 'frac' : ch === '.' ? 'dot' : ch === ' ' ? 'and' : ch; if (!pos[k]) { okKeys = false; break; } await click(pos[k]); await sleep(100); }
    check(okKeys, `gig song ${songs + 1}: the keypad has every key for ${ans}`);
    if (pos.go) await click(pos.go);
  } else {
    await page.keyboard.type(ans, { delay: 70 });
    await key('Enter', 100);
  }
  const ri = await wait(/^WT_SONG_RESULT/, 12000, hit + 1);
  check(ri >= 0 && /kind=clean/.test(lines[ri] || ''), `gig song ${songs + 1} (${seasonal ? 'seasonal, ' + (useMouse ? 'mouse' : 'keyboard') : 'ordinary, keyboard'}): ${ans} is right and clean (${ri >= 0 ? lines[ri].slice(0, 70) : 'no result'})`);
  songs++;
  m = ri >= 0 ? ri + 1 : hit + 1;
}
results.math = { gig: gigN, songs, seasonal: seasonalSeen, byKeyboard, byMouse };
check(songs === gigN, `the gig had ${gigN} songs and ${songs} were answered`);
if (ON) {
  check(seasonalSeen >= 2, `season on, hook on: at least two seasonal math questions in the gig (${seasonalSeen} of ${gigN})`);
  check(byKeyboard >= 1 && byMouse >= 1, `a seasonal math question answered by keyboard (${byKeyboard}) and one by mouse (${byMouse})`);
  const ll = last(/^WT_XMAS learn subject=math /);
  check(!!ll && +/seasonal=(\d+)/.exec(ll)[1] === seasonalSeen && +/ of (\d+)/.exec(ll)[1] === gigN, `WT_XMAS learn subject=math counts the gig (${ll})`);
  check(count(/^WT_XMAS learn subject=math /) === 1, 'the math line is logged once per show');
} else {
  check(seasonalSeen === 0, `season off, hook on: no seasonal math question (${seasonalSeen})`);
  check(count(/^WT_XMAS learn/) === 0, 'season off: no WT_XMAS line in the gig page either');
}
check(count(/^WT_MATH mode=season /) === seasonalSeen, 'every seasonal question was counted');

const bad = errs.filter(e => !/favicon|404/.test(e));
check(bad.length === 0, `no console errors (${bad.slice(0, 3).join(' | ')})`);
fs.writeFileSync(path.join(shots, `xmas_learn_results${TAG}.json`), JSON.stringify(results, null, 1));
await browser.close();
world.close && world.close();
console.log(fails.length ? `\nFAILED: ${fails.length}\n- ` + fails.join('\n- ') : `\nall seasonal learning checks passed (season ${ON ? 'on' : 'off'})`);
process.exit(fails.length ? 1 : 0);
