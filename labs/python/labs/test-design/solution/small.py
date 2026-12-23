"""Three small functions. They are correct. Write properties for them in test_properties.py."""


def pack(text):
    """Shorten runs of the same letter: "aaab" becomes [("a", 3), ("b", 1)]."""
    result = []
    for letter in text:
        if result and result[-1][0] == letter:
            result[-1] = (letter, result[-1][1] + 1)
        else:
            result.append((letter, 1))
    return result


def unpack(runs):
    """The way back: unpack(pack(text)) is text again. Neighbouring runs in pack(text) have different letters."""
    return "".join(letter * count for letter, count in runs)


def clean(text):
    """One space between words, none at the ends. Cleaning twice changes nothing. No word gets lost."""
    return " ".join(text.split())


def split_bill(cents, people):
    """Split an amount. The parts add up to the amount and differ by at most one cent."""
    part, rest = divmod(cents, people)
    return [part + 1] * rest + [part] * (people - rest)
