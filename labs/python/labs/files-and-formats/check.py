import json
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import importer


class FilesAndFormats(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.path = Path(self.folder.name) / "orders.csv"
        self.path.write_text('id,customer,amount\n1,Ana,12.50\n2,"Li, Eva","7,25"\n\n3,,4.00\n4,Ben,free\n5,Zoë,10\nx,Cem,3.00\n', encoding="utf-8")

    def test_read_rows(self):
        """read_rows: line numbers, quoted commas, no empty rows"""
        rows = list(importer.read_rows(self.path))
        self.assertEqual([line for line, _ in rows], [2, 3, 5, 6, 7, 8])
        self.assertEqual(rows[1][1]["customer"], "Li, Eva")

    def test_clean(self):
        """clean: exact cents"""
        self.assertEqual(importer.clean({"id": "2", "customer": " Eva ", "amount": "7,25"}), {"id": 2, "customer": "Eva", "cents": 725})
        self.assertEqual(importer.clean({"id": "2", "customer": "Eva", "amount": "1.15"})["cents"], 115, "floats lose a cent here")

    def test_clean_refuses(self):
        """clean: names the problem"""
        for row, words in [(("1", "", "2"), "customer"), (("1", "Ana", "free"), "free"), (("x", "Ana", "2"), "x")]:
            with self.assertRaisesRegex(ValueError, words):
                importer.clean(dict(zip(("id", "customer", "amount"), row)))

    def test_load(self):
        """load: every row is either good or explained"""
        good, bad = importer.load(self.path)
        self.assertEqual([row["id"] for row in good], [1, 2, 5])
        self.assertEqual(len(bad), 3)
        self.assertTrue(bad[0].startswith("line 5: "), bad[0])

    def test_write_report(self):
        """write_report: complete and readable"""
        target = Path(self.folder.name) / "report.json"
        good, bad = importer.load(self.path)
        importer.write_report(target, good, bad)
        report = json.loads(target.read_text(encoding="utf-8"))
        self.assertEqual((report["rows"], report["total_cents"], report["customers"]), (3, 2975, ["Ana", "Li, Eva", "Zoë"]))
        self.assertEqual(report["refused"], bad)

    def test_report_is_safe(self):
        """write_report: the old report survives a crash before the rename"""
        target = Path(self.folder.name) / "report.json"
        target.write_text("old", encoding="utf-8")
        with mock.patch("os.replace", side_effect=OSError("power cut")), self.assertRaises(OSError):
            importer.write_report(target, [], [])
        self.assertEqual(target.read_text(encoding="utf-8"), "old")

    def test_tail(self):
        """tail: the last lines"""
        path = Path(self.folder.name) / "log.txt"
        path.write_text("a\nb\nc\nd\n", encoding="utf-8")
        self.assertEqual((importer.tail(path, 2), importer.tail(path, 9)), (["c", "d"], ["a", "b", "c", "d"]))
