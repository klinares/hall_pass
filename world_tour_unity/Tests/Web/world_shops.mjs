// Phase 11A: the walk-in shops (furniture store, music shop, pet shop) on the shop kit, by mouse, in the real browser.
//   node Tests/Web/world_shops.mjs [--gpu d3d11] [--dir <build folder>] [--shots <dir>] [--only furniture|music|pets]
// Needs a build of world/ with the three shop scenes. Test hooks (page URL with wt_test): wt_goto=<shop id> opens the page inside that shop (until the hub has its
// doors), wt_coins=N adds spending money. The game logs WT_BOUTIQUE_* lines, where each spot is on the screen (WT_BOUTIQUE_TARGETS key=x:y;d=m) and the open
// card's buttons (WT_WORLD_BUTTONS label:x:y|...).
// In each shop: she arrives, the sign and the racks are there, a click on a rack walks her there and opens it, look, next until something she can buy, buy.
// Coins go down by the price, fans never move, the thing is in the save (a home piece in the put-away box, a thing to wear in her avatar list and on her),
// and after a reload it is all still there. The music shop also buys a stage light and shows the guitar in her hands; the furniture store leaves by the mat.
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';
import { makeCamKeys } from './camkeys.mjs';   // CAM360K: keys that mean a world direction even with the follow camera on

const here = path.dirname(fileURLToPath(import.meta.url));
const project = path.resolve(here, '..', '..');
const repo = path.resolve(project, '..');
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const gpu = opt('--gpu', 'swiftshader') === 'd3d11';
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'shops-shots')));
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(path.resolve(opt('--dir', path.join(repo, 'world'))));   // 12.2 (HUB12): --dir <build folder> as the other suites
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); };
const W = +opt('--width', 1366), H = +opt('--height', 768);
const only = opt('--only', '');

async function open(label) {
  const ctx = await browser.newContext({ viewport: { width: W, height: H } });
  const page = await ctx.newPage();
  const s = { ctx, page, lines: [], errs: [], label };
  page.on('console', m => { s.lines.push(m.text().trim()); if (m.type() === 'error') s.errs.push(m.text()); });
  page.on('pageerror', e => s.errs.push(String(e)));
  s.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < s.lines.length; i++) if (re.test(s.lines[i])) return i; await sleep(60); } return -1; };
  s.last = re => { for (let i = s.lines.length - 1; i >= 0; i--) if (re.test(s.lines[i])) return s.lines[i]; return null; };
  s.save = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
  s.shot = name => page.screenshot({ path: path.join(shots, `shops_${label}_${name}.png`) });
  s.spot = key => { const l = s.last(/^WT_BOUTIQUE_TARGETS/); const m = l && new RegExp(` ${key}=(-?\\d+):(-?\\d+);d=([\\d.]+)`).exec(l); return m ? { x: +m[1], y: +m[2], d: +m[3] } : null; };
  s.button = label2 => { const l = s.last(/^WT_WORLD_BUTTONS/); const m = l && new RegExp(`(?:^|[ |])${label2}:(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
  s.buttonLike = re => { const l = s.last(/^WT_WORLD_BUTTONS/); if (!l) return null; for (const part of l.replace(/^WT_WORLD_BUTTONS\s*/, '').split('|')) { const m = /^(.*):(-?\d+):(-?\d+)$/.exec(part.trim()); if (m && re.test(m[1])) return { label: m[1], x: +m[2], y: +m[3] }; } return null; };
  s.click = async (p) => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
  s.go = async (query) => {
    const from = s.lines.length;
    await page.goto(world.url + '?wt_test=1' + (query ? '&' + query : ''), { waitUntil: 'load' });
    const ok = await s.wait(/^WT_WORLD_GAME_READY/, 150000, from);
    if (ok >= 0) await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(800);
    return ok >= 0;
  };
  return s;
}

const coinsOf = save => (save && save.fans && save.fans.coins) || 0;
const boxOf = save => ((save && save.home && save.home.box) || []).join(',');
const ownedOf = save => ((save && save.avatar && save.avatar.owned) || []);

/** Opens a rack by clicking it, presses look, then next until something she can buy shows (or the wanted id); returns the item line. */
async function openAndFind(s, rackKey, idPrefix, want) {
  let mark = s.lines.length;
  const rack = s.spot('rack_' + rackKey);
  check(!!rack, `the ${rackKey} rack is a target at ${rack ? rack.x + ',' + rack.y : '?'}`);
  if (!rack) return null;
  await s.click(rack);
  check((await s.wait(new RegExp('^WT_BOUTIQUE_RACK slot=' + rackKey + ' '), 25000, mark)) >= 0, `a click on the ${rackKey} rack walks her there and opens it`);
  await sleep(1200);
  return await lookAndFind(s, idPrefix, want);
}

async function lookAndFind(s, idPrefix, want) {
  let b = s.button('look');
  check(!!b, 'the rack card has a look button');
  let mark = s.lines.length;
  await s.click(b);
  check((await s.wait(new RegExp('^WT_BOUTIQUE_ITEM id=' + idPrefix), 6000, mark)) >= 0, 'look shows the first one');
  for (let k = 0; k < 16; k++) {
    const line = s.last(/^WT_BOUTIQUE_ITEM/) || '';
    if (want ? line.includes('id=' + want + ' ') && /state=CanBuy/.test(line) : /state=CanBuy/.test(line)) return line;
    await sleep(600);
    b = s.button('next');
    if (!b) break;
    mark = s.lines.length;
    await s.click(b);
    await s.wait(new RegExp('^WT_BOUTIQUE_ITEM id=' + idPrefix), 5000, mark);
  }
  return null;
}

async function buyShown(s, line) {
  const id = /id=(\S+)/.exec(line)[1], price = +/price=(\d+)/.exec(line)[1];
  await sleep(900);
  const b = s.buttonLike(/^buy_\d+_coins?$/);
  check(!!b, 'the buy button says the price: ' + (b && b.label));
  const mark = s.lines.length;
  if (b) await s.click(b);
  check((await s.wait(new RegExp('^WT_BOUTIQUE_BUY id=' + id.replace(/[:]/g, '\\:') + ' result=ok'), 6000, mark)) >= 0, `a click on buy buys ${id} (${price} coins)`);
  return { id, price };
}

async function closeStore(s) {
  let b = s.button('back');
  let mark = s.lines.length;
  if (b) { await s.click(b); await s.wait(/^WT_BOUTIQUE_RACK/, 4000, mark); await sleep(700); }
  b = s.button('all_done');
  mark = s.lines.length;
  if (b) await s.click(b);
  check((await s.wait(/^WT_BOUTIQUE_CLOSE/, 5000, mark)) >= 0, 'back then all done leaves the store');
  await sleep(1500);
}

async function arrive(s, id, coins) {
  check(await s.go(`wt_goto=${id}&wt_coins=${coins}`), `${id}: the game is ready`);
  check((await s.wait(new RegExp(`^WT_WORLD_ARRIVED place=\\S+ interior=${id}`), 60000)) >= 0, `${id}: she arrives inside`);
  const spots = await s.wait(new RegExp(`^WT_BOUTIQUE_SPOTS .*interior=${id} spots=(\\d+)`), 5000);
  const n = spots >= 0 ? +/spots=(\d+)/.exec(s.lines[spots])[1] : 0;
  check(n >= 3, `${id}: the mat, the shopkeeper and the racks are found (${n} spots)`);
  await sleep(2500);
  await s.shot('inside');
}

async function reloadAndCheck(s, id, expect) {
  check(await s.go(''), `${id}: the game is ready again after a reload`);
  await sleep(1500);
  const save = await s.save();
  expect(save);
}

const shops = [];

// ------------------------------------------------------------------------------------------------------ furniture
if (only === '' || only === 'furniture') shops.push(async () => {
  console.log('furniture store');
  const s = await open('furniture');
  await arrive(s, 'furniture', 400);
  const save0 = await s.save();
  const fans0 = save0.fans.lifetime, coins0 = coinsOf(save0);
  const line = await openAndFind(s, 'seating', 'furn:', 'furn:sofa');
  check(!!line, 'the sofa is for sale: ' + s.last(/^WT_BOUTIQUE_ITEM/));
  await sleep(1500);
  await s.shot('preview');
  const got = line ? await buyShown(s, line) : null;
  await sleep(900);
  await s.shot('bought');
  await closeStore(s);
  const save1 = await s.save();
  check(got && coinsOf(save1) === coins0 - got.price && save1.fans.lifetime === fans0, `coins down by the price, fans unchanged (${coins0} -> ${coinsOf(save1)})`);
  check(/furn:sofa/.test(boxOf(save1)), 'the sofa waits in her put-away box: ' + boxOf(save1));
  // out by the mat
  let mark = s.lines.length;
  // CAM360K: with the follow camera on, a click at the bottom of the screen walks her AWAY from the mat (the lens is behind her, the mat is behind the lens): walk south with the keys until the mat is on screen
  const ckS = makeCamKeys({ page: s.page, lines: s.lines, sleep });
  const csS = await ckS.camState();
  if (csS && csS.active) await ckS.holdWorld(0, -1, 20000, () => { const t = s.spot('door_out'); return !!t && t.x > 40 && t.x < W - 40 && t.y > 90 && t.y < H - 70; });
  else for (let k = 0; k < 6; k++) { const t = s.spot('door_out'); if (t && t.y < H - 70) break; await s.click({ x: W / 2, y: H - 80 }); await sleep(2500); }
  const mat = s.spot('door_out');
  await s.shot('exit_tag');
  await s.click(mat || { x: W / 2, y: H - 60 });
  check((await s.wait(/^WT_BOUTIQUE_DOOR ask=leave/, 25000, mark)) >= 0, 'a click on the mat asks "go out"');
  await sleep(900);
  const b = s.button('go_out');
  mark = s.lines.length;
  if (b) await s.click(b);
  check((await s.wait(/^WT_WORLD_ARRIVED place=\S+ interior=none/, 30000, mark)) >= 0, 'go out goes back out to the street: ' + s.last(/^WT_SHOP_LEAVE/));
  await sleep(1000);
  // 11A look review: a door with a painted sign gets no blue name tag (the card on approach stays)
  { const m2 = s.lines.length; await s.wait(/^WT_BOUTIQUE_TARGETS .*boutique_door=/, 5000, m2); await sleep(900);
    const t = s.last(/^WT_BOUTIQUE_TARGETS/) || '';
    const tags = (/ tags=(\S*)/.exec(t) || [, '?'])[1];
    check(/ boutique_door=/.test(t) && tags !== '?' && !/_door/.test(tags), 'on the street the shop doors have no blue tag (tags: ' + (tags || 'none') + ')'); }
  await reloadAndCheck(s, 'furniture', save => {
    check(/furn:sofa/.test(boxOf(save)), 'after a reload the sofa is still in the box');
    check(coinsOf(save) === coinsOf(save1), 'after a reload the coins are the same');
  });
  check(s.errs.length === 0, 'no console errors: ' + s.errs.slice(0, 3).join(' | '));
  await s.ctx.close();
});

// ------------------------------------------------------------------------------------------------------ music
if (only === '' || only === 'music') shops.push(async () => {
  console.log('music shop');
  const s = await open('music');
  await arrive(s, 'music', 400);
  const save0 = await s.save();
  const fans0 = save0.fans.lifetime, coins0 = coinsOf(save0);
  let mark = s.lines.length;
  const line = await openAndFind(s, 'guitar', 'guitar:', 'guitar:heart');
  check(!!line, 'the heart guitar is for sale: ' + s.last(/^WT_BOUTIQUE_ITEM/));
  check((await s.wait(/^WT_WARDROBE_GUITAR on=true/, 4000, mark)) >= 0, 'the guitar she tries is in her hands');
  await sleep(1500);
  await s.shot('mirror');
  const g = line ? await buyShown(s, line) : null;
  await sleep(900);
  await s.shot('bought_guitar');
  // the other rack: stage lights on the stand
  let b = s.button('back');
  mark = s.lines.length;
  if (b) { await s.click(b); await s.wait(/^WT_BOUTIQUE_RACK/, 4000, mark); await sleep(700); }
  b = s.button('other_rack');
  mark = s.lines.length;
  if (b) await s.click(b);
  check((await s.wait(/^WT_BOUTIQUE_RACK slot=stage /, 5000, mark)) >= 0, 'other rack goes to the stage lights');
  await sleep(1200);
  const l2 = await lookAndFind(s, 'furn:', 'furn:light_bar');
  check(!!l2, 'the light bar is for sale');
  await sleep(1500);
  await s.shot('preview');
  const p = l2 ? await buyShown(s, l2) : null;
  await closeStore(s);
  const save1 = await s.save();
  const spent = (g ? g.price : 0) + (p ? p.price : 0);
  check(coinsOf(save1) === coins0 - spent && save1.fans.lifetime === fans0, `coins down by ${spent}, fans unchanged`);
  check(ownedOf(save1).includes('guitar:heart'), 'the heart guitar is hers');
  check(/furn:light_bar/.test(boxOf(save1)), 'the light bar waits in her put-away box');
  mark = s.lines.length;
  check((await s.wait(/^WT_WARDROBE_GUITAR on=false/, 4000, s.lines.length - 200 > 0 ? s.lines.length - 200 : 0)) >= 0, 'the guitar goes away when the store closes');
  await reloadAndCheck(s, 'music', save => {
    check(ownedOf(save).includes('guitar:heart'), 'after a reload the guitar is still hers');
    check(JSON.stringify(save.avatar && save.avatar.look || {}).includes('guitar:heart'), 'after a reload it is still her guitar');
    check(/furn:light_bar/.test(boxOf(save)), 'after a reload the light bar is still in the box');
  });
  check(s.errs.length === 0, 'no console errors: ' + s.errs.slice(0, 3).join(' | '));
  await s.ctx.close();
});

// ------------------------------------------------------------------------------------------------------ pets
if (only === '' || only === 'pets') shops.push(async () => {
  console.log('pet shop');
  const s = await open('pets');
  await arrive(s, 'pets', 400);
  const save0 = await s.save();
  const fans0 = save0.fans.lifetime, coins0 = coinsOf(save0);
  const line = await openAndFind(s, 'dog', 'dog:', 'dog:bandana');
  check(!!line, 'the bandana is for sale: ' + s.last(/^WT_BOUTIQUE_ITEM/));
  await sleep(1500);
  await s.shot('mirror');
  const got = line ? await buyShown(s, line) : null;
  await sleep(900);
  await s.shot('bought');
  await closeStore(s);
  const save1 = await s.save();
  check(got && coinsOf(save1) === coins0 - got.price && save1.fans.lifetime === fans0, 'coins down by the price, fans unchanged');
  check(ownedOf(save1).includes('dog:bandana'), 'the bandana is hers');
  await reloadAndCheck(s, 'pets', save => {
    check(ownedOf(save).includes('dog:bandana'), 'after a reload the bandana is still hers');
    check(JSON.stringify(save.avatar && save.avatar.look || {}).includes('dog:bandana'), 'after a reload riff still wears it');
  });
  check(s.errs.length === 0, 'no console errors: ' + s.errs.slice(0, 3).join(' | '));
  await s.ctx.close();
});

for (const run of shops) {
  try { await run(); } catch (e) { check(false, 'crashed: ' + e); }
}
await browser.close();
await world.close();
console.log(fails.length ? `FAILED ${fails.length}` : 'PASSED');
process.exit(fails.length ? 1 : 0);
