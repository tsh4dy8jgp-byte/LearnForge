import pytest

from pricing import Quote, parcel_price


def test_a_light_parcel():
    assert parcel_price(100) == 390


# lab:begin Write the tests of steps 3 to 6 here.
@pytest.mark.parametrize("grams, price", [(1, 390), (500, 390), (501, 590), (2000, 590), (2001, 990), (10000, 990)])
def test_price_changes_after_the_limit(grams, price):
    assert parcel_price(grams) == price


@pytest.mark.parametrize("grams, price", [(500, 0), (2000, 0), (2001, 990)])
def test_members_ship_free_up_to_two_kilograms(grams, price):
    assert parcel_price(grams, member=True) == price


def test_express_costs_extra_for_everyone():
    assert parcel_price(500, express=True) == 890
    assert parcel_price(500, express=True, member=True) == 500


@pytest.mark.parametrize("grams", [0, -1, 10001])
def test_impossible_weights_are_refused(grams):
    with pytest.raises(ValueError):
        parcel_price(grams)


@pytest.fixture
def quote():
    result = Quote()
    result.add(500)
    result.add(3000, express=True)
    return result


def test_total_adds_all_parcels(quote):
    assert quote.total() == 390 + 1490


def test_total_uses_the_membership(quote):
    quote.member = True
    assert quote.total() == 1490


def test_quotes_do_not_share_parcels(quote):
    assert Quote().total() == 0


def test_a_refused_parcel_is_not_added(quote):
    with pytest.raises(ValueError):
        quote.add(0)
    assert len(quote.parcels) == 2
# lab:end
