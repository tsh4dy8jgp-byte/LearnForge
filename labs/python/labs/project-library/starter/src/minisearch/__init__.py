"""minisearch: a small search library. The checks use only what is described here.

Split the work into modules (text, index, query, rank, store, cli) and import the public names here.
"""


class QueryError(ValueError):
    """The query cannot be understood. position is the index of the mistake in the text."""

    def __init__(self, message, position):
        super().__init__(f"{message} at position {position}")
        self.position = position


def tokenize(text):
    """Words in normal form, in order: "Crème 2 GO!" gives ["creme", "2", "go"]. Letters and digits count, case and accents do not."""
    raise NotImplementedError


class Index:
    """A searchable collection of texts.

    add(id, text)           add a document, or replace the one with this id
    remove(id)              forget a document, KeyError if it is unknown
    len(index), id in index
    search(query, limit=10) list of (id, score), best first, equal scores by id
    save(path), Index.load(path)

    Queries: all words must occur. -word excludes. "two words" must be neighbours. a OR b accepts either side;
    OR binds weaker than words that stand next to each other: green tea OR coffee means (green tea) OR coffee.
    An empty query finds nothing. QueryError: a quote without an end, OR without two sides, only excluded words.

    Score: BM25 as in the plan, added up over all different words of the query that are not excluded.
    """

    def add(self, id, text):
        raise NotImplementedError
