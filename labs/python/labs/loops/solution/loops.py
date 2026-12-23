"""Loop patterns. Build them yourself: no sum, max, min, count or sorted."""


def total(numbers):
    """Return the sum. An empty list gives 0."""
    # lab:begin Start with 0 and add each number.
    result = 0
    for number in numbers:
        result += number
    return result
    # lab:end


def count_vowels(text):
    """Count a, e, i, o and u in any case."""
    # lab:begin Test each letter with: letter in "aeiou".
    found = 0
    for letter in text.lower():
        if letter in "aeiou":
            found += 1
    return found
    # lab:end


def largest(numbers):
    """Return the largest number, or None for an empty list."""
    # lab:begin Start with the first number, not with 0.
    if not numbers:
        return None
    best = numbers[0]
    for number in numbers:
        if number > best:
            best = number
    return best
    # lab:end


def fizzbuzz(n):
    """Return n texts: "1", "2", "Fizz", "4", "Buzz" and so on. Multiples of 3 and 5 give "FizzBuzz"."""
    # lab:begin Test for "both" first, or build the word from two parts.
    result = []
    for number in range(1, n + 1):
        word = ""
        if number % 3 == 0:
            word += "Fizz"
        if number % 5 == 0:
            word += "Buzz"
        result.append(word or str(number))
    return result
    # lab:end


def digits_sum(n):
    """Return the sum of the digits of a whole number from 0 upwards. 2026 gives 10."""
    # lab:begin n % 10 is the last digit, n // 10 is the rest.
    result = 0
    while n > 0:
        result += n % 10
        n //= 10
    return result
    # lab:end


def first_repeat(text):
    """Return the first character that appears for the second time, or None. "abcba" gives "b"."""
    # lab:begin Remember what you have seen.
    seen = ""
    for letter in text:
        if letter in seen:
            return letter
        seen += letter
    return None
    # lab:end


def guesses(secret, low, high):
    """Guess the middle, (low + high) // 2, until it is the secret. Return all guesses."""
    # lab:begin After each wrong guess, move low or high past the guess.
    result = []
    while True:
        guess = (low + high) // 2
        result.append(guess)
        if guess == secret:
            return result
        if guess < secret:
            low = guess + 1
        else:
            high = guess - 1
    # lab:end
