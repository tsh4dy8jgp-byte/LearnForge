# Python: subject brief

Source: [`packs/python.json`](../../packs/python.json), version 1.0.0. Map: [`packs/python.design.json`](../../packs/python.design.json). Labs: [`labs/python`](../../labs/python/README.md). Sources checked on 2026-12-22.

## Brief

| Question | Decision |
| --- | --- |
| Outcome | Build a tested web application with Flask and run it on Kubernetes |
| Starting point | No knowledge of programming |
| Time | About 490 hours, or 41 weeks at 12 hours a week; flashcards are extra |
| Tools | Free, and on the learner's own computer. No cloud account |
| Versions | Python 3.13 or newer, Flask 3.1, SQLAlchemy 2.1, PostgreSQL 18, Kubernetes 1.37 with kind |

Assumptions that nobody confirmed: English; one course from the first line to the capstone instead of several short ones; no timed mock exams. The course goal is mastery: a stop is finished by answering practice questions, not by reading.

## Content

70 stops on 10 lines, with 272 lessons, 467 questions and 407 flashcard notes (544 cards).

| Part | Stops | Hours |
| --- | --- | --- |
| Foundations: values, loops, collections, functions, files, Git, debugging | 14 | 87 |
| Professional Python: classes, types, tests, packaging, algorithms, speed | 22 | 145 |
| Databases and Flask: SQL, SQLAlchemy, HTTP, accounts, APIs, security, queues | 18 | 126 |
| Docker, Kubernetes and delivery | 16 | 130 |
| Everything | 70 | 488 |

An ordinary stop takes about six hours:

| Lesson | What the learner does |
| --- | --- |
| Guide | Reads the ideas with examples that were run, and answers two questions on the way |
| In depth | Learns how it works inside, and what goes wrong in practice |
| Lab | Writes code on their own computer. `lab.py` tests it step by step and says what is missing |
| Workout | Does harder tasks without steps |
| Practice | Answers at least three question families in the app, and repeats six flashcards |

Four projects tie the parts together. Each has a written contract, and the lab checks the behaviour, not the way it is built:

- **Expense tracker**: a command-line program with files and tests.
- **A search library**: a typed package with its own index and query language.
- **Workshop booking**: a Flask application with accounts, an API, a queue and PostgreSQL.
- **Workshop booking on Kubernetes**: the capstone. Image, pipeline, two environments, alerts, backup and a rehearsed emergency.

Three stops are cross-checks: **a safe import**, **a safe checkout** and **a safe release**. The learner combines three parts and sees what happens in several situations. Each part belongs to one of the lines that meet at the stop. Passing one marks the stops before it as tested out, so a learner with experience can use them to skip ahead. The app does that after any number of runs. With 27 combinations somebody can also pass by trying, and after **a safe release** only the capstone is left. The lessons say so and send a learner who needed several runs back to practice.

Lesson minutes are estimates that include lab time. They come from the size of the tasks, not from measured learners.

## Study plan at 12 hours a week

| Weeks | Stops |
| --- | --- |
| 1–4 | First programs to Errors |
| 5–8 | Files and formats, Terminal and Git, Modules and environments, Debugging, A safe import, Expense tracker |
| 8–14 | Functions in depth to Packaging |
| 14–18 | The cost of code to Design for change |
| 18–20 | A search library |
| 20–22 | SQL basics to Migrations and PostgreSQL |
| 22–28 | HTTP from scratch to A safe checkout |
| 28–30 | Workshop booking |
| 30–33 | Linux and networks to Continuous integration and delivery |
| 33–38 | Kubernetes basics to A safe release |
| 38–41 | Workshop booking on Kubernetes |

The plan has no spare weeks. Ten minutes of flashcards a day add about 50 hours.

## Why the labs are outside the app

LearnForge does not run learner code. The [roadmap](../roadmap.md) asks for a separate sandbox and a threat model before that changes, and this course does not change it. The labs therefore run on the learner's computer, in their own editor and terminal, which is also how the work is done later. The price: lab results do not count towards mastery in the app, and nobody checks that a learner did a lab.

## Checks and limits

What was run while this version was written:

- Every Python example with a printed result, and every key of the questions "What does this program print?", with Python 3.13. The SQL examples ran on SQLite. [`verify_course.py`](../../labs/python/verify_course.py) repeats this.
- Every lab: the model solution passes its check and the starter files do not. `make check-labs` repeats this, and CI does it on Linux, macOS and Windows. On Windows the lab about Linux and one step of the cluster rescue are skipped, because they need Linux signals; use WSL there.
- The database labs and the web project also on PostgreSQL 18, the images and Compose files with Docker, and the Kubernetes labs on a kind cluster with Kubernetes 1.37: updates under load, data that survives a new database pod, traffic split by a real Gateway, network policies that stop a stranger, a restored backup.
- The result tables of the three cross-checks are measured. The programs are in [`labs/python/experiments`](../../labs/python/experiments). For **a safe release** all 27 combinations were released three times on a cluster while visitors used the app. In 25 combinations the three runs agreed. In two, both with a renamed column, the first page failed in only some of the runs; the table shows the worst run.

What was not:

- The GitHub workflows of the two delivery labs were checked with actionlint, but did not run on GitHub.
- The autoscaler was accepted by the cluster, but no lab measured it under load, because that needs the metrics server.
- Commands for tools that the labs only mention as extra tasks, such as Argo CD or Grafana.
- No subject expert has reviewed the content, and no learner has measured the hours.

Limits:

- The app cannot check the workouts and projects beyond what `lab.py` tests. The course asks learners to compare with the model solution instead.
- Versions of Kubernetes, Gateway API and the Python packages change quickly. Check `labs/python/requirements.txt`, the image tags and the pack's sources before the next release.

Possible next steps, not started: cross-checks for more interchanges, practice inside the app without a local installation, and optional lines for data analysis or other clouds.
