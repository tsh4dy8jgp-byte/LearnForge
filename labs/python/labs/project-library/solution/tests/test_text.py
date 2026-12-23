from minisearch import tokenize


def test_words_in_normal_form():
    assert tokenize("Crème 2 GO!") == ["creme", "2", "go"]
