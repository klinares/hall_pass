// ART-J: how world_memory.mjs judges the live GL buffer COUNT. In builds 24 and 25 it rose once by 350 to 600 (about 8 to 16 MB), at a different moment each time
// (editor changes 50 to 100, boutique visit 15 or 20), with no rise in Unity meshes, materials, textures or objects, and then stayed level: read as the engine's
// buffer pool growing to a new high-water mark, not a leak. So one level step is allowed; a count that is still climbing fails.
export const POOL_STEP = 700;                                            // the largest one-off step let through, above the usual tolerance
export const level = (prev, last) => last <= prev * 1.01 + 2;           // did not climb over the last interval
const usual = (ref, tol) => ref * tol + 5;

/** buf: the counts from the warm-up sample on. True when the run should go on for another interval before judging. */
export function needsMore(buf, tol) {
  const n = buf.length;
  return n >= 2 && buf[n - 1] > usual(buf[0], tol) && !level(buf[n - 2], buf[n - 1]);
}

/** buf: the counts from the warm-up sample on. One boolean for each sample after the first. */
export function judgeBuffers(buf, tol) {
  const n = buf.length, stopped = n >= 2 && level(buf[n - 2], buf[n - 1]);
  return buf.slice(1).map(v => v <= usual(buf[0], tol) || (stopped && v <= usual(buf[0], tol) + POOL_STEP));
}

// BUILD31: the editor's "flat in the last third" rule. The pool's one step (about 110 buffers) can land anywhere, so the window may hold one level step:
// a second rise fails (a climbing count), and a step in the very last interval is not yet known to be level, so the run takes one more interval.
/** Where the window starts, from the number of samples the run plans to take (extra intervals must not move it). */
export const flatFrom = planned => Math.floor(planned * 2 / 3);

/** tail: the counts of the window, its first sample included. One boolean for each sample after the first. */
export function judgeFlat(tail) {
  let base = tail[0], steps = 0;
  return tail.slice(1).map((v, i) => {
    if (steps ? v <= base * 1.005 + 2 : level(base, v)) return true;   // after the step: half the usual slack, so a climb is not passed off as a step
    const first = ++steps === 1, seenLevel = i + 2 < tail.length, small = v <= base + POOL_STEP;
    base = v;
    return first && seenLevel && small;
  });
}

/** True when the window's only rise is in its last interval: take one more before judging. */
export function needsMoreFlat(tail) {
  const n = tail.length;
  return n >= 2 && judgeFlat(tail.slice(0, -1)).every(Boolean) && tail.slice(0, -1).every(v => level(tail[0], v)) && !level(tail[0], tail[n - 1]) && tail[n - 1] <= tail[0] + POOL_STEP;
}
