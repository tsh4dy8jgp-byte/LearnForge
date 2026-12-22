"""Rules without Flask and without storage."""


def clean_title(text):
    """One space between words, 1 to 60 characters. Raise ValueError otherwise."""
    title = " ".join((text or "").split())
    if not 1 <= len(title) <= 60:
        raise ValueError("the title is not valid")
    return title
