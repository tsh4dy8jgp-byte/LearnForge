# lab:begin Move word_count and reading_minutes here.
"""Measure texts."""


def word_count(text):
    return len(text.split())


def reading_minutes(text, words_per_minute=200):
    """Round up, and never return 0."""
    return max(1, -(-word_count(text) // words_per_minute))
# lab:end
