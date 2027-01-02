# Exam repair plan and replacement workshop

Companion to the [audit and release plan](automation-expansion-plan.md). All changes below are proposals for authors. The running packs and learner records are unchanged.

## First repairs

| Item | Defect | Acceptance test |
|---|---|---|
| `nunit-out-multi` | Asks for a failure count. The program prints a Boolean from a message substring check. A knowledgeable numeric answer fails. | Ask for the number of failed assertions and explicitly distinguish failed tests. Execute a two-failure example and a one-failure control. Check structured results rather than message text where possible. |
| `af-out-foreach` and `checkpoint-3-st-7` | Practice states the answer in a “why” prompt. Both programs rely on a short sleep to imply a fixed ordering. | Block completions behind an unreleased gate. Ask what the caller can guarantee. Run both a delayed caller and an immediate caller. |
| `async-await-order` | A 30 ms suspension is used to guarantee the caller prints before a continuation. | Release a completion source after the caller writes its marker. Compare with a source completed before invocation. The cancellation example `async-faults-token` also mentions a timer but cancels the token first, so inspect it separately. |
| `checkpoint-1-start-then-await` | The stem asks to report each failure. A bare await of the join does not enumerate every fault. Its feedback also relies on answer order. | Use two failing tasks. Require a report with both exception identities. Compare the fault observed on await with the stored task exceptions. [Microsoft task exception guidance](https://learn.microsoft.com/en-us/dotnet/csharp/async). |
| `dg-out-squash` | A question about Git reasoning scores whether a string belongs to a hard-coded set. | Supply a commit graph and two possible patch histories. Ask which additional observation establishes whether the change survived. Transfer to the real local Git lab. |
| `ext-out-culture` | The exhibit prints the name of the interface requested. | Remove the name. Give two runner traces and ask which hook can produce the trace while preserving the caller's culture. |
| `pipelines-out-cache` | The stem asks what changes. The program compares two literal version strings. | Provide a matrix of OS, SDK, lock contents and changed source files. Ask which restores can share a cache under a specified key. |
| `project-stories-out-words` | Calculates speech duration instead of assessing evidence. | Keep as a pacing exercise. Replace scored practice with a comparison of incompatible before and after reports. |
| `ai-in-testing-depth` | Calls a non-null assertion a tautology. A contract requiring a present value can make it meaningful. | Show one fault it detects and one it misses. Require the exact contract and a counterexample to each proposed assertion. |

### Checkpoint 3, all 30 decisions

Each suffix below follows `checkpoint-3-`. The goal is to preserve useful mechanics while removing accidental clues. Retain a task only if its closest plausible competitor is ruled out by supplied evidence.

| ID | Decision | Authoring change |
|---|---|---|
| s1-q1 | Rework | The code and cart story point straight to positional selection. Give two carts with different orders and duplicate product labels. Require a locator tied to a line identifier and an assertion about the surviving row. |
| s1-q2 | Replace | The configuration already contains the exact repair. Show the original policy and an attempt log. Ask which change suppresses duplicate writes while preserving read recovery. |
| s1-q3 | Replace | Near copy of `ai-in-testing-out-mutant` with different variable names and the same weak predicate. Use a boundary mutant, a rounding mutant and a survivor that is equivalent over the specified domain. |
| s1-q4 | Rework | The exhibit shows the desired tier. Supply observations from a pure handler test, a hosted test and a browser run. Ask which fault remains invisible at each layer. |
| s2-q1 | Replace | Scenario background names the diagnosis. The registrations alone do not show the dependency. Provide object IDs, scope IDs and the consuming constructor. Make two lifetime mistakes plausible until the final row. |
| s2-q2 | Keep mechanism | A real reasoning task about delegate returns. Ask about a faulted returned task, then contrast a synchronous throw before a task exists in feedback. Remove the diagnosis from the case introduction. |
| s2-q3 | Replace | The SQL already includes the proposed fix. Use a broken query and explicit rows for no run, another build only, and a retry. Score the returned set. |
| s2-q4 | Tighten | Merging back and tagging need not have a universally fixed order. State the release team's exact constraints or grade consequences of the proposed graph. |
| s3-q1 | Rework | The exhibit shows a proposed gate while the story describes the old failure. Give two job summaries, one expected empty shard and one unexpected empty shard, plus the selected test platform. |
| s3-q2 | Rework | Delaying action, compressing a file and renaming a directory are poor competitors. Supply a synthetic incident timeline, exposure scope, authority and evidence-retention policy. Ask which containment step remains outstanding. |
| s3-q3 | Replace | The five sorted durations are reused in `delivery-metrics-result-and-reason`. The scenario's quoted mean is also recognizable from practice. Use timestamped incidents, an open event and a specified reporting window. |
| s3-q4 | Tighten | The pattern replaces eight hex characters, while the prompt calls them GUIDs. Show one volatile request ID and one stable business identifier. Score false merging and false splitting independently. |
| rf-1 | Replace | Lowercase JSON and PascalCase properties mix casing with null handling. Cross two payloads with explicit serializer options. [Name matching](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json-character-casing) and [nullable annotations](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/nullable-annotations). |
| rf-2 | Replace | The constructor contains the requested comparer. Show dictionary insert and lookup outcomes under two cultures. Make the required equality rule explicit. |
| rf-3 | Combine evidence | The next item tests another platform exit code. Use a pinned two-run transcript, installed extensions and a missing report. Ask which invocation produced the artifact. |
| rf-4 | Replace | An HTTP status appears among process exit codes. Give discovery and selection counts plus a policy threshold. Ask which invocation fails the release check and why. |
| rf-5 | Tighten | Specify that Alice lacks the role and whether the application conceals resources. Give an endpoint contract and compare authenticated, unauthenticated and absent-resource traces. |
| rf-6 | Retire current form | A yes/no prompt is scored as the literal it prints. Replace with a synthetic documentation review where the learner separates readable fields from an application decision. No literal answer in the exhibit. |
| st-1 | Rework | “Mocking class under test” is a spare option from another category. Use four viable test doubles and three explicit observation requirements. |
| st-2 | Rework | A port number is an implausible reporting feature. Contrast trace correlation, clustering, retry attribution and aggregation. Include one plausible unused technique. |
| st-3 | Tighten | Show a cancelled job and a failed job separately. Ask for the resulting matrix and upload outcomes rather than restating the configuration labels. |
| st-4 | Rework | Two independent slogans can be solved by vocabulary. Give an illegal dependency graph and an actual scope-validation trace. Require a patch that fixes both. |
| st-5 | Replace | A shared page and a fixed delay are easy eliminations. Supply two failures from separate runs. Offer four individually sensible interventions, exactly two supported by those traces. |
| st-6 | Replace | Reckless data use and automatic weakening are giveaways. Ask for two checks that discriminate an implementation-derived oracle from a requirement-derived one. |
| st-7 | Replace | Use the controlled scheduling variant above. A deterministic counter or a question about guarantees can both work. |
| st-8 | Keep mechanism | Name `Get` consistently with the exhibit. Specify whether the question wants printed text or the effect on a later read. Include the repaired ownership transfer in feedback. |
| st-9 | Replace | `cultures-out-dst` uses the same zone and instant. Test the other clock transition and ask how to represent two observations with the same local time. |
| st-10 | Keep mechanism | The barrier makes this useful. Remove “lost-update” from the prompt. Ask what changes if the barrier precedes the read. |
| st-11 | Extend | One shared task is a useful starting point. An authorization cache with a failed first fetch and one later caller tests invalidation and retry ownership. |
| st-12 | Replace | Blame, invented gains and a library list make the sole responsible response obvious. Give four honest statements differing in strength of evidence and requested scope. |

### Papers 1 and 2

- **Checkpoint 1** covers 19 objectives with 19 code exhibits. Retain the discovery example, boxed-copy trace, real stream cursor problem and test-case design. Change `checkpoint-1-integer-rate` because the diagnostic already uses essentially the same integer division. For `checkpoint-1-which-collection` specify that membership is via `Contains`, or include a sorted-list binary search with measured construction cost. For `checkpoint-1-own-data` state whether the shop shares the test transaction. In `checkpoint-1-config-order` explicitly rank the two override sources. A last-wins rule alone leaves a choice. Repair the join question before scoring.
- **Checkpoint 2** covers 21 objectives with 16 exhibits. Retain the paired transport/payload trace, unexpected stub miss and decorator cleanup. In `checkpoint-2-async-local` specify independent logical flows, initialization, cleanup and whether child tasks inherit state. For `checkpoint-2-download-part` specify how many bytes reached disk before the failure. A disconnect before the first write and one after a successful write produce different files. In `checkpoint-2-constraint-benefit` provide a concrete constraint implementation and compare the actual failure messages. In `checkpoint-2-exact-value` include a client that depends on the exact value as a counterexample to broad matchers.
- **Coverage gap.** Across all three fixed papers no item is assigned to `framework-waits`, `code-review`, `suite-trust` or `test-strategy`. Practical tasks cover some of this work. Add a timed release decision spanning all four with separate observable outcomes. Do not assign every objective to one answer just to fill the coverage matrix.
- **Freshness.** The three fixed papers have disjoint IDs. Practice and exam items can have different family IDs while reasoning is identical. Inspect the pairs above plus `web-ui-strict` / `s1-q1` and `project-stories-honest` / `st-12`. Reserve the assessment mechanism as a group or vary the mechanism, constraints and required observation. Preserve ordinary practice on the concept.

## Replacement workshop

These original prototypes are for author review. They are separate from the existing answers. Each has a decisive observation, an explicit scoring rationale and a way to change the problem. Keep the rationale out of the student-facing exhibit.

### 1. Retry scope · single selection

A local orders client retries each transient failure once. A retry can be sent only while the total deadline has time left. The product team permits replay of GET and of POST requests carrying a server-enforced deduplication key. An unkeyed POST must go out once. All requests below have replayable bodies. Which predicate should the retry strategy use after a transient error?

- A. Retry GET requests and POST requests with a buffered body.
- B. Retry GET requests and POST requests with an accepted key.
- C. Retry requests with a key and a replayable request body.
- D. Retry requests with a key or a remaining time budget.

**Review.** B preserves the two allowed categories. A confuses body availability with permission to repeat. C drops unkeyed reads. D allows unkeyed writes inside the deadline. A follow-up can replace the buffered body with a one-shot stream and ask whether the predicate alone is sufficient.

### 2. Missing execution evidence · set construction

The plan contains tests A, B, C, D. The run table contains `(A,6,pass)`, `(B,7,fail)`, `(B,7,pass)` and `(D,7,skip)`. For build 7, both pass and fail mean executed. Skip is reported separately. List the IDs with no row at all, then the IDs with no execution.

**Review.** No row gives A and C. No execution adds D. B belongs to neither set. Require both sets for full credit. The lab changes the plan to include an unplanned run and a duplicated retry. An inner join loses missing plans, and a row count conceals duplicate results.

### 3. Two failed callbacks · output and reason

```csharp
Task a = Task.FromException(new InvalidOperationException("A"));
Task b = Task.FromException(new IOException("B"));
var both = Task.WhenAll(a, b);
try { await both; }
catch (Exception e)
{
    Console.WriteLine($"{e is AggregateException} {both.Exception!.InnerExceptions.Count}");
}
```

**Review.** Expect `False 2` for these two specific faults. Neither exception is itself an aggregate. Do not grade which one is observed first. Ask the learner to record both errors without losing their identities and repeat with one cancelled task. A Boolean by itself is weak evidence.

### 4. Parallel isolation · linked decisions

Two tests use different pages. Both pages have context ID 17. The session cookie changes immediately after test B signs in. Database user IDs differ. When the tests switch to separate contexts the cookie problem disappears, but both still download to `receipt.csv`. Which two changes address the two observed failures?

- A. Allocate a context per test on the existing browser.
- B. Allocate a page per test on the existing context.
- C. Allocate a unique destination for each download.
- D. Allocate a unique database user for each checkout.

**Review.** A and C affect distinct shared resources. B and D already hold. Require a follow-up trace with both users and file checksums. A slower run that happens to pass is insufficient.

### 5. Release metrics · numeric with explanation

A build planned 100 distinct tests. Eighty passed first time. Ten failed initially. Eight of those ran once more and all eight passed. Six were skipped and four never appeared in the report. The policy requires 95% of planned tests to execute and 97% of executed tests to pass eventually. What is the release decision?

**Review.** Execution is 90/100. Eventual success is 88/90, about 97.8%. Hold because execution is below the minimum. Accept an exact fraction or a stated rounding rule. Contrast 88/100, 80/90 and 88/98. Each represents a different denominator, including attempts in the last case. Ask which missing evidence would change the decision.

### 6. Python fixture lifetime · single selection

```python
@pytest.fixture(scope="module")
def basket():
    return {"items": []}

@pytest.fixture
def cart(basket):
    return basket.copy()
```

Two tests append to `cart["items"]`. The second test sees the first test's entry. The basket must remain a module-scoped template. Each cart needs a mutable list of the seeded product IDs in their original order, including duplicates. Given `items = basket["items"]` and `return {**basket, "items": VALUE}`, which expression belongs in place of `VALUE`?

- A. `items or []`
- B. `sorted(items)`
- C. `list(items)`
- D. `tuple(items)`

**Review.** C copies list membership. A aliases any non-empty seed, B reorders it and D does not support append. Test with an empty seed and with `[7, 2, 7]`. A nested mutable item would need an additional ownership rule.

### 7. Python client retry · sequence of observations

A local provider records a charge, then closes the connection before returning a receipt. Two retries are permitted. The client generates a new operation ID inside its attempt loop. The provider deduplicates only by operation ID. Specify the assertions for the first attempt, the eventual outcome and a second independent purchase of the same amount.

**Review.** Capture request IDs and persisted effects separately. A correct retry reuses the first ID and yields one charge. A fresh purchase receives a new ID and adds a second charge. A test checking only the response code accepts duplicates. A test deduplicating by amount rejects the second legitimate purchase. Grade both controls.

### 8. AI-assisted test review · case design

The shipping contract charges 5 units below 50 and 0 at or above 50. Totals are nonnegative integers. Three generated tests check 51 for free shipping, check 49 for a nonnegative fee, and check 50 for a zero fee. The possible defects are `> 50` instead of `>= 50`, zero for every purchase, and a fee of 4 below the threshold. Design a minimal replacement suite.

**Review.** Two exact expectations suffice, 50 maps to 0 and a value below 50 maps to 5. The first distinguishes the boundary defect. The second distinguishes both bad fee implementations. Accept any valid below-boundary representative. Ask why the nonnegative-fee assertion survives both wrong implementations.

### 9. Python route authorization · matching

A guest is redirected to sign-in. An authenticated non-owner gets a denial. The owner can change the title. A maintainer can change the title only in the same organization. The existing suite tests only the guest and owner. Add the smallest set of tests that distinguishes a missing owner check, a blanket ban on maintainers and a missing organization check. The route contract also promises no stored change on denial.

**Review.** Use an ordinary non-owner in the same organization, an allowed maintainer and a maintainer from another organization. Check both response and persisted title with a fresh read. A blanket denial can pass every negative test. Include the positive maintainer control.

### 10. Reporting to a client · spoken defense

Three weeks after isolation changes, the latest 120 runs include six first-attempt failures. The previous report shows 98% final success after retries on 400 runs. The client asks how much the intervention improved reliability. Give a 30-second answer, a measurement plan and a decision about continuing the rollout.

**Review.** A sound answer reports 5% first-attempt failures now, identifies the missing historical comparison, and proposes a matched before/after window. A stronger answer identifies the service owner, distinguishes infrastructure from product failures and states the rollback condition. Do not reward an unsupported percentage improvement. Introduce an extra fact, such as a changed browser mix, and ask for a revision.

## Blueprint and field trial

For an alternate 30-question written form, budget six bridge questions, twelve questions in three connected cases and twelve standalone transfer tasks. Across those groups target 8 singles, 6 output predictions, 4 numeric or short responses, 4 two-part judgments, 3 multiple selections, 2 matching tasks, 2 case labs and 1 constrained sequence. At least 15 exhibits should be needed to solve the task. Keep a nominal 50-minute pilot, with 8 minutes for the bridge, 22 for cases and 20 for standalone work. Time the first pilot before locking the limit. Keep practical and oral results separate.

1. Write the competency, fact that decides the answer, strongest rival and the change that would make that rival right. Have a second reviewer solve blind. Disagreement about assumptions sends the item back.
2. Hide the stem and try choosing based on length, technical tone, unique qualifiers and obviously irresponsible actions. Hide each exhibit separately. If omission changes nothing, remove it or make its data necessary. If it contains the requested patch, display the broken version.
3. Re-run by paper, generation, objective group and type. Treat a ten-point excess over chance as a review signal. Inspect small forms individually. Do not pad options or impose exact length parity. Compare word and character rules and avoid tuning repeatedly on the same form.
4. Pair an ordinary practice item with a changed context or reversal. Require an independent example before recording transfer. Keep the fresh variant away from the learner until assessment. Preserve the original beginner checks for onboarding.
5. With permission for a learner pilot, compare distinct learners' first independent attempts. Record exposure, answer confidence, selected option, time, full correctness and event type. Exclude retries, coached attempts and inline predictions from the primary estimate. Separate novice and experienced cohorts. Treat scenario siblings as a group when computing a rest score.
6. As starting review thresholds, inspect a distractor selected by under 5% of 100+ first attempts, a senior item above 90% or below 25% success, or corrected item–rest correlation under 0.15. Review negative discrimination immediately. Report sample size and uncertainty, and avoid deleting prerequisites on difficulty alone. Sparse items stay under editorial review.
7. Check written decisions against an independently graded practical failure and a changed oral condition. A high written score paired with weak independent work is the key discrepancy to investigate. Track follow-up performance after 7 and 35 days. Keep public repository practice distinct from proctored or employment decisions.
