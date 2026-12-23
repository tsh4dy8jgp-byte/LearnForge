import unittest
from itertools import count, cycle, islice

import stream as s


class IteratorsAndGenerators(unittest.TestCase):
    def first(self, n, values):
        return list(islice(values, n))

    def test_take(self):
        """take: exactly n, and it asks for no more"""
        source = iter(range(10))
        self.assertEqual(list(s.take(3, source)), [0, 1, 2])
        self.assertEqual(next(source), 3, "take requested one value too many")
        self.assertEqual((list(s.take(0, count())), list(s.take(5, [1]))), ([], [1]))

    def test_records(self):
        """records: works on an endless source and skips broken lines"""
        lines = cycle(["12:01 ERROR disk full\n", "broken\n", "12:02 INFO ok\n"])
        self.assertEqual(self.first(2, s.records(lines)), [{"time": "12:01", "level": "ERROR", "message": "disk full"}, {"time": "12:02", "level": "INFO", "message": "ok"}])

    def test_dedupe(self):
        """dedupe: keeps the first appearance"""
        self.assertEqual(list(s.dedupe([3, 1, 3, 2, 1])), [3, 1, 2])
        self.assertEqual(self.first(2, s.dedupe(count())), [0, 1])

    def test_batches(self):
        """batches: full lists and a shorter last one"""
        self.assertEqual(list(s.batches("abcde", 2)), [["a", "b"], ["c", "d"], ["e"]])
        self.assertEqual((list(s.batches("abcd", 2)), list(s.batches("", 2))), ([["a", "b"], ["c", "d"]], []))
        self.assertEqual(self.first(1, s.batches(count(), 3)), [[0, 1, 2]])

    def test_moving_average(self):
        """moving_average: one result for each full window"""
        self.assertEqual(list(s.moving_average([1, 2, 3, 6], 3)), [2.0, 11 / 3])
        self.assertEqual(self.first(2, s.moving_average(count(), 2)), [0.5, 1.5])

    def test_merge(self):
        """merge: finite and endless sources"""
        self.assertEqual(list(s.merge([1, 4, 4], [2, 4, 9])), [1, 2, 4, 4, 4, 9])
        self.assertEqual((list(s.merge([], [1])), list(s.merge([None and 0 or 0], []))), ([1], [0]))
        self.assertEqual(self.first(5, s.merge(count(0, 2), count(1, 2))), [0, 1, 2, 3, 4])

    def test_walk(self):
        """walk: parents before children"""
        tree = {"name": "a", "children": [{"name": "b", "children": [{"name": "c"}]}, {"name": "d"}]}
        self.assertEqual(list(s.walk(tree)), ["a", "b", "c", "d"])
