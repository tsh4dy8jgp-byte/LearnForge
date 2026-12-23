import random
import re
import sqlite3
import unittest
from pathlib import Path

HERE = Path(__file__).parent / "solution"


def queries(text):
    parts = re.split(r"^-- (\d+)\..*$", text, flags=re.M)
    return {int(number): "\n".join(line for line in body.splitlines() if not line.strip().startswith("--")).strip() for number, body in zip(parts[1::2], parts[2::2])}


def database(seed=None):
    db = sqlite3.connect(":memory:")
    db.executescript((HERE / "schema.sql").read_text(encoding="utf-8"))
    if seed is None:
        db.executescript((HERE / "data.sql").read_text(encoding="utf-8"))
        return db
    rnd = random.Random(seed)
    db.executemany("INSERT INTO station VALUES (?, ?, ?)", [(n, f"Station {n}", rnd.choice(["Graz", "Linz", "Wels"])) for n in range(1, 7)])
    db.executemany("INSERT INTO bike VALUES (?, ?, ?)", [(n, rnd.choice(["City", "Cargo", "Electric", "Folding"]), rnd.choice([None, 1, 2])) for n in range(1, 9)])
    db.executemany("INSERT INTO customer VALUES (?, ?, ?)", [(n, f"C{n}", rnd.choice([None, "Graz"])) for n in range(1, 13)])
    db.executemany("INSERT INTO ride VALUES (?, ?, ?, ?, ?, ?, ?)", [(n, rnd.randint(1, 10), rnd.randint(1, 8), rnd.randint(1, 5), f"2026-0{rnd.randint(2, 4)}-{rnd.randint(1, 9):02} 10:00",
                    rnd.randint(1, 9) * 10, rnd.randint(1, 9) * 100) for n in range(1, 31)])
    return db


class SqlBasics(unittest.TestCase):
    mine, model = queries(Path("queries.sql").read_text(encoding="utf-8")), queries((HERE / "queries.sql").read_text(encoding="utf-8"))

    def check(self, number):
        query = self.mine.get(number, "")
        if not query:
            raise NotImplementedError
        for seed in (None, 1, 2, 3):
            db = database(seed)
            expected = db.execute(self.model[number]).fetchall()
            found = db.execute(query).fetchall()
            where = "the example data" if seed is None else "other data"
            self.assertEqual(sorted(found, key=str), sorted(expected, key=str), f"\nwrong rows for {where}")
            self.assertEqual(found, expected, f"\nright rows in the wrong order for {where}")


for number, title in enumerate(("Stations in order", "Long rides", "Unknown city", "Rides for each day", "Rides with names", "Customers with 0 rides", "Earnings in March",
                                "Average for each model", "Never on an electric bike", "Above the average", "Longest ride", "Running sum"), start=1):
    def step(self, number=number):
        self.check(number)

    step.__doc__ = f"{number}. {title}"
    setattr(SqlBasics, f"test_{number:02}", step)
