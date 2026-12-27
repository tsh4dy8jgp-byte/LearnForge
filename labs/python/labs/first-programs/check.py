import re
import subprocess
import sys
import unittest
from pathlib import Path


def run(name, text=None):
    """Run one file, or a changed copy of its text, and return what it prints."""
    command = [sys.executable, name] if text is None else [sys.executable, "-c", text]
    result = subprocess.run(command, capture_output=True, text=True, timeout=10)
    if result.returncode:
        raise AssertionError(f"{name} stopped with: {result.stderr.strip().splitlines()[-1]}")
    return result.stdout.strip()


class FirstPrograms(unittest.TestCase):
    def test_greeting(self):
        """greeting.py prints the sentence"""
        self.assertEqual(run("greeting.py"), "Grace wrote a compiler in 1952")

    def test_greeting_uses_names(self):
        """greeting.py uses the names, so another person works too"""
        text = Path("greeting.py").read_text(encoding="utf-8").replace('"Grace"', '"Ada"', 1).replace("1952", "1843", 1)
        self.assertEqual(run("greeting.py", text), "Ada wrote a compiler in 1843")

    def test_receipt(self):
        """receipt.py prints the total 735 and the change 265"""
        self.assertEqual(run("receipt.py").splitlines(), ["Total: 735", "Change: 265"])

    def test_receipt_calculates(self):
        """receipt.py calculates, so other prices work too"""
        text = Path("receipt.py").read_text(encoding="utf-8").replace("milk = 115", "milk = 15", 1)
        self.assertEqual(run("receipt.py", text).splitlines(), ["Total: 635", "Change: 365"])

    def test_swap(self):
        """swap.py prints coffee tea"""
        self.assertEqual(run("swap.py"), "coffee tea")

    def test_swap_moves_values(self):
        """swap.py moves the values and does not type them again"""
        source = Path("swap.py").read_text(encoding="utf-8")
        code = re.sub(r"#.*", "", source.split('"""')[-1])
        self.assertEqual((code.count("tea"), code.count("coffee")), (1, 1), "tea and coffee should each appear once in the code")

    def test_broken(self):
        """broken.py runs and multiplies"""
        self.assertEqual(run("broken.py").splitlines(), ["Cups: 3", "Total: 6"])
