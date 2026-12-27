"""Count and compare words."""

from importlib.metadata import version

from .core import compare, count_words

__version__ = version("wordtool")
__all__ = ["compare", "count_words"]
