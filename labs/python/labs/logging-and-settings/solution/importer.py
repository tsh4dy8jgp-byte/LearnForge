"""Import rows with logs, settings and exit codes that an operations team can work with."""

import argparse
import csv
import json
import logging
import sys
import tomllib
from dataclasses import dataclass, field
from datetime import UTC, datetime
from pathlib import Path

log = logging.getLogger("importer")


class SettingsError(ValueError):
    """One or more settings are wrong. The text names all of them."""


@dataclass(frozen=True)
class Settings:
    """Later sources win: defaults, TOML file, environment (IMPORT_LIMIT ...), arguments."""

    limit: int = 1000
    level: str = "INFO"
    # lab:begin The token must not appear in repr(settings).
    # lab:give token: str = ""
    token: str = field(default="", repr=False)
    # lab:end

    @classmethod
    def from_sources(cls, file=None, env=None, args=None):
        """file and args are dictionaries, env has names such as IMPORT_LIMIT. None in args means: not given.

        limit must be a whole number from 1 on, level one of DEBUG, INFO, WARNING, ERROR.
        Raise one SettingsError that names every wrong or unknown setting.
        """
        # lab:begin Merge the sources into one dictionary first. Then convert and check, and collect the problems in a list.
        names = ("limit", "level", "token")
        found = dict(file or {})
        found |= {name: env[f"IMPORT_{name.upper()}"] for name in names if f"IMPORT_{name.upper()}" in (env or {})}
        found |= {name: value for name, value in (args or {}).items() if value is not None}
        problems = [f"{name}: unknown setting" for name in found if name not in names]
        if "limit" in found:
            try:
                found["limit"] = int(found["limit"])
                if found["limit"] < 1:
                    raise ValueError
            except ValueError:
                problems.append("limit: must be a whole number from 1 on")
        if found.get("level", "INFO") not in ("DEBUG", "INFO", "WARNING", "ERROR"):
            problems.append("level: must be DEBUG, INFO, WARNING or ERROR")
        if problems:
            raise SettingsError("; ".join(problems))
        return cls(**found)
        # lab:end


class JsonFormatter(logging.Formatter):
    """One JSON object per line: time, level, logger, message, and everything in extra={"fields": {...}}."""

    def format(self, record):
        # lab:begin The time comes from record.created: datetime.fromtimestamp(..., UTC).isoformat(). Add the traceback if record.exc_info is set.
        entry = {
            "time": datetime.fromtimestamp(record.created, UTC).isoformat(),
            "level": record.levelname,
            "logger": record.name,
            "message": record.getMessage(),
            **getattr(record, "fields", {}),
        }
        if record.exc_info:
            entry["traceback"] = self.formatException(record.exc_info)
        return json.dumps(entry, ensure_ascii=False, default=str)
        # lab:end


class RedactFilter(logging.Filter):
    """Replace known secrets in the finished message by ***."""

    def __init__(self, secrets):
        super().__init__()
        self.secrets = [s for s in secrets if s]

    def filter(self, record):
        # lab:begin Build the finished text, replace, store it in record.msg and empty record.args. Return True to keep the record.
        text = record.getMessage()
        for secret in self.secrets:
            text = text.replace(secret, "***")
        record.msg, record.args = text, ()
        return True
        # lab:end


def run(lines, limit):
    """Import lines of a CSV with the columns name and cents. Return (rows, number of bad rows).

    Log a WARNING with the line number for each bad row, and one INFO line at the end with ok and bad in fields.
    Stop after `limit` rows.
    """
    # lab:begin csv.DictReader has line_num. A row is bad if the name is empty or cents is not a whole number.
    rows, bad = [], 0
    reader = csv.DictReader(lines)
    for row in reader:
        if len(rows) + bad == limit:
            break
        try:
            if not row["name"]:
                raise ValueError("no name")
            rows.append({"name": row["name"], "cents": int(row["cents"])})
        except (ValueError, TypeError) as error:
            bad += 1
            log.warning("bad row, line=%s: %s", reader.line_num, error, extra={"fields": {"line": reader.line_num}})
    log.info("import finished, ok=%s bad=%s", len(rows), bad, extra={"fields": {"ok": len(rows), "bad": bad}})
    return rows, bad
    # lab:end


def configure(settings, stream):
    handler = logging.StreamHandler(stream)
    handler.setFormatter(JsonFormatter())
    handler.addFilter(RedactFilter([settings.token]))
    log.handlers = [handler]
    log.setLevel(settings.level)
    log.propagate = False


def main(argv=None, env=None, out=None, err=None):
    """Exit code 0: all rows were good. 1: there were bad rows. 2: wrong settings, or the file is missing."""
    out, err = out or sys.stdout, err or sys.stderr
    parser = argparse.ArgumentParser(prog="importer")
    parser.add_argument("file", type=Path)
    parser.add_argument("--config", type=Path)
    parser.add_argument("--limit")
    parser.add_argument("--level")
    options = parser.parse_args(argv)
    # lab:begin Read the settings, call configure(settings, err) and run, and print each good row as JSON to out.
    try:
        file = tomllib.loads(options.config.read_text(encoding="utf-8")) if options.config else {}
        settings = Settings.from_sources(file, env, {"limit": options.limit, "level": options.level})
        text = options.file.read_text(encoding="utf-8")
    except (SettingsError, tomllib.TOMLDecodeError, OSError) as error:
        print(f"importer: {error}", file=err)
        return 2
    configure(settings, err)
    rows, bad = run(text.splitlines(), settings.limit)
    for row in rows:
        print(json.dumps(row), file=out)
    return 1 if bad else 0
    # lab:end


if __name__ == "__main__":
    import os

    sys.exit(main(env=os.environ))
