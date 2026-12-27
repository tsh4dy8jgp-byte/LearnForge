import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


def python(*arguments, cwd="."):
    return subprocess.run([sys.executable, *arguments], capture_output=True, text=True, timeout=20, cwd=cwd, encoding="utf-8")


class ModulesAndEnvironments(unittest.TestCase):
    def evaluate(self, code):
        result = python("-c", code)
        self.assertEqual(result.returncode, 0, result.stderr.strip()[-400:])
        return result.stdout.strip()

    def test_words(self):
        """textkit.words offers slugify and shorten"""
        self.assertEqual(self.evaluate("from textkit.words import slugify, shorten; print(slugify('Hello, World!'), shorten('one two three', 10))"), "hello-world one...")

    def test_stats(self):
        """textkit.stats offers word_count and reading_minutes"""
        self.assertEqual(self.evaluate("from textkit.stats import word_count, reading_minutes as m; print(word_count('a b c'), m('x ' * 201), m(''))"), "3 2 1")

    def test_package(self):
        """from textkit import ... works for all four, and __all__ lists them"""
        self.assertEqual(self.evaluate("import textkit; from textkit import *; print(sorted(textkit.__all__), callable(slugify))"), "['reading_minutes', 'shorten', 'slugify', 'word_count'] True")

    def test_silent(self):
        """Importing textkit prints nothing"""
        self.assertEqual(self.evaluate("import textkit; assert textkit.slugify"), "")

    def test_main(self):
        """python -m textkit notes.txt prints three lines"""
        result = python("-m", "textkit", "notes.txt")
        self.assertEqual(result.stdout.splitlines(), ["words: 19", "minutes: 1", "slug: why-small-modules-help"], result.stderr[-300:])

    def test_usage(self):
        """Without an argument it explains itself and ends with exit code 2"""
        result = python("-m", "textkit")
        self.assertEqual((result.returncode, result.stdout), (2, ""))
        self.assertIn("usage", result.stderr.lower())

    def test_independent(self):
        """The package does not need all_in_one.py"""
        with tempfile.TemporaryDirectory() as folder:
            target = Path(folder) / "textkit"
            target.mkdir()
            for path in Path("textkit").glob("*.py"):
                (target / path.name).write_text(path.read_text(encoding="utf-8"), encoding="utf-8")
            result = python("-c", "import textkit; print(textkit.slugify('A b'))", cwd=folder)
            self.assertEqual(result.stdout.strip(), "a-b", result.stderr[-300:])
