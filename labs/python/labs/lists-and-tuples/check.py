import inspect
import unittest

import shelf

BOOKS = [("Emma", "Austen", 1815, 200), ("Dune", "Herbert", 1965, 300), ("Beloved", "Morrison", 1987, 150), ("Contact", "Sagan", 1965, 400)]


class ListsAndTuples(unittest.TestCase):
    def setUp(self):
        self.books = list(BOOKS)

    def test_titles(self):
        """titles: in order"""
        self.assertEqual(shelf.titles(self.books), ["Emma", "Dune", "Beloved", "Contact"])

    def test_newest(self):
        """newest: by year, then by title, and the input stays as it was"""
        self.assertEqual(shelf.titles(shelf.newest(self.books, 3)), ["Beloved", "Contact", "Dune"])
        self.assertEqual(self.books, BOOKS, "your function changed the original list")

    def test_without(self):
        """without: a new list, and the input stays as it was"""
        self.assertEqual(shelf.titles(shelf.without(self.books, "Dune")), ["Emma", "Beloved", "Contact"])
        self.assertEqual(self.books, BOOKS, "your function changed the original list")

    def test_running_pages(self):
        """running_pages: one total for each book"""
        self.assertEqual(shelf.running_pages(self.books), [200, 500, 650, 1050])
        self.assertEqual(shelf.running_pages([]), [])

    def test_chunks(self):
        """chunks: full parts and a shorter last one"""
        self.assertEqual(shelf.chunks([1, 2, 3, 4, 5], 2), [[1, 2], [3, 4], [5]])
        self.assertEqual(shelf.chunks([1, 2, 3, 4], 2), [[1, 2], [3, 4]])
        self.assertEqual(shelf.chunks([], 3), [])

    def test_transpose(self):
        """transpose: rows become columns"""
        self.assertEqual(shelf.transpose([[1, 2], [3, 4], [5, 6]]), [[1, 3, 5], [2, 4, 6]])

    def test_merge_sorted(self):
        """merge_sorted: merges without sorting"""
        self.assertEqual(shelf.merge_sorted([1, 4, 9], [2, 4, 5, 10]), [1, 2, 4, 4, 5, 9, 10])
        self.assertEqual(shelf.merge_sorted([], [1]), [1])
        self.assertNotRegex(inspect.getsource(shelf.merge_sorted).split('"""')[2], r"sort", "walk through both lists instead")
