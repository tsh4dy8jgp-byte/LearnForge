import copy
import unittest

import sales as s

SALES = [
    {"day": "mon", "item": "tea", "qty": 2, "price": 350},
    {"day": "mon", "item": "mug", "qty": 5, "price": 800},
    {"day": "mon", "item": "tea", "qty": 1, "price": 350},
    {"day": "tue", "item": "tea", "qty": 2, "price": 300},
]


class DictionariesAndSets(unittest.TestCase):
    def tearDown(self):
        self.assertEqual(SALES, ORIGINAL, "your function changed the sales")

    def test_revenue(self):
        """revenue: quantity times price"""
        self.assertEqual((s.revenue(SALES), s.revenue([])), (5650, 0))

    def test_count_items(self):
        """count_items: pieces, not lines"""
        self.assertEqual(dict(s.count_items(SALES)), {"tea": 5, "mug": 5})

    def test_by_day(self):
        """by_day: grouped, in order, without duplicates"""
        self.assertEqual(dict(s.by_day(SALES)), {"mon": ["tea", "mug"], "tue": ["tea"]})

    def test_best_seller(self):
        """best_seller: a tie, a clear winner and no sales"""
        self.assertEqual((s.best_seller(SALES), s.best_seller(SALES[:2]), s.best_seller([])), ("mug", "mug", None))
        self.assertEqual(s.best_seller(SALES[2:]), "tea")

    def test_never_sold(self):
        """never_sold: sorted"""
        self.assertEqual(s.never_sold(["tea", "spoon", "mug", "jar"], SALES), ["jar", "spoon"])

    def test_index_by(self):
        """index_by: finds rows and refuses duplicates"""
        rows = [{"id": 1, "name": "Ana"}, {"id": 2, "name": "Ben"}]
        self.assertEqual(s.index_by(rows, "id")[2]["name"], "Ben")
        with self.assertRaises(ValueError):
            s.index_by(rows + [{"id": 1, "name": "Cem"}], "id")

    def test_anagrams(self):
        """anagrams: groups of two or more"""
        self.assertEqual(s.anagrams(["tea", "tan", "eat", "nat", "bat", "ate"]), [["tea", "eat", "ate"], ["tan", "nat"]])


ORIGINAL = copy.deepcopy(SALES)
