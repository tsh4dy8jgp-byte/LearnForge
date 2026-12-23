from hypothesis import given
from hypothesis import strategies as st

from small import clean, pack, split_bill, unpack


@given(st.lists(st.integers()))
def test_example_reversing_twice_changes_nothing(items):
    assert items[::-1][::-1] == items


# lab:begin Write properties for pack and unpack, for clean, and for split_bill.
@given(st.text(alphabet="ab "))
def test_unpack_is_the_way_back(text):
    runs = pack(text)
    assert unpack(runs) == text
    assert all(a[0] != b[0] for a, b in zip(runs, runs[1:]))


@given(st.text(alphabet="ab \t\n"))
def test_clean_keeps_the_words(text):
    result = clean(text)
    assert result.split() == text.split()
    assert clean(result) == result
    assert "  " not in result and result == result.strip()


@given(st.integers(min_value=0, max_value=10000), st.integers(min_value=1, max_value=20))
def test_parts_are_fair_and_complete(cents, people):
    parts = split_bill(cents, people)
    assert len(parts) == people
    assert sum(parts) == cents
    assert max(parts) - min(parts) <= 1
# lab:end
