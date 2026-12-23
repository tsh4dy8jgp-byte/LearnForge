import unittest

from shapes import Table, Vector


class DataModel(unittest.TestCase):
    def test_basics(self):
        """1. Vector: repr, len and iteration"""
        v = Vector(1, 2, 3)
        self.assertEqual((repr(v), len(v), list(v)), ("Vector(1, 2, 3)", 3, [1, 2, 3]))

    def test_equality(self):
        """2. Vector: equality and hash"""
        self.assertTrue(Vector(1, 2) == Vector(1, 2))
        self.assertFalse(Vector(1, 2) == (1, 2))
        self.assertEqual(len({Vector(1, 2), Vector(1, 2), Vector(2, 1)}), 2)

    def test_add(self):
        """3. Vector: + and -, with clear errors"""
        self.assertEqual((Vector(1, 2) + Vector(3, 4), Vector(1, 2) - Vector(3, 4)), (Vector(4, 6), Vector(-2, -2)))
        with self.assertRaises(ValueError):
            Vector(1) + Vector(1, 2)
        with self.assertRaises(TypeError):
            Vector(1) + 1
        self.assertIs(Vector(1).__add__(1), NotImplemented)

    def test_scale(self):
        """4. Vector: * from both sides, and abs"""
        self.assertEqual((Vector(1, 2) * 2, 2 * Vector(1, 2), abs(Vector(3, 4))), (Vector(2, 4), Vector(2, 4), 5.0))

    def test_bool(self):
        """5. Vector: only zeros is false"""
        self.assertEqual((bool(Vector(0, 0)), bool(Vector(0, 1))), (False, True))

    def test_sum(self):
        """5. Vector: sum works with a start value"""
        self.assertEqual(sum([Vector(1, 1), Vector(2, 2)], Vector(0, 0)), Vector(3, 3))

    def test_table(self):
        """6. Table: columns, rows, in, len and for"""
        table = Table(["name", "age"], [("Ana", 31), ("Ben", 25)])
        self.assertEqual((table["name"], table[0], table[-1]["age"], len(table)), (["Ana", "Ben"], {"name": "Ana", "age": 31}, 25, 2))
        self.assertEqual(("age" in table, "city" in table, [row["age"] for row in table]), (True, False, [31, 25]))

    def test_unknown_column(self):
        """7. Table: an unknown column names the ones that exist"""
        with self.assertRaisesRegex(KeyError, "name.*age"):
            Table(["name", "age"], [])["city"]
