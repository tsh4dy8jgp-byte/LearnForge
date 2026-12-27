import os
import subprocess
import sys
import tempfile
import unittest
from datetime import date
from pathlib import Path


class Tracker(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.file = Path(folder.name) / "mine.json"

    def run_tracker(self, *arguments):
        env = {**os.environ, "TRACKER_FILE": str(self.file), "PYTHONUTF8": "1"}
        return subprocess.run([sys.executable, "-m", "tracker", *arguments], env=env, capture_output=True, text=True, encoding="utf-8", timeout=20)

    def ok(self, *arguments):
        result = self.run_tracker(*arguments)
        self.assertEqual(result.returncode, 0, f"{' '.join(arguments)}: {result.stderr[-300:]}")
        return result.stdout.splitlines()

    def refused(self, *arguments):
        result = self.run_tracker(*arguments)
        self.assertNotEqual(result.returncode, 0, f"{arguments} should be refused")
        self.assertNotIn("Traceback", result.stderr, f"{arguments} shows a traceback")
        return result

    def fill(self):
        for line in (["12.50", "food", "Lunch", "--date", "2026-12-05"], ["40", "transport", "Taxi", "--date", "2026-12-01"],
                     ["7,25", "food", "--date", "2026-12-05"], ["100", "rent", "--date", "2026-11-30"]):
            self.ok("add", *line)

    def test_add_and_list(self):
        """1. add prints the number, list shows the expense"""
        self.assertEqual(self.ok("add", "40", "transport", "Taxi", "--date", "2026-12-01"), ["Added 1"])
        self.assertEqual(self.ok("list"), ["1  2026-12-01  transport  40.00  Taxi"])

    def test_today(self):
        """1. Without a date, add uses today"""
        self.ok("add", "3", "food")
        self.assertIn(date.today().isoformat(), self.ok("list")[0])

    def test_empty(self):
        """1. An empty tracker says No expenses"""
        self.assertEqual((self.ok("list"), self.ok("summary")), (["No expenses"], ["No expenses"]))

    def test_errors(self):
        """2. Wrong input is refused with error: on standard error and exit code 1"""
        for line in (["free", "food"], ["-5", "food"], ["0", "food"], ["1.234", "food"], ["5", "food", "--date", "2026-02-30"], ["nan", "food"]):
            result = self.refused("add", *line) if line[0] != "-5" else self.refused("add", "--", *line)
            self.assertEqual((result.returncode, result.stdout), (1, ""), f"for {line}")
            self.assertTrue(result.stderr.startswith("error:"), f"for {line}: {result.stderr}")
        self.assertEqual(self.ok("list"), ["No expenses"])

    def test_damaged_file(self):
        """2. A damaged file is reported and not overwritten"""
        self.file.write_text('{"next_id": 1, "expen', encoding="utf-8")
        for command in (["list"], ["add", "5", "food"]):
            self.assertTrue(self.refused(*command).stderr.startswith("error:"))
        self.assertEqual(self.file.read_text(encoding="utf-8"), '{"next_id": 1, "expen')

    def test_order_and_filters(self):
        """3. list sorts by date and number, and filters"""
        self.fill()
        self.assertEqual([line.split("  ")[0] for line in self.ok("list")], ["4", "2", "1", "3"])
        self.assertEqual([line.split("  ")[0] for line in self.ok("list", "--month", "2026-12", "--category", "food")], ["1", "3"])
        self.assertTrue(self.refused("list", "--month", "December").stderr.startswith("error:"))

    def test_summary(self):
        """3. summary puts the largest category first and ends with the total"""
        self.fill()
        self.assertEqual(self.ok("summary", "--month", "2026-12"), ["transport  40.00", "food  19.75", "total  59.75"])

    def test_exact(self):
        """3. Many small amounts add up exactly"""
        for _ in range(3):
            self.ok("add", "0.10", "stamps")
        self.assertEqual(self.ok("summary"), ["stamps  0.30", "total  0.30"])

    def test_delete(self):
        """4. delete removes one expense, and its number is never used again"""
        self.fill()
        self.assertEqual(self.ok("delete", "4"), ["Deleted 4"])
        self.assertEqual(self.ok("add", "1", "food"), ["Added 5"])
        self.assertTrue(self.refused("delete", "4").stderr.startswith("error:"))
        self.assertTrue(self.refused("delete", "x").stderr.startswith("error:"))
