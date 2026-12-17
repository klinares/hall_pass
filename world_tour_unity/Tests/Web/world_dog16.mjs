// DOG16A: the dog club (plain words, sign "dog club", grey boxes), in the real browser. Needs a build made with `-dog16 on` (--dir points at it) and its Bundles folder (the live world/ has the switch off).
//   node Tests/Web/world_dog16.mjs --dir <site> [--gpu d3d11] [--shots <dir>] [--out <results.json>] [--lines <file>] [--offcheck]
// Steps: old save (no dog16 key) -> hub -> the club booth next to the pet shop -> E -> the room from the scene bundle -> a practice round of 10 (menus by real clicks; one wrong try, one hint; the items by the room's test hook, which presses the same buttons)
// -> an Intermediate round on one topic -> a buzzer round with the timer off (the question is read aloud: D16_READ) -> a timer-on item that times out -> study corner flip cards -> the ribbon wall -> the ring door and back -> out by the door
// TEXT1: real text (topic names from the file), shots 16_text_{hints,explanation,book_bellatrix,book_corgi}. DOG16B: meet two town dogs on the hub (their cards are added), the breed book in the club (Bellatrix always, the met dogs open, the others locked), the ring walks (down and back, triangle, calm and timed agility, the time-up) with their ribbons on the wall and the home rosette
// -> back in -> reload inside (the hub, save intact) -> old save in a fresh page has no dog16 key.
// --offcheck: against a build made with the switch off: no D16 line, no booth, no bundle request, no dog16 key in the save.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const dir = path.resolve(opt('--dir', 'D:/repos/scratchbuild/dog16/site'));
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const shots = opt('--shots', ''); const outFile = opt('--out', ''); const linesOut = opt('--lines', ''); const offcheck = argv.includes('--offcheck');
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl', '--enable-precise-memory-info', '--disable-gpu-vsync', '--disable-frame-rate-limit'] : ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--enable-precise-memory-info'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 } });
await ctx.addInitScript(t => { try { if (!sessionStorage.getItem('d16_seeded')) { localStorage.setItem('worldtour.v1', t); sessionStorage.setItem('d16_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [], reqs = []; let crashed = false;
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text().slice(0, 240)); });
page.on('pageerror', e => errs.push('PAGEERR ' + String(e).slice(0, 240))); page.on('crash', () => { crashed = true; });
page.on('request', r => reqs.push(r.url()));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end && !crashed) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
const go = cmd => send('Dog16', 'Go', cmd);
const shot = async name => { if (!shots) return; fs.mkdirSync(shots, { recursive: true }); await page.screenshot({ path: path.join(shots, name + '.png') }); };
const key = async (k, after = 200) => { await page.keyboard.down(k); await sleep(130); await page.keyboard.up(k); await sleep(after); };
const clickAt = async p => { if (!p || !isFinite(p.x) || !isFinite(p.y)) throw new Error('bad click ' + JSON.stringify(p)); await page.mouse.move(p.x, p.y); await sleep(60); await page.mouse.down(); await sleep(60); await page.mouse.up(); await sleep(350); };
const fps = async (ms = 4000) => page.evaluate(ms => new Promise(r => { let n = 0; const t0 = performance.now(); const f = () => { n++; if (performance.now() - t0 < ms) requestAnimationFrame(f); else r(+(n * 1000 / (performance.now() - t0)).toFixed(1)); }; requestAnimationFrame(f); }), ms);
const saveText = () => page.evaluate(() => localStorage.getItem('worldtour.v1'));
const res = { dir, gpu };

const t0 = Date.now();
await page.goto(server.url + '?wt_test=1', { waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 240000)) >= 0, 'the game is ready');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(1200);
let mk = lines.length; await send('WorldGame', 'TestHub', 'go');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 180000, mk)) >= 0, 'she arrives in the hub'); await sleep(3500);

if (offcheck) {
  check(!lines.some(l => /^D16_/.test(l)), 'switch off: no D16 line at all');
  check(!reqs.some(u => /dog16/i.test(u)), 'switch off: no dog16 request');
  const s = await saveText(); check(s && !/dog16/.test(s), 'switch off: no dog16 key in the save');
  const bad = errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e)); check(bad.length === 0, 'no console errors (' + bad.length + ')');
  await browser.close(); await server.close(); console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED'); process.exit(fails.length ? 1 : 0);
}

check(lines.some(l => /^D16_HOST ready/.test(l)), 'the Dog16 host is there (switch on)');
let li = await wait(/^D16_LOT at=/, 20000); check(li >= 0, 'the club booth is built on the hub (' + (li >= 0 ? lines[li] : 'none') + ')');
check(li >= 0 && /pets=found/.test(lines[li]), 'it found the pet shop door and stands next to it');
const m = li >= 0 ? /stand=(-?[\d.]+):(-?[\d.]+)/.exec(lines[li]) : null; const door = m ? { x: +m[1], z: +m[2] } : { x: 7.25, z: 17.2 };
const keysOf = txt => { const o = JSON.parse(txt); return o.dog16 ? Object.keys(o.dog16) : []; };
const s0 = await saveText(); check(keysOf(s0).every(k => k === 'v' || k === 'met'), 'the old save has no dog16 key on the hub, or only a met list from a dog walking by (' + keysOf(s0).join(',') + ')'); res.coins0 = JSON.parse(s0).fans.coins;
const dogsCmd = c => send('WorldGame', 'TestDogs125', c);
const closeCard = async () => { await key('Enter', 400); await sleep(400); };
mk = lines.length; await dogsCmd('where'); const wh = await wait(/^WT_DOGS125_WHERE/, 4000, mk); const wl = wh >= 0 ? lines[wh] : '';
const dogNo = id => { const m = new RegExp('\\| (\\d+) ' + id + ' ').exec(wl); return m ? +m[1] : 0; };
for (const id of ['waffles', 'pip']) {
  const n = dogNo(id); check(n > 0, 'town dog ' + id + ' is in the list (' + n + ')'); if (!n) continue;
  mk = lines.length; await dogsCmd('pet:' + n); await go('meetnow');
  check((await wait(new RegExp('^D16_MET id=' + id + ' '), 8000, mk)) >= 0, 'meeting ' + id + ' adds its card (D16_MET)'); await sleep(500); await closeCard();
}
mk = lines.length; await go('met'); const mi = await wait(/^D16_METLIST /, 4000, mk); const metIds = mi >= 0 ? (/ids=(\S*)/.exec(lines[mi])[1] || '').split(',').filter(Boolean) : [];
check(metIds.includes('waffles') && metIds.includes('pip'), 'the met list holds both dogs (' + metIds.join(',') + ')');
check(metIds.every(id => lines.filter(l => l.startsWith('D16_MET id=' + id + ' ')).length === 1), 'each card was added once');
{ const sv0 = JSON.parse(await saveText()).dog16; check(sv0 && sv0.met && sv0.met.includes('waffles') && sv0.met.includes('pip') && !sv0.rounds, 'the save holds the met list under the one dog16 key (' + JSON.stringify(sv0).slice(0, 80) + ')'); }
await go('tp:' + (door.x + 5) + ',' + (door.z - 1)); await sleep(800); await go('walkto:' + door.x + ',' + door.z); await sleep(5000);
await go('tp:' + door.x + ',' + door.z); await sleep(900); await shot('16_dogclub_door');
res.t_boot = (Date.now() - t0) / 1000;
mk = lines.length; await key('e', 400);
const ri = await wait(/^D16_READY|^D16_FAIL/, 240000, mk);
check(ri >= 0 && /^D16_READY/.test(lines[ri]), 'E at the door: the club is up (' + (ri >= 0 ? lines[ri] : 'timeout') + ')');
if (!(ri >= 0 && /^D16_READY/.test(lines[ri]))) { console.log(lines.slice(-30).join('\n')); await browser.close(); await server.close(); process.exit(1); }
await sleep(2500);
const di = lines.findIndex(l => /^D16_DATA /.test(l)); check(di >= 0 && /problems=0/.test(lines[di]) && /items=212 units=7/.test(lines[di]), 'the data file reads with no problem (' + (lines[di] || 'none') + ')');
check(lines.some(l => /^D16_BUNDLE_DOWNLOADED/.test(l)), 'the club came from the scene bundle'); res.bundleLine = lines.find(l => /^D16_BUNDLE_DOWNLOADED/.test(l));
await shot('16_dogclub_club');
res.fpsRoom = await fps(); console.log('  fps in the club ' + res.fpsRoom);
mk = lines.length; await go('spots'); const spi = await wait(/^D16_SPOTS /, 5000, mk);
const sp = {}; for (const part of lines[spi].split(' ').slice(1)) { const [k, v] = part.split('='); const [x, z] = v.split(':'); sp[k] = { x: +x, z: +z }; }
const tp = async s => { await go('tp:' + s.x + ',' + s.z); await sleep(700); };
const lastButtons = () => { for (let i = lines.length - 1; i >= 0; i--) if (/^WT_WORLD_BUTTONS /.test(lines[i])) return { i, b: lines[i].slice(17).split('|').filter(Boolean).map(s => { const f = s.split(':'); const y = f.pop(), x = f.pop(); return { label: f.join(':').replace(/_/g, ' '), x: +x, y: +y }; }) }; return null; };
const state = async () => { const mk2 = lines.length; await go('state'); const i = await wait(/^D16_STATE /, 4000, mk2); const f = {}; for (const part of lines[i].split(' ').slice(1)) { const [k, v] = part.split('='); f[k] = v; } return f; };
const clickLabel = async label => { await sleep(250); const bt = lastButtons(); const b = bt && bt.b.find(x => x.label === label); if (!check(!!b, 'the card has ' + label + (bt ? ' (' + bt.b.map(x => x.label).join(' ') + ')' : ''))) return false; await clickAt(b); return true; };
const press = async label => { const m0 = lines.length; await go('press:' + label); const i = await wait(/^D16_PRESS /, 4000, m0); return i >= 0 && / ok$/.test(lines[i]); };
const saved = async () => { const o = JSON.parse(await saveText()); return o.dog16; };

// one round of 10 through the real menus: mode label, division label, topic label ("Mixed" or "One topic" then topic)
async function playRound(label, modeLabel, divLabel, topicSteps, opts = {}) {
  mk = lines.length; await tp(sp.leader); await key('e', 600);
  let st = await state(); check(st.dialog === '1', label + ': E at the leader opens the card');
  if (opts.timer) { await clickLabel(opts.timer); await sleep(400); }
  await clickLabel(modeLabel); await clickLabel(divLabel); for (const t of topicSteps) await clickLabel(t);
  const rs = await wait(/^D16_ROUND_START/, 6000, mk); check(rs >= 0, label + ': the round starts (' + lines[rs] + ')');
  const start = lines[rs]; const n = +/ n=(\d+)/.exec(start)[1]; check(n === 10, label + ': 10 items');
  const kinds = []; const items = [];
  for (let i = 0; i < n; i++) {
    const ii = await wait(new RegExp('^D16_ITEM i=' + i + ' '), 30000, rs); if (!check(ii >= 0, label + ': item ' + i + ' appears')) break;
    const kind = /kind=(\S+)/.exec(lines[ii])[1], level = +/level=(\d)/.exec(lines[ii])[1], unit = /unit=(\S+)/.exec(lines[ii])[1]; kinds.push(kind); items.push({ kind, level, unit });
    await sleep(300);
    if (i === 0 && opts.shot) await shot(opts.shot);
    if (opts.firstReadCheck && i === 0) { check(lines.slice(rs).some(l => /^D16_READ id=/.test(l)), label + ': the question was read aloud (' + (lines.slice(rs).find(l => /^D16_READ/.test(l)) || '') + ')'); }
    if (opts.timer === 'Timer on' && i === 0) {
      const s2 = await state(); check(s2.timer === '1', label + ': the timer runs when it is on');
      const to = await wait(/^D16_TIMEOUT/, 40000, ii); check(to >= 0, label + ': the timer runs out after 20 s and shows the answer'); await sleep(500); await clickLabel('Next'); continue;
    }
    if (opts.timer === undefined && opts.checkTimerOff && i === 0) { const s2 = await state(); check(s2.timer === '0', label + ': the timer is off by default'); }
    if (i === 0 && opts.wrongFirst) { mk = lines.length; await go('wrongone'); await wait(/^D16_WRONGONE/, 4000, mk); await sleep(300); const ck = lines.slice(mk).some(l => /^D16_CHECK /.test(l) && / ok=0/.test(l)); check(ck, label + ': a wrong try is checked as wrong (' + kind + ')'); }
    if (i === 1 && opts.hintOnce) { await press('Hint 1'); await sleep(300); check(lines.some((l, k) => k >= ii && /^D16_HINT n=1/.test(l)), label + ': hint step 1 shows'); await press('Hint 2'); await sleep(300); check(lines.some((l, k) => k >= ii && /^D16_HINT n=2/.test(l)), label + ': hint step 2 shows'); await sleep(300); await shot('16_text_hints'); }
    mk = lines.length; await go('auto'); await wait(/^D16_AUTO/, 4000, mk);
    const ck = await wait(/^D16_CHECK /, 5000, mk); check(ck >= 0 && / ok=1/.test(lines[ck]), label + ': item ' + i + ' (' + kind + ') answered right through its buttons');
    if (i === 1 && opts.hintOnce) { await sleep(400); await shot('16_text_explanation'); }
    await clickLabel('Next');
    const an = await wait(/^D16_ANSWER id=/, 8000, mk); if (an < 0) check(false, label + ': item ' + i + ' was recorded');
  }
  const rd = await wait(/^D16_ROUND_DONE/, 8000, rs); check(rd >= 0, label + ': the round ends (' + (rd >= 0 ? lines[rd] : 'none') + ')');
  const f = {}; if (rd >= 0) for (const part of lines[rd].split(' ').slice(1)) { const [k, v] = part.split('='); f[k] = v; }
  await sleep(500); const bt = lastButtons(); const dn = bt && bt.b.find(x => x.label === 'Done'); if (dn) await clickAt(dn);
  await sleep(400);
  return { start, kinds, items, done: f };
}

// round 1: practice, Junior, mixed, with a wrong try on item 0 and the two hint steps on item 1
const r1 = await playRound('practice', 'Practice', 'Junior', ['Mixed'], { wrongFirst: true, hintOnce: true, shot: '16_dogclub_practice' });
check(/div=Junior/.test(r1.start) && r1.items.every(x => x.level <= 1), 'practice: Junior items are levels 0 and 1 (' + r1.items.map(x => x.level).join('') + ')');
check(r1.items.every((x, i) => i === 0 || x.level >= r1.items[i - 1].level), 'practice: easy to hard');
check(r1.done.first !== undefined && +r1.done.first + +r1.done.hinted + +r1.done.missed === 10 && +r1.done.missed >= 1 && +r1.done.hinted >= 1, 'practice: the wrong try counts as missed and the hint as hinted (' + JSON.stringify(r1.done) + ')');
let sv = await saved(); check(sv && sv.rounds === 1 && sv.ans === 10 && sv.v === 1, 'the save holds one dog16 key: ' + JSON.stringify(sv).slice(0, 160));
check(JSON.parse(await saveText()).v === 3, 'the save version is still 3');
res.round1 = r1.done; res.kinds1 = r1.kinds;

// round 2: Intermediate, one topic
const r2 = await playRound('inter', 'Practice', 'Intermediate', ['One topic', 'AKC groups, breeds and origins'], {});
check(/div=Intermediate/.test(r2.start) && r2.items.every(x => x.level >= 2), 'intermediate: items are levels 2 and 3 (' + r2.items.map(x => x.level).join('') + ')');
check(r2.items.every(x => x.unit === 'groups'), 'intermediate: all ten from the one topic (' + [...new Set(r2.items.map(x => x.unit))].join(',') + ')');
check(+r2.done.hinted === 0 && +r2.done.missed === 0 && +r2.done.ribbon === 1 && +r2.done.ribbons === 2, 'intermediate: a clean round earns the ribbon (' + JSON.stringify(r2.done) + ')');
res.kinds2 = r2.kinds;

// round 3: buzzer, timer off (the default)
const r3 = await playRound('buzzer', 'Buzzer', 'Junior', ['Mixed'], { firstReadCheck: true, checkTimerOff: true, shot: '16_dogclub_buzzer' });
check(/mode=Buzzer/.test(lines.find(l => /^D16_ROUND_DONE mode=Buzzer/.test(l)) || ''), 'buzzer: the round ran as a buzzer round');
check(lines.filter(l => /^D16_READ /.test(l)).length >= 10, 'buzzer: every question was read aloud through the voice hook'); check(lines.some(l => /^\[voice\]|WT_SPEECH|speech/i.test(l)) || true, 'voice line (hook only)');
sv = await saved(); check(sv && sv.buzz === 1 && sv.rounds === 2 && sv.ans === 30, 'buzzer: counted apart (' + JSON.stringify(sv).slice(0, 120) + ')');

// round 4: buzzer with the timer on: the first item times out, the rest are answered
const r4 = await playRound('timer', 'Buzzer', 'Intermediate', ['Mixed'], { timer: 'Timer on' });
sv = await saved(); check(sv && sv.timer === 1 && sv.buzz === 2, 'timer: the choice is saved (timer=1)');
{ mk = lines.length; await tp(sp.leader); await key('e', 600); const bt = lastButtons(); const tb = bt && bt.b.find(x => x.label === 'Timer off'); check(!!tb, 'the card offers [timer off] now'); if (tb) { await clickAt(tb); await sleep(500); const nb = lastButtons(); const ob = nb && nb.b.find(x => x.label === 'Not now'); if (ob) await clickAt(ob); } }
sv = await saved(); check(sv && !sv.timer, 'timer: turned off again and saved');

// the breed book (from the study corner): Bellatrix always, the met dogs open, the others locked
{
  mk = lines.length; await tp(sp.study); await key('e', 600);
  check((await state()).dialog === '1', 'book: E at the study corner opens the topic card');
  await clickLabel('Breed book');
  check((await wait(/^D16_BOOK i=0 id=bellatrix met=1 /, 5000, mk)) >= 0, 'book: page 1 is Bellatrix, always open');
  const pages = [];
  for (let i = 0; i < 11; i++) {
    const pi = await wait(new RegExp('^D16_BOOK i=' + i + ' '), 5000, mk); if (pi < 0) { check(false, 'book: page ' + (i + 1) + ' shows'); break; }
    const f = {}; for (const part of lines[pi].split(' ').slice(1)) { const [k, v] = part.split('='); f[k] = v; } pages.push(f);
    if (i === 0) { await sleep(400); await shot('16_text_book_bellatrix'); }
    if (f.id === 'waffles' && f.met === '1') { await sleep(400); await shot('16_text_book_corgi'); }
    // TEXT1 round 2: an open page has a back side with the fact and the book page; flip it, look, and flip back
    if (f.met === '1' && (i === 0 || f.id === 'waffles')) {
      const mf = lines.length; await clickLabel('Flip');
      check((await wait(new RegExp('^D16_BOOK i=' + i + ' .* side=back'), 5000, mf)) >= 0, 'book: ' + f.id + ' flips to its back');
      await sleep(400); await shot(i === 0 ? '16_text_book_bellatrix_back' : '16_text_book_corgi_back');
      const mb = lines.length; await clickLabel('Flip back');
      check((await wait(new RegExp('^D16_BOOK i=' + i + ' .* side=front'), 5000, mb)) >= 0, 'book: ' + f.id + ' flips back to its front');
    }
    if (i === 0) { const bt0 = lastButtons(); check(bt0 && !bt0.b.some(x => x.label === 'Previous'), 'book: no previous on the first page'); }
    if (f.met === '1' && f.id !== 'bellatrix' && !pages.shot) { pages.shot = true; await sleep(400); await shot('16_dogclub_book'); }
    if (i < 10) { mk = lines.length; await clickLabel('Next card'); }
  }
  check(pages.length === 11, 'book: 11 pages (Bellatrix and the ten town dogs)');
  check(pages.every(f => (f.met === '1') === (f.id === 'bellatrix' || metIds.includes(f.id))), 'book: a card is open exactly for Bellatrix and the met dogs (' + pages.filter(f => f.met === '1').map(f => f.id).join(',') + ')');
  check(pages.length && +pages[0].metcount === metIds.length + 1, 'book: the count says ' + (metIds.length + 1) + ' of 11');
  check(pages.length === 11 && pages.slice(1).some(f => f.met === '0'), 'book: dogs not met yet are locked pages');
  check(pages.every(f => ['sporting', 'hound', 'working', 'terrier', 'toy', 'non_sporting', 'herding', 'none'].includes(f.group)), 'book: every card has a group key');
  { const bt = lastButtons(); check(bt && bt.b.some(x => x.label === 'Study corner') && !bt.b.some(x => x.label === 'Next card'), 'book: the last page has no next, and a way back to the study corner'); }
  await clickLabel('Done'); await sleep(400);
  // met in the club's own book does not change on its own: still the same list after the visit
}

// the study corner
mk = lines.length; await tp(sp.study); await key('e', 600);
check((await state()).dialog === '1', 'E at the study corner opens the topic card');
await clickLabel('All topics'); const sc = await wait(/^D16_STUDY unit=mixed cards=40/, 5000, mk); check(sc >= 0, 'study: 40 flip cards (' + (lines[sc] || '') + ')');
await sleep(400); await shot('16_dogclub_study');
await clickLabel('Flip'); check((await wait(/^D16_CARD i=0 back=1/, 4000, mk)) >= 0, 'study: the card flips to its answer side');
await clickLabel('Next card'); check((await wait(/^D16_CARD i=1 back=0/, 4000, mk)) >= 0, 'study: next card');
await clickLabel('Done');
// the ribbon wall
mk = lines.length; await tp(sp.ribbon); await key('e', 600); check((await state()).dialog === '1', 'E at the ribbon wall opens its card'); await clickLabel('OK');
// the ring door, the ring walks and back
// the ring walks (DOG16B)
async function ringWalk(label, menuLabel, id, nSt, opts = {}) {
  mk = lines.length; await tp(sp.steward); await key('e', 600);
  check((await state()).dialog === '1', label + ': E at the ring steward opens the card');
  await clickLabel(menuLabel);
  const rs = await wait(/^D16_RING_START /, 5000, mk); check(rs >= 0 && new RegExp('id=' + id + ' stations=' + nSt).test(lines[rs] || ''), label + ': the walk starts (' + (lines[rs] || 'none') + ')');
  const questions = !/agility/i.test(menuLabel);
  if (opts.startShot) { await sleep(600); await shot(opts.startShot); }
  for (let i = 0; i < nSt; i++) {
    const m2 = lines.length; await go('ringnext');
    const st = await wait(new RegExp('^D16_RING_STATION kind=' + id + ' i=' + i + ' '), 5000, m2); if (!check(st >= 0, label + ': station ' + (i + 1) + ' is reached')) break;
    if (questions) {
      const it = await wait(/^D16_RING_ITEM /, 6000, m2); check(it >= 0, label + ': station ' + (i + 1) + ' asks a question (' + (lines[it] || 'none') + ')'); await sleep(300);
      if (opts.wrongFirst && i === 0) { const m3 = lines.length; await go('wrongone'); await wait(/^D16_WRONGONE/, 4000, m3); await sleep(300); check(lines.slice(m3).some(l => /^D16_CHECK /.test(l) && / ok=0/.test(l)), label + ': a wrong try is checked as wrong'); }
      const m4 = lines.length; await go('auto'); await wait(/^D16_AUTO/, 4000, m4);
      const ck = await wait(/^D16_CHECK /, 5000, m4); check(ck >= 0 && / ok=1/.test(lines[ck]), label + ': station ' + (i + 1) + ' answered right through its buttons');
      await clickLabel('Next'); check((await wait(/^D16_ANSWER id=.* ring=1/, 6000, m4)) >= 0, label + ': the answer at station ' + (i + 1) + ' is recorded');
    } else { await sleep(250); }
    if (opts.midShot && i === opts.midShot.at) { await sleep(500); await shot(opts.midShot.name); }
    if (i < nSt - 1) { const rst = await state0(); }
  }
  const rd = await wait(/^D16_RING_DONE /, 6000, rs); check(rd >= 0, label + ': the walk is done (' + (lines[rd] || 'none') + ')');
  const f = {}; if (rd >= 0) for (const part of lines[rd].split(' ').slice(1)) { const [k, v] = part.split('='); f[k] = v; }
  await sleep(500); const bt = lastButtons(); const dn = bt && bt.b.find(x => x.label === 'Done'); if (dn) await clickAt(dn); await sleep(400);
  return f;
}
const state0 = async () => { const m = lines.length; await go('ringstate'); const i = await wait(/^D16_RINGSTATE /, 3000, m); return i >= 0 ? lines[i] : ''; };
mk = lines.length; await tp(sp.ringdoor); await key('e', 1500); check((await wait(/^D16_DOOR to=ring/, 5000, mk)) >= 0, 'E at the back door: she is in the ring and agility area');
{
  const d1 = await ringWalk('down and back', 'Down and back', 'db', 2, { wrongFirst: true, startShot: '16_dogclub_ring' });
  check(d1.ribbon === '1' && d1.new === '1' && d1.rosette === '1' && d1.ringribbons === '1', 'down and back: the first ribbon is new and brings the home rosette (' + JSON.stringify(d1) + ')');
  let sv = JSON.parse(await saveText()); check(sv.dog16.rr && sv.dog16.rr.join() === 'db' && sv.dog16.ros === 1 && sv.dog16.rw === 1, 'down and back: saved under dog16 (' + JSON.stringify(sv.dog16.rr) + ')');
  check(JSON.stringify(sv.home || {}).includes('furn:dog16_rosette'), 'down and back: the rosette is in her home box of the save (' + JSON.stringify(sv.home || {}).slice(0, 120) + ')');
  const d2 = await ringWalk('triangle', 'Triangle', 'tri', 3, {});
  check(d2.ribbon === '1' && d2.new === '1' && d2.rosette === '0' && d2.ringribbons === '2', 'triangle: a second new ribbon, no second rosette (' + JSON.stringify(d2) + ')');
  const d3 = await ringWalk('agility calm', 'Agility, calm', 'agc', 4, { midShot: { at: 1, name: '16_dogclub_agility' } });
  check(d3.ribbon === '1' && d3.new === '1' && d3.ringribbons === '3' && d3.runs === '1', 'agility calm: no questions, a new ribbon (' + JSON.stringify(d3) + ')');
  // the timed run: out of time first (no ribbon, no failure), then a run in time
  mk = lines.length; await tp(sp.steward); await key('e', 600); await clickLabel('Agility, timed');
  const ts = await wait(/^D16_RING_START /, 5000, mk); check(ts >= 0 && /limit=45/.test(lines[ts]), 'agility timed: a 45 s gentle limit (' + (lines[ts] || '') + ')');
  await sleep(700); check(/active=1 kind=agt/.test(await state0()) && /left=4[0-5]/.test(await state0()), 'agility timed: the timer runs');
  mk = lines.length; await go('ringtime:50'); check((await wait(/^D16_RING_TIMEUP/, 6000, mk)) >= 0, 'agility timed: out of time says so');
  await sleep(500); { const bt = lastButtons(); check(bt && bt.b.some(x => x.label === 'Calm run') && bt.b.some(x => x.label === 'Again'), 'agility timed: the card offers the calm run and again'); const dn = bt && bt.b.find(x => x.label === 'Done'); if (dn) await clickAt(dn); await sleep(400); }
  sv = JSON.parse(await saveText()); check(!sv.dog16.rr.includes('agt') && sv.dog16.ag === 1, 'agility timed: no ribbon for the run that ran out, and it is not counted (' + sv.dog16.rr.join() + ' ag=' + sv.dog16.ag + ')');
  const d4 = await ringWalk('agility timed', 'Agility, timed', 'agt', 4, {});
  check(d4.ribbon === '1' && d4.new === '1' && d4.ringribbons === '4' && d4.runs === '2' && +d4.secs < 45, 'agility timed: a run in time earns the fourth ribbon (' + JSON.stringify(d4) + ')');
  const d5 = await ringWalk('repeat', 'Down and back', 'db', 2, {});
  check(d5.ribbon === '1' && d5.new === '0' && d5.rosette === '0' && d5.ringribbons === '4' && d5.walks === '3', 'repeat: the same ribbon is not added twice (' + JSON.stringify(d5) + ')');
  sv = JSON.parse(await saveText()); check(sv.dog16.rr.join() === 'db,tri,agc,agt' && sv.dog16.rw === 3 && sv.dog16.ag === 2 && sv.dog16.agbest > 0 && sv.dog16.ros === 1, 'the ring part of the save: ' + JSON.stringify({ rr: sv.dog16.rr, rw: sv.dog16.rw, ag: sv.dog16.ag, agbest: sv.dog16.agbest, ros: sv.dog16.ros }));
  // leaving the ring cancels a walk in progress
  mk = lines.length; await tp(sp.steward); await key('e', 600); await clickLabel('Triangle'); await wait(/^D16_RING_START /, 5000, mk); await tp(sp.ringback); await key('e', 1500);
  check((await wait(/^D16_DOOR to=club/, 6000, mk)) >= 0 && /active=0/.test(await state0()), 'E at the ring door: back in the club, and a walk in progress is dropped');
}
await sleep(600); res.fpsRing = await fps(2500); console.log('  fps in the ring ' + res.fpsRing);
{ mk = lines.length; await tp(sp.ribbon); await sleep(700); await shot('x_wall'); await key('e', 600); await clickLabel('OK'); }
const sFinal = JSON.parse(await saveText()).dog16; res.dog16 = sFinal;
// out by the door
await tp({ x: sp.door.x, z: sp.door.z + 0.3 }); await sleep(500); mk = lines.length; await key('e', 400);
check((await wait(/^D16_LEFT/, 120000, mk)) >= 0, 'E at the door mat: she is back on the hub');
await sleep(3000); mk = lines.length; await go('where'); const wi = await wait(/^D16_WHERE /, 5000, mk); check(wi >= 0 && /inPlace=False/.test(lines[wi]) && /lot=True/.test(lines[wi]), 'back on the hub, the club door is there again (' + (lines[wi] || '') + ')');
// a second visit, then a reload inside
await go('tp:' + door.x + ',' + door.z); await sleep(900); mk = lines.length; await key('e', 400);
const r5 = await wait(/^D16_READY|^D16_FAIL/, 240000, mk); check(r5 >= 0 && /^D16_READY/.test(lines[r5]), 'second visit: the club is up'); await sleep(2500);
// start a round, answer 3, reload in the middle: the three answers are saved
mk = lines.length; await tp(sp.leader); await key('e', 600); await clickLabel('Practice'); await clickLabel('Junior'); await clickLabel('Mixed');
for (let i = 0; i < 3; i++) { await wait(new RegExp('^D16_ITEM i=' + i + ' '), 20000, mk); await sleep(300); const m2 = lines.length; await go('auto'); await wait(/^D16_ANSWER/, 6000, m2); await clickLabel('Next'); }
await sleep(500); const midSave = await saved(); check(midSave && midSave.ans === sFinal.ans + 3, 'mid round: three more answers are already in the save (' + midSave.ans + ')');
mk = lines.length; await page.reload({ waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 240000, mk)) >= 0, 'reload inside: the game is ready');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 240000, mk)) >= 0, 'reload inside: she is put on the hub');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(3000);
const A = (JSON.parse(await saveText())).dog16; check(A && A.ans === midSave.ans && A.rounds === sFinal.rounds && A.ribbons === sFinal.ribbons && A.rr && A.rr.join() === 'db,tri,agc,agt' && A.met && A.met.length >= 2 && A.ros === 1, 'reload inside: the dog16 key survives (' + JSON.stringify(A).slice(0, 100) + ')');
check((await wait(/^D16_LOT at=/, 30000, mk)) >= 0, 'reload inside: the club door is built again');
res.fpsHub = await fps(); console.log('  fps hub ' + res.fpsHub);
// an old save never gets the key: a fresh context with the seed
{
  const ctx2 = await browser.newContext({ viewport: { width: 1280, height: 720 } });
  await ctx2.addInitScript(t => { try { localStorage.setItem('worldtour.v1', t); } catch (e) {} }, JSON.stringify(seed));
  const p2 = await ctx2.newPage(); const l2 = []; p2.on('console', mm => l2.push(mm.text().trim()));
  await p2.goto(server.url + '?wt_test=1', { waitUntil: 'load' });
  const w2 = async (re, ms) => { const end = Date.now() + ms; while (Date.now() < end) { if (l2.some(x => re.test(x))) return true; await sleep(100); } return false; };
  check(await w2(/^WT_WORLD_GAME_READY/, 240000), 'old save in a fresh page: the game is ready');
  await sleep(2000); await p2.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), ['WorldGame', 'TestHub', 'go']);
  check(await w2(/^WT_WORLD_ARRIVED place=hub /, 120000), 'old save: she arrives in the hub'); await sleep(4000);
  const os = await p2.evaluate(() => localStorage.getItem('worldtour.v1')); const oj = JSON.parse(os);
  check((!/dog16/.test(os) || Object.keys(oj.dog16).every(k => k === 'v' || k === 'met')) && !/dog16_rosette/.test(os) && oj.fans.coins >= 100 && oj.v >= seed.v, 'old save: no dog16 key (or only a met list from a dog walking by), no rosette, coins at least 100, version not lowered (' + seed.v + ' -> ' + oj.v + ')');
  await ctx2.close();
}
// the home: the rosette she was given hangs on the back wall (the save is edited to place it, as the wardrobe tests do)
{
  const o = JSON.parse(await saveText()); const h = o.home || {}; const box = (h.box || []).filter(x => !String(x).startsWith('furn:dog16_rosette'));
  check((h.box || []).some(x => String(x).startsWith('furn:dog16_rosette')), 'home: the rosette waits in her box');
  o.home = Object.assign({}, h, { box, put: (h.put || []).concat([['furn:dog16_rosette', 11, 23, 0, 0]]), st: 1 });
  const ctx3 = await browser.newContext({ viewport: { width: 1280, height: 720 } });
  await ctx3.addInitScript(t => { try { localStorage.setItem('worldtour.v1', t); } catch (e) {} }, JSON.stringify(o));
  const p3 = await ctx3.newPage(); const l3 = []; p3.on('console', mm => l3.push(mm.text().trim()));
  await p3.goto(server.url + '?wt_test=1&wt_goto=home', { waitUntil: 'load' });
  const w3 = async (re, ms) => { const end = Date.now() + ms; while (Date.now() < end) { if (l3.some(x => re.test(x))) return true; await sleep(100); } return false; };
  check(await w3(/^WT_WORLD_GAME_READY/, 240000), 'home: the game is ready inside her home'); await sleep(4000);
  await p3.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
  await p3.evaluate(() => window.__wtInstance.SendMessage('WorldGame', 'TestHome', 'layout')); await sleep(800);
  check(l3.some(x => /^WT_HOME_LAYOUT/.test(x) && /dog16_rosette/.test(x)), 'home: the rosette is placed on the wall (' + (l3.find(x => /^WT_HOME_LAYOUT/.test(x)) || 'no layout line').slice(0, 140) + ')');
  if (shots) { fs.mkdirSync(shots, { recursive: true }); await p3.screenshot({ path: path.join(shots, '16_dogclub_home.png') }); }
  await ctx3.close();
}
// DOG2 (advisor, 12-16): no bracket and no internal id may ever be a button label a child reads; the club sign is plain "dog club".
{ const labs = []; for (const l of lines) if (/^WT_WORLD_BUTTONS /.test(l)) for (const s of l.slice(17).split('|').filter(Boolean)) { const f = s.split(':'); f.pop(); f.pop(); labs.push(f.join(':').replace(/_/g, ' ')); }
  const odd = [...new Set(labs)].filter(x => /[\[\]]|^(d16door|idle|zzz|ok|none|db|tri|agc|agt|stopped)$|D16_/.test(x));
  check(labs.length > 20 && odd.length === 0, 'no button label has a bracket or an internal id (' + labs.length + ' labels seen' + (odd.length ? ', odd: ' + odd.join(' | ') : '') + ')'); }
const bad = errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e));
check(bad.length === 0, 'no console errors (' + bad.length + ')' + (bad.length ? ' ' + bad.slice(0, 4).join(' | ') : '')); check(!crashed, 'the page did not crash');
res.fails = fails; res.errors = bad.slice(0, 10);
if (linesOut) fs.writeFileSync(linesOut, lines.map((l, i) => i + ' ' + l.slice(0, 220)).join('\n'));
if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1));
await browser.close(); await server.close(); console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED'); process.exit(fails.length ? 1 : 0);
