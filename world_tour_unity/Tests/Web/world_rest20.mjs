// REST20B: the cafe "The Encore Cafe" (grey-box loop), in the real browser. TEXT1: real text (labels Calm, Timed, Hint, OK), the leave-mid-shift confirm (No stays, Yes leaves and pays nothing), shot 20A_leave. Needs a build made with `-rest20 on` (--dir points at it) and its Bundles folder (the live world/ has the switch off).
//   node Tests/Web/world_rest20.mjs --dir <site> [--gpu d3d11] [--shots <dir>] [--out <results.json>] [--lines <file>] [--offcheck]
// Steps: the game boots on an old save (no rest20 key, 100 coins) and she arrives in the hub; the cafe door is built at the west end of the shop row; the key E at the door takes her (and Bellatrix and the camera) in through
// the bundle; a calm shift of 6 customers is played by real clicks and real E presses (one wrong first try, one hint), the coins and stars arrive at the shift end and match the save; a timed shift (2 customers); two more one-customer
// shifts show the cap (3 paid shifts a day, the 4th pays 0 coins and still gives stars); she leaves by the door mat; a reload inside puts her on the hub with the save intact; the old save without a shift has no rest20 key.
// --offcheck: against a build made with the switch off: no R20 lines, no lot, no bundle request, no rest20 key in the save.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const dir = path.resolve(opt('--dir', 'D:/repos/scratchbuild/rest20/site'));
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const shots = opt('--shots', ''); const outFile = opt('--out', ''); const linesOut = opt('--lines', ''); const offcheck = argv.includes('--offcheck');
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl', '--enable-precise-memory-info', '--disable-gpu-vsync', '--disable-frame-rate-limit', '--js-flags=--expose-gc'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--enable-precise-memory-info', '--js-flags=--expose-gc'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 } });
await ctx.addInitScript(t => { try { if (!sessionStorage.getItem('r20_seeded')) { localStorage.setItem('worldtour.v1', t); sessionStorage.setItem('r20_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [], reqs = []; let crashed = false;
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text().slice(0, 240)); });
page.on('pageerror', e => errs.push('PAGEERR ' + String(e).slice(0, 240))); page.on('crash', () => { crashed = true; });
page.on('request', r => reqs.push(r.url()));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end && !crashed) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
const go = cmd => send('Rest20', 'Go', cmd);
const shot = async name => { if (!shots) return; fs.mkdirSync(shots, { recursive: true }); await page.screenshot({ path: path.join(shots, name + '.png') }); };
const key = async (k, after = 200) => { await page.keyboard.down(k); await sleep(130); await page.keyboard.up(k); await sleep(after); };
const clickAt = async p => { if (!p || !isFinite(p.x) || !isFinite(p.y)) throw new Error('bad click ' + JSON.stringify(p) + ' | ' + lines.filter(l => /BUTTONS|^R20_Q/.test(l)).slice(-3).join(' // ')); await page.mouse.move(p.x, p.y); await sleep(140); await page.mouse.down(); await sleep(90); await page.mouse.up(); await sleep(200); };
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
  check(!lines.some(l => /^R20_/.test(l)), 'switch off: no R20 line at all');
  check(!reqs.some(u => /rest20|places\.json/i.test(u)), 'switch off: no bundle or index request');
  const s = await saveText(); check(s && !/rest20/.test(s), 'switch off: no rest20 key in the save');
  const bad = errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e)); check(bad.length === 0, 'no console errors (' + bad.length + ')');
  await browser.close(); await server.close(); console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED'); process.exit(fails.length ? 1 : 0);
}

check(lines.some(l => /^R20_HOST ready/.test(l)), 'the Rest20 host is there (switch on)');
let li = await wait(/^R20_LOT at=/, 20000); check(li >= 0, 'the cafe lot is built on the hub (' + (li >= 0 ? lines[li] : 'none') + ')');
const m = li >= 0 ? /stand=(-?[\d.]+):(-?[\d.]+)/.exec(lines[li]) : null; const door = m ? { x: +m[1], z: +m[2] } : { x: -31.7, z: 19.6 };
const s0 = await saveText(); check(!/rest20/.test(s0), 'the old save has no rest20 key on the hub'); res.coins0 = JSON.parse(s0).fans.coins;
// walk to the door by the game's own planner, then E
await go('tp:' + (door.x + 6) + ',' + door.z); await sleep(800); await go('walkto:' + door.x + ',' + door.z); await sleep(5000);
await go('tp:' + door.x + ',' + door.z); await sleep(900); await shot('20A_door');
res.t_boot = (Date.now() - t0) / 1000;
mk = lines.length; await key('e', 400);
const ri = await wait(/^R20_READY|^R20_FAIL/, 240000, mk);
check(ri >= 0 && /^R20_READY/.test(lines[ri]), 'E at the door: the room is up (' + (ri >= 0 ? lines[ri] : 'timeout') + ')');
if (!(ri >= 0 && /^R20_READY/.test(lines[ri]))) { console.log(lines.slice(-30).join('\n')); await browser.close(); await server.close(); process.exit(1); }
await sleep(2500);
const di = lines.findIndex(l => /^R20_DATA /.test(l)); check(di >= 0 && /problems=0/.test(lines[di]) && /dishes=12 questions=41/.test(lines[di]), 'the real-text file reads with no problem (' + (lines[di] || 'none') + ')');
check(lines.some(l => /^R20_BUNDLE_DOWNLOADED/.test(l)), 'the room came from the scene bundle'); res.bundleLine = lines.find(l => /^R20_BUNDLE_DOWNLOADED/.test(l));
await shot('20A_room');
res.fpsRoom = await fps(); console.log('  fps in the room ' + res.fpsRoom);
mk = lines.length; await go('pos'); const pi = await wait(/^R20_POS /, 5000, mk); check(pi >= 0 && /scene=Rest20 /.test(lines[pi]) && /dog /.test(lines[pi]), 'she is in the Rest20 scene with Bellatrix (' + lines[pi] + ')');
mk = lines.length; await go('spots'); const spi = await wait(/^R20_SPOTS /, 5000, mk);
const sp = {}; for (const part of lines[spi].split(' ').slice(1)) { const [k, v] = part.split('='); const [x, z] = v.split(':'); sp[k] = { x: +x, z: +z }; }
const tp = async s => { await go('tp:' + s.x + ',' + s.z); await sleep(700); };
const lastButtons = () => { for (let i = lines.length - 1; i >= 0; i--) if (/^WT_WORLD_BUTTONS /.test(lines[i])) return { i, b: lines[i].slice(17).split('|').filter(Boolean).map(s => { const f = s.split(':'); const y = f.pop(), x = f.pop(); return { label: f.join(':'), x: +x, y: +y }; }) }; return null; };
const lastQ = () => { for (let i = lines.length - 1; i >= 0; i--) if (/^R20_Q /.test(lines[i])) return { i, right: +/right=(\d+)/.exec(lines[i])[1] }; return null; };
const state = async () => { const mk2 = lines.length; await go('state'); const i = await wait(/^R20_STATE /, 4000, mk2); const f = {}; for (const part of lines[i].split(' ').slice(1)) { const [k, v] = part.split('='); f[k] = v; } return f; };
const coins = async () => { const s = JSON.parse(await saveText()); return s.fans.coins; };
let shotsTaken = { order: false, card: false, till: false, done: false };

// plays one shift to its end. opts: wrongFirst (one wrong try at the first scale question), hintOnce (use the hint once)
async function playShift(label, choice, opts = {}) {
  mk = lines.length; await tp(sp.open); await key('e', 600);
  let st = await state(); check(st.dialog === '1', label + ': E at the open sign opens the shift card');
  if (label === 'calm') await shot('20A_start');
  let bt = lastButtons(); const want = choice === 'calm' ? 'Calm' : 'Timed'; const btn = bt.b.find(x => x.label === want); check(!!btn, label + ': the card has ' + want); await clickAt(btn);
  const sstart = await wait(/^R20_SHIFT_START/, 5000, mk); check(sstart >= 0 && new RegExp('calm=' + (choice === 'calm' ? 1 : 0)).test(lines[sstart]), label + ': the shift starts (' + lines[sstart] + ')');
  const nCust = +/customers=(\d+)/.exec(lines[sstart])[1];
  let doneIdx = -1, firstScale = true, hintUsed = false, t = {}, guard = Date.now() + 25 * 60 * 1000, lastKey = '';
  while (Date.now() < guard && !crashed) {
    const di2 = lines.findIndex((l, i) => i >= mk && /^R20_SHIFT_DONE/.test(l)); if (di2 >= 0) { doneIdx = di2; break; }
    st = await state();
    if (st.dialog === '1') {
      await sleep(250); bt = lastButtons(); const q = lastQ(); const norm = x => x.replace(/[_\/ ]/g, '');
      const rl = q ? norm((/label=(\S+)/.exec(lines[q.i]) || [])[1] || '') : '';
      const isQ = q && bt && bt.b.some(x => norm(x.label) === rl);
      if (isQ) {
        let cur = bt.b.filter(x => x.label !== 'Hint'); const hint = bt.b.find(x => x.label === 'Hint');
        const isScale = /\[recipe/.test('') ; 
        if (!hintUsed && opts.hintOnce && !firstScale && hint && cur.length === 4) { hintUsed = true; await clickAt(hint); await sleep(300); bt = lastButtons(); cur = bt.b.filter(x => x.label !== 'Hint'); }
        if (firstScale && opts.wrongFirst) {
          firstScale = false; const wrong = cur.find(x => norm(x.label) !== rl); await clickAt(wrong); await sleep(300); bt = lastButtons(); cur = bt.b.filter(x => x.label !== 'Hint');
        }
        firstScale = false;
        const r = cur.find(x => norm(x.label) === rl) || cur[0]; await clickAt(r);
      } else {
        await clickAt(bt.b[0]);
      }
      continue;
    }
    // no card: the next E target by state
    const s = st.s; const ci = +st.ci;
    const cust = lines.slice(mk).filter(l => /^R20_CUSTOMER /.test(l)).pop(); const tbl = cust ? +/table=(\d+)/.exec(cust)[1] : 0;
    const keyNow = s + ci; 
    if (s === 'AwaitOrder') { await tp(sp['t' + tbl]); if (!shotsTaken.order) { shotsTaken.order = true; await shot('20A_order'); } await key('e', 500); }
    else if (s === 'AwaitCook') { await tp(sp.cook); await key('e', 500); if (!t.cook) { t.cook = 1; await sleep(300); await shot('20A_card'); } }
    else if (s === 'AwaitServe') { await tp(sp['t' + tbl]); await key('e', 500); }
    else if (s === 'AwaitTill') { await tp(sp.till); await key('e', 500); if (!shotsTaken.till) { shotsTaken.till = true; await sleep(300); await shot('20A_till'); } }
    else await sleep(500);
  }
  check(doneIdx >= 0, label + ': the shift ends (' + (doneIdx >= 0 ? lines[doneIdx] : 'timeout') + ')');
  if (doneIdx < 0) return null;
  const f = {}; for (const part of lines[doneIdx].split(' ').slice(1)) { const [k, v] = part.split('='); f[k] = +v; }
  check((lines.slice(mk).filter(l => /^R20_CUSTOMER /.test(l)).length) === nCust, label + ': ' + nCust + ' customers came');
  await sleep(600);
  if (!shotsTaken.done) { shotsTaken.done = true; await shot('20A_shiftdone'); }
  bt = lastButtons(); const ok = bt && bt.b.find(x => x.label === 'OK'); if (ok) await clickAt(ok);
  await sleep(500);
  return f;
}

const c0 = await coins();
const f1 = await playShift('calm', 'calm', { wrongFirst: true, hintOnce: true });
let c1 = await coins();
if (f1) {
  check(f1.answers === 14, 'calm: 14 answers (6 amounts, 6 till, 2 extras) (' + f1.answers + ')');
  check(f1.first < f1.answers && f1.hinted >= 1, 'calm: the wrong try and the hint were counted (first ' + f1.first + ' hinted ' + f1.hinted + ')');
  check(f1.pays === 1 && f1.paid === f1.answerCoins + (f1.stars >= 3 ? 15 : f1.stars === 2 ? 10 : 5), 'calm: paid = answer coins + star bonus (' + f1.paid + ' = ' + f1.answerCoins + ' + bonus, ' + f1.stars + ' stars)');
  check(c1 - c0 === f1.paid, 'calm: the purse went up by exactly what the card said (' + (c1 - c0) + ')');
  check(f1.stars >= 1 && f1.stars <= 3, 'calm: stars 1..3 (' + f1.stars + ')');
}
const s1 = JSON.parse(await saveText()); check(s1.rest20 && s1.rest20.stars === (f1 ? f1.stars : -1) && s1.rest20.shifts === 1 && s1.rest20.calm === 1, 'the save holds one rest20 key with stars and one shift: ' + JSON.stringify(s1.rest20));
check(s1.v === 3 && s1.fans.coins === c1, 'the save version is still 3, coins match'); res.afterCalm = f1;
await go('shiftlen:2');
const f2 = await playShift('timed', 'timed', {});
let c2 = await coins();
if (f2) { check(f2.answers === 5, 'timed: 2 customers = 5 answers (2 amounts, 2 till, 1 extra) (' + f2.answers + ')'); check(c2 - c1 === f2.paid && f2.pays === 1, 'timed: paid ' + f2.paid + ', purse up by ' + (c2 - c1)); }
await go('shiftlen:1');
const f3 = await playShift('third', 'calm', {}); let c3 = await coins();
if (f3) { check(f3.pays === 1 && f3.dayShifts === 3 && c3 - c2 === f3.paid && f3.paid > 0, 'third shift today still pays (' + f3.paid + ')'); }
const f4 = await playShift('fourth', 'calm', {}); let c4 = await coins();
if (f4) { check(f4.pays === 0 && f4.paid === 0 && c4 === c3, 'fourth shift today pays 0 coins (the cap): purse ' + c3 + ' -> ' + c4); check(f4.dayShifts === 3, 'the day count stays at 3'); }
const s4 = JSON.parse(await saveText()); check(s4.rest20.shifts === 4 && s4.rest20.stars === (f1.stars + f2.stars + f3.stars + f4.stars), 'stars keep counting after the cap: ' + s4.rest20.stars + ' in ' + s4.rest20.shifts + ' shifts'); res.rest20 = s4.rest20;
// leave by the door
await tp({ x: sp.door.x, z: sp.door.z + 0.3 }); await sleep(500); mk = lines.length; await key('e', 400);
check((await wait(/^R20_LEFT/, 120000, mk)) >= 0, 'E at the door mat: she is back on the hub');
await sleep(3000); const mk2 = lines.length; await go('where'); const wi = await wait(/^R20_WHERE /, 5000, mk2); check(wi >= 0 && /inPlace=False/.test(lines[wi]) && /lot=True/.test(lines[wi]), 'back on the hub, the cafe door is there again (' + (lines[wi] || '') + ')');
// a second visit works (the bundle comes down again) and a reload inside puts her on the hub with the save intact
await go('tp:' + door.x + ',' + door.z); await sleep(900); mk = lines.length; await key('e', 400);
const r2 = await wait(/^R20_READY|^R20_FAIL/, 240000, mk); check(r2 >= 0 && /^R20_READY/.test(lines[r2]), 'second visit: the room is up'); await sleep(2500);
// TEXT1 (advisor 113, choice 4): leaving mid-shift asks first; No stays in the shift, Yes leaves and pays nothing
{
  const cBefore = await coins();
  mk = lines.length; await tp(sp.open); await key('e', 600); let bt0 = lastButtons(); const calmB = bt0 && bt0.b.find(x => x.label === 'Calm'); if (calmB) await clickAt(calmB);
  check((await wait(/^R20_SHIFT_START/, 5000, mk)) >= 0, 'leave test: a shift starts');
  await sleep(800); await tp({ x: sp.door.x, z: sp.door.z + 0.3 }); await sleep(500); mk = lines.length; await key('e', 600);
  const la = await wait(/^R20_LEAVE_ASK/, 5000, mk); check(la >= 0, 'E at the door mid-shift asks first');
  await sleep(400); let lb = lastButtons(); await shot('20A_leave');
  check(lines.slice(mk).some(l => /^WT_WORLD_BUTTONS .*Yes:.*No:|^WT_WORLD_BUTTONS .*No:.*Yes:/.test(l)), 'the confirm has Yes and No (' + (lb ? lb.b.map(x => x.label).join(',') : 'none') + ')');
  const noB = lb && lb.b.find(x => x.label === 'No'); if (noB) await clickAt(noB); await sleep(600);
  let st0 = await state(); check(lines.slice(mk).some(l => /^R20_LEAVE_MIDSHIFT no/.test(l)) && st0.s !== 'Idle' && st0.dialog === '0' && !lines.slice(mk).some(l => /^R20_LEFT/.test(l)), 'No: she stays, the shift goes on (s=' + st0.s + ')');
  mk = lines.length; await key('e', 600); await wait(/^R20_LEAVE_ASK/, 5000, mk); await sleep(400); lb = lastButtons(); const yesB = lb && lb.b.find(x => x.label === 'Yes'); if (yesB) await clickAt(yesB);
  check((await wait(/^R20_LEFT/, 120000, mk)) >= 0 && lines.slice(mk).some(l => /^R20_LEAVE_MIDSHIFT yes/.test(l)), 'Yes: she leaves mid-shift and is back on the hub');
  await sleep(3000); check((await coins()) === cBefore && !lines.slice(mk).some(l => /^R20_SHIFT_DONE/.test(l)), 'leaving mid-shift pays nothing (' + cBefore + ')');
  await go('tp:' + door.x + ',' + door.z); await sleep(900); mk = lines.length; await key('e', 400);
  const r3 = await wait(/^R20_READY|^R20_FAIL/, 240000, mk); check(r3 >= 0 && /^R20_READY/.test(lines[r3]), 'third visit: the room is up'); await sleep(2500);
}
const before = await saveText();
mk = lines.length; await page.reload({ waitUntil: 'load' });
check((await wait(/^WT_WORLD_GAME_READY/, 240000, mk)) >= 0, 'reload inside: the game is ready');
check((await wait(/^WT_WORLD_ARRIVED place=hub /, 240000, mk)) >= 0, 'reload inside: she is put on the hub');
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(3000);
const after = await saveText(); const A = JSON.parse(after).rest20; check(A && A.shifts === 4 && A.stars === s4.rest20.stars && JSON.parse(after).fans.coins === c4, 'reload inside: the rest20 key and the coins survive');
check((await wait(/^R20_LOT at=/, 30000, mk)) >= 0, 'reload inside: the cafe door is built again');
res.fpsHub = await fps(); console.log('  fps hub ' + res.fpsHub);
// an old save without a shift never gets the key: a fresh context with the seed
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
  check(!/rest20/.test(os) && oj.fans.coins >= 100 && oj.v >= seed.v, "old save: no rest20 key, coins at least 100, version not lowered (" + seed.v + " -> " + oj.v + ")");
  await ctx2.close();
}
const bad = errs.filter(e => !/favicon|Failed to load resource|net::ERR/.test(e));
check(bad.length === 0, 'no console errors (' + bad.length + ')' + (bad.length ? ' ' + bad.slice(0, 4).join(' | ') : '')); check(!crashed, 'the page did not crash');
res.fails = fails; res.errors = bad.slice(0, 10);
if (linesOut) fs.writeFileSync(linesOut, lines.map((l, i) => i + ' ' + l.slice(0, 220)).join('\n'));
if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1));
await browser.close(); await server.close(); console.log(fails.length ? 'FAILED ' + fails.length : 'PASSED'); process.exit(fails.length ? 1 : 0);
