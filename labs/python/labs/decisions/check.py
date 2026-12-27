import re
import unittest
from pathlib import Path

import rules


class Decisions(unittest.TestCase):
    def table(self, function, cases):
        for value, expected in cases.items():
            self.assertEqual(function(value), expected, f"for {value!r}")

    def test_ticket_price(self):
        """ticket_price: every boundary"""
        self.table(rules.ticket_price, {-1: None, 0: 0, 5: 0, 6: 5, 17: 5, 18: 9, 64: 9, 65: 6, 99: 6})

    def test_is_leap(self):
        """is_leap: ordinary years and centuries"""
        self.table(rules.is_leap, {2024: True, 2026: False, 1900: False, 2000: True, 2100: False})

    def test_grade(self):
        """grade: limits and invalid points"""
        self.table(rules.grade, {100: "A", 90: "A", 89: "B", 80: "B", 79: "C", 65: "C", 64: "F", 0: "F", -1: "invalid", 101: "invalid"})

    def test_can_borrow(self):
        """can_borrow: each condition can refuse on its own"""
        self.assertIs(rules.can_borrow(16, 4, False), True)
        for case in [(15, 0, False), (16, 5, False), (40, 0, True)]:
            self.assertIs(rules.can_borrow(*case), False, f"for {case}")

    def test_parse_answer(self):
        """parse_answer: yes, no and neither"""
        self.table(rules.parse_answer, {"y": True, " YES ": True, "n": False, "No": False, "": None, "maybe": None, "yes please": None})

    def test_style(self):
        """No condition is compared with True or False"""
        rules.can_borrow(16, 4, False)
        self.assertIsNone(re.search(r"[=!]=\s*(True|False)", Path("rules.py").read_text(encoding="utf-8")))
