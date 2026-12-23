# Microsoft Foundry: subject brief

Source: [`packs/microsoft-foundry.json`](../../packs/microsoft-foundry.json), version 1.0.0. Map: [`packs/microsoft-foundry.design.json`](../../packs/microsoft-foundry.design.json). Sources checked on 2026-12-23. Microsoft Foundry was called Azure AI Foundry before.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Do the job: build, prove and run an AI agent on Microsoft Foundry |
| Starting point | Basic Python; no earlier Azure or AI knowledge |
| Running example | The service desk of Nordhaven Ferries, an invented company |
| Goal | Mastery: a stop is finished by answering practice questions, not by reading |
| Look | A wheel instead of a long map: rings of agents, quality and safety around the last stop |

No interview was held. These assumptions are unconfirmed: English; Python as the only language; flashcards included; no timed mock exams, because the goal is the job and not a certificate.

## Content

34 stops on 8 lines, with 68 lessons, 139 questions and 107 flashcard notes (133 cards). Each stop has a guide with one question and one flashcard inside, a lab, and at least three practice question families. Two interchanges have a cross-check: **Ask before acting** and **A gate before release**. The capstone is **Ship the desk**.

Lesson minutes are estimates that include lab time, about 107 hours in total. A stop on two lines is counted once, on the first line in this table.

| Line | Stops counted here | Hours |
| --- | --- | --- |
| Platform | 6 | 24 |
| Models | 4 | 10 |
| Agents | 8 | 23 |
| Tools | 3 | 9 |
| Knowledge | 4 | 13 |
| Quality | 4 | 13 |
| Safety | 2 | 6 |
| Operations | 3 | 8 |

## Study plan at 6 hours a week

| Weeks | Stops |
| --- | --- |
| 1–4 | Platform to A first call, then Models |
| 5–7 | A versioned agent, Answers code can read, Function tools, MCP servers |
| 8–9 | Guardrails, Ask before acting, One toolbox |
| 10–13 | Search your files, A test set, Choose evaluators, Measure the search, Foundry IQ, Answers with rights |
| 14–16 | Conversations and memory, Host your own code, Agents in order, Pause and resume, Agents elsewhere, The agent's identity, Rebuild from code |
| 17–18 | Judge the path, Read a trace, A gate before release, Roll out and back, Watch production, Attack your own desk |
| 19 and later | Ship the desk |

The hours are estimates, so treat the weeks as a guide.

## Checks and limits

- Python examples that show a result, program-output answers and the workflow in Pause and resume were executed. The workflow ran with Agent Framework 1.29.0.
- The cross-check tables were computed by a small simulation of each combination, not written by hand.
- Class and field names for the Foundry client were compared with the released package azure-ai-projects 2.12.1.
- Nothing was executed against Azure: no deployment, agent, search, evaluation, role or pipeline. Those snippets were written from Microsoft's documentation.
- No subject expert has reviewed the content.
- Labs need an Azure subscription and cost money. Set a budget alert first and delete resources after each lab.
- Foundry changes quickly, and several features were in preview in December 2026. Check the pages in the pack's sources before the next release.
