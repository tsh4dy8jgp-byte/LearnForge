# A course platform

Write the tables for this description into `schema.sql`. Use exactly these names for tables and columns. The database is SQLite, times are texts such as `2026-03-01 10:00`.

- A **person** has an `id`, a `name` and an `email`. Both must be given. Each e-mail address exists once, and upper and lower case make no difference.
- A **course** has an `id`, a `title` and a number of `places`. The title is not empty, and there is at least one place.
- A **lesson** has an `id` and belongs to a course (`course_id`). It has a `position` in the course (1, 2, 3 ...) and a `title`. Each position exists once in a course.
- An **enrolment** says that a person (`person_id`) takes part in a course (`course_id`). It has a `role`, which is `student` or `teacher`, and a day `since`. A person is enrolled in a course at most once.
- A **submission** is the work of a person (`person_id`) for a lesson (`lesson_id`). It has an `id`, a time `sent`, and perhaps a number of `points` from 0 to 100. As long as it has no points it is open. A person has at most one open submission for each lesson, but any number of graded ones.
- If a course is deleted, its lessons and enrolments disappear, and the submissions for these lessons as well.
- A person with submissions cannot be deleted. The enrolments of other persons disappear with the person.

The view **course_overview** shows for every course, also without lessons or people: `course_id`, `title`, `lessons` (how many), `students` (how many, without teachers) and `free` (places minus students).
