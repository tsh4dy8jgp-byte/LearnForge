import io
import json
import logging
import sys
import tempfile
import unittest
from datetime import datetime, timedelta
from pathlib import Path

import importer as m

ROWS = "name,cents\ntea,350\ncoffee,abc\ncake,410\n,200\n"


class LoggingAndSettings(unittest.TestCase):
    def record(self, message="hello %s", *args, level=logging.INFO, **extra):
        record = logging.LogRecord("importer", level, "x.py", 1, message, args or ("you",), extra.pop("exc_info", None))
        record.__dict__.update(extra)
        return record

    def test_sources(self):
        """1. Settings: later sources win"""
        s = m.Settings.from_sources
        self.assertEqual((s().limit, s().level), (1000, "INFO"))
        self.assertEqual(s({"limit": 5}).limit, 5)
        self.assertEqual(s({"limit": 5, "level": "ERROR"}, {"IMPORT_LIMIT": "7", "OTHER": "x"}).limit, 7)
        settings = s({"limit": 5, "level": "ERROR"}, {"IMPORT_LIMIT": "7"}, {"limit": "9", "level": None})
        self.assertEqual((settings.limit, settings.level), (9, "ERROR"))

    def test_problems(self):
        """2. Settings: one error names all problems"""
        with self.assertRaises(m.SettingsError) as caught:
            m.Settings.from_sources({"colour": "red"}, {"IMPORT_LIMIT": "many", "IMPORT_LEVEL": "LOUD"})
        for name in ("colour", "limit", "level"):
            self.assertIn(name, str(caught.exception))
        with self.assertRaises(m.SettingsError):
            m.Settings.from_sources({"limit": 0})

    def test_repr(self):
        """3. The token does not show up in repr"""
        settings = m.Settings.from_sources({}, {"IMPORT_TOKEN": "s3cret"})
        self.assertEqual(settings.token, "s3cret")
        self.assertNotIn("s3cret", repr(settings))

    def test_json(self):
        """4. JsonFormatter: valid JSON with all fields"""
        line = m.JsonFormatter().format(self.record("say \"%s\"\nnow", "ü", fields={"rows": 3}))
        entry = json.loads(line)
        self.assertNotIn("\n", line)
        self.assertEqual((entry["level"], entry["logger"], entry["message"], entry["rows"]), ("INFO", "importer", 'say "ü"\nnow', 3))
        self.assertEqual(datetime.fromisoformat(entry["time"]).utcoffset(), timedelta(0))
        try:
            1 / 0
        except ZeroDivisionError:
            self.assertIn("ZeroDivisionError", m.JsonFormatter().format(self.record(exc_info=sys.exc_info())))

    def test_redact(self):
        """5. RedactFilter: hides a secret that arrives as an argument"""
        record = self.record("token is %s, id %s", "s3cret", 7)
        self.assertTrue(m.RedactFilter(["s3cret", ""]).filter(record))
        self.assertEqual(record.getMessage(), "token is ***, id 7")

    def test_run(self):
        """6. run: one warning for each bad row, one line at the end"""
        with self.assertLogs("importer", "INFO") as logs:
            rows, bad = m.run(ROWS.splitlines(), 100)
        self.assertEqual((rows, bad), ([{"name": "tea", "cents": 350}, {"name": "cake", "cents": 410}], 2))
        self.assertEqual([r.levelname for r in logs.records], ["WARNING", "WARNING", "INFO"])
        self.assertIn("3", logs.records[0].getMessage(), "the line number is missing")
        self.assertEqual(logs.records[2].fields, {"ok": 2, "bad": 2})
        with self.assertLogs("importer", "INFO"):
            self.assertEqual(len(m.run(ROWS.splitlines(), 1)[0]), 1)

    def main(self, text, *args, env=None):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder, "rows.csv")
            path.write_text(text, encoding="utf-8")
            out, err = io.StringIO(), io.StringIO()
            return m.main([str(path), *args], env or {}, out, err), out.getvalue(), err.getvalue()

    def test_main(self):
        """7. main: exit codes, results on out, logs on err"""
        code, out, err = self.main(ROWS)
        self.assertEqual((code, [json.loads(line)["name"] for line in out.splitlines()]), (1, ["tea", "cake"]))
        self.assertEqual([json.loads(line)["level"] for line in err.splitlines()], ["WARNING", "WARNING", "INFO"])
        self.assertEqual(self.main("name,cents\ntea,350\n")[0], 0)
        code, out, err = self.main(ROWS, "--limit", "0")
        self.assertEqual((code, out), (2, ""))
        self.assertIn("limit", err)
        self.assertEqual(self.main(ROWS, "--config", "missing.toml")[0], 2)
