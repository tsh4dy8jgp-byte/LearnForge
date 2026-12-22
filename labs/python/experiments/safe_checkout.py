"""Cross-check "A safe checkout": run all 27 versions of the checkout on PostgreSQL in four situations.

    LAB_DATABASE_URL=postgresql://postgres:postgres@127.0.0.1:5432/postgres python safe_checkout.py

It creates the database safe_checkout_experiment on that server and removes it at the end.
"""

import itertools
import os
import sys
import textwrap
import threading

import psycopg
from psycopg.conninfo import make_conninfo

from compare import finish, options

SERVER = os.environ.get("LAB_DATABASE_URL", "").replace("+psycopg", "")
DATABASE = "safe_checkout_experiment"
URL = make_conninfo(SERVER, dbname=DATABASE)

REPEAT = {
    "every": 'db.execute("INSERT INTO orders (customer) VALUES (%s)", [customer])',
    "similar": 'if db.execute("SELECT 1 FROM orders WHERE customer = %s", [customer]).fetchone():\n    return "ok"\ndb.execute("INSERT INTO orders (customer) VALUES (%s)", [customer])',
    "unique": 'if db.execute("INSERT INTO orders (customer, key) VALUES (%s, %s) ON CONFLICT (key) DO NOTHING", [customer, key]).rowcount == 0:\n    return "ok"',
}
STOCK = {
    "check": 'stock = db.execute("SELECT stock FROM tea").fetchone()[0]\nif stock < 1:\n    raise SoldOut\ndb.execute("UPDATE tea SET stock = %s", [stock - 1])',
    "atomic": 'if db.execute("UPDATE tea SET stock = stock - 1 WHERE stock > 0").rowcount == 0:\n    raise SoldOut',
    "blind": 'db.execute("UPDATE tea SET stock = stock - 1")',
}
MAIL = {
    "before": "mailer.send(customer)\ndb.commit()",
    "after": "db.commit()\nmailer.send(customer)",
    "outbox": 'db.execute("INSERT INTO outbox (customer) VALUES (%s)", [customer])\ndb.commit()',
}


class SoldOut(Exception):
    pass


class Mailer:
    def __init__(self):
        self.sent, self.up = [], True

    def send(self, to):
        if not self.up:
            raise ConnectionError("mail server is down")
        self.sent.append(to)


class Db:
    """A real connection. Before each UPDATE two simultaneous buyers wait for each other."""

    def __init__(self, barrier):
        self.c, self.barrier = psycopg.connect(URL), barrier

    def execute(self, sql, args=None):
        if self.barrier and sql.startswith("UPDATE tea"):
            try:
                self.barrier.wait(3)
            except threading.BrokenBarrierError:
                pass
        return self.c.execute(sql, args)

    def commit(self):
        self.c.commit()


def simulate(r, s, m, situation):
    body = "\n".join([REPEAT[r], STOCK[s], MAIL[m], 'return "ok"'])
    space = {"SoldOut": SoldOut}
    exec("def checkout(db, mailer, customer, key):\n" + textwrap.indent(body, "    "), space)
    mailer = Mailer()
    start = {"twice-on-purpose": 5, "last-piece": 1, "lost-answer": 5, "mail-down": 5}[situation]
    with psycopg.connect(URL) as c:
        c.execute("DROP TABLE IF EXISTS orders, tea, outbox")
        c.execute("CREATE TABLE tea (stock int)")
        c.execute("CREATE TABLE orders (id serial primary key, customer text, key text UNIQUE)")
        c.execute("CREATE TABLE outbox (id serial primary key, customer text)")
        c.execute("INSERT INTO tea VALUES (%s)", [start])

    def buy(customer, key, barrier=None):
        db = Db(barrier)
        try:
            space["checkout"](db, mailer, customer, key)
        except (SoldOut, ConnectionError):
            pass
        finally:
            db.c.rollback()
            db.c.close()

    def worker():
        with psycopg.connect(URL) as c:
            for id, customer in c.execute("SELECT id, customer FROM outbox ORDER BY id").fetchall():
                mailer.send(customer)
                c.execute("DELETE FROM outbox WHERE id = %s", [id])

    if situation == "twice-on-purpose":
        buy("Ana", "k1")
        buy("Ana", "k2")
    if situation == "last-piece":
        b = threading.Barrier(2)
        ts = [threading.Thread(target=buy, args=(n, k, b)) for n, k in (("Ana", "k1"), ("Ben", "k2"))]
        [t.start() for t in ts]
        [t.join() for t in ts]
    if situation == "lost-answer":
        buy("Ana", "k1")
        buy("Ana", "k1")
    if situation == "mail-down":
        mailer.up = False
        buy("Ana", "k1")
        mailer.up = True
    worker()
    with psycopg.connect(URL) as c:
        return {
            "Orders": str(c.execute("SELECT count(*) FROM orders").fetchone()[0]),
            "Stock": str(c.execute("SELECT stock FROM tea").fetchone()[0]),
            "Mails": str(len(mailer.sent)),
        }


SITS = {
    "twice-on-purpose": ("Two purchases", "Five pieces are in stock. Ana buys one, and an hour later another one."),
    "last-piece": ("The last piece", "One piece is left. Ana and Ben click at the same moment."),
    "lost-answer": ("The answer gets lost", "Five pieces are in stock. Ana's phone loses the connection and sends the same request again, with the same key."),
    "mail-down": ("The mail server is down", "Five pieces are in stock. Ana buys one while the mail server does not answer. A minute later it is back."),
}


def question():
    expected = {k: simulate("unique", "atomic", "outbox", k) for k in SITS}
    assert expected == {
        "twice-on-purpose": {"Orders": "2", "Stock": "3", "Mails": "2"},
        "last-piece": {"Orders": "1", "Stock": "0", "Mails": "1"},
        "lost-answer": {"Orders": "1", "Stock": "4", "Mails": "1"},
        "mail-down": {"Orders": "1", "Stock": "4", "Mails": "1"},
    }, expected
    outcomes = []
    for r, s, m in itertools.product(REPEAT, STOCK, MAIL):
        res = []
        for k in SITS:
            got = simulate(r, s, m, k)
            assert got == simulate(r, s, m, k), "not deterministic"
            res.append({"situationId": k, "status": "right" if got == expected[k] else "wrong", "cells": got})
        outcomes.append({"choice": {"repeat": r, "stock": s, "mail": m}, "results": res})
    with psycopg.connect(URL) as c:
        c.execute("DROP TABLE orders, tea, outbox")
    q = {
        "id": "safe-checkout-check",
        "familyId": "safe-checkout-check",
        "kind": "crossCheck",
        "prompt": "A checkout does three things in one function. Choose one piece of code for each part so that orders, stock and mails are right in all four situations.",
        "objectiveIds": ["safe-checkout"],
        "options": [],
        "slots": [
            {"id": "repeat", "text": "1. Save the order", "options": [{"id": k, "text": v} for k, v in REPEAT.items()]},
            {"id": "stock", "text": "2. Reduce the stock", "options": [{"id": k, "text": v} for k, v in STOCK.items()]},
            {"id": "mail", "text": "3. Commit and send the mail", "options": [{"id": k, "text": v} for k, v in MAIL.items()]},
        ],
        "selectCount": 0,
        "reuse": False,
        "grading": {"policy": "partial", "correct": [], "matches": {"repeat": "unique", "stock": "atomic", "mail": "outbox"}},
        "explanation": "A unique key makes a repeated request harmless, one UPDATE with a condition protects the last piece, and an outbox keeps the mail together with the order.",
        "crossCheck": {
            "minutes": 30,
            "parts": [
                {
                    "slotId": "repeat",
                    "objectiveIds": ["rest-apis"],
                    "language": "python",
                    "before": "def checkout(db, mailer, customer, key):",
                    "after": "",
                    "feedback": {
                        "every": "Each request becomes an order, also the repeated one.",
                        "similar": "The repeated request is recognised, but so is a second purchase on purpose.",
                        "unique": "The database accepts each key once. A repetition changes nothing.",
                    },
                },
                {
                    "slotId": "stock",
                    "objectiveIds": ["transactions-and-indexes"],
                    "language": "python",
                    "before": "",
                    "after": "",
                    "feedback": {
                        "check": "Both buyers read 1 before either of them writes. Both get the last piece.",
                        "atomic": "The database checks and writes in one step. The second buyer finds nothing left.",
                        "blind": "Nobody asks whether something is left. The stock becomes negative.",
                    },
                },
                {
                    "slotId": "mail",
                    "objectiveIds": ["caching-and-jobs"],
                    "language": "python",
                    "before": "",
                    "after": 'return "ok"',
                    "feedback": {
                        "before": "If the mail server is down, the exception comes before the commit, and the order is lost.",
                        "after": "The order is saved, but if the mail server is down nobody sends the mail later.",
                        "outbox": "Order and mail are saved together. The worker sends the mail as soon as the server is back.",
                    },
                },
            ],
            "columns": ["Orders", "Stock", "Mails"],
            "situations": [{"id": k, "title": v[0], "when": v[1], "expected": expected[k]} for k, v in SITS.items()],
            "outcomes": outcomes,
        },
    }
    return q


def main():
    arguments = options(__doc__).parse_args()
    if not SERVER:
        raise SystemExit("Set LAB_DATABASE_URL to a PostgreSQL server for tests.")
    with psycopg.connect(SERVER, autocommit=True) as server:
        server.execute(f"CREATE DATABASE {DATABASE}")
        try:
            measured = question()
        finally:
            server.execute(f"DROP DATABASE {DATABASE} WITH (FORCE)")
    return finish(measured, arguments.write)


if __name__ == "__main__":
    sys.exit(main())
