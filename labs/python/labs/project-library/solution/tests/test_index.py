from hypothesis import given
from hypothesis import strategies as st

from minisearch import Index, tokenize

texts = st.text(alphabet="abc ", max_size=12)


def slow_search(documents, words):
    """Reads every document: slow and clearly right."""
    return {id for id, text in documents.items() if words and all(word in tokenize(text) for word in words)}


@given(st.dictionaries(st.sampled_from("xyz"), texts), st.lists(st.sampled_from(["a", "b", "ab"]), max_size=2))
def test_like_reading_everything(documents, words):
    index = Index()
    for id, text in documents.items():
        index.add(id, text)
    assert {id for id, _ in index.search(" ".join(words))} == slow_search(documents, words)


@given(st.lists(st.tuples(st.sampled_from("xyz"), texts)))
def test_replacing_leaves_no_trace(changes):
    index, fresh = Index(), Index()
    for id, text in changes:
        index.add(id, text)
    for id, text in dict(changes).items():
        fresh.add(id, text)
    for word in ("a", "b", "ab", "abc"):
        assert index.search(word) == fresh.search(word)
