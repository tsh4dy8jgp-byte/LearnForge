# .NET test automation: subject brief

Source: [`packs/dotnet-test-automation.json`](../../packs/dotnet-test-automation.json), version 2.0.0. Map: [`packs/dotnet-test-automation.design.json`](../../packs/dotnet-test-automation.design.json). Labs: [`labs/dotnet`](../../labs/dotnet/README.md).

All 52 stops on the map are open: the diagnostic, four optional refreshers, 43 senior stops and four measured cross-check experiments, with three checkpoints and zero remaining planned placeholders.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Explain, write and defend test automation code at senior level |
| Starting point | An experienced test automation engineer whose C# is rusty |
| Time | 85 h 10 min total (80 h 10 min core including the diagnostic, four cross-checks and three checkpoints, plus up to 5 h across the four optional refreshers) |
| Goal type | Mastery: a stop is finished by answering practice questions, not by reading (`reviewAfterDays: 35`) |
| After each topic | Write it without help, find the fault in a broken version, defend the trade-off aloud |
| Target | .NET 10 and C# 14 |

## Hours

| Stop | Guide | In depth | Lab | Total |
| --- | --- | --- | --- | --- |
| Diagnostic: setup 20, questions 45 | | | | 65 min |
| C# language (refresher) | 40 |  | 35 | 75 min |
| Objects and collections (refresher) | 40 |  | 35 | 75 min |
| Test runner basics (refresher, week 5) | 40 |  | 35 | 75 min |
| API testing basics (refresher, week 6) | 40 |  | 35 | 75 min |
| Types and memory | 30 | 25 | 50 | 105 min |
| Generics and LINQ | 30 | 25 | 55 | 110 min |
| Errors, files and configuration | 35 | 25 | 55 | 115 min |
| Delegates | 23 | 15 | 55 | 93 min |
| Events | 20 | 15 | 45 | 80 min |
| Tuples and records | 18 | 15 | 50 | 83 min |
| Read-only collections | 15 | 15 | 42 | 72 min |
| Project: test logger | 15 | 15 | 75 | 105 min |
| Reflection | 20 | 18 | 45 | 83 min |
| Custom attributes | 18 | 18 | 60 | 96 min |
| Streams | 25 | 18 | 65 | 108 min |
| Async and await | 26 | 18 | 58 | 102 min |
| Async faults | 24 | 20 | 65 | 109 min |
| Test data with EF Core | 22 | 24 | 55 | 101 min |
| A document database | 20 | 18 | 45 | 83 min |
| Class libraries and NuGet | 18 | 18 | 35 | 71 min |
| Cultures and formatting | 19 | 17 | 30 | 66 min |
| NUnit in depth | 20 | 20 | 50 | 90 min |
| Extending NUnit | 20 | 20 | 55 | 95 min |
| Custom assertions | 18 | 20 | 50 | 88 min |
| xUnit, and migration | 20 | 20 | 55 | 95 min |
| Parallel runs | 15 | 15 | 40 | 70 min |
| REST and files over HTTP | 18 | 17 | 50 | 85 min |
| GraphQL | 15 | 12 | 35 | 62 min |
| Resilience | 20 | 20 | 60 | 100 min |
| Stubs with WireMock.Net | 15 | 15 | 45 | 75 min |
| Contract tests with Pact | 25 | 25 | 75 | 125 min |
| A safe retry (5 guide, 25 experiment) | 30 |  |  | 30 min |
| Waits that belong in the framework | 20 | 20 | 50 | 90 min |
| Review test code | 25 | 35 | 60 | 120 min |
| Delivery, Git and hotfixes | 25 | 35 | 60 | 120 min |
| A suite that people trust | 12 | 13 | 35 | 60 min |
| Estimate and defend a strategy | 20 | 30 | 40 | 90 min |
| Web UI | 25 | 25 | 120 | 170 min |
| Framework architecture | 22 | 22 | 100 | 144 min |
| Traffic capture | 18 | 18 | 60 | 96 min |
| Pipelines | 20 | 20 | 90 | 130 min |
| Reporting | 18 | 18 | 75 | 111 min |
| AI in testing | 20 | 20 | 90 | 130 min |
| SQL for testers | 20 | 20 | 75 | 115 min |
| A safe data seed (5 guide, 25 experiment) | 30 |  |  | 30 min |
| Test doubles with a library | 18 | 18 | 60 | 96 min |
| A safe parallel suite (5 guide, 25 experiment) | 30 |  |  | 30 min |
| In-process API tests | 20 | 20 | 90 | 130 min |
| A safe contract release (5 guide, 25 experiment) | 30 |  |  | 30 min |
| Delivery metrics | 18 | 18 | 60 | 96 min |
| Project stories | 20 | 20 | 90 | 130 min |
| Checkpoint 1: written 50, practical 45, spoken 15 | | | | 110 min |
| Checkpoint 2: written 50, practical 45, spoken 15 | | | | 110 min |
| Checkpoint 3: written 50, practical 45, spoken 15 | | | | 110 min |

Allow 15 minutes of practice on top of each refresher, bringing it to 90 minutes. For the core stops, use a few practice questions and an oral defence within the study blocks. Completing the entire question bank and revisiting every flashcard takes additional time. These are estimates, pending a timed learner pilot.

| Week in 2027 | Main work | Core time | Optional |
| --- | --- | --- | --- |
| 4–10 Jan | Setup, diagnostic, types, LINQ, configuration | 6 h 35 min | 3 h |
| 11–17 Jan | Delegates through the logger project | 7 h 13 min | |
| 18–24 Jan | Reflection through async faults | 8 h 18 min | |
| 25–31 Jan | Data, packages, cultures and checkpoint 1 | 7 h 11 min | |
| 1–7 Feb | Runners, migration and shared state | 7 h 18 min | 1 h 30 min |
| 8–14 Feb | HTTP, resilience, contracts, cross-check and checkpoint 2 | 9 h 47 min | 1 h 30 min |

The totals include an hour each for extra work on delegates, attributes, streams and async in January. The 125 minutes for Pact include 30 minutes on the consumer and provider roles. Week 6 is heavy. To stay inside the calendar, reserve the final weekend for the two checkpoint papers and the oral review. If a refresher is waived, use that slot to bring the HTTP and GraphQL guides forward.

## Where to spend a second attempt

The previous edition covered the topic names. The largest gaps appeared when an answer could be right for the wrong reason, when a declaration compiled without its behaviour being exercised, or when a failure looked like a successful test. Version 2.0.0 preserves all prior v1.8.1 objective, lesson, question, family, blueprint, deck and flashcard note IDs. All 52 stops are open, including the diagnostic and four cross-check experiments. There are 145 lessons, 631 questions, 4 multi-question case scenarios and 398 flashcard notes across 9 decks (`mastery.reviewAfterDays: 35`).

| Observed difficulty | Repeat this experiment | Evidence for a spoken answer |
| --- | --- | --- |
| A green last delegate hides an earlier veto | Trace a multicast Func, insert a throwing check, then collect each outcome in invocation order | Distinguish calls made, values retained and the first fault. Carry the distinction into the event logger. |
| Assuming equal records are independent | Compare identity, equality and mutation for a class, record and record struct. Mutate a list behind a view and a snapshot. | Explain what the assignment copies and which nested data still has aliases. |
| Treating every file failure as optional | Rebuild the generic fallback loader. Fail it with a missing file and with an unreadable one. | Name the one exception the caller agreed to recover from. |
| Metadata appears to run by itself | Inspect a method, read its attributes, count constructor calls and change a run through NUnit | Locate the reader and explain who acts on the metadata. |
| An empty attachment has several causes | Repair buffering, an advanced cursor and premature disposal independently | Predict length, next read and ownership at each boundary. |
| Seeing only one failed task | Start both calls, await the join, inspect every fault and separately test cancellation. Find an async void helper during review. | Identify the task the runner owns and what it can actually observe. |
| A passing test hides a data error | Compare EF InMemory and SQLite enforcement. Parse the same decimal under two cultures and reject invalid timeout input. | Separate a database constraint from an object check, and a valid parse from the intended number. |
| Migration changes fixture lifetimes | Move setup and disposal, run two test instances, then share only the expensive resource | Explain the isolation boundary and why serialising a shared driver is temporary. |
| A client timeout hides a committed write | Count orders and attempts, reuse a key, open a breaker, then vary retry, timeout and replay choices | Explain which component prevents duplication and which limits pressure. |
| A healthy provider breaks a client | Generate a Pact as the consumer and verify a compatible addition and an incompatible change | Distinguish a consumer obligation from business correctness. |
| Release advice lacks evidence | Put waits in a wrapper, rank review faults, break generated tests, inspect the hotfix ancestry and classify every failure | Give the numerator, denominator, release condition and owner of the remaining risk. |
| A single estimate looks precise | Turn ten observations into a range, vary the work mix and defend omitted coverage | State fixed effort, uncertainty, basic access checks and the observation that would change the plan. |

Version 2.0.0 opens the complete second half with local labs: browser automation with Playwright (`web-ui`), framework architecture and DI scopes, traffic capture and HAR sanitization, CI pipelines, failure-clustered reporting, AI-assisted test review, SQL for testers, test doubles with NSubstitute, in-process API testing with `WebApplicationFactory`, delivery metrics, and technical project storytelling. Three additional 27-combination cross-check experiments (`safe-seeding`, `safe-parallel-suite`, `safe-contract-release`) and a third reserved 30-question checkpoint (`checkpoint-3`) close the curriculum.

## Assumptions

- The course is in English, and the learner has an editor with C# support.
- Plan both week 1 refreshers unless the diagnostic shows at least four of five correct in each relevant group. With three, read the summary and try the final steps. Below three, do the full lab. The five questions in each group use separate families.
- **All four refreshers are in the first part**, although two belong to weeks 5 and 6. The diagnostic in week 1 asks about all of them.
- **The diagnostic is a stop of its own.** Its 30 questions count for their real topic first and for this stop second. A blueprint that draws only on this stop therefore always gives the same 30 questions. After a bad result the stop stays open until the missed questions are answered in practice. It blocks no other stop.
- **Refreshers depend on each other** on the map, because a line needs an order. No senior stop depends on a refresher. The lessons name them in a list "You should already know".
- **Levels stay apart.** A question for a refresher never counts for a senior stop. A test of the repository checks this.
- "Defend it" flashcards have the tag `defend-it`, so they can be exported or searched as a group. Each back has an answer, a reason and a trade-off.
- **A right result needs a reason.** Each senior stop has one question that asks for both. The labs ask why a step works, and `lab defend` supports offline oral-defence self-scoring (0–3). The language, EF Core, resilience, WireMock, GraphQL and framework-wait labs end with a method or helper written from an empty file (`Memory.cs`). The sentences stay on the learner's computer, and nobody grades them.
- **Common mistakes are in the material on purpose**: as tempting options, and as planted faults in the labs.
- **Each checkpoint hangs on a stop**: checkpoint 1 on Cultures and formatting, checkpoint 2 on Contract tests with Pact, and checkpoint 3 on Project stories. Their questions count for the stop that each one tests.
- **Each checkpoint reserves its 30 questions** with `reserveFixedPapers`. The 50-minute paper passes at 22.5 points out of 30 (75%). Partial credit makes this different from rounding up to 23. Six questions target refresher objectives. The papers contain 19, 16 and 18 questions with code respectively.
- **Checkpoint 2 has 20 questions from weeks 5 and 6**, easier ones included, and 10 from weeks 1 to 4. More than a third ask for a cause or a trade-off.
- **Four cross-check stops stand on their own** (`safe-retry`, `safe-seeding`, `safe-parallel-suite`, `safe-contract-release`) without practice questions, because each 27-combination experiment covers three skills together.
- **Polly 8 is taught with its own words**, pipelines and strategies. The course says once that older code calls them policies.
- **Estimates and strategy are not graded.** The lab checks the arithmetic and the lists. For the rest there is a model answer with a scoring guide.
- **The Git lab checks the resulting history.** It builds a temporary repository with a production tag and unfinished commits, isolated from the learner’s Git settings.
- **Waits and Web UI are separated cleanly.** `framework-waits` uses a small page on a clock that the check moves. `web-ui` drives Playwright against a local `127.0.0.1` Kestrel server using an installed Chrome or Edge binary and reports `skip` cleanly when no browser is present.
- **"Unseen" tasks are a matter of trust.** The practical tasks are in the public repository.

## Three results, no total

A checkpoint has a written part, scored by LearnForge, a practical part, scored by the lab kit, and a spoken part, scored by a person with a guide from 0 to 3. They measure different things. The course never adds them up.

## Why the labs are outside the app

LearnForge does not run learner code, and this course does not change that. The labs run on the learner's computer, in their own editor. Lab results do not count towards mastery, and nobody checks that a learner did a lab.

The kit compiles the learner's files in memory and runs each step in a process with a time limit. That protects against endless loops. It is not a security sandbox.

## Versions

| Package | Version | Used in |
| --- | --- | --- |
| NUnit | 5.1.0 | Labs and lessons |
| NUnit3TestAdapter | 6.4.0 | Projects in the learner's folder |
| Microsoft.NET.Test.Sdk | 18.13.0 | Projects in the learner's folder |
| Shouldly | 4.3.0 | Available in the labs |
| Microsoft.EntityFrameworkCore.Sqlite and .InMemory | 10.0.16 | Labs and lessons. InMemory only to show what it cannot find |
| MongoDB.Driver | 3.14.2 | Labs and lessons |
| Testcontainers.MongoDb | 4.17.0 | Live container example in the author checks |
| xunit.v3.assert, .extensibility.core and .runner.inproc.console | 4.0.4 | Labs and lessons. The kit runs xUnit tests in its own process |
| Polly | 8.9.1 | Labs, lessons and the cross-check |
| WireMock.Net | 2.39.0 | Labs and lessons |
| PactNet | 5.1.0 | Labs and lessons, with files and without a broker |
| RestSharp | 114.1.0 | Lesson sample exercised by a local probe |
| Microsoft.Extensions.TimeProvider.Testing | 11.1.0 | Checks that need no real time |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.16 | In-process ASP.NET Core API tests and labs |
| Microsoft.Extensions.Http.Resilience | 10.11.1 | HTTP resilience handler examples and checks |
| Microsoft.Playwright | 1.66.1 | Web UI lab using system Chrome/Edge |
| NSubstitute | 5.3.0 | Test doubles lab and lessons |
| MongoDB image | 8.0 | MongoDB lab |
| Microsoft.CodeAnalysis.CSharp | 5.13.0 | The lab kit |

The kit pins NuGet dependencies in [Directory.Packages.props](../../labs/dotnet/Directory.Packages.props). Package listings checked on 2027-01-02 support the selected pins for [NUnit](https://www.nuget.org/packages/NUnit/5.1.0), [xunit.v3](https://www.nuget.org/packages/xunit.v3/4.0.4), [Polly](https://www.nuget.org/packages/Polly/8.9.1), [WireMock.Net](https://www.nuget.org/packages/WireMock.Net/2.39.0), [PactNet](https://www.nuget.org/packages/PactNet/5.1.0), [RestSharp](https://www.nuget.org/packages/RestSharp/114.1.0), [MongoDB.Driver](https://www.nuget.org/packages/MongoDB.Driver/3.14.2), [Testcontainers](https://www.nuget.org/packages/Testcontainers/4.17.0), [EF Core SQLite](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Sqlite/10.0.16), [Microsoft.AspNetCore.Mvc.Testing](https://www.nuget.org/packages/Microsoft.AspNetCore.Mvc.Testing/10.0.16), [Microsoft.Extensions.Http.Resilience](https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience/10.11.1), [Microsoft.Playwright](https://www.nuget.org/packages/Microsoft.Playwright/1.66.1) and [NSubstitute](https://www.nuget.org/packages/NSubstitute/5.3.0). Keep EF Core on the 10 line for this target. The assertion exercises use Shouldly and avoid a commercial Fluent Assertions 8 dependency.

## Checks and limits

Verified on macOS with .NET SDK 10.0.400 on 2027-01-02 for the 2.0.0 pack.

- `make check-content` included strict lint (`0 quality warnings` for `dotnet-test-automation@2.0.0`) and the network design check (`revision 5`). The repository .NET tests (`472/472`), web tests (`180/180`) and production web build all passed.
- In `labs/dotnet`, `dotnet test Labs.slnx -c Release` covers the checker, compilation, timeouts, child processes, skipped steps, file preservation, local page access, session tokens, `lab defend` and interactive example outputs.
- `./lab verify` checked 47 labs (371 steps) and nine practical tasks across three exams (37 steps). Solutions passed, starters failed and all 577 planted mistakes produced their intended feedback. The `web-ui` lab ran against a real local Chrome browser. The Git lab used disposable repositories.
- `./lab verify-course` completed 552 checks with zero problems (9 expected compiler errors and 14 Docker-dependent MongoDB/Testcontainers probes skipped unless `LAB_VERIFY_MONGO=1` is set). The checks include all output questions, walk cases, annotated examples and 108 combinations across four 27-combination cross-check experiments (`safe-retry`, `safe-seeding`, `safe-parallel-suite`, `safe-contract-release`). Declarations have executable probes. Pact and Testcontainers checks compare the measured result separately from variable service logs.
- The Git lesson and log question ran against a separate tagged repository. The project and central versions examples restored from NuGet.org, restored again in locked mode and packed Shop.TestKit 1.2.0. NuGet listed both mapped feeds. The example company endpoint was never contacted. Five verifier tests ran with the lesson’s runsettings.
- A scripted run completed Delegates through both the CLI and the local page in headless Chromium. The browser used keyboard input, including hints, cancelling reset and comparing a reason. File edits happened outside the browser.

This run did not test the Windows and Linux launchers locally. The CI matrix covers all three platforms and opts into the Docker lesson probes on Linux. Earlier Windows results (444 planted mistakes) belong to the earlier edition. The first CI runs exposed platform and timing dependencies. In particular, the event exercise now queues two matching callbacks deterministically. MongoDB steps report skips on hosted machines without a container runtime. The current checks do not include a screen reader session, a human panel, a real Pact broker, a production GraphQL server or a timed learner pilot. Waits use a controlled clock. The browser smoke test exercises the lab page, separate from the planned browser automation topic.

## Sources

Official documentation first. Each page was opened on the date shown.

| Source | Checked |
| --- | --- |
| [C# language reference](https://learn.microsoft.com/dotnet/csharp/language-reference/) | 2027-01-02 |
| [Structure types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/struct) | 2027-01-02 |
| [Boxing and unboxing](https://learn.microsoft.com/dotnet/csharp/programming-guide/types/boxing-and-unboxing) | 2027-01-02 |
| [Constraints on type parameters](https://learn.microsoft.com/dotnet/csharp/programming-guide/generics/constraints-on-type-parameters) | 2027-01-02 |
| [Language Integrated Query (LINQ)](https://learn.microsoft.com/dotnet/csharp/linq/) | 2027-01-02 |
| [Best practices for exceptions](https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions) | 2027-01-02 |
| [Implement a Dispose method](https://learn.microsoft.com/dotnet/standard/garbage-collection/implementing-dispose) | 2027-01-02 |
| [Configuration in .NET](https://learn.microsoft.com/dotnet/core/extensions/configuration) | 2027-01-02 |
| [Configure unit tests by using a .runsettings file](https://learn.microsoft.com/visualstudio/test/configure-unit-tests-by-using-a-dot-runsettings-file) | 2027-01-02 |
| [Delegates and lambdas](https://learn.microsoft.com/dotnet/standard/delegates-lambdas) | 2027-01-02 |
| [Events](https://learn.microsoft.com/dotnet/csharp/programming-guide/events/) | 2027-01-02 |
| [Tuple types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/value-tuples) | 2027-01-02 |
| [Records](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/record) | 2027-01-02 |
| [System.Collections.Immutable](https://learn.microsoft.com/dotnet/api/system.collections.immutable) | 2027-01-02 |
| [How to deserialize JSON in C#](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/deserialization) | 2027-01-02 |
| [Make HTTP requests with the HttpClient class](https://learn.microsoft.com/dotnet/fundamentals/networking/http/httpclient) | 2027-01-02 |
| [dotnet test command](https://learn.microsoft.com/dotnet/core/tools/dotnet-test) | 2027-01-02 |
| [NUnit documentation](https://docs.nunit.org/) | 2027-01-02 |
| [Reflection in .NET](https://learn.microsoft.com/dotnet/fundamentals/reflection/reflection) | 2027-01-02 |
| [Create custom attributes](https://learn.microsoft.com/dotnet/csharp/advanced-topics/reflection-and-attributes/creating-custom-attributes) | 2027-01-02 |
| [File and stream I/O](https://learn.microsoft.com/dotnet/standard/io/) | 2027-01-02 |
| [Asynchronous programming with async and await](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/) | 2027-01-02 |
| [Cancellation in managed threads](https://learn.microsoft.com/dotnet/standard/threading/cancellation-in-managed-threads) | 2027-01-02 |
| [Testing applications that use EF Core](https://learn.microsoft.com/ef/core/testing/) | 2027-01-02 |
| [MongoDB C# driver](https://www.mongodb.com/docs/drivers/csharp/current/) | 2027-01-02 |
| [Testcontainers for .NET](https://dotnet.testcontainers.org/) | 2027-01-02 |
| [NuGet package source mapping](https://learn.microsoft.com/nuget/consume-packages/package-source-mapping) | 2027-01-02 |
| [NuGet central package management](https://learn.microsoft.com/nuget/consume-packages/central-package-management) | 2027-01-02 |
| [Semantic Versioning 2.0.0](https://semver.org/) | 2027-01-02 |
| [Globalization in .NET](https://learn.microsoft.com/dotnet/core/extensions/globalization) | 2027-01-02 |
| [NUnit: extending NUnit](https://docs.nunit.org/articles/nunit/extending-nunit/Framework-Extensibility.html) | 2027-01-02 |
| [xUnit.net documentation](https://xunit.net/docs/getting-started/v3/getting-started) | 2027-01-02 |
| [xUnit.net: running tests in parallel](https://xunit.net/docs/running-tests-in-parallel) | 2027-01-02 |
| [Polly documentation](https://www.pollydocs.org/) | 2027-01-02 |
| [Build resilient HTTP apps](https://learn.microsoft.com/dotnet/core/resilience/http-resilience) | 2027-01-02 |
| [GraphQL: serving over HTTP](https://graphql.org/learn/serving-over-http/) | 2027-01-02 |
| [WireMock.Net documentation](https://wiremock.org/dotnet/) | 2027-01-02 |
| [Pact documentation](https://docs.pact.io/) | 2027-01-02 |
| [PactNet](https://github.com/pact-foundation/pact-net) | 2027-01-02 |
| [RestSharp documentation](https://restsharp.dev/) | 2027-01-02 |
| [Shouldly documentation](https://docs.shouldly.org/) | 2027-01-02 |
| [Selenium: waiting strategies](https://www.selenium.dev/documentation/webdriver/waits/) | 2027-01-02 |
| [Playwright for .NET: auto-waiting](https://playwright.dev/dotnet/docs/actionability) | 2027-01-02 |
| [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) | 2027-01-02 |
| [Pro Git](https://git-scm.com/book/en/v2) | 2027-01-02 |
| [git revert](https://git-scm.com/docs/git-revert) | 2027-01-02 |
| [Continuous delivery](https://martinfowler.com/bliki/ContinuousDelivery.html) | 2027-01-02 |
| [OWASP Top 10](https://owasp.org/Top10/) | 2027-01-02 |
| [HTTP Semantics, RFC 9110](https://www.rfc-editor.org/rfc/rfc9110) | 2027-01-02 |
| [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests) | 2027-01-02 |
| [Microsoft.Testing.Platform overview](https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-intro) | 2027-01-02 |
| [NSubstitute documentation](https://nsubstitute.github.io/) | 2027-01-02 |
