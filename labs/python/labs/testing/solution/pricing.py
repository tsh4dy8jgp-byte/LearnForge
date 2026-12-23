"""Prices of parcels, in cents. This file is correct. Write tests for it in test_pricing.py."""

from dataclasses import dataclass, field


def parcel_price(grams, express=False, member=False):
    """Up to 500 g cost 390, up to 2000 g cost 590, up to 10000 g cost 990.

    Express adds 500. Members ship for free up to 2000 g, but always pay for express.
    A weight of 0 or less, or above 10000 g, raises ValueError.
    """
    if grams <= 0 or grams > 10000:
        raise ValueError(f"cannot ship {grams} g")
    if grams <= 500:
        price = 390
    elif grams <= 2000:
        price = 590
    else:
        price = 990
    if member and grams <= 2000:
        price = 0
    return price + (500 if express else 0)


@dataclass
class Quote:
    """Several parcels for one customer."""

    member: bool = False
    parcels: list[tuple[int, bool]] = field(default_factory=list)

    def add(self, grams, express=False):
        parcel_price(grams, express)
        self.parcels.append((grams, express))

    def total(self):
        return sum(parcel_price(grams, express, self.member) for grams, express in self.parcels)
