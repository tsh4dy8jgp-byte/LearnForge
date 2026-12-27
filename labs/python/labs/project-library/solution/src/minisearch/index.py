"""The inverted index."""

import json
import os
from collections import defaultdict
from pathlib import Path
from typing import Self

from .query import Group, parse
from .rank import bm25
from .text import tokenize

VERSION = 1


class Index:
    """A searchable collection of texts."""

    def __init__(self) -> None:
        self._positions: dict[str, dict[str, list[int]]] = {}
        self._words: dict[str, list[str]] = {}
        self._total = 0

    def __len__(self) -> int:
        return len(self._words)

    def __contains__(self, id: object) -> bool:
        return id in self._words

    def add(self, id: str, text: str) -> None:
        """Add a document, or replace the one with this id."""
        if id in self._words:
            self.remove(id)
        self._store(id, tokenize(text))

    def _store(self, id: str, words: list[str]) -> None:
        places: dict[str, list[int]] = defaultdict(list)
        for position, word in enumerate(words):
            places[word].append(position)
        for word, positions in places.items():
            self._positions.setdefault(word, {})[id] = positions
        self._words[id] = words
        self._total += len(words)

    def remove(self, id: str) -> None:
        """Forget a document. Raise KeyError if it is unknown."""
        words = self._words.pop(id)
        self._total -= len(words)
        for word in set(words):
            found = self._positions[word]
            del found[id]
            if not found:
                del self._positions[word]

    def search(self, query: str, limit: int = 10) -> list[tuple[str, float]]:
        """The best documents as (id, score), equal scores by id."""
        groups = parse(query)
        matching = set().union(*(self._matching(group) for group in groups))
        words = {word for group in groups for phrase in group.wanted for word in phrase}
        scored = [(id, self._score(id, words)) for id in matching]
        return sorted(scored, key=lambda pair: (-pair[1], pair[0]))[:limit]

    def _matching(self, group: Group) -> set[str]:
        found = set.intersection(*(self._with(phrase) for phrase in group.wanted))
        return found.difference(*(self._with(phrase) for phrase in group.excluded))

    def _with(self, phrase: list[str]) -> set[str]:
        """Documents that contain the words of the phrase next to each other."""
        places = [self._positions.get(word, {}) for word in phrase]
        found = set(min(places, key=lambda ids: len(ids))).intersection(*places)
        if len(phrase) == 1:
            return found
        return {id for id in found if set(places[0][id]).intersection(*({p - n for p in place[id]} for n, place in enumerate(places)))}

    def _score(self, id: str, words: set[str]) -> float:
        average, length = self._total / len(self), len(self._words[id])
        found = ((self._positions.get(word, {}), word) for word in words)
        return sum(bm25(len(where[id]), length, average, len(self), len(where)) for where, _ in found if id in where)

    def save(self, path: str | Path) -> None:
        """Write a new file and put it in place in one step."""
        path = Path(path)
        temporary = path.with_name(path.name + ".tmp")
        temporary.write_text(json.dumps({"version": VERSION, "documents": self._words}), encoding="utf-8")
        os.replace(temporary, path)

    @classmethod
    def load(cls, path: str | Path) -> Self:
        """Read an index. Raise ValueError if the file is not an index of a known version."""
        data = json.loads(Path(path).read_text(encoding="utf-8"))
        if not isinstance(data, dict) or data.get("version") != VERSION:
            raise ValueError(f"{path} is not an index of version {VERSION}")
        index = cls()
        for id, words in data["documents"].items():
            index._store(id, words)
        return index
