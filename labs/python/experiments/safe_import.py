"""Cross-check "A safe import": run all 27 programs in four situations.

python safe_import.py
"""

import itertools
import json
import os
import sys
import tempfile
from decimal import Decimal
from pathlib import Path

from compare import finish, options

AMOUNT = {"float": "float(text)", "comma": 'Decimal(text.replace(",", "."))', "zero": "float(text) if text.isdigit() else 0"}
MERGE = {"add": "stored + new", "new-wins": 'list({o["id"]: o for o in stored + new}.values())', "old-wins": 'list({o["id"]: o for o in new + stored}.values())'}
SAVE = {"direct": "path.write_text(text)", "replace": "temporary.write_text(text)\nos.replace(temporary, path)", "append": 'with open(path, "a") as f:\n    f.write(text)'}


class PowerCut(Exception):
    pass


class Cut(type(Path())):
    limit = None

    def write_text(self, text, *a, **k):
        if Cut.limit is not None:
            with open(self, "w") as f:
                f.write(text[: Cut.limit])
            raise PowerCut
        return super().write_text(text, *a, **k)


def program(path, rows, a, m, s, cut=False):
    temporary = Cut(str(path) + ".tmp")
    path = Cut(path)
    stored = json.loads(path.read_text()) if path.exists() else []
    new = [{"id": i, "amount": str(eval(AMOUNT[a], {"text": t, "Decimal": Decimal}))} for i, t in rows]
    orders = eval(MERGE[m], {"stored": stored, "new": new})
    text = json.dumps(orders)
    Cut.limit = 20 if cut else None
    try:
        if cut and s == "append":
            with open(path, "a") as f:
                f.write(text[:20])
            raise PowerCut
        exec(SAVE[s], {"path": path, "temporary": temporary, "os": os, "text": text, "open": open})
    finally:
        Cut.limit = None


MON = [("1", "12"), ("2", "7,25"), ("3", "4")]
FIX = [("2", "9")]
TUE = [("4", "10")]
SITS = {
    "first": ("The first evening", "Three orders arrive. One amount is written as 7,25.", [(MON, False)]),
    "again": ("The same file twice", "Somebody starts the script again with the same file.", [(MON, False), (MON, False)]),
    "corrected": ("A corrected amount", "The next file contains order 2 again, now with the amount 9.", [(MON, False), (FIX, False)]),
    "power-cut": ("Power cut while saving", "The power fails while Tuesday's order is being saved. The script starts again afterwards.", [(MON, False), (TUE, True), (TUE, False)]),
}


def simulate(a, m, s, runs):
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, "orders.json")
        try:
            for rows, cut in runs:
                try:
                    program(p, rows, a, m, s, cut)
                except PowerCut:
                    pass
            orders = json.loads(open(p).read())
        except (ValueError, ArithmeticError):
            return None
    return {"Orders": str(len(orders)), "Total": f"{sum(Decimal(o['amount']) for o in orders):.2f}"}


def question():
    expected = {k: simulate("comma", "new-wins", "replace", v[2]) for k, v in SITS.items()}
    assert expected == {
        "first": {"Orders": "3", "Total": "23.25"},
        "again": {"Orders": "3", "Total": "23.25"},
        "corrected": {"Orders": "3", "Total": "25.00"},
        "power-cut": {"Orders": "4", "Total": "33.25"},
    }, expected
    outcomes = []
    for a, m, s in itertools.product(AMOUNT, MERGE, SAVE):
        res = []
        for k, v in SITS.items():
            got = simulate(a, m, s, v[2])
            res.append({"situationId": k, "status": "crashed" if got is None else "right" if got == expected[k] else "wrong", "cells": got or {}})
        outcomes.append({"choice": {"amount": a, "merge": m, "save": s}, "results": res})
    q = {
        "id": "safe-import-check",
        "familyId": "safe-import-check",
        "kind": "crossCheck",
        "prompt": "The script runs every evening. Choose one piece of code for each part so that all four situations end with the right orders and the right total.",
        "objectiveIds": ["safe-import"],
        "options": [],
        "slots": [
            {"id": "amount", "text": "amounts.py", "options": [{"id": k, "text": v} for k, v in AMOUNT.items()]},
            {"id": "merge", "text": "orders.py", "options": [{"id": k, "text": v} for k, v in MERGE.items()]},
            {"id": "save", "text": "storage.py", "options": [{"id": k, "text": v} for k, v in SAVE.items()]},
        ],
        "selectCount": 0,
        "reuse": False,
        "grading": {"policy": "partial", "correct": [], "matches": {"amount": "comma", "merge": "new-wins", "save": "replace"}},
        "explanation": "Read the amount exactly, keep one order for each ID and let the newest win, and make the new file visible in one step.",
        "crossCheck": {
            "minutes": 30,
            "parts": [
                {
                    "slotId": "amount",
                    "objectiveIds": ["numbers-and-text"],
                    "language": "python",
                    "before": "def read_amount(text):\n    return",
                    "after": "",
                    "feedback": {
                        "float": "float() cannot read 7,25, so the script stops before it saves anything.",
                        "comma": "The comma becomes a point, and Decimal keeps the amount exact.",
                        "zero": "Nothing crashes, but 7,25 became 0. The total is too low and nobody is told.",
                    },
                },
                {
                    "slotId": "merge",
                    "objectiveIds": ["dictionaries-and-sets"],
                    "language": "python",
                    "before": "def combine(stored, new):\n    return",
                    "after": "",
                    "feedback": {
                        "add": "The same orders are added again on every run.",
                        "new-wins": "One order for each ID, and the later entry replaces the earlier one.",
                        "old-wins": "Each order counts once, but the stored version wins, so the correction is lost.",
                    },
                },
                {
                    "slotId": "save",
                    "objectiveIds": ["files-and-formats"],
                    "language": "python",
                    "before": "text = json.dumps(orders)",
                    "after": "",
                    "feedback": {
                        "direct": "This works until the power fails in the middle. Then half a file is left, and the next run cannot read it.",
                        "replace": "The old file stays complete until the new one is ready.",
                        "append": "A second JSON text is added after the first one. The file can no longer be read.",
                    },
                },
            ],
            "columns": ["Orders", "Total"],
            "situations": [{"id": k, "title": v[0], "when": v[1], "expected": expected[k]} for k, v in SITS.items()],
            "outcomes": outcomes,
        },
    }
    return q


if __name__ == "__main__":
    sys.exit(finish(question(), options(__doc__).parse_args().write))
