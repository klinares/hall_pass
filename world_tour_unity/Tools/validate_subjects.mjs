/* Checks science.json, social_studies.json and subjects_config.json (phase 11B), so an item typed by hand can be
   checked before pushing. validate_data.mjs runs these checks too, after weeks.json and math_config.json.

   node world_tour_unity/Tools/validate_subjects.mjs [science.json] [social_studies.json] [subjects_config.json]

   With no paths it checks the deployed copies in world/StreamingAssets/ (or the project copies in
   world_tour_unity/Assets/StreamingAssets/ for a file that isn't deployed yet). Prints "ok", or a numbered list.
   Errors exit 1; warnings alone exit 0. The rules and field names are in SUBJECTS_FORMAT.md.
   Node only for now: the 11B C# loader should give the same findings (add parity samples when it exists). */
import { readFileSync, existsSync, readdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { err, warn, get, blank, describe, unknown, expect, isWhole, hasErrors, asciiLower, parseOrReport, show } from './validate_data.mjs';

export const SUBJECTS = [
  { subject: 'science', file: 'science.json', prefix: 'sci' },
  { subject: 'social_studies', file: 'social_studies.json', prefix: 'ss' },
];
export const KINDS = ['choice', 'order', 'match', 'true_false_reason', 'fill_in'];
const ITEM_FIELDS = ['id', 'unit', 'level', 'kind', 'prompt', 'answer', 'wrong', 'mistake', 'hints', 'explanation', 'source_note', 'season'];
const MIX_KEYS = ['math', 'words', 'science', 'social_studies'];
const LEVEL_KEYS = ['MAX_LEVEL', 'START_LEVEL'];
const LOWEST_LEVEL = 0, HIGHEST_LEVEL = 3, MAX_AFTER = 20;

/* lengths the docked question panel can show without scrolling (characters), and the reading-level word guide */
export const LIMITS = { prompt: 170, choice: 70, line: 120, explanation: 180, accepted: 40, promptWords: 25 };
const ORDER_MIN = 3, ORDER_MAX = 6, MATCH_MIN = 3, MATCH_MAX = 5, HINTS = 2, WRONG = 3;
const UNIT_ID = /^[a-z][a-z_]*$/;
const BRITISH = ['colour', 'favour', 'neighbour', 'centre', 'metre', 'litre', 'theatre', 'behaviour', 'labour', 'honour', 'organise', 'realise', 'recognise', 'travelled', 'grey', 'defence', 'programme', 'cosy'];

const words = s => s.split(/\s+/).filter(w => w.length > 0).length;
const str = (node, key) => { const v = get(node, key); return v && v.kind === 'string' ? v.text : null; };
const short = s => s.length > 40 ? s.slice(0, 40) + '...' : s;

/* one sentence: count sentence ends after taking out abbreviations like U.S. and D.C. */
const sentences = s => (s.replace(/\b(?:[A-Za-z]\.){2,}/g, 'X').match(/[.!?](\s|$)/g) || []).length;

function text(f, file, at, key, node, max, required = true) {
  const v = get(node, key);
  if (!v) { if (required) f.push(err(file, node.line, `${at}: "${key}" is missing`)); return null; }
  if (!expect(f, file, at, key, v, 'string')) return null;
  if (blank(v.text)) { f.push(err(file, v.line, `${at}: "${key}" is empty`)); return null; }
  checkLine(f, file, at, key, v, max);
  return v.text;
}
function checkLine(f, file, at, what, v, max, edgeSpace = true) {
  if (v.text.length > max) f.push(err(file, v.line, `${at}: ${what} is ${v.text.length} characters long; keep it to ${max} so it fits the panel`));
  if (edgeSpace && v.text !== v.text.replace(/^\s+|\s+$/g, '')) f.push(warn(file, v.line, `${at}: ${what} starts or ends with a space`));
  if (/\s{2,}/.test(v.text)) f.push(warn(file, v.line, `${at}: ${what} has two spaces in a row`));
  const lw = asciiLower(v.text);
  for (const b of BRITISH) if (new RegExp(`\\b${b}`).test(lw)) f.push(warn(file, v.line, `${at}: ${what} uses "${b}"; use American spelling`));
}
function list(f, file, at, key, node, required = true) {
  const v = get(node, key);
  if (!v) { if (required) f.push(err(file, node.line, `${at}: "${key}" is missing`)); return null; }
  return expect(f, file, at, key, v, 'array') ? v : null;
}
function strings(f, file, at, key, arr, max, edgeSpace = true) {
  const out = [];
  arr.items.forEach((v, i) => {
    const what = `${key} #${i + 1}`;
    if (v.kind !== 'string') { f.push(err(file, v.line, `${at}: ${what} should be text in double quotes, but it is ${describe(v)}`)); return; }
    if (blank(v.text)) { f.push(err(file, v.line, `${at}: ${what} is empty`)); return; }
    checkLine(f, file, at, what, v, max, edgeSpace);
    out.push(v.text);
  });
  return out;
}
const dupes = xs => { const seen = new Set(), d = []; for (const x of xs) { const k = asciiLower(x); if (seen.has(k)) d.push(x); seen.add(k); } return d; };
const hasWord = (hay, needle) => new RegExp(`(^|[^a-z0-9])${needle.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}([^a-z0-9]|$)`).test(asciiLower(hay));

/* ---------------- one subject file ---------------- */

/* returns { units: Map(unit id -> { levels: Set }) or null, refused, ids: [{id, line, file}], findings }; refused means the game leaves the subject out */
export function checkSubjectFile(textIn, spec, file = spec.file) {
  const f = [];
  const out = { units: null, refused: true, ids: [], findings: f, count: 0 };
  const root = parseOrReport(textIn, file, f);
  if (!root) return out;
  if (root.kind !== 'object') { f.push(err(file, root.line, 'the file should be a { } block holding "subject", "units" and "items"')); return out; }
  unknown(f, file, root, 'the top level', ['subject', 'units', 'items']);
  const subject = text(f, file, 'the top level', 'subject', root, 40);
  if (subject !== null && subject !== spec.subject) f.push(err(file, root.line, `the top level: "subject" should be "${spec.subject}" in ${spec.file}, but it is "${subject}"`));

  const units = new Map();
  const ul = list(f, file, 'the top level', 'units', root);
  if (ul) {
    if (ul.items.length === 0) f.push(err(file, ul.line, 'the top level: "units" is empty'));
    ul.items.forEach((u, i) => {
      const at = `unit #${i + 1}`;
      if (u.kind !== 'object') { f.push(err(file, u.line, `${at} should be a { } block, but it is ${describe(u)}`)); return; }
      unknown(f, file, u, at, ['id', 'name']);
      const id = text(f, file, at, 'id', u, 40);
      text(f, file, at, 'name', u, 60);
      if (id === null) return;
      if (!UNIT_ID.test(id)) f.push(err(file, u.line, `${at}: the id "${id}" should be lowercase letters and _ only, like earth_systems`));
      else if (units.has(id)) f.push(err(file, u.line, `${at}: the unit id "${id}" is already used higher in the file`));
      else units.set(id, { levels: new Set(), line: u.line, count: 0 });
    });
  }

  const il = list(f, file, 'the top level', 'items', root);
  if (il) {
    if (il.items.length === 0) f.push(err(file, il.line, 'the top level: there are no items'));
    il.items.forEach((it, i) => checkItem(f, file, spec, it, i, units, out.ids));
    out.count = il.items.length;
  }
  if (ul) out.units = units;   /* the unit list is enough for the config check */
  out.refused = hasErrors(f);
  return out;
}

function checkItem(f, file, spec, it, i, units, ids) {
  let at = `item #${i + 1}`;
  if (it.kind !== 'object') { f.push(err(file, it.line, `${at} should be a { } block, but it is ${describe(it)}`)); return; }
  const idv = get(it, 'id');
  if (idv && idv.kind === 'string' && !blank(idv.text)) at = `item ${idv.text}`;
  unknown(f, file, it, at, ITEM_FIELDS);

  const id = text(f, file, at, 'id', it, 60);
  const unit = text(f, file, at, 'unit', it, 40);
  if (unit !== null && !units.has(unit)) f.push(err(file, it.line, `${at}: the unit "${unit}" is not in this file's "units" list (units: ${[...units.keys()].join(', ')})`));
  // 12X.3: a seasonal item says "season": "christmas" and is numbered sci.xmas.001 (ss.xmas.001), still with one of the file's units
  const seasonV = get(it, 'season');
  const seasonal = !!seasonV;
  if (seasonal && !(seasonV.kind === 'string' && seasonV.text === 'christmas')) f.push(err(file, seasonV.line, `${at}: "season" should be "christmas"`));
  if (id !== null) {
    ids.push({ id, line: it.line, file });
    if (seasonal) {
      if (!new RegExp(`^${spec.prefix}\\.xmas\\.[0-9]{3}$`).test(id))
        f.push(warn(file, it.line, `${at}: seasonal ids are written ${spec.prefix}.xmas.001, ${spec.prefix}.xmas.002 and so on`));
    } else if (unit !== null && !new RegExp(`^${spec.prefix}\\.${unit}\\.[0-9]{3}$`).test(id))
      f.push(warn(file, it.line, `${at}: ids are written ${spec.prefix}.${unit}.001, ${spec.prefix}.${unit}.002 and so on`));
  }

  let level = null;
  const lv = get(it, 'level');
  if (!lv) f.push(err(file, it.line, `${at}: "level" is missing`));
  else if (!isWhole(lv) || Number(lv.text) < LOWEST_LEVEL || Number(lv.text) > HIGHEST_LEVEL)
    f.push(err(file, lv.line, `${at}: "level" should be a whole number from ${LOWEST_LEVEL} to ${HIGHEST_LEVEL}, but it is ${describe(lv)}`));
  else level = Number(lv.text);
  if (unit !== null && units.has(unit) && level !== null) { units.get(unit).levels.add(level); units.get(unit).count++; }

  const kind = text(f, file, at, 'kind', it, 40);
  if (kind !== null && !KINDS.includes(kind)) f.push(err(file, it.line, `${at}: the kind "${kind}" is not one the game knows (kinds: ${KINDS.join(', ')})`));

  const pv = get(it, 'prompt');
  const prompt = text(f, file, at, 'prompt', it, LIMITS.prompt);
  if (prompt !== null) {
    if (words(prompt) > LIMITS.promptWords) f.push(warn(file, pv.line, `${at}: the prompt has ${words(prompt)} words; aim for ${LIMITS.promptWords} or fewer`));
    const blanks = (prompt.match(/___/g) || []).length;
    if (kind === 'fill_in' && blanks !== 1) f.push(err(file, pv.line, `${at}: a fill_in prompt needs exactly one ___ where the answer goes (it has ${blanks})`));
    if (kind !== null && KINDS.includes(kind) && kind !== 'fill_in' && blanks > 0) f.push(err(file, pv.line, `${at}: only fill_in prompts have a ___ blank`));
  }

  const answers = checkAnswer(f, file, at, kind, it);

  /* wrong choices: choice and true_false_reason have exactly three, each with a why */
  const wantsWrong = kind === 'choice' || kind === 'true_false_reason';
  const wv = get(it, 'wrong');
  if (wantsWrong) {
    const wl = list(f, file, at, 'wrong', it);
    if (wl) {
      if (wl.items.length !== WRONG) f.push(err(file, wl.line, `${at}: "wrong" needs exactly ${WRONG} wrong choices, but it has ${wl.items.length}`));
      const texts = [];
      wl.items.forEach((w, j) => {
        const wat = `${at}, wrong #${j + 1}`;
        if (w.kind !== 'object') { f.push(err(file, w.line, `${wat} should be a { } block with "text" and "why", but it is ${describe(w)}`)); return; }
        unknown(f, file, w, wat, ['text', 'why']);
        const t = text(f, file, wat, 'text', w, kind === 'choice' ? LIMITS.choice : LIMITS.line);
        text(f, file, wat, 'why', w, LIMITS.line);
        if (t !== null) texts.push(t);
      });
      for (const d of dupes(texts)) f.push(err(file, wl.line, `${at}: the wrong choice "${short(d)}" is there twice`));
      if (answers && answers.right !== null && texts.some(t => asciiLower(t) === asciiLower(answers.right)))
        f.push(err(file, wl.line, `${at}: a wrong choice is the same as the right answer`));
    }
  } else if (wv && kind !== null && KINDS.includes(kind)) f.push(err(file, wv.line, `${at}: only choice and true_false_reason items have "wrong"; ${kind} items use "mistake"`));

  /* mistake: order and match explain the common mistake in one line; fill_in may */
  const mv = get(it, 'mistake');
  if (kind === 'order' || kind === 'match') text(f, file, at, 'mistake', it, LIMITS.line);
  else if (kind === 'fill_in') text(f, file, at, 'mistake', it, LIMITS.line, false);
  else if (mv && wantsWrong) f.push(err(file, mv.line, `${at}: ${kind} items explain mistakes in each wrong choice's "why", not in "mistake"`));

  const hl = list(f, file, at, 'hints', it);
  if (hl) {
    if (hl.items.length !== HINTS) f.push(err(file, hl.line, `${at}: "hints" needs exactly ${HINTS} hint steps, but it has ${hl.items.length}`));
    const hs = strings(f, file, at, 'hint', hl, LIMITS.line);
    for (const d of dupes(hs)) f.push(err(file, hl.line, `${at}: the hint "${short(d)}" is there twice`));
    const giveaways = !answers ? [] : kind === 'fill_in' ? answers.accepted : kind === 'choice' && answers.right ? [answers.right] : [];
    for (const h of hs) for (const g of giveaways) if (hasWord(h, asciiLower(g))) f.push(warn(file, hl.line, `${at}: the hint "${short(h)}" gives the answer away`));
  }

  const ev = get(it, 'explanation');
  const ex = text(f, file, at, 'explanation', it, LIMITS.explanation);
  if (ex !== null && sentences(ex) !== 1) f.push(warn(file, ev.line, `${at}: the explanation should be one sentence ending in . ! or ?`));
  text(f, file, at, 'source_note', it, 80);
}

/* returns { right, accepted } for the hint and wrong-choice checks, or null */
function checkAnswer(f, file, at, kind, it) {
  const v = get(it, 'answer');
  if (!v) { f.push(err(file, it.line, `${at}: "answer" is missing`)); return null; }
  switch (kind) {
    case 'choice': {
      const t = text(f, file, at, 'answer', it, LIMITS.choice);
      return { right: t, accepted: [] };
    }
    case 'true_false_reason': {
      if (!expect(f, file, at, 'answer', v, 'object')) return null;
      unknown(f, file, v, `${at}, answer`, ['value', 'reason']);
      const val = get(v, 'value');
      if (!val) f.push(err(file, v.line, `${at}: the answer needs "value": true or false`));
      else expect(f, file, `${at}, answer`, 'value', val, 'bool');
      const r = text(f, file, `${at}, answer`, 'reason', v, LIMITS.line);
      return { right: r, accepted: [] };
    }
    case 'order': {
      if (!expect(f, file, at, 'answer', v, 'array')) return null;
      if (v.items.length < ORDER_MIN || v.items.length > ORDER_MAX)
        f.push(err(file, v.line, `${at}: an order answer lists ${ORDER_MIN} to ${ORDER_MAX} steps in the right order, but it has ${v.items.length}`));
      const steps = strings(f, file, at, 'step', v, LIMITS.choice);
      for (const d of dupes(steps)) f.push(err(file, v.line, `${at}: the step "${short(d)}" is there twice`));
      return { right: null, accepted: [] };
    }
    case 'match': {
      if (!expect(f, file, at, 'answer', v, 'array')) return null;
      if (v.items.length < MATCH_MIN || v.items.length > MATCH_MAX)
        f.push(err(file, v.line, `${at}: a match answer has ${MATCH_MIN} to ${MATCH_MAX} pairs, but it has ${v.items.length}`));
      const lefts = [], rights = [];
      v.items.forEach((p, j) => {
        const pat = `${at}, pair #${j + 1}`;
        if (p.kind !== 'object') { f.push(err(file, p.line, `${pat} should be a { } block with "left" and "right", but it is ${describe(p)}`)); return; }
        unknown(f, file, p, pat, ['left', 'right']);
        const l = text(f, file, pat, 'left', p, LIMITS.choice), r = text(f, file, pat, 'right', p, LIMITS.choice);
        if (l !== null) lefts.push(l);
        if (r !== null) rights.push(r);
      });
      for (const d of [...dupes(lefts), ...dupes(rights)]) f.push(err(file, v.line, `${at}: "${short(d)}" is in two pairs; each side must be different`));
      return { right: null, accepted: [] };
    }
    case 'fill_in': {
      if (!expect(f, file, at, 'answer', v, 'array')) return null;
      if (v.items.length === 0) f.push(err(file, v.line, `${at}: a fill_in answer lists the accepted answers, but it is empty`));
      const acc = strings(f, file, at, 'accepted answer', v, LIMITS.accepted, false);
      for (const a of acc) {
        if (asciiLower(a) !== a) f.push(err(file, v.line, `${at}: the accepted answer "${a}" must be lowercase (typed answers are lowercased before matching)`));
        if (a !== a.replace(/^\s+|\s+$/g, '')) f.push(err(file, v.line, `${at}: the accepted answer "${a}" starts or ends with a space`));
      }
      for (const d of dupes(acc)) f.push(err(file, v.line, `${at}: the accepted answer "${d}" is there twice`));
      return { right: null, accepted: acc };
    }
    default: return null;   /* the kind was already reported */
  }
}

/* Phase 11B parity: the game skips a bad item instead of refusing the file. Which items would it skip? Each item is checked on its own
   (an item with any error, or the later of two with the same id), and the top of the file (subject, units, items list) refuses it all.
   The C# loader (SubjectFiles) must skip exactly these: DataSamples/subjects_expected.json, written by --parity-subjects <dir>. */
export function skippedItems(textIn, spec) {
  const top = [];
  const root = parseOrReport(textIn, spec.file, top);
  if (!root || root.kind !== 'object') return { refused: true, skipped: [] };
  const whole = checkSubjectFile(textIn, spec);
  const units = whole.units || new Map();
  const il = get(root, 'items');
  const topErrors = whole.findings.filter(x => x.severity === 'E' && !/^item /.test(x.message));
  if (!units.size || topErrors.length || !il || il.kind !== 'array' || il.items.length === 0) return { refused: true, skipped: [] };
  const skipped = [], seen = new Set();
  let kept = 0;
  il.items.forEach((it, i) => {
    const f = [], ids = [];
    checkItem(f, spec.file, spec, it, i, units, ids);
    const idv = it.kind === 'object' ? get(it, 'id') : null;
    const name = idv && idv.kind === 'string' && !blank(idv.text) ? idv.text : `#${i + 1}`;
    let bad = hasErrors(f);
    if (ids.length) { if (seen.has(ids[0].id)) bad = true; else seen.add(ids[0].id); }
    if (bad) skipped.push(name); else kept++;
  });
  return { refused: kept === 0, skipped };
}

/* ---------------- subjects_config.json ---------------- */

function wholeIn(f, file, at, key, node, lo, hi) {
  const v = get(node, key);
  if (!v) return null;
  if (!isWhole(v) || Number(v.text) < lo || Number(v.text) > hi) {
    f.push(err(file, v.line, `${at}: "${key}" should be a whole number from ${lo} to ${hi}, but it is ${describe(v)}`));
    return null;
  }
  return Number(v.text);
}

/* subjects: { science: Map(unit -> {levels}) or null, social_studies: ... } from the subject files */
export function checkSubjectsConfig(textIn, subjects, file = 'subjects_config.json') {
  const f = [];
  const root = parseOrReport(textIn, file, f);
  if (!root) return { findings: f };
  if (root.kind !== 'object') { f.push(err(file, root.line, 'the file should be a { } block holding "ENABLED_UNITS" and "SHOW_MIX"')); return { findings: f }; }
  unknown(f, file, root, 'the top level', ['ENABLED_UNITS', 'SHOW_MIX', 'LEVEL_UP_AFTER', 'LEVEL_DOWN_AFTER', 'LEVELS', 'WRITING_HTML_BOX']);
  const names = SUBJECTS.map(s => s.subject);
  /* 11D: the notebook's writing box as a browser text box with spell check (true) or the game's own box (false, the default) */
  const hb = get(root, 'WRITING_HTML_BOX');
  if (hb) expect(f, file, 'the top level', 'WRITING_HTML_BOX', hb, 'bool');

  const on = {};   /* subject -> Set of units switched on (a unit left out is on) */
  for (const s of names) on[s] = subjects[s] ? new Set(subjects[s].keys()) : null;
  const eu = get(root, 'ENABLED_UNITS');
  if (eu && expect(f, file, 'the top level', 'ENABLED_UNITS', eu, 'object')) {
    unknown(f, file, eu, 'ENABLED_UNITS', names);
    for (const s of names) {
      const one = get(eu, s);
      if (!one || !expect(f, file, 'ENABLED_UNITS', s, one, 'object')) continue;
      for (const fld of one.fields) {
        const at = `ENABLED_UNITS.${s}`;
        if (subjects[s] && !subjects[s].has(fld.key))
          f.push(err(file, fld.line, `${at}: "${fld.key}" is not a unit in ${s}.json (units: ${[...subjects[s].keys()].join(', ')})`));
        if (!expect(f, file, at, fld.key, fld.value, 'bool')) continue;
        if (on[s] && !fld.value.bool) on[s].delete(fld.key);
      }
    }
  }

  const mix = {};
  const sm = get(root, 'SHOW_MIX');
  if (sm && expect(f, file, 'the top level', 'SHOW_MIX', sm, 'object')) {
    unknown(f, file, sm, 'SHOW_MIX', MIX_KEYS);
    for (const k of MIX_KEYS) mix[k] = wholeIn(f, file, 'SHOW_MIX', k, sm, 0, 100);
  }
  for (const k of ['LEVEL_UP_AFTER', 'LEVEL_DOWN_AFTER']) wholeIn(f, file, 'the top level', k, root, 1, MAX_AFTER);

  const caps = {};
  const lv = get(root, 'LEVELS');
  if (lv && expect(f, file, 'the top level', 'LEVELS', lv, 'object')) {
    unknown(f, file, lv, 'LEVELS', names);
    for (const s of names) {
      const one = get(lv, s);
      if (!one || !expect(f, file, 'LEVELS', s, one, 'object')) continue;
      unknown(f, file, one, `LEVELS.${s}`, LEVEL_KEYS);
      const max = wholeIn(f, file, `LEVELS.${s}`, 'MAX_LEVEL', one, LOWEST_LEVEL, HIGHEST_LEVEL);
      const start = wholeIn(f, file, `LEVELS.${s}`, 'START_LEVEL', one, LOWEST_LEVEL, HIGHEST_LEVEL);
      caps[s] = max === null ? HIGHEST_LEVEL : max;
      if (max !== null && start !== null && start > max) f.push(warn(file, one.line, `LEVELS.${s}: START_LEVEL (${start}) is above MAX_LEVEL (${max}), so the game starts it at ${max}`));
    }
  }

  if (!hasErrors(f)) {
    const val = k => mix[k] == null ? DEFAULT_MIX[k] : mix[k];
    const total = MIX_KEYS.reduce((a, k) => a + val(k), 0);
    if (total === 0) f.push(err(file, sm ? sm.line : 0, 'SHOW_MIX: every share is 0, so a show would have no questions'));
    else if (val('science') + val('social_studies') > val('math') + val('words'))
      f.push(warn(file, sm ? sm.line : 0, 'SHOW_MIX: science and social studies outweigh math and words; shows are meant to stay mostly math and words'));
    for (const s of names) {
      if (!on[s]) continue;
      if (on[s].size === 0) { f.push(warn(file, 0, `ENABLED_UNITS.${s}: every unit is off, so ${s} is hidden (lab or library and shows)`)); continue; }
      const cap = caps[s] == null ? HIGHEST_LEVEL : caps[s];
      for (const u of on[s]) for (let L = LOWEST_LEVEL; L <= cap; L++)
        if (!subjects[s].get(u).levels.has(L)) f.push(warn(file, 0, `${s} unit ${u} has no items at level ${L}; add some, or a player at that level sees only the other units`));
    }
  }
  return { findings: f };
}
export const DEFAULT_MIX = { math: 45, words: 35, science: 10, social_studies: 10 };

/* ---------------- all three files ---------------- */

/* paths: { science, social_studies, config }; returns { findings, notes, counts } */
export function checkAllSubjects(paths, log = () => {}) {
  const findings = [], notes = [], units = {}, allIds = [];
  for (const spec of SUBJECTS) {
    const path = paths[spec.subject];
    log(`checking ${path}`);
    if (!existsSync(path)) { findings.push(err(spec.file, 0, `there is no file at ${path}`)); units[spec.subject] = null; continue; }
    const r = checkSubjectFile(readFileSync(path, 'utf8'), spec);
    findings.push(...r.findings);
    units[spec.subject] = r.units;
    allIds.push(...r.ids);
    if (r.refused) notes.push(`until ${spec.file} is fixed, the game leaves ${spec.subject.replace('_', ' ')} out.`);
  }
  const seen = new Map();
  for (const x of allIds) {
    if (seen.has(x.id)) { const first = seen.get(x.id); findings.push(err(x.file, x.line, `item ${x.id}: this id is already used (${first.file}, line ${first.line}); every item needs its own id`)); }
    else seen.set(x.id, x);
  }
  log(`checking ${paths.config}`);
  if (!existsSync(paths.config)) findings.push(err('subjects_config.json', 0, `there is no file at ${paths.config}`));
  else {
    const r = checkSubjectsConfig(readFileSync(paths.config, 'utf8'), units);
    findings.push(...r.findings);
    if (hasErrors(r.findings)) notes.push('until subjects_config.json is fixed, the game uses its built-in subject settings (all units on, the default mix).');
  }
  return { findings, notes };
}

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..');
export function subjectPath(name) {
  const deployed = join(repo, 'world', 'StreamingAssets', name);
  return existsSync(deployed) ? deployed : join(repo, 'world_tour_unity', 'Assets', 'StreamingAssets', name);
}

function parity(dir, write) {
  const out = {};
  for (const name of readdirSync(dir).filter(n => /^subj_.*\.json$/.test(n)).sort()) {
    const spec = /social/.test(name) ? SUBJECTS[1] : SUBJECTS[0];
    out[name] = skippedItems(readFileSync(join(dir, name), 'utf8'), spec);
  }
  const json = JSON.stringify({ note: 'written by Tools/validate_subjects.mjs --parity-subjects; the C# loader must skip the same items', samples: out }, null, 1) + String.fromCharCode(10);
  const file = join(dir, 'subjects_expected.json');
  if (write) { writeFileSync(file, json); console.log(`wrote ${file}`); return 0; }
  const same = existsSync(file) && readFileSync(file, 'utf8').split(String.fromCharCode(13)).join('') === json;
  console.log(same ? 'subjects parity file is up to date' : 'subjects parity file is out of date: run --parity-subjects ' + dir);
  return same ? 0 : 1;
}

function main(argv) {
  const pi = argv.findIndex(a => a === '--parity-subjects' || a === '--parity-subjects-check');
  if (pi >= 0) return parity(resolve(argv[pi + 1]), argv[pi] === '--parity-subjects');
  const paths = { science: subjectPath('science.json'), social_studies: subjectPath('social_studies.json'), config: subjectPath('subjects_config.json') };
  const order = ['science', 'social_studies', 'config'];
  argv.filter(a => !a.startsWith('--')).forEach((a, i) => {
    const base = a.split(/[\\/]/).pop();
    const key = base === 'science.json' ? 'science' : base === 'social_studies.json' ? 'social_studies' : base === 'subjects_config.json' ? 'config' : order[i];
    if (key) paths[key] = resolve(a);
  });
  const { findings, notes } = checkAllSubjects(paths, console.log);
  const errors = findings.filter(x => x.severity === 'E'), warnings = findings.filter(x => x.severity === 'W');
  if (!findings.length) { console.log('ok'); return 0; }
  let n = 0;
  if (errors.length) {
    console.log(`\n${errors.length} problem${errors.length > 1 ? 's' : ''} to fix:`);
    for (const x of errors) console.log(`${++n}. ${show(x)}`);
    for (const note of notes) console.log(note);
  }
  if (warnings.length) {
    console.log(`\n${warnings.length} thing${warnings.length > 1 ? 's' : ''} to look at (the game still loads):`);
    for (const x of warnings) console.log(`${++n}. ${show(x)}`);
  }
  if (!errors.length) console.log('\nok to load');
  return errors.length ? 1 : 0;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) process.exitCode = main(process.argv.slice(2));
