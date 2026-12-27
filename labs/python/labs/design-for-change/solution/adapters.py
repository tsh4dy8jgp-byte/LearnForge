"""The outside world: files and the screen."""

import csv

from core import Item, Order


class CsvOrders:
    """Reads orders from a CSV with the columns id, customer, kind and items such as tea:350:2;mug:800:1."""

    # lab:begin The reading part of legacy.py. Close the file with with.
    # lab:give def __init__(self, path):
    # lab:give     self.path = path
    # lab:give
    # lab:give def orders(self):
    # lab:give     raise NotImplementedError
    def __init__(self, path):
        self.path = path

    def orders(self):
        with open(self.path, encoding="utf-8", newline="") as file:
            for row in csv.DictReader(file):
                parts = (part.split(":") for part in row["items"].split(";"))
                items = tuple(Item(name, int(cents), int(count)) for name, cents, count in parts)
                yield Order(row["id"], row["customer"], row["kind"], items)
    # lab:end


class PrintNotifier:
    def notify(self, customer, text):
        # lab:begin
        print("MAIL", customer, text)
        # lab:end
