import random
import time
import unittest

import fast
import slow

BIG = 200_000


class CostOfCode(unittest.TestCase):
    def setUp(self):
        self.random = random.Random(7)

    def compare(self, name, make, big, limit=1.5):
        for size in (0, 1, 2, 5, 30, 60):
            for _ in range(5):
                arguments = make(size)
                self.assertEqual(getattr(fast, name)(*arguments), getattr(slow, name)(*arguments), f"{name}{arguments}"[:300])
        arguments = big()
        start = time.perf_counter()
        getattr(fast, name)(*arguments)
        seconds = time.perf_counter() - start
        self.assertLess(seconds, limit, f"{name} took {seconds:.1f} s for large data. Look for a hidden loop.")

    def numbers(self, n, top=20):
        return [self.random.randrange(top) for _ in range(n)]

    def test_duplicates(self):
        """2. duplicates"""
        self.compare("duplicates", lambda n: (self.numbers(n),), lambda: (list(range(BIG)) * 2,))

    def test_common(self):
        """2. common"""
        self.compare("common", lambda n: (self.numbers(n), self.numbers(n // 2)), lambda: (list(range(BIG)), list(range(BIG, 0, -1))))

    def test_join(self):
        """3. join_orders"""
        self.compare("join_orders", lambda n: (list(enumerate(self.numbers(n))), [(i, f"c{i}") for i in range(n // 2)]),
                     lambda: ([(i, i) for i in range(BIG)], [(i, "x") for i in range(BIG)]))

    def test_window(self):
        """4. window_sums"""
        self.compare("window_sums", lambda n: (self.numbers(n), self.random.randint(1, 6)), lambda: (list(range(BIG)), BIG // 2))

    def test_below(self):
        """5. count_below"""
        self.compare("count_below", lambda n: (sorted(self.numbers(n)), self.numbers(5)), lambda: (list(range(BIG)), list(range(BIG))))

    def test_pair(self):
        """6. pair_with_sum"""
        for size in (0, 1, 2, 5, 30):
            for target in range(0, 60, 3):
                ordered = sorted(self.numbers(size, 30))
                found, expected = fast.pair_with_sum(ordered, target), slow.pair_with_sum(ordered, target)
                self.assertEqual(found is None, expected is None, (ordered, target))
                if found:
                    a, b = found
                    self.assertTrue(a + b == target and a <= b and ordered.count(a) >= 1 + (a == b) and b in ordered, (ordered, target, found))
        start = time.perf_counter()
        self.assertIsNone(fast.pair_with_sum(list(range(0, 2 * BIG, 2)), 2 * BIG + 1))
        self.assertLess(time.perf_counter() - start, 1.5)

    def test_ranges(self):
        """7. range_sums"""
        def ranges(n, count):
            return [tuple(sorted((self.random.randint(0, n), self.random.randint(0, n)))) for _ in range(count)]

        self.compare("range_sums", lambda n: (self.numbers(n), ranges(n, 5)), lambda: (list(range(BIG)), ranges(BIG, 50_000)))

    def test_top(self):
        """8. top"""
        self.compare("top", lambda n: (self.numbers(n), self.random.randint(0, 6)), lambda: (list(range(BIG)), 2_000))
