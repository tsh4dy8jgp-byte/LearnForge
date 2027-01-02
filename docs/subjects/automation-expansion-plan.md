# LearnForge assessment and curriculum expansion plan

**2 January 2027 · Proposal for the test automation branches**

**Keep the practical kit. Repair written assessment before adding another paper.** The largest problem is a learner earning credit by recognising the wording of a fix without being able to diagnose the fault. The most recent material is especially exposed. The third .NET checkpoint can be used for guided practice today. I would withhold claims of independent senior-level readiness from that result.

Use the [item repair plan](assessment-repair-plan.md) for question-level decisions and worked replacements. Use the [curriculum backlog](automation-curriculum-backlog.md) for the requirements crosswalk, lab designs and teaching sequence. The [audit utility](../../scripts/audit_course_questions.py) creates a searchable local review for every item and objective, including those with no flags.

## What was reviewed

The active `feature/dotnet-test-automation` checkout at `317470e` has a working copy of 2.0.0. Its course JSON matches `feature/dotnet-class-map` at `98dc87a`. The design JSON differs. I counted the shared course once and used the working labs. The committed active branch is still 1.8.1. The archive check below used the class-map commit. No branch switch, content rewrite or hosted CI run is implied.

The two supplied HTML reviews both used 1.8.1 as their baseline. Recheck their recommendations against the actual candidate. The January .NET and Python requirements use A1–A4. The primary lens here is A3, the senior role in the .NET brief. Python currently teaches a different job. The [Python brief](python.md) targets a beginner building and operating a Flask application. The A3 comparison identifies an additional path for that audience.

| Course | Objectives with lessons | Lessons | Bank | Inline + predictions | Initial pool | Reserved | Experiments |
|---|---:|---:|---:|---:|---:|---:|---:|
| .NET 1.8.1 baseline | 38 | 108 | 398 | 65 + 0 | 272 | 60 | 1 |
| [.NET 2.0.0](../../packs/dotnet-test-automation.json) | 52 | 145 | 631 | 65 + 3 | 469 | 90 | 4 |
| [Python 1.0.0](../../packs/python.json) | 70 | 272 | 467 | 127 + 0 | 337 | 0 | 3 |
| [Microsoft Foundry 1.9.0](../../packs/microsoft-foundry.json) | 90 | 254 | 524 | 92 + 4 | 422 | 0 | 6 |
| [Data engineering 3.0.0](../../packs/data-engineering.json) | 65 | 166 | 317 | 17 + 0 | 299 | 0 | 1 |

The four current subject courses contain **837 lessons and 1,939 questions**. The first two account for 417 lessons and 1,098 questions. Foundry and data engineering are secondary comparisons for platform-wide patterns. Starter examples, single-feature demos, marketplace content and unrelated Git histories are excluded. Every item went through structural screening. The semantic review concentrated on the three .NET checkpoint papers, new material, automation-related Python topics and selected comparison items. Counts and model executions cannot certify the validity of every response.

Initial pool means non-lesson, non-experiment questions outside unseen reserved families. The diagnostic overlaps that pool. Actual selection also considers topic weights, scenario groups, prior encounters and required formats. Fixed Foundry items can be part of its pool. [ExamComposer](../../src/LearnForge.Core/Services/Assessment/ExamComposer.cs) and [PaperReservation](../../src/LearnForge.Core/Services/Assessment/PaperReservation.cs) govern this distinction.

## What a learner can guess

For a rule that always takes the longest answer, count one hit for a unique correct maximum, zero for a miss, and 1/k if the correct option shares the maximum with k−1 others. Do the same for minima and word counts. Use trimmed Unicode character counts and whitespace-separated words. The chance column averages 1 divided by the number of options for each item. These are expected accuracies over **single-choice items only**, independent of option position. They measure the entire stated bank or subset, with no sampling of attempts.

| Scope | Singles | Chance | Longest | Shortest | Most words |
|---|---:|---:|---:|---:|---:|
| .NET 1.8.1 | 245 | 25.0% | 36.3% | 20.7% | 34.3% |
| .NET 2.0.0 | 343 | 25.0% | 31.8% | 30.7% | 30.7% |
| .NET additions alone | 98 | 25.0% | 20.3% | **55.5%** | 21.6% |
| .NET inline | 65 | 25.0% | 34.5% | 20.9% | 29.7% |
| .NET initial pool | 224 | 25.0% | 32.3% | 31.3% | 31.3% |
| Diagnostic | 21 | 25.0% | 29.8% | 17.9% | 37.7% |
| Checkpoint 1 | 18 | 25.0% | 26.9% | 33.3% | 42.1% |
| Checkpoint 2 | 20 | 25.0% | 34.2% | 24.2% | 32.1% |
| Checkpoint 3 | 13 | 25.0% | 11.5% | **75.6%** | 13.5% |
| Python | 264 | 25.0% | 32.9% | 18.1% | 29.6% |
| Foundry | 310 | 25.3% | 25.9% | 24.2% | 28.0% |
| Data engineering | 157 | 25.0% | 36.5% | 22.0% | 31.5% |

All 398 old .NET question records survived unchanged. The added 233 include 98 singles. **50 of 98** have a uniquely shortest key. Across 2.0.0 there are 92 uniquely longest and 94 uniquely shortest keys. Combining generations conceals a reversal. On checkpoint 3 alone nine keys are uniquely shortest, one uniquely longest. Selecting shortest earns an expected 9.83 of the 13 eligible points versus 3.25 by chance. Another 17 questions remain. Passing the written paper requires 22.5/30. The shortcut alone does not demonstrate a passing score. Shortest by word count gives only 36.5% here, so visual width, wrapping and font choice matter. The estimate is exact for this character rule on this paper. It says little about an unseen future paper.

The reversal also appears outside the fixed papers. Among the 85 new singles outside checkpoint 3 the shortest rule scores 52.45%. Among the 207 retained singles outside checkpoints 1 and 2 the longest rule scores 37.36%. This matters for practice because the same habits can carry into the next paper. The split by release is an author diagnostic. It assumes knowledge of question provenance and is not a proposed learner strategy.

Other easy rules were less useful. On .NET, choosing the option with the most shared substantial prompt terms yields 17.0%, avoiding absolute language yields 25.7%, and preferring a qualified answer yields 26.2%. On Python those figures are 21.6%, 24.9% and 26.1%. A blanket ban on words like “only” would miss the main defect. Manual review found unrelated choices and examples containing the answer even when lengths were balanced.

Feedback became thinner too. **79 of 98** added singles have fewer than 15 words of explanation, against **1 of 245** retained singles. Treat the cut as a triage device. Sample a wrong answer and ask whether the explanation identifies the mistaken assumption and provides a counterexample. A concise trace can do that well. Adding filler to reach a minimum word count cannot.

| Other format | .NET | Python | Interpretation |
|---|---|---|---|
| Multiple selection | 25 items, longest set 32.0% vs 15.6% random | 32 items, shortest set 31.8% vs 16.3% random | Exact set match, uniform tie breaking. These small, exploratory comparisons need replication. |
| Dropdown | 146 blanks, longest 37.2% vs 32.7% chance | 3 blanks across two items | Check whether the reason simply paraphrases the result. Blank-level accuracy is different from whole-item success. |
| Matching and sequencing | 43 and 22 | 42 and 31 | Remove irrelevant spare options. Give explicit dependencies wherever more than one order could work. |
| Output and numeric | 107 and 12 | 62 and 25 | Check that the requested type, display format and executable result agree. A passing sample run cannot establish that every schedule produces the same result. |
| Test-case design | 7 | 3 | Increase these for senior decisions. Require distinguishing two plausible faulty implementations with minimal input sets. |

The current [grader](../../src/LearnForge.Core/Services/Assessment/Grader.cs) gives proportional credit on partial items. A random two-of-four response averages half a point despite only a one-in-six chance of a completely correct set. This affects 21 .NET and 31 Python multiple-selection items. Mastery counts fully correct responses. Show both views when interpreting results. The three .NET papers have 5, 5 and 7 partial items respectively. Do not change the pass mark until the impact of the revised items is measured.

### Why the existing controls pass

[ContentLinter](../../src/LearnForge.Core/Services/Content/ContentLinter.cs) LF201 checks a conspicuously *long* key, requiring at least 30% and ten extra characters over the distractor mean. LF202 checks unique extremes across the pack, only above 40% and with at least 20 eligible singles. A paper with 13 singles never gets that protection independently. The API shuffles choices in both [sessions](../../apps/api/Services/Attempts/AttemptService.cs) and [lessons](../../apps/api/Services/Attempts/InlineAnswerService.cs). Shuffling cannot mask differences in answer quality. Explanations referring to the “first” or “last” option can become misleading.

[DotnetCourseTests](../../tests/LearnForge.Tests/DotnetCourseTests.cs) protects question counts, composition, reservation, formats, practice floors and map validity. Its code test counts a non-null exhibit. It cannot tell if the exhibit prints a literal, shows the repaired SQL or is irrelevant. It also counts six refresher objectives per paper as “easier” without measuring difficulty. Checkpoint 3 has no knowledge-level labels at all. In 2.0.0, 288 questions lack these labels. Do not infer cognitive demand from their absence or assign labels mechanically.

## Where teaching thins out

Compare the original 32 senior objectives with the 11 newly taught ones. Exclude the diagnostic, refreshers, experiments and separate checkpoint lessons. For the word proxy, sum whitespace-separated tokens in block text, including code and callouts, excluding table cells, titles and nested diagrams. Treat this as an editing signal. Inspect the tasks themselves before judging instructional value.

| Measure | Earlier 32 | New 11 |
|---|---:|---:|
| Median guide tokens | 337 | 109 |
| Median in-depth tokens | 451.5 | 94 |
| Code blocks in guides / depth lessons | 85 / 85 | 9 / 0 |
| Embedded question blocks | 65 | 0 |
| Median lab introduction tokens | 170.5 | 52 |
| Practice with code | 131/325 | 42/112 |
| Topics with code in at least half of initial practice | 13/32 | 2/11 |

All 11 new lab introductions repeat the step-count summary under “What you build”. The external instructions do substantive work, but the learner cannot tell from the page what a successful implementation delivers. The 11 depth lessons budget 219 minutes in total. Use that time for broken and corrected artifacts, a prediction, a worked counterexample and an independent change. For example, the pipelines lesson describes sharding and caching. Give learners a timing log, two workers and a slow setup penalty. Make them calculate a schedule, then reconcile a missing shard against the expected test manifest.

The early practice pools carry more evidence. Weeks 1–3 have 19/30, 32/50 and 26/51 items with a code exhibit. Weeks 4–6 have 20/52, 20/60 and 18/60. Delivery has 15/74. Systems and panel practice has 23/60. Pact has **0/10** despite a strong consumer/provider lab. Use real changes to agreements, build logs, review diffs and decision tables where these teach more than a C# snippet.

The four refreshers are described as skippable but lack `optional: true`. The diagnostic remains a separate objective. Reconcile the [goal rules](../assessment.md) with what “skip” promises. A strong diagnostic already supplies evidence on linked topics. Verify both a waiver and a weak result at the course finish screen before changing prerequisites. The diagnostic lesson still introduces about 46 hours and the brief's calendar stops at week six. The 2.0.0 route totals 4,965 lesson minutes + 100 experiment minutes + 45 diagnostic minutes = 85 h 10 min, or 80 h 10 min without the four refreshers. The extra 15 minutes of practice per refresher brings the guided maximum to 86 h 10 min. [StudyTime](../../src/LearnForge.Core/Domain/Learning/StudyTime.cs) instead estimates 6,094 minutes (101 h 34 min) including bank practice and the already embedded written papers. Label guided, all-bank and review time separately and count written papers once.

### What the earlier reviews got right

| Previous proposal | Verified state and next decision |
|---|---|
| Open six planned areas, add project stories and delivery metrics | All open. SQL, doubles and in-process API also exist. Improve the 11 lesson sequences before adding more headings. |
| Ten families, result plus reason, more demonstrations | All 43 senior topics have at least ten initial families and a two-slot reason item. Only 15 reach half code. Three embedded predictions exist. Prioritize prediction quality over counts. |
| Step layouts and a dark palette | Present in the active design. The course tests pass. Add step-by-step traces for task ownership, provider verification and missing shards. |
| Distinguish test platforms, guard shared login, clarify GraphQL status, reconcile lab summaries | Examples and questions cover the platform and token distinctions. GraphQL now has a media-type table and validation item. The five previously highlighted summaries align with current lab step counts. Retain them. |
| Correct runner semantics | Qualify the xUnit lesson and card with the configured mode. Collection scheduling and all-test scheduling differ. [xUnit parallelism](https://xunit.net/docs/running-tests-in-parallel). Show an awaited assertion in `async-faults-inline-assert-throws` and run a missing-await mutation against the pinned NUnit 5 kit. [NUnit2059](https://docs.nunit.org/articles/nunit-analyzers/NUnit2059.html). |
| Add 14 C# and six runner topics | Group related mechanics into the six focused extensions in the backlog. Promote an extension to a full stop when learners repeatedly fail the independent task. |

## What the practical exams actually measure

Each exam has three tasks in 45 minutes. Keep one result per task and report whether the learner needed scaffolding. The existing instructions often prescribe the algorithm. For a second form supply inputs, constraints and observable failure conditions. Require the learner to decide the mechanism before seeing hints.

| Practical | Strong evidence today | Proposed alternate task with a changed constraint |
|---|---|---|
| [Checkpoint 1](../../labs/dotnet/exams/checkpoint-1/exam.json) | 13 steps over run summaries, bounded waits and nightly repairs connect parsing, timing and resource ownership. | A report is a single-use stream. Its last line is truncated, and cancellation arrives between reads. Preserve committed output, identify the bad record and release the handle. Require a failing regression case before the patch. |
| [Checkpoint 2](../../labs/dotnet/exams/checkpoint-2/exam.json) | 12 steps over tests, provider state and order repair combine assertion quality with side effects. | The provider accepts a purchase and loses the response. A new optional field appears and an older consumer is still deployed. Show one business effect, a replay decision and compatibility evidence for each active consumer. |
| [Checkpoint 3](../../labs/dotnet/exams/checkpoint-3/exam.json) | 12 steps cover waits, DI lifetime, review and metrics. The page task uses a simulator and its instructions give the deadline algorithm. | Present a trace of two users, a disappearing row and an absent shard. Require a focused reproduction, changed assertion and go/no-go memo. Run the existing real browser exercise separately before claiming browser proficiency. |

Two grading issues deserve explicit regression tests. [Project stories](../../labs/dotnet/labs/project-stories/solution/Evidence.cs) rejects any unequal sample sizes and accepts matching run counts and environment names as sufficient. Comparing 5/100 and 8/200 is meaningful under the same measurement design, with different uncertainty. Comparing 100 first attempts with 100 post-retry outcomes is misleading. Add metric definition, population, window and retry policy. In Python, [pricing](../../labs/python/labs/testing/check.py) treats every nonzero mutant run as detection. The [web exercise](../../labs/python/labs/testing-web-apps/check.py) already expects a test-failure exit and checks reversed order. Require the intended assertion to fail, reject a collection error as invalid evidence and keep the passing reference run.

## Verification and release risk

| Local check | Observation | Consequence |
|---|---|---|
| Filtered LearnForge course tests | 12 passed | Structural promises hold for this checkout. |
| `LAB_VERIFY_MONGO=1 ./lab verify-course` | 555 checks, including 9 expected compiler errors, zero problems, 11 fragments skipped | Preserve skips as unverified. Three more provider checks ran than in the default invocation. |
| `./lab verify` in the working kit | 47 teaching labs, 9 practical tasks, all 56 verified. 371 + 37 steps and 534 + 43 planted mistakes | Strong automated feedback. There are 43 challenges, 20 memory steps and 92 prompts for reasons in the teaching labs. A planted mistake checks the grader, not learner performance. |
| Class-map Git archive, using the local matching runner binaries | `ai-in-testing` fails step 7. `reporting` passes without the shard fixture branch. | **Release blocker.** The checkout includes files absent from the archive. |
| Python 3.14.7 on macOS with pinned dependencies | 67/67 labs passed in default mode. 261/263 examples and keys passed, including all 62 code-output keys | The dictionary example expects older exception wording. The path example expects `/etc/passwd` where macOS resolves `/private/etc/passwd`. Compare exception class and path containment. Optional external PostgreSQL, Docker and cluster lanes were not enabled for Python. |

[Git ignores data directories](../../.gitignore#L6). The [AI check](../../labs/dotnet/labs/ai-in-testing/check.cs#L193) requires `solution/data/ai-tests.json`. The [reporting check](../../labs/dotnet/labs/reporting/check.cs#L87) conditionally loads four TRX files. A server log fixture is absent too. Move only reviewed synthetic fixtures into a tracked `fixtures` directory or narrowly allowlist them, update references, require a manifest, and fail on absence. Check both labs in an archive without ignored files. Keep actual learner files ignored.

## Release sequence

1. **Before another scored run**, fix the packaging gap, incorrect response contracts and nondeterministic examples. Provide a short errata note with affected IDs. Reassess affected evidence with fresh tasks. Keep prior attempt records intact.
2. **Rebuild checkpoint 3 first**, then fix the particular flaws on papers 1 and 2. Test alternate forms for mechanism overlap with practice. Keep the three existing result categories independent.
3. **Use existing study time better.** Replace the 11 generic introductions, add 22 embedded decisions and 11 worked failures. Complete the shared release exercise before extending topic count.
4. **Pilot the additional A3 paths** in the backlog with a blind practical task and oral follow-up. Expand only where failures point to a missing skill. The proposed hours and review thresholds are design estimates.
5. **Preserve progress deliberately.** Bump the course version for edits. Keep IDs for copy corrections. Review substantive replacements against stable family history and reserve related variants together. If an old item is invalid, retain its audit history and use a new assessment identity for new evidence. Check [mastery](../../src/LearnForge.Core/Domain/Mastery/MasteryEvaluator.cs) before migration.

## Reproduce the review

Run at the repository root with Python 3.10+ and a new output filename. No packages are needed for the audit tool. It reads compiled subject JSON, writes no course data and omits stems, choices and answer text. Keep the report for authors because flags can still reveal patterns.

```sh
git show 317470e:packs/dotnet-test-automation.json > /tmp/learnforge-181.json
python3 scripts/audit_course_questions.py --baseline /tmp/learnforge-181.json --html output/assessment-review-local.html
python3 -m unittest discover -s scripts/tests -p 'test_course_audit.py'
```

Open **Pool or paper → checkpoint-3**, then reset and choose **Change from baseline → new**. The flag dropdown selects on known outcomes, so reset it before evaluating any shortcut. Use the lesson coverage view for primary-topic pool counts and linked lesson minutes. The companion plans contain the semantic decisions that static checks cannot make.
