"""Arguments and messages."""
# lab:begin Milestone 1 to 4. One function for each command keeps this file short.

import argparse
import sys
from datetime import date

from tracker import core, storage


def add(args):
    data = storage.load()
    expense = {
        "id": data["next_id"],
        "date": core.parse_date(args.date) if args.date else date.today().isoformat(),
        "category": args.category.strip(),
        "cents": core.parse_amount(args.amount),
        "note": args.note,
    }
    if not expense["category"]:
        raise core.TrackerError("the category must not be empty")
    data["expenses"].append(expense)
    data["next_id"] += 1
    storage.save(data)
    print(f"Added {expense['id']}")


def chosen(args):
    month = core.parse_month(args.month) if args.month else None
    return core.select(storage.load()["expenses"], month, getattr(args, "category", None))


def show(args):
    expenses = chosen(args)
    if not expenses:
        print("No expenses")
    for e in expenses:
        print("  ".join([str(e["id"]), e["date"], e["category"], core.money(e["cents"]), e["note"]]).rstrip())


def summary(args):
    expenses = chosen(args)
    if not expenses:
        print("No expenses")
        return
    for category, cents in core.totals(expenses):
        print(f"{category}  {core.money(cents)}")
    print(f"total  {core.money(sum(e['cents'] for e in expenses))}")


def delete(args):
    data = storage.load()
    kept = [e for e in data["expenses"] if str(e["id"]) != args.id]
    if len(kept) == len(data["expenses"]):
        raise core.TrackerError(f"there is no expense {args.id}")
    data["expenses"] = kept
    storage.save(data)
    print(f"Deleted {args.id}")


def build_parser():
    parser = argparse.ArgumentParser(prog="tracker", description="Record expenses and see where the money goes.")
    commands = parser.add_subparsers(dest="command", required=True)
    sub = commands.add_parser("add", help="record an expense")
    sub.add_argument("amount")
    sub.add_argument("category")
    sub.add_argument("note", nargs="?", default="")
    sub.add_argument("--date", help="YYYY-MM-DD, today if left out")
    sub.set_defaults(run=add)
    sub = commands.add_parser("list", help="show expenses")
    sub.add_argument("--month", help="YYYY-MM")
    sub.add_argument("--category")
    sub.set_defaults(run=show)
    sub = commands.add_parser("summary", help="add up by category")
    sub.add_argument("--month", help="YYYY-MM")
    sub.set_defaults(run=summary)
    sub = commands.add_parser("delete", help="remove one expense")
    sub.add_argument("id")
    sub.set_defaults(run=delete)
    return parser


def main(arguments=None):
    args = build_parser().parse_args(arguments)
    try:
        args.run(args)
    except core.TrackerError as error:
        print(f"error: {error}", file=sys.stderr)
        return 1
    return 0
# lab:end
