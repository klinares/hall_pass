// GFX19 (town): arrival / square / wide shots, uncapped fps at two spots and the wasm heap, from one build. --q '&gfx19=on&gfx19off=haze,shafts' picks the groups.
//   node Tests/Web/world_town19.mjs --dir <site> [--gpu d3d11] [--q <query>] [--shots <dir>] [--tag before|after|name] [--out <json>] [--sq x:z] [--wide x:z]
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { startServer } from './server.mjs';
const here = path.dirname(fileURLToPath(import.meta.url));
const { chromium } = createRequire(path.join(here, 'package.json'))('playwright');
const argv = process.argv.slice(2);
const opt = (n, d) => { const i = argv.indexOf(n); return i >= 0 && i + 1 < argv.length ? argv[i + 1] : d; };
const dir = path.resolve(opt('--dir', 'D:/repos/hall_pass/world'));
const gpu = opt('--gpu', 'd3d11') === 'd3d11';
const shots = opt('--shots', ''), tag = opt('--tag', 'x'), outFile = opt('--out', '');
const sq = opt('--sq', '2:-2').split(':').map(Number), wide = opt('--wide', '-40:-20').split(':').map(Number);
const sleep = ms => new Promise(r => setTimeout(r, ms));
const server = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl', '--enable-precise-memory-info', '--disable-gpu-vsync', '--disable-frame-rate-limit', '--js-flags=--expose-gc'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const seed = JSON.parse(fs.readFileSync(path.join(here, 'fixtures', 'old_save_v1.json'), 'utf8'));
delete seed.world; seed.shows = []; seed.fans = { balance: 500, lifetime: 500, coins: 100 };
const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 } });
await ctx.addInitScript(t => { try { if (!sessionStorage.getItem('g19_seeded')) { localStorage.setItem('worldtour.v1', t); sessionStorage.setItem('g19_seeded', '1'); } } catch (e) {} }, JSON.stringify(seed));
const page = await ctx.newPage();
const lines = [], errs = [];
page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text().slice(0, 240)); });
page.on('pageerror', e => errs.push('PAGEERR ' + String(e).slice(0, 240)));
const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; while (Date.now() < end) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; await sleep(60); } return -1; };
const send = (o, f, v) => page.evaluate(([o, f, a]) => window.__wtInstance.SendMessage(o, f, a), [o, f, v]);
const heap = () => page.evaluate(() => { if (window.gc) window.gc(); const m = window.__wtInstance && window.__wtInstance.Module; return m && m.HEAPU8 ? +(m.HEAPU8.length / 1048576).toFixed(1) : null; });
const fps = (ms = 4000) => page.evaluate(ms => new Promise(r => { let n = 0; const t0 = performance.now(); const f = () => { n++; if (performance.now() - t0 < ms) requestAnimationFrame(f); else r(+(n * 1000 / (performance.now() - t0)).toFixed(1)); }; requestAnimationFrame(f); }), ms);
const shot = async v => { if (!shots) return; fs.mkdirSync(shots, { recursive: true }); await page.screenshot({ path: path.join(shots, '19_town_' + v + '_' + tag + '.png') }); };
const where = async () => { const mk = lines.length; await send('WorldGame', 'TestHub', 'where'); const i = await wait(/^WT_HUB_WHERE/, 4000, mk); return i >= 0 ? /pos=(\S+)/.exec(lines[i])[1] : null; };
const walk = async (x, z) => { await send('WorldGame', 'TestHub', 'walk:' + x + ':' + z); let last = '', still = 0; for (let k = 0; k < 60; k++) { await sleep(1000); const p = await where(); if (p === last) { if (++still > 2) break; } else still = 0; last = p; } return last; };
const res = { dir, tag, q: opt('--q', '') };
await page.goto(server.url + '?wt_test=1' + opt('--q', ''), { waitUntil: 'load' });
if ((await wait(/^WT_WORLD_GAME_READY/, 240000)) < 0) { console.log('NOT READY'); process.exit(2); }
await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); }); await sleep(1200);
let mk = lines.length; await send('WorldGame', 'TestHub', 'go');
if ((await wait(/^WT_WORLD_ARRIVED place=hub /, 180000, mk)) < 0) { console.log('NO HUB'); process.exit(3); }
await sleep(4000);
res.gfx = lines.filter(l => /WT_GFX19/.test(l)).slice(-3);
await shot('arrival'); res.fpsArrival = await fps(); res.heapArrival = await heap();
res.posSquare = await walk(sq[0], sq[1]); await sleep(1500); await shot('square'); res.fpsSquare = await fps(); res.heapSquare = await heap();
res.posWide = await walk(wide[0], wide[1]); await sleep(1500); await shot('wide');
res.errors = errs.slice(0, 5);
console.log(JSON.stringify(res));
if (outFile) fs.writeFileSync(outFile, JSON.stringify(res, null, 1));
await browser.close(); server.close && server.close(); process.exit(0);
