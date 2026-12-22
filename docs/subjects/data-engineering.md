# Data engineering: subject brief

Source: [`packs/data-engineering.json`](../../packs/data-engineering.json), version 2.0.0. Map: [`packs/data-engineering.design.json`](../../packs/data-engineering.design.json). Built with the [subject creation interview](../prompts/subject-creation-interview.md). Sources checked on 2026-12-22.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Do the job: build and run a reliable data platform |
| Starting point | New to code and SQL |
| Time | 10 months at 12 hours a week, about 480 hours |
| Cloud | Azure first; AWS and Google Cloud are on the map as coming later |
| Extra coverage | Azure Databricks, using the outlines of exams DP-750 and AI-300 |

Assumptions that nobody confirmed: English; free local tools (Python, DuckDB) for the foundations; flashcards included, printed on A4; no timed mock exams, because the goal is the job. The course goal is mastery: a stop is finished by answering practice questions, not by reading.

## Content

48 stops on 8 lines, with 131 lessons, 194 questions and 240 flashcard notes (308 cards). A stop has a short overview or guide, a lab and at least three practice question families. The exception is **A load you can rerun**, whose cross-check is its assessment. **Ship a platform** is the capstone: build, stream and hand over.

Lesson minutes are estimates that include lab time. They add up to 478 hours: foundations 315, Azure Databricks 101 and AI operations 62. Flashcard review is extra; allow about ten minutes a day.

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
| 35–40 | AI operations: Machine learning workspace to RAG and fine-tuning |

The plan has no spare weeks. If time runs short, AI operations can be dropped without affecting the other lines.

## Coverage of the exam outlines

The course teaches the areas in these outlines. It is not an official course, and its questions are original, not real exam questions. Microsoft can change an outline; check the study guide before you book.

[DP-750](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/dp-750), Implementing Data Engineering Solutions Using Azure Databricks. Skills measured as of January 14, 2027.

| Outline area | Weight | Stops |
| --- | --- | --- |
| Set up and configure an Azure Databricks environment | 15–20% | Workspaces and compute, Unity Catalog |
| Secure and govern Unity Catalog objects | 15–20% | Secure the catalog, Govern the catalog |
| Prepare and process data | 30–35% | Ingest with Lakeflow, Transform at scale, Expectations and drift |
| Deploy and maintain data pipelines and workloads | 30–35% | Lakeflow Jobs, Bundles and releases, Monitor and tune |

[AI-300](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/ai-300), Operationalizing Machine Learning and Generative AI Solutions. Page last updated on 2026-11-23. This exam covers Azure Machine Learning and Microsoft Foundry, not Databricks.

| Outline area | Weight | Stops |
| --- | --- | --- |
| Design and implement an MLOps infrastructure | 15–20% | Machine learning workspace |
| Implement machine learning model lifecycle and operations | 25–30% | Train and track, Release a model, Drift and retraining |
| Design and implement a GenAIOps infrastructure | 20–25% | Microsoft Foundry |
| Implement generative AI quality assurance and observability | 10–15% | Evaluate and observe |
| Optimize generative AI systems and model performance | 10–15% | RAG and fine-tuning |

## Checks and limits

- The Python and SQL examples and program-output answers were executed with Python and DuckDB.
- The Azure, Databricks, Bicep, KQL and Docker snippets were **not** executed. They were written from Microsoft's documentation and labs.
- No subject expert has reviewed the content.
- Azure labs need a paid or trial subscription. Set a budget alert first and delete resources after each lab.
- Azure features change quickly. Check the pages in the pack's sources again before the next release.

## Changes from 1.0.0

- The goal changed from completion to mastery, so stops that were finished by reading alone may open again.
- The four planned Azure stops, which had no content, were replaced by ten Azure Databricks stops and seven AI operations stops.
- The original overview lessons and the cross-check kept their IDs and text.
