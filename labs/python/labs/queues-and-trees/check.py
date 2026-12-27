import random
import re
import time
import unittest
from pathlib import Path

import structures as s


class QueuesAndTrees(unittest.TestCase):
    def setUp(self):
        self.random = random.Random(5)

    def test_balanced(self):
        """1. balanced: finds the position of the mistake"""
        cases = {"": None, "f(a[1], {2})": None, "([)]": 2, ")": 0, "(a": 0, "((a)": 0, "([": 1, "{}]": 2}
        self.assertEqual({text: s.balanced(text) for text in cases}, cases)

    def test_history(self):
        """2. History: undo, redo, and a new value in between"""
        h = s.History("a")
        self.assertFalse(h.undo())
        h.set("b"), h.set("c")
        self.assertEqual((h.undo(), h.value, h.undo(), h.value, h.undo()), (True, "b", True, "a", False))
        self.assertEqual((h.redo(), h.value), (True, "b"))
        h.set("d")
        self.assertEqual((h.redo(), h.value, h.undo(), h.value), (False, "d", True, "b"))

    def test_heap(self):
        """3. MinHeap: right order, 20,000 items, no heapq"""
        self.assertIsNone(re.search(r"^\s*(import|from) heapq|\.sort\(|sorted\(self", Path("structures.py").read_text(encoding="utf-8"), re.M))
        numbers = [self.random.randrange(9000) for _ in range(20_000)]
        heap, start = s.MinHeap(), time.perf_counter()
        for n in numbers:
            heap.push(n)
        self.assertEqual([heap.pop() for _ in numbers], sorted(numbers))
        self.assertLess(time.perf_counter() - start, 4)
        with self.assertRaises(IndexError):
            heap.pop()

    def test_scheduler(self):
        """4. Scheduler: priorities, arrival, cancel"""
        q = s.Scheduler()
        for name, priority in (("a", 5), ("b", 1), ("c", 5), ("d", 1), ("e", 0)):
            q.add(name, lambda name=name: name, priority)
        with self.assertRaises(ValueError):
            q.add("a", print)
        self.assertEqual((q.cancel("d"), q.cancel("d"), q.cancel("x")), (True, False, False))
        q.add("d", lambda: "new d", 9)
        self.assertEqual([q.run_next() for _ in range(6)], ["e", "b", "a", "c", "new d", None])
        q.add("a", lambda: "again")
        self.assertEqual(q.run_next(), "again")

    def test_tree(self):
        """5. SearchTree"""
        keys = [self.random.randrange(200) for _ in range(80)]
        tree = s.SearchTree(keys)
        self.assertEqual(list(tree), sorted(set(keys)))
        self.assertEqual([n in tree for n in range(200)], [n in keys for n in range(200)])
        for value in range(-1, 202, 7):
            self.assertEqual(tree.at_least(value), min((k for k in keys if k >= value), default=None))
        self.assertEqual((list(s.SearchTree()), 5 in s.SearchTree(), s.SearchTree().at_least(1)), ([], False, None))

    def test_trie(self):
        """6. Trie: the best suggestions first"""
        trie = s.Trie()
        for word, weight in (("tea", 5), ("team", 9), ("teapot", 5), ("ten", 1), ("cup", 50), ("tea", 1), ("te", 5)):
            trie.add(word, weight)
        self.assertEqual(trie.suggest("te"), ["team", "tea", "te"])
        self.assertEqual((trie.suggest("te", 9)[3:], trie.suggest("tex"), trie.suggest("c")), (["teapot", "ten"], [], ["cup"]))

    def test_lru(self):
        """7. LruCache: forgets the entry that was not used for the longest time"""
        cache = s.LruCache(2)
        cache.put("a", 1), cache.put("b", 2)
        self.assertEqual(cache.get("a"), 1)
        cache.put("c", 3)
        self.assertEqual((cache.get("b"), cache.get("a"), cache.get("c"), cache.get("x", 0)), (None, 1, 3, 0))
        cache.put("a", 9), cache.put("d", 4)
        self.assertEqual((cache.get("a"), cache.get("c")), (9, None))
