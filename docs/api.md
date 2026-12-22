# API guide

Flashcards: authenticated GET `/api/me/courses/{id}/flashcards/`; POST `/sessions`; GET `/sessions/{sessionId}`; POST `/sessions/{sessionId}/reveal|rate|finish`; PUT `/suspension`. Start takes requestId and optional deck/objective/tag; mutations take requestId, revision and optional rating. GET `/api/catalog/{id}/flashcards/exports` accepts version, format (apkg/text/pdf), deck/objective/tag, paper (a4/letter), mode (duplex/foldable), binding (long/short) and offsetX/offsetY in mm. Publisher POST `/api/authoring/flashcards/exports` accepts pack source with the same query settings. See [flashcards](flashcards.md).

The API is JSON over same-origin HTTP. Identity cookies carry the session. Unsafe API requests require the X-CSRF-TOKEN header from GET /api/auth/csrf.

## Public

GET /health checks database connectivity. GET /api/catalog returns release summaries. GET /api/catalog/{packId} returns teaching-safe course data, objectives, lessons, blueprints, references and the pack goal; it never returns questions, keys or personal progress.

GET /api/catalog/{packId} also returns the `network`, the `design` and `crossCheckObjectiveIds` where a pack has them. GET /api/catalog/{packId}/route?to={objectiveId} plans a route for someone with no progress.

## Authentication

POST /api/auth/register creates an account and signs in. POST /api/auth/login signs in with lockout protection. GET /api/auth/me returns the profile and Publisher claim. POST /api/auth/logout signs out. POST /api/auth/password changes a password and refreshes the security stamp. DELETE /api/me/account requires the current password and deletes live learner records.

Registration can be disabled with Auth:AllowRegistration=false. Password recovery email, MFA and OIDC are roadmap items.

## Learner

All require authorization and ownership:

- GET /api/me/dashboard
- GET /api/me/attempts
- POST /api/me/attempts with packId, blueprintId, mode, UUID requestId and optional focus (409 when the session cannot be assembled; retry with a new request ID)
- GET /api/me/attempts/{id}
- PUT /api/me/attempts/{id}/responses
- POST /api/me/attempts/{id}/section
- POST /api/me/attempts/{id}/submit
- PUT /api/me/courses/{packId}/lessons/{lessonId} with `{ "contentHash": "…" }` using the lesson's entry in the catalog response's `lessonHashes`. A revised lesson returns 409 so the learner can reload it.
- GET /api/me/courses/{packId}: course progress (enrollment, completed and revised lessons, objective mastery, next steps, goal status)
- PUT /api/me/enrollments/{packId} with `{ "status": "active" | "archived" }`
- GET /api/me/courses/{packId}/route?to={objectiveId}: the unfinished stops before a destination, as legs with stops, changes and minutes. A stop that is not available yet returns 400.
- POST /api/me/attempts/{id}/runs with revision, UUID requestId, questionId and slots: one cross-check run. Start the attempt with `focus: "crossCheck"`, an `objectiveId`, and `blueprintId: null`.
- GET /api/me/courses/{packId}/lessons/{lessonId}/activities: the release `version`, the lesson's `questions` without keys, the learner's latest `results` by question ID, and the review status of its `cards`
- POST /api/me/courses/{packId}/lessons/{lessonId}/answers with UUID requestId, version, questionId and answer. It grades at once and returns the answer, the grade and `counted`, which is true only for the first try. An older version or a request ID reused for another answer returns 409.
- POST /api/me/courses/{packId}/flashcards/recall with UUID requestId, unitId and rating: rates one card and returns its status with the next `dueAt`. A card that is suspended or not due returns 409.
- GET /api/me/export

`POST /api/me/attempts` accepts `objectiveId` together with `focus: "objective"` (learning mode only). The catalog's `mockOnlyBlueprintIds` identifies fixed papers reserved for mock exams. The attempt response's `questionSections` maps question IDs to entries in `sections`. The dashboard lists active enrollments with the same course progress shape plus recent attempts. The export also contains `enrollments`, `lessonProgress` and `evidence`.

An answer has `selected` and `slots`, plus the optional `text`, `cases` (`[{ input, expected }]` for a caseLab), `strokes` (lists of `{ x, y }` from 0 to 1000 for writing) and `confidence` (`guessing`, `fairlySure` or `certain`). A grade may carry `details`, one verdict per fault, case or stroke. A completed attempt's summary includes `confidence` counts when any were given. Sessions cannot be started with mode `inline`.

Active response projections omit keys. Completed attempts include released grades and explanations.

## Authoring

Publisher role required: POST /api/authoring/validate accepts source JSON (a pack, a template wrapper or a compact exam/1 source) and returns diagnostics, hash, counts and `warnings`; POST /api/authoring/preview also returns the safe learner projection and the same `warnings`; POST /api/authoring/publish compiles and creates an immutable release. Warnings are quality lint (LF2xx codes) and never block publishing. The same pack ID and version cannot be published twice. Use the CLI for CI and deterministic artifacts.

POST /api/authoring/designs/validate and /publish take `{ "source": "…" }` with a design file for an installed pack. The same revision with the same content publishes again safely; a changed or older revision returns 409.

Invalid request bodies return 400 problem details with an `errors` object keyed by field. Validation errors return 400, unauthenticated 401, forbidden 403, missing owned resources 404, conflicts 409 and rate limits 429. Unexpected errors are generic problem responses with a trace log. Clients should reload on 409 and never infer a successful write from a dropped connection.
