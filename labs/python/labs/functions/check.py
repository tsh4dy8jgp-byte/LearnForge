import inspect
import unittest

import wordgame as g


class Functions(unittest.TestCase):
    def test_mask(self):
        """mask: letters and underscores"""
        self.assertEqual([g.mask("tree", {"e"}), g.mask("tea", set()), g.mask("tea", {"t", "e", "a", "x"})], ["_ _ e e", "_ _ _", "t e a"])

    def test_is_won(self):
        """is_won: every letter counts once"""
        self.assertEqual([g.is_won("tree", {"t", "r", "e"}), g.is_won("tree", {"t", "e"}), g.is_won("tea", set("teaxyz"))], [True, False, True])

    def test_wrong_guesses(self):
        """wrong_guesses: sorted"""
        self.assertEqual(g.wrong_guesses("tea", {"z", "t", "b"}), ["b", "z"])

    def test_normalise(self):
        """normalise: one letter or None"""
        self.assertEqual([g.normalise(x) for x in (" A ", "é", "ab", "7", "", " ")], ["a", "é", None, None, None, None])

    def test_score(self):
        """score: wins, a lost game and the lower limit"""
        self.assertEqual(g.score("tree", set("tre")), 30)
        self.assertEqual(g.score("tree", set("trexy")), 20)
        self.assertEqual(g.score("tree", set("abcdfg")), 0)
        self.assertEqual(g.score("aa", set("abcd")), 1)
        self.assertEqual(g.score("tree", set("trexy"), max_wrong=2), 0)

    def test_add_guess(self):
        """add_guess: returns a new set"""
        old = {"a"}
        self.assertEqual((g.add_guess(old, "b"), old), ({"a", "b"}, {"a"}))

    def test_pure(self):
        """The rules do not print or ask"""
        g.mask("a", set())
        for function in (g.mask, g.is_won, g.wrong_guesses, g.normalise, g.score, g.add_guess):
            self.assertNotRegex(inspect.getsource(function), r"\b(print|input)\(", f"in {function.__name__}")
