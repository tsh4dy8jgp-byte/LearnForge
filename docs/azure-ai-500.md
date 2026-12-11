# AI-500 preparation in LearnForge

This independent course prepares experienced Python and Azure practitioners for Microsoft Exam AI-500, *Designing and Implementing Multi-Agent AI Solutions*. The objectives were checked on December 9, 2026. Review the live guide before scheduling your exam. [Microsoft Learn study guide](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/ai-500)

## Start studying

From the repository root, launch LearnForge with a separate study database.

```sh
bash scripts/install.sh --no-install --data-dir .learnforge/data/ai-500
```

Open the web URL printed by the launcher, sign in, and open **AI-500** in the course library. The course has 12 core lessons organized by the study guide’s objective groups, four study guides, six worked Python labs, and 120 recall cards across four decks. The labs use synthetic data and include optional Azure extensions. For each cloud extension, use resources you control and clean up the resources you create for that exercise.

| Study route | Lessons and practice |
| --- | --- |
| Four weeks | Spend weeks 1 and 2 on architecture and development, then week 3 on evaluation, security, and rollout. Use the short mock and review weak areas before taking full papers on separate days in week 4. |
| Two weeks | Review with the flashcards and run labs in weak areas during week 1. Use the short mock to prioritize revision, then take and review full papers during week 2. |

## What the questions look like

Release 2.0.0 rewrote the question bank to match the style of the live exam. Each question is grounded in a named organization's situation, and most prompts run from 50 to 150 words. About a quarter carry a code or configuration exhibit in Python, KQL, YAML, JSON or Bash. In those questions you complete missing lines, choose the correct decorator or argument, or decide whether the code meets a stated condition. The heaviest topics are MCP tools and servers, evaluation and quality gates. Application Insights tracing, Foundry IQ and A2A appear throughout, while agent identity is covered more lightly.

Yes/No questions show two or three statements, each answered Yes or No. LearnForge delivers them as a matching question in which Yes and No can each be used more than once, so every statement is scored separately and partial credit applies.

## Mock exams and readiness

Learning sessions and the 20-question, 40-minute short mock initially draw from the separate 150-question practice bank. Five reserved full papers each contain 50 questions, including one six-question case study. Each paper allocates 9 questions to architecture, 17 to development, 12 to evaluation and operations, and 12 to security, governance, and deployment.

You have 100 minutes per full paper. The LearnForge pass mark is 35 of 50 points. Microsoft reports a scaled score, and its exam timing depends on whether labs may be present. [Microsoft exam duration and experience](https://learn.microsoft.com/en-us/credentials/support/exam-duration-exam-experience)

Readiness uses the latest three full mock attempts within 90 days. Each must be completed, score strictly above 80% fully correct, and contain only questions you had never seen. Partially correct questions can earn points toward the pass mark. Each fixed paper supplies fresh readiness evidence on its first attempt. A newer expired, failed, or non-fresh full mock can break the streak. The short mock never counts. [LearnForge assessment and readiness](assessment.md)

When updating the pack, keep equivalent objective and family IDs stable and bump the release version for content changes. Readiness restarts for the new release, and previously seen questions still count as seen.
