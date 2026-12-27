import re
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

import ledger as m

USAGE = '''
from ledger import balance, describe, largest, notes, Entry
entries = {Entry(1, "income", 5)}
total: int = balance(e for e in entries)
texts: list[str] = notes(entries)
word: str | None = largest(["a", "bb"], len)
text: str = describe(iter(entries), 1)
'''


def mypy(path):
    result = subprocess.run([sys.executable, "-m", "mypy", "--strict", "--no-error-summary", "--cache-dir", tempfile.gettempdir() + "/learnforge-mypy", str(path)],
                            capture_output=True, text=True, timeout=100)
    if "No module named mypy" in result.stderr:
        raise AssertionError("mypy is missing. Run: pip install -r requirements.txt")
    return result.stdout.strip()


class TypeHints(unittest.TestCase):
    entries = [m.Entry(1, "income", 500, "gift"), m.Entry(2, "expense", 120), m.Entry(3, "expense", 80, "bus")]

    def test_describe(self):
        """describe: a missing entry is not a crash"""
        self.assertEqual((m.describe(self.entries, 1), m.describe(self.entries, 9)), ("1: income 5.00", "9: not found"))

    def test_notes(self):
        """notes: skips entries without a note"""
        self.assertEqual(m.notes(self.entries), ["GIFT", "BUS"])

    def test_balance(self):
        """balance: a number, not a text"""
        self.assertEqual(m.balance(self.entries), 300)

    def test_largest(self):
        """largest: works for any items"""
        self.assertEqual((m.largest(["a", "ccc", "bb"], len), m.largest([], len), m.largest([-5, -2], lambda n: n)), ("ccc", None, -2))

    def test_strict(self):
        """mypy --strict is silent"""
        report = mypy("ledger.py")
        self.assertEqual(report, "", "\n" + "\n".join(report.splitlines()[:8]))

    def test_callers(self):
        """Callers get exact types and may pass any iterable"""
        path = Path("usage_check.py")
        path.write_text(USAGE, encoding="utf-8")
        self.addCleanup(path.unlink)
        self.assertEqual(mypy(path), "")

    def test_no_escape(self):
        """No Any, cast or type: ignore"""
        self.assertIsNone(re.search(r"\bAny\b|\bcast\(|type:\s*ignore", Path("ledger.py").read_text(encoding="utf-8")))
        self.assertIn("->", Path("ledger.py").read_text(encoding="utf-8"))
