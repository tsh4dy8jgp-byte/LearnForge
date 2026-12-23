import contextlib
import io
import os
import tempfile
import unittest
from pathlib import Path

import sqlalchemy as sa
from alembic import command
from alembic.config import Config

CUSTOMERS = [(1, "Ana Maria Berg", "ana@example.org"), (2, " Ben Lang ", "BEN@example.org"), (3, "Cher", "cher@example.org"),
             (4, "Benjamin Lang", " ben@Example.org"), (5, "B. Lang", "ben@example.org")]
PURCHASES = [(1, 1, 500), (2, 2, 100), (3, 4, 200), (4, 5, 300), (5, 5, 50)]


class Migrations(unittest.TestCase):
    """Uses SQLite. With LAB_DATABASE_URL it creates a database of its own on that PostgreSQL server and removes it afterwards."""

    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        url = os.environ.get("LAB_DATABASE_URL")
        if url:
            name, admin = f"learnforge_lab_{os.getpid()}", sa.create_engine(url, isolation_level="AUTOCOMMIT")
            with admin.connect() as connection:
                connection.execute(sa.text(f"DROP DATABASE IF EXISTS {name}"))
                connection.execute(sa.text(f"CREATE DATABASE {name}"))
            self.addCleanup(lambda: self.drop(admin, name))
            url = sa.make_url(url).set(database=name).render_as_string(hide_password=False)
        os.environ["SHOP_DATABASE_URL"] = url or f"sqlite:///{Path(self.folder.name, 'shop.db')}"
        self.config = Config("alembic.ini", stdout=io.StringIO())
        self.engine = sa.create_engine(os.environ["SHOP_DATABASE_URL"])
        self.addCleanup(self.engine.dispose)
        command.upgrade(self.config, "0001")
        with self.engine.begin() as connection:
            connection.execute(sa.text("INSERT INTO customer (id, full_name, email) VALUES (:id, :name, :email)"), [dict(zip(("id", "name", "email"), row)) for row in CUSTOMERS])
            connection.execute(sa.text("INSERT INTO purchase (id, customer_id, cents) VALUES (:id, :customer, :cents)"), [dict(zip(("id", "customer", "cents"), row)) for row in PURCHASES])

    @staticmethod
    def drop(admin, name):
        with admin.connect() as connection:
            connection.execute(sa.text(f"DROP DATABASE {name} WITH (FORCE)"))
        admin.dispose()

    def rows(self, sql):
        with self.engine.connect() as connection:
            return [tuple(row) for row in connection.execute(sa.text(sql))]

    def columns(self):
        return {column["name"]: column["nullable"] for column in sa.inspect(self.engine).get_columns("customer")}

    def test_city(self):
        """2. 0002: city with an index, forwards and backwards"""
        command.upgrade(self.config, "0002")
        self.assertTrue(self.columns()["city"])
        self.assertIn(["city"], [index["column_names"] for index in sa.inspect(self.engine).get_indexes("customer")])
        command.downgrade(self.config, "0001")
        self.assertEqual((set(self.columns()), len(self.rows("SELECT * FROM customer"))), ({"id", "full_name", "email"}, 5))

    def test_expand(self):
        """3. 0003: names are split, full_name is still there"""
        command.upgrade(self.config, "0003")
        self.assertEqual(self.rows("SELECT first_name, last_name FROM customer ORDER BY id"), [("Ana Maria", "Berg"), ("Ben", "Lang"), ("", "Cher"), ("Benjamin", "Lang"), ("B.", "Lang")])
        columns = self.columns()
        self.assertTrue("full_name" in columns and columns["first_name"], "the old program does not fill the new columns, so they may be empty")

    def test_contract(self):
        """4. 0004: full_name disappears, and the downgrade brings it back"""
        command.upgrade(self.config, "0004")
        columns = self.columns()
        self.assertEqual((columns.get("first_name"), columns.get("last_name"), "full_name" in columns), (False, False, False))
        command.downgrade(self.config, "0003")
        self.assertEqual(self.rows("SELECT full_name FROM customer ORDER BY id"), [("Ana Maria Berg",), ("Ben Lang",), ("Cher",), ("Benjamin Lang",), ("B. Lang",)])
        self.assertFalse(self.columns()["full_name"])

    def test_unique(self):
        """5. 0005: customers are merged and no purchase is lost"""
        command.upgrade(self.config, "head")
        self.assertEqual(self.rows("SELECT id, email FROM customer ORDER BY id"), [(1, "ana@example.org"), (2, "ben@example.org"), (3, "cher@example.org")])
        self.assertEqual(self.rows("SELECT id, customer_id, cents FROM purchase ORDER BY id"), [(1, 1, 500), (2, 2, 100), (3, 2, 200), (4, 2, 300), (5, 2, 50)])
        with self.assertRaises(sa.exc.IntegrityError), self.engine.begin() as connection:
            connection.execute(sa.text("INSERT INTO customer (id, first_name, last_name, email) VALUES (9, 'X', 'Y', 'ana@example.org')"))

    def test_same(self):
        """6. alembic check: the models and the migrations agree"""
        command.upgrade(self.config, "head")
        with contextlib.redirect_stdout(io.StringIO()):
            command.check(self.config)
        command.downgrade(self.config, "base")
        self.assertEqual(set(sa.inspect(self.engine).get_table_names()) - {"alembic_version"}, set())
