# Authoring guide

Subjects can include basic, reversible and cloze flashcards, or use a flashcard-only profile. See [flashcard authoring and exports](flashcards.md) and the [complete sample](examples/flashcards-sample.json). Content Studio provides structured editing and previews through the same compiler.

Every content release must follow the [accessible content and authoring design](accessibility/content-and-authoring.md). Current text packs need manual accessibility review; the richer media/schema checks described there are planned additions, not fields accepted by today's compiler.

## Build a pack

For an exam-prep bank, the quickest route is the compact [exam/1 format](#compact-exam-format-exam1): copy [`docs/examples/exam-sample.json`](examples/exam-sample.json), or generate a 100–150-question bank with the [exam question generator prompt](prompts/exam-question-generator.md). For courses with lessons, or full control over every field, start with a copy of the complete starter:

~~~sh
dotnet run --project tools/cli -- init packs/my-subject.json
dotnet run --project tools/cli -- check packs/my-subject.json
~~~

Use lowercase IDs with letters, numbers, dots, underscores or hyphens. IDs are stable API and analytics identifiers. Increase the semantic version whenever published content changes. The major version may be at most 10,000 above the live release (or above 0 for a new pack), so there is always room for the next one; year-based versions such as `2026.12.27` fit.

Every objective needs at least one lesson and one question. Every lesson and question must link to existing objectives. Every question needs an explanation and a familyId. Use the same family ID for genuinely equivalent variants; use a new family for a new competency or prompt pattern.

A pack declares an optional `goal`: `readiness` (the default, for exam preparation), `mastery` (every objective proficient) or `completion` (every lesson read). `readiness` may be omitted for non-exam packs. `readiness.shortAttempts` accepts 0–20: 0 switches the short route off, so only full mocks count, and the pack then needs at least one full blueprint. The optional `mastery` object tunes the mastery rule: `window` (default 5), `minimumEvidence` (default 3), `proficientPercent` (default 80) and `reviewAfterDays` (default 60), with 1 ≤ minimumEvidence ≤ window ≤ 20, proficientPercent 50–100 and reviewAfterDays 1–365. A mastery goal requires at least `minimumEvidence` question families per objective, and the compiler rejects packs that cannot reach it.

Keep lesson IDs stable. Learner progress is keyed by lesson ID, and changing a lesson's content flags it as updated for learners who completed it.

### Lesson blocks

A lesson is a list of blocks. Each block has a `kind`, `text` and an optional `title`, which is shown as a heading.

| Kind | Use | Rendering |
| --- | --- | --- |
| `text` | Explanations | A paragraph; line breaks in `text` are kept |
| `callout` | Warnings, traps, key rules | A highlighted paragraph |
| `example` | Worked examples, exercises, solutions | A highlighted paragraph |
| `code` | Code, pseudocode, anything that needs fixed-width alignment | Preformatted text |
| `table` | Tabular content, such as decision tables and comparisons | An HTML table |
| `question` | A question to answer while reading | The question, checked by the server |
| `recall` | A flashcard to remember | The card, on the learner's review schedule |

A `table` block adds `rows`, an array of rows of plain-text cells. The first row is the header and its cells must not be blank; body cells may be empty. Use 1–40 body rows and 2–12 columns, with the same number of cells in every row and at most 500 characters per cell. The first cell of each body row is rendered as that row's header, so put the row label there. `text` is optional for tables and is shown as a note under the table. `rows` is not allowed on other kinds. Do not lay tables out with spaces in a `text` or `example` block: the lesson font is proportional, so the columns will not line up.

```json
{ "kind": "table", "title": "Free delivery", "text": "X means the action occurs.",
  "rows": [["Condition or action", "R1", "R2"], ["Member?", "T", "F"], ["Free delivery", "X", ""]] }
```

#### Questions and cards inside lessons

```json
{ "kind": "question", "title": "Try it", "text": "", "questionId": "pick-the-pair" },
{ "kind": "recall", "title": "Remember it", "text": "", "cardId": "testing/two-cases/forward" }
```

A block holds only an ID. Lessons are public, so an answer key never belongs in one. `text` is optional. A `cardId` is `deck/note/forward`, or the ID that the learner preview shows for a reversed or cloze card. A lesson has at most 20 questions and cards, each once.

- Any question kind works except `crossCheck` and case-study questions. The pack needs the `practice` capability.
- A question used in a lesson never appears in a composed session or a fixed paper, and cannot share its `familyId` with a question that does. Reading a lesson therefore never uses up fresh exam questions. Practice focused on an objective or on mistakes may bring it back.
- See [`packs/activity-sampler.json`](../packs/activity-sampler.json) for a complete pack.

#### Step-by-step blocks

These blocks join an explanation to the exact line, message or sentence that it explains. They work in every course. Courses with `"lessons": "steps"` in their [design](#designs) use the same look for the whole lesson.

| Kind | Contents | Use |
| --- | --- | --- |
| `key` | `title` (a short label, at most 60 characters) and `text` (at most 240) | The one sentence to remember in a section |
| `walk` | `walk` | A program explained line by line, in up to six cases |
| `flow` | `flow` | Who sends what to whom, message by message |
| `beside` | `beside` | Text beside one long program |
| `stages` | `rows`: a header row and 2–5 rows of name, text and an optional note | The stages something passes through |
| `timeline` | `timeline` | One run as bars in time, with questions to ask of it |
| `levels` | `levels` | A setting to switch, and what each level does |

```json
{ "kind": "walk", "title": "Pay every refund once", "text": "", "walk": {
  "code": { "language": "python", "source": "paid = {}\nprint(len(paid))" },
  "parts": ["Start", "Result"], "outputLabel": "Printed",
  "cases": [{ "title": "Nothing paid", "steps": [
    { "line": 1, "part": 0, "title": "Start with an empty list", "text": "Nobody has asked yet." },
    { "line": 2, "part": 1, "title": "Count", "text": "The list is empty.", "output": "0", "questionId": "guess-count" }] }] } }
```

- **Nothing runs.** Work out `values`, `output` and `total` yourself, best by running the program on your own computer. Lines count from 1. `skipped` strikes lines out, and `wrong` marks a total that should not be.
- **A step with a `questionId` asks first.** It must be a `single` question without code that no other block shows. The learner's guess is checked by the server and never counts as evidence. The next step is part of the public lesson, so a guess is a pause to think and not a test.
- **`beside` parts** say how many `lines` they cover, and together they must cover the whole program. `"key": true` marks a part as the sentence to remember.
- **Code blocks** can have a `plain` view, `{ "text": "…", "bars": [{ "title": "Search", "percent": 50 }] }`, for readers who choose to read without code. Everything after a line `# Result` is shown as what the program prints.
- **Lines to put in order:** a `sequence` question with `"order": { "before": "def run():", "mistakes": { "<option ID>": { "title": "…", "text": "…" } } }`. A mistake explains what is missing where that line belongs. The texts leave the server only with a verdict, and the solution only when the order is right.
- **`role`** on a lesson, `lab` or `exercises`, places it after the lessons that teach.

All block content is rendered as text. Blocks cannot contain HTML or Markdown.

## Question contracts

Single questions have one correct option and selectCount 1. Multiple questions have exactly selectCount correct options and at least one distractor. Sequence questions use a complete permutation as grading.correct. Matching questions use slots, a shared options bank and grading.matches; set reuse true when a token may fill multiple slots. Dropdown questions put their option banks on each slot and also use grading.matches.

Numeric, codeOutput and shortAnswer questions take a typed answer instead of a selection. They have no options, slots or matches, selectCount 0 and exact scoring. List 1–20 accepted answers in grading.correct.
- **Numeric:** each key is an invariant-culture number such as `4` or `-2.5`. The optional grading.tolerance sets the allowed absolute difference and defaults to 0.
- **codeOutput:** the question carries `code: { language, source }`. The program is shown as text and never executed. A response matches an accepted output when both are equal after trimming, normalizing line endings and collapsing runs of spaces or tabs.
- **shortAnswer:** a word, term or short phrase, such as a verb form in a language course. A response matches an accepted answer when both are equal after Unicode normalization, ignoring letter case, runs of spaces (including no-break spaces), apostrophe and hyphen style, spaces around apostrophes, the œ and æ ligatures and closing `. ! ? …`. Diacritics count by default; set `grading.ignoreDiacritics` to true to accept "eleve" for "élève", and keep it unset where the accent changes the word (ou/où, a/à). Accepted answers must stay distinct after normalization. List every acceptable variant, such as both agreements when a subject's gender is unknown. Only shortAnswer accepts `ignoreDiacritics`.

- **Code exhibits:** single, multiple, matching and dropdown questions may also carry an optional `code: { language, source }` exhibit (at most 20,000 characters, lowercase language ID). It is shown as text between the prompt and the answer area, and in the results review. Use it when the question is about the code, for example a missing line, a decorator or statements to judge. Sequence, numeric and shortAnswer questions never carry one.

Question kinds are single, multiple, sequence, matching, dropdown, numeric, codeOutput, shortAnswer, [caseLab](#test-case-labs), [writing](#character-writing) and [crossCheck](#cross-checks). The Angular player provides drag/drop plus click or keyboard alternatives for matching and ordering. The server remains authoritative for all contracts.

## Test-case labs

In a `caseLab` question the learner designs test cases for a rule. Each case is an input and the outcome the rule should give. Nothing runs: the author's table says what is right, and each planted fault says which inputs a broken version gets wrong.

```json
"kind": "caseLab", "options": [], "slots": [], "selectCount": 0,
"grading": { "policy": "partial", "correct": [] },
"lab": {
  "inputLabel": "Age", "outcomeLabel": "Expected result", "maxCases": 3,
  "outcomes": ["Accepted", "Refused"],
  "rows": [{ "input": "17", "outcome": "Refused" }, { "input": "18", "outcome": "Accepted" }, { "input": "40", "outcome": "Accepted" }],
  "faults": [{ "id": "off-by-one", "title": "Refuses the lowest allowed age",
    "feedback": "One version treats 18 as too young. Which age would show that?",
    "outcomes": { "18": "Refused" } }]
}
```

- A case catches a fault when its expected outcome is right and the broken version gives another one. A case with a wrong expected outcome counts against the score, so guessing every pair does not work.
- Use 2–60 inputs, 2–10 outcomes, 1–8 faults and `maxCases` up to 12. A fault lists only the inputs it gets wrong. The compiler checks that `maxCases` is enough to catch every fault.
- Before the answer is graded, learners see the inputs, the outcomes and the number of faults. The table, the fault titles and the feedback stay on the server.
- Offer inputs that prove nothing next to the ones that matter. That choice is what the question tests.

## Character writing

In a `writing` question the learner writes one character stroke by stroke. The browser only records the strokes; the server compares their order, direction and position with yours.

```json
"kind": "writing", "options": [], "slots": [], "selectCount": 0,
"grading": { "policy": "partial", "correct": [] },
"writing": { "character": "十", "language": "zh", "reading": "shí", "showCharacter": true,
  "strokes": [[{ "x": 150, "y": 480 }, { "x": 850, "y": 480 }], [{ "x": 500, "y": 130 }, { "x": 500, "y": 880 }]] }
```

- Coordinates run from 0 to 1000, from the top left. Give each stroke's middle line in writing direction, with extra points where it bends. Use at most 40 strokes of 2–200 points.
- A stroke may be off by about an eighth of the square on average. This checks how a character is built, not handwriting. The compiler refuses strokes that are too alike to tell apart.
- `showCharacter` prints the character beside the square for copying. Leave it out when learners should write from memory, and keep the character out of the prompt.
- Draw the strokes yourself, or use data whose licence fits your pack. Have someone who writes the script check their order.

## Networks

A pack can put its objectives on lines. Where two lines share an objective, learners use both skills together; that stop is an interchange. The course page then opens on a map with routes, and every stop has its own page. [`packs/data-engineering.json`](../packs/data-engineering.json) is a complete example; its [subject brief](subjects/data-engineering.md) records the scope and study plan. [`packs/microsoft-foundry.json`](../packs/microsoft-foundry.json) is a second one ([brief](subjects/microsoft-foundry.md)); its design replaces the map with a [block map](#block-maps).

```json
"network": {
  "lines": [
    { "id": "sql", "title": "SQL", "code": "SQ", "summary": "Query and check tables.",
      "objectiveIds": ["filtering", "joins", "safe-load"] },
    { "id": "aws", "title": "AWS", "code": "AWS", "planned": true, "summary": "The same platform on AWS.",
      "objectiveIds": ["ship-a-platform", "s3", "redshift"] }
  ]
}
```

- A line lists its objectives in order. Each one must depend, directly or not, on the one before it. The compiler reports what is missing; it never adds prerequisites.
- A lesson can state `minutes`. Routes add them up and show no time when any stop on the route has none. When every lesson and cross-check has an estimate, the course page also shows the time for the whole course (`StudyTime`): lessons by `role`, cross-checks, and each practice question once. A question of a fixed paper takes the pace of its paper, and the others take the average pace of the blueprints that draw from the bank, or two minutes when there are none. Flashcard reviews are not counted.
- **Planned lines** (`"planned": true`) show what is coming. A stop that only planned lines reach has no lessons or questions, needs a `summary` on its objective, and cannot be a prerequisite of an available stop. It never counts toward the goal, next steps or routes.
- **Optional objectives** (`"optional": true` on the objective, in any pack) are open to everyone and required of nobody. Goals, next steps and routes leave them out. An objective that names one as a prerequisite asks for the prerequisites of the optional one instead, so skipping it never holds anything up. At least one objective must be required. Leave optional objectives out of blueprints, or an exam asks about them.
- To open a planned line, write its lessons and questions, remove `planned`, and publish a new version.
- Adding a network to an existing pack needs a new version, so it restarts release-scoped readiness once. Mastery and lesson progress carry over.

## Cross-checks

`crossCheck` is a question kind for an interchange. The learner chooses one part per skill, runs several situations, and sees a results table with a verdict for each part. Nothing runs: the author writes the outcome of every combination, and the server looks it up.

- Each part names its slot, the objectives it tests, the text before and after the gap, and feedback for every option. `afterByOption` replaces the text after the gap for one option. The result names the line that brings each skill; two parts from the same line are named by their slot text.
- `outcomes` must cover every combination exactly once, with a result (`right`, `wrong` or `crashed`) for every situation. Only the combination that matches the key may be all `right`, and it must be.
- Never publish guessed results. Run the real code for every combination, or work each one out by hand and have it checked.

To print literal double braces in a pack, for example in a code sample, write `\{{ name }}`. Without the backslash they are a template variable.

## Designs

A design is a separate file, `<pack>.design.json`, so a look can change without a new release or any effect on readiness. It has a `revision` that only goes up, by at most 1000 at a time and starting at 1000 or below, so there is always room for the next one. Publishing a different file under the same revision is refused. If an older build finds a stored design it cannot read, that course keeps the site's look and the others are unaffected.

| Field | Values |
| --- | --- |
| `view` | `path`, `network`, `workbook`, `cards`, `tree`, `blocks` |
| `type` | `system`, `serif`, `signage`, `condensed`, `rounded`, `grotesque` (bundled fonts) |
| `corners` | `square`, `soft`, `round` |
| `palette` | `light`, and optionally `dark`: nine six-digit hex colours each, and optionally `deep`, a stronger background for some parts of a block map |
| `cover` | a short `mark` and two palette colour names |
| `lessons` | optional: `steps` shows stops and lessons step by step, with key sentences as bands across the page |
| `map` | optional: size, one drawn path per line, label sides |
| `tree` | for the `tree` and `blocks` views: the outline of the course, see [Topic trees](#topic-trees) |
| `blocks` | for the `blocks` view: the parts of the map, see [Block maps](#block-maps) |

Text pairs need 4.5:1 contrast. Line colours need 4.5:1 against white, because line codes are white text. Designs hold no CSS, fonts, images or links. Every network line, planned ones included, needs a map line that visits its stops in order. Without a `map`, the app draws parallel lines.

A design with an error (`LF120`) never blocks its pack: the course keeps the site's look. `POST /api/authoring/designs/validate` and `learnforge check <pack>.design.json` (next to its pack) explain what is wrong.

### Topic trees

With `"view": "tree"` a course opens on an outline instead of a map. The learner opens a branch, chooses a group, and sees its topics as cards joined by arrows.

```json
"tree": [
  { "title": "Agents", "topics": [
    { "title": "Tools and approval", "objectiveIds": ["function-tools", "mcp-servers"] }
  ] },
  { "title": "Final projects", "objectiveIds": ["ship-the-desk"] }
]
```

- An entry has either `topics` (a branch) or `objectiveIds` (a group of 1–12 cards). A tree is at most four levels deep, and a branch has at most 20 entries.
- Every objective of the pack is in the tree exactly once. If a later release no longer fits, the course falls back to its network until the design is updated.
- The arrows come from the prerequisites. One that another prerequisite already brings is not drawn. Needs in other groups are listed under **Topics you need first** and **Dependent topics**. Put the objectives of a group in learning order, so arrows run from left to right.
- The pack still needs a `network`: its lines decide which topics are planned and carry skills into cross-checks. The learner does not see them, and pages say topic where a network course says stop. Learners who turn pack designs off see the network.

### Block maps

With `"view": "blocks"` a course opens on one map of the whole course: coloured parts with a block for every topic and exam. Each subject also has a page of its own with large cards. The design needs `blocks`, a `tree` with screens, and a pack with a `network`. [`packs/microsoft-foundry.design.json`](../packs/microsoft-foundry.design.json) is a complete example.

```json
"blocks": [
  { "id": "start", "short": "Foundations", "title": "Foundations", "rule": "One after another.",
    "ground": "paper", "inOneRow": 2, "blocks": [
      { "column": 0, "row": 0, "objectiveId": "a-first-call",
        "picture": { "line": "M4 8h40", "accentFill": "M50 8h20v20h-20z" } },
      { "column": 1, "row": 0, "objectiveId": "choose-a-model" },
      { "column": 2, "row": 0, "blueprintId": "build", "title": "Build practice", "after": ["choose-a-model"] }
    ] }
]
```

- A part has a `ground`: `paper`, `surface`, `deep`, `ink` or `primary`. The colours come from the palette. The app works out how a done, next, ready, later or exam block looks on each ground.
- Blocks stand on eight columns. `width` makes one wider; a wide topic is shown as a project. `inOneRow` joins the first blocks of the first row.
- Every objective of the pack is on the map exactly once. Exams are blueprints, and only open as timed exams when the pack's `assessments` capability is on.
- Lines come from the prerequisites and join blocks of the same part. `lines` replaces them for one block. An exam names what is best done first in `after`. Lines and "Best after" are advice: every block opens at any time.
- A `picture` is SVG path data in a box of 96 by 48, as `line`, `fill`, `accentLine` and `accentFill`. Nothing else is accepted.
- A picture stays in its box. Every point counts, also the control points of curves and the parts of an arc between its ends, and may be at most 2 units outside, for the width of a stroke. An arc has radii of at most 96 and turns by at most 360 degrees. Every command needs all its values. The app also cuts off what is drawn outside the box.
- Optional objectives get a dashed outline and the word "optional". A switch above the map hides them, and the count and **Next** leave them out.
- With a `light` palette the course fills the window: a bar in its colours replaces the site's navigation, and its timed mocks have its design as well. See [Appearance](appearance.md#pack-designs).
- Below about 1060 pixels the lines disappear and the blocks stand in fewer columns, in the order of the file. Put them in learning order.

Each way down the tree has exactly one `screen`, on a branch or on a group. It is the page for everything below that entry:

```json
"screen": { "title": "Tools and approval", "summary": "Let the agent act.", "ground": "surface",
  "opening": { "requests": [
    { "title": "Find booking A17", "text": "Reads only.", "tone": "soft" },
    { "title": "Pay back 48 euros", "text": "A person decides first.", "tone": "accent" } ] },
  "cards": [
    { "column": 0, "row": 0, "objectiveId": "function-tools" },
    { "column": 1, "row": 0, "width": 2, "crossCheckId": "ask-before-acting", "title": "Pay each refund once" } ] }
```

- Cards stand on four columns. A card names an objective, a cross-check (by its objective) or a blueprint. Every objective below the entry needs a card. `title` and `summary` replace the pack's words, and `code` shows a few lines of code instead of the picture.
- `joined` joins the cards of a row. `code` on the screen sets its title in a typewriter face.
- `opening` is optional and is one of eight pictures: `answer`, `requests`, `source`, `comparison`, `curves`, `terminal`, `form` or `network`. The app draws it and the design gives only the words, so do not put an answer to a question of the course there.

## Templates

The optional top-level templates object holds JSON fragments. A question or block can contain a $use property and values. A whole-string placeholder such as {{prompt}} inserts a typed value; text containing a placeholder replaces it as a string. Keep values small and explicit. Recursive references, large expansions, unknown placeholders and unknown properties fail validation.

## Exams

A blueprint names its count, duration, short/full size, objective IDs and requiredKinds. The optional `objectiveWeights` object gives each blueprint objective a positive weight (at most 1000), for example an exam's published domain percentages. Each objective then receives its largest-remainder share of the count, within one question either way and never fewer than one. A question counts toward its first objective that the blueprint includes. The compiler composes every blueprint during validation. Start with enough independent families that repeat avoidance does not exhaust the bank. A scenario is selected as an atomic group, so all its questions must fit the blueprint objective filter.

Set lockSections true when mock learners must finish one scenario before moving forward. The UI asks for confirmation and the API enforces the lock. Learning mode remains navigable and gives immediate feedback.

For a fixed paper, set optional `questionIds` to an ordered list containing exactly `count` distinct question IDs. The compiler checks references, unique families, objective coverage, required formats and complete scenario groups. The composer keeps this selection even when its families have been seen; answer options still shuffle. Do not combine `questionIds` with `objectiveWeights`. Focused learning sessions continue selecting from the bank rather than following the fixed list.

A pack with fixed papers may set the top-level `reserveFixedPapers: true`. The fixed papers are available only as timed mocks. Composed sessions and focused practice skip their reserved question families until the learner has seen them. The compiler checks that composed blueprints have enough eligible questions with those families removed. Publish the flag together with a large enough bank, and warn learners before any later release, because a new version restarts their readiness streak.

Fixed blueprints may declare `passPoints`, a positive threshold no greater than their possible points (the sum of question weights). Completed mock summaries expose `passPoints` and `passed`, with passing defined as earned points greater than or equal to the threshold. Expired mocks score saved responses and retain their expiry status. Learning sessions and blueprints without a threshold have no pass/fail result. The threshold is preserved in each attempt's snapshot and is separate from readiness. A question can optionally declare `knowledgeLevel` as `k1`, `k2` or `k3` for authoring and distribution checks; it is not an answer key or a scoring modifier. These fields belong to the full pack format, not `exam/1`.

## Review and publish

Run the CLI check and build commands in CI. Review the question diff between releases. Open delivery output as a learner and inspect the private grading output only in a restricted author environment. Have a subject expert check keys, explanations, source links, objective mapping and misleading distractors.

Register a local account, grant Publisher and sign in again to use Content Studio. Studio creates course, exam, or hybrid starters, saves private revision-checked drafts, previews the safe learner projection, accepts JSON source (including exam/1), shows compiler diagnostics and [quality warnings](#quality-lint), and publishes an immutable release. Warnings never block publishing. The server rejects duplicate pack/version pairs. Existing attempts retain their original release.

The profile is a starter preset; the source `capabilities` object controls whether lessons, practice, and assessments are available. A course can omit questions and blueprints. An exam pack can omit lessons. Keep `goal` separate: it describes completion, mastery, or exam readiness.

Do not include credentials, personal data, proprietary answer keys or unreviewed external URLs. The demonstration packs are original CC0 material and do not represent official exams.

## Compact exam format (exam/1)

A file whose top level contains `"format": "exam/1"` is a compact exam source. The compiler expands it into an ordinary exam pack (profile `exam`, no lessons) and validates that pack with the same rules as any other. It therefore works everywhere a pack works: `packs/`, configured pack directories, Content Studio and every CLI command. `build --out` writes the expanded pack to `pack.private.json` for review. [`docs/examples/exam-sample.json`](examples/exam-sample.json) shows every kind and a case study.

Top level: `format`, `id`, `version`, `title`, `description`, `license`, `domains`, `mocks` and `questions`, plus the optional `caseStudies`, `sources`, `readiness`, `goal` and `mastery`. Unknown properties are rejected.

- `domains`: `[{ "id", "title", "weight"?, "prerequisites"? }]`. Domains become objectives. Give every domain a weight (its share of each mock) or none.
- `mocks`: `{ "short": { "count", "minutes", "title"? }, "full"?: { … }, "lockCaseStudies"?: false, "requiredKinds"?: [] }`. These become the `short` and `full` blueprints over every domain, weighted when the domains have weights. `lockCaseStudies` becomes `lockSections`.
- `caseStudies`: `[{ "id", "title", "background" }]`. A question joins one with `"caseStudy": "<id>"`.

Each question has `id`, `kind`, `prompt`, `explanation` and either `domain` or `domains`. Optional: `caseStudy`, `family` (defaults to the ID), `weight` (default 1) and `scoring` (`exact` or `partial`). Each kind uses only its own fields; any other answer field is an LF110 error.

| kind | Fields | Becomes |
|---|---|---|
| single | `answer`, `distractors` | one key, selectCount 1, exact scoring |
| multiple | `answers` (2+), `distractors` (1+) | selectCount = number of answers, partial scoring |
| sequence | `steps` in the correct order | a permutation key, partial scoring |
| matching | `pairs: [{ item, match }]`, `extraMatches` | slots `p1…`, a shared bank of distinct matches plus extras; `reuse` when a match repeats; partial scoring |
| dropdown | `blanks: [{ text, answer, distractors }]` | slots `b1…`, each with its own choices, partial scoring |
| numeric | `answer` or `answers` (numbers), `tolerance` | accepted values, exact scoring |
| codeOutput | `code: { language, source }`, `answer` or `answers` | accepted outputs, exact scoring |
| shortAnswer | `answer` or `answers` (text), optional `ignoreDiacritics` | accepted answers, exact scoring |
| caseLab | `lab`, as in [test-case labs](#test-case-labs) | the same lab, partial scoring |
| writing | `writing`, as in [character writing](#character-writing) | the same task, partial scoring |

Authors never write option IDs. Each option ID is `o` plus eight hex digits of a SHA-256 hash of the question ID, its bank and its text. Whether an option is the key never affects its ID, and banks are stored in ID order. Learners' browsers see option IDs, so with these IDs neither the ID nor the stored order reveals the key; attempts also shuffle the order. Rewording an option changes its ID. That is harmless because attempts snapshot their questions, but bump the version as for any change. Duplicate option texts within a bank (ignoring case) are rejected.

## Quality lint

`dotnet run --project tools/cli -- lint <source> [--json] [--strict]` compiles the source, then reports heuristic warnings about likely answer giveaways and bank gaps. Content Studio shows the same warnings after **Validate & preview**. Warnings never fail a compile or block publishing; `--strict` makes the CLI exit with 1 when any remain. `make check-content` lints the sample strictly. Messages describe lengths, counts and prompt words, never a key's text.

| Code | Flags |
|---|---|
| LF201 | A key that is the longest option and at least 1.3× (and 10 characters) longer than the mean distractor (single, multiple, each dropdown blank) |
| LF202 | Across 20+ single-choice questions, the key is the longest (or the shortest) option in more than 40% of them |
| LF203 | Absolutes (always, never, only, …) only in distractors, or hedges (usually, may, …) only in the key |
| LF204 | A prompt word of five or more letters repeated in the key but in no distractor. In a prompt of 100 words or more, a key that repeats clearly more of its words than every distractor |
| LF205 | The key's wording appears in the stem (or blank text) while no distractor's does |
| LF206 | A stem ending in "a" or "an" that only some options fit |
| LF207 | "All/none of the above", "both A and B" or references to option letters; options are shuffled for every attempt, so positions and letters change |
| LF208 | Options that read the same once case and punctuation are ignored |
| LF209 | Too few options: single under 4, multiple under 2 distractors, dropdown blank under 3, matching without an extra match, sequence outside 3–8 steps |
| LF210 | Predictable option IDs: names such as `correct` or `wrong`, sequence IDs ascending in key order, or one key ID in half the single-choice questions |
| LF211 | A lowercase "not", "except" or "least" in the question sentence |
| LF212 | An explanation under 60 characters |
| LF213 | Identical question content in two different families |
| LF220 | Across 20+ questions, one format above 70% or fewer than three formats |
| LF221 | A weighted domain with under 0.75× or over 1.5× its expected share of questions (and at least 3 questions off) |
| LF222 | A readiness goal that no mock length can reach: (attempts − 1) × count + ⌈fresh% × count⌉ exceeds the eligible families |
| LF223 | A case study with fewer than two questions |

The bundled demonstration packs predate the linter and show several of these cues. Their releases are immutable, so they are left as they are.

Flashcard lint warnings: LF230 duplicate recall fronts; LF231 oversized text; LF232 answer in the prompt; LF233 an available objective without recall coverage. Warnings are editorial guidance and do not block publishing.

`LF214` warns when a network has fewer than three available lines, or far more or fewer interchanges than about one for every four stops.
