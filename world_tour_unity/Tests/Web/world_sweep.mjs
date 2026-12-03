// Phase 11A catalogue sweep, browser half: the real WebGL build. Every hair style, hat, glasses, bag, top, bottom, shoes, face and guitar goes on the Star one at a time
// (two colors, and a pattern on tops and bottoms; the same list as the editor sweep, Assets/Editor/AvatarSweep.cs) through the game's own try-on path, and is shot from the
// front and three-quarter (bags from the back three-quarter, hair also from the back) by a test camera (AvatarSweepHook, only with ?wt_test&wt_sweep). Then every hair style
// under every hat, every slot right after a page reload from a save (nothing clicked), and the boutique mirror. FAILS on any fault AvatarSweepCheck reports in the build
// (no parts, no mesh, no material, error shader, pink, hidden, far from her, a leftover of the previous item, hair not in the hair color, hair poking through or vanishing
// under a hat), on a slot that is not what the save says after a reload, and on any console error.
// faces (11A builder FACE, advisor P1): every place is opened in each graphics level (?wt_gfx=pretty|fast; the hub also at every time of day, ?wt_time= then
// SendMessage('WorldGfx','TestTime',part)) and AvatarSweepHook.Faces judges every face there through the game's own camera (the Star, crew, townspeople, keepers,
// shopkeepers): FAILS when a face's average colour is far from its skin tone, its head is not skin, or its decal darkens it (WT_FACE ... faults=); each failing face is shot.
//
//   node Tests/Web/world_sweep.mjs [--dir <build folder, default world/>] [--gpu d3d11|swiftshader] [--out <cells folder>] [--only items,combos,reload,boutique,faces] [--quick]
//        [--places hub,coffee,...] [--gfx pretty,fast] [--times morning,afternoon,sunset,night]   (faces only; defaults: every place, both levels, all four times on the hub)
//
// Cells go to --out (default Temp/sweep-build/<slot>/*.png) with build.json beside them; Tests/Web/sweep_sheets.py makes the contact sheets and the editor-vs-build report.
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
const site = path.resolve(opt('--dir', opt('--site', path.join(repo, 'world'))));
const gpuMode = opt('--gpu', 'd3d11');
const outDir = path.resolve(opt('--out', path.join(project, 'Temp', 'sweep-build')));
const only = (opt('--only', 'items,combos,reload,boutique,faces')).split(',');
const quick = argv.includes('--quick');
// faces: where (the hub, the eight venues, the four walk-in shops and her home), in which graphics levels, at which times of day (the hub only: venues keep their show light)
const FACE_PLACES = (opt('--places', 'hub,coffee,records,rec,rooftop,club,theater,festival,arena,boutique,furniture,music,pets,home')).split(',').filter(Boolean);
const FACE_GFX = (opt('--gfx', 'pretty,fast')).split(',').filter(Boolean);
const FACE_TIMES = (opt('--times', 'morning,afternoon,sunset,night')).split(',').filter(Boolean);
const INTERIORS = ['boutique', 'furniture', 'music', 'pets', 'home'];
const VW = 960, VH = 720, READY = 120000;
const sleep = ms => new Promise(r => setTimeout(r, ms));
const results = { where: 'build', site, gpuMode, startedAt: new Date().toISOString(), failures: [], errors: [], items: [], combos: [], reload: [], boutique: [], faces: [] };
const fail = m => { results.failures.push(m); console.log('FAIL', m); };

// ---------------------------------------------------------------- the catalogue, read from the C# source (one list, no copy to keep in step)
const SLOT = { Top: 'top', Bottom: 'bottom', Shoes: 'shoes', Hair: 'hair', Hat: 'hat', Glasses: 'glasses', Bag: 'bag', Guitar: 'guitar', Dog: 'dog', Lights: 'lights', Face: 'face' };
const catSrc = fs.readFileSync(path.join(project, 'Assets/Core/Meta/AvatarCatalogue.cs'), 'utf8');
const catalogue = [...catSrc.matchAll(/I\((\w+), "(\w+)", "[^"]*", \d+\)/g)].map(m => ({ slot: SLOT[m[1]], id: SLOT[m[1]] + ':' + m[2], key: m[2] }));
const SLOTS = ['hair', 'hat', 'glasses', 'bag', 'top', 'bottom', 'shoes', 'face', 'guitar'];
const inSlot = s => catalogue.filter(c => c.slot === s);
const CHESTNUT = 18, BLACK = 23, NAVY = 2;
const variants = s => s === 'hair' ? [[CHESTNUT, 0], [7, 0], [BLACK, 0]] : (s === 'top' || s === 'bottom') ? [[4, 0], [13, 0], [13, 2]] : s === 'face' ? [[0, 0]] : [[4, 0], [13, 0], [BLACK, 0]];
const views = s => s === 'bag' ? [0, 145] : s === 'hair' ? [0, 35, 145] : [0, 35];
const drawsNothing = id => id.endsWith(':none') || id === 'hair:bob';
const pad2 = n => String(n).padStart(2, '0');

const launch = () => gpuMode === 'd3d11'
  ? { headless: true, args: ['--use-gl=angle', '--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu-rasterization', '--enable-webgl'] }
  : { headless: true, args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] };

let server = null, browser = null;
try {
  if (!fs.existsSync(path.join(site, 'index.html'))) throw new Error(`no index.html in ${site}`);
  if (catalogue.length < 90) throw new Error(`read only ${catalogue.length} catalogue items from AvatarCatalogue.cs`);
  fs.mkdirSync(outDir, { recursive: true });
  server = await startServer(site);
  browser = await chromium.launch(launch());
  const ctx = await browser.newContext({ viewport: { width: VW, height: VH } });
  const page = await ctx.newPage();
  const lines = [];
  let crashed = false, phase = 'start';
  page.on('console', m => { const t = m.text().trim(); lines.push(t); if (m.type() === 'error') results.errors.push(phase + ': ' + t); });
  page.on('pageerror', e => results.errors.push(phase + ': pageerror ' + e.message));
  page.on('crash', () => { crashed = true; fail('the page crashed'); });
  const wait = async (re, ms, from = 0) => { const end = Date.now() + ms; for (;;) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return lines[i]; if (Date.now() > end || crashed) return null; await sleep(25); } };
  const send = (obj, method, arg) => page.evaluate(([o, m, a]) => window.__wtInstance.SendMessage(o, m, a), [obj, method, arg]);
  const sweep = async (method, arg, re, ms = 8000) => { const m = lines.length; await send('AvatarSweep', method, arg); return wait(re, ms, m); };
  const faultsOf = l => { const m = / faults=(\S+)/.exec(l || ''); return !m || m[1] === 'ok' ? [] : m[1].split(','); };
  const partsOf = l => +((/ parts=(\d+)/.exec(l || '') || [0, -1])[1]);
  const last = re => { for (let i = lines.length - 1; i >= 0; i--) if (re.test(lines[i])) return lines[i]; return null; };
  const button = lab => { const l = last(/^WT_WORLD_BUTTONS/); const m = l && new RegExp(`(?:^|[ |])${lab}:(-?\\d+):(-?\\d+)`).exec(l); return m ? { x: +m[1], y: +m[2] } : null; };
  const click = async p => { await page.mouse.move(p.x, p.y); await sleep(120); await page.mouse.down(); await sleep(90); await page.mouse.up(); };
  const clipW = Math.round(VH * 200 / 240);
  const shot = async rel => {
    const file = path.join(outDir, rel);
    fs.mkdirSync(path.dirname(file), { recursive: true });
    await page.screenshot({ path: file, clip: { x: Math.round((VW - clipW) / 2), y: 0, width: clipW, height: VH } });
    return rel.replace(/\\/g, '/');
  };
  const query = '?wt_test=1&wt_sweep=1';
  const boot = async (label) => {
    phase = label;
    const m = lines.length;
    await page.goto(server.url + query, { waitUntil: 'load' });
    if (!await wait(/^WT_WORLD_GAME_READY/, READY, m)) throw new Error(label + ': no ready line');
    if (!await wait(/^WT_SWEEP_READY/, 10000, m)) throw new Error(label + ': the sweep hook is not in this build (AvatarSweepHook)');
    await wait(/^WT_WORLD_MODE mode=Free/, 20000, m);
    await page.evaluate(() => { const c = document.getElementById('unity-canvas'); if (c) c.focus(); });
    await sleep(1200);
    return m;
  };

  // ---------------------------------------------------------------- 1. every item, one at a time
  if (only.some(o => o !== 'faces')) await boot('items');
  if (only.includes('items')) {
    phase = 'items';
    if (!await sweep('Base', 'default', /^WT_SWEEP base/)) fail('the base look never went on');
    for (const slot of SLOTS) {
      const items = inSlot(slot);
      for (let ii = 0; ii < items.length; ii++) {
        const it = items[ii];
        const vars = quick ? variants(slot).slice(0, 1) : variants(slot);
        for (let vi = 0; vi < vars.length; vi++) {
          const [c, p] = vars[vi];
          const l = await sweep('Wear', `${it.id}|${c}|${p}`, new RegExp(`^WT_SWEEP wear id=${it.id.replace(':', '\\:')} c=${c} p=${p} `));
          if (!l) { fail(`${it.id} c${c} p${p}: no answer from the sweep hook`); continue; }
          const f = faultsOf(l);
          const cells = [];
          for (const turn of views(slot)) {
            await sweep('View', `${slot}|${turn}`, /^WT_SWEEP view /, 4000);
            await page.evaluate(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r))));
            cells.push(await shot(`${slot}/${pad2(ii)}_${it.key}_v${vi}_t${turn}.png`));
          }
          results.items.push({ slot, id: it.id, color: c, pattern: p, parts: partsOf(l), faults: f, cells });
          if (f.length) fail(`${it.id} c${c} p${p}: ${f.join(',')}`);
        }
      }
      console.log(`  ${slot}: ${items.length} items swept`);
    }
    await sweep('View', 'off', /^WT_SWEEP view off/, 4000);
  }

  // ---------------------------------------------------------------- 2. every hair style under every hat
  if (only.includes('combos')) {
    phase = 'combos';
    const hairs = inSlot('hair'), hats = inSlot('hat').filter(h => h.id !== 'hat:none');
    for (let hi = 0; hi < hairs.length; hi++) {
      const bare = await sweep('Wear', `${hairs[hi].id}|${CHESTNUT}|0`, /^WT_SWEEP wear id=hair/);
      const n = partsOf(bare);
      for (let ti = 0; ti < hats.length; ti++) {
        if (quick && ti > 2) break;
        const hatIdx = inSlot('hat').findIndex(h => h.id === hats[ti].id);
        const l = await sweep('Combo', `${hairs[hi].id}|${hats[ti].id}|${CHESTNUT}|${n}`, /^WT_SWEEP combo hair=/);
        if (!l) { fail(`${hairs[hi].id} + ${hats[ti].id}: no answer`); continue; }
        await sweep('View', 'hat|35', /^WT_SWEEP view /, 4000);
        await page.evaluate(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r))));
        const cell = await shot(`hairhat/${pad2(hi)}_${hairs[hi].key}__${pad2(hatIdx)}_${hats[ti].key}_t35.png`);
        const f = faultsOf(l);
        results.combos.push({ hair: hairs[hi].id, hat: hats[ti].id, hairParts: partsOf(l), faults: f, cells: [cell] });
        if (f.length) fail(`${hairs[hi].id} + ${hats[ti].id}: ${f.join(',')}`);
      }
    }
    await sweep('View', 'off', /^WT_SWEEP view off/, 4000);
    console.log(`  hair under hats: ${results.combos.length} pairs`);
  }

  // ---------------------------------------------------------------- 3. after a reload from a save: every slot is on at once, nothing clicked
  if (only.includes('reload')) {
    const rounds = quick ? 3 : Math.max(...SLOTS.filter(s => s !== 'guitar').map(s => inSlot(s).length));
    for (let r = 0; r < rounds && !crashed; r++) {
      phase = 'reload ' + r;
      const want = {};
      for (const s of SLOTS) { const l = inSlot(s); want[s] = l[r % l.length].id; }
      const color = r % 24, pattern = r % 5, hc = (r * 5 + 3) % 24;
      // write the save on another page of the same site (the game is not running then, so it cannot write its own copy over ours)
      await page.goto(server.url + 'build.json', { waitUntil: 'load' }).catch(() => {});
      const ok = await page.evaluate(([want, color, pattern, hc, all]) => {
        let s; try { s = JSON.parse(localStorage.getItem('worldtour.v1')); } catch (e) { s = null; }
        if (!s) return false;
        const look = {};
        for (const k of Object.keys(want)) look[k] = want[k] + '|' + (k === 'face' ? 0 : (k === 'hair' ? hc : color)) + '|' + ((k === 'top' || k === 'bottom') ? pattern : 0);
        look.skin = 2; look.hc = hc;
        s.avatar = Object.assign({}, s.avatar || {}, { owned: all, look });
        localStorage.setItem('worldtour.v1', JSON.stringify(s));
        return true;
      }, [want, color, pattern, hc, catalogue.map(c => c.id)]);
      if (!ok) { fail(`reload ${r}: no save to write the look into`); break; }
      const m = await boot('reload ' + r);
      const done = await sweep('Now', 'r' + r, /^WT_SWEEP_NOW \S+ done/, 6000);
      const now = lines.slice(m).filter(l => l.startsWith('WT_SWEEP_NOW r' + r + ' slot='));
      const row = { round: r, want, slots: {}, leftovers: faultsOf(done && done.replace(' leftovers=', ' faults=')) };
      for (const l of now) {
        const slot = /slot=(\S+)/.exec(l)[1], id = /id=(\S+)/.exec(l)[1], parts = partsOf(l), f = faultsOf(l);
        row.slots[slot] = { id, parts, faults: f };
        if (id !== want[slot]) fail(`reload ${r}: ${slot} is ${id}, the save says ${want[slot]}`);
        else if (f.length) fail(`reload ${r}: ${id}: ${f.join(',')}`);
      }
      if (now.length < SLOTS.length - 1) fail(`reload ${r}: only ${now.length} slots reported`);
      if (row.leftovers.length) fail(`reload ${r}: ${row.leftovers.join(',')}`);
      await sweep('View', 'guitar|20', /^WT_SWEEP view /, 4000);
      await page.evaluate(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r))));
      row.cell = await shot(`reload/r${pad2(r)}.png`);
      await sweep('View', 'off', /^WT_SWEEP view off/, 4000);
      results.reload.push(row);
    }
    console.log(`  reload: ${results.reload.length} rounds`);
  }

  // ---------------------------------------------------------------- 4. the boutique mirror (the store card shows the item on her)
  if (only.includes('boutique')) {
    phase = 'boutique';
    await boot('boutique');
    let m = lines.length;
    for (let t = 0; t < 6 && !await wait(/^WT_WORLD_ARRIVED .*interior=boutique/, 2500, m); t++) await send('WorldGame', 'TestShop', 'boutique:in');
    if (!await wait(/^WT_WORLD_ARRIVED .*interior=boutique/, 100, m)) fail('boutique: never got inside');
    else {
      await wait(/^WT_WORLD_MODE mode=Free/, 15000, m);
      await sleep(1200);
      for (const rack of ['hair', 'hat', 'glasses', 'bag', 'top', 'bottom', 'shoes']) {
        m = lines.length;
        for (let t = 0; t < 5 && !await wait(/^WT_BOUTIQUE_RACK slot=/, 2000, m); t++) await send('WorldGame', 'TestShop', 'rack:' + rack);
        if (!await wait(new RegExp('^WT_BOUTIQUE_RACK slot=' + rack), 100, m)) { fail(`boutique: the ${rack} rack did not open`); continue; }
        await sleep(1200);
        const seen = [];
        const look = button('look');
        if (!look) { fail(`boutique ${rack}: the rack card has no look button`); continue; }
        let mi = lines.length;
        await click(look);
        // the first item, the same item in the next color, then the next item: each must be what she wears in the mirror
        for (const step of ['first', 'color', 'next']) {
          const item = await wait(/^WT_BOUTIQUE_ITEM id=/, 5000, mi);
          if (!item) { fail(`boutique ${rack}: no item card after ${step}`); break; }
          await sleep(700);
          const id = /id=(\S+)/.exec(item)[1], color = +/color=(\d+)/.exec(item)[1];
          const n0 = lines.length;
          await send('AvatarSweep', 'Now', 'mirror');
          await wait(/^WT_SWEEP_NOW mirror done/, 5000, n0);
          const mine = lines.slice(n0).find(l => l.startsWith('WT_SWEEP_NOW mirror slot=' + rack + ' '));
          const f = faultsOf(mine);
          const onHer = mine ? /id=(\S+)/.exec(mine)[1] : null;
          const rel = `mirror/${rack}_${step}.png`;
          fs.mkdirSync(path.join(outDir, 'mirror'), { recursive: true });
          await page.screenshot({ path: path.join(outDir, rel) });
          seen.push({ step, id, color, onHer, worn: mine || null, faults: f, cell: rel });
          if (onHer !== id) fail(`boutique ${rack} (${step}): the card shows ${id} but she wears ${onHer} in the mirror`);
          if (f.length) fail(`boutique ${rack} ${id}: ${f.join(',')}`);
          if (mine && rack !== 'shoes' && rack !== 'hair' && !id.endsWith(':none') && !new RegExp(' c=' + color + ' ').test(mine)) fail(`boutique ${rack} ${id}: the card's color ${color} is not on her (${mine})`);
          if (rack === 'hair' && mine && !new RegExp(' hc=' + color + ' ').test(mine)) fail(`boutique hair ${id}: the card's color ${color} is not her hair color (${/hc=\d+/.exec(mine)})`);
          const b = step === 'first' ? (button('color') || button('next')) : button('next');   // "none" has no color button
          if (step === 'next') break;
          if (!b) { fail(`boutique ${rack}: no color or next button`); break; }
          mi = lines.length;
          await click(b);
        }
        results.boutique.push({ rack, seen });
        for (const lab of ['back', 'all_done']) { const b = button(lab); if (b) { const m2 = lines.length; await click(b); await wait(/^WT_BOUTIQUE_(RACK|CLOSE)/, 3000, m2); await sleep(500); } }
      }
    }
  }

  // ---------------------------------------------------------------- 5. every face in every place, both graphics levels, every time of day on the hub (11A builder FACE)
  if (only.includes('faces')) {
    const at = async (re, ms, from = 0) => { const end = Date.now() + ms; for (;;) { for (let i = from; i < lines.length; i++) if (re.test(lines[i])) return i; if (Date.now() > end || crashed) return -1; await sleep(25); } };
    // a game that opens where it is sent (a fresh game opens on coffee; a save resumes where she was) logs only its ready line; the shops and her home are interiors off the street
    const arrived = place => INTERIORS.includes(place) ? new RegExp(`^WT_WORLD_ARRIVED place=\\S+ interior=${place}\\b`) : new RegExp(`^WT_WORLD_(ARRIVED|GAME_READY) place=${place}\\b`);
    // the fewest crew or townspeople faces each place must show (the hub: 13 townspeople and the two keepers; a venue: its crew; the boutique: its keeper)
    const fewest = place => place === 'hub' ? 8 : (INTERIORS.includes(place) ? (place === 'boutique' ? 1 : 0) : 1);
    for (const gfx of FACE_GFX) {
      for (const place of FACE_PLACES) {
        if (crashed) break;
        const hub = place === 'hub';
        const times = hub ? FACE_TIMES : [null];
        phase = `faces ${place} ${gfx}`;
        const m = lines.length;
        await page.goto(server.url + `?wt_test=1&wt_sweep=1&wt_gfx=${gfx}&wt_goto=${place}` + (hub && times[0] ? `&wt_time=${times[0]}` : ''), { waitUntil: 'load' });
        if (await at(/^WT_WORLD_GAME_READY/, READY, m) < 0) { fail(`faces ${place} ${gfx}: no ready line`); continue; }
        if (await at(/^WT_SWEEP_READY/, 10000, m) < 0) { fail('faces: the sweep hook is not in this build (AvatarSweepHook)'); break; }
        const ai = await at(arrived(place), 90000, m);
        if (ai < 0) { fail(`faces ${place} ${gfx}: she never arrived`); continue; }
        await at(/^WT_WORLD_MODE mode=Free/, 20000, ai);
        await sleep(2500);   // the place is dressed (GfxRunner), the walkers are out, the quality level is on
        const q = last(/^WT_GFX_QUALITY level=/);
        if (!q || !new RegExp(`level=${gfx}\\b`).test(q)) fail(`faces ${place}: the graphics level is not ${gfx} (${q})`);
        for (const time of times) {
          if (hub && time !== times[0]) {
            const k = lines.length;
            await send('WorldGfx', 'TestTime', time);
            await at(new RegExp(`^WT_GFX_TIME part=${time}\\b`), 5000, k);
            await sleep(2500);   // the lamps and windows switch on over 1.6 s at dusk
          }
          const tag = `${place}_${gfx}` + (time ? '_' + time : '');
          phase = 'faces ' + tag;
          const k = lines.length;
          await send('AvatarSweep', 'Faces', tag);
          const done = await at(new RegExp(`^WT_FACE ${tag} done `), 120000, k);
          const rows = lines.slice(k).filter(l => l.startsWith(`WT_FACE ${tag} who=`));
          const rec = { place, gfx, time, faces: rows.map(l => ({ who: /who=(\S+)/.exec(l)[1], faults: faultsOf(l), line: l })), shots: [] };
          if (done < 0) fail(`faces ${tag}: the check never finished`);
          // phase 12 (FIN12): with the new characters on (the build's char12 word, which follows the hub switch) the Star wears the Char12 body: her face is
          // drawn in its mesh, there is no decal head to judge (AvatarSweepCheck skips her), and the new hub's townspeople and the Interior12 keepers are
          // Char12 people too. Then only old-style faces (the venues' crew) are counted here; the new faces are judged in the 12_live_* stills.
          const newBody = lines.slice(m).some(l => /^WT_CHAR12_LIVE who=star /.test(l));
          if (newBody) rec.newBody = true;
          if (!newBody && !rec.faces.some(f => f.who.startsWith('Star:'))) fail(`faces ${tag}: the Star's face was not found`);
          const others = rec.faces.filter(f => !f.who.startsWith('Star:')).length;
          // 12.3 polish (POLA): the venues' crew wear new bodies too when the build dresses them (WT_CHAR12_CREW): no decal heads are left to count there
          const newCrew = lines.slice(m).some(l => /^WT_CHAR12_CREW /.test(l));
          if (newCrew) rec.newCrew = true;
          const want = newBody && (hub || INTERIORS.includes(place) || newCrew) ? 0 : fewest(place);
          if (others < want) fail(`faces ${tag}: only ${others} crew or townspeople faces (want ${want} or more)`);
          fs.mkdirSync(path.join(outDir, 'faces'), { recursive: true });
          for (const f of rec.faces) {
            if (!f.faults.length) continue;
            fail(`faces ${tag}: ${f.who}: ${f.faults.join(',')} (${(/ skin=.*$/.exec(f.line) || [''])[0].trim()})`);
            const v = lines.length;
            await send('AvatarSweep', 'FaceView', f.who);
            await at(/^WT_FACE view /, 4000, v);
            await page.evaluate(() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r))));
            const rel = `faces/${tag}__${f.who.replace(/[^\w.-]+/g, '_')}.png`;
            await page.screenshot({ path: path.join(outDir, rel) });
            rec.shots.push(rel);
            const o = lines.length;
            await send('AvatarSweep', 'View', 'off');
            await at(/^WT_SWEEP view off/, 4000, o);
          }
          // 12.3 polish (POLA, advisor 07:40 point 1): no old-style body may be drawn in a phase-12 scene (Place_*12, Hub12, Interior12_*). Once per place and
          // graphics level; a crowd that is still being dressed gets up to 12 s.
          if (time === times[0]) {
            let ob = null;
            for (let tries = 0; tries < 5; tries++) {
              const o = lines.length;
              await send('AvatarSweep', 'OldBodies', tag);
              const oi = await at(new RegExp(`^WT_OLDBODY ${tag} `), 5000, o);
              ob = oi < 0 ? null : lines[oi];
              if (!ob || / n=0 /.test(ob)) break;
              await sleep(3000);
            }
            rec.oldBodies = ob;
            if (!ob) fail(`faces ${tag}: the old-body check did not answer (AvatarSweepHook.OldBodies)`);
            else if (!/ n=0 /.test(ob)) fail(`faces ${tag}: old-style bodies are drawn in a phase-12 scene: ${ob.replace(/^WT_OLDBODY \S+ /, '')}`);
          }
          rec.shot = `faces/${tag}.png`;   // the place as she sees it, after the check
          await page.screenshot({ path: path.join(outDir, rec.shot) });
          results.faces.push(rec);
          console.log(`  faces ${tag}: ${rec.faces.length} faces, ${rec.faces.filter(f => f.faults.length).length} bad`);
        }
      }
    }
  }
} catch (e) {
  fail('error: ' + (e && e.stack || e));
} finally {
  if (results.errors.length) fail(`${results.errors.length} console errors: ` + results.errors.slice(0, 5).join(' | '));
  results.finishedAt = new Date().toISOString();
  results.counts = { items: results.items.length, combos: results.combos.length, reload: results.reload.length, boutique: results.boutique.reduce((a, b) => a + b.seen.length, 0),
    faces: results.faces.reduce((a, b) => a + b.faces.length, 0), faceChecks: results.faces.length, failures: results.failures.length };
  // a faces-only run writes faces.json and leaves the item sweep's build.json (read by sweep_sheets.py) alone
  const file = only.some(o => o !== 'faces') ? 'build.json' : 'faces.json';
  try { fs.writeFileSync(path.join(outDir, file), JSON.stringify(results, null, 1)); } catch (e) { console.log('could not write results', e.message); }
  if (browser) await browser.close().catch(() => {});
  if (server) server.close();
  console.log(`world_sweep: ${results.counts.items} wears, ${results.counts.combos} hair+hat, ${results.counts.reload} reloads, ${results.counts.boutique} mirror cards, `
    + `${results.counts.faces} faces in ${results.counts.faceChecks} checks, ${results.failures.length} failures -> ${outDir}`);
  process.exit(results.failures.length ? 1 : 0);
}
