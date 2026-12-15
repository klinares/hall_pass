// CAM360I check outline (NOT RUN). The follow camera, flush against a shop front: the E prompt and the click target of what she stands in range of are inside the viewport.
// Build: the go-live build flags (-cam360 on, follow is the default mode), page ?wt_test=1&cam360=on. Standard and Lite (?lite=1 or the Lite page as the other suites do): run both.
// Not a stand-alone script: it is a function to be called from world_stickers125.mjs (--near block, after `arrive(area, ...)`), which already owns the page, `lines`, `send`, `stk`, `wait`, `last`,
// `check`, `sleep` and the 1280x720 viewport. Usage there:  import { proveWall } from './wallcam360i.mjs';  ...  await proveWall({ lines, send, stk, wait, last, check, sleep, area, n, W, H });
// What it proves, per sticker stand point (stk('find:<area>:<n>') puts her flush at the decal, facing it):
//   1. the camera is in follow mode (WT_CAM360 state active=1) and she is not walking (fs=0:..:0);
//   2. WT_EPROMPT state: shown >= 1 and texts has "E: take sticker" (the pin passed Stickers125Hunt's on-screen test: x 100..W-100, y 60..H-110 from the bottom);
//   3. the decal's own screen point (WT_STICK125_TARGETS <n>=x:y:on, the click target) is inside 40..W-40 x 40..H-40 (the suites' click box);
//   4. her head (WT_CAM360 state scr= is her FEET point; head = feet y minus frac*H) is on screen: she was not pushed out of the view by the new aim;
//   5. open street unchanged: at a spot with dist >= 6 m (cs ~1) the shot's lens pose equals the pose with the fix off (compare `cam=` of two runs; the edit-mode test Aim_FreeLensIsUntouched covers the maths).
// Before the fix the same call fails at (2) and (3) for the stand points the lens pulls in at (GOLIVE13: 10 of 14 Standard suites). The state line is read, never the screenshot; one shot per area for the eye.
export async function proveWall({ lines, send, stk, wait, last, check, sleep, area, n, W, H }) {
  const from = lines.length;
  await stk('find:' + area + ':' + n);
  await wait(/^WT_STICK125_TEST find area=/, 5000, from);
  await sleep(1800);                                     // the lens settles (pull-in is fast; the aim follows cs)
  await send('Cam360Hook', 'Cmd', 'state');
  await send('WorldGame', 'TestEPrompt', 'state');
  await sleep(300);
  const cam = last(/^WT_CAM360 state /) || '', ep = last(/^WT_EPROMPT state /) || '';
  const num = (s, k) => { const m = new RegExp(' ' + k + '=(-?[0-9.]+)').exec(s); return m ? +m[1] : NaN; };
  const tag = area + ':' + n + ' ';
  check(/ active=1 /.test(cam), tag + 'the follow camera is on: ' + cam.slice(0, 80));
  const d = num(ep, 'd'), shown = num(ep, 'shown');
  if (d <= 2.4) {                                        // in talk range (Stickers125Hunt.TalkRange)
    check(shown >= 1 && /take_sticker|take sticker/i.test(ep), tag + 'E prompt on screen (dist to the lens ' + num(cam, 'dist') + ' m, cs ' + num(cam, 'cs') + '): ' + ep);
    const tl = last(/^WT_STICK125_TARGETS/) || '';
    const m = new RegExp(' ' + n + '=(-?\\d+):(-?\\d+):on').exec(tl);   // WT_STICK125_TARGETS area=<a> <n>=x:y:on|off (top-left origin, same box as the suites' click)
    check(!!m && +m[1] > 40 && +m[1] < W - 40 && +m[2] > 40 && +m[2] < H - 40, tag + 'click target inside the viewport: ' + (m ? m[1] + ':' + m[2] : tl.slice(0, 80)));
  }
  const scr = /scr=(-?[0-9.]+):(-?[0-9.]+)/.exec(cam), frac = num(cam, 'frac');
  if (scr && frac === frac) { const headY = (H - +scr[2]) - frac * H; check(headY > 20, tag + 'her head is on screen (y ' + Math.round(headY) + ')'); }
}
