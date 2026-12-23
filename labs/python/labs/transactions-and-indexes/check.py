import sqlite3
import tempfile
import threading
import time
import unittest
from pathlib import Path

import tickets as t


class TransactionsAndIndexes(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.path = Path(self.folder.name, "tickets.db")
        self.db = t.connect(self.path)
        self.db.executescript(t.SCHEMA)
        self.db.executemany("INSERT INTO event (id, name, city, day, free) VALUES (?, ?, ?, ?, ?)", [(1, "Concert", "Graz", "2026-05-01", 5), (2, "Play", "Linz", "2026-05-02", 1), (3, "Talk", "Graz", "2026-05-03", 0)])
        self.db.commit()

    def tearDown(self):
        self.db.close()
        self.folder.cleanup()

    def value(self, sql, *values):
        other = sqlite3.connect(self.path, timeout=10)
        try:
            return other.execute(sql, values).fetchone()[0]
        finally:
            other.close()

    def free(self, event):
        return self.value("SELECT free FROM event WHERE id = ?", event)

    def together(self, work, count=12):
        """Run work(db) in many threads that start at the same moment. Return all results."""
        barrier, results = threading.Barrier(count), []

        def run():
            db = t.connect(self.path)
            try:
                barrier.wait()
                results.append(work(db))
            except Exception as error:
                results.append(error)
            finally:
                db.close()

        threads = [threading.Thread(target=run) for _ in range(count)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        return results

    def test_connect(self):
        """1. connect: foreign keys, WAL, waiting"""
        self.assertEqual([self.db.execute(f"PRAGMA {name}").fetchone()[0] for name in ("foreign_keys", "journal_mode", "busy_timeout")], [1, "wal", 10000])
        self.assertIsNone(self.db.isolation_level)

    def test_buy(self):
        """2. buy: twelve people, five places"""
        results = self.together(lambda db: t.buy(db, 1, "Ana", "2026-03-01"))
        self.assertFalse([r for r in results if isinstance(r, Exception)], results)
        numbers = [r for r in results if r is not None]
        self.assertEqual((len(numbers), len(set(numbers)), self.free(1)), (5, 5, 0))
        self.assertEqual(self.value("SELECT COUNT(*) FROM booking"), 5)

    def test_buy_is_whole(self):
        """2. buy: if the booking cannot be written, the place stays free"""
        with self.assertRaises(sqlite3.IntegrityError):
            t.buy(self.db, 1, None, "2026-03-01")
        self.assertEqual(self.free(1), 5)

    def test_cancel(self):
        """3. cancel: gives back one place, even for twelve clicks"""
        number = t.buy(self.db, 2, "Ben", "2026-03-01")
        self.assertEqual(self.free(2), 0)
        results = self.together(lambda db: t.cancel(db, number))
        self.assertEqual((sorted(map(str, results)), self.free(2)), (["False"] * 11 + ["True"], 1))
        self.assertFalse(t.cancel(self.db, 999))

    def test_transfer(self):
        """4. transfer_booking: all or nothing"""
        number = t.buy(self.db, 1, "Ben", "2026-03-01")
        with self.assertRaises(t.Full):
            t.transfer_booking(self.db, number, 3)
        self.assertEqual((self.free(1), self.free(3), self.value("SELECT event_id FROM booking WHERE id = ?", number)), (4, 0, 1))
        t.transfer_booking(self.db, number, 2)
        self.assertEqual((self.free(1), self.free(2), self.value("SELECT event_id FROM booking WHERE id = ?", number)), (5, 0, 2))

    def test_rename(self):
        """5. rename_event: the slower change is refused"""
        self.assertEqual((t.rename_event(self.db, 1, "New", 1), t.rename_event(self.db, 1, "Late", 1), t.rename_event(self.db, 1, "Again", 2)), (True, False, True))
        self.assertEqual(self.value("SELECT name || version FROM event WHERE id = 1"), "Again3")

    def test_indexes(self):
        """6. create_indexes: no query reads a whole table"""
        t.create_indexes(self.db)
        count = self.value("SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND sql IS NOT NULL")
        self.assertTrue(1 <= count <= 3, f"you have {count} indexes")
        for name, query in t.QUERIES.items():
            plan = " / ".join(row[3] for row in self.db.execute("EXPLAIN QUERY PLAN " + query, ("x",) * query.count("?")))
            self.assertTrue("SCAN" not in plan and "TEMP B-TREE" not in plan, f"{name}: {plan}")

    def test_import(self):
        """7. import_bookings: 20,000 rows quickly, or none"""
        rows = [(1, f"c{n}", "2026-03-01") for n in range(20_000)]
        with self.assertRaises(sqlite3.IntegrityError):
            t.import_bookings(self.db, [*rows[:50], (99, "x", "2026-03-01")])
        self.assertEqual(self.value("SELECT COUNT(*) FROM booking"), 0)
        start = time.perf_counter()
        self.assertEqual(t.import_bookings(self.db, rows), 20_000)
        self.assertLess(time.perf_counter() - start, 3)
        self.assertEqual(self.value("SELECT COUNT(*) FROM booking"), 20_000)
