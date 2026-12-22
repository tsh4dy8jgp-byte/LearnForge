-- lab:begin Five tables, one unique index and one view. The description is in rules.md.
-- lab:give CREATE TABLE person (id INTEGER PRIMARY KEY);
CREATE TABLE person (
  id INTEGER PRIMARY KEY,
  name TEXT NOT NULL,
  email TEXT NOT NULL COLLATE NOCASE UNIQUE
);
CREATE TABLE course (
  id INTEGER PRIMARY KEY,
  title TEXT NOT NULL CHECK (title <> ''),
  places INTEGER NOT NULL CHECK (places >= 1)
);
CREATE TABLE lesson (
  id INTEGER PRIMARY KEY,
  course_id INTEGER NOT NULL REFERENCES course(id) ON DELETE CASCADE,
  position INTEGER NOT NULL CHECK (position >= 1),
  title TEXT NOT NULL,
  UNIQUE (course_id, position)
);
CREATE TABLE enrolment (
  person_id INTEGER NOT NULL REFERENCES person(id) ON DELETE CASCADE,
  course_id INTEGER NOT NULL REFERENCES course(id) ON DELETE CASCADE,
  role TEXT NOT NULL CHECK (role IN ('student', 'teacher')),
  since TEXT NOT NULL,
  PRIMARY KEY (person_id, course_id)
);
CREATE TABLE submission (
  id INTEGER PRIMARY KEY,
  person_id INTEGER NOT NULL REFERENCES person(id) ON DELETE RESTRICT,
  lesson_id INTEGER NOT NULL REFERENCES lesson(id) ON DELETE CASCADE,
  sent TEXT NOT NULL,
  points INTEGER CHECK (points BETWEEN 0 AND 100)
);
CREATE UNIQUE INDEX one_open_submission ON submission(person_id, lesson_id) WHERE points IS NULL;
CREATE VIEW course_overview AS
SELECT c.id AS course_id, c.title,
       (SELECT COUNT(*) FROM lesson l WHERE l.course_id = c.id) AS lessons,
       (SELECT COUNT(*) FROM enrolment e WHERE e.course_id = c.id AND e.role = 'student') AS students,
       c.places - (SELECT COUNT(*) FROM enrolment e WHERE e.course_id = c.id AND e.role = 'student') AS free
FROM course c;
-- lab:end
