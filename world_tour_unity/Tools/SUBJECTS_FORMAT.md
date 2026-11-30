# science.json, social_studies.json and subjects_config.json

The science and social studies questions live in `world/StreamingAssets/science.json` and `world/StreamingAssets/social_studies.json`. Which units play, and how much of a venue show they take, is set in `world/StreamingAssets/subjects_config.json`. The game reads all three when it starts, so a change needs no rebuild: reload the page. Then run `node world_tour_unity/Tools/validate_data.mjs` (it checks these files after weeks.json and math_config.json; `validate_subjects.mjs` checks only these three) and push only when it says ok.

## The subject files

```
{
  "subject": "science",
  "units": [ { "id": "matter", "name": "matter and how it changes" }, ... ],
  "items": [ { ... }, { ... } ]
}
```

- `subject`: `science` in science.json, `social_studies` in social_studies.json.
- `units`: one `{ }` per unit. `id` is lowercase letters and `_` (it is used in item ids and in the config); `name` is what the game shows.
- `items`: the questions, in any order.

Units now: science `matter`, `ecosystems`, `earth_systems`, `space`, `gravity` (NGSS grade 5); social studies `constitution` (1787 to 1800), `growing_nation` (1800 to 1865), `geography`, `economics`.

## Item fields

Every item has these:

- `id`: `sci.<unit>.001` in science, `ss.<unit>.001` in social studies, numbered in order. Never reuse or renumber an id (saves may remember which items she has seen); a new item takes the next free number.
- `unit`: one of the file's unit ids.
- `level`: 0 to 3, like math. 0 is a warm-up, 3 is the hardest.
- `kind`: `choice`, `order`, `match`, `true_false_reason` or `fill_in` (below).
- `prompt`: the question. Aim for 25 words or fewer (170 characters at most). Only a `fill_in` prompt has a `___` blank.
- `answer`: its shape depends on the kind.
- `hints`: exactly two hint steps, the gentler one first. Hints help but never give the answer away.
- `explanation`: one sentence shown after she answers, right or wrong.
- `source_note`: where the fact comes from: the NGSS code (like `5-PS1-2`) or the social studies topic (like `a new and growing nation, 1800-1865: Louisiana Purchase`).

### The kinds

| kind | `answer` | also needs |
| --- | --- | --- |
| `choice` | the right choice, as text | `wrong`: exactly 3 `{ "text": ..., "why": ... }` |
| `true_false_reason` | `{ "value": true or false, "reason": "the right reason" }` | `wrong`: exactly 3 wrong reasons, each with a `why` |
| `order` | a list of 3 to 6 steps, in the right order (the game shuffles them) | `mistake`: one line on the usual mistake |
| `match` | a list of 3 to 5 `{ "left": ..., "right": ... }` pairs (the game shuffles the right side) | `mistake`: one line on the usual mistake |
| `fill_in` | a list of accepted answers, all lowercase, with common misspellings | nothing more (`mistake` is allowed) |

- `why` is the one line she sees when she picks that wrong choice ("why that is not it").
- For `true_false_reason`, she picks true or false, then a reason from four (the right reason and the three wrong ones). The wrong reasons may argue either way; she scores only with the right value and the right reason.
- A wrong choice must be clearly wrong once you know the fact: never two answers you could defend. In a `match`, every left and every right is different.
- `fill_in`: typed answers are lowercased, and spaces, hyphens and a final period are taken out before matching (so "twenty four" matches "twenty-four"); list each answer once, in lowercase, and add the misspellings a fifth grader is likely to make.

### Lengths (so the docked panel never scrolls)

Prompt 170 characters, choice texts, order steps and match sides 70, `why`, hints, `mistake` and the true-or-false reason 120, explanation 180, accepted answers 40. The validator refuses anything longer.

## Writing rules

- Every fact is one a grade 5 textbook would state. No trick questions. No dates or names you are not sure of.
- Hard history (slavery, the removal of Native nations) is stated plainly and respectfully, never as a joke and never as a reward.
- Grade 5 reading level, American spelling. Lowercase UI style: sentences start lowercase, but proper nouns keep their capitals (Earth, Congress, the Constitution, Maryland).

## Adding an item

1. Pick the unit and the level, and copy an item of the same kind from that unit.
2. Give it the next free id in that unit (look at the last one, add 1).
3. Write the prompt, answer, the wrong choices or the mistake, two hints, the explanation and the source note.
4. Put a comma between items, none after the last. Use double quotes; write `\"` for a quote inside text.
5. Run `node world_tour_unity/Tools/validate_data.mjs` until it says ok.

## subjects_config.json

```
{
  "ENABLED_UNITS": {
    "science": { "matter": true, "ecosystems": true, "earth_systems": true, "space": true, "gravity": true },
    "social_studies": { "constitution": true, "growing_nation": true, "geography": true, "economics": true }
  },
  "SHOW_MIX": { "math": 45, "words": 35, "science": 10, "social_studies": 10 },
  "LEVEL_UP_AFTER": 4,
  "LEVEL_DOWN_AFTER": 2,
  "LEVELS": {
    "science": { "MAX_LEVEL": 3, "START_LEVEL": 0 },
    "social_studies": { "MAX_LEVEL": 3, "START_LEVEL": 0 }
  },
  "WRITING_HTML_BOX": true
}
```

- `ENABLED_UNITS.<subject>.<unit>`: `true` plays the unit, `false` hides it everywhere (the science lab, the library and venue shows). A unit left out is on. A name that is not a unit in that subject's file is an error. When every unit of a subject is off, that subject is hidden (the validator warns).
- `SHOW_MIX`: how a venue show shares its questions, as weights from 0 to 100 (they need not add up to 100; each share is its weight divided by the total). The default keeps shows mostly math and words: 45 math, 35 words, 10 science, 10 social studies. 0 leaves a subject out of shows (the lab and library still play it). All four at 0 is an error; science plus social studies above math plus words is a warning. A key left out uses the default above.
- `LEVEL_UP_AFTER` (1 to 20, default 4): right answers in a row to go up a level in that subject. `LEVEL_DOWN_AFTER` (1 to 20, default 2): misses in a row to go down.
- `LEVELS.<subject>.MAX_LEVEL` and `START_LEVEL`: 0 to 3, as in math_config.json. A start above the cap is played at the cap (warning). The validator also warns when a unit that is on has no items at some level up to the cap.
- `WRITING_HTML_BOX` (`true` or `false`, default `false`; phase 11D): the songwriter's notebook writes in the browser's own text box laid over the game, so the browser's spell check underlines misspellings and offers its fixes (its local dictionary; nothing goes over the network). `false` keeps the game's own box, which has no spell check. The shipped file has `true` (11D: typing, autosave, focus back to the game, the walking keys, paste, the on-screen keyboard and resizing all passed in Chrome and Firefox); set it to `false` if the browser's box ever misbehaves. Either way her text, the word count, the autosave and the caps work the same, and the switch can be flipped at any time (reload the page). It lives in this file because it is the one settings file the game already reads; see `Tools/WRITING_FORMAT.md`.
- Every key is optional. If the file has an error, the game uses these defaults (all units on, the mix above, the game's own writing box).

## How the game uses a bad item

The validator refuses a file with any error, so fix it before pushing. The game itself is gentler: an item with an error is skipped (the others play), a file whose top is broken (it can't be read, or `subject`, `units` or `items` is wrong) leaves that subject out (the lab or the library then says it is closed today), and a broken subjects_config.json plays the defaults. The C# loader and this validator skip the same items: `node world_tour_unity/Tools/validate_subjects.mjs --parity-subjects world_tour_unity/Assets/Tests/EditMode/SubjectSamples` rewrites the expected list for the samples `subj_*.json` there (`--parity-subjects-check` only compares), and the edit-mode test SubjectParityTests checks it.
