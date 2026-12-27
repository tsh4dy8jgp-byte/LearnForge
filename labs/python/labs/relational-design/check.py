import sqlite3
import unittest
from pathlib import Path

VALID = """
INSERT INTO person (id, name, email) VALUES (1, 'Ana', 'ana@example.org'), (2, 'Ben', 'ben@example.org'), (3, 'Cem', 'cem@example.org');
INSERT INTO course (id, title, places) VALUES (1, 'Python', 2), (2, 'Tea', 1);
INSERT INTO lesson (id, course_id, position, title) VALUES (1, 1, 1, 'Loops'), (2, 1, 2, 'Lists'), (3, 2, 1, 'Water');
INSERT INTO enrolment (person_id, course_id, role, since) VALUES (1, 1, 'student', '2026-03-01'), (2, 1, 'teacher', '2026-03-01'), (3, 1, 'student', '2026-03-02');
INSERT INTO submission (id, person_id, lesson_id, sent, points) VALUES (1, 1, 1, '2026-03-02 10:00', 40), (2, 1, 1, '2026-03-03 10:00', 80), (3, 1, 1, '2026-03-04 10:00', NULL), (4, 1, 2, '2026-03-04 10:00', NULL);
"""


class RelationalDesign(unittest.TestCase):
    def setUp(self):
        self.db = sqlite3.connect(":memory:")
        self.addCleanup(self.db.close)
        self.db.executescript("PRAGMA foreign_keys = ON;" + Path("schema.sql").read_text(encoding="utf-8"))
        self.db.executescript(VALID)
        self.db.execute("PRAGMA foreign_keys = ON")

    def refused(self, *statements):
        for statement in statements:
            with self.assertRaises(sqlite3.IntegrityError, msg=f"\nshould be refused: {statement}"):
                self.db.execute(statement)

    def count(self, table):
        return self.db.execute(f"SELECT COUNT(*) FROM {table}").fetchone()[0]

    def test_valid(self):
        """3. All valid rows are accepted"""
        self.assertEqual([self.count(t) for t in ("person", "course", "lesson", "enrolment", "submission")], [3, 2, 3, 3, 4])

    def test_missing(self):
        """4. Missing values are refused"""
        self.refused("INSERT INTO person (name) VALUES ('X')", "INSERT INTO person (email) VALUES ('x@example.org')", "INSERT INTO course (title) VALUES ('X')",
                     "INSERT INTO lesson (position, title) VALUES (9, 'X')", "INSERT INTO enrolment (person_id, course_id, since) VALUES (1, 2, '2026-01-01')",
                     "INSERT INTO submission (person_id, sent) VALUES (1, '2026-01-01')")

    def test_unique(self):
        """4. Doubles are refused"""
        self.refused("INSERT INTO person (name, email) VALUES ('X', 'ANA@example.org')", "INSERT INTO lesson (course_id, position, title) VALUES (1, 2, 'X')",
                     "INSERT INTO enrolment VALUES (1, 1, 'teacher', '2026-03-01')")
        self.db.execute("INSERT INTO lesson (course_id, position, title) VALUES (2, 2, 'same position in another course')")

    def test_values(self):
        """4. Impossible values and references are refused"""
        self.refused("INSERT INTO course (title, places) VALUES ('', 5)", "INSERT INTO course (title, places) VALUES ('X', 0)", "INSERT INTO lesson (course_id, position, title) VALUES (1, 0, 'X')",
                     "INSERT INTO enrolment (person_id, course_id, role, since) VALUES (1, 2, 'boss', '2026-01-01')", "INSERT INTO enrolment (person_id, course_id, role, since) VALUES (99, 2, 'student', '2026-01-01')",
                     "INSERT INTO submission (person_id, lesson_id, sent, points) VALUES (1, 1, '2026-01-01', 101)", "INSERT INTO submission (person_id, lesson_id, sent, points) VALUES (1, 1, '2026-01-01', -1)")

    def test_open(self):
        """5. One open submission, any number of graded ones"""
        self.refused("INSERT INTO submission (person_id, lesson_id, sent) VALUES (1, 1, '2026-03-05 10:00')")
        self.db.execute("INSERT INTO submission (person_id, lesson_id, sent) VALUES (3, 1, '2026-03-05 10:00')")
        self.db.execute("UPDATE submission SET points = 90 WHERE id = 3")
        self.db.execute("INSERT INTO submission (person_id, lesson_id, sent) VALUES (1, 1, '2026-03-05 10:00')")

    def test_delete(self):
        """6. Deleting follows the rules"""
        self.refused("DELETE FROM person WHERE id = 1")
        self.db.execute("DELETE FROM person WHERE id = 3")
        self.assertEqual(self.count("enrolment"), 2)
        self.db.execute("DELETE FROM course WHERE id = 1")
        self.assertEqual([self.count(t) for t in ("lesson", "enrolment", "submission", "person")], [1, 0, 0, 2])

    def test_view(self):
        """7. course_overview counts correctly, also for empty courses"""
        self.db.execute("INSERT INTO course (id, title, places) VALUES (3, 'Empty', 7)")
        rows = self.db.execute("SELECT course_id, title, lessons, students, free FROM course_overview ORDER BY course_id").fetchall()
        self.assertEqual(rows, [(1, "Python", 2, 2, 0), (2, "Tea", 1, 0, 1), (3, "Empty", 0, 0, 7)])
