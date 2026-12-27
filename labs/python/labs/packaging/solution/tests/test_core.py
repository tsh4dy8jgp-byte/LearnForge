from wordtool import compare, count_words


def test_stop_words_are_left_out():
    assert count_words("The tea and the mug") == {"tea": 1, "mug": 1}


def test_compare():
    assert compare("tea mug", "mug cup") == 1 / 3
