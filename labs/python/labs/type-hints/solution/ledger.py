"""A ledger without type hints. Add them, and fix the three bugs that mypy --strict finds."""

# lab:begin Add type hints everywhere. Then fix what the checker finds in describe, notes and balance.
# lab:give from dataclasses import dataclass
# lab:give
# lab:give
# lab:give @dataclass(frozen=True)
# lab:give class Entry:
# lab:give     id: int
# lab:give     kind: str
# lab:give     cents: int
# lab:give     note: "str | None" = None
# lab:give
# lab:give
# lab:give def find(entries, entry_id):
# lab:give     for entry in entries:
# lab:give         if entry.id == entry_id:
# lab:give             return entry
# lab:give     return None
# lab:give
# lab:give
# lab:give def describe(entries, entry_id):
# lab:give     """Return "3: income 5.00", or "3: not found"."""
# lab:give     entry = find(entries, entry_id)
# lab:give     return f"{entry.id}: {entry.kind} {entry.cents / 100:.2f}"
# lab:give
# lab:give
# lab:give def notes(entries):
# lab:give     """Return all notes in capitals. Entries without a note give no text."""
# lab:give     return [entry.note.upper() for entry in entries]
# lab:give
# lab:give
# lab:give def balance(entries):
# lab:give     """Income minus expenses, in cents."""
# lab:give     total = 0
# lab:give     for entry in entries:
# lab:give         total += entry.cents if entry.kind == "income" else -entry.cents
# lab:give     return str(total)
# lab:give
# lab:give
# lab:give def largest(items, key):
# lab:give     """Return the item with the largest key, or None without items."""
# lab:give     best = None
# lab:give     for item in items:
# lab:give         if best is None or key(item) > key(best):
# lab:give             best = item
# lab:give     return best
from collections.abc import Callable, Iterable
from dataclasses import dataclass
from typing import Literal


@dataclass(frozen=True)
class Entry:
    id: int
    kind: Literal["income", "expense"]
    cents: int
    note: str | None = None


def find(entries: Iterable[Entry], entry_id: int) -> Entry | None:
    for entry in entries:
        if entry.id == entry_id:
            return entry
    return None


def describe(entries: Iterable[Entry], entry_id: int) -> str:
    """Return "3: income 5.00", or "3: not found"."""
    entry = find(entries, entry_id)
    if entry is None:
        return f"{entry_id}: not found"
    return f"{entry.id}: {entry.kind} {entry.cents / 100:.2f}"


def notes(entries: Iterable[Entry]) -> list[str]:
    """Return all notes in capitals. Entries without a note give no text."""
    return [entry.note.upper() for entry in entries if entry.note is not None]


def balance(entries: Iterable[Entry]) -> int:
    """Income minus expenses, in cents."""
    total = 0
    for entry in entries:
        total += entry.cents if entry.kind == "income" else -entry.cents
    return total


def largest[T](items: Iterable[T], key: Callable[[T], int]) -> T | None:
    """Return the item with the largest key, or None without items."""
    best: T | None = None
    for item in items:
        if best is None or key(item) > key(best):
            best = item
    return best
# lab:end
