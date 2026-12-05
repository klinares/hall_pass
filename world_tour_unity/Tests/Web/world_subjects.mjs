// Phase 11B: science at the lab and social studies at the library, in the real browser.
//   node Tests/Web/world_subjects.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>]
// Needs a build made after 11B (--dir points at another build folder, default <repo>/world). The page opens with ?wt_test&wt_goto=hub&wt_subjects
// &wt_subj_kinds, so the science round asks the five kinds in turn (choice, true or false with a reason, order, match, fill in).
// Science, by KEYBOARD alone: she walks to the scientist, E opens the card, Enter "let's go"; the five questions are answered with the number keys
// (and typing for fill in): the first right, the second wrong then right, the third with a hint then right (Tab to the bulb, Enter), the fourth right, the fifth wrong until the answer shows. Each wrong try must show its "why" line; Enter goes to the next song.
// Social studies, by MOUSE alone: a click on the librarian (she walks up), a click on "let's go", every answer by a click (fill in: click the field, type).
// Coins: each song's result must pay 4 (first try), 2 (hinted) or 0 (a miss), the round's total must match WT_SUBJ_DONE and the save; after a
// reload (which resumes on the hub) the coins and the unit records ("sci:<unit>", "ss:<unit>") are still in the save.
// Shots (--shots, default Temp/subjects-shots): 11B_lab.png, 11B_library.png and 11B_question_<kind>.png for each kind.
// Log lines it reads: WT_SUBJ_LOTS, WT_SUBJ_TARGETS, WT_SUBJ_TALK, WT_SUBJ_ROUND, WT_SUBJ_Q, WT_SUBJ_POS, WT_SUBJ_WHY, WT_SUBJ_RESULT, WT_SONG_RESULT,
// WT_HINT_POS, WT_NEXT, WT_SUBJ_DONE, WT_WORLD_BUTTONS, WT_HUB_WHERE (hook WorldGame.TestHub).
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'subjects-shots')));
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1366, H = 768;

// the real old save (no world key, no coins, no subject records): the hub hook takes her there
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world;
const ctx = await browser.newContext({ viewport: { width: W, height: H } });
await ctx.addInitScript(text => { try { if (!sessionStorage.getItem('subj_seeded')) { localStorage.setItem('worldtour.v1', text); sessionStorage.setItem('subj_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
page.on('pageerror', e => errs.push(String(e)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
const send = (obj, fn, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [obj, fn, v]);
const click = async p => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(80); await page.mouse.up(); };
const key = async (k, after = 160) => { await page.keyboard.press(k); await sleep(after); };
const xy = s => { const m = /(-?\d+):(-?\d+)/.exec(s || ''); return m ? { x: +m[1], y: +m[2] } : null; };
const button = label => { const l = last(/^WT_WORLD_BUTTONS/); if (!l) return null; const m = new RegExp(`(?:^WT_WORLD_BUTTONS |\\|)${label.replace(/ /g, '_').replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}:(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
const saved = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
const coinsNow = async () => { const s = await saved(); return s && s.fans ? (s.fans.coins || 0) : null; };
const shot = name => page.screenshot({ path: path.join(shots, name) });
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

/** Positions of the song's buttons from the latest WT_SUBJ_POS after mark. */
async function positions(mark) {
  await sleep(600);
  await wait(/^WT_SUBJ_POS/, 3000, mark);
  return parsePos(last(/^WT_SUBJ_POS/));   // the latest: a wrong try's line or the reasons appearing can move the buttons
}
const parsePos = l => { const p = {}; for (const m of (l || '').matchAll(/ (\w+)=(-?\d+:-?\d+)/g)) p[m[1]] = xy(m[2]); return p; };

// 12.2 (HUB12b): the buttons move while a song is answered (the hint line appears; a matched answer that wraps to two lines pushes the options down: 11D tester
// P2 2), so the positions are read again before EVERY pick of an order or match, from a WT_SUBJ_POS logged after the previous pick or the hint. Builds from 12.2
// log one 0.3 s after each pick and each hint; an older build (world/ before 12.2) logs none, which is noticed once and then the last known line is used, as before.
let posAfterPick = null;   // null: not known yet; true: this build logs positions after each pick; false: it does not
async function freshPositions(mark) {
  if (posAfterPick !== false) {
    const i = await wait(/^WT_SUBJ_POS/, posAfterPick ? 3000 : 2000, mark);
    if (i >= 0) { posAfterPick = true; await sleep(60); return parsePos(last(/^WT_SUBJ_POS/)); }
    if (posAfterPick === null) { posAfterPick = false; console.log('  (this build logs no positions after a pick: the last known ones are used)'); }
  }
  return parsePos(last(/^WT_SUBJ_POS/));
}

/** Answers the question in q (a WT_SUBJ_Q line) right or wrong, by keyboard or mouse. */
async function answer(q, right, mouse, qi, attempt = 0, posMark = null) {
  const kind = /kind=(\w+)/.exec(q)[1];
  const get = k => { const m = new RegExp(` ${k}=(\\S+)`).exec(q); return m ? m[1] : null; };
  const pos = mouse ? await positions(posMark != null ? posMark : qi) : {};
  const pick = async i => { if (mouse) { if (pos['o' + i]) await click(pos['o' + i]); else check(false, `no position for option ${i}`); } else await key(String(i + 1), 220); await sleep(120); };
  const wrongAt = () => +get('wrong').split(',')[attempt];   // each wrong try a different wrong option (a picked one is crossed out)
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
      // a click that took logs WT_SUBJ_PICK; one that missed (the button had moved) is tried once more on the positions read again
      let pi = mouse ? await wait(/^WT_SUBJ_PICK /, 1500, m1) : -1;
      if (mouse && pi < 0) {
        Object.assign(pos, parsePos(last(/^WT_SUBJ_POS/)));
        console.log(`  (pick ${n + 1} of ${seq.length} did not take: clicked again)`);
        await pick(seq[n]);
        pi = await wait(/^WT_SUBJ_PICK /, 1500, m1);
      }
      // the next button may have moved: read the positions again, from a line logged after this pick
      if (mouse && n + 1 < seq.length) Object.assign(pos, await freshPositions(pi >= 0 ? pi + 1 : m1));
    }
  } else {
    const ans = right ? get('answer').replace(/_/g, ' ') : 'zzz';
    if (mouse && pos.field) await click(pos.field);
    await page.keyboard.type(ans, { delay: 60 });
    if (mouse && pos.check) await click(pos.check); else await key('Enter', 100);
  }
  return kind;
}

let mark = 0;
await page.goto(world.url + '?wt_test=1&wt_goto=hub&wt_subjects=1&wt_subj_kinds=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000)) >= 0, 'the game is ready');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000)) >= 0, 'wt_goto=hub takes her to the hub');
check((await wait(/^WT_SUBJ_DESK mix=on/, 20000)) >= 0, 'the subject desk is on, with the show mix (wt_subjects)');
const subjLine = last(/^WT_SUBJECTS /);
check(subjLine && /science=(\d+)/.exec(subjLine)[1] >= 60 && /social_studies=(\d+)/.exec(subjLine)[1] >= 60 && / skipped=0/.test(subjLine), `both subject files load from StreamingAssets (${subjLine})`);
const lotsI = await wait(/^WT_SUBJ_LOTS/, 20000);
check(lotsI >= 0, 'the lab and the library fronts are on their lots');
const lots = {};
for (const m of (lotsI >= 0 ? lines[lotsI] : '').matchAll(/ (\w+)=(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(-?[\d.]+):(\w+)/g)) lots[m[1]] = { x: +m[2], z: +m[3], sx: +m[4], sz: +m[5], open: m[6] === 'open' };
check(lots.science && lots.science.open, 'the science lab is open');
check(lots.social_studies && lots.social_studies.open, 'the library is open');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
await sleep(1500);
const startCoins = await coinsNow();

/** Plays a round; plan[i] = 'right' | 'wrongright' | 'hint' | 'reveal'. Returns { kinds, earned, results }. */
async function round(label, plan, mouse, shotKinds) {
  const kinds = [], results = [], ids = [];
  let earned = 0, song = 0, main = 0;
  const seenIds = new Set();
  for (let guard = 0; guard < 14; guard++) {
    const qi = await wait(/^WT_SUBJ_Q |^WT_SUBJ_DONE/, 25000, mark);
    if (qi < 0) { check(false, `${label}: no question and no end after ${song} songs`); await shot(`${label}_stuck.png`); break; }
    if (/^WT_SUBJ_DONE/.test(lines[qi])) break;
    const q = lines[qi];
    mark = qi + 1;
    await sleep(800);
    const id = /id=(\S+)/.exec(q)[1];
    const bonus = seenIds.has(id);   // a missed song comes back later as a bonus replay: answered right, not counted in the plan
    seenIds.add(id);
    const step = bonus || main >= plan.length ? 'right' : plan[main];
    if (!bonus) main++;
    const kind = /kind=(\w+)/.exec(q)[1];
    if (shotKinds && !kinds.includes(kind)) await shot(`11B_question_${kind}.png`);
    kinds.push(kind); ids.push(id);
    let hintMark = null;
    if (step === 'hint') {
      if (mouse) {
        const hp = xy(last(/^WT_HINT_POS/));
        if (hp) await click(hp); else check(false, `${label}: no hint button position`);
      } else {
        // keyboard: Tab to the bulb, Enter
        let on = false;
        for (let n = 0; n < 24 && !on; n++) { const m1 = lines.length; await key('Tab', 140); on = lines.slice(m1).some(l => /^WT_FOCUS name=Hint/.test(l)); }
        check(on, `${label}: Tab reaches the hint button`);
        await key('Enter', 300);
      }
      const hi = await wait(/^WT_HINT mode=subject n=1/, 3000, qi);
      check(hi >= 0, `${label} song ${song + 1}: the hint shows step 1`);
      await sleep(400);
      if (mouse && hi >= 0) hintMark = hi;   // the hint line moves the buttons: the answer reads positions logged after it (when the build logs them)
    }
    const tries = step === 'reveal' ? (kind === 'fill_in' ? 3 : 2) : step === 'wrongright' ? 1 : 0;
    for (let t = 0; t < tries; t++) {
      const m0 = lines.length;
      await answer(q, false, mouse, qi, t);
      if (t < tries - 1 || step !== 'reveal') {
        const why = await wait(/^WT_SUBJ_WHY/, 4000, m0);
        check(why >= 0, `${label} song ${song + 1} (${kind}): a wrong try shows its line (${why >= 0 ? lines[why].slice(0, 80) : 'none'})`);
        if (song === 1 && shotKinds) await shot(`11B_wrong_${kind}.png`);
        await sleep(400);
      }
    }
    if (step !== 'reveal') await answer(q, true, mouse, qi, 0, hintMark != null && posAfterPick !== false ? hintMark : null);
    const ri = await wait(/^WT_SONG_RESULT/, 8000, qi);
    const kindRes = ri >= 0 ? /kind=(\w+)/.exec(lines[ri])[1] : 'none';
    const want = step === 'right' ? 'clean' : step === 'hint' ? 'hinted' : step === 'reveal' ? 'revealed' : 'wrong';
    check(kindRes === want, `${label} song ${song + 1} (${kind}, ${mouse ? 'mouse' : 'keyboard'}): ${want} (${kindRes})`);
    check((await wait(/^WT_SUBJ_RESULT/, 3000, qi)) >= 0, `${label} song ${song + 1}: the explanation shows after the answer`);
    earned += pay[kindRes] || 0;
    results.push(kindRes);
    song++;
    await sleep(700);
    if (mouse) { const np = xy(last(/^WT_NEXT/)); if (np) await click(np); else await key('Enter'); }
    else await key('Enter', 300);
  }
  return { kinds, earned, results, songs: song, ids };
}

// ---------------------------------------------------------------- science at the lab, keyboard alone
console.log('science at the lab (keyboard)');
await walk(lots.science.sx, lots.science.sz);
await sleep(800);
await shot('11B_lab.png');
mark = lines.length;
await key('e', 400);
check((await wait(/^WT_SUBJ_TALK subject=science open=true/, 5000, mark)) >= 0, 'E beside the scientist opens their card');
await key('Enter', 400);
check((await wait(/^WT_SUBJ_ROUND subject=science/, 5000, mark)) >= 0, 'Enter on "let\'s go" starts a round of 5');
const sci = await round('science', ['right', 'wrongright', 'hint', 'right', 'reveal'], false, true);
const sciDone = await wait(/^WT_SUBJ_DONE subject=science/, 15000, mark);
check(sciDone >= 0, 'the science round ends with the scientist\'s card');
const sciCoins = sciDone >= 0 ? +/coins=(\d+)/.exec(lines[sciDone])[1] : -1;
// 12X.3 (lead): in season one song in five can be a seasonal question of another kind, so a round holding one may show four kinds
const sciSeasonal = sci.ids.some(i => /\.xmas\./.test(i));
check(new Set(sci.kinds).size === 5 || (sciSeasonal && new Set(sci.kinds).size >= 4), `the round asked all five kinds${sciSeasonal ? ' (or four, with a seasonal question)' : ''} (${sci.kinds.join(', ')})`);
check(sciCoins === sci.earned, `science coins: ${sciCoins} = 4 first try, 2 hinted, 0 a miss (${sci.results.join(', ')} -> ${sci.earned})`);
await sleep(600);
await shot('science_done.png');
mark = lines.length;
let b = button('bye');
if (b) await click(b); else await key('Escape', 300);
await sleep(1200);
{ const m = lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 3000, m); check(i >= 0 && /mode=Free/.test(lines[i]), '"bye" closes the panel and she can walk'); }

// ---------------------------------------------------------------- social studies at the library, mouse alone
console.log('social studies at the library (mouse)');
await walk(lots.social_studies.sx, lots.social_studies.sz - 3);
await sleep(900);
await shot('11B_library.png');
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
const ss = await round('social', ['right', 'wrongright', 'right', 'hint', 'right'], true, false);
const ssDone = await wait(/^WT_SUBJ_DONE subject=social_studies/, 15000, mark);
check(ssDone >= 0, 'the social studies round ends with the librarian\'s card');
const ssCoins = ssDone >= 0 ? +/coins=(\d+)/.exec(lines[ssDone])[1] : -1;
check(ssCoins === ss.earned, `social studies coins: ${ssCoins} (${ss.results.join(', ')} -> ${ss.earned})`);
await sleep(500);
b = button('bye');
if (b) await click(b); else await key('Escape', 300);
await sleep(1500);

// ---------------------------------------------------------------- the save, and a reload
const after = await saved();
const endCoins = after && after.fans ? after.fans.coins || 0 : null;
if (startCoins !== null) check(endCoins === startCoins + sciCoins + ssCoins, `the save's coins went up by the rounds' coins (${startCoins} -> ${endCoins})`);
const skillKeys = after ? Object.keys(after.skills || {}) : [];
check(skillKeys.some(k => k.startsWith('sci:')) && skillKeys.some(k => k.startsWith('ss:')), `unit records in the save (${skillKeys.filter(k => /^(sci|ss):/.test(k)).join(', ')})`);
mark = lines.length;
await page.goto(world.url + '?wt_test=1&wt_subjects=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 150000, mark)) >= 0, 'the game is ready again after a reload');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 60000, mark)) >= 0, 'the reload resumes on the hub');
check((await wait(/^WT_SUBJ_LOTS .*science=.*:open/, 20000, mark)) >= 0, 'the lab and the library are back after the reload');
await sleep(1500);
const back = await saved();
check(back && back.fans && back.fans.coins === endCoins, `the coins survive the reload (${back && back.fans ? back.fans.coins : '?'})`);
check(back && Object.keys(back.skills || {}).filter(k => /^(sci|ss):/.test(k)).length === skillKeys.filter(k => /^(sci|ss):/.test(k)).length, 'the unit records survive the reload');

const bad = errs.filter(e => !/favicon|404/.test(e));
check(bad.length === 0, `no console errors (${bad.slice(0, 3).join(' | ')})`);
await browser.close();
world.close && world.close();
console.log(fails.length ? `\nFAILED: ${fails.length}\n- ` + fails.join('\n- ') : '\nall subject checks passed');
process.exit(fails.length ? 1 : 0);
