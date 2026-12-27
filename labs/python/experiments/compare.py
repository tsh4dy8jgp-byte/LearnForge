"""Shared end of the experiments: compare the measured question with the one in the course, or write it to a file."""

import argparse
import json
from pathlib import Path

PACK = Path(__file__).resolve().parents[3] / "packs" / "python.json"


def options(description: str) -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=description, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--write", metavar="FILE", help="write the question to a file instead of comparing it with the course")
    return parser


def finish(question: dict, write: str | None) -> int:
    outcomes = question["crossCheck"]["outcomes"]
    good = [outcome["choice"] for outcome in outcomes if all(result["status"] == "right" for result in outcome["results"])]
    print(f"{len(outcomes)} combinations, right in every situation: {good}")
    if good != [question["grading"]["matches"]]:
        print("The key is not the only combination that is always right.")
        return 1
    if write:
        Path(write).write_text(json.dumps(question, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        return 0
    course = next(q for q in json.loads(PACK.read_text(encoding="utf-8"))["questions"] if q["id"] == question["id"])
    if course["crossCheck"]["outcomes"] == outcomes:
        print("The course shows the same results.")
        return 0
    known = {json.dumps(o["choice"]): o["results"] for o in course["crossCheck"]["outcomes"]}
    for outcome in outcomes:
        if known.get(key := json.dumps(outcome["choice"])) != outcome["results"]:
            print(f"Different: {key}\n  measured {outcome['results']}\n  course   {known.get(key)}")
    return 1
