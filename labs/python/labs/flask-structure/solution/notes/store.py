"""Keeps notes in memory. A database could offer the same methods."""

from .rules import clean_title


class TooMany(Exception):
    """The store is full."""


class NoteStore:
    def __init__(self, limit):
        self._limit, self._notes, self._next = limit, {}, 1

    def all(self):
        return sorted(self._notes.items())

    def add(self, title):
        """Return (id, cleaned title). Raise ValueError or TooMany."""
        title = clean_title(title)
        if len(self._notes) >= self._limit:
            raise TooMany("there are too many notes")
        id, self._next = self._next, self._next + 1
        self._notes[id] = title
        return id, title

    def remove(self, id):
        """Raise KeyError if the note is unknown."""
        del self._notes[id]
