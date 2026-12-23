import unittest
from datetime import UTC, date, datetime, time, timedelta

import texttime as t


class TextAndTime(unittest.TestCase):
    def test_parse_line(self):
        """1. parse_line: named parts, time in UTC"""
        line = t.parse_line("2026-03-01T10:00:00+02:00 ERROR disk full on srv-1")
        self.assertEqual((line.time, line.level, line.message), (datetime(2026, 3, 1, 8, tzinfo=UTC), "ERROR", "disk full on srv-1"))
        self.assertEqual(line.time.utcoffset(), timedelta(0))
        self.assertEqual(t.parse_line("2026-03-01T10:00:00Z INFO ").message, "")
        for bad in ("", "disk full", "2026-03-01T10:00:00 INFO no zone", "x 2026-03-01T10:00:00Z INFO a"):
            self.assertIsNone(t.parse_line(bad), bad)

    def test_mask(self):
        """2. mask: hides card numbers and leaves other numbers alone"""
        self.assertEqual(t.mask("pay 4111 1111 1111 1111 now"), "pay **** **** **** 1111 now")
        self.assertEqual(t.mask("4111111111111111, 4222-2222-2222-2"), "************1111, ****-****-*222-2")
        for text in ("order 123456789012", "call 030 1234567", "id 12345678901234567890"):
            self.assertEqual(t.mask(text), text)

    def test_slugify(self):
        """3. slugify"""
        cases = {"Crème brûlée, 2 Stück!": "creme-brulee-2-stuck", "  --Hello--World-- ": "hello-world", "???": ""}
        for text, slug in cases.items():
            self.assertEqual(t.slugify(text), slug)

    def test_parse_duration(self):
        """4. parse_duration: accepts three units and refuses the rest"""
        cases = {"1h30m": 5400, "45m": 2700, "90s": 90, "1h5s": 3605, "2h0m1s": 7201}
        for text, seconds in cases.items():
            self.assertEqual(t.parse_duration(text), timedelta(seconds=seconds))
        for bad in ("", "5", "m", "30m1h", "1h 30m", "-5m", "1.5h", "5m!"):
            with self.assertRaises(ValueError, msg=bad):
                t.parse_duration(bad)

    def test_next_run(self):
        """5. next_run: today, tomorrow, and right when the clocks change"""
        def run(*now, at=time(9), zone="Europe/Berlin"):
            return t.next_run(datetime(*now, tzinfo=UTC), at, zone)

        self.assertEqual(run(2026, 1, 5, 7), datetime(2026, 1, 5, 8, tzinfo=UTC))
        self.assertEqual(run(2026, 1, 5, 8), datetime(2026, 1, 6, 8, tzinfo=UTC), "strictly after now")
        self.assertEqual(run(2026, 3, 28, 12), datetime(2026, 3, 29, 7, tzinfo=UTC), "summer time starts on this night")
        self.assertEqual(run(2026, 10, 24, 12), datetime(2026, 10, 25, 8, tzinfo=UTC), "summer time ends on this night")
        self.assertEqual(run(2026, 1, 5, 23, zone="Asia/Tokyo"), datetime(2026, 1, 6, 0, tzinfo=UTC), "it is already tomorrow in Tokyo")

    def test_working_days(self):
        """6. working_days: both ends count"""
        self.assertEqual(t.working_days(date(2026, 3, 2), date(2026, 3, 8)), 5)
        self.assertEqual(t.working_days(date(2026, 3, 6), date(2026, 3, 9)), 2)
        self.assertEqual((t.working_days(date(2026, 3, 7), date(2026, 3, 8)), t.working_days(date(2026, 3, 9), date(2026, 3, 6))), (0, 0))

    def test_group_by_day(self):
        """7. group_by_day: the local day counts"""
        moments = [datetime(2026, 7, 1, hour, tzinfo=UTC) for hour in (3, 21, 23)]
        self.assertEqual(t.group_by_day(moments, "Europe/Berlin"), {date(2026, 7, 1): moments[:2], date(2026, 7, 2): moments[2:]})
        self.assertEqual(list(t.group_by_day(moments, "America/New_York")), [date(2026, 6, 30), date(2026, 7, 1)])
