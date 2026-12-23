"""Expenses and totals. Nothing here knows about files or the terminal."""
# lab:begin Milestone 1 and 3. Turn text into amounts and dates, filter expenses, add up categories.

from datetime import date
from decimal import Decimal, InvalidOperation


class TrackerError(Exception):
    """Something the user can understand and correct."""


def parse_amount(text):
    try:
        amount = Decimal(text.strip().replace(",", "."))
    except InvalidOperation:
        raise TrackerError(f"{text!r} is not an amount") from None
    if not amount.is_finite() or amount <= 0:
        raise TrackerError("the amount must be more than 0")
    if amount != amount.quantize(Decimal("0.01")):
        raise TrackerError("an amount has at most two decimals")
    return int(amount * 100)


def parse_date(text):
    try:
        return date.fromisoformat(text).isoformat()
    except ValueError:
        raise TrackerError(f"{text!r} is not a date such as 2026-12-31") from None


def parse_month(text):
    parse_date(f"{text}-01")
    return text


def select(expenses, month=None, category=None):
    chosen = [e for e in expenses if (month is None or e["date"].startswith(month)) and (category is None or e["category"] == category)]
    return sorted(chosen, key=lambda e: (e["date"], e["id"]))


def totals(expenses):
    sums = {}
    for expense in expenses:
        sums[expense["category"]] = sums.get(expense["category"], 0) + expense["cents"]
    return sorted(sums.items(), key=lambda pair: (-pair[1], pair[0]))


def money(cents):
    return f"{cents // 100}.{cents % 100:02d}"
# lab:end
