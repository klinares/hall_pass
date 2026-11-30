# writing.json: the songwriter's notebook prompts

The writing tasks live in `world/StreamingAssets/writing.json`. The game reads the file when the notebook opens, so a change needs no rebuild: reload the page. Then run `node world_tour_unity/Tools/validate_data.mjs` (it checks writing.json after the other files; `validate_writing.mjs` checks only this one) and push only when it says ok.

Writing is not graded by the game. She plans, writes, ticks her own self-check and finishes; a parent reads the piece in the notebook or on the printed page.

## The file

```
{
  "prompts": [ { ... }, { ... } ]
}
```

## Prompt fields

- `id`: `wr.<kind>.001`, numbered in order inside each kind. Never reuse or renumber an id (her saved pieces and the "paid today" record remember prompts by id); a new prompt takes the next free number.
- `kind`: `opinion` (a claim, two reasons, a conclusion), `informative` (explain something from a science or social studies unit), `narrative` (a tour diary, or a scene with a beginning, middle and end) or `short` (a postcard from a venue, a song verse, a fan letter reply).
- `title`: what the prompt list and her notebook page show, 40 characters at most.
- `prompt`: the task she reads. Aim for 40 words or fewer (240 characters at most).
- `target`: `{ "size": "short", "min": 40, "max": 60 }`. A `short` piece sits inside 40 to 60 words, a `verse` (a song verse, four to six lines) inside 20 to 40, a `long` one inside 120 to 200; `min` must be below `max`. Reaching `min` counts as reaching the target and is what earns coins. `max` is a guide, never a wall: she can keep typing past it, the counter just says "great, that is plenty!", and nothing she types is ever cut. A `short` kind has a short or verse target; only a `short` kind can have a verse target.
- `plan`: exactly three guiding questions for the planning step (100 characters each, ending with `?`). Her notes beside them are optional.
- `check`: four or five self-check items (70 characters each, no two the same). Draw them from: capital letters and end marks, a clear main idea (or claim), reasons or details, linking words, reread it aloud.
- `unit` (informative only, and required there): the unit it explains, like `science:ecosystems` or `social_studies:constitution`. The unit must exist in science.json or social_studies.json (the validator warns otherwise). Keep the facts to ones a grade 5 textbook states.

## Coins and length

Coins are fixed in the game, not in this file: 10 for a short piece or a verse, 25 for a long one, paid when she finishes with at least `min` words and every self-check box ticked. Each prompt pays once per day (a second piece on the same prompt that day pays nothing), and a piece that repeats something she already wrote, or repeats itself to fill space, pays nothing.

Her writing is never lost (phase 11D): everything in her box is saved, however far past the prompt's max she writes. One piece can hold 10,000 characters (about 1,700 words; it was 2,400 in 11C). From 9,000 the notebook warns her ("almost at the page limit: N characters left."); at 10,000 the box takes no more characters and says "this page is full. finish it and start a new page." The whole notebook may take 400,000 characters of the save (three copies of the save stay well under the browser's 5 MB), with the "almost full" warning at 90 percent of the room new pages can use. A save from 11C loads exactly as it was.

## Writing rules

- Grade 5 reading level, American spelling. Sentence case (unlike the rest of the game's lowercase style): every title, prompt, planning question and self-check item starts with a capital letter, and proper nouns keep theirs (Bellatrix, Earth, the Constitution, the United States, the Louisiana Purchase). The notebook shows them exactly as written; only its own buttons and labels stay lowercase.
- No real artists, brands or known characters. Bellatrix is her dog (her name was Riff until phase 12; never write that name now); the eight tour stops and the neighborhood park are fine to name.

## Adding a prompt

1. Copy a prompt of the same kind and give it the next free id in that kind.
2. Write the title, prompt, target, three plan questions and the self-check list (and the unit for an informative prompt).
3. Put a comma between prompts, none after the last. Use double quotes; write `\"` for a quote inside text.
4. Run `node world_tour_unity/Tools/validate_data.mjs` until it says ok.

## Spell check in the writing box (phase 11D)

The notebook's writing box is drawn inside the game, where the browser cannot see the text, so it has no spell check. With `"WRITING_HTML_BOX": true` in `world/StreamingAssets/subjects_config.json` the game lays the browser's own text box (a `<textarea spellcheck="true" lang="en-US">`, Plugins/WebGL/writingbox.jslib) over its box while she writes, and the browser underlines misspellings and offers its fixes from its own dictionary (no network). The game still keeps her text, counts the words, autosaves every 3 seconds and checks the caps exactly as before. While that box has focus the game takes no keys (the walking keys never move her); Tab and Shift+Tab move between the notebook's buttons as before, and focus goes back to the game when she leaves the writing view or closes the notebook. `false` (the default) keeps the game's own box. Flip it and reload the page; no rebuild is needed. For tests, `?wt_test&wt_htmlbox=1` (or `=0`) overrides the file.

## How the game uses a bad prompt

The validator refuses a file with any error, so fix it before pushing. The game is gentler: a prompt with an error is left out (the others are offered), and a file whose top is broken offers no prompts (her notebook pages still open). The C# loader (Assets/Core/Writing/WritingFile.cs) and this validator leave out the same prompts: `node world_tour_unity/Tools/validate_writing.mjs --parity-writing world_tour_unity/Assets/Tests/EditMode/WritingSamples` rewrites the expected list for the samples `wr_*.json` there (`--parity-writing-check` only compares), and the edit-mode test WritingParityTests checks it.
