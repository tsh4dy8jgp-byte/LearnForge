"""A word-guessing game. The rules are pure functions. Only play() talks to the player."""

import random


def mask(word, guessed):
    """Show guessed letters and underscores: mask("tree", {"e"}) gives "_ _ e e"."""
    # lab:begin Build one text for each letter, then join them with spaces.
    return " ".join(letter if letter in guessed else "_" for letter in word)
    # lab:end


def is_won(word, guessed):
    """Return True when every letter of the word has been guessed."""
    # lab:begin Sets can answer this in one line: is one set inside the other?
    return set(word) <= set(guessed)
    # lab:end


def wrong_guesses(word, guessed):
    """Return the guessed letters that are not in the word, as a sorted list."""
    # lab:begin
    return sorted(set(guessed) - set(word))
    # lab:end


def normalise(text):
    """Return one small letter, or None when the input is not exactly one letter."""
    # lab:begin Remove spaces first. isalpha() helps.
    text = text.strip().lower()
    return text if len(text) == 1 and text.isalpha() else None
    # lab:end


def score(word, guessed, max_wrong=6):
    """0 for a lost game. Otherwise 10 for each different letter of the word, minus 5 for each wrong guess, at least 1."""
    # lab:begin A game is lost when the number of wrong guesses reaches max_wrong.
    wrong = len(wrong_guesses(word, guessed))
    if wrong >= max_wrong:
        return 0
    return max(1, 10 * len(set(word)) - 5 * wrong)
    # lab:end


def add_guess(guessed, letter):
    """Return a new set that also holds letter. The old set stays as it was."""
    # lab:begin
    return guessed | {letter}
    # lab:end


def play(words=("python", "teapot", "window", "garden")):
    word, guessed = random.choice(words), set()
    while not is_won(word, guessed) and score(word, guessed):
        print(mask(word, guessed), "  wrong:", " ".join(wrong_guesses(word, guessed)))
        letter = normalise(input("Letter: "))
        if letter is None:
            print("Please type one letter.")
            continue
        guessed = add_guess(guessed, letter)
    print(f"The word was {word}. Score: {score(word, guessed)}")


if __name__ == "__main__":
    play()
