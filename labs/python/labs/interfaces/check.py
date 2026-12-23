import tempfile
import unittest
from pathlib import Path

import checkout as c


class Recorder:
    """A payment that writes down what it is asked to charge."""

    def __init__(self, fail=False):
        self.charged, self.fail = [], fail

    def charge(self, cents):
        self.charged.append(cents)
        if self.fail:
            raise c.PaymentError("refused")
        return f"ref-{len(self.charged)}"


class Interfaces(unittest.TestCase):
    def stores(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        path = Path(folder.name) / "sales.json"
        return [("MemoryStore", c.MemoryStore(), None), ("JsonStore", c.JsonStore(path), lambda: c.JsonStore(path))]

    def test_protocols(self):
        """1. The protocols name the methods"""
        self.assertTrue(callable(getattr(c.Payment, "charge", None)), "Payment needs charge")
        self.assertTrue(all(callable(getattr(c.Store, name, None)) for name in ("save", "all")), "Store needs save and all")

    def test_stores(self):
        """2. Both stores behave the same"""
        for name, store, again in self.stores():
            with self.subTest(name):
                self.assertEqual(store.all(), [])
                store.save({"a": 1})
                store.save({"a": 2})
                self.assertEqual(store.all(), [{"a": 1}, {"a": 2}])
                if again:
                    self.assertEqual(again().all(), [{"a": 1}, {"a": 2}], "a new JsonStore must find the old records")

    def test_pay_later(self):
        """3. PayLater numbers its invoices and has a limit"""
        payment = c.PayLater(limit=100)
        self.assertEqual((payment.charge(100), payment.charge(1)), ("invoice-1", "invoice-2"))
        with self.assertRaises(c.PaymentError):
            payment.charge(101)
        self.assertEqual(payment.charge(5), "invoice-3")

    def test_with_fee(self):
        """4. WithFee adds a fee, rounded up"""
        inner = Recorder()
        self.assertEqual(c.WithFee(inner, 3).charge(1000), "ref-1")
        c.WithFee(inner, 3).charge(10)
        self.assertEqual(inner.charged, [1030, 11])

    def test_fallback(self):
        """5. Fallback uses the second payment only when the first refuses"""
        good, bad, second = Recorder(), Recorder(fail=True), Recorder()
        c.Fallback(good, second).charge(5)
        self.assertEqual(second.charged, [])
        self.assertEqual(c.Fallback(bad, second).charge(7), "ref-1")
        with self.assertRaises(c.PaymentError):
            c.Fallback(bad, bad).charge(7)

    def test_checkout(self):
        """6. Checkout charges first and then saves"""
        for name, store, _ in self.stores():
            with self.subTest(name):
                shop = c.Checkout(Recorder(), store, now=lambda: "noon")
                self.assertEqual(shop.buy(250), "ref-1")
                self.assertEqual(store.all(), [{"reference": "ref-1", "cents": 250, "at": "noon"}])

    def test_failed_payment(self):
        """6. A failed payment saves nothing"""
        store = c.MemoryStore()
        with self.assertRaises(c.PaymentError):
            c.Checkout(Recorder(fail=True), store, now=str).buy(250)
        self.assertEqual(store.all(), [])
