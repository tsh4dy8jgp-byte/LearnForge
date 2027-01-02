# .NET test automation: subject brief

Source: [`packs/dotnet-test-automation.json`](../../packs/dotnet-test-automation.json), version 1.4.0. Map: [`packs/dotnet-test-automation.design.json`](../../packs/dotnet-test-automation.design.json). Labs: [`labs/dotnet`](../../labs/dotnet/README.md).

The first half is ready: six weeks, all refreshers, the diagnostic and two checkpoints. Five stops of the second half are open too: waits, code review, delivery and Git, a trusted suite, and strategy. The map shows the rest as planned.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Explain, write and defend test automation code at senior level |
| Starting point | An experienced test automation engineer whose C# is rusty |
| Time | About 46 hours in six weeks: 7 hours a week, and about four more, and up to 6 hours of refreshers that can be skipped. The five open stops of the second half take about 8 hours more |
| Goal type | Mastery: a stop is finished by answering practice questions, not by reading |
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
| A safe retry | 30 |  |  | 30 min |
| Waits that belong in the framework | 20 | 20 | 50 | 90 min |
| Review test code | 25 | 25 | 60 | 110 min |
| Delivery, Git and hotfixes | 25 | 25 | 60 | 110 min |
| A suite that people trust | 12 | 13 | 35 | 60 min |
| Estimate and defend a strategy | 20 | 45 | 40 | 105 min |
| Checkpoint 1: written 50, practical 45, spoken 15 | | | | 110 min |
| Checkpoint 2: written 50, practical 45, spoken 15 | | | | 110 min |

Each refresher leaves 15 minutes for practice. Week 1 takes 6 h 55 min. Week 2 takes 7 h 13 min. Week 3 takes 8 h 18 min. Week 4 takes 7 h 11 min. Week 5 takes 7 h 18 min. Week 6 takes 9 h 47 min. The five stops of the second half take 7 h 55 min. Exams are included, practice questions and flashcards are not. The six weeks have about 47 hours: seven a week, and about five more, mainly for delegates, async code, attributes, streams and contract tests. Week 6 is the longest. Leave its checkpoint for the weekend after it, if you need to. These are estimates from the size of the tasks. No learner has measured them.

## Assumptions

Nobody confirmed these:

- The course is in English, and the learner has an editor with C# support.
- **All four refreshers are in the first part**, although two belong to weeks 5 and 6. The diagnostic in week 1 asks about all of them.
- **The diagnostic is a stop of its own.** Its 30 questions count for their real topic first and for this stop second. A blueprint that draws only on this stop therefore always gives the same 30 questions. After a bad result the stop stays open until the missed questions are answered in practice. It blocks no other stop.
- **Refreshers depend on each other** on the map, because a line needs an order. No senior stop depends on a refresher. The lessons name them in a list "You should already know".
- **Levels stay apart.** A question for a refresher never counts for a senior stop. A test of the repository checks this.
- "Defend it" flashcards have the tag `defend-it`, so they can be exported or searched as a group. Each back has an answer, a reason and a trade-off.
- **A right result needs a reason.** Each senior stop has one question that asks for both. The labs ask why a step works, and the language labs end with a method from an empty file. The sentences stay on the learner's computer, and nobody grades them.
- **Common mistakes are in the material on purpose**: as tempting options, and as planted faults in the labs.
- **Each checkpoint hangs on a stop**: checkpoint 1 on Cultures and formatting, and checkpoint 2 on Contract tests with Pact. Their questions count for the stop that each one tests.
- **A checkpoint has 30 fixed questions and passes with 23**, because 75% of 30 is 22.5. Its six easier questions count for refreshers only.
- **Checkpoint 2 has 20 questions from weeks 5 and 6**, easier ones included, and 10 from weeks 1 to 4. More than a third ask for a cause or a trade-off.
- **The cross-check is a stop of its own** without practice questions, because its one question covers three skills.
- **Polly 8 is taught with its own words**, pipelines and strategies. The course says once that older code calls them policies.
- **Estimates and strategy are not graded.** The lab checks the arithmetic and the lists. For the rest there is a model answer with a scoring guide.
- **The Git lab checks the history, not the commands.** It builds a repository in a temporary folder, without the settings of the learner.
- **Waits are taught without a browser.** The lab has a small page on a clock that the check moves. Real browsers belong to the planned stop Web UI.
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
| Testcontainers.MongoDb | 4.17.0 | One lesson sample, which is compiled and not run |
| xunit.v3.assert, .extensibility.core and .runner.inproc.console | 4.0.4 | Labs and lessons. The kit runs xUnit tests in its own process |
| Polly | 8.9.1 | Labs, lessons and the cross-check |
| WireMock.Net | 2.39.0 | Labs and lessons |
| PactNet | 5.1.0 | Labs and lessons, with files and without a broker |
| RestSharp | 114.1.0 | One lesson sample, which is compiled and not run |
| Microsoft.Extensions.TimeProvider.Testing | 11.1.0 | Checks that need no real time |
| MongoDB image | 8.0 | MongoDB lab |
| Microsoft.CodeAnalysis.CSharp | 5.13.0 | The lab kit |

All were the latest stable versions on nuget.org on 2027-01-02. They are pinned only in `labs/dotnet/Directory.Packages.props`. FluentAssertions 8 and later needs a paid licence for commercial use, so the course names Shouldly and AwesomeAssertions instead.

## Checks and limits

What was run on 2027-01-02, on Windows 11 with the .NET SDK 10.0.405:

- `lab verify`: all 36 labs and 6 exam tasks. Each model solution passes, each starter fails, and each of the 444 planted mistakes gives its message. The MongoDB lab ran against MongoDB 8.0 in Podman.
- `lab verify-course`: all 346 code samples, "What does this print?" keys and results in questions.
- The cross-check "A safe retry": a program runs all 27 combinations in four situations on a fake clock. `lab verify-course` compares its results with the table in the pack each time.
- One lab from start to finish on the browser page, with the keyboard only, in Edge. The page had no findings in an automatic accessibility scan, in light and dark.
- Both checkpoints in the app with a fresh database: no key reaches the browser, and no practice session contains one of their questions.
- The tests of the lab kit: time limits, processes that are left behind, compiler errors, skipped steps, and files that must not be overwritten.
- The statements about the life cycle of NUnit, and about runs without tests, in a separate project with the packages above.
- `learnforge lint --strict` for the pack and `learnforge check` for its map.

What was not:

- CI runs the labs on Linux, macOS and Windows, and the lesson samples on Linux. The MongoDB steps are skipped on macOS. The first runs found checks that depended on the system or on timing. These were corrected.
- The life cycle of xUnit and NUnit, the faults of WireMock.Net and the errors of PactNet come from runs with the versions above. Other versions may differ.
- A Pact broker and GraphQL servers of real products were not used. The labs have small servers of their own.
- Selenium, Playwright and Stryker.NET are described from their documentation. The course has no code that uses them.
- No person has used the page with a screen reader.
- No subject expert has reviewed the content.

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
