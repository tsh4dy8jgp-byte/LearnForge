"""A checkout whose parts can be exchanged."""

import json
from pathlib import Path
from typing import Protocol


class PaymentError(Exception):
    pass


# lab:begin 1. Write the protocols Payment and Store.
# lab:give class Payment(Protocol):
# lab:give     ...
# lab:give
# lab:give
# lab:give class Store(Protocol):
# lab:give     ...
class Payment(Protocol):
    def charge(self, cents: int) -> str: ...


class Store(Protocol):
    def save(self, record: dict) -> None: ...

    def all(self) -> list[dict]: ...
# lab:end


# lab:begin 2 to 6. Write MemoryStore, JsonStore, PayLater, WithFee, Fallback and Checkout.
class MemoryStore:
    def __init__(self):
        self._records = []

    def save(self, record):
        self._records.append(record)

    def all(self):
        return list(self._records)


class JsonStore:
    """One JSON object in each line, so that saving only appends."""

    def __init__(self, path):
        self._path = Path(path)

    def save(self, record):
        with open(self._path, "a", encoding="utf-8") as file:
            file.write(json.dumps(record) + "\n")

    def all(self):
        if not self._path.exists():
            return []
        return [json.loads(line) for line in self._path.read_text(encoding="utf-8").splitlines()]


class PayLater:
    def __init__(self, limit):
        self._limit, self._count = limit, 0

    def charge(self, cents):
        if cents > self._limit:
            raise PaymentError(f"{cents} is above the limit of {self._limit}")
        self._count += 1
        return f"invoice-{self._count}"


class WithFee:
    def __init__(self, payment, percent):
        self._payment, self._percent = payment, percent

    def charge(self, cents):
        fee = -(-cents * self._percent // 100)
        return self._payment.charge(cents + fee)


class Fallback:
    def __init__(self, first, second):
        self._first, self._second = first, second

    def charge(self, cents):
        try:
            return self._first.charge(cents)
        except PaymentError:
            return self._second.charge(cents)


class Checkout:
    def __init__(self, payment, store, now):
        self._payment, self._store, self._now = payment, store, now

    def buy(self, cents):
        reference = self._payment.charge(cents)
        self._store.save({"reference": reference, "cents": cents, "at": self._now()})
        return reference
# lab:end
