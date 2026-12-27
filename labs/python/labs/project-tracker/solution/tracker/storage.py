"""Load and save. Nothing here knows about totals or the terminal."""
# lab:begin Milestone 1 and 4. Keep the next number in the file too, so that IDs are never used twice.

import json
import os
from pathlib import Path

from tracker.core import TrackerError


def data_file():
    return Path(os.environ.get("TRACKER_FILE", "expenses.json"))


def load():
    path = data_file()
    if not path.exists():
        return {"next_id": 1, "expenses": []}
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
        data["next_id"], data["expenses"]
    except (ValueError, KeyError, TypeError):
        raise TrackerError(f"{path} is damaged. Nothing was changed.") from None
    return data


def save(data):
    path = data_file()
    temporary = path.with_name(path.name + ".tmp")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
    os.replace(temporary, path)
# lab:end
