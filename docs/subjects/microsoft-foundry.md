# Microsoft Foundry: subject brief

Source: [`packs/microsoft-foundry.json`](../../packs/microsoft-foundry.json), version 1.1.0. Map: [`packs/microsoft-foundry.design.json`](../../packs/microsoft-foundry.design.json). Sources checked on 2026-12-23. Microsoft Foundry was called Azure AI Foundry before.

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

44 stops on 9 lines, with 88 lessons, 191 questions and 137 flashcard notes (171 cards). Each stop has a guide with one question and one flashcard inside, a lab, and at least three practice question families. Four interchanges have a cross-check: **Ask before acting**, **A gate before release**, **Change the model** and **Answers with rights**. The capstone is **Ship the desk**. Its route has 41 stops; the last three stops of Channels are optional.

Lesson minutes are estimates that include lab time, about 141 hours in total. A stop on two lines is counted once, on the first line in this table.

| Line | Stops counted here | Hours |
| --- | --- | --- |
| Platform | 7 | 30 |
| Models | 8 | 24 |
| Agents | 8 | 23 |
| Tools | 4 | 12 |
| Knowledge | 5 | 15 |
| Quality | 4 | 13 |
| Safety | 2 | 6 |
| Operations | 3 | 8 |
| Channels | 3 | 10 |

### What version 1.1.0 changed

New stops: Think before answering, One door to the models, Change the model, Teach a model, Run code safely, Search the web, Close the network, Stream the answer, Read photos and forms, The desk speaks.

Corrections to version 1.0.0:

- An approval rule for one tool is `{"always": {"tool_names": ["pay_refund"]}}`. Version 1.0.0 taught a plain list, and marked it as correct in the cross-check.
- The refund code in that cross-check failed with a `KeyError` in a combination whose published result was different.
- The approval loop used a list it never created.
- The advice on 403 and 429 now covers a gateway, where a used-up quota also gives 403.
- The guide on access now says that Microsoft's pages disagree about whether Foundry Project Manager can create projects.
- The first lab now asks for the package version that the names were checked against.

## Study plan at 6 hours a week

| Weeks | Stops |
| --- | --- |
| 1–4 | Platform to A first call, then Models to One door to the models |
| 5–8 | A versioned agent, Answers code can read, Function tools, MCP servers, Run code safely, Guardrails, Ask before acting, One toolbox |
| 9–11 | Search your files, A test set, Choose evaluators, Measure the search, Foundry IQ, Search the web, Answers with rights |
| 12–16 | Conversations and memory, Host your own code, Agents in order, Pause and resume, Agents elsewhere, The agent's identity, Rebuild from code, Close the network |
| 17–20 | Judge the path, Read a trace, A gate before release, Roll out and back, Watch production, Change the model, Teach a model, Attack your own desk |
| 21–22 | Ship the desk |
| 23–24, optional | Stream the answer, Read photos and forms, The desk speaks |
The hours are estimates, so treat the weeks as a guide.

## Checks and limits

- Python examples that show a result and program-output answers were executed. The workflow in Pause and resume ran with Agent Framework 1.29.0.
- `FoundryCourseTests` recomputes every combination of the four cross-check tables from the rules the parts describe.
- Class, method and field names for the Python clients were compared with the released packages, including azure-ai-projects 2.12.1.
- Nothing was executed against Azure: no deployment, agent, search, evaluation, role, network, voice session or pipeline. Those snippets were written from Microsoft's documentation.
- For version 1.1.0, Microsoft's pages were read through search results, not opened in full. Check limits, prices, regions and preview status on the page itself.
- No subject expert has reviewed the content.
- Labs need an Azure subscription and cost money. Set a budget alert first and delete resources after each lab. Fine-tuned deployments, gateways and private endpoints cost money while they exist, even when unused.
- Foundry changes quickly, and several features were in preview in December 2026. Check the pages in the pack's sources before the next release.
