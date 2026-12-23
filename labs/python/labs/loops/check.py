import re
import unittest
from pathlib import Path

import loops


class Loops(unittest.TestCase):
    def test_total(self):
        """total: several numbers, negative numbers, none"""
        self.assertEqual([loops.total(x) for x in ([1, 2, 3], [-5, 5, -1], [])], [6, -1, 0])

    def test_count_vowels(self):
        """count_vowels: small and capital letters"""
        self.assertEqual([loops.count_vowels(x) for x in ("Education", "rhythm", "")], [5, 0, 0])

    def test_largest(self):
        """largest: also when every number is negative"""
        self.assertEqual([loops.largest(x) for x in ([3, 9, 2], [-7, -3, -9], [])], [9, -3, None])

    def test_fizzbuzz(self):
        """fizzbuzz: the first 15"""
        self.assertEqual(loops.fizzbuzz(15), "1 2 Fizz 4 Buzz Fizz 7 8 Fizz Buzz 11 Fizz 13 14 FizzBuzz".split())

    def test_digits_sum(self):
        """digits_sum: 2026, 7 and 0"""
        self.assertEqual([loops.digits_sum(n) for n in (2026, 7, 0)], [10, 7, 0])

    def test_first_repeat(self):
        """first_repeat: the earliest second appearance"""
        self.assertEqual([loops.first_repeat(x) for x in ("abcba", "abca", "abc", "")], ["b", "a", None, None])

    def test_guesses(self):
        """guesses: halves the range each time"""
        self.assertEqual(loops.guesses(7, 1, 10), [5, 8, 6, 7])
        self.assertEqual(loops.guesses(1, 1, 10), [5, 2, 1])
        self.assertLessEqual(max(len(loops.guesses(n, 1, 1000)) for n in range(1, 1001)), 10)

    def test_no_shortcuts(self):
        """You wrote the loops yourself"""
        loops.total([1])
        used = re.findall(r"\b(sum|max|min|sorted)\(|\.count\(", Path("loops.py").read_text(encoding="utf-8"))
        self.assertEqual(used, [], "try it without the built-in shortcut")
