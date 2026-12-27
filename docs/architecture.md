# Architecture

Flashcards are objective-linked pack content, expanded into stable review units by Core. Review sessions pin releases and store idempotent ratings in separate FlashcardStates, FlashcardSessions and FlashcardEvents tables, never the assessment evidence ledger. A bounded Python export process handles Anki archives and printable PDFs; see [flashcards](flashcards.md).

LearnForge is a modular monolith. The API owns identity, content releases, attempts, grading and analytics; Angular owns presentation and interaction; the Core library contains subject-neutral rules.

## Runtime flow

~~~text
Angular browser
  /api through same-origin proxy
ASP.NET Core API
  Identity + antiforgery + rate limiting
  AttemptService + Analytics + expiry worker
Entity Framework Core
  SQLite (development) or PostgreSQL (shared deployment)
~~~

The API loads a compiled pack into a PackRelease. Starting an attempt copies the selected questions, scenarios, blueprint and readiness policy into an immutable snapshot. A newly published release cannot rewrite work already in progress.

## Core contracts

A pack contains Objective, Lesson, Question, Scenario, Blueprint, ReadinessPolicy and SourceReference records. Lessons use text, callout, example, code, table, question and recall blocks. A table block carries `rows` of plain-text cells (first row is the header) and renders as a real HTML table with column and row headers inside a keyboard-focusable scroll region. Questions use stable IDs, family IDs, objective links, typed options/slots, grading contracts and explanations. Numeric, code-output and short-answer questions take a typed text response instead (`Answer.Text`), graded by the shared `ResponseText` rules. Single, multiple, matching and dropdown questions may carry an optional code exhibit (`Question.Code`), delivered with the prompt like a code-output program; it is part of the question, never of the key.

The implementation uses enums for question kinds, block kinds, scoring policies, assessment mode/size, attempt status and practice focus. API request and response contracts are named records; dashboard, attempt and result endpoints do not expose untyped object return values or anonymous public response shapes.

The compiler rejects unknown JSON properties, invalid IDs, missing references, prerequisite cycles, unsupported kinds, malformed answer keys, unsafe source URLs and infeasible blueprints. It also accepts the compact `exam/1` source (`ExamSource` records), which `ExamSourceAdapter` expands into an ordinary pack before the same validation; option IDs are derived from question, bank and text so they never reveal the key. `ContentLinter` adds non-blocking quality warnings for likely answer giveaways. Blueprints may carry `objectiveWeights`, which `ExamComposer` honours within one question per objective.

## API modules

Program.cs configures Identity cookies, CSRF, security headers, rate limits, authorization and built-in request validation, then maps the endpoint modules in `Endpoints/*` (C# 14 extension members). `Startup/DatabaseInitializer` migrates, backfills the evidence ledger, seeds packs through `PackSeeder` (strictly: one invalid file stops startup) and grants the Publisher role. When `Content:WatchSeconds` is positive, `PackWatcher` rescans the pack directories and publishes settled new files leniently, logging invalid ones. It starts from the file sizes and times that seeding recorded (`SeededPackFiles`), so a file saved while the API starts is not missed.

AttemptService is the state machine. It validates ownership, creates deterministic selections, shuffles delivery copies, saves idempotently, enforces revisions and locks, finalizes deadlines and produces sanitized views. DeliveryQuestion deliberately omits keys and explanations while an attempt is active.

LearningRecordService derives enrollment, lesson progress, objective mastery, next steps and goal status on read from the evidence ledger. ReleaseCache keeps each immutable release deserialized once; only the latest-release lookup reads the database. Readiness is still computed from the current release's mock attempts.

ExpiryWorker periodically finds overdue mock attempts and finalizes the server's latest responses. It is safe to retry because completion is guarded by status and EF concurrency.

## Networks, designs and cross-checks

- **Network**: lines over a pack's objectives, compiled and released with the pack. `StopEvaluator` and `RoutePlanner` are pure Core functions; stop states are never stored.
- **Design**: a `PackDesign` row per pack and revision, compiled by `DesignEngine`. It is separate from releases so that a look can change without touching evidence. `DesignSeeder` loads `*.design.json` files after packs; one with errors is logged and skipped.
- **Cross-check**: `CrossCheckRunner` looks up the author's outcome table. Nothing executes, and the browser receives outcomes only for combinations it has run.
- **Web**: `pack-design/PackDesign` sets tokens on its own element. `network/` draws the map, route, list and stop pages. `topic-tree/` is the other way into such a course, chosen by a design with `"view": "tree"`. `course-blocks/` is the third (`"view": "blocks"`): `BlockProgress` works out the state of every block from the stop states and the finished exams, `BlockGrid` measures the blocks and draws the lines, and `SubjectScreen` is the page of one subject. `cross-check/` renders runs inside the attempt page.

## Lesson activities, labs and writing

- **Lesson questions**: a block names a question by ID, because lessons are public. `InlineAnswerService` serves the lesson's questions through `DeliveryQuestion` and stores each answer as a finished attempt with mode `inline`. Every query for history, counts, readiness or an open session leaves that mode out.
- **Recall**: a lesson card uses the ordinary flashcard state and scheduler, as a finished session of one card.
- **Labs and writing**: `CaseLabGrader` and `StrokeJudge` are pure Core functions over author data. Nothing executes, and the browser only collects cases and strokes.
- **Web**: `lesson-activities/` holds the blocks and one request per lesson. `assessment/` holds the lab table, the writing square, the confidence picker and the line-by-line verdicts, shared with sessions.

## Persistence model

Users and Identity tables hold credentials and roles. PackReleases stores immutable compiled JSON plus a content hash. Attempts hold a snapshot, answers, revision, timing, outcome and freshness. ResponseEvents provide request-ID idempotency and an append-only trail for writes. EvidenceRecords form an append-only ledger with one row per attempt and question, written when feedback is released in the same save as the attempt transition. LessonProgress stores completion by pack and lesson ID with a content hash, so progress survives releases and revised lessons are flagged. Enrollments hold active or archived courses. AuditEvents record publishing and lifecycle actions.

The current implementation stores pack JSON and answers as relational text. PostgreSQL is the deployment provider; JSONB, partitioning and materialized analytics can be introduced after measuring real workloads.

## Extending the framework

Add a question kind in this order:

1. Add its Core contract and validation rules.
2. Add server Grader validation and scoring.
3. Add composer feasibility rules.
4. Add the sanitized delivery projection.
5. Map it in the exam/1 adapter (`ExamSourceAdapter`) and add any kind-specific lint rules.
6. Make sure evidence rows are written for the new kind (Grader.Score results flow into the ledger).
7. Add Angular interaction and a keyboard alternative.
8. Add Core, API and Playwright coverage.
9. Update the authoring and learner guides, and the exam question generator prompt.

Keep answer IDs stable across releases when you want meaningful family analytics. Change family ID when the competency or prompt pattern changes. Importers should map external material into the pack contract and run the compiler; they should not bypass validation or write directly to release tables.

## Frontend boundaries

The standalone Angular client follows the [Angular style guide](https://angular.dev/style-guide). Application bootstrap lives in `src/main.ts`; routes and provider configuration stay at the application root. Feature directories own authentication, dashboard, learning library, attempts, authoring, marketplace, account and appearance. Shared lesson/progress presentation lives under `learning`; question interactions and answer descriptions live under `assessment`. Component names match hyphenated filenames, templates and specs are colocated, and template-only members are protected.

`http/ApiClient` owns transport and normalized errors. `authentication/Session` owns the signed-in user and initialization; a separate CSRF token and interceptor supply antiforgery headers for unsafe API requests. Session and site initialization finish before routing starts. Site settings, appearance preferences and the title strategy remain independent application services.

Course pages coordinate catalog/progress resources and mutations; lesson, objective-map and practice-setup components expose explicit inputs and events. A page-scoped `AttemptState` owns response persistence, retry IDs/revisions, device recovery and the server-adjusted clock; active-session and results views render that state and released feedback. A page-scoped `DraftEditorState` coordinates revisioned draft saves and autosave cleanup; Content Studio coordinates import, validation and publication, while source-editor and learner-preview components render the experience.

Public browser routes, JSON contracts, selectors, appearance preference keys and recovery storage keys remain stable. Generated OpenAPI types stay in `src/app/generated`; `api-contracts.ts` provides readable aliases without duplicating wire schemas. Themes, layouts and shared styles stay global so component extraction does not change the visual design.

The bundled packs are examples and test fixtures, not application requirements. Framework behavior must be determined by pack profiles, capabilities and goals, not IDs or provider-specific assumptions. The API supports a catalog with no releases as well as course, exam and hybrid packs.
