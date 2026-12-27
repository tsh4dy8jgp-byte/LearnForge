import subprocess
import sys
import tempfile
import time
import unittest
from pathlib import Path

import reminders as m

HERE = Path(__file__).parent / "solution"


class Mail:
    def __init__(self, failures=0):
        self.sent, self.failures, self.tries = [], failures, 0

    def send(self, to, text):
        self.tries += 1
        if self.failures:
            self.failures -= 1
            raise ConnectionError("no route")
        self.sent.append((to, text))


def broken(name, changes):
    source = (HERE / name).read_text(encoding="utf-8")
    for old, new in changes:
        assert source.count(old) == 1, f"the lab itself is broken: {old}"
        yield source.replace(old, new)


class TestDesign(unittest.TestCase):
    def world(self, failures=0):
        self.now, self.slept, self.mail = 100.0, [], Mail(failures)
        try:
            return m.Reminders(mail=self.mail, clock=lambda: self.now, sleep=self.slept.append)
        except TypeError as error:
            self.fail(f"Reminders must accept mail, clock and sleep: {error}")

    def test_injected(self):
        """2. Reminders receives mail, clock and sleep"""
        service = self.world()
        service.add(m.Reminder("a@example.org", "Water the plants", 100))
        self.assertEqual((service.send_due(), self.mail.sent), (1, [("a@example.org", "Water the plants")]))

    def test_once(self):
        """3. Sends what is due, exactly once"""
        service = self.world()
        for due in (99, 100, 101):
            service.add(m.Reminder(str(due), "x", due))
        self.assertEqual((service.send_due(), service.send_due()), (2, 0))
        self.now = 200
        self.assertEqual((service.send_due(), len(self.mail.sent)), (1, 3))

    def test_retry(self):
        """4. Waits 1, 2 and 4 seconds, and keeps the reminder after four failures"""
        service = self.world(failures=4)
        service.add(m.Reminder("a", "x", 1))
        self.assertEqual((service.send_due(), self.slept, self.mail.tries), (0, [1, 2, 4], 4))
        self.assertEqual((service.send_due(), len(self.slept)), (1, 3))

    def run_tests(self, tests, name, source):
        with tempfile.TemporaryDirectory() as folder:
            Path(folder, name).write_text(source, encoding="utf-8")
            Path(folder, tests).write_text(Path(tests).read_text(encoding="utf-8"), encoding="utf-8")
            start = time.perf_counter()
            result = subprocess.run([sys.executable, "-m", "pytest", "-q", "-x", "--tb=short", "-p", "no:cacheprovider", tests], cwd=folder, capture_output=True, text=True, timeout=60)
            return result.returncode, time.perf_counter() - start, result.stdout[-600:]

    def judge(self, tests, name, changes):
        code, seconds, output = self.run_tests(tests, name, (HERE / name).read_text(encoding="utf-8").replace("# lab:", "# "))
        self.assertEqual(code, 0, f"your tests must pass for the model solution\n{output}")
        self.assertLess(seconds, 20, "do your tests really sleep?")
        missed = sum(self.run_tests(tests, name, source)[0] == 0 for source in broken(name, changes))
        self.assertEqual(missed, 0, f"{missed} of {len(changes)} broken versions escaped")

    def test_reminder_tests(self):
        """5. Your tests catch broken versions of Reminders"""
        self.judge("test_reminders.py", "reminders.py", [
            ("reminder.due <= self._clock()", "reminder.due < self._clock()"), ("                reminder.sent = True\n", ""),
            ("WAITS = (1, 2, 4)", "WAITS = (1, 1, 1)"), ("        return False\n", "        return True\n")])

    def test_properties(self):
        """6. Your properties catch broken versions of small.py"""
        self.judge("test_properties.py", "small.py", [
            ("if result and result[-1][0] == letter:", "if False:"), ("letter * count", "letter * min(count, 3)"),
            ('" ".join(text.split())', '" ".join(text.split(" "))'), ('" ".join(text.split())', '" ".join(dict.fromkeys(text.split()))'),
            ("[part + 1] * rest + [part] * (people - rest)", "[part] * people"), ("[part + 1] * rest + [part] * (people - rest)", "[part + rest] + [part] * (people - 1)")])
