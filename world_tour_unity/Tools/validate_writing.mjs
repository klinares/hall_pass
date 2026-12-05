/* Checks writing.json (phase 11C, the songwriter's notebook prompts), so a prompt typed by hand can be checked before pushing.
   validate_data.mjs runs these checks too, after the other data files.

   node world_tour_unity/Tools/validate_writing.mjs [writing.json]

   With no path it checks world/StreamingAssets/writing.json (or the project copy in world_tour_unity/Assets/StreamingAssets/ when it
   isn't deployed yet). Prints "ok", or a numbered list. Errors exit 1; warnings alone exit 0. The fields are in WRITING_FORMAT.md.

   The game (Assets/Core/Writing/WritingFile.cs) is kinder than this tool: a prompt with an error is skipped and the others are offered;
   a broken top level leaves the prompt list empty (her notebook pages still open). The C# loader skips exactly the prompts these rules
   flag: `--parity-writing <dir>` rewrites <dir>/writing_expected.json for the samples wr_*.json there (`--parity-writing-check` only
   compares), and the edit-mode test WritingParityTests checks it. */
import { readFileSync, existsSync, readdirSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join, resolve } from 'node:path';
import { err, warn, get, blank, describe, unknown, expect, isWhole, hasErrors, asciiLower, parseOrReport, show } from './validate_data.mjs';

export const KINDS = ['opinion', 'informative', 'narrative', 'short'];
/* a song verse is shorter than the other short pieces (advisor 2026-11-29: four to six lines, 20 to 40 words) */
export const SIZES = { short: { min: 40, max: 60 }, long: { min: 120, max: 200 }, verse: { min: 20, max: 40 } };
const PROMPT_FIELDS = ['id', 'kind', 'title', 'prompt', 'target', 'plan', 'check', 'unit', 'season'];
const TARGET_FIELDS = ['size', 'min', 'max'];
const SUBJECT_UNITS = ['science', 'social_studies'];
/* lengths the notebook screen shows without scrolling (characters), and the reading-level word guide */
export const LIMITS = { title: 40, prompt: 240, promptWords: 40, plan: 100, check: 70 };
export const PLAN_COUNT = 3, CHECK_MIN = 4, CHECK_MAX = 5, MIN_PROMPTS = 30;
const ID = /^wr\.([a-z]+)\.([0-9]{3})$/;
const UNIT = /^([a-z_]+):([a-z][a-z_]*)$/;
const BRITISH = ['colour', 'favour', 'neighbour', 'centre', 'metre', 'litre', 'theatre', 'behaviour', 'labour', 'honour', 'organise', 'realise', 'recognise', 'travelled', 'grey', 'defence', 'programme', 'cosy'];

const words = s => s.split(/\s+/).filter(w => w.length > 0).length;

function line(f, file, at, what, v, max) {
  if (v.kind !== 'string') { f.push(err(file, v.line, `${at}: ${what} should be text in double quotes, but it is ${describe(v)}`)); return null; }
  if (blank(v.text)) { f.push(err(file, v.line, `${at}: ${what} is empty`)); return null; }
  if (v.text.length > max) f.push(err(file, v.line, `${at}: ${what} is ${v.text.length} characters long; keep it to ${max} so it fits the notebook`));
  if (v.text !== v.text.trim()) f.push(warn(file, v.line, `${at}: ${what} starts or ends with a space`));
  if (/\s{2,}/.test(v.text)) f.push(warn(file, v.line, `${at}: ${what} has two spaces in a row`));
  const lw = asciiLower(v.text);
  for (const b of BRITISH) if (new RegExp(`\\b${b}`).test(lw)) f.push(warn(file, v.line, `${at}: ${what} uses "${b}"; use American spelling`));
  return v.text;
}

function field(f, file, at, key, node, max) {
  const v = get(node, key);
  if (!v) { f.push(err(file, node.line, `${at}: "${key}" is missing`)); return null; }
  return line(f, file, at, `"${key}"`, v, max);
}

/* units: { science: Set, social_studies: Set } from the subject files, or null to skip the cross-file check */
export function checkWritingFile(text, units = null, file = 'writing.json') {
  const f = [];
  const out = { findings: f, refused: true, skippedIds: [], count: 0, kept: 0 };
  const root = parseOrReport(text, file, f);
  if (!root) return out;
  if (root.kind !== 'object') { f.push(err(file, root.line, 'the file should be a { } block holding "prompts"')); return out; }
  unknown(f, file, root, 'the top level', ['prompts']);
  const pl = get(root, 'prompts');
  if (!pl) { f.push(err(file, root.line, 'the top level: "prompts" is missing')); return out; }
  if (!expect(f, file, 'the top level', 'prompts', pl, 'array')) return out;
  if (pl.items.length === 0) { f.push(err(file, pl.line, 'the top level: there are no prompts')); return out; }
  if (hasErrors(f)) return out;
  out.refused = false;
  const seen = new Map(), kinds = new Set();
  pl.items.forEach((p, i) => {
    const before = f.filter(x => x.severity === 'E').length;
    const id = checkPrompt(f, file, p, i, units, seen, kinds);
    if (f.filter(x => x.severity === 'E').length > before) out.skippedIds.push(id || `#${i + 1}`);
    else out.kept++;
  });
  out.count = pl.items.length;
  if (out.kept < MIN_PROMPTS) f.push(warn(file, pl.line, `there are ${out.kept} good prompts; the notebook should offer at least ${MIN_PROMPTS}`));
  for (const k of KINDS) if (!kinds.has(k)) f.push(warn(file, pl.line, `there is no ${k} prompt`));
  return out;
}

function checkPrompt(f, file, p, i, units, seen, kinds) {
  let at = `prompt #${i + 1}`;
  if (p.kind !== 'object') { f.push(err(file, p.line, `${at} should be a { } block, but it is ${describe(p)}`)); return null; }
  const idV = get(p, 'id');
  let id = null;
  if (idV && idV.kind === 'string' && !blank(idV.text)) { id = idV.text; at = `prompt ${id}`; }
  unknown(f, file, p, at, PROMPT_FIELDS);
  const kind = field(f, file, at, 'kind', p, 20);
  if (kind !== null && !KINDS.includes(kind)) f.push(err(file, get(p, 'kind').line, `${at}: "kind" should be one of ${KINDS.join(', ')}, but it is "${kind}"`));
  if (!idV) f.push(err(file, p.line, `${at}: "id" is missing`));
  else if (id === null) line(f, file, at, '"id"', idV, 30);
  else {
    const m = ID.exec(id);
    const seasonV = get(p, 'season');
    if (seasonV && !(seasonV.kind === 'string' && seasonV.text === 'christmas')) f.push(err(file, seasonV.line, `${at}: "season" should be "christmas"`));
    if (!m) f.push(err(file, idV.line, `${at}: the id should look like wr.opinion.001 (wr, the kind, three digits)`));
    else if (seasonV) { if (m[1] !== 'xmas') f.push(err(file, idV.line, `${at}: a seasonal prompt is numbered wr.xmas.001`)); }
    else if (kind !== null && KINDS.includes(kind) && m[1] !== kind) f.push(err(file, idV.line, `${at}: the id says "${m[1]}" but the kind is "${kind}"`));
    if (seen.has(id)) f.push(err(file, idV.line, `${at}: this id is already used (line ${seen.get(id)}); every prompt needs its own id`));
    else seen.set(id, idV.line);
  }
  field(f, file, at, 'title', p, LIMITS.title);
  const prompt = field(f, file, at, 'prompt', p, LIMITS.prompt);
  if (prompt !== null && words(prompt) > LIMITS.promptWords) f.push(warn(file, get(p, 'prompt').line, `${at}: the prompt has ${words(prompt)} words; aim for ${LIMITS.promptWords} or fewer`));

  const t = get(p, 'target');
  let size = null;
  if (!t) f.push(err(file, p.line, `${at}: "target" is missing`));
  else if (expect(f, file, at, 'target', t, 'object')) {
    unknown(f, file, t, `${at} target`, TARGET_FIELDS);
    size = field(f, file, `${at} target`, 'size', t, 10);
    if (size !== null && !SIZES[size]) { f.push(err(file, get(t, 'size').line, `${at} target: "size" should be short, verse or long, but it is "${size}"`)); size = null; }
    const nums = {};
    for (const k of ['min', 'max']) {
      const v = get(t, k);
      if (!v) { f.push(err(file, t.line, `${at} target: "${k}" is missing`)); continue; }
      if (!isWhole(v) || v.text.length > 6) { f.push(err(file, v.line, `${at} target: "${k}" should be a whole number of words, but it is ${describe(v)}`)); continue; }
      nums[k] = Number(v.text);
    }
    if (size !== null && nums.min !== undefined && nums.max !== undefined) {
      const band = SIZES[size];
      if (nums.min < band.min || nums.max > band.max || nums.min >= nums.max)
        f.push(err(file, t.line, `${at} target: a ${size} piece is ${band.min} to ${band.max} words; min and max must sit inside that, with min below max (it is ${nums.min} to ${nums.max})`));
    }
  }
  if (kind === 'short' && size === 'long') f.push(err(file, t.line, `${at}: a short prompt (postcard, verse, fan reply) needs a short or verse target`));
  if (kind !== null && kind !== 'short' && size === 'verse') f.push(err(file, t.line, `${at}: only a short prompt (a song verse) can have a verse target`));

  const plan = get(p, 'plan');
  if (!plan) f.push(err(file, p.line, `${at}: "plan" is missing`));
  else if (expect(f, file, at, 'plan', plan, 'array')) {
    if (plan.items.length !== PLAN_COUNT) f.push(err(file, plan.line, `${at}: "plan" needs exactly ${PLAN_COUNT} guiding questions (it has ${plan.items.length})`));
    plan.items.forEach((q, n) => {
      const s = line(f, file, at, `plan question ${n + 1}`, q, LIMITS.plan);
      if (s !== null && !s.trim().endsWith('?')) f.push(warn(file, q.line, `${at}: plan question ${n + 1} should end with a question mark`));
    });
  }
  const check = get(p, 'check');
  if (!check) f.push(err(file, p.line, `${at}: "check" is missing`));
  else if (expect(f, file, at, 'check', check, 'array')) {
    if (check.items.length < CHECK_MIN || check.items.length > CHECK_MAX) f.push(err(file, check.line, `${at}: "check" needs ${CHECK_MIN} or ${CHECK_MAX} self-check items (it has ${check.items.length})`));
    const got = new Set();
    check.items.forEach((c, n) => {
      const s = line(f, file, at, `self-check item ${n + 1}`, c, LIMITS.check);
      if (s === null) return;
      if (got.has(asciiLower(s))) f.push(err(file, c.line, `${at}: self-check item ${n + 1} is the same as an earlier one`));
      got.add(asciiLower(s));
    });
  }
  const unit = get(p, 'unit');
  if (unit) {
    const s = line(f, file, at, '"unit"', unit, 60);
    if (s !== null) {
      const m = UNIT.exec(s);
      if (!m || !SUBJECT_UNITS.includes(m[1])) f.push(err(file, unit.line, `${at}: "unit" should look like science:matter or social_studies:economics`));
      else if (units && units[m[1]] && !units[m[1]].has(m[2])) f.push(warn(file, unit.line, `${at}: there is no unit "${m[2]}" in ${m[1]}.json`));
    }
  } else if (kind === 'informative') f.push(err(file, p.line, `${at}: an informative prompt needs a "unit" (the science or social studies unit it explains)`));
  if (kind !== null && KINDS.includes(kind)) kinds.add(kind);
  return id;
}

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, '..', '..');
export function writingPath(name = 'writing.json') {
  const deployed = join(repo, 'world', 'StreamingAssets', name);
  return existsSync(deployed) ? deployed : join(repo, 'world_tour_unity', 'Assets', 'StreamingAssets', name);
}

/* the unit ids of science.json and social_studies.json beside the writing file (null when they can't be read) */
export function subjectUnits(dir) {
  const out = {};
  for (const s of SUBJECT_UNITS) {
    try {
      const j = JSON.parse(readFileSync(join(dir, `${s}.json`), 'utf8'));
      out[s] = new Set((j.units || []).map(u => u.id));
    } catch { return null; }
  }
  return out;
}

/* validate_data.mjs calls this with the path to check */
export function checkWriting(path, log = () => {}) {
  log(`checking ${path}`);
  if (!existsSync(path)) return { findings: [err('writing.json', 0, `there is no file at ${path}`)], notes: [] };
  const r = checkWritingFile(readFileSync(path, 'utf8'), subjectUnits(dirname(path)));
  const notes = [];
  if (r.refused) notes.push('until writing.json is fixed, the notebook offers no prompts (her pages still open).');
  else if (r.skippedIds.length) notes.push(`until these are fixed, the notebook leaves out: ${r.skippedIds.join(', ')}.`);
  return { findings: r.findings, notes };
}

function parity(dir, write) {
  const out = {};
  for (const name of readdirSync(dir).filter(n => /^wr_.*\.json$/.test(n)).sort()) {
    const r = checkWritingFile(readFileSync(join(dir, name), 'utf8'));
    out[name] = { refused: r.refused, skipped: r.skippedIds, kept: r.kept };
  }
  const json = JSON.stringify({ note: 'written by Tools/validate_writing.mjs --parity-writing; the C# loader must skip the same prompts', samples: out }, null, 1) + '\n';
  const file = join(dir, 'writing_expected.json');
  if (write) { writeFileSync(file, json); console.log(`wrote ${file}`); return 0; }
  const same = existsSync(file) && readFileSync(file, 'utf8') === json;
  console.log(same ? 'writing parity file is up to date' : `writing parity file is out of date: run --parity-writing ${dir}`);
  return same ? 0 : 1;
}

function main(argv) {
  const pi = argv.findIndex(a => a === '--parity-writing' || a === '--parity-writing-check');
  if (pi >= 0) return parity(resolve(argv[pi + 1] || join(here, '..', 'Assets', 'Tests', 'EditMode', 'WritingSamples')), argv[pi] === '--parity-writing');
  const arg = argv.find(a => !a.startsWith('--'));
  const r = checkWriting(arg ? resolve(arg) : writingPath(), console.log);
  const errors = r.findings.filter(x => x.severity === 'E'), warnings = r.findings.filter(x => x.severity === 'W');
  if (!r.findings.length) { console.log('ok'); return 0; }
  let n = 0;
  if (errors.length) {
    console.log(`\n${errors.length} problem${errors.length > 1 ? 's' : ''} to fix:`);
    for (const x of errors) console.log(`${++n}. ${show(x)}`);
    for (const note of r.notes) console.log(note);
  }
  if (warnings.length) {
    console.log(`\n${warnings.length} thing${warnings.length > 1 ? 's' : ''} to look at (the game still loads):`);
    for (const x of warnings) console.log(`${++n}. ${show(x)}`);
  }
  if (!errors.length) console.log('\nok to load');
  return errors.length ? 1 : 0;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) process.exitCode = main(process.argv.slice(2));
