// BUILD31: unit cases for mem_judge.mjs (node only, no browser): node Tests/Web/mem_judge.test.mjs
import assert from 'node:assert/strict';
import { test } from 'node:test';
import { judgeBuffers, needsMore, judgeFlat, needsMoreFlat, flatFrom } from './mem_judge.mjs';

/** The editor's rule as world_memory.mjs runs it: samples at 0, 50, ... 200 changes, then up to two extra intervals taken from `later`. */
function editor(counts, later = []) {
  const list = counts.slice(), planned = 5, from = flatFrom(planned);
  for (const v of later.slice(0, 2)) {
    if (!needsMore(list.slice(1), 1.15) && !needsMoreFlat(list.slice(from))) break;
    list.push(v);
  }
  return judgeBuffers(list.slice(1), 1.15).every(Boolean) && judgeFlat(list.slice(from)).every(Boolean);
}

test('flat run passes', () => assert.ok(editor([1901, 2066, 2070, 2068, 2070])));
test('step early passes', () => assert.ok(editor([2029, 2070, 2180, 2182, 2178])));
test('step just before the last interval passes', () => assert.ok(editor([1905, 2065, 2070, 2070, 2175], [2173])));
test('step in the last interval takes one more sample and passes when level', () => {
  const b = [1902, 2063, 2065, 2061, 2179];   // recorded, build30 mem_rep2
  assert.ok(needsMoreFlat(b.slice(flatFrom(5))));
  assert.ok(!editor(b), 'not judged level without the extra sample');
  assert.ok(editor(b, [2175]));
});
test('a second step after the extra interval fails', () => assert.ok(!editor([1902, 2063, 2065, 2061, 2179], [2290])));
test('steady climb fails', () => assert.ok(!editor([1900, 2060, 2170, 2280, 2390], [2500, 2610])));
test('a slow climb (about 1.4 percent an interval) is not passed off as a step', () => {
  assert.ok(!editor([1900, 2060, 2090, 2120, 2150], [2172, 2194]));
});
test('two steps inside the window fail', () => assert.deepEqual(judgeFlat([2000, 2120, 2240, 2240]), [true, false, true]));
test('a huge step fails and asks for no more', () => {
  assert.ok(!needsMoreFlat([2000, 2900]));
  assert.ok(!judgeFlat([2000, 2900, 2900]).every(Boolean));
});
