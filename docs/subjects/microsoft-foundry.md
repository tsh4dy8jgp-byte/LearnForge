# Microsoft Foundry: subject brief

Source: [`packs/microsoft-foundry.json`](../../packs/microsoft-foundry.json), version 1.5.0. Map: [`packs/microsoft-foundry.design.json`](../../packs/microsoft-foundry.design.json). Sources checked on 2026-12-23 and 2026-12-24. Microsoft Foundry was called Azure AI Foundry before.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Do the job: build, prove and run an AI agent on Microsoft Foundry |
| Starting point | Basic Python; no earlier Azure or AI knowledge |
| Running example | The service desk of Nordhaven Ferries, an invented company |
| Goal | Mastery: a stop is finished by answering practice questions, not by reading |
| Look | A wheel instead of a long map: rings of agents, quality and safety around the first capstone, a second wheel below it for the growth lines, and a chain below that for the code lines |
| Lessons | Step by step: a yellow band joins each explanation to the line, message or sentence it is about. Only this course uses the look (`"lessons": "steps"` in its design) |

No interview was held. These assumptions are unconfirmed: English; Python as the only language; flashcards included; no timed mock exams, because the goal is the job and not a certificate.

## Content

84 stops on 14 lines, with 236 lessons, 399 questions and 257 flashcard notes. Each stop has a guide with one question and one flashcard inside, a lab, and at least three practice question families.

- **The first wheel** (40 stops, 8 lines) builds, proves and runs the desk. Its capstone is **Ship the desk**. Its labs have a hint for people who get stuck, and 21 of its stops have an exercises lesson.
- **The second wheel** (28 stops, 4 lines) goes further: photos, documents and voice; tuning and a model on your own computer; enterprise setups; advanced agents. Its capstone is **Open the harbour**. These stops also have an exercises lesson: small Python programs with checks and solutions that run on the learner's computer without Azure.
- **The chain** (16 stops, 2 lines) is about code: the Python SDK with async, failures, tests, middleware, an MCP server of your own and packaging; and web apps with FastAPI and Flask. Its capstone is **Open the counter**. It needs only the first three Platform stops, so a learner who wants to write code can start it early. Its exercises use `fastapi`, `flask`, `openai`, `mcp` or `agent-framework` on the learner's computer, without Azure.

Six interchanges have a cross-check: **Ask before acting**, **A gate before release**, **Answers with rights**, **Fields you can trust**, **Who pays for what** and **An app that holds**.

**Ask before acting** is worked out in full: sort the tools, who does what (a message flow), run the code (a walk in three cases) and build it yourself (lines to put in order). **Guardrails**, **Function tools** and **Read a trace** show the other layouts. Every other guide has key sentences and uses the reading layout.

The course page shows the estimated time for everything: **about 287 hours**.

| Part | Hours |
| --- | --- |
| Reading the guides | 41 |
| Labs, with three capstones | 183 |
| Exercises | 50 |
| Lessons together | 274 |
| Six cross-checks | 2 |
| Each practice question once, two minutes each | 10 |

Flashcard reviews are not counted, because they repeat for as long as the learner wants. By part of the map, the lessons take about 131 hours for the first wheel, 92 for the second and 52 for the chain. A stop on two lines is counted once, on the first line in this table, and a capstone on the line named here.

| Line | Stops counted here | Hours |
| --- | --- | --- |
| Platform (with Ship the desk) | 6 | 23 |
| Models | 5 | 14 |
| Agents | 9 | 27 |
| Tools | 4 | 12 |
| Knowledge | 5 | 17 |
| Quality | 5 | 19 |
| Safety | 3 | 9 |
| Operations | 3 | 10 |
| Media (with Open the harbour) | 7 | 25 |
| Tuning (with Who pays for what) | 8 | 25 |
| Enterprise | 6 | 20 |
| Advanced agents | 7 | 22 |
| Python SDK | 9 | 27 |
| Web apps (with Open the counter) | 7 | 26 |

## Study plan at 6 hours a week

| Weeks | Stops |
| --- | --- |
| 1–3 | Platform to A first call, then Models |
| 4–5 | A versioned agent, Answers code can read, Function tools, MCP servers |
| 6–7 | Guardrails, Ask before acting, One toolbox, Use an API you have |
| 8–11 | Search your files, A test set, Choose evaluators, Measure the search, Better pieces, Foundry IQ, Answers with rights |
| 12–15 | Conversations and memory, A very long chat, Host your own code, Agents in order, Pause and resume, Agents elsewhere, The agent's identity, Rebuild from code |
| 16–20 | Judge the path, Read a trace, Is it really better?, A gate before release, Roll out and back, Watch production, Attack your own desk, When it goes wrong |
| 21–22 | Ship the desk |
| 23–24 | Calculate with code, Branches in parallel, Jobs that take hours, Work that starts itself |
| 25–26 | Look at a photo, Read a document, Fields you can trust, From speech to text |
| 27–28 | Better words first, Training data, Tune a model |
| 29–31 | A private network, Own your data, Private details, One door for models, Who pays for what, Rules for every team, Survive an outage |
| 32–33 | Teach a smaller model, A model on board, Preferences and rewards, Change the model |
| 34–36 | Answers that appear at once, Fresh facts from the web, An agent at the screen, A desk you can call, More than one language |
| 37 | Open the harbour |
| 38–40 | The project client, Many calls at once, When a call fails, A desk in FastAPI, Answers that grow, Test without Azure |
| 41–44 | Rules around an agent, Your own MCP server, A desk in Flask, Who is asking?, An app that holds, Do not ask twice, Files and long work, Code that lasts, Into the cloud |
| 45–46 | Open the counter |

The growth lines do not depend on Ship the desk. After their first interchange, learners can take them in any order that the map allows.

The hours are estimates, so treat the weeks as a guide.

## Checks and limits

- Every program among the exercises was run with its solution, and all checks passed.
- Python examples that show a result, program-output answers and the workflows in Pause and resume and Branches in parallel were executed. The workflows ran with Agent Framework 1.29.0.
- `FoundryCourseTests` recomputes every combination of the five cross-check tables from the rules the parts describe.
- The values and outputs of the walk in Ask before acting were taken from traced runs of its three programs.
- Class and field names for the Foundry client were compared with the released package azure-ai-projects 2.12.1.
- Nothing was executed against Azure: no deployment, agent, search, evaluation, role, pipeline, tuning job, network, gateway, voice session or browser session. Those snippets were written from Microsoft's documentation.
- `foundry-local-sdk` 2.5.0 was installed to compare names in **A model on board**. No model was downloaded or run.
- No subject expert has reviewed the content.
- Labs need an Azure subscription and cost money. Set a budget alert first and delete resources after each lab.
- Some labs of the second wheel cost more than the first: tuning jobs, hosted tuned models, gateways and private networks. Computer use was in preview and needs access from Microsoft, and that lab and the preference-tuning lab name a way to work without it.
- Foundry changes quickly, and several features were in preview in December 2026. Check the pages in the pack's sources before the next release.

- The FastAPI, Flask, `openai`, `mcp` and middleware examples that show a result were executed with fastapi 0.162.7, flask 3.1.3, openai 3.76.1, mcp 2.4.1 and agent-framework 1.29.0. The Dockerfile, the sign-in with Microsoft Entra ID and the release to Azure were not.

## Changes from 1.4.0

The course was checked for gaps, repeats and times that did not fit. All IDs are kept, so progress is kept.

- Eight new stops for topics that were missing: **Better pieces, better hits** (chunks, hybrid search, ranking), **Is it really better?** (comparing versions, testing the judge), **When it goes wrong** (incidents), **Use an API you have** (OpenAPI tools), **A very long chat** (context limits, compaction), **Private details** (personal data, saying that it is a machine), **A model on board** (Foundry Local) and **Work that starts itself** (routines, queues, events).
- Exercises for sixteen stops of the first wheel, which had none, and a hint for each of its 35 labs.
- The estimates of 34 older guides were too generous for the length of their text and are ten minutes lower. That took off 5.7 hours, which the new material replaces before it adds 30.
- **Better words first** repeated the experiment on luck from **A test set**. It now shows how to read the cases that changed. Nine yellow bands that repeated the heading beside them have new labels.
- The course page shows the time for the whole course.

Still left out: image generation, LangGraph on Foundry, DeepEval, Ragas and Langfuse beyond a mention, and a full treatment of the EU AI Act.

## Changes from 1.2.0

Added the Python SDK and Web apps lines, one cross-check, a third capstone and a practice session. Everything from 1.2.0 is unchanged. LearnForge now allows 14 lines in a network and on a map; the limit was 12.

## Changes from 1.0.0

Added the Media, Tuning, Enterprise and Advanced agents lines, the stop **Think before answering**, three cross-checks, a second capstone, exercises lessons and practice sessions. All IDs of 1.0.0 are kept, so progress is kept.

Corrections, taken over from another expansion of this pack (1.1.0, 44 stops, commit 2a2ed87):

- An approval rule for one tool is `{"always": {"tool_names": ["pay_refund"]}}`. Version 1.0.0 taught a plain list, and marked it as correct in the cross-check and on a flashcard.
- The refund code in that cross-check failed with a `KeyError` in one combination.
- The approval loop used a list it never created.
- The advice on 429, the guide on access and the package version in the first lab are more exact.
