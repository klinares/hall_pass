// Phase 11A builder RIFF: riff the black shepherd and his ten looks, in the real browser.
//   node Tests/Web/world_riff.mjs [--dir <build folder>] [--gpu d3d11] [--shots <dir>] [--night <file.png>] [--places a,b]
// 1. The pet shop (?wt_goto=pets): riff's looks rack, look, then next through every look; each one is shown on riff at the mirror (WT_RIFF_WEAR id=...),
//    a shot of each goes to --shots, and all ten catalogue looks (and "just riff") come by.
// 2. An old save (the 2D backstage kind: owned dog:beanie, dog:collar, equipped dog beanie) opens with riff in his beanie and both still hers.
// 3. The hub at night (?wt_goto=hub&wt_time=night): riff is there; --night writes a shot of him.
// 4. The dark places (--places, default club,theater,arena,records): riff is the shepherd with his rim shader running; a shot of each.
// Every page also checks WT_RIFF_LOOK: the reshaped mesh, his coat material and rim=WorldTour/RiffRim:ok (the shader survived the web build).
// No console error anywhere.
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
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'riff-shots')));
const nightShot = opt('--night', '');
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const fails = [];
const check = (ok, msg) => { if (!ok) fails.push(msg); console.log((ok ? '  ok   ' : '  FAIL ') + msg); };
const W = +opt('--width', 1366), H = +opt('--height', 768);
const LOOKS = ['dog:bowtie', 'dog:buckle', 'dog:bandana', 'dog:beanie', 'dog:shades', 'dog:scarf', 'dog:partyhat', 'dog:flowers', 'dog:phones', 'dog:collar', 'dog:crown'];

async function open(label, init) {
  const ctx = await browser.newContext({ viewport: { width: W, height: H } });
  if (init) await ctx.addInitScript(s => { try { if (!localStorage.getItem('worldtour.v1')) localStorage.setItem('worldtour.v1', s); } catch (e) {} }, init);
  const page = await ctx.newPage();
  const s = { ctx, page, lines: [], errs: [], label };
  page.on('console', m => { s.lines.push(m.text().trim()); if (m.type() === 'error') s.errs.push(m.text()); });
  page.on('pageerror', e => s.errs.push(String(e)));
  s.wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < s.lines.length; i++) if (re.test(s.lines[i])) return i; await sleep(60); } return -1; };
  s.last = re => { for (let i = s.lines.length - 1; i >= 0; i--) if (re.test(s.lines[i])) return s.lines[i]; return null; };
  s.save = () => page.evaluate(() => { try { return JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { return null; } });
  s.shot = (name, file) => page.screenshot({ path: file || path.join(shots, `riff_${name}.png`) });
  s.spot = key => { const l = s.last(/^WT_BOUTIQUE_TARGETS/); const m = l && new RegExp(` ${key}=(-?\\d+):(-?\\d+);d=([\\d.]+)`).exec(l); return m ? { x: +m[1], y: +m[2], d: +m[3] } : null; };
  s.button = label2 => { const l = s.last(/^WT_WORLD_BUTTONS/); const m = l && new RegExp(`(?:^|[ |])${label2}:(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
  s.click = async (p) => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
  // phase 12 (LIVE12): with the new characters on (BuildWeb.Char12Default), Bellatrix is drawn by her new body (Char12Body on the live rig, the old shepherd
  // mesh hidden under it); the build says so once she wears her saved look: WT_CHAR12_LIVE who=dog body=Body12 verts=.. shader=ok|bad
  s.newDog = async (ms = 8000) => (await s.wait(/^WT_CHAR12_LIVE who=dog /, ms)) >= 0 ? s.last(/^WT_CHAR12_LIVE who=dog /) : null;
  s.checkNewDog = (c12, where) => check(/ body=Body12 /.test(c12) && / verts=[1-9]/.test(c12) && / shader=ok/.test(c12), `${where}: Bellatrix is her new body with a working shader: ${c12}`);
  s.go = async (query) => {
    const from = s.lines.length;
    await page.goto(world.url + '?wt_test=1' + (query ? '&' + query : ''), { waitUntil: 'load' });
    const ok = await s.wait(/^WT_WORLD_GAME_READY/, 150000, from);
    if (ok >= 0) await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(800);
    return ok >= 0;
  };
  s.done = async () => { check(s.errs.length === 0, `${label}: no console errors (${s.errs.length}${s.errs.length ? ': ' + s.errs.slice(0, 3).join(' | ') : ''})`); await ctx.close(); };
  return s;
}

// ---------------------------------------------------------------------------------------------- 1. every look on riff
{
  console.log('pet shop: every look on riff');
  const s = await open('looks');
  check(await s.go('wt_goto=pets&wt_coins=50'), 'pets: the game is ready');
  check((await s.wait(/^WT_WORLD_ARRIVED place=\S+ interior=pets/, 60000)) >= 0, 'pets: she arrives inside');
  check((await s.wait(/^WT_RIFF_LOOK /, 20000)) >= 0, 'riff reports his look (WT_RIFF_LOOK)');
  const look = s.last(/^WT_RIFF_LOOK /) || '';
  const c12 = await s.newDog();
  if (c12) s.checkNewDog(c12, 'pets');
  else {
    check(/mesh=RiffShepherd /.test(look) && /mat=dog_fur /.test(look) && /size=0\.2[0-9]/.test(look), 'riff is the black shepherd (reshaped mesh with eyes, his coat, model scale 0.24): ' + look);
    check(/rim=WorldTour\/RiffRim:ok/.test(look), 'his rim shader made it into the build and runs here: ' + look);
  }
  await sleep(2500);
  const rack = s.spot('rack_dog');
  check(!!rack, 'riff\'s looks rack is a target');
  let mark = s.lines.length;
  if (rack) await s.click(rack);
  check((await s.wait(/^WT_BOUTIQUE_RACK slot=dog /, 25000, mark)) >= 0, 'a click on the rack walks her there and opens it');
  await sleep(1200);
  let b = s.button('look');
  check(!!b, 'the rack card has a look button');
  mark = s.lines.length;
  if (b) await s.click(b);
  check((await s.wait(/^WT_BOUTIQUE_ITEM id=dog:/, 6000, mark)) >= 0, 'look shows the first one');
  const seen = new Set();
  for (let k = 0; k < 14; k++) {
    const line = s.last(/^WT_BOUTIQUE_ITEM/) || '';
    const id = (/id=(\S+)/.exec(line) || [])[1];
    if (!id || seen.has(id)) break;
    seen.add(id);
    await sleep(1400);   // the camera glides to the mirror view
    const wear = s.last(/^WT_RIFF_WEAR /) || '';
    if (id !== 'dog:none') check(wear.includes('id=' + id + ' ') && /parts=[1-9]/.test(wear), `${id} is on riff (${wear})`);
    await s.shot(id.replace(':', '_'));
    b = s.button('next');
    if (!b) break;
    mark = s.lines.length;
    await s.click(b);
    await s.wait(/^WT_BOUTIQUE_ITEM id=dog:/, 5000, mark);
  }
  for (const id of LOOKS) check(seen.has(id), `${id} came by on the rack`);
  await s.done();
}

// ---------------------------------------------------------------------------------------------- 2. an old save keeps riff's looks
{
  console.log('old save: riff keeps his beanie');
  const fixture = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
  fixture.inventory = fixture.inventory || { owned: [], equipped: {} };
  for (const id of ['dog:beanie', 'dog:collar']) if (!fixture.inventory.owned.includes(id)) fixture.inventory.owned.push(id);
  fixture.inventory.equipped = Object.assign({}, fixture.inventory.equipped, { dog: 'beanie' });
  const s = await open('oldsave', JSON.stringify(fixture));
  check(await s.go(''), 'old save: the game is ready');
  check((await s.wait(/^WT_RIFF_WEAR id=dog:beanie /, 60000)) >= 0, 'riff wears the beanie he had in the old save');
  await sleep(1500);
  const save = await s.save();
  const owned = (save && save.inventory && save.inventory.owned) || [];
  check(owned.includes('dog:beanie') && owned.includes('dog:collar'), 'the beanie and the spiked collar are still hers');
  await s.shot('oldsave_beanie');
  await s.done();
}

// ---------------------------------------------------------------------------------------------- 3. the hub at night
{
  console.log('hub at night');
  const s = await open('night');
  check(await s.go('wt_goto=hub&wt_time=night'), 'hub: the game is ready');
  check((await s.wait(/^WT_WORLD_ARRIVED place=hub/, 90000)) >= 0, 'she arrives on the hub');
  check((await s.wait(/^WT_RIFF_LOOK /, 20000)) >= 0, 'riff is there');
  // stand still so he catches up and sits beside her
  await sleep(6000);
  await s.shot('hub_night', nightShot || undefined);
  await s.done();
}

// ---------------------------------------------------------------------------------------------- 4. the dark places
for (const place of (opt('--places', 'club,theater,arena,records')).split(',').filter(Boolean)) {
  console.log('place: ' + place);
  const s = await open('place_' + place);
  check(await s.go('wt_goto=' + place), `${place}: the game is ready`);
  check((await s.wait(new RegExp('^WT_WORLD_ARRIVED place=' + place + ' '), 90000)) >= 0, `${place}: she arrives`);
  const look = s.last(/^WT_RIFF_LOOK /) || '';
  const c12 = await s.newDog();
  if (c12) s.checkNewDog(c12, place);
  else check(/mesh=RiffShepherd /.test(look) && /rim=WorldTour\/RiffRim:ok/.test(look), `${place}: riff is the shepherd with his rim: ${look}`);
  await sleep(5000);
  await s.shot('place_' + place);
  await s.done();
}

await browser.close();
world.close && world.close();
console.log(fails.length ? `FAILED ${fails.length}:\n  ` + fails.join('\n  ') : 'world_riff: all checks passed');
process.exit(fails.length ? 1 : 0);
