import subprocess
import sys
import tempfile
import time
import unittest
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

CORRECT = (Path(__file__).parent / "solution" / "library_app.py").read_text(encoding="utf-8")
BROKEN = {
    "lists and pages": [('if wanted in book["title"].lower()]', 'if wanted in book["title"]]'), ("<li>{{ book.title }}</li>", "<li>{{ book.title|safe }}</li>")],
    "rights": [("            abort(403)\n", "            pass\n"), ('        if book["by"] != name:', '        if book["by"] is None:')],
    "loans": [('        if book["by"] is not None:\n            abort(409)\n', ""), ("for other in books()) >= 3", "for other in books()) > 3")],
    "days and logins": [('today > book["due"]', 'today >= book["due"]'), ('return session.get("name") or abort(401)', 'return session.get("name") or "ana"')],
}


def pytest(source, *options):
    """Run the learner's tests next to one version of library_app.py."""
    with tempfile.TemporaryDirectory() as folder:
        Path(folder, "library_app.py").write_text(source, encoding="utf-8")
        for path in [Path("conftest.py"), *Path().glob("test_*.py")]:
            Path(folder, path.name).write_text(path.read_text(encoding="utf-8"), encoding="utf-8")
        return subprocess.run([sys.executable, "-m", "pytest", "-q", "--tb=short", "-p", "no:cacheprovider", *options], cwd=folder, capture_output=True, text=True, timeout=60)


class TestingWebApps(unittest.TestCase):
    def caught(self, area):
        versions = []
        for old, new in BROKEN[area]:
            self.assertEqual(CORRECT.count(old), 1, f"the lab itself is broken: {old}")
            versions.append(CORRECT.replace(old, new))
        with ThreadPoolExecutor(2) as pool:
            codes = [result.returncode for result in pool.map(lambda source: pytest(source, "-x"), versions)]
        self.assertEqual(codes, [1, 1], f"{codes.count(0)} of 2 broken versions escaped in the area {area}")

    def test_correct(self):
        """5. Your tests pass for the correct app, quickly and in any order"""
        started = time.perf_counter()
        result = pytest(CORRECT)
        self.assertNotIn("No module named pytest", result.stderr, "Run: pip install -r requirements.txt")
        self.assertEqual(result.returncode, 0, result.stdout[-700:])
        self.assertLess(time.perf_counter() - started, 15)
        names = [line for line in pytest(CORRECT, "--collect-only").stdout.splitlines() if "::" in line]
        self.assertGreaterEqual(len(names), 5, "write more than a few tests")
        self.assertEqual(pytest(CORRECT, *reversed(names)).returncode, 0, "the tests depend on their order")

    def test_no_sleep(self):
        """No test sleeps"""
        self.assertFalse([path.name for path in Path().glob("test_*.py") if "sleep(" in path.read_text(encoding="utf-8")])

    def test_lists(self):
        """4. Bugs in lists and pages are caught"""
        self.caught("lists and pages")

    def test_rights(self):
        """4. Bugs in rights are caught"""
        self.caught("rights")

    def test_loans(self):
        """4. Bugs in loans are caught"""
        self.caught("loans")

    def test_days(self):
        """4. Bugs in days and logins are caught"""
        self.caught("days and logins")
