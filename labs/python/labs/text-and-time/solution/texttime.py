"""Read messy text and calculate with dates."""

import re
import unicodedata
from collections import defaultdict
from datetime import UTC, date, datetime, time, timedelta
from typing import NamedTuple
from zoneinfo import ZoneInfo


class Line(NamedTuple):
    time: datetime
    level: str
    message: str


def parse_line(text):
    """Parse "2026-03-01T10:00:00Z ERROR disk full". Return None for a line that looks different.

    An offset such as +02:00 is allowed instead of Z. The time in the result is in UTC.
    """
    # lab:begin Use named groups. datetime.fromisoformat understands Z and offsets. Convert with astimezone(UTC).
    match = re.fullmatch(r"(?P<time>\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:Z|[+-]\d{2}:\d{2})) (?P<level>[A-Z]+) (?P<message>.*)", text)
    if not match:
        return None
    return Line(datetime.fromisoformat(match["time"]).astimezone(UTC), match["level"], match["message"])
    # lab:end


def mask(text):
    """Hide card numbers: 13 to 19 digits, maybe grouped by single spaces or hyphens. Keep the last four digits.

    "4111 1111 1111 1111" becomes "**** **** **** 1111". The spaces stay where they are.
    """
    # lab:begin re.sub accepts a function that receives the match and returns the new text.
    def hide(match):
        number, digits_left = match[0], sum(c.isdigit() for c in match[0])
        result = []
        for sign in number:
            if sign.isdigit():
                result.append("*" if digits_left > 4 else sign)
                digits_left -= 1
            else:
                result.append(sign)
        return "".join(result)

    return re.sub(r"(?<!\d)\d(?:[ -]?\d){12,18}(?!\d)", hide, text)
    # lab:end


def slugify(text):
    """"Crème brûlée, 2 Stück!" becomes "creme-brulee-2-stuck"."""
    # lab:begin NFKD splits a letter from its accent. Encoding to ASCII with errors="ignore" drops the accents.
    plain = unicodedata.normalize("NFKD", text).encode("ascii", "ignore").decode().lower()
    return re.sub(r"[^a-z0-9]+", "-", plain).strip("-")
    # lab:end


def parse_duration(text):
    """"1h30m", "45m", "90s" and "1h5s" become a timedelta. Anything else raises ValueError."""
    # lab:begin Three optional groups in a fixed order. An empty text also fits such a pattern, so test for it.
    match = re.fullmatch(r"(?:(?P<hours>\d+)h)?(?:(?P<minutes>\d+)m)?(?:(?P<seconds>\d+)s)?", text)
    if not match or not text:
        raise ValueError(f"not a duration: {text!r}")
    return timedelta(**{name: int(value) for name, value in match.groupdict(default="0").items()})
    # lab:end


def next_run(now, at, zone):
    """Return the next moment, in UTC, at which clocks in the zone show `at`. It lies strictly after now."""
    # lab:begin Combine the local day with `at` and compare. Go to the next day with a date, not with 24 hours.
    local_day = now.astimezone(ZoneInfo(zone)).date()
    for days in (0, 1, 2):
        moment = datetime.combine(local_day + timedelta(days=days), at, ZoneInfo(zone)).astimezone(UTC)
        if moment > now:
            return moment
    # lab:end


def working_days(start, end):
    """Count Monday to Friday from start to end. Both days count. 0 if end lies before start."""
    # lab:begin
    days = (start + timedelta(days=n) for n in range((end - start).days + 1))
    return sum(day.isoweekday() <= 5 for day in days)
    # lab:end


def group_by_day(moments, zone):
    """Group aware moments by the local day of the zone: {date: [moments in the given order]}."""
    # lab:begin
    result = defaultdict(list)
    for moment in moments:
        result[moment.astimezone(ZoneInfo(zone)).date()].append(moment)
    return dict(result)
    # lab:end


if __name__ == "__main__":
    print(parse_line("2026-03-01T10:00:00+02:00 ERROR disk full"))
    print(slugify("Crème brûlée, 2 Stück!"))
    print(next_run(datetime.now(UTC), time(9), "Europe/Berlin"), working_days(date.today(), date(date.today().year, 12, 31)))
