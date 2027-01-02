# Curriculum backlog for .NET and Python test automation

Read with the [audit](automation-expansion-plan.md) and [item repair plan](assessment-repair-plan.md). These are teaching and implementation proposals. Time estimates are incremental learner time, subject to a pilot. Existing labs keep their local execution model.

## Evidence by requirement

The two 1 January 2027 role workbooks use **General Requirements** rows 5–7 for experience, client work and responsibility. **Skill Requirements** columns J–L give A3 level, description and type. Row numbers below point to those sheets. A strong exercise can support a skill without establishing years of experience, production adoption, customer leadership or language proficiency.

Use A1 for guided execution and A2 for independent repair. For A3, require the learner to select a method, execute it, identify what would invalidate the result and defend the cost. A4 extensions can ask for organization-wide adoption or migration, with multiple teams and measured outcomes. The workbook levels vary by skill. For example, Python language proficiency stays Advanced at A4 while its OOP expectations rise. Do not turn these teaching stages into an automatic role classification.

### Stack-specific coverage

| Stack and row | Current evidence | Missing evidence and proposed assessment |
|---|---|---|
| .NET 6 · Advanced core | Delegates through reflection, events, records, streams, async, libraries, EF Core, MongoDB, cultures and HAR processing have working tasks. | Add a live local capture-to-replay exercise alongside the supplied HAR analysis. Show where a named proxy such as Titanium fits, then compare it with an application handler. Reproduce a cancellation and an ownership fault in one run. |
| .NET 7 · Advanced core | REST, GraphQL, files, policies, WireMock, Pact and in-process hosting form a strong spine. | Have the same change pass a stub and fail provider verification. Test a file whose first upload was accepted before the response was lost. Two API styles are already present. Further protocol breadth is lower priority. |
| .NET 8 · Advanced core | Playwright lab exercises accessible locators, retrying assertions, context state, routing, traces and downloads. | Add open shadow-root controls, HTTP authentication, remote session configuration, a browser/device matrix and a fallback for unsupported features. Record actual environment coverage separately from local emulation. |
| .NET 9 · Intermediate optional | No dedicated BDD lab. | Offer a tagged example table with scoped setup, external data, one failing scenario and a published test result. Keep optional. |
| Python 6 · Advanced core | Functions, debugging, packaging, contexts, decorators, asynchronous code and applications span a large course. | Build a decorator that preserves an async test signature and reports a cleanup failure. Compare metaclass registration with explicit plugin registration and show how an import changes collection. |
| Python 7 · Advanced required | Classes, data model, interfaces and design exercises provide a base. | Trace cooperative multiple inheritance and C3, slots, equality and hashing, attribute access and construction. Repair a diamond-shaped fixture mixin. Defend composition for resource ownership. |
| Python 8 · Advanced core | Pytest exercises, Hypothesis properties and mutation-based checks are valuable. The lab checkers' own use of unittest does not demonstrate learner experience with two frameworks. | Port a suite between unittest and pytest. Preserve discovered case IDs, failure paths, cleanup and skips. Implement one extension and compare operating costs. |
| Python 9 · Advanced core | Playwright appears in the web testing depth lesson and workout. There is no company-scale browser testing sequence. | Require real browser execution against a local app. Use role locators, context isolation, storage, HTTP authentication, shadow elements, a timed failure and a second configuration. |
| Python 10 · Advanced core | Flask APIs, access tests, HTTPX, rate-client faults and webhook examples exist. | Drive a versioned service as an external consumer. Compare an async and a pooled client, multipart replay, certificate configuration, lifecycle and compatibility. Add a review of HTTPX, aiohttp and urllib3 with one measured selection. |
| Python 16 · Intermediate required | Terminal, Linux/network, container, deployment and recovery material exists. | Diagnose a runner with the wrong identity and a read-only results directory. Supply process, package and service evidence. Recover an isolated test dataset from backup and prove the worker can use it. |

### Shared technical coverage

| .NET / Python rows | Skill | Evidence and proposed completion criterion |
|---|---|---|
| 10 / 11 | GenAI, intermediate | .NET has generated-test triage, mutant checks and repeated-run evaluation. Python lacks a comparable automation route. Add two controlled tool configurations, a versioned context corpus, malformed output, grounding checks, reusable prompts for cases/data/reports and a read-only QA agent with a mock tool. Compare retrieval, context budget, tool failure and human acceptance. Record the difference between rehearsal and production use. |
| 11 / 12 | Framework architecture, advanced core | .NET has DI, registry, layers and disposal. Python teaches general software design. Require both to evolve one automation framework under a change request. Explain the creational, structural and behavioral choices, responsibility assignment and where a simpler function suffices. Measure files touched and isolation under concurrency. |
| 12 / 13 | Runners, advanced | NUnit extensions, custom assertions, xUnit migration and runner differences are strengths. Add an external result sink with duplicate events and an unavailable endpoint. Require the Python port to match discovery, setup, assertion diagnostics and reporting semantics. |
| 13 / 14 | Review, .NET advanced and Python intermediate | .NET already ranks faulty code and exercises mutation. Add an ownership policy, review deadline, escalation, automated gate and a pilot comparing missed defects with review time. Python learners should independently prioritize a real diff and triage analyzer output. |
| 14 / 15 | CI/CD, intermediate | .NET checks a parsed workflow model and Python checks release files. Require a runnable local job with deliberate zero selection, failed tests, an absent artifact and a valid control. Read the resulting report and explain delivery versus deployment. Distinguish a local rehearsal from a hosted run. |
| 15 / 17 | Automation approaches, advanced | Parameterization and doubles exist. Compare the same rules as a data table and as domain-level tasks. Implement one from a blank module, change the requirement and count edits. Preserve production experience as a separate interview claim. |
| 16 / 18 | Estimation, advanced | The .NET pilot, range and break-even work is useful. Add a six-week team estimate with mentoring capacity, unavailable environments and rework. Compare expert and three-point estimates. Ask the learner to revise another person's forecast using two weeks of actuals. |
| 17 / 19 | Automation in the SDLC, advanced | Git and delivery labs teach execution. Require a requirements-to-test-to-release trace, ownership handoff, entry criteria and a change that forces renegotiation with a second team. |
| 18 / 20 | Metrics and reporting, advanced | .NET streams TRX and distinguishes retry outcomes. Add a report generated from a pipeline run, a missing shard, maintenance cost and retirement recommendation. Require technical and client summaries with consistent denominators. Python produces equivalent results from its runner. |
| 19 / 21 | Strategy, intermediate | The .NET strategy worksheet has a defensible model and budget challenge. Extend it with a blank-page strategy for a small unfamiliar service, explicit exclusions, residual risk and a trigger for changing scope. |
| 20 / 22 | Testing fundamentals, intermediate | Existing test cases and system projects offer practice. Add an exploratory charter, boundary model, state transitions, usability/localization and explicit confirmation versus regression decisions. Have another learner reproduce the defect from the report. |
| 21 / 23 | Version control, advanced | .NET manipulates real temporary Git histories. Python has Git and CI. Add two release trains, simulated ownership and branch protection, an omitted change, a conflicting forward port and evidence for when the workflow should change. |

### Client and team evidence

Use one ongoing client scenario across both tracks. The decision maker wants an earlier release. A junior colleague has a red suite, and the team is split over expanding retries. Evaluate the artifacts below in English, then introduce a late change. This covers the remaining skill rows without turning interpersonal behavior into a set of trivia questions.

| .NET / Python rows | Observable exercise | Evidence to retain locally |
|---|---|---|
| 22–25 / 24–27 | Leadership, developing others, commercial judgment and coordination | Assign roles, explain an opportunity cost, coach a colleague through a counterexample and collect their independent follow-up. |
| 26–29 / 28–31 | Inclusion, ownership, consultation and communication | Reconcile two teams' constraints in writing, ask a clarifying client question, own a missed defect and give a short decision with a follow-up owner. |
| 30–32 / 32–34 | Driving change, adaptability and collaboration | Propose a small reversible change. Revise it after a dependency slips. Explain whose feedback changed the decision. |
| 33–35 / 35–37 | Optional problem solving and delivery excellence, mentoring marked inapplicable at A3 | Offer an incident board and an optional handoff drill. Keep formal mentoring out of the A3 requirement count. |
| 36 / 38 | English B2 core | Use a written incident update, a live explanation and unscripted follow-up. Report observed clarity separately from any formal language qualification. |

The general requirements also call for independent delivery and real project experience. Ask for an anonymized plan, method choice, bug report, results report and a credible account of personal responsibility. Label synthetic work clearly. Never infer employment tenure or production use from course completion.

## First sprint of teaching improvements

### Replace the 11 generic lesson sequences

Each row replaces time already budgeted. Use an initial prediction before the worked example, then a second question after changing one condition. Preserve the existing lab challenge. For the ten labs without an explicit memory step, gradually remove the starter code for the last transfer task. SQL already contains a blank-file task. The external check should accept alternative implementations that meet the contract.

| Existing stop | Guide and prediction | In-depth worked example | Lab deliverable and unseen change |
|---|---|---|---|
| SQL for tests | Given one plan, three builds and retries, predict which rows disappear. | Trace an outer join before and after filtering. Show the difference between a missing row, a null value and an empty set. | Produce a missing-execution report. Add identical timestamps and a later cancelled retry. Require deterministic tie handling. |
| Test doubles | A receipt has the right amount but was sent twice. Decide what to observe. | Compare state and interaction checks against a recorder and a stateful fake. Change an irrelevant internal call. | Write a payment double that remembers accepted operation IDs. Detect duplicate side effects while tolerating a changed lookup order. |
| In-process API | A direct handler test passes but a hosted request fails. Predict which boundary is missing. | Trace routing, authentication, authorization, DI and storage. Swap a dependency whose original registration remains active through a collection. | Provide a host factory and rights matrix. Verify two isolated servers with different clocks and persisted state. |
| Delivery metrics | One report improves while more users encounter errors. Select the population. | Recompute per-attempt, per-test and per-commit results. Change the mix of high-risk transactions. | Deliver a decision memo and a reproducible aggregation. Add a missing shard and require an explicit unknown outcome. |
| Project stories | Compare two honest claims with unequal supporting evidence. | Contrast correlation with an intervention, alternative cause and matched observation window. | Give a 30-second and a two-minute account, then answer a question about missing baselines. Retain a human rubric. Pronoun counts are drafting aids. |
| Web UI | Two interchangeable labels appear in a reordered list. Predict the wrong click. | Trace locator resolution through re-render and the difference between actionability and completion of a business operation. | Implement a robust checkout. Change ordering, duplicate labels and delay server confirmation. Verify which order was changed. |
| Framework architecture | Compare instance IDs for two scopes. Predict which resources cross tests. | Trace creation and disposal through a failed setup, cancellation and parallel teardown. Contrast scoped objects with static data. | Refactor a second feature without changing existing tests. Record ownership and disposal counts even when setup fails halfway. |
| Traffic capture | Given an app trace and transport trace, predict which requests each sees. | Reconcile request IDs, redirect hops, duplicate query keys and timing metadata. Explain blind spots of each capture layer. | Capture synthetic local traffic, scrub it before persistence and replay the result. Insert nested sample identifiers and verify no raw markers survive. |
| Pipelines | Predict the critical path with one uneven shard and a fixed setup cost. | Work through a job graph, failed upload and filtered discovery. Compare absent, empty and failed results. | Repair a workflow and execute a local equivalent. Drop one expected result file while returning success. The release gate must remain closed. |
| Reporting | Two identical failures share a display name but differ by target. Predict grouping. | Trace stable identity, retry lineage and cluster signatures across TRX shards. Show a false merge. | Stream a large report with bounded memory. Compare results under reordered files, a repeated upload and a truncated final document. |
| AI in testing | Decide which of two requirements generated tests can support. | Compare generated expectations to the specification, then run mutants, including a behaviorally equivalent one. Explain when “not null” is useful. | Produce an allowlisted tool trace and a test review. Change a retrieved policy version and require the learner to detect stale assumptions before accepting generated code. |

### Deepen the other 32 senior stops

| Cluster | Preserve | Add one independent decision |
|---|---|---|
| Types and memory, tuples and records, read-only collections | Copy, identity and view exercises | Record a frozen test result containing a mutable child. Mutate the child after publication and identify the minimum defensive copy needed. |
| Generics and LINQ, errors/files/config, streams | Deferred queries, selective fallback and partial reads | Give a non-repeatable source, malformed row and cancellation during a write. Require a single pass, precise error attribution and intact prior output. |
| Delegates, events, logger project | Return values, subscription lifetime and sink behavior | Compare notification ordering with completion ordering. Include one synchronous throw, one faulted task and unsubscribe during a run. Protect the original test failure. |
| Reflection, custom attributes | Metadata inspection and real runner hooks | Load a second fixture with inherited metadata and duplicate names. Report ambiguous discovery and isolate a failing attribute constructor. |
| Async and await, async faults | Joined failures and cancellation | Use explicit gates to show guaranteed versus possible outcomes, including a completed awaitable. Replace timer-based order predictions. |
| EF Core, MongoDB, cultures, libraries and NuGet | Provider checks, atomic reservation and packaging | Publish a local helper update. Run a caller compiled against the old contract with different cultures, uniqueness constraints and transaction boundaries. |
| NUnit in depth, extending NUnit, assertions | Lifecycle probes, extensions and custom messages | Compare discovered cases with executed cases. Supply a failing setup and a failed reporting plugin. Preserve the primary failure and a usable artifact. |
| xUnit migration, parallel runs | Fixture port and shared resource isolation | Run a matrix of scheduling modes with fixed gates. Detect collection assumptions, test loss and cleanup leaks through identities and events. |
| REST and files, GraphQL, resilience | Replay constraints, partial results and time budgets | Compare lost response, failed validation and resolver errors. Require a safe replay choice, a deadline and proof of the business effect. |
| WireMock, Pact | Stubs, provider states and compatibility | Introduce an overly broad match and two active consumers. Ask for the exact interaction and release evidence. Add contract or diff exhibits to the initial practice pool. |
| Framework waits, review, delivery and Git | Controlled clocks, code defects and real history | Review a wait that passes locally but exceeds its deadline on a worker. Forward-port its repair and verify that a different branch has the change even after squashing. |
| Suite trust, strategy | Failure classification and an explicit cost ceiling | Use changed sample composition and missing evidence to revise a release decision. Explain what testing will be omitted, why and who accepts that risk. |

For refreshers, use separate short routes for syntax, collection semantics, runner conventions and HTTP contracts. If a learner scores four of five in a group but misses the applied probe, offer a focused repair and a fresh transfer item. Randomly replace the diagnostic with structurally different equivalents on reassessment. Keep baseline results interpretable.

## Additional .NET pathway

After the 11 repairs, pilot six linked extensions. The 24 hours below include exercises and formative assessment. A learner can take a single extension after its prerequisites. Preserve an independent entry point for experienced engineers.

| Extension | Hours | Start after | Deliverable and acceptance |
|---|---:|---|---|
| Nullability and JSON contracts | 3 | Types, REST | Run a matrix of missing, differently cased, null and default properties. Score what was deserialized and what should have been rejected. |
| Lifetime, disposal and shared state | 4 | Async faults, architecture | Recover from partial acquisition. Demonstrate exactly-once cleanup and parallel isolation. Include one failed cleanup alongside the product error. |
| Runner engineering and migration | 4 | NUnit, xUnit, parallel runs | Migrate a parametrized suite and an extension. Diff identities, skips, attachments, failures and execution order constraints under two configurations. |
| Browser environments and traffic | 5 | UI, traffic capture | Exercise two local configurations, a shadow component, authenticated navigation and trace replay. Provide a separate remote configuration drill. Mark live remote execution unverified unless explicitly run. |
| Framework change under review | 4 | Review, pipelines, reporting | Compare two automation approaches in a small framework. Enforce a review rule in a disposable workflow and measure detection quality and maintenance cost. |
| Release ownership and AI evaluation | 4 | AI review, strategy, project stories | Compare two recorded model/tool configurations, defend one output the tool got wrong, and deliver a revised plan after a stakeholder challenge. |

## Python automation specialization

Keep the existing 488 h 15 min of lesson estimates available for programming and operations learners. For automation engineers, give an entry task covering a decorator, a generator, exception cleanup, one SQL query, a fixture and an HTTP boundary. Route gaps to existing material. Do not require Kubernetes administration before a learner can design API tests.

Five especially reusable stops are `testing`, `test-design`, `testing-web-apps`, `calling-services` and `ci-cd`. Together they offer 25 initial practice items and just two code exhibits. Their practical work is stronger. The [pricing checker](../../labs/python/labs/testing/check.py) defines four groups of three mutations despite the lesson summary advertising five broken versions. The [web checker](../../labs/python/labs/testing-web-apps/check.py) supplies eight faulty versions. Preserve the correct-version control. Distinguish assertion failures from test collection errors, timeouts and import failures before counting a mutant as detected.

| Module | Hours | Primary output | Intentional failure and transfer |
|---|---:|---|---|
| Object model for framework authors | 4 | Resource-owning client, cooperative setup and teardown, registration trace | Change mixin order, add a duplicate registration and a mutable cache key. Explain the behavior before refactoring. |
| Pytest lifecycle | 5 | Fixture dependency graph, parametrized cases, clear IDs and teardown trace | Inject setup failure after partial acquisition. Run in reversed order with a non-empty seed. |
| Second runner and plugins | 4 | unittest port, pytest hook and equivalent per-case result manifest | Drop one case during migration. A reporting adapter failure must leave the real test result visible. |
| HTTP clients and contracts | 6 | Versioned, authenticated service suite using two client styles and a fake provider | Lose the reply after a write, change one response field and interrupt a multipart transfer. Demonstrate client cleanup. |
| Browser automation | 6 | Browser tests for the booking app across isolated users and two configurations | Reorder rows, introduce an open shadow tree, delay confirmation and restore session state. Keep evidence for failures only. |
| Data and properties | 4 | Stateful reminder/booking model with an independent expected state | Reorder events, shrink the smallest failing history, roll back and reload via a separate connection. |
| Parallel suites and architecture | 4 | Worker-safe accounts, isolated storage and a dependency boundary test | Kill a worker between reservation and cleanup. Detect an expired lease without reusing an active one. |
| Linux, CI and reporting | 4 | Local job with discovery, reports and a release decision | Remove write permission from a disposable artifact directory. Distinguish infrastructure loss from product failure. |
| AI-assisted quality review | 3 | Reviewed synthetic tests and a repeatable acceptance benchmark | Change one source rule and include a stale generated oracle. Report missed faults and reasons for rejection. |
| Delivery defense | 2 | Client-facing plan, cost estimate and a ranked review | Replace the baseline with incomparable data. Revise the recommendation without inventing a gain. |

**42 hours proposed**, excluding prerequisite remediation and the capstone below. For every module provide a worked trace, an inline decision, a repair, an independent task and a short defense. Start with eight distinct practice families per module and two additional reserved variants of each critical failure mechanism. Each variant must require a different decision. A template substitution does not earn another family.

The existing final review draws 67 items for 67 objectives from the same pool. It is well suited to breadth review. On 63 of the 67 ordinary stops only five initial families exist. Fourteen topics offer just two initial formats, including the capstone. The container practice pool has no code exhibits in 30 items. The Kubernetes pool has one in 46. Add failing manifests, resource events and command output for diagnosis. Keep the broad review and add separate unseen automation assessments after the runner, service and browser modules.

## Cross-stack capstone and performance rubric

Run the same synthetic booking incident through either stack. Reserve four hours, with a second version for learners taking both paths. The app must reject overselling the last slot and preserve exactly one confirmation per accepted booking. A downstream delay hides a committed request. Two browser contexts compete for the last slot. Retry traffic appears under a second trace ID. One worker fails before uploading its report.

1. **30 min, plan.** Write the invariant and smallest test matrix before opening the implementation. Name the observation that would distinguish a product defect from a reporting artifact.
2. **75 min, build.** Implement a controlled lost reply and a concurrent booking. Observe the persisted state independently. The suite must pass the good service and fail a duplicate-charge or double-booking variant for the intended reason.
3. **45 min, isolate.** Repeat under reversed worker order and delayed cleanup. Separate the browser state, server record and artifact paths. Capture a trace using synthetic identifiers.
4. **45 min, release.** Reconcile planned, discovered, executed, skipped and retried cases. Show one build that must be held despite all uploaded results being green. Provide a client decision and a recovery owner.
5. **30 min, change request.** The provider now acknowledges asynchronously. Adjust the observation and deadline without weakening the invariant. Record the diff.
6. **15 min, defend.** Explain one rejected design, the cost of additional coverage and the first piece of evidence that would change the decision.

Score each dimension independently from 0 to 3. Zero means no defensible evidence, one means success only with prompts or on the happy path, two means independent success on the stated contract, three means the learner can handle the changed condition and explain the limitation. Dimensions are oracle correctness, isolation, failure diagnosis, release evidence and communication. Pilot a requirement of at least two on each dimension with no missed critical invariant. Keep the detailed vector. Never let a polished explanation compensate for a missed duplicate charge.

### Boundaries for progress and assessment

The current mastery rule can recognize three fully correct distinct families. Each cross-check has 27 possible combinations and permits repeated attempts. A pass can mark up to 9, 48 or 68 Python predecessors and 19, 16, 25 or 36 .NET predecessors as tested out, depending on the experiment and prior progress. These counts are graph reachability, not an assertion that every learner skips that much. [StopEvaluator](../../src/LearnForge.Core/Domain/Learning/StopEvaluator.cs) keeps this distinct from proficiency.

Keep the exploration experience. Record first-run success, recovery after feedback and later independent transfer as separate signals. Offer a short changed scenario before using a repeated cross-check pass as support for readiness. Keep local artifacts and self-scores on the learner's machine. The current oral and practical reports are valuable because they answer different questions from a written score.

### Extensions for the two other current subject courses

- **Foundry.** All 90 guides have an inline question and the course offers 90 lab lessons, 71 exercise lessons and 13 cases. Seven fixed forms contain 158 placements but just 89 distinct question IDs. All 33 items on `whole-desk` occur on another form, and 43 of 47 on `two-desks` do too. This is useful rehearsal. For an independent check, use a different service domain, a missing retrieval passage and an unrelated toolbox revision. Extend `choose-evaluators-lab` with blinded disagreement cases and `roll-out-lab` with an independently versioned dependency. Require a rollback that changes the failing dependency, measured by replay. Ten stops have only three initial families. Prioritize those before adding more fixed papers.
- **Data engineering.** The 65 taught stops have 65 lab lessons, with eight additional planned objectives outside the denominator. Only 17 taught stops have inline question blocks. The recovery and monitoring labs already involve authentic faults. Carry those artifacts into assessment. For `dbx-recovery-wrong-delete` provide three replica timestamps and a retention boundary. For `ml-monitoring-precision` require an intervention using cohort counts and a stated error cost. Add a late-arrival exercise where naive reruns duplicate records and a rollback exercise where restored tables and downstream reports disagree. Require row reconciliation and a measured recovery objective.

## Editorial acceptance

A proposed stop is ready for review once an unfamiliar learner can establish the goal from the guide, reproduce a failure, explain the mechanism, repair it, detect a different fault without a hint and describe a boundary of the fix. Ask an independent reviewer to supply one valid alternative implementation and one shortcut that should fail. Check both with the local kit. Compare time actually spent with the budget before publishing a route length.
