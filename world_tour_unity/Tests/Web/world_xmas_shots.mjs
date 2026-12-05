// Stage 12X.2 (XMASWEAR): the outfit screenshots, 1280x720, town at dusk, season on, the wardrobe close-up camera (?wt_shop=1 opens the wardrobe in the hub).
//   node Tests/Web/world_xmas_shots.mjs --dir <build folder> --shots <dir> [--gpu d3d11] [--only 12X_outfit_1,...]
// Never overwrites: a name that exists is skipped.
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
const gpu = opt('--gpu', 'd3d11') === 'd3d11';
const dir = path.resolve(opt('--dir', path.join(repo, 'world')));
const shots = path.resolve(opt('--shots', path.join(project, 'Temp', 'xmas-shots')));
const only = opt('--only', '').split(',').filter(Boolean);
fs.mkdirSync(shots, { recursive: true });
const sleep = ms => new Promise(r => setTimeout(r, ms));
const world = await startServer(dir);
const browser = await chromium.launch({ headless: true, args: gpu ? ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] : ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });

const SHOTS = {
  '12X_outfit_1': 'bag:none,hat:santa@4,extra:scarf@4,top:xmas_tree@4,shoes:snowboots@19',
  '12X_outfit_2': 'bag:none,hat:elf@10,top:wintercoat@2,extra:mittens@4,shoes:snowboots@19',
  '12X_outfit_3': 'hat:antlers@18,top:velvetdress@4,hat:earmuffs@20',
  // Bellatrix has one look slot, so sweater and antlers (and bow and jingle) cannot be worn together: one item per shot, four shots
  '12X_bellatrix_1': 'dog:sweater@10',
  '12X_bellatrix_2': 'dog:antlers@18',
  '12X_bellatrix_3': 'dog:redbow@4',
  '12X_bellatrix_4': 'dog:jingle@4',
};
let bad = 0;
for (const [name, wear] of Object.entries(SHOTS)) {
  if (only.length && !only.includes(name)) continue;
  const file = path.join(shots, name + '.png');
  if (fs.existsSync(file)) { console.log('skip (exists) ' + name); continue; }
  // earmuffs are not worn in outfit 3: she owns them but the hat slot holds the antlers
  const list = name === '12X_outfit_3' ? 'bag:none,hat:earmuffs@20,hat:antlers@18,top:velvetdress@4' : wear;
  const ctx = await browser.newContext({ viewport: { width: 1280, height: 720 } });
  const page = await ctx.newPage();
  const lines = [], errs = [];
  page.on('console', m => { lines.push(m.text().trim()); if (m.type() === 'error') errs.push(m.text()); });
  page.on('pageerror', e => errs.push(String(e)));
  await page.goto(world.url + '?wt_test=1&wt_goto=hub&wt_time=sunset&wt_coins=3000&wt_wear=' + encodeURIComponent(list) + '&wt_shop=1', { waitUntil: 'load' });
  const t0 = Date.now(); let ready = false;
  while (Date.now() - t0 < 150000 && !ready) { ready = lines.some(l => /^WT_AVATAR_READY|^WT_WARDROBE_OPEN/.test(l)); await sleep(200); }
  await sleep(4000);
  await page.screenshot({ path: file });
  const ok = ready && errs.length === 0;
  if (!ok) bad++;
  console.log((ok ? 'ok   ' : 'FAIL ') + name + ' ' + list + (errs.length ? ' errors: ' + errs.slice(0, 2).join(' | ') : '') + (ready ? '' : ' (wardrobe never opened)'));
  await ctx.close();
}
await browser.close(); world.close && world.close();
console.log(bad ? 'FAILED: ' + bad : 'PASSED');
process.exit(bad ? 1 : 0);
