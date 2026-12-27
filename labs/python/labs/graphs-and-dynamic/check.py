import itertools
import random
import time
import unittest

import graphs as g


class GraphsAndDynamic(unittest.TestCase):
    def setUp(self):
        self.random = random.Random(11)

    def test_islands(self):
        """1. islands: diagonal contact does not count"""
        self.assertEqual(g.islands(["##..#", "#..##", "..#..", ".#..."]), 4)
        self.assertEqual((g.islands([]), g.islands(["..."]), g.islands(["#" * 300] * 300)), (0, 0, 1))

    def test_maze(self):
        """2. fewest_moves"""
        self.assertEqual(g.fewest_moves(["S.#E", "..#.", "...."]), 7)
        self.assertEqual((g.fewest_moves(["SE"]), g.fewest_moves(["S#E"])), (1, None))
        big = ["S" + "." * 249] + ["." * 250] * 248 + ["." * 249 + "E"]
        self.assertEqual(g.fewest_moves(big), 498)

    def test_route(self):
        """3. route: cost and stops"""
        roads = {"A": {"B": 7, "C": 2}, "C": {"B": 3, "D": 8}, "B": {"D": 1}}
        self.assertEqual(g.route(roads, "A", "D"), (6, ["A", "C", "B", "D"]))
        self.assertEqual((g.route(roads, "D", "A"), g.route(roads, "A", "A")), (None, (0, ["A"])))
        nodes = "ABCDEF"
        for _ in range(30):
            roads = {a: {b: self.random.randint(1, 9) for b in nodes if a != b and self.random.random() < 0.4} for a in nodes}
            ways = [("A", *middle, "F") for n in range(5) for middle in itertools.permutations("BCDE", n)]
            costs = [sum(roads[x][y] for x, y in itertools.pairwise(way)) for way in ways if all(y in roads[x] for x, y in itertools.pairwise(way))]
            found = g.route(roads, "A", "F")
            self.assertEqual(found and found[0], min(costs, default=None))
            if found:
                self.assertEqual(sum(roads[x][y] for x, y in itertools.pairwise(found[1])), found[0])

    def test_build_order(self):
        """4. build_order: alphabetical where there is a choice, and circles have a name"""
        needs = {"app": {"web", "db"}, "web": {"lib"}, "docs": set(), "db": {"lib"}}
        copy = {task: set(others) for task, others in needs.items()}
        self.assertEqual(g.build_order(needs), ["docs", "lib", "db", "web", "app"])
        self.assertEqual(needs, copy, "the dictionary of the caller must not change")
        self.assertEqual(g.build_order({}), [])
        with self.assertRaises(g.CycleError) as caught:
            g.build_order({"x": {"a"}, "a": {"b"}, "b": {"c"}, "c": {"a"}, "ok": set()})
        self.assertEqual(sorted(caught.exception.cycle), ["a", "b", "c"], "x needs the circle but is not part of it")

    def test_edit_distance(self):
        """5. edit_distance"""
        cases = {("kitten", "sitting"): 3, ("", "abc"): 3, ("abc", ""): 3, ("tea", "tea"): 0, ("ab", "ba"): 2, ("flaw", "lawn"): 2}
        self.assertEqual({pair: g.edit_distance(*pair) for pair in cases}, cases)
        self.assertEqual(g.edit_distance("ab" * 150, "ba" * 150), 2)

    def test_longest_common(self):
        """6. longest_common"""
        for _ in range(40):
            a, b = ([self.random.choice("xyz") for _ in range(self.random.randint(0, 7))] for _ in range(2))
            found = g.longest_common(a, b)
            best = max(n for n in range(8) if n == 0 or set(itertools.combinations(a, n)) & set(itertools.combinations(b, n)))
            self.assertEqual(len(found), best, (a, b))
            for items in (a, b):
                rest = iter(items)
                self.assertTrue(all(item in rest for item in found), (a, b, found))

    def test_best_plan(self):
        """7. best_plan: like trying everything, but for 100,000 jobs"""
        self.assertEqual((g.best_plan([]), g.best_plan([(1, 3, 5), (3, 5, 5), (2, 4, 9)])), (0, 10))
        for _ in range(40):
            jobs = [(start := self.random.randint(0, 12), start + self.random.randint(1, 6), self.random.randint(1, 20)) for _ in range(7)]
            best = max(sum(j[2] for j in some) for n in range(8) for some in itertools.combinations(jobs, n)
                       if all(a[1] <= b[0] or b[1] <= a[0] for a, b in itertools.combinations(some, 2)))
            self.assertEqual(g.best_plan(jobs), best, jobs)
        many = [(start := self.random.randrange(10**6), start + self.random.randint(1, 999), self.random.randint(1, 99)) for _ in range(100_000)]
        begin = time.perf_counter()
        g.best_plan(many)
        self.assertLess(time.perf_counter() - begin, 4)
