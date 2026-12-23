"""Process streams of any length. No function here may collect its whole input."""

from collections import deque


def take(n, values):
    """Yield the first n values and never ask for more than n."""
    # lab:begin Mind n = 0, and stop before you request value number n + 1.
    if n <= 0:
        return
    for position, value in enumerate(values, start=1):
        yield value
        if position == n:
            return
    # lab:end


def records(lines):
    """Turn "12:01 ERROR disk full" into {"time": ..., "level": ..., "message": ...}. Skip lines without three parts."""
    # lab:begin split(maxsplit=2) keeps the spaces of the message.
    for line in lines:
        parts = line.split(maxsplit=2)
        if len(parts) == 3:
            yield dict(zip(("time", "level", "message"), (*parts[:2], parts[2].rstrip())))
    # lab:end


def dedupe(values):
    """Yield each value only the first time it appears."""
    # lab:begin
    seen = set()
    for value in values:
        if value not in seen:
            seen.add(value)
            yield value
    # lab:end


def batches(values, size):
    """Yield lists of size values. The last list may be shorter, but it is never empty."""
    # lab:begin
    batch = []
    for value in values:
        batch.append(value)
        if len(batch) == size:
            yield batch
            batch = []
    if batch:
        yield batch
    # lab:end


def moving_average(numbers, width):
    """Yield the average of the last width numbers, as soon as there are that many."""
    # lab:begin deque(maxlen=width) forgets the oldest number.
    window = deque(maxlen=width)
    for number in numbers:
        window.append(number)
        if len(window) == width:
            yield sum(window) / width
    # lab:end


def merge(a, b):
    """Merge two sorted sources into one sorted stream."""
    # lab:begin end = object() is a value that no source can contain. next(a, end) returns it when a is empty.
    end = object()
    a, b = iter(a), iter(b)
    x, y = next(a, end), next(b, end)
    while x is not end or y is not end:
        if y is end or (x is not end and x <= y):
            yield x
            x = next(a, end)
        else:
            yield y
            y = next(b, end)
    # lab:end


def walk(tree):
    """Yield the names in {"name": ..., "children": [...]}, parents before children."""
    # lab:begin yield from helps with the children. The key children may be missing.
    yield tree["name"]
    for child in tree.get("children", []):
        yield from walk(child)
    # lab:end
