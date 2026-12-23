import dataclasses
import json
import unittest

import orders as o


class DataclassesAndEnums(unittest.TestCase):
    def order(self):
        return o.Order(7, o.Address("Zoë", "Porto"), [o.Line("tea", 2, 350), o.Line("mug", 1, 800)])

    def test_status(self):
        """1. Status: four values"""
        self.assertEqual([s.value for s in o.Status], ["open", "paid", "shipped", "cancelled"])

    def test_line(self):
        """2. Line: a total and only valid values"""
        self.assertEqual(o.Line("tea", 2, 350).total, 700)
        for quantity, cents in ((0, 1), (1, -1)):
            with self.assertRaises(ValueError):
                o.Line("tea", quantity, cents)
        with self.assertRaises(dataclasses.FrozenInstanceError):
            o.Line("tea", 1, 1).quantity = 5

    def test_address(self):
        """3. Address: frozen, with an optional note"""
        self.assertEqual(o.Address("Ana", "Porto").note, "")
        self.assertEqual(len({o.Address("Ana", "Porto"), o.Address("Ana", "Porto")}), 1)

    def test_order(self):
        """4. Order: its own lines, OPEN at the start, a total"""
        a, b = o.Order(1, o.Address("Ana", "Porto")), o.Order(2, o.Address("Ben", "Lviv"))
        a.lines.append(o.Line("tea", 1, 5))
        self.assertEqual((b.lines, a.status, a.total, self.order().total), ([], o.Status.OPEN, 5, 1500))

    def test_moves(self):
        """5. move_to: only allowed moves"""
        allowed = {("open", "paid"), ("open", "cancelled"), ("paid", "shipped"), ("paid", "cancelled")}
        for start in o.Status:
            for end in o.Status:
                order = self.order()
                order.status = start
                if (start.value, end.value) in allowed:
                    order.move_to(end)
                    self.assertIs(order.status, end)
                else:
                    with self.assertRaises(ValueError, msg=f"{start.value} to {end.value}"):
                        order.move_to(end)
                    self.assertIs(order.status, start)

    def test_json(self):
        """6. JSON: there and back again"""
        order = self.order()
        order.move_to(o.Status.PAID)
        self.assertEqual(o.from_json(o.to_json(order)), order)
        self.assertEqual(json.loads(o.to_json(order))["status"], "paid")

    def test_bad_status(self):
        """7. JSON: an unknown status is refused"""
        with self.assertRaises(ValueError):
            o.from_json(o.to_json(self.order()).replace('"open"', '"opne"'))
