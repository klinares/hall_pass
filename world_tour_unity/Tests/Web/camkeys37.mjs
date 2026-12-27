// CAM37: walking keys that mean a WORLD direction with the third-person camera on. The camera eases round behind her as she walks, so a test that holds W or ArrowDown "to go north/south"
// would walk wherever the lens happens to look. These read the heading the held keys use from Cam37Hook (only with ?wt_test) and turn the wanted world direction into it.
// No hook or camera off: the old mapping (W = +z, D = +x). Nothing here changes what a test checks: only how she is steered.
const sleep = ms => new Promise(r => setTimeout(r, ms));

async function heading(page, lines) {
  const mk = lines.length;
  await page.evaluate(() => window.__wtInstance.SendMessage('Cam37Hook', 'Cmd', 'state'));
  const end = Date.now() + 700;
  while (Date.now() < end) {
    for (let i = mk; i < lines.length; i++) {
      const l = typeof lines[i] === 'string' ? lines[i] : lines[i].text;
      if (!/^WT_CAM37 state/.test(l)) continue;
      const m = / keyyaw=(-?[\d.]+)/.exec(l), f = / fwd=(-?[\d.]+):-?[\d.]+:(-?[\d.]+)/.exec(l);
      const on = / active=1/.test(l) && m;
      const key = on ? +m[1] * Math.PI / 180 : 0;
      return { key, view: on && f ? Math.atan2(+f[1], +f[2]) : key };
    }
    await sleep(25);
  }
  return { key: 0, view: 0 };
}

/** World (dx, dz) as [right, forward] for the keys: use in place of dx (D/A) and dz (W/S). Same size, so a test's own thresholds still apply. */
// The game keeps the held keys' heading while the same keys stay down, and takes the view's heading for a new combination (CAM37). `down` (the codes the test holds now) and `thr`
// (its own threshold) let this do the same: without them a change of keys was worked out with the old heading and she could go back and forth.
export async function camTurn(page, lines, dx, dz, down, thr = 0.35) {
  const h = await heading(page, lines);
  const by = a => { const s = Math.sin(a), c = Math.cos(a); return [dx * c - dz * s, dx * s + dz * c]; };
  const same = ([r, f]) => !!down && down.size > 0 && down.has('KeyD') === (r > thr) && down.has('KeyA') === (r < -thr) && down.has('KeyW') === (f > thr) && down.has('KeyS') === (f < -thr);
  const kept = by(h.key);
  return !down || down.size === 0 || same(kept) ? kept : by(h.view);
}

/** World (dx, dz) as [right, forward] in the view as it is now (not the held keys' heading): for reading where something lies on the screen. */
export async function viewTurn(page, lines, dx, dz) {
  const h = await heading(page, lines), s = Math.sin(h.view), c = Math.cos(h.view);
  return [dx * c - dz * s, dx * s + dz * c];
}

/** Holds the keys toward the world direction (dx, dz) while `pending` runs; resolves to what it resolves to. */
export async function holdUntil(page, lines, dx, dz, pending) {
  let done = false, value, error;
  pending.then(v => { value = v; done = true; }, e => { error = e; done = true; });
  const down = new Set();
  const set = async (c, on) => { if (on && !down.has(c)) { down.add(c); await page.keyboard.down(c); } else if (!on && down.has(c)) { down.delete(c); await page.keyboard.up(c); } };
  const d = Math.hypot(dx, dz) || 1;
  try {
    while (!done) {
      const [r, f] = await camTurn(page, lines, dx / d, dz / d, down, 0.35);
      if (done) break;
      await set('KeyD', r > 0.35); await set('KeyA', r < -0.35); await set('KeyW', f > 0.35); await set('KeyS', f < -0.35);
      await sleep(60);
    }
  } finally { for (const c of [...down]) await set(c, false); }
  if (error) throw error;
  return value;
}
