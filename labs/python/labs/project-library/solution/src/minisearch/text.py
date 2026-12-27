"""From text to words in normal form."""

import re
import unicodedata

WORD = re.compile(r"[^\W_]+")


def tokenize(text: str) -> list[str]:
    plain = unicodedata.normalize("NFKD", text.casefold())
    return WORD.findall("".join(sign for sign in plain if not unicodedata.combining(sign)))
