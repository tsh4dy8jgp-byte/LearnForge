"""Count and compare words."""

import re
from collections import Counter
from importlib.resources import files

STOP = set((files("wordtool") / "stopwords.txt").read_text(encoding="utf-8").split())


def count_words(text, keep_stop_words=False):
    """Return a Counter of the words in lower case. Leave out very common words unless told otherwise."""
    words = re.findall(r"[^\W\d_]+", text.lower())
    return Counter(w for w in words if keep_stop_words or w not in STOP)


def compare(first, second):
    """Return how similar two texts are, from 0.0 (no common word) to 1.0 (the same words)."""
    a, b = set(count_words(first)), set(count_words(second))
    return len(a & b) / len(a | b) if a | b else 1.0
