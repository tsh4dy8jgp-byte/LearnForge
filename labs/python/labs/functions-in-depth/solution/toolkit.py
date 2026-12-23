"""Functions that take and return functions."""

import inspect


def pipeline(*steps):
    """Return a function that sends a value through all steps in order."""
    # lab:begin Define a function inside and return it.
    def run(value):
        for step in steps:
            value = step(value)
        return value

    return run
    # lab:end


def make_validator(minimum, maximum):
    """Return a function that says whether a number is between both limits, limits included."""
    # lab:begin
    return lambda number: minimum <= number <= maximum
    # lab:end


def make_account(balance):
    """Return (deposit, withdraw). Both change one shared balance and return it."""
    # lab:begin You need nonlocal in both inner functions.
    def deposit(amount):
        nonlocal balance
        balance += amount
        return balance

    def withdraw(amount):
        nonlocal balance
        if amount > balance:
            raise ValueError(f"only {balance} available")
        balance -= amount
        return balance

    return deposit, withdraw
    # lab:end


def call_with(function, settings):
    """Call function with only those entries of settings that it has parameters for."""
    # lab:begin inspect.signature(function).parameters behaves like a dictionary of names.
    names = inspect.signature(function).parameters
    return function(**{name: value for name, value in settings.items() if name in names})
    # lab:end


def group_by(items, key):
    """Return a dictionary from key(item) to the list of items."""
    # lab:begin
    groups = {}
    for item in items:
        groups.setdefault(key(item), []).append(item)
    return groups
    # lab:end


def memoize(function):
    """Return a function that calls the original only once for the same positional arguments."""
    # lab:begin Keep a dictionary in the closure. The tuple of arguments can be its key.
    known = {}

    def remembered(*args):
        if args not in known:
            known[args] = function(*args)
        return known[args]

    return remembered
    # lab:end


def every(n, action):
    """Return a function that runs action on each n-th call and returns its result, otherwise None."""
    # lab:begin
    calls = 0

    def maybe(*args, **kwargs):
        nonlocal calls
        calls += 1
        return action(*args, **kwargs) if calls % n == 0 else None

    return maybe
    # lab:end
