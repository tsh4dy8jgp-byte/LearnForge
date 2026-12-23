"""Rules in code. The boundaries are what matters."""


def ticket_price(age):
    """Under 6: 0. 6 to 17: 5. 18 to 64: 9. From 65: 6. A negative age: None."""
    # lab:begin Handle the invalid age first, then go through the groups in order.
    if age < 0:
        return None
    if age < 6:
        return 0
    if age < 18:
        return 5
    if age < 65:
        return 9
    return 6
    # lab:end


def is_leap(year):
    """Divisible by 4, but not by 100, unless also by 400."""
    # lab:begin One return with and, or and brackets is enough.
    return year % 4 == 0 and (year % 100 != 0 or year % 400 == 0)
    # lab:end


def grade(points):
    """A from 90, B from 80, C from 65, F below. Outside 0 to 100: "invalid"."""
    # lab:begin Test the highest limit first.
    if not 0 <= points <= 100:
        return "invalid"
    if points >= 90:
        return "A"
    if points >= 80:
        return "B"
    if points >= 65:
        return "C"
    return "F"
    # lab:end


def can_borrow(age, open_loans, blocked):
    """At least 16 years old, fewer than 5 open loans, and not blocked. Return True or False."""
    # lab:begin Return the condition itself.
    return age >= 16 and open_loans < 5 and not blocked
    # lab:end


def parse_answer(text):
    """y or yes: True. n or no: False. Anything else: None. Ignore case and outer spaces."""
    # lab:begin Clean the text once, then compare it.
    answer = text.strip().lower()
    if answer in ("y", "yes"):
        return True
    if answer in ("n", "no"):
        return False
    return None
    # lab:end
