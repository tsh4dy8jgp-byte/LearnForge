import unittest
from decimal import Decimal

import text_tools as t


class NumbersAndText(unittest.TestCase):
    def test_split_minutes(self):
        """split_minutes: 137, 60, 59 and 0"""
        self.assertEqual([t.split_minutes(n) for n in (137, 60, 59, 0)], ["2 h 17 min", "1 h 0 min", "0 h 59 min", "0 h 0 min"])

    def test_price_label(self):
        """price_label: two decimals and grouped thousands"""
        self.assertEqual(t.price_label("Tea", 3.5), "Tea: 3.50 EUR")
        self.assertEqual(t.price_label("Piano", 1234.5), "Piano: 1,234.50 EUR")

    def test_initials(self):
        """initials: capitals, also with extra spaces"""
        self.assertEqual(t.initials("ada lovelace"), "A.L.")
        self.assertEqual(t.initials("  Grace   Hopper "), "G.H.")

    def test_same_word(self):
        """same_word: ignores case and outer spaces, but not other differences"""
        self.assertTrue(t.same_word(" Tea", "tEA "))
        self.assertTrue(t.same_word("Straße", "STRASSE"), "casefold() handles ß, lower() does not")
        self.assertFalse(t.same_word("tea", "teas"))

    def test_change_due(self):
        """change_due: exact to the cent"""
        self.assertEqual(t.change_due(Decimal("20.00"), Decimal("19.80")), "0.20")
        self.assertEqual(t.change_due(Decimal("10000000000000000.10"), Decimal("0.05")), "10000000000000000.05", "a float loses the cents here")

    def test_swap_date(self):
        """swap_date: keeps the leading zeros"""
        self.assertEqual(t.swap_date("2026-12-22"), "22/12/2026")
        self.assertEqual(t.swap_date("2027-01-05"), "05/01/2027")
