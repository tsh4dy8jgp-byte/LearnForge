# Assessment and readiness

The [accessible learning and assessment design](accessibility/learning-and-assessment.md) specifies required question interactions, review/confirmation and planned pre-start mock-duration adjustment. The behavior below describes the current implementation; it does not establish that timing or other WCAG 2.2 AA requirements have been verified.

## Grading

The server grades every response. Clients submit stable option IDs and slot mappings; they never submit a score or trusted answer key.

Exact questions require the complete key. Partial questions award the proportion of correct required parts multiplied by question weight. Duplicate IDs, unknown IDs, too many selections, invalid slots and token reuse are rejected. Empty answers receive zero.

FullyCorrect is independent from earned points. A partly correct response can earn useful points without satisfying the readiness rule.

## Composition and sessions

A Blueprint defines count, duration, size, objective IDs and required formats. The composer groups scenario questions atomically, avoids duplicate families where possible, uses a stable SHA-256 seed and has a bounded backtracking budget. Impossible contracts fail with a diagnostic.

A weighted blueprint (`objectiveWeights`) also distributes its count across objectives. Each objective's share is computed by largest remainder; a paper may land one question either side of it, and every objective gets at least one. Each question counts once, under its first objective that the blueprint includes. Case studies still move as a whole, so one is skipped when it would push an objective past its range. These constraints do not depend on the seed: validation proves a paper exists. The search budget can still run out for an unusual seed; starting a session then returns 409, and a new request (a new seed) usually succeeds.

Focused learning sessions use completed evidence to select mistakes or weak objectives. They can be shorter and do not qualify for readiness. A mock has a server deadline; every read and write checks expiry. Completed attempts cannot be edited.

Each response has a client UUID and expected revision. Replaying the same request and payload is safe. Reusing an ID with a different payload is rejected. A stale revision returns conflict. Only one active attempt per user and pack is allowed.

## Readiness rule

For each size, the evaluator orders evidence by completion time and examines the latest configured number. It requires completed mocks, eligibility, the lookback window, fully correct percentage strictly greater than the threshold and minimum fresh-question percentage.

The short and full rules are independent and readiness is their OR. A newer failed, expired or ineligible mock breaks that length's latest streak. There is no cherry-picking.

A pack can set `reserveFixedPapers: true` to protect its mock papers. Questions whose family belongs to any fixed paper are then left out of balanced sessions and focused practice until the learner has seen that family, so practice never uses up an unopened paper. Mistakes from a paper return to practice afterwards. Readiness is release-scoped and evidence is permanent: **publishing a new version restarts the readiness streak**, and papers already taken are no longer fresh in the new release.

A pack can set `readiness.shortAttempts` to 0 to switch the short route off. Full mocks are then the only readiness evidence: a short mock is still timed and scored, but it is never eligible and its results say it is not counted toward readiness.

With the default policy, five short mocks at 95, 93, 91, 97 and 96 qualify. Replacing the newest with exactly 90 does not. A learning attempt with 100 is ignored. An expired mock is retained but ineligible.

Readiness is a transparent practice recommendation, not a prediction or claim about an external exam.

## Confidence

Learners can say how sure they are of an answer: guessing, fairly sure or certain. It is optional, is stored with the answer and never changes a score, mastery or readiness. Attempts from before it existed simply have none. Results set confidence against correctness and list the objectives where a certain answer was wrong. The first confidence given with an answer that writes evidence is kept in the ledger and the export.

## Questions and cards inside lessons

- An answer to a lesson question is a finished attempt with mode `inline`. It never appears in the attempt history, the session counts or readiness, and it does not block or resume a session.
- The first try writes one evidence row and counts toward mastery, like an answer checked in learning mode. Later tries are graded but write no evidence.
- The key and the explanation reach the browser only with the grade.
- Questions used in lessons are left out of mocks and balanced sessions, so they cannot affect freshness.
- A recall block rates a flashcard on the learner's ordinary schedule. The server decides whether the card is due and returns the next date. Ratings never create assessment evidence.

## Labs and writing

Test-case labs and character writing are graded from data in the pack. Learners submit cases or strokes, and the server compares them with the author's table or strokes. No learner code runs. Feedback lists each fault or stroke with its own verdict.

## Cross-checks

A cross-check starts from its stop in learning mode and has its own session, so it never blocks a mock. Learners can run it as often as they like, and a pass completes it.

- The first run writes one evidence row for each part, with that part's objectives. Later runs write no more part rows.
- The final row, for the whole question, is written once: on a pass, or when the learner submits. A pass always counts, because the options stay in place; the evidence row keeps the number of runs, and the export includes it.
- Repeating a request ID returns the stored result and is not another run.
- Cross-checks never appear in mocks, balanced sessions or readiness evidence.

## Stops and routes

In a network course each stop is `done`, `testedOut`, `open`, `ahead` or `planned`. The server works this out from evidence and completed lessons each time it is read, and stores nothing.

- A stop with a cross-check is done only when that is passed. Other stops are done when their objective is proficient or, in completion packs, when their lessons are read.
- Everything before a passed interchange is `testedOut`. This does not change mastery. If the first run showed a weak skill, its stop is also marked as worth another look.
- A route lists the unfinished stops before a destination and stays on a line while it can. The same progress always gives the same route.

## Optional objectives

An objective with `"optional": true` does not count for a goal and is never suggested as a next step or put on a route. Where another objective asks for it, its own prerequisites count instead. Its lessons, practice and evidence work like any other.

## Mastery

Each objective shows one of four states: not started, getting started (fewer than `minimumEvidence` question families), developing, or proficient. The rule looks at the learner's latest answer in each question family, keeps the latest `window` families (default 5), and requires at least `proficientPercent` (default 80%) fully correct: 4 of the last 5 qualifies.

Mock answers always count, and unanswered mock items count as incorrect. Learning-mode answers count only when answered, because they are first tries before feedback; skipped learning items are ignored. Proficient objectives become "review due" after `reviewAfterDays` (default 60).

Evidence comes from the append-only evidence ledger: one row per attempt and question, written when feedback is released. Mastery follows stable objective and family IDs across releases. It is a transparent study aid; readiness is unchanged and remains release-scoped and mock-only.

Next steps follow the prerequisite graph: objectives whose prerequisites are proficient come first, an unread linked lesson is suggested before practice, review-due objectives follow, and a readiness pack suggests a timed mock once every objective is proficient.
