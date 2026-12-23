import inspect
import random
import re
import time
import unittest

import recursion as m


class RecursionAndSorting(unittest.TestCase):
    def setUp(self):
        self.random = random.Random(3)

    def test_flatten(self):
        """1. flatten"""
        self.assertEqual(m.flatten([1, [2, [3, [[4]]]], [], ["ab", (5, 6)]]), [1, 2, 3, 4, "ab", (5, 6)])

    def test_deep_get(self):
        """2. deep_get: also when a value is None, 0 or not a dictionary"""
        data = {"user": {"address": {"city": "Graz"}, "age": 0, "note": None}}
        self.assertEqual(m.deep_get(data, "user.address.city"), "Graz")
        self.assertEqual((m.deep_get(data, "user.age", 9), m.deep_get(data, "user.note", 9)), (0, None))
        self.assertEqual((m.deep_get(data, "user.age.x", 9), m.deep_get(data, "user.phone"), m.deep_get(data, "x.y", "-")), (9, None, "-"))

    def test_merge_sort(self):
        """3. merge_sort: sorted, stable, quick"""
        source = re.sub(r'""".*?"""', "", inspect.getsource(m.merge_sort), flags=re.S)
        self.assertNotRegex(source, r"sorted\(|\.sort\(")
        for size in (0, 1, 2, 7, 50):
            items = [(self.random.randrange(5), i) for i in range(size)]
            self.assertEqual(m.merge_sort(items, key=lambda x: x[0]), sorted(items, key=lambda x: x[0]))
        numbers = [self.random.random() for _ in range(30_000)]
        copy, start = list(numbers), time.perf_counter()
        self.assertEqual(m.merge_sort(numbers), sorted(numbers))
        self.assertLess(time.perf_counter() - start, 5)
        self.assertEqual(numbers, copy, "the list of the caller must not change")

    def test_quickselect(self):
        """4. quickselect"""
        items = [self.random.randrange(30) for _ in range(60)]
        self.assertEqual([m.quickselect(items, k) for k in range(60)], sorted(items))
        for k in (-1, 60):
            with self.assertRaises(IndexError):
                m.quickselect(items, k)

    def test_subsets(self):
        """5. subsets"""
        self.assertEqual(sorted(m.subsets([1, 2, 3])), [[], [1], [1, 2], [1, 2, 3], [1, 3], [2], [2, 3], [3]])
        self.assertEqual((m.subsets([]), len(m.subsets(list(range(10))))), ([[]], 1024))

    def test_change(self):
        """6. change: the fewest coins, not the greedy answer"""
        self.assertEqual((m.change(6, [1, 3, 4]), m.change(0, [2]), m.change(3, [2]), m.change(63, [1, 5, 10, 21, 25])), (2, 0, None, 3))
        self.assertEqual(m.change(500, [7, 11]), 48)

    def test_queens(self):
        """7. queens"""
        self.assertEqual((m.queens(1), m.queens(2), m.queens(3)), ([0], None, None))
        for n in (4, 6, 8, 10):
            columns = m.queens(n)
            self.assertEqual(sorted(columns), list(range(n)))
            self.assertEqual(len({c + r for r, c in enumerate(columns)}), n)
            self.assertEqual(len({c - r for r, c in enumerate(columns)}), n)

    def test_walk(self):
        """8. walk: in order, and 50,000 levels deep"""
        self.assertEqual(m.walk(("a", [("b", [("c", [])]), ("d", [])])), ["a", "b", "c", "d"])
        node = ("end", [])
        for level in range(50_000):
            node = (level, [node])
        self.assertEqual(len(m.walk(node)), 50_001)
        while node[1]:
            node = node[1].pop()
