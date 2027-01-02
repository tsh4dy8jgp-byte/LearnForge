"""Read-only item audit. Run from repository root with Python 3.10+.

Print a machine-readable report or use --html for a standalone reviewer view.
No correct responses, original option texts, or full stems in the output.
"""
import argparse
import json
import math
import re
from collections import Counter
from pathlib import Path
from statistics import mean

COURSES = ("dotnet-test-automation", "python", "microsoft-foundry", "data-engineering")
ABSOLUTE = set("always never only every everyone everything impossible guarantees guaranteed completely nothing certainly".split())
HEDGE = set("may might usually sometimes generally typically often likely can could".split())
STOP = set("which these those what that where while their this from with after before should does would about when they into first must will there have".split())


def words(text):
    return re.findall(r"[a-z]+", text.lower())


def overlap(stem, option):
    def terms(text):
        return {x for x in words(text) if len(x) >= 4 and x not in STOP}
    return len(terms(stem) & terms(option))


def top_set(values, keys):
    # Uniformly break ties for the last place when selecting k answers.
    boundary = sorted(values, reverse=True)[len(keys)-1]
    sure = {i for i, v in enumerate(values) if v > boundary}
    if not sure <= keys or min(values[i] for i in keys) < boundary:
        return 0
    return 1 / math.comb(values.count(boundary), len(keys)-len(sure))


def signals(stem, options, correct):
    texts = [o["text"].strip() for o in options]
    keys = {i for i, o in enumerate(options) if o["id"] in correct}
    assert len(keys) == len(correct) and 0 < len(keys) < len(texts)
    other = set(range(len(texts))) - keys
    chars = list(map(len, texts))
    counts = [len(t.split()) for t in texts]
    echoes = [overlap(stem, t) for t in texts]
    absolute = [bool(set(words(t)) & ABSOLUTE) for t in texts]
    hedge = [bool(set(words(t)) & HEDGE) for t in texts]
    flags = []
    if min(chars[i] for i in keys) > max(chars[i] for i in other):
        flags.append("longest")
    if max(chars[i] for i in keys) < min(chars[i] for i in other):
        flags.append("shortest")
    if min(echoes[i] for i in keys) > max(echoes[i] for i in other):
        flags.append("stem echo")
    if any(absolute[i] for i in other) and not any(absolute[i] for i in keys):
        flags.append("absolute in foil")
    if any(hedge[i] for i in keys) and not any(hedge[i] for i in other):
        flags.append("qualified key")
    return dict(flags=flags, chance=1/math.comb(len(texts), len(keys)),
                longest=top_set(chars, keys), shortest=top_set([-x for x in chars], keys),
                verbose=top_set(counts, keys), echo=top_set(echoes, keys),
                nonabsolute=top_set([int(not x) for x in absolute], keys),
                qualified=top_set(hedge, keys), n=len(options))


def references(node):
    if isinstance(node, list):
        for obj in node:
            yield from references(obj)
    if isinstance(node, dict):
        if node.get("questionId"):
            yield node["questionId"]
        for obj in node.values():
            yield from references(obj)


def analyze(pack):
    lessons = pack["lessons"]
    blocks = [b for l in lessons for b in l["blocks"]]
    inline = {b["questionId"] for b in blocks if b.get("questionId")}
    predictions = set(references(blocks)) - inline
    papers = {b["id"]: set(b["questionIds"]) for b in pack["blueprints"] if b.get("questionIds")}
    reserved = {q["familyId"] for q in pack["questions"]
                if pack.get("reserveFixedPapers") and any(q["id"] in ids for ids in papers.values())}
    rows = []
    for q in pack["questions"]:
        ident, kind = q["id"], q["kind"]
        uses = [paper for paper, ids in papers.items() if ident in ids]
        area = ("lesson" if ident in inline else "prediction" if ident in predictions else
                "experiment" if kind == "crossCheck" else
                "reserved" if q["familyId"] in reserved else "pool")
        row = dict(id=ident, kind=kind, area=area, papers=uses, topic=q["objectiveIds"][0],
                   diagnostic="diagnostic" in q["objectiveIds"], family=q["familyId"],
                   code=bool(q.get("code")), scenario=q.get("scenarioId"), flags=[],
                   level=q.get("knowledgeLevel", "unrated"), partial=q["grading"]["policy"] == "partial")
        if kind in ("single", "multiple"):
            row.update(signals(q["prompt"], q["options"], q["grading"]["correct"]))
        elif kind == "dropdown":
            row["slots"] = [signals(q["prompt"]+" "+s["text"], s["options"], [q["grading"]["matches"][s["id"]]])
                            for s in q["slots"]]
            row["flags"] = sorted({flag for s in row["slots"] for flag in s["flags"]})
        elif kind == "matching" and not q.get("reuse") and len(q["options"]) <= len(q["slots"]):
            row["flags"].append("forced last")
        elif kind == "sequence" and [o["id"] for o in q["options"]] == q["grading"]["correct"]:
            row["flags"].append("check initial order")
        elif kind == "crossCheck":
            row["flags"].append(f'{math.prod(len(s["options"]) for s in q["slots"])} combinations')
        if kind == "codeOutput":
            program = q["code"]["source"]
            if re.search(r"Task\.Delay\(|Thread\.Sleep\(", program):
                row["flags"].append("timing review")
            if re.search(r"^(why|which interface|is |what changes)", q["prompt"], re.I):
                row["flags"].append("output format")
            if re.search(r"how many", q["prompt"], re.I) and any(
                    x.lower() in ("true", "false") for x in q["grading"]["correct"]):
                row["flags"].append("count vs boolean")
        if kind == "single" and row["code"]:
            source = q["code"]["source"].lower()
            shared = [set(re.findall(r"[a-zA-Z_]{9,}", o["text"].lower())) &
                      set(re.findall(r"[a-zA-Z_]{9,}", source)) for o in q["options"]]
            if sum(map(bool, shared)) == 1 and next(
                    o["id"] for o, tokens in zip(q["options"], shared) if tokens) in q["grading"]["correct"]:
                row["flags"].append("code echo")
        if len(q.get("explanation", "").split()) < 15:
            row["flags"].append("brief feedback")
        rows.append(row)
    stops = []
    for obj in pack["objectives"]:
        oid = obj["id"]
        ls = [l for l in lessons if oid in l["objectiveIds"]]
        qs = [q for q in rows if q["topic"] == oid and q["area"] == "pool"]
        bs = Counter(b["kind"] for l in ls for b in l["blocks"])
        stops.append(dict(id=oid, lessons=len(ls), minutes=sum(l.get("minutes") or 0 for l in ls),
                          examples=bs["code"], inline=bs["question"], recall=bs["recall"],
                          families=len({q["family"] for q in qs}), pool=len(qs),
                          code=sum(q["code"] for q in qs), kinds=len({q["kind"] for q in qs})))
    return dict(version=pack["version"], questions=rows, stops=stops)


def summary(rows):
    singles = [r for r in rows if r["kind"] == "single"]
    return dict(total=len(rows), singles=len(singles),
                **{key: round(100*mean(r[key] for r in singles), 2) if singles else None
                   for key in ("chance", "longest", "shortest", "verbose", "echo", "nonabsolute", "qualified")})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline", type=Path, help="Earlier version of one course to compare by item ID")
    parser.add_argument("--html", type=Path, help="Save interactive report to a new HTML file")
    parser.add_argument("paths", nargs="*", type=Path, help="Compiled JSON packs, default four subject courses")
    args = parser.parse_args()
    data = {}
    base = json.loads(args.baseline.read_text(encoding="utf-8")) if args.baseline else None
    paths = args.paths or [Path("packs", name+".json") for name in COURSES]
    for path in paths + ([args.baseline] if base else []):
        pack = json.loads(path.read_text(encoding="utf-8"))
        label = f'{pack["id"]} {pack["version"]}'
        if label in data:
            parser.error(f"Duplicate input {label}")
        data[label] = analyze(pack)
        if base and base["id"] == pack["id"] and path != args.baseline:
            previous = {q["id"]: q for q in base["questions"]}
            for rec, q in zip(data[label]["questions"], pack["questions"]):
                old = previous.get(q["id"])
                rec["change"] = "new" if old is None else "unchanged" if old == q else "edited"
        data[label]["summary"] = summary(data[label]["questions"])
    if args.html:
        template = Path(__file__).with_suffix(".html").read_text(encoding="utf-8")
        with args.html.open("x", encoding="utf-8") as out:
            out.write(template.replace("__PACK_DATA__", json.dumps(data).replace("<", "\\u003c")))
    else:
        print(json.dumps(data, indent=2))


if __name__ == "__main__":
    main()
