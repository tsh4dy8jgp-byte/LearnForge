# AI-500 exam realism rework: design

Date: 2026-12-12. Branches: engine work on `main`, content on `ai-500`.

## Intent

The owner passed Microsoft AI-500 and found the LearnForge AI-500 questions much easier than the real exam. A pass on these mocks should mean the learner is ready for the real exam. Today it does not.

What the real exam looked like, as the owner reported it:

- Every question is 50 to 150 words and grounded in a particular case.
- There is a lot of code, in three forms: fill in a missing line; apply the right decorator; read a snippet and judge 2 or 3 statements Yes/No.
- Integration depth is heavy: Application Insights, Foundry IQ and A2A. MCP and evaluations are heavy too. Schema validation and MCP quality gates came up repeatedly. Entra Agent ID was lighter.

What the current pack (`packs/azure-ai-500.json`, 1.0.0) looks like:

- 400 questions: 265 single, 103 matching, 25 sequence, 7 multiple, and no dropdown. Prompts average 17 words (34 at most). Most follow one template: "<situation>. Which change best addresses this situation?"
- Each question's wrong answers are the correct answers of sibling questions, so a learner can answer by elimination.
- 6 questions mention App Insights, A2A or IQ. None contain code.
- Each of the 5 case studies is one short paragraph.
- No generator exists. The JSON was committed directly.

## Goals

1. Rewrite all 400 questions, keeping the structure: 150 practice questions plus 5 reserved full papers of 50, each paper with one case study. Every question is set in a specific case of 50 to 150 words.
2. About 40% of questions include a code exhibit, mainly Python: Microsoft Agent Framework, `azure-ai-projects` / Foundry Agent Service, Azure Monitor / Microsoft OpenTelemetry distro, A2A client and server, MCP servers and tools, Foundry evaluations SDK. Some exhibits are Bicep, YAML (CI pipelines, agent definitions), JSON (agent cards, tool schemas) and KQL.
3. Use the three code formats the owner saw:
   - **Missing line**: a `dropdown` question. The code shows markers `# [1]`, `# [2]`. Each blank has 3 or 4 candidate lines that all look plausible.
   - **Apply decorator**: a `dropdown` question on the decorator line or its argument, or a `single` question asking which decorator or registration produces a stated behaviour.
   - **Statements**: a `dropdown` question with one slot per statement (2 or 3) and the options Yes and No, graded with partial credit.
4. Wrong answers are realistic near-misses from the same API surface: the wrong credential class, the right decorator with the wrong argument, the right KQL table with the wrong column, a schema that is valid JSON Schema but misses `required`. Wrong answers are never borrowed from sibling questions.
5. Case studies become page-length (about 300 to 500 words: company, current state, requirements, constraints). Each one gets 5 or 6 questions, some with exhibits.
6. Every API name, decorator, parameter, table and default is traceable to a saved Microsoft Learn page or official SDK sample, as in AI-200.

## Topic weighting (within the official domains)

Each paper keeps the domain split 9 / 17 / 12 / 12 (architecture / development / evaluation and operations / security, governance and deployment). Within the domains, these themes are weighted:

| Theme | Share of the 400 (approx.) |
| --- | --- |
| MCP: servers, tools, schemas, approval and `allowed_tools`, quality gates | 18% |
| Evaluations: built-in and custom evaluators, agent evaluators, datasets, thresholds as CI gates, red teaming | 18% |
| Application Insights / OpenTelemetry tracing for agents, KQL over agent traces, cost and latency | 14% |
| Agent Framework orchestration: workflows, executors, edges, handoff, group chat, human in the loop, checkpoints | 14% |
| A2A: agent cards, skills, client/server, task lifecycle, auth | 10% |
| Foundry IQ / knowledge and retrieval, memory, context | 10% |
| Schema validation and structured output: tool input/output schemas, Pydantic models, response formats | 8% |
| Guardrails, content safety, network, identity (Entra Agent ID a small part), release and rollback | 8% |

About 1 in 4 questions use the Yes/No statements format.

## Non-goals

- Lessons, study guides, labs and flashcards are not rewritten. They may get small factual corrections if the source check finds errors.
- No new question kind. `dropdown`, `single`, `multiple`, `matching` and `sequence` already exist.
- The readiness rule, blueprint sizes, timing (100 minutes per full paper) and pass mark (35/50) do not change.

## Anti-goals (failure even if it compiles)

- Code with invented or outdated API names. If a fact cannot be sourced, the question is not written.
- Long prompts that are only padded. The case details must matter to the answer: at least one detail rules out a tempting wrong option.
- Answerable without reading the code. In a code question, the exhibit must be needed to answer.
- Keys revealed by length or wording. The `ContentLinter` LF2xx checks must pass with `--strict`.

## Approaches considered

1. **Chosen: engine change on `main`, then a new generator on `ai-500` modelled on AI-200.** All non-code-output kinds that choose options can carry a code exhibit. Content comes from a gitignored Python generator with saved sources and a blind check. This is the most work, but the code can be audited.
2. Same engine change, but questions written directly in a committed `exam/1` source file. Simpler, but there is no source audit trail, and shared case text has to be copy-pasted.
3. No engine change; code embedded in the prompt text. Cheapest, but the code would show in the heading font without formatting. Rejected as unlike the exam.

The owner picked 1.

## Design

### Part A: code exhibits on any choice question (on `main`)

The data path already exists: `Question.Code` (`CodeSample`: language and source) is carried through `DeliveryQuestion` to the browser. Only the restrictions and the display change.

- **Core validation** (`ContentEngine`): allow `Code` on `single`, `multiple`, `dropdown` and `matching` as well as `codeOutput`. Keep the existing checks (language identifier, non-empty source, at most 20,000 characters). It stays required for `codeOutput`, and stays rejected on `numeric` and `shortAnswer`, where there is no reason for it. Update the comment in `Question.cs`.
- **exam/1** (`ExamSourceAdapter`): accept the `code` key on those kinds. Option IDs stay hashes of question, bank and text, so the exhibit leaks nothing.
- **Key safety**: the exhibit is part of the prompt, not the key. Delivery already sends `Code`; no explanation or key is added.
- **Web**: show the exhibit for any kind that has one, using the existing `figure.code-sample` markup. Show it between the prompt and the answer area, in the active session, the results review and the authoring learner preview. Long exhibits scroll horizontally, keep a monospace font and show line numbers. The code is shown as text, never as HTML (convention).
- **Linter**: no new rule is required. A rule is optional (builder's call), for example a warning when a dropdown blank marker like `[1]` in the code has no matching slot.
- **Tests**: Core tests (code accepted on the allowed kinds, rejected on the others; the exam/1 mapping), an API test that delivery includes the exhibit and still no key, an Angular spec for the display, and a Playwright check that a dropdown-with-code question can be answered by keyboard.
- **Docs**: `docs/architecture.md` and the authoring docs describe code exhibits. `docs/prompts/exam-question-generator.md` and `docs/examples/exam-sample.json` get a code-exhibit example together (a test enforces that they match).

After merging, bring `main` into `ai-500` (branch layout: topic branches are `main` plus their packs).

### Part B: generator and content (on `ai-500`)

Location: `references/azure/ai-500/_build` (gitignored, like `references/azure/ai-200/_build`). Reuse AI-200's structure where it fits: `common.py`, `spec.py`, `scenarios.py`, `blind.py`, `check_code.py`, `fetch_page.sh`, per-area `q_*_practice.py` and `q_*_papers.py`, `build.py`, a source map JSON and `STATUS.md`.

1. **Sources first.** Fetch and save the Learn pages and official SDK samples for each theme in the weighting table, using the Microsoft Learn MCP docs and code-sample tools. Each saved source has a key. `STATUS.md` records what was checked and when, which features are Preview, and anything that could not be sourced.
2. **Fact sheet per theme.** Exact package names, imports, classes, decorators, parameters, defaults, table and column names, and agent-card fields, each with its source key. Questions may only use facts from the sheet.
3. **Cases.** A small set of named fictional companies (about 12), each with agents, Azure resources and constraints. Questions reuse them, so learners meet a familiar context with a new problem. Five of them are expanded into the page-length paper case studies. No real company names.
4. **Questions.** Each question records its objective, theme, format, source keys and a short note on which case detail rules out the strongest wrong option. Code exhibits are kept to about 10 to 40 lines.
5. **Checks.**
   - `check_code.py`: every Python exhibit parses, and with all dropdown candidates substituted, every candidate parses too, so the wrong answer is never just a syntax error. Every imported name in an exhibit appears in the fact sheet.
   - `blind.py`: a blind solve of each question from prompt, exhibit and options only, flagging questions that can be answered without the case or the code, or that have more than one defensible answer.
   - Word count 50 to 150 per prompt (case-study questions count the question text only).
   - The pack compiles and `make check-content` passes, including `lint --strict`.
6. **Output.** The generator writes `packs/azure-ai-500.json` at version `2.0.0`. Question and family IDs are new, because the prompt pattern changes (convention: change the family ID when the pattern changes). Objective IDs stay. Blueprints, `reserveFixedPapers`, the readiness settings and objective weights stay. `docs/azure-ai-500.md` is updated for the new question style and the 2.0.0 note.

### Order of work

1. Part A on `main`, with tests and docs. Merge `main` into `ai-500`.
2. Sources and fact sheets.
3. Cases and the five case studies.
4. Practice bank (150), then papers A to E (5 × 50), one theme area at a time, each passing the checks before the next.
5. Full build, `make check-content`, `dotnet test`, a manual run of one full paper in the app.

## Decisions made by Claude (open to correction)

- "Additional statements" is read as more Yes/No statement sets (about 1 in 4 questions).
- Theme percentages in the weighting table are Claude's proposal from the owner's "heavy / lighter" report.
- Practice and paper counts, timing and pass mark are unchanged. Longer questions in 100 minutes match the real exam's pace.
- Code exhibits go on questions, not on case-study backgrounds. A case question that needs code carries its own exhibit.
- Lessons and flashcards are out of scope.

## Left to the builder

- Exact exhibit styling (line numbers, maximum height, scroll).
- Whether to add the optional blank-marker linter warning.
- Generator module layout beyond what AI-200 provides.
- Choice of fictional company names and domains.
