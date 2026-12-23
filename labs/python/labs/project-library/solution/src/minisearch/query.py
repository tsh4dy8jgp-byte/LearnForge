"""Reads queries such as: green "black tea" -milk OR coffee."""

import re
from dataclasses import dataclass, field

from .text import tokenize

PART = re.compile(r'\s*(?P<minus>-?)(?:"(?P<phrase>[^"]*)(?P<end>"?)|(?P<word>[^\s"]+))')


class QueryError(ValueError):
    """The query cannot be understood. position is the index of the mistake in the text."""

    def __init__(self, message: str, position: int) -> None:
        super().__init__(f"{message} at position {position}")
        self.position = position


@dataclass
class Group:
    """Phrases (lists of words) that must all occur, and phrases that must not."""

    wanted: list[list[str]] = field(default_factory=list)
    excluded: list[list[str]] = field(default_factory=list)


def parse(text: str) -> list[Group]:
    """Return the groups between OR. An empty query gives an empty list."""
    groups, start, position = [Group()], 0, 0
    text = text.rstrip()
    while position < len(text):
        match = PART.match(text, position)
        if match is None:
            raise QueryError("cannot read the query", position)
        begin, position = match.start("minus"), match.end()
        if match["word"] == "OR" and not match["minus"]:
            close(groups[-1], start, begin)
            groups.append(Group())
            start = begin
            continue
        if match["phrase"] is not None and not match["end"]:
            raise QueryError("a quote has no end", match.start("phrase") - 1)
        words = tokenize(match["word"] or match["phrase"] or "")
        if words:
            (groups[-1].excluded if match["minus"] else groups[-1].wanted).append(words)
    if len(groups) == 1 and not groups[0].wanted and not groups[0].excluded:
        return []
    close(groups[-1], start, len(text))
    return groups


def close(group: Group, start: int, end: int) -> None:
    if group.excluded and not group.wanted:
        raise QueryError("only excluded words", start)
    if not group.wanted:
        raise QueryError("OR needs a word on both sides", start if start else end)
