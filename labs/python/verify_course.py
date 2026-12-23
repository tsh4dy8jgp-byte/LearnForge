#!/usr/bin/env python3
"""For authors: run every example of the course again and compare it with the printed result.

    python verify_course.py                 checks packs/python.json
    python verify_course.py other-pack.json

A lesson example that shows "# Result" or "-- Result" must still print exactly that. The key of every
question "What does this program print?" must be what the program prints.
"""

import ast
import json
import os
import re
import sqlite3
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

PACK = Path(__file__).resolve().parents[2] / "packs" / "python.json"
CONTINUES = "# Continues the example above.\n"


def run(program: str) -> tuple[str, str]:
    """Return what the program prints and the last line of its error, if it stops with one."""
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "example.py"
        path.write_text(program, encoding="utf-8")
        env = {**os.environ, "PYTHONHASHSEED": "0", "PYTHONUTF8": "1", "PYTHONDONTWRITEBYTECODE": "1", "NO_COLOR": "1"}
        done = subprocess.run([sys.executable, path], cwd=folder, env=env, capture_output=True, text=True, encoding="utf-8", timeout=60)
    return done.stdout.rstrip("\n"), done.stderr.strip().split("\n")[-1] if done.returncode else ""


def example(program: str, before: str, expected: str) -> str | None:
    printed, error = run(before + program)
    if before:
        printed = printed.removeprefix(run(before)[0]).lstrip("\n")
    if error:
        printed = f"{printed}\n{error}" if printed else error
    return None if printed == expected else f"prints\n{printed}\ninstead of\n{expected}"


def table(cursor: sqlite3.Cursor, plan: bool) -> str:
    rows = [[column[0] for column in cursor.description]]
    rows += [["NULL" if value is None else str(value) for value in row] for row in cursor]
    if plan:  # The other columns differ between builds of SQLite.
        rows = [row[-1:] for row in rows]
    widths = [max(len(row[i]) for row in rows) for i in range(len(rows[0]))]
    return "\n".join("  ".join(value.ljust(width) for value, width in zip(row, widths)).rstrip() for row in rows)


def query(program: str, before: list[str], expected: str) -> str | None:
    with sqlite3.connect(":memory:") as db:
        for script in before:
            db.executescript(script)
        shown = []
        for statement in re.split(r";\s*\n|;\s*$", program):
            if statement.strip() and (cursor := db.execute(statement)).description:
                shown.append(table(cursor, statement.strip().upper().startswith("EXPLAIN QUERY PLAN")))
    printed = "\n\n".join(shown)
    return None if printed == expected else f"returns\n{printed}\ninstead of\n{expected}"


def is_python(text: str) -> bool:
    try:
        ast.parse(text)
    except SyntaxError:
        return False
    return True


def is_sql(text: str) -> bool:
    return bool(re.match(r"(--.*\n|\s)*(create|insert|select|update|delete|with|begin|alter|drop|explain|pragma)\b", text, re.I))


def jobs(pack: dict):
    for lesson in pack["lessons"]:
        python, sql = "", []
        for block in lesson["blocks"]:
            if block["kind"] != "code":
                continue
            text = re.sub(r"\\(\{\{)", r"\1", block["text"])  # \{{ is how a pack writes {{
            name = f"{lesson['id']}: {block.get('title', text[:40])}"
            program, shown, expected = text.partition("\n\n# Result\n")
            rows, returned, result = text.partition("\n\n-- Result\n")
            if returned:
                yield name, query, (rows, list(sql), result)
            if returned or is_sql(rows):
                sql.append(rows)
                continue
            continued = program.startswith(CONTINUES)
            program = program.removeprefix(CONTINUES)
            before = python if continued else ""
            if shown:
                yield name, example, (program, before, expected)
            if shown or continued or is_python(program):
                python = f"{before}{program}\n"
    for question in pack["questions"]:
        if question["kind"] == "codeOutput":
            yield question["id"], answer, (re.sub(r"\\(\{\{)", r"\1", question["code"]["source"]), question["grading"]["correct"])


def answer(program: str, correct: list[str]) -> str | None:
    printed, error = run(program)
    return None if not error and printed == correct[0] else f"prints\n{printed}{error}\nbut the key is\n{correct[0]}"


def main() -> int:
    pack = json.loads(Path(sys.argv[1] if len(sys.argv) > 1 else PACK).read_text(encoding="utf-8"))
    work = list(jobs(pack))
    with ThreadPoolExecutor(max_workers=min(8, os.cpu_count() or 1)) as pool:
        wrong = [(name, problem) for (name, _, _), problem in zip(work, pool.map(lambda job: job[1](*job[2]), work)) if problem]
    for name, problem in wrong:
        print(f"{name}\n{problem}\n")
    print(f"{len(work) - len(wrong)} of {len(work)} examples and keys verified")
    return 1 if wrong else 0


if __name__ == "__main__":
    sys.exit(main())
