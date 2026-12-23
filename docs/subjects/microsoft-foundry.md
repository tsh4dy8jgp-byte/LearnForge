# Microsoft Foundry: subject brief

Source: [`packs/microsoft-foundry.json`](../../packs/microsoft-foundry.json), version 1.2.0. Map: [`packs/microsoft-foundry.design.json`](../../packs/microsoft-foundry.design.json). Sources checked on 2026-12-23. Microsoft Foundry was called Azure AI Foundry before.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Do the job: build, prove and run an AI agent on Microsoft Foundry |
| Starting point | Basic Python; no earlier Azure or AI knowledge |
| Running example | The service desk of Nordhaven Ferries, an invented company |
| Goal | Mastery: a stop is finished by answering practice questions, not by reading |
| Look | A wheel instead of a long map: rings of agents, quality and safety around the first capstone, and a second wheel below it for the growth lines |

No interview was held. These assumptions are unconfirmed: English; Python as the only language; flashcards included; no timed mock exams, because the goal is the job and not a certificate.

## Content

60 stops on 12 lines, with 145 lessons, 273 questions and 185 flashcard notes. Each stop has a guide with one question and one flashcard inside, a lab, and at least three practice question families.

- **The first wheel** (35 stops, 8 lines) builds, proves and runs the desk. Its capstone is **Ship the desk**.
- **The second wheel** (25 stops, 4 lines) goes further: photos, documents and voice; tuning; enterprise setups; advanced agents. Its capstone is **Open the harbour**. These stops also have an exercises lesson: 56 small Python programs across the 25 stops, with checks and solutions, that run on the learner's computer without Azure.

Five interchanges have a cross-check: **Ask before acting**, **A gate before release**, **Answers with rights**, **Fields you can trust** and **Who pays for what**.

Lesson minutes are estimates that include lab time: about 109 hours for the first wheel and 83 for the second, 192 in total. Of the 83 hours, about 18 are exercises. A stop on two lines is counted once, on the first line in this table.

| Line | Stops counted here | Hours |
| --- | --- | --- |
| Platform | 6 | 24 |
| Models | 5 | 13 |
| Agents | 8 | 23 |
| Tools | 3 | 9 |
| Knowledge | 4 | 13 |
| Quality | 4 | 13 |
| Safety | 2 | 6 |
| Operations | 3 | 8 |
| Media (with Open the harbour) | 7 | 25 |
| Tuning (with Who pays for what) | 7 | 22 |
| Enterprise | 5 | 17 |
| Advanced agents | 6 | 19 |

## Study plan at 6 hours a week

| Weeks | Stops |
| --- | --- |
| 1–4 | Platform to A first call, then Models |
| 5–7 | A versioned agent, Answers code can read, Function tools, MCP servers |
| 8–9 | Guardrails, Ask before acting, One toolbox |
| 10–13 | Search your files, A test set, Choose evaluators, Measure the search, Foundry IQ, Answers with rights |
| 14–16 | Conversations and memory, Host your own code, Agents in order, Pause and resume, Agents elsewhere, The agent's identity, Rebuild from code |
| 17–18 | Judge the path, Read a trace, A gate before release, Roll out and back, Watch production, Attack your own desk |
| 19–20 | Ship the desk |
| 21–23 | Look at a photo, Read a document, Fields you can trust, From speech to text |
| 24–27 | Better words first, Training data, Tune a model, Who pays for what, Teach a smaller model, Preferences and rewards, Change the model |
| 28–30 | A private network, Own your data, One door for models, Rules for every team, Survive an outage |
| 31–33 | Calculate with code, Branches in parallel, Jobs that take hours, Answers that appear at once, Fresh facts from the web, An agent at the screen |
| 34–35 | A desk you can call, More than one language, Open the harbour |

The growth lines do not depend on Ship the desk. After their first interchange, learners can take them in any order that the map allows.

The hours are estimates, so treat the weeks as a guide.

## Checks and limits

- Every exercise in the second wheel was run with its solution, and all checks passed.
- Python examples that show a result, program-output answers and the workflows in Pause and resume and Branches in parallel were executed. The workflows ran with Agent Framework 1.29.0.
- `FoundryCourseTests` recomputes every combination of the five cross-check tables from the rules the parts describe.
- Class and field names for the Foundry client were compared with the released package azure-ai-projects 2.12.1.
- Nothing was executed against Azure: no deployment, agent, search, evaluation, role, pipeline, tuning job, network, gateway, voice session or browser session. Those snippets were written from Microsoft's documentation.
- No subject expert has reviewed the content.
- Labs need an Azure subscription and cost money. Set a budget alert first and delete resources after each lab.
- Some labs of the second wheel cost more than the first: tuning jobs, hosted tuned models, gateways and private networks. Computer use was in preview and needs access from Microsoft, and that lab and the preference-tuning lab name a way to work without it.
- Foundry changes quickly, and several features were in preview in December 2026. Check the pages in the pack's sources before the next release.

## Changes from 1.0.0

Added the Media, Tuning, Enterprise and Advanced agents lines, the stop **Think before answering**, three cross-checks, a second capstone, exercises lessons and practice sessions. All IDs of 1.0.0 are kept, so progress is kept.

Corrections, taken over from another expansion of this pack (1.1.0, 44 stops, on the branch `claude/foundry-pack`):

- An approval rule for one tool is `{"always": {"tool_names": ["pay_refund"]}}`. Version 1.0.0 taught a plain list, and marked it as correct in the cross-check and on a flashcard.
- The refund code in that cross-check failed with a `KeyError` in one combination.
- The approval loop used a list it never created.
- The advice on 429, the guide on access and the package version in the first lab are more exact.
