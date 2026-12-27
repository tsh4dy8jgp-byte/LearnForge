import unittest
from decimal import Decimal

import cash


class Errors(unittest.TestCase):
    def test_parse_good(self):
        """parse_amount: accepts a point, a comma and spaces"""
        self.assertEqual([cash.parse_amount(x) for x in ("20", " 20.50 ", "20,50")], [Decimal("20"), Decimal("20.50"), Decimal("20.50")])

    def test_parse_bad(self):
        """parse_amount: refuses everything else and names it"""
        for text in ("free", "", "0", "-5", "nan", "1.234", "inf"):
            with self.assertRaises(ValueError, msg=f"for {text!r}") as caught:
                cash.parse_amount(text)
            self.assertIs(type(caught.exception), ValueError)
            self.assertIn(text, str(caught.exception))

    def test_insufficient_funds(self):
        """InsufficientFunds: is a BankError and knows the missing amount"""
        self.assertTrue(issubclass(cash.InsufficientFunds, cash.BankError))
        self.assertEqual(cash.InsufficientFunds(Decimal("5")).missing, Decimal("5"))

    def test_withdraw(self):
        """withdraw: changes the balance or raises, never both"""
        account = {"balance": Decimal("100")}
        cash.withdraw(account, Decimal("100"))
        self.assertEqual(account["balance"], 0)
        with self.assertRaises(cash.InsufficientFunds) as caught:
            cash.withdraw(account, Decimal("30"))
        self.assertEqual((account["balance"], caught.exception.missing), (0, 30))

    def test_transfer(self):
        """transfer: no money disappears when the deposit fails"""
        a, b = {"balance": Decimal("50")}, {"balance": Decimal("0")}
        cash.transfer(a, b, Decimal("20"))
        self.assertEqual((a["balance"], b["balance"]), (30, 20))
        closed = {"balance": Decimal("0"), "closed": True}
        with self.assertRaisesRegex(cash.BankError, "closed"):
            cash.transfer(a, closed, Decimal("20"))
        self.assertEqual((a["balance"], closed["balance"]), (30, 0))

    def test_first_valid(self):
        """first_valid: returns the first good one, or keeps the cause"""
        self.assertEqual(cash.first_valid(["x", "7", "8"]), 7)
        with self.assertRaises(cash.BankError) as caught:
            cash.first_valid(["x", "y"])
        self.assertIn("y", str(caught.exception.__cause__))

    def test_retry(self):
        """retry: only temporary errors, and not forever"""
        def failing(errors, calls):
            def action():
                calls.append(1)
                if len(calls) <= len(errors):
                    raise errors[len(calls) - 1]
                return "ok"
            return action

        busy, calls = cash.TemporaryError("busy"), []
        self.assertEqual(cash.retry(failing([busy, busy], calls), 3), "ok")
        calls = []
        with self.assertRaises(cash.TemporaryError):
            cash.retry(failing([busy] * 5, calls), 3)
        self.assertEqual(len(calls), 3)
        calls = []
        with self.assertRaises(ValueError):
            cash.retry(failing([ValueError("wrong")], calls), 3)
        self.assertEqual(len(calls), 1, "a ValueError must not be retried")
