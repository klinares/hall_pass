// CAM360K: walking keys that mean a WORLD direction even when the follow camera is on.
// With the follow camera on (Cam360.Active) W goes away from the lens, not north, so a test that holds ArrowUp/ArrowDown/KeyS "to walk to the mat" walks wherever the lens happens to look.
// holdWorld(dx, dz, ...) reads the lens heading from the Cam360Hook ("WT_CAM360 state ... fwd=x:y:z active=1", only present with ?wt_test) every 100 ms and presses the key(s) that go that way.
// Camera off (active=0 or no hook): the old mapping (W = +z, S = -z, D = +x, A = -x), so the same test runs on both. Nothing here weakens a check: it only changes how she is walked.
//   const ck = makeCamKeys({ page, lines, sleep });
//   const res = await ck.holdWorld(0, -1, 20000, () => s.lines.slice(mark).some(l => /^WT_BOUTIQUE_DOOR ask=leave/.test(l)));   // walk south until the card asks
export function makeCamKeys({ page, lines, sleep }) {
  const send = (o, f, v) => page.evaluate(([a, b, c]) => window.__wtInstance.SendMessage(a, b, c), [o, f, v]);
  const vec = (l, k) => { const m = new RegExp(' ' + k + '=(-?[\\d.]+):(-?[\\d.]+):(-?[\\d.]+)').exec(l); return m ? { x: +m[1], y: +m[2], z: +m[3] } : null; };
  async function camState() {
    const mk = lines.length; await send('Cam360Hook', 'Cmd', 'state');
    const end = Date.now() + 1500;
    while (Date.now() < end) {
      for (let i = mk; i < lines.length; i++) if (/^WT_CAM360 state/.test(lines[i])) {
        const l = lines[i], her = vec(l, 'her'), fwd = vec(l, 'fwd'), act = /active=(\d)/.exec(l);
        if (!her || !fwd) return null;
        const n = Math.hypot(fwd.x, fwd.z) || 1;
        return { line: l, her, fwd: { x: fwd.x / n, z: fwd.z / n }, active: act ? +act[1] : 0 };
      }
      await sleep(40);
    }
    return null;   // no hook: the camera is off (or the page is not in test mode): the world-axis mapping applies
  }
  /** Which keys go toward the world direction (dx, dz) for a lens looking along fwd (camera on), or along +z (camera off). */
  function keysFor(dx, dz, cs) {
    const fx = cs && cs.active ? cs.fwd.x : 0, fz = cs && cs.active ? cs.fwd.z : 1;
    const d = Math.hypot(dx, dz) || 1, f = (dx * fx + dz * fz) / d, r = (dx * fz - dz * fx) / d;   // forward and right parts of the way to go (as world_walkprompt.mjs keyWalk)
    return { KeyW: f > 0.35, KeyS: f < -0.35, KeyD: r > 0.35, KeyA: r < -0.35 };
  }
  /** Holds the keys toward the world direction (dx, dz) until stop() is true or ms pass; returns 'stopped' | 'timeout'. The keys are always let go. */
  async function holdWorld(dx, dz, ms, stop) {
    const down = new Set();
    const set = async (c, on) => { if (on && !down.has(c)) { down.add(c); await page.keyboard.down(c); } else if (!on && down.has(c)) { down.delete(c); await page.keyboard.up(c); } };
    const end = Date.now() + ms;
    try {
      while (Date.now() < end) {
        if (stop && await stop()) return 'stopped';
        const ks = keysFor(dx, dz, await camState());
        for (const c of Object.keys(ks)) await set(c, ks[c]);
        await sleep(100);
      }
      return stop && await stop() ? 'stopped' : 'timeout';
    } finally { for (const c of [...down]) await set(c, false); }
  }
  /** Like holdWorld but toward a world point (x, z) given a function for her position ({x, z} or null); stops within tol metres or when stop() is true. */
  async function keysToPoint(x, z, pos, tol, ms, stop) {
    const down = new Set();
    const set = async (c, on) => { if (on && !down.has(c)) { down.add(c); await page.keyboard.down(c); } else if (!on && down.has(c)) { down.delete(c); await page.keyboard.up(c); } };
    const end = Date.now() + ms;
    try {
      while (Date.now() < end) {
        if (stop && await stop()) return 'stopped';
        const p = await pos(); if (!p) { await sleep(100); continue; }
        const dx = x - p.x, dz = z - p.z;
        if (Math.hypot(dx, dz) < tol) return 'reached';
        const ks = keysFor(dx, dz, await camState());
        for (const c of Object.keys(ks)) await set(c, ks[c]);
        await sleep(100);
      }
      return 'timeout';
    } finally { for (const c of [...down]) await set(c, false); }
  }
  return { camState, keysFor, holdWorld, keysToPoint };
}
