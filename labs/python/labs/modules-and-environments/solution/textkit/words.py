# lab:begin Move slugify and shorten here, with the import they need.
"""Change single texts."""

import re


def slugify(text):
    """Turn "Hello, World!" into "hello-world"."""
    return "-".join(re.findall(r"[a-z0-9]+", text.lower()))


def shorten(text, width):
    """Cut a text at a word boundary and add "..." when it is too long."""
    if len(text) <= width:
        return text
    return text[: width - 3].rsplit(" ", 1)[0] + "..."
# lab:end
