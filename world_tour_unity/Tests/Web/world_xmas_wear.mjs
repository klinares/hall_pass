// Stage 12X.2 (XMASWEAR): the Christmas wardrobe in the boutique and the pet shop, in the real browser.
//   node Tests/Web/world_xmas_wear.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--season on|off] [--only boutique|pets]
// Needs a build made with the 12X.2 wear. --season on (default) expects the season to be on in the build (season.json "auto" in December, or "christmas"); --season off expects a
// site copy whose season.json says "none".
// Season on: with ?wt_test&wt_goto=boutique&wt_coins=3000 the shop logs WT_XMAS rack seasonal=13; each new item is found on its rack by stepping with previous (or next), bought and put
// on at once (WT_BOUTIQUE_BUY ... result=ok), by keyboard alone (Tab, Enter) for some and by mouse alone (the buttons' screen positions from WT_WORLD_BUTTONS) for others; the coins go
// down by the price and the item is in the save (owned and worn). The three sweaters have no pattern button. An item she owns but does not wear shows "wear it" and puts it on.
// After a reload the saved look still has them. The pet shop (?wt_goto=pets) does the same for Bellatrix's four. 0 console errors.
// Season off: the shop logs seasonal=0, the racks show exactly today's counts (tops 21, bottoms 13, shoes 9, hair 15, hats 14, glasses 8, bags 9, faces 8; Bellatrix 12), there is no
// scarves-and-mittens rack, and seasonal items given by ?wt_wear (owned) are still worn after a reload.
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
const season = opt('--season', 'on');
const only = opt('--only', '');
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'xmas-wear-shots')));
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); return ok; };
const W = 1280, H = 720;

async function open(label, query) {
  const ctx = await browser.newContext({ viewport: { width: W, height: H } });
  const page = await ctx.newPage();
  const s = { ctx, page, lines: [], errs: [], label };
  page.on('console', m => { s.lines.push(m.text().trim()); if (m.type() === 'error') s.errs.push(m.text()); });
  page.on('pageerror', e => s.errs.push(String(e)));
  s.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < s.lines.length; i++) if (re.test(s.lines[i])) return i; await sleep(60); } return -1; };
  s.last = re => { for (let i = s.lines.length - 1; i >= 0; i--) if (re.test(s.lines[i])) return s.lines[i]; return null; };
  s.save = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
  s.send = (o, f, v) => page.evaluate(([a, b, c]) => window.__wtInstance.SendMessage(a, b, c), [o, f, v]);
  s.shot = name => page.screenshot({ path: path.join(shots, name) });
  s.buttons = () => { const l = s.last(/^WT_WORLD_BUTTONS/); return l ? l.split(' ').slice(1).join(' ').split('|').map(x => { const m = /^(.*):(-?\d+):(-?\d+)$/.exec(x.trim()); return m ? { label: m[1], x: +m[2], y: +m[3] } : null; }).filter(Boolean) : []; };
  s.button = re => s.buttons().find(b => re.test(b.label)) || null;
  s.click = async p => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
  s.key = async (k, after = 170) => { await page.keyboard.press(k); await sleep(after); };
  s.go = async () => {
    await page.goto(world.url + '?wt_test=1&' + query, { waitUntil: 'load' });
    const ok = await s.wait(/^WT_WORLD_GAME_READY/, 150000);
    if (ok >= 0) await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(800);
    return ok >= 0;
  };
  s.reload = async () => {
    const m = s.lines.length;
    await page.reload({ waitUntil: 'load' });
    const ok = await s.wait(/^WT_WORLD_GAME_READY/, 150000, m);
    if (ok >= 0) await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(800);
    return ok >= 0;
  };
  return s;
}

const coinsOf = save => (save && save.fans && save.fans.coins) || 0;
const lookOf = save => (save && save.avatar && save.avatar.look) || {};
const ownedOf = save => (save && save.avatar && save.avatar.owned) || [];

// opens a rack (the test hook, as the memory test does), then steps to <id> with previous/next and buys it
async function buy(s, rackKey, id, price, mode) {
  let mark = s.lines.length;
  await s.send('WorldGame', 'TestShop', 'rack:' + rackKey);
  if (!check((await s.wait(new RegExp('^WT_BOUTIQUE_RACK slot=' + rackKey + ' '), 8000, mark)) >= 0, id + ': the ' + rackKey + ' rack opens')) return false;
  await sleep(700);
  mark = s.lines.length;
  if (mode === 'keyboard') await s.key('Enter', 250); else { const b = s.button(/^look$/); if (!b) return check(false, id + ': no look button'); await s.click(b); }
  let i = await s.wait(/^WT_BOUTIQUE_ITEM id=/, 6000, mark);
  let cur = i >= 0 ? /id=(\S+)/.exec(s.lines[i])[1] : null;
  let stepped = 0;
  for (let k = 0; k < 30 && cur !== id; k++) {
    await sleep(450);
    mark = s.lines.length;
    // focus starts on the first button (buy): Tab once is "previous"; after a step the focus stays on "previous", so the next step is Enter alone
    if (mode === 'keyboard') { if (stepped === 0) await s.key('Tab', 130); stepped++; await s.key('Enter', 200); }
    else { const b = s.button(/^previous$/); if (!b) break; await s.click(b); }
    i = await s.wait(/^WT_BOUTIQUE_ITEM id=/, 6000, mark);
    cur = i >= 0 ? /id=(\S+)/.exec(s.lines[i])[1] : null;
  }
  if (!check(cur === id, id + ': stepped to it (' + mode + '), card shows ' + cur)) return false;
  const line = s.last(/^WT_BOUTIQUE_ITEM/);
  check(/state=CanBuy/.test(line) && new RegExp('price=' + price + ' ').test(line), id + ': for sale at ' + price + ': ' + line);
  await sleep(900);
  const save0 = await s.save(); const coins0 = coinsOf(save0);
  if (id.startsWith('top:xmas_')) check(!s.buttons().some(b => /pattern/.test(b.label)), id + ': no pattern button (its own pattern): ' + s.buttons().map(b => b.label).join(','));
  mark = s.lines.length;
  if (mode === 'keyboard') { if (stepped > 0) { const n = s.buttons().length; for (let k = 0; k < n - 1; k++) await s.key('Tab', 120); } await s.key('Enter', 200); } else { const b = s.button(/^buy_\d+_coins?$/); if (!b) return check(false, id + ': no buy button: ' + s.buttons().map(b => b.label).join(',')); await s.click(b); }
  check((await s.wait(new RegExp('^WT_BOUTIQUE_BUY id=' + id + ' result=ok'), 6000, mark)) >= 0, id + ': bought (' + mode + ')');
  await sleep(1200);
  const save1 = await s.save();
  check(coinsOf(save1) === coins0 - price, id + ': coins ' + coins0 + ' to ' + coinsOf(save1) + ' (price ' + price + ')');
  check(ownedOf(save1).includes(id), id + ': in the save as owned');
  const slot = id.split(':')[0];
  check((lookOf(save1)[slot] || '').startsWith(id + '|'), id + ': worn at once: ' + lookOf(save1)[slot]);
  return true;
}

async function leave(s) {
  let mark = s.lines.length;
  await s.key('Escape', 400);                          // item card to the rack card
  await s.key('Escape', 400);                          // the rack card closes the store view
  await s.wait(/^WT_BOUTIQUE_CLOSE/, 4000, mark);
  await sleep(700);
}

const fresh = 'wt_coins=3000';

if (season === 'on') {
  if (only === '' || only === 'boutique') {
    console.log('season on: the boutique');
    const s = await open('boutique', 'wt_goto=boutique&' + fresh);
    check(await s.go(), 'the game is ready');
    check((await s.wait(/^WT_WORLD_ARRIVED place=coffee interior=boutique/, 60000)) >= 0, 'she arrives inside the boutique');
    const xl = await s.wait(/^WT_XMAS rack seasonal=13 shop=boutique/, 8000);
    check(xl >= 0, 'WT_XMAS rack seasonal=13 (the boutique has the season on its racks): ' + (s.last(/^WT_XMAS rack/) || 'no log'));
    await sleep(1200);
    const plan = [
      ['hat', 'hat:santa', 60, 'keyboard'], ['hat', 'hat:elf', 60, 'keyboard'], ['hat', 'hat:antlers', 50, 'mouse'], ['hat', 'hat:earmuffs', 45, 'mouse'],
      ['top', 'top:xmas_snow', 90, 'keyboard'], ['top', 'top:xmas_tree', 90, 'mouse'], ['top', 'top:xmas_deer', 90, 'mouse'], ['top', 'top:wintercoat', 150, 'keyboard'], ['top', 'top:velvetdress', 150, 'mouse'],
      ['shoes', 'shoes:snowboots', 80, 'mouse'],
      ['extra', 'extra:scarf', 40, 'keyboard'], ['extra', 'extra:mittens', 40, 'mouse'], ['extra', 'extra:scarfmittens', 70, 'mouse'],
    ];
    for (const [rack, id, price, mode] of plan) {
      const ok = await buy(s, rack, id, price, mode);
      if (id === 'hat:elf' || id === 'extra:scarfmittens' || id === 'top:velvetdress') await s.shot('xmas_wear_' + id.replace(':', '_') + '.png');
      await leave(s);
      if (!ok) break;
    }
    // "wear it": she owns the santa hat but wears the earmuffs
    let mark = s.lines.length;
    await s.send('WorldGame', 'TestShop', 'rack:hat');
    await s.wait(/^WT_BOUTIQUE_RACK slot=hat /, 6000, mark);
    await sleep(700);
    const b0 = s.button(/^look$/); if (b0) await s.click(b0);
    let cur = null;
    for (let k = 0; k < 20 && cur !== 'hat:santa'; k++) {
      await sleep(450); mark = s.lines.length;
      const bp = s.button(/^previous$/); if (!bp) break; await s.click(bp);
      const i = await s.wait(/^WT_BOUTIQUE_ITEM id=/, 6000, mark); cur = i >= 0 ? /id=(\S+)/.exec(s.lines[i])[1] : null;
    }
    check(/state=Yours/.test(s.last(/^WT_BOUTIQUE_ITEM/) || '') && cur === 'hat:santa', 'the santa hat she owns shows as hers: ' + s.last(/^WT_BOUTIQUE_ITEM/));
    await sleep(600);
    const bw = s.button(/^wear_it$/);
    check(!!bw, 'there is a "wear it" button');
    if (bw) { mark = s.lines.length; await s.click(bw); check((await s.wait(/^WT_BOUTIQUE_WEAR id=hat:santa ok=True/, 5000, mark)) >= 0, 'wear it puts the santa hat on'); }
    await sleep(900);
    await leave(s);
    await sleep(900);
    const before = await s.save();
    check((lookOf(before).hat || '').startsWith('hat:santa|'), 'the saved look has the santa hat on: ' + lookOf(before).hat);
    check(s.errs.length === 0, 'no console errors: ' + s.errs.slice(0, 2).join(' | '));
    // reload: kept
    check(await s.reload(), 'the game reloads');
    await sleep(2500);
    const after = await s.save();
    for (const [slot, id] of [['hat', 'hat:santa'], ['top', 'top:velvetdress'], ['shoes', 'shoes:snowboots'], ['extra', 'extra:scarfmittens']])
      check((lookOf(after)[slot] || '').startsWith(id + '|'), 'after the reload she still wears ' + id + ': ' + lookOf(after)[slot]);
    for (const [, id] of plan) check(ownedOf(after).includes(id), 'after the reload ' + id + ' is still hers');
    check(s.errs.length === 0, 'no console errors after the reload: ' + s.errs.slice(0, 2).join(' | '));
    await s.ctx.close();
  }
  if (only === '' || only === 'pets') {
    console.log('season on: the pet shop');
    const s = await open('pets', 'wt_goto=pets&' + fresh);
    check(await s.go(), 'the game is ready');
    check((await s.wait(/^WT_WORLD_ARRIVED place=\w+ interior=pets/, 60000)) >= 0, 'she arrives inside the pet shop');
    check((await s.wait(/^WT_XMAS rack seasonal=4 shop=pets/, 8000)) >= 0, 'WT_XMAS rack seasonal=4: ' + (s.last(/^WT_XMAS rack/) || 'no log'));
    await sleep(1200);
    for (const [id, price, mode] of [['dog:redbow', 40, 'keyboard'], ['dog:antlers', 45, 'mouse'], ['dog:sweater', 90, 'keyboard'], ['dog:jingle', 50, 'mouse']]) {
      const ok = await buy(s, 'dog', id, price, mode);
      await s.shot('xmas_wear_' + id.replace(':', '_') + '.png');
      await leave(s);
      if (!ok) break;
    }
    check(s.errs.length === 0, 'no console errors: ' + s.errs.slice(0, 2).join(' | '));
    await s.reload(); await sleep(2500);
    const after = await s.save();
    check((lookOf(after).dog || '').startsWith('dog:jingle|'), 'after the reload Bellatrix still wears the jingle collar: ' + lookOf(after).dog);
    for (const id of ['dog:redbow', 'dog:antlers', 'dog:sweater', 'dog:jingle']) check(ownedOf(after).includes(id), 'after the reload ' + id + ' is still hers');
    await s.ctx.close();
  }
} else {
  console.log('season off');
  const s = await open('off', 'wt_goto=boutique&wt_wear=hat:santa,extra:scarf,dog:redbow&' + fresh);
  check(await s.go(), 'the game is ready');
  check((await s.wait(/^WT_WORLD_ARRIVED place=coffee interior=boutique/, 60000)) >= 0, 'she arrives inside the boutique');
  check((await s.wait(/^WT_XMAS rack seasonal=0 shop=boutique/, 8000)) >= 0, 'WT_XMAS rack seasonal=0: ' + (s.last(/^WT_XMAS rack/) || 'no log'));
  await sleep(1000);
  const want = { top: 21, bottom: 13, shoes: 9, hair: 15, hat: 14, glasses: 8, bag: 9, face: 8 };
  for (const [slot, n] of Object.entries(want)) {
    const mark = s.lines.length;
    await s.send('WorldGame', 'TestShop', 'rack:' + slot);
    const i = await s.wait(new RegExp('^WT_BOUTIQUE_RACK slot=' + slot + ' '), 6000, mark);
    const m = i >= 0 && / owned=(\d+) of (\d+)/.exec(s.lines[i]);
    check(!!m && +m[2] === n, 'the ' + slot + ' rack has ' + n + ' items, as today: ' + (i >= 0 ? s.lines[i] : 'no log'));
    await leave(s);
  }
  let mark = s.lines.length;
  await s.send('WorldGame', 'TestShop', 'rack:extra');
  await sleep(1200);
  check(!s.lines.slice(mark).some(l => /^WT_BOUTIQUE_RACK slot=extra/.test(l)), 'there is no scarves-and-mittens rack with the season off');
  // she owns seasonal items (given by the test hook) and still wears them: a reload keeps them
  const save0 = await s.save();
  check((lookOf(save0).hat || '').startsWith('hat:santa|') && (lookOf(save0).extra || '').startsWith('extra:scarf|'), 'owned seasonal items are on her with the season off: ' + lookOf(save0).hat + ' ' + lookOf(save0).extra);
  await s.shot('xmas_wear_off_boutique.png');
  await s.key('Escape', 400); await s.key('Escape', 400);
  check(await s.reload(), 'the game reloads');
  await sleep(2500);
  const save1 = await s.save();
  check((lookOf(save1).hat || '').startsWith('hat:santa|') && (lookOf(save1).extra || '').startsWith('extra:scarf|'), 'after the reload the owned seasonal items are still worn: ' + lookOf(save1).hat + ' ' + lookOf(save1).extra);
  check(s.errs.length === 0, 'no console errors: ' + s.errs.slice(0, 2).join(' | '));
  await s.ctx.close();
  if (only === '' || only === 'pets') {
    const p = await open('offpets', 'wt_goto=pets&' + fresh);
    check(await p.go(), 'the game is ready (pet shop)');
    check((await p.wait(/^WT_XMAS rack seasonal=0 shop=pets/, 60000)) >= 0, 'WT_XMAS rack seasonal=0 at the pet shop');
    await sleep(1000);
    const mark2 = p.lines.length;
    await p.send('WorldGame', 'TestShop', 'rack:dog');
    const i = await p.wait(/^WT_BOUTIQUE_RACK slot=dog /, 6000, mark2);
    const m = i >= 0 && / owned=(\d+) of (\d+)/.exec(p.lines[i]);
    check(!!m && +m[2] === 12, "Bellatrix's rack has 12 items, as today: " + (i >= 0 ? p.lines[i] : 'no log'));
    check(p.errs.length === 0, 'no console errors: ' + p.errs.slice(0, 2).join(' | '));
    await p.ctx.close();
  }
}

await browser.close(); await world.close();
console.log(fails.length ? 'FAILED: ' + fails.length : 'PASSED');
process.exit(fails.length ? 1 : 0);
