# Data engineering: subject brief

Source: [`packs/data-engineering.json`](../../packs/data-engineering.json), version 3.0.0. Map: [`packs/data-engineering.design.json`](../../packs/data-engineering.design.json). Built with the [subject creation interview](../prompts/subject-creation-interview.md). Sources checked on 2026-12-22.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Do the job: build and run a reliable data platform |
| Starting point | New to code and SQL |
| Time | 8 months at 12 hours a week for the core, about 416 hours; three optional specialisations add up to 195 hours |
| Cloud | Azure first; AWS and Google Cloud are on the map as coming later |
| Extra coverage | Azure Databricks in depth and MLOps on Databricks; the outlines of exams DP-750 and AI-300 |

Assumptions that nobody confirmed: English; free local tools (Python, DuckDB) for the foundations; flashcards included, printed on A4; no timed mock exams, because the goal is the job. The course goal is mastery: a stop is finished by answering practice questions, not by reading.

## Content

65 stops on 10 open lines, with 166 lessons, 317 questions and 341 flashcard notes (428 cards). A stop has a short overview or guide, a lab and at least three practice question families. The exception is **A load you can rerun**, whose cross-check is its assessment. There are two capstones: **Ship a platform** for data and **Ship a model** for machine learning.

Lesson minutes are estimates that include lab time. Flashcard review is extra; allow about ten minutes a day.

| Part | Stops | Hours |
| --- | --- | --- |
| Foundations | 31 | 315 |
| Azure Databricks | 10 | 101 |
| Databricks in depth (optional) | 6 | 44 |
| MLOps on Databricks (optional) | 11 | 89 |
| AI operations (optional) | 7 | 62 |
| Everything | 65 | 611 |

## Plan of the expansion in 3.0.0

Version 2.0.0 taught what a data engineer needs to start on Azure Databricks, but its AI line covered only Azure Machine Learning and Microsoft Foundry. Nobody could learn from it how to run a model on Databricks. It also stopped where production work gets hard: how tables behave inside, streams with state, reports, cost and recovery.

The plan was to add two lines after the existing ones, so that no finished stop moves.

**Databricks in depth** starts at Monitor and tune.

| Stop | What the learner can do afterwards |
| --- | --- |
| Inside Delta tables | Explain versions, deletion vectors, clones and conflicts, and read only changes |
| Pipelines in depth | Combine flows, load history, and refresh without losing rows |
| Streams with memory | Limit state with watermarks, and write each result once |
| Serve reports | Define a figure once in a metric view, and size a SQL warehouse |
| Cost and capacity | Find what costs money, assign it to a team, and limit it |
| Recover from disaster | Set targets for loss and downtime, and prove them in a drill |

**MLOps on Databricks** starts at Bundles and releases.

| Stop | What the learner can do afterwards |
| --- | --- |
| Machine learning basics | Judge a model against a simple rule, without earlier knowledge |
| Features you can trust | Build features that never look into the future |
| Track and tune | Repeat any training, and search for settings with a budget |
| Models in Unity Catalog | Release with an alias, a gate and an approval, and go back |
| Score in batches | Run a scoring job that can be repeated and explained |
| Real-time endpoints | Size, load-test and release an endpoint in steps |
| Watch and retrain | Tell broken data from real change before retraining |
| Deliver ML as code | Move features, training, scoring and monitoring through three environments |
| Ship a model | Build, break and hand over the whole system |
| Agents and search | Give a language model facts and tools with limits in code |
| Judge an agent | Trace, score and compare versions of an agent |

Supporting changes:

- The ten Azure Databricks stops got two more questions each, among them query plans, grants to complete and a test-case lab.
- **Machine learning basics** now comes before the Machine learning workspace stop. The AI operations line used to assume that knowledge.
- Five new interchanges connect the lines: Monitor and tune, Streams with memory, Serve reports, Machine learning basics, and Watch and retrain.
- Each new guide has one question and one flashcard inside the lesson. Two new practice sets cover the new lines.

Possible next steps, not started: question outlines for the Databricks certifications, a cross-check for Ship a model, and the AWS and Google Cloud lines.

## Study plan at 12 hours a week

| Weeks | Stops |
| --- | --- |
| 1–5 | Files and types, Filtering, Functions, Joins and merges, Clean a messy export |
| 5–8 | Entities, Grain, Build a star schema, Calling an API |
| 8–11 | Schedules, Dependencies, Backfills, A load you can rerun |
| 11–17 | Testing code, Window functions, Profiling, Rules and limits, Stop a bad load, Reconcile two systems, Keeping history, Customers who move |
| 17–20 | Topics, Windows, Events that arrive late, Exactly once, Packaging |
| 20–23 | Query plans, Data contracts, Data marts, Monitoring |
| 23–27 | Ship a platform |
| 27–35 | Azure Databricks: Workspaces and compute to Monitor and tune |

The core ends here. Then choose by the work you want to do:

| You want to | Take | Weeks |
| --- | --- | --- |
| Run the platform for others | Databricks in depth | 4 |
| Bring models and agents to production on Databricks | MLOps on Databricks | 8 |
| Do the same with Azure Machine Learning and Foundry | Machine learning basics, then AI operations | 6 |

All three together take 16 to 17 weeks more. MLOps on Databricks does not need Databricks in depth first. The plan has no spare weeks.

"Optional" is advice in this plan, not a setting: the app counts all 65 stops towards the course goal. A learner who had finished version 2.0.0 sees the 17 new stops as open.

## Coverage of the exam outlines

The course teaches the areas in these outlines. It is not an official course, and its questions are original, not real exam questions. Microsoft can change an outline; check the study guide before you book.

[DP-750](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/dp-750), Implementing Data Engineering Solutions Using Azure Databricks. Skills measured as of January 14, 2027.

| Outline area | Weight | Stops |
| --- | --- | --- |
| Set up and configure an Azure Databricks environment | 15–20% | Workspaces and compute, Unity Catalog |
| Secure and govern Unity Catalog objects | 15–20% | Secure the catalog, Govern the catalog |
| Prepare and process data | 30–35% | Ingest with Lakeflow, Transform at scale, Expectations and drift; more in Pipelines in depth and Streams with memory |
| Deploy and maintain data pipelines and workloads | 30–35% | Lakeflow Jobs, Bundles and releases, Monitor and tune; more in Inside Delta tables and Cost and capacity |

[AI-300](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/ai-300), Operationalizing Machine Learning and Generative AI Solutions. Page last updated on 2026-11-23. This exam covers Azure Machine Learning and Microsoft Foundry, not Databricks.

| Outline area | Weight | Stops |
| --- | --- | --- |
| Design and implement an MLOps infrastructure | 15–20% | Machine learning workspace |
| Implement machine learning model lifecycle and operations | 25–30% | Train and track, Release a model, Drift and retraining |
| Design and implement a GenAIOps infrastructure | 20–25% | Microsoft Foundry |
| Implement generative AI quality assurance and observability | 10–15% | Evaluate and observe |
| Optimize generative AI systems and model performance | 10–15% | RAG and fine-tuning |

The new MLOps line is not mapped to a Databricks certification. The official outlines on databricks.com could not be opened while this version was written, so the pack makes no claim about them.

## Checks and limits

- The Python and SQL examples and program-output answers were executed with Python and DuckDB.
- For 3.0.0, these parts were also executed locally: Delta change feed, clones, restore and merge; watermarks, `foreachBatch` and stateful streams with PySpark; model training, tracking, aliases and signatures with MLflow; Optuna; batch scoring; the drift example; the agent loop and the agent evaluation.
- The Azure, Bicep, KQL and Docker snippets were **not** executed, and neither was anything that needs a Databricks workspace: metric views, billing queries, compute policies, Feature Engineering, Unity Catalog models and deployment jobs, Model Serving, data profiling, AI Search, Agent Bricks and bundles. They were written from Microsoft's documentation and labs. The arguments of the Databricks SDK, Feature Engineering and AI Search calls were compared with the released Python packages.
- Agent Bricks, production monitoring for agents and the Prompt Registry were previews in December 2026. The lessons say so.
- No subject expert has reviewed the content.
- Azure labs need a paid or trial subscription. Set a budget alert first and delete resources after each lab.
- Azure features change quickly. Check the pages in the pack's sources again before the next release.

## Changes from 2.0.0

- 17 new stops on two new lines, 20 more questions for the existing Azure Databricks stops, and two new flashcard decks.
- Existing IDs are unchanged, so progress is kept. Only the guide of Machine learning workspace was revised: its introduction to models moved to Machine learning basics.
- Machine learning workspace now has Machine learning basics as its prerequisite.

## Changes from 1.0.0

- The goal changed from completion to mastery, so stops that were finished by reading alone may open again.
- The four planned Azure stops, which had no content, were replaced by ten Azure Databricks stops and seven AI operations stops.
- The original overview lessons and the cross-check kept their IDs and text.
