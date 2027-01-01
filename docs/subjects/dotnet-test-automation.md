# .NET test automation: subject brief

Source: [`packs/dotnet-test-automation.json`](../../packs/dotnet-test-automation.json), version 1.0.0. Map: [`packs/dotnet-test-automation.design.json`](../../packs/dotnet-test-automation.design.json). Labs: [`labs/dotnet`](../../labs/dotnet/README.md).

This is the first of three parts. Weeks 1 and 2 and all refreshers are ready. Weeks 3 to 6 and the checkpoint exams are in preparation, and the map shows them as planned.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Explain, write and defend test automation code at senior level |
| Starting point | An experienced test automation engineer whose C# is rusty |
| Time | About 42 hours in six weeks at 7 hours a week, and up to 6 hours of refreshers that can be skipped |
| Goal type | Mastery: a stop is finished by answering practice questions, not by reading |
| After each topic | Write it without help, find the fault in a broken version, defend the trade-off aloud |
| Target | .NET 10 and C# 14 |

## Hours

| Stop | Guide | In depth | Lab | Total |
| --- | --- | --- | --- | --- |
| C# language (refresher) | 40 | | 35 | 75 min |
| Objects and collections (refresher) | 40 | | 35 | 75 min |
| Test runner basics (refresher, week 5) | 40 | | 35 | 75 min |
| API testing basics (refresher, week 6) | 40 | | 35 | 75 min |
| Diagnostic: setup 20, questions 45 | | | | 65 min |
| Types and memory | 30 | 25 | 45 | 100 min |
| Generics and LINQ | 30 | 25 | 50 | 105 min |
| Errors, files and configuration | 35 | 25 | 55 | 115 min |
| Delegates | 20 | 15 | 35 | 70 min |
| Events | 20 | 15 | 40 | 75 min |
| Tuples and records | 15 | 15 | 35 | 65 min |
| Read-only collections | 15 | 15 | 35 | 65 min |
| Project: test logger | 15 | 15 | 75 | 105 min |

Each refresher leaves 15 minutes for practice. Week 1 takes 385 minutes and leaves 35 for practice and flashcards. Week 2 takes 380 and leaves 40. These are estimates from the size of the tasks. No learner has measured them.

## Assumptions

Nobody confirmed these:

- The course is in English, and the learner has an editor with C# support.
- **All four refreshers are in the first part**, although two belong to weeks 5 and 6. The diagnostic in week 1 asks about all of them.
- **The diagnostic is a stop of its own.** Its 30 questions count for their real topic first and for this stop second. A blueprint that draws only on this stop therefore always gives the same 30 questions. After a bad result the stop stays open until the missed questions are answered in practice. It blocks no other stop.
- **Refreshers depend on each other** on the map, because a line needs an order. No senior stop depends on a refresher. The lessons name them in a list "You should already know".
- **Levels stay apart.** A question for a refresher never counts for a senior stop. A test of the repository checks this.
- "Defend it" flashcards have the tag `defend-it`, so they can be exported or searched as a group.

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
| Microsoft.CodeAnalysis.CSharp | 5.13.0 | The lab kit |

All were the latest stable versions on nuget.org on 2027-01-02. They are pinned only in `labs/dotnet/Directory.Packages.props`. FluentAssertions 8 and later needs a paid licence for commercial use, so the course names Shouldly and AwesomeAssertions instead.

## Checks and limits

What was run on 2027-01-02, on Windows 11 with the .NET SDK 10.0.405:

- `lab verify`: all 12 labs. Each model solution passes, each starter fails, and each of the 121 planted mistakes gives its message. Three labs were also verified with SDK 11.0.101.
- `lab verify-course`: all 125 code samples and "What does this print?" keys.
- The tests of the lab kit: time limits, processes that are left behind, compiler errors, skipped steps, and files that must not be overwritten.
- The statements about the life cycle of NUnit, and about runs without tests, in a separate project with the packages above.
- `learnforge lint --strict` for the pack and `learnforge check` for its map.

What was not:

- CI runs the labs on Linux, macOS and Windows. Nothing was tried by hand on Linux or macOS.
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
| [HTTP Semantics, RFC 9110](https://www.rfc-editor.org/rfc/rfc9110) | 2027-01-02 |
