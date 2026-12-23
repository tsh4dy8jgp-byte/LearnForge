import unittest

import bistro as b


class Debugging(unittest.TestCase):
    def test_subtotal(self):
        """1. subtotal adds up every line"""
        self.assertEqual(b.subtotal([("soup", 2, 600), ("tea", 1, 250)]), 1450)

    def test_split_evenly(self):
        """2. split_evenly: the shares add up to the total"""
        self.assertEqual((b.split_evenly(100, 3), b.split_evenly(90, 3), b.split_evenly(101, 3)), ([34, 33, 33], [30, 30, 30], [34, 34, 33]))

    def test_with_tip(self):
        """3. with_tip rounds to the nearest cent"""
        self.assertEqual((b.with_tip(1450, 10), b.with_tip(999, 10), b.with_tip(995, 10)), (1595, 1099, 1095))

    def test_add_order(self):
        """4. add_order: two tables do not share an order"""
        b.add_order("soup", 1, 600)
        self.assertEqual(b.add_order("tea", 1, 250), [("tea", 1, 250)])
        order = [("tea", 1, 250)]
        self.assertEqual(len(b.add_order("cake", 1, 400, order)), 2)

    def test_without_free_items(self):
        """5. without_free_items removes neighbours too and keeps the input"""
        lines = [("water", 1, 0), ("bread", 1, 0), ("soup", 1, 600)]
        self.assertEqual(b.without_free_items(lines), [("soup", 1, 600)])
        self.assertEqual(len(lines), 3, "the caller's list was changed")

    def test_most_expensive(self):
        """6. most_expensive compares prices, not sums"""
        self.assertEqual(b.most_expensive([("tea", 9, 250), ("steak", 1, 2100), ("soup", 5, 600)]), "steak")
        self.assertIsNone(b.most_expensive([]))
