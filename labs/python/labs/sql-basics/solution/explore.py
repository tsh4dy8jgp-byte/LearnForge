"""Type queries against the bicycle database. An empty line ends the program."""

import sqlite3
from pathlib import Path

db = sqlite3.connect(":memory:")
for name in ("schema.sql", "data.sql"):
    db.executescript(Path(__file__).with_name(name).read_text(encoding="utf-8"))
while query := input("sql> ").strip():
    try:
        cursor = db.execute(query)
        print(*(column[0] for column in cursor.description or ()), sep=" | ")
        for row in cursor:
            print(*row, sep=" | ")
    except sqlite3.Error as error:
        print("Error:", error)
