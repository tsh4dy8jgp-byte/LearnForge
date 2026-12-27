"""Import orders from a messy CSV file."""

import csv
import json
import os
from collections import deque
from decimal import Decimal, InvalidOperation
from pathlib import Path


def read_rows(path):
    """Yield (line_number, row) for every data row. The header is line 1. Skip empty rows."""
    # lab:begin yield gives one value to the caller and continues later. csv.DictReader has a line_num.
    with open(path, newline="", encoding="utf-8") as file:
        reader = csv.DictReader(file)
        for row in reader:
            if any(row.values()):
                yield reader.line_num, row
    # lab:end


def clean(row):
    """Return {"id": int, "customer": str, "cents": int} or raise ValueError with a helpful message."""
    # lab:begin Messages: id 'x' is not a number / customer is missing / amount 'free' is not a number
    try:
        number = int(row["id"])
    except ValueError:
        raise ValueError(f"id {row['id']!r} is not a number") from None
    customer = row["customer"].strip()
    if not customer:
        raise ValueError("customer is missing")
    try:
        cents = int(Decimal(row["amount"].replace(",", ".")) * 100)
    except InvalidOperation:
        raise ValueError(f"amount {row['amount']!r} is not a number") from None
    return {"id": number, "customer": customer, "cents": cents}
    # lab:end


def load(path):
    """Return (good, bad): the clean rows, and texts such as "line 4: customer is missing"."""
    # lab:begin
    good, bad = [], []
    for line, row in read_rows(path):
        try:
            good.append(clean(row))
        except ValueError as error:
            bad.append(f"line {line}: {error}")
    return good, bad
    # lab:end


def write_report(path, good, bad):
    """Write JSON with rows, total_cents, customers (sorted, unique) and refused. Never leave half a file."""
    # lab:begin Write to a temporary file in the same folder and finish with os.replace.
    path = Path(path)
    report = {
        "rows": len(good),
        "total_cents": sum(row["cents"] for row in good),
        "customers": sorted({row["customer"] for row in good}),
        "refused": bad,
    }
    temporary = path.with_name(path.name + ".tmp")
    temporary.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    os.replace(temporary, path)
    # lab:end


def tail(path, count):
    """Return the last lines of a text file, without line ends and without loading the whole file."""
    # lab:begin A deque with maxlen forgets the oldest entry by itself.
    with open(path, encoding="utf-8") as file:
        return list(deque((line.rstrip("\n") for line in file), maxlen=count))
    # lab:end


if __name__ == "__main__":
    good_rows, bad_rows = load("orders.csv")
    write_report("report.json", good_rows, bad_rows)
    print(Path("report.json").read_text(encoding="utf-8"))
