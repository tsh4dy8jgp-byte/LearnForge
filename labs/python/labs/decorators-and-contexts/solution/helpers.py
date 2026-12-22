"""Decorators and context managers that you will use again."""

import inspect
import os
from contextlib import contextmanager
from functools import wraps


def logged(log):
    """@logged(log) appends "add(1, 2) -> 3" to the list for each call. Named arguments look like b=2."""
    # lab:begin Three levels: settings, function, call. Use repr for the values.
    def decorate(function):
        @wraps(function)
        def wrapper(*args, **kwargs):
            result = function(*args, **kwargs)
            shown = ", ".join([*map(repr, args), *(f"{k}={v!r}" for k, v in kwargs.items())])
            log.append(f"{function.__name__}({shown}) -> {result!r}")
            return result

        return wrapper

    return decorate
    # lab:end


def retry(times, on):
    """Try again when an exception of the type `on` is raised. At most `times` calls. Raise the last error."""
    # lab:begin
    def decorate(function):
        @wraps(function)
        def wrapper(*args, **kwargs):
            for attempt in range(1, times + 1):
                try:
                    return function(*args, **kwargs)
                except on:
                    if attempt == times:
                        raise

        return wrapper

    return decorate
    # lab:end


def validated(**checks):
    """@validated(age=lambda a: a >= 0) raises ValueError, naming the argument, when a check fails."""
    # lab:begin signature.bind(*args, **kwargs).arguments is a dictionary from name to value. apply_defaults() adds defaults.
    def decorate(function):
        signature = inspect.signature(function)

        @wraps(function)
        def wrapper(*args, **kwargs):
            bound = signature.bind(*args, **kwargs)
            bound.apply_defaults()
            for name, check in checks.items():
                if not check(bound.arguments[name]):
                    raise ValueError(f"{name}={bound.arguments[name]!r} is not allowed")
            return function(*args, **kwargs)

        return wrapper

    return decorate
    # lab:end


def ttl_cache(seconds, clock):
    """Remember results for the same positional arguments, but only for some seconds. clock() returns the time."""
    # lab:begin Store the result together with the time at which it was calculated.
    def decorate(function):
        known = {}

        @wraps(function)
        def wrapper(*args):
            now = clock()
            if args not in known or now - known[args][0] >= seconds:
                known[args] = (now, function(*args))
            return known[args][1]

        return wrapper

    return decorate
    # lab:end


class Stopwatch:
    seconds = None


@contextmanager
def timer(clock):
    """with timer(clock) as t: ... sets t.seconds after the block, even when the block raises an error."""
    # lab:begin Yield a Stopwatch.
    # lab:give yield Stopwatch()
    watch, start = Stopwatch(), clock()
    try:
        yield watch
    finally:
        watch.seconds = clock() - start
    # lab:end


@contextmanager
def working_directory(path):
    """Work in another folder and always come back."""
    # lab:begin os.getcwd() and os.chdir()
    # lab:give yield
    before = os.getcwd()
    os.chdir(path)
    try:
        yield
    finally:
        os.chdir(before)
    # lab:end


class suppress:
    """with suppress(KeyError): ... swallows only the given kinds of errors."""

    # lab:begin Write __init__, __enter__ and __exit__. kind is None when there was no error.
    # lab:give def __init__(self, *kinds):
    # lab:give     raise NotImplementedError
    def __init__(self, *kinds):
        self._kinds = kinds

    def __enter__(self):
        return self

    def __exit__(self, kind, error, trace):
        return kind is not None and issubclass(kind, self._kinds)
    # lab:end
