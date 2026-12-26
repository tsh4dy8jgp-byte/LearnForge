# Microsoft Foundry: subject brief

Source: [`packs/microsoft-foundry.json`](../../packs/microsoft-foundry.json), version 1.9.0. Look: [`packs/microsoft-foundry.design.json`](../../packs/microsoft-foundry.design.json). Sources checked on 2026-12-23 and 2026-12-24. Microsoft Foundry was called Azure AI Foundry before.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Do the job: build, prove and run an AI agent on Microsoft Foundry |
| Starting point | Basic Python; no earlier Azure or AI knowledge |
| Running example | The service desk of Nordhaven Ferries, an invented company |
| Goal | Mastery: a stop is finished by answering practice questions, not by reading |
| Look | A block map of the whole course in seven coloured parts, and 15 subject pages with large cards, after a design by the course owner. A subway-like map (until 1.6.0) and a topic tree (1.6.1) came before it |
| Lessons | Step by step: a yellow band joins each explanation to the line, message or sentence it is about. Only this course uses the look (`"lessons": "steps"` in its design) |

No interview was held. These assumptions are unconfirmed: English; Python as the only language; flashcards included. The seven exams on the map are timed practice; the goal is the job and not a certificate, so they do not count toward finishing.

## Content

90 topics (called stops below) on 14 lines, which learners do not see, with 254 lessons, 524 questions, 13 case studies and 275 flashcard notes. Each stop has a guide with one question and one flashcard inside, a lab, and at least three practice question families.

- **The first part** (46 stops, 8 lines) builds, proves and runs the desk. Its capstone is **Ship the desk**. 41 of its labs have a hint for people who get stuck, and 27 of its stops have an exercises lesson.
- **The second part** (28 stops, 4 lines) goes further: photos, documents and voice; tuning and a model on your own computer; enterprise setups; advanced agents. Its capstone is **Open the harbour**. These stops also have an exercises lesson: small Python programs with checks and solutions that run on the learner's computer without Azure.
- **The third part** (16 stops, 2 lines) is about code: the Python SDK with async, failures, tests, middleware, an MCP server of your own and packaging; and web apps with FastAPI and Flask. Its capstone is **Open the counter**. It needs only the first three Platform stops, so a learner who wants to write code can start it early. Its exercises use `fastapi`, `flask`, `openai`, `mcp` or `agent-framework` on the learner's computer, without Azure.

Six interchanges have a cross-check: **Ask before acting**, **A gate before release**, **Answers with rights**, **Fields you can trust**, **Who pays for what** and **An app that holds**.

**Ask before acting** is worked out in full: sort the tools, who does what (a message flow), run the code (a walk in three cases) and build it yourself (lines to put in order). **Guardrails**, **Function tools** and **Read a trace** show the other layouts. Every other guide has key sentences and uses the reading layout.

The course page shows the estimated time for everything: **about 316 hours**.

| Part | Hours |
| --- | --- |
| Reading the guides | 44 |
| Labs, with three capstones | 197 |
| Exercises | 55 |
| Lessons together | 297 |
| Six cross-checks | 2 |
| Each practice question once: two minutes for a short one, about four for an exam question | 17 |

Flashcard reviews are not counted, because they repeat for as long as the learner wants. The lessons take about 153 hours for the first part, 92 for the second and 52 for the third. A stop on two lines is counted once, on the first line in this table, and a capstone on the line named here.

| Line | Stops counted here | Hours |
| --- | --- | --- |
| Platform (with Ship the desk) | 6 | 24 |
| Models | 5 | 15 |
| Agents | 9 | 28 |
| Tools | 4 | 13 |
| Knowledge | 6 | 20 |
| Quality | 8 | 28 |
| Safety | 3 | 9 |
| Operations | 5 | 16 |
| Media (with Open the harbour) | 7 | 25 |
| Tuning (with Who pays for what) | 8 | 25 |
| Enterprise | 6 | 20 |
| Advanced agents | 7 | 22 |
| Python SDK | 9 | 27 |
| Web apps (with Open the counter) | 7 | 26 |

The labs of the first twelve topics end with a **challenge without steps**: only a goal and a test that shows whether it was reached. Each counts 20 minutes.

## Exams

Every exam is a fixed paper of long questions. A single question has 150 words or more. A case study has 500 words or more and four questions of 200 to 300 words each. The questions of the lessons and the practice after a topic stay short.

| Exam | Questions | Of these on case studies | Minutes |
| --- | --- | --- | --- |
| Build practice | 18 | 8 (Lumen Insurance, Kestrel Libraries) | 75 |
| Trust practice | 21 | 12 (Solvang Clinics, Linden Transit, Halden Rail) | 90 |
| New skills practice | 13 | 8 (Corrib Freight, Aurora Power) | 55 |
| Scale practice | 13 | 8 (Brightwater Bank, Pellworm Post) | 55 |
| Code practice | 13 | 8 (Tidemark Hotels, Aldergate Museums) | 55 |
| The whole desk | 33 | 20 (Harbour Office and four from above) | 145 |
| Both desks | 47 | 40 (Harbour Office, Nordkai Terminal and eight from above) | 205 |

The two final exams mostly repeat questions of the smaller ones. New in them are 7 and 11 questions, among them the cases Harbour Office and Nordkai Terminal. All names are invented. Learners see the same questions when they repeat an exam.

## Optional topics

Four topics, about 11 hours, are optional. The other 86 finish the course.

| Topic | Why it can wait |
| --- | --- |
| **Agents elsewhere** | Agents that other teams or companies run. The desk works with its own agents |
| **An agent at the screen** | The last choice when a page has no API; a preview feature that needs access from Microsoft |
| **A model on board** | A model without a network, for places that have none |
| **Preferences and rewards** | Tuning beyond examples, which few teams need |

No project and no required topic asks for them, and no exam has questions about them. Topics that a project uses stayed required, such as **Teach a smaller model**, **More than one language** and **A desk in Flask**.

## Study plan at 6 hours a week

| Weeks | Stops |
| --- | --- |
| 1–3 | Platform to A first call, then Models |
| 4–5 | A versioned agent, Answers code can read, Function tools, MCP servers |
| 6–7 | Guardrails, Ask before acting, One toolbox, Use an API you have |
| 8–12 | Search your files, A test set, Choose evaluators, Measure the search, Score the sources, Better pieces, Foundry IQ, Answers with rights |
| 13–16 | Conversations and memory, A very long chat, Host your own code, Agents in order, Pause and resume, Agents elsewhere, The agent's identity, Rebuild from code |
| 17–23 | Judge the path, Read a trace, Traces in Langfuse, Is it really better?, Tests for words, One tool decides, The same for everyone, A gate before release, Before the crowd comes, Roll out and back, Watch production, Attack your own desk, When it goes wrong |
| 24–25 | Ship the desk |
| 26–27 | Calculate with code, Branches in parallel, Jobs that take hours, Work that starts itself |
| 28–29 | Look at a photo, Read a document, Fields you can trust, From speech to text |
| 30–31 | Better words first, Training data, Tune a model |
| 32–35 | A private network, Own your data, Private details, One door for models, Who pays for what, Rules for every team, Survive an outage |
| 36–37 | Teach a smaller model, A model on board, Preferences and rewards, Change the model |
| 38–39 | Answers that appear at once, Fresh facts from the web, An agent at the screen, A desk you can call, More than one language |
| 40–41 | Open the harbour |
| 42–43 | The project client, Many calls at once, When a call fails, A desk in FastAPI, Answers that grow, Test without Azure |
| 44–48 | Rules around an agent, Your own MCP server, A desk in Flask, Who is asking?, An app that holds, Do not ask twice, Files and long work, Code that lasts, Into the cloud |
| 49 | Open the counter |

The growth lines do not depend on Ship the desk. After their first interchange, learners can take them in any order that the prerequisites allow.

The hours are estimates, so treat the weeks as a guide.

## Checks and limits

- Every program among the exercises was run with its solution, and all checks passed.
- Python examples that show a result, program-output answers and the workflows in Pause and resume and Branches in parallel were executed. The workflows ran with Agent Framework 1.29.0.
- `FoundryCourseTests` recomputes every combination of the five cross-check tables from the rules the parts describe.
- The values and outputs of the walk in Ask before acting were taken from traced runs of its three programs.
- Class and field names for the Foundry client were compared with the released package azure-ai-projects 2.12.1.
- Nothing was executed against Azure: no deployment, agent, search, evaluation, role, pipeline, tuning job, network, gateway, voice session or browser session. Those snippets were written from Microsoft's documentation.
- `foundry-local-sdk` 2.5.0 was installed to compare names in **A model on board**. No model was downloaded or run.
- The DeepEval and Ragas examples that show a result, and the exercises that need them, were executed with deepeval 4.3.7 and ragas 0.4.4 and a stand-in for the judge. The numbers of calls to the judge were counted in the same way. No judge model in Azure was called, and no test set was generated.
- **Before the crowd comes**: the locustfile was run with Locust 2.48.0 against a small stand-in for the desk, with 10 and with 80 users, and the measured table comes from these runs. Nothing ran in Azure Load Testing, and that file was written from Microsoft's reference.
- **Traces in Langfuse**: masks, the lost case and the exercises ran with langfuse 5.3.0 without a server, and the traces of Agent Framework were read in memory. No Langfuse project, dataset or pipeline was used.
- No subject expert has reviewed the content.
- Labs need an Azure subscription and cost money. Set a budget alert first and delete resources after each lab.
- Some labs of the second part cost more than the first: tuning jobs, hosted tuned models, gateways and private networks. Computer use was in preview and needs access from Microsoft, and that lab and the preference-tuning lab name a way to work without it.
- Foundry changes quickly, and several features were in preview in December 2026. Check the pages in the pack's sources before the next release.

- The FastAPI, Flask, `openai`, `mcp` and middleware examples that show a result were executed with fastapi 0.162.7, flask 3.1.3, openai 3.76.1, mcp 2.4.1 and agent-framework 1.29.0. The Dockerfile, the sign-in with Microsoft Entra ID and the release to Azure were not.

## Changes from 1.8.0

Three new topics close the gap that hurt first: two projects ask for a load test that no topic taught. They add about 10 hours. All IDs are kept, so progress is kept.

| Topic | What it teaches |
| --- | --- |
| **Before the crowd comes** | Calculate a crowd, test it with Locust, measure the first and the last word of a stream, find the bottleneck, run the same file in Azure Load Testing |
| **Traces in Langfuse** | When a second tool is worth it, a mask that is tested, marks, test cases from complaints, experiments that do not lose cases, a gate in the pipeline |
| **The same for everyone** | Quality for each group with its uncertainty, twins that differ in one detail, the judge for each group, a minimum and a largest difference in the gate |

- The first exam that covers them has a new case study, Halden Rail. The two final exams have three more long questions.
- The subject pages showed the old number of questions for each exam. A test now compares them.
- The pack file is indented by one space, because it was close to the limit of 2 MB.

Still left out: image generation, LangGraph on Foundry, release to Teams and Copilot in practice, Agent 365 with Defender and Purview, and a full treatment of the EU AI Act.

## Changes from 1.7.0

The course is harder from the first topics on. All IDs are kept, so progress is kept.

- 332 of the 417 questions were rewritten, because the answer could be found without knowing the topic. Wrong options are now mistakes that people make, and are as long and as exact as the right one. The right option is the longest one in 68 of 296 single-choice questions, which is what chance gives.
- 82 new exam questions: 34 of 150 words or more, and 48 on 12 case studies. The exams have more time for reading.
- Twelve labs end with a challenge without steps.
- `FoundryCourseTests` checks the lengths, the times and that the length of an option gives nothing away.
- LearnForge shows long prompts and cases as text to read, a case can be folded, and the results show the case again. Short prompts look as before.

## Changes from 1.6.1

- The course opens on a block map, and each subject has its own page (design revision 9).
- Four topics are optional, and the exams no longer ask about them. The number of questions and the minutes of each exam are the same.
- The practice sessions can now be taken as timed exams, because the map shows them as exams.
- Lessons and IDs are unchanged, so progress is kept.

## Changes from 1.6.0

The course opens on a topic tree instead of a map (design revision 8), and its text says topic where it said stop. All IDs are kept, so progress is kept; about twenty lessons with a changed word are marked as revised.

## Changes from 1.5.0

DeepEval and Ragas had only one mention. Three new stops on the Quality line add about 9 hours of lessons. Everything from 1.5.0 is kept, so progress is kept.

| Question | Where the course answers it |
| --- | --- |
| Already covered, not repeated | Code or judge, testing a judge (**Choose evaluators**), hit@k (**Measure the search**), comparing versions (**Is it really better?**), limits for each group (**A gate before release**) |
| What Ragas adds | **Score the sources**: context recall, context precision and faithfulness without a list of right documents, answers without a number, generated questions as drafts |
| What DeepEval adds | **Tests for words**: answers tested with pytest, metrics of your own, tool paths, rules in words with GEval, runs in a pipeline, what is stored and sent |
| Which one to use | **One tool decides**: the same path gets 0.67, 0.00 and 0.80 from three measures; scales, cost, versions, and one measure that may stop a release |

Foundry's own evaluators stay the starting point. **Score the sources** also lies on the Knowledge line and **Tests for words** on Operations, so both are interchanges. All three stops come before **Ship the desk**, whose route is now 43 stops long. The other practice sessions are unchanged; three sessions have three questions more.

Still left out: Langfuse, image generation, LangGraph on Foundry, and a full treatment of the EU AI Act.

## Changes from 1.4.0

The course was checked for gaps, repeats and times that did not fit. All IDs are kept, so progress is kept.

- Eight new stops for topics that were missing: **Better pieces, better hits** (chunks, hybrid search, ranking), **Is it really better?** (comparing versions, testing the judge), **When it goes wrong** (incidents), **Use an API you have** (OpenAPI tools), **A very long chat** (context limits, compaction), **Private details** (personal data, saying that it is a machine), **A model on board** (Foundry Local) and **Work that starts itself** (routines, queues, events).
- Exercises for sixteen stops of the first part, which had none, and a hint for each of its 35 labs.
- The estimates of 34 older guides were too generous for the length of their text and are ten minutes lower. That took off 5.7 hours, which the new material replaces before it adds 30.
- **Better words first** repeated the experiment on luck from **A test set**. It now shows how to read the cases that changed. Nine yellow bands that repeated the heading beside them have new labels.
- The course page shows the time for the whole course.

## Changes from 1.2.0

Added the Python SDK and Web apps lines, one cross-check, a third capstone and a practice session. Everything from 1.2.0 is unchanged. LearnForge now allows 14 lines in a network and on a map; the limit was 12.

## Changes from 1.0.0

Added the Media, Tuning, Enterprise and Advanced agents lines, the stop **Think before answering**, three cross-checks, a second capstone, exercises lessons and practice sessions. All IDs of 1.0.0 are kept, so progress is kept.

Corrections, taken over from another expansion of this pack (1.1.0, 44 stops, commit 2a2ed87):

- An approval rule for one tool is `{"always": {"tool_names": ["pay_refund"]}}`. Version 1.0.0 taught a plain list, and marked it as correct in the cross-check and on a flashcard.
- The refund code in that cross-check failed with a `KeyError` in one combination.
- The approval loop used a list it never created.
- The advice on 429, the guide on access and the package version in the first lab are more exact.
