import time
import unittest

import report as m


def expected(rows):
    groups = {}
    for name, customer, cents in rows:
        groups.setdefault(m.normalize(name), []).append((customer, cents))
    table = []
    for city, entries in groups.items():
        values = sorted(cents for _, cents in entries)
        table.append((-sum(values), city, len({customer for customer, _ in entries}), values[(len(values) - 1) // 2]))
    return [f"{city};{-total};{customers};{median}" for total, city, customers, median in sorted(table)]


class Profiling(unittest.TestCase):
    def test_same(self):
        """The report has not changed"""
        self.assertEqual(m.build_report([]), [])
        self.assertEqual(m.build_report([("Graz", 1, 5), ("GRAZ ", 1, 9), ("Linz", 2, 14)]), ["graz;14;1;5", "linz;14;1;14"])
        for size in (1, 10, 200):
            rows = m.make_rows(size, seed=size)
            self.assertEqual(m.build_report(rows), expected(rows))

    def test_calls(self):
        """2. normalize runs once for each different name"""
        rows, seen, original = m.make_rows(300), [], m.normalize
        m.normalize = lambda name: (seen.append(name), original(name))[1]
        try:
            m.build_report(rows)
        finally:
            m.normalize = original
        self.assertLessEqual(len(seen), len({name for name, _, _ in rows}), f"{len(seen)} calls for {len(rows)} rows")

    def test_speed(self):
        """3. 50,000 rows in less than two seconds"""
        small = m.make_rows(400)
        start = time.perf_counter()
        m.build_report(small)
        self.assertLess(time.perf_counter() - start, 0.3, "400 rows are still slow, so large data would take minutes")
        rows = m.make_rows(50_000)
        start = time.perf_counter()
        m.build_report(rows)
        self.assertLess(time.perf_counter() - start, 2)

    def test_best_of(self):
        """4. best_of: the shortest of several runs"""
        ticks, calls = iter([0, 5, 10, 12, 20, 24]), []
        self.assertEqual(m.best_of(lambda: calls.append(1), repeat=3, clock=lambda: next(ticks)), 2)
        self.assertEqual(len(calls), 3)

    def test_count_calls(self):
        """5. count_calls: counts, passes on results, and restores"""
        original = m.normalize
        with self.assertRaises(RuntimeError):
            with m.count_calls(m, "normalize") as calls:
                self.assertEqual((m.normalize("GRAZ"), m.normalize("Linz ")), ("graz", "linz"))
                self.assertEqual(calls.count, 2)
                raise RuntimeError
        self.assertIs(m.normalize, original)
