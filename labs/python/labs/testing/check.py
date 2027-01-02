import re
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

CORRECT = Path(__file__).parent / "solution" / "pricing.py"
BROKEN = {
    "weights": [("grams <= 500:", "grams < 500:"), ("elif grams <= 2000:", "elif grams < 2000:"), ("price = 990", "price = 890")],
    "options": [("member and grams <= 2000", "member and grams < 2000"), ("member and grams <= 2000", "member"),
                ("return price + (500 if express else 0)", "return price + (500 if express and price else 0)")],
    "errors": [("grams <= 0", "grams < 0"), ("grams > 10000", "grams >= 10000"), ("grams > 10000", "grams > 10001")],
    "quotes": [("express, self.member)", "express)"), ("        parcel_price(grams, express)\n", ""),
               ("field(default_factory=list)", "None\n\n    def __post_init__(self, shared=[]):\n        self.parcels = shared")],
}


class Testing(unittest.TestCase):
    def pytest(self, source):
        """Run the learner's tests next to one version of pricing.py."""
        with tempfile.TemporaryDirectory() as folder:
            Path(folder, "pricing.py").write_text(source, encoding="utf-8")
            Path(folder, "test_pricing.py").write_text(Path("test_pricing.py").read_text(encoding="utf-8"), encoding="utf-8")
            result = subprocess.run([sys.executable, "-m", "pytest", "-q", "-x", "--tb=short", "-p", "no:cacheprovider"], cwd=folder, capture_output=True, text=True, timeout=60)
        self.assertNotIn("No module named pytest", result.stderr, "Run: pip install -r requirements.txt")
        return result

    def escaped(self, group):
        source = CORRECT.read_text(encoding="utf-8")
        missed = 0
        for old, new in BROKEN[group]:
            self.assertEqual(source.count(old), 1, f"the lab itself is broken: {old}")
            result = self.pytest(source.replace(old, new))
            self.assertIn(result.returncode, (0, 1), f"Invalid test run for {group}: {result.stdout[-400:]}")
            if result.returncode == 1:
                self.assertRegex(result.stdout, r"(?m)^FAILED test_pricing\.py::", "A setup error is not a detected pricing defect")
            missed += result.returncode == 0
        self.assertEqual(missed, 0, f"{missed} of {len(BROKEN[group])} broken versions escaped")

    def test_correct(self):
        """Your tests pass for the correct version"""
        result = self.pytest(CORRECT.read_text(encoding="utf-8"))
        self.assertEqual(result.returncode, 0, result.stdout[-500:])

    def test_weights(self):
        """3. They catch wrong weight limits and prices"""
        self.escaped("weights")

    def test_options(self):
        """4. They catch mistakes with express and members"""
        self.escaped("options")

    def test_errors(self):
        """5. They catch weights that should be refused, or accepted"""
        self.escaped("errors")

    def test_quotes(self):
        """6. They catch mistakes in Quote"""
        self.escaped("quotes")

    def test_size(self):
        """At most 15 test functions"""
        count = len(re.findall(r"^\s*def test_", Path("test_pricing.py").read_text(encoding="utf-8"), re.M))
        self.assertTrue(4 <= count <= 15, f"you have {count}")
