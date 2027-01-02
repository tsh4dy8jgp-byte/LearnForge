# Labs for the .NET test automation course

The [course](../../packs/dotnet-test-automation.json) has 47 local labs and three practical exams. You write C# in your own editor, and the kit checks it step by step on your own computer.

**LearnForge never runs your code.** The result of a lab stays on your computer and does not change your mastery in the app. The questions in the app do that.

## Start

You need the .NET SDK 10 or newer. Run everything in this folder.

| | Linux and macOS | Windows |
| --- | --- | --- |
| Prepare once | `./lab setup` | `.\lab setup` |
| Start a lab | `./lab start csharp-refresher` | `.\lab start csharp-refresher` |
| See the current step | `./lab next` | `.\lab next` |
| Check on every save | `./lab watch` | `.\lab watch` |
| Or work with a page in the browser | `./lab serve` | `.\lab serve` |

`setup` downloads the packages and builds the kit, so it needs the internet. After that the labs work offline. Only the MongoDB lab needs more, see below. Pact would report anonymous numbers about its use to its makers. The kit turns this off with `PACT_DO_NOT_TRACK`.

Then open the folder `work/csharp-refresher` in your editor. It contains a project file, so completion and debugging work.

Take the diagnostic in LearnForge first. Plan both week 1 refreshers unless you get at least four of five in the relevant group. For a quick check, use `./lab check csharp-refresher --skip-ahead` after writing the final steps. Start `errors-files-config` to practise a selective fallback or `delegates` to trace a chain of release checks.

**Returning after an update?** Run setup again, then `./lab start NAME` to add missing files such as `Memory.cs`. It keeps existing files. Run `./lab check NAME` to see any new work. Only use `--again` for a fresh starter. It moves the previous work to a folder with an `.old` suffix and adds a timestamp if necessary.

## Commands

| Command | What it does |
| --- | --- |
| `lab list` | Shows every lab and what you have done |
| `lab start NAME` | Copies the starter files to `work/NAME`. It never overwrites your files |
| `lab start NAME --again` | Moves your files to `work/NAME.old` and gives you fresh ones |
| `lab next` | Shows only the current step |
| `lab check [NAME]` | Checks every step |
| `lab check NAME --skip-ahead` | Refreshers only: runs just the final steps. Passing them marks the lab as done |
| `lab watch [NAME]` | Checks again each time you save |
| `lab hint [NAME]` | One more hint for the current step |
| `lab why [NAME] "TEXT"` | Saves one sentence on why a step works, and shows a model to compare. Nobody grades it |
| `lab defend [STOP] ["TEXT"] [--score 0-3]` | Saves an oral-defence note and optional 0–3 self-score for a stop's defence prompt, then reveals the model answer |
| `lab solution NAME` | Prints a model solution |
| `lab serve [PORT]` | The same labs on a page in your browser |
| `lab exam` | Shows the practical exams, or the one that is running |
| `lab exam NAME --start` | Starts the clock, and writes the tasks to `work/exams/NAME` |
| `lab exam check` | Checks every task. Only a check before the end counts |
| `lab exam finish` | Ends the exam and writes the report |

Without a name, a command uses the lab you started last.

`check` prints one line for each step: `ok`, `miss` with what was expected and what happened, `TODO` for a part you have not written, `skip` with the reason when something is missing on your computer, or `wait` for steps after the current one. A skipped step is never counted as passed.

Git ignores the folder `work/`. Delete it to forget everything, including your progress.

## In the browser

`lab serve` prints an address. Open it on the same computer. The instruction is on the left, the results are on the right, and the page checks your code each time you save a file in your editor. The command line and the page use the same engine and the same progress, so you can change between them at any time.

The page listens on `127.0.0.1` only. It refuses requests from other pages and other host names, needs a token that is new at each start, and shows only the texts of the labs, never files. The address contains the token, so do not pass it on. Ctrl+C in the terminal stops the page.

## Say why, and write from memory

After some steps the kit asks why your code works. Your sentence is saved in `work/progress.json`, next to your progress, and the model appears only after you have written yours. Use `lab defend [STOP] ["TEXT"] [--score 0-3]` to rehearse oral defence prompts and track your own 0–3 self-score offline. The language, EF Core, resilience, WireMock, GraphQL and framework-wait labs end with a method or helper written from an empty file (`Memory.cs`), signature included.

## Practical exams

An exam has a time limit of 45 minutes, which goes on when you close the terminal. Hints and all solutions are locked until the end. The report lists each step with a link to the stop to review. If LearnForge runs at another address, set `LEARNFORGE_URL`.

The tasks are in the folder `exams/` of this public repository. Nobody stops you from reading them before, so the result is worth as much as you let it.

## The MongoDB lab

It needs Docker or Podman, and one download: `docker pull docker.io/library/mongo:8.0`. The kit starts the container by itself on a free port of this computer. It ends after half an hour. Without it, six steps report `skip` with the reason, and the lab does not count as done.

Set `LAB_CONTAINERS` to the full path when the program is not on your `PATH`, or `LAB_MONGO` to the address of a server that you run yourself.

## The Git lab

`delivery-and-git` needs the command `git`. Each check builds a repository in a temporary folder and deletes it afterwards. It never touches your own repositories, and it ignores your settings of Git. Without Git, the steps that need a repository report `skip`.

## The Web UI lab

`web-ui` drives Playwright against a local `127.0.0.1` Kestrel test page using an installed Chrome or Edge browser (`chrome`/`msedge` channel) without downloading browsers during checks. On machines without a local Chromium, Chrome or Edge binary, browser steps report `skip` with the reason.

## Install the .NET SDK

| System | How |
| --- | --- |
| Windows | `winget install Microsoft.DotNet.SDK.10` |
| macOS | The installer from [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0), or `brew install dotnet` |
| Linux | The package of your distribution, for example `sudo apt-get install dotnet-sdk-10.0` on Ubuntu 24.04, or the [install script](https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script) |

`dotnet --version` must print 10 or higher. A newer SDK also works: the labs are always compiled for .NET 10, and run on a newer runtime when .NET 10 itself is missing.

## When something does not work

| You see | Do this |
| --- | --- |
| `Permission denied` for `./lab` | `sh lab list`, or once `chmod +x lab` |
| The kit could not be built | Read the message above it. The first build needs access to nuget.org |
| `lab` is not recognized (Windows) | Write `.\lab` in PowerShell, and run it in this folder |
| A check says that it stopped after some seconds | Your code waits for something or never ends. Each step has a time limit |

## Is this a sandbox?

No. Each check runs in a process of its own with a time limit, and everything it started is stopped with it. This protects you from an endless loop, not from harmful code. Run only code that you would also run without the kit.

## For authors

A lab is a folder in `labs/` with three parts:

- `lab.json`: the steps with their hints, and planted mistakes with the message each must produce
- `check.cs`: one class for each step, `Step1`, `Step2` and so on. Each is compiled by itself, so a part that is missing later does not hide the present step
- `solution/`: the model solution. Lines between `lab:begin` and `lab:end` become a TODO in the starter files

```sh
./lab verify              # solutions pass, starters fail, each planted mistake gives its message
./lab verify NAME         # a lab, or a practical exam
./lab verify-course       # checks course outputs and diagnostics, skipping Docker examples by default
dotnet test Labs.slnx     # tests of the kit itself
```

For all course examples, run `LAB_VERIFY_MONGO=1 ./lab verify-course` with Docker running. In PowerShell, first set `$env:LAB_VERIFY_MONGO = "1"`, then run `.\lab verify-course`. The three provider checks need a local MongoDB container and Testcontainers, which can download its helper image on first use. Author verification can require network access for these images. A skipped check is incomplete.

The course checker runs all cases of a walk, checks the annotated code beside its explanation and compares the measured retry table with every combination. In `course-evidence.json`, use `prints` for the measured output, `error` for an intended compiler diagnostic or `probe` alongside `prints` to exercise a declaration. A probe is inserted after imports. It should call the code in the lesson and report the observation. For noisy native tools, prefix the measured line and the expected result with `probe: `.

A step can have a `reason` with a question and a model sentence. Each lab needs at least two. A step with `memory` is the last one, and its file starts with comments only.

An exam is a folder in `exams/` with an `exam.json` and one folder for each task, built like a lab. Its steps have no hints, and `review` names the stop to go back to.

Package versions are in `Directory.Packages.props` only. Code samples in questions that are not "What does this print?" have their expected result in `course-evidence.json`.
