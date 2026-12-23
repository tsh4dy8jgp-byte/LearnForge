"""Numbers and text. Fill in the body of each function."""

from decimal import Decimal


def split_minutes(minutes):
    """Return text such as "2 h 17 min" for 137."""
    # lab:begin Use // and % with 60.
    return f"{minutes // 60} h {minutes % 60} min"
    # lab:end


def price_label(name, price):
    """Return "Tea: 1,234.50 EUR" for "Tea" and 1234.5. Always two decimals."""
    # lab:begin Use an f-string with a format after the colon.
    return f"{name}: {price:,.2f} EUR"
    # lab:end


def initials(full_name):
    """Return "A.L." for "ada lovelace". Extra spaces do not matter. Names have exactly two words."""
    # lab:begin Split the name, take the first character of both parts and make them capitals.
    first, last = full_name.split()
    return f"{first[0]}.{last[0]}.".upper()
    # lab:end


def same_word(one, two):
    """Return True when two words are equal, ignoring case and spaces at the ends."""
    # lab:begin Compare the cleaned forms.
    return one.strip().casefold() == two.strip().casefold()
    # lab:end


def change_due(paid, price):
    """Both amounts are Decimal. Return the change as text with two decimals, such as "0.20"."""
    # lab:begin Subtract and format. Do not convert to float.
    return f"{paid - price:.2f}"
    # lab:end


def swap_date(iso_date):
    """Turn "2026-12-22" into "22/12/2026"."""
    # lab:begin Use slices or split.
    year, month, day = iso_date.split("-")
    return f"{day}/{month}/{year}"
    # lab:end


if __name__ == "__main__":
    print(split_minutes(137))
    print(change_due(Decimal("20.00"), Decimal("19.80")))
