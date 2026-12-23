import unittest

import toolkit as t


class FunctionsInDepth(unittest.TestCase):
    def test_pipeline(self):
        """pipeline: runs the steps in order, and none at all"""
        clean = t.pipeline(str.strip, str.lower, lambda s: " ".join(s.split()))
        self.assertEqual((clean("  Hello   World "), t.pipeline()(7), t.pipeline(lambda x: x + 1, lambda x: x * 10)(1)), ("hello world", 7, 20))

    def test_make_validator(self):
        """make_validator: both limits belong to the range"""
        percent = t.make_validator(0, 100)
        self.assertEqual([percent(x) for x in (0, 100, -1, 101)], [True, True, False, False])

    def test_make_account(self):
        """make_account: one shared balance, and accounts stay apart"""
        deposit, withdraw = t.make_account(10)
        other, _ = t.make_account(0)
        self.assertEqual((deposit(5), withdraw(12), other(1)), (15, 3, 1))
        with self.assertRaises(ValueError):
            withdraw(4)
        self.assertEqual(deposit(0), 3)

    def test_call_with(self):
        """call_with: passes only what the function accepts"""
        self.assertEqual(t.call_with(lambda host, port=1: (host, port), {"host": "db", "port": 5432, "colour": "red"}), ("db", 5432))
        self.assertEqual(t.call_with(lambda: "ok", {"host": "db"}), "ok")

    def test_group_by(self):
        """group_by: works with any key function"""
        self.assertEqual(t.group_by(["tea", "mug", "jar", "cup", "a"], len), {3: ["tea", "mug", "jar", "cup"], 1: ["a"]})

    def test_memoize(self):
        """memoize: calls the original once, also for results such as None"""
        calls = []
        slow = t.memoize(lambda *a: calls.append(a))
        for _ in range(3):
            self.assertIsNone(slow(1, 2))
        slow(2, 1)
        self.assertEqual(calls, [(1, 2), (2, 1)])

    def test_every(self):
        """every: the third, the sixth, and so on"""
        f = t.every(3, lambda x: x * 2)
        self.assertEqual([f(n) for n in range(1, 8)], [None, None, 6, None, None, 12, None])
