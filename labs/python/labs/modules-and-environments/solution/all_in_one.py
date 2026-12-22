"""One long file. Move its functions into the package textkit, then forget this file."""

import re


def slugify(text):
    """Turn "Hello, World!" into "hello-world"."""
    return "-".join(re.findall(r"[a-z0-9]+", text.lower()))


def word_count(text):
    return len(text.split())


def shorten(text, width):
    """Cut a text at a word boundary and add "..." when it is too long."""
    if len(text) <= width:
        return text
    return text[: width - 3].rsplit(" ", 1)[0] + "..."


def reading_minutes(text, words_per_minute=200):
    """Round up, and never return 0."""
    return max(1, -(-word_count(text) // words_per_minute))
