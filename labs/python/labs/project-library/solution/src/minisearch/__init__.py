"""minisearch: a small search library."""

from .index import Index
from .query import QueryError
from .text import tokenize

__all__ = ["Index", "QueryError", "tokenize"]
