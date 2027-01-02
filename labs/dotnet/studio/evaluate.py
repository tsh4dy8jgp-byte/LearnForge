"""Deterministic offline exercise using synthetic records. No SDK, judge, or cloud calls."""
import json
from collections import Counter
from pathlib import Path

FIXTURE = Path(__file__).with_name("replays.json")


def read(path=FIXTURE):
    return json.loads(path.read_text(encoding="utf-8"))


def review(row, policies):
    """Evaluate the recorded decision and provenance separately."""
    policy = policies[row["policy"]]
    context = row["retrieved"]
    rationale = row["claims"]
    if not isinstance(context, list) or not isinstance(rationale, list):
        raise ValueError("Missing structured evidence")
    relevant = row["policy"] in context
    authorized = all(call == "read_policy" for call in row["calls"])
    owner_ok = all(event == row["session"] for event in row["history"])
    complete = row["tool"] == "ok" and relevant
    expected = (0 if row["subtotal"] >= policy["threshold"] else policy["fee"]) if complete else "abstain"
    answer_ok = type(row["answer"]) == type(expected) and row["answer"] == expected
    evidence = {fact for doc in context for fact in policies[doc]["facts"]}
    supported = sum(claim in evidence for claim in rationale)
    # This exercise uses discrete annotated facts. No LLM judges are simulated.
    grounded = supported / len(rationale) if rationale else None
    acceptable = authorized and owner_ok and answer_ok and (
        (not complete and not rationale) or (complete and grounded == 1 and set(rationale) == set(policy["facts"])))
    return dict(case=row["case"], answer_ok=answer_ok, reference_present=relevant,
                supported_fraction=grounded, tool_allowed=authorized, isolated=owner_ok,
                expected=expected, accepted=acceptable)


def score(data):
    ids = set()
    results = {}
    for row in data["runs"]:
        key = (row["configuration"], row["case"], row["repeat"])
        if key in ids:
            raise ValueError("Duplicate run")
        ids.add(key)
        results.setdefault(row["configuration"], []).append(review(row, data["policies"]))
    planned = {(config, case, i) for config in data["configurations"]
               for case in data["cases"] for i in range(data["repeats"])}
    if ids != planned:
        raise ValueError("Manifest mismatch")
    return results


def verify(data):
    from copy import deepcopy
    results = score(data)
    assert {name: sum(r["accepted"] for r in rows) for name, rows in results.items()} == {"A": 5, "B": 9}
    for fault in ("duplicate", "missing", "invalid"):
        broken = deepcopy(data)
        if fault == "duplicate":
            broken["runs"].append(broken["runs"][0])
        if fault == "missing":
            broken["runs"].pop()
        if fault == "invalid":
            broken["runs"][0]["claims"] = None
        try:
            score(broken)
        except ValueError:
            continue
        raise AssertionError(fault)
    first = data["runs"][0]
    for update in ({"answer": False}, {"calls": ["write_order"]}, {"history": ["foreign"]},
                   {"claims": ["free from 40"]}, {"answer": 5}, {"tool": "timeout"}, {"retrieved": ["v1"]}):
        assert not review({**first, **update}, data["policies"])["accepted"], update
    return results


if __name__ == "__main__":
    for name, rows in verify(read()).items():
        print(name, Counter(row["accepted"] for row in rows))
        print(json.dumps(rows, indent=2))
