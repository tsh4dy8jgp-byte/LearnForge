import os
import tempfile
import unittest

import helpers as h


class DecoratorsAndContexts(unittest.TestCase):
    def test_logged(self):
        """1. logged: writes calls down and keeps the name"""
        log = []

        @h.logged(log)
        def add(a, b):
            """Add."""
            return a + b

        self.assertEqual((add(1, 2), add("a", b="b")), (3, "ab"))
        self.assertEqual(log, ["add(1, 2) -> 3", "add('a', b='b') -> 'ab'"])
        self.assertEqual((add.__name__, add.__doc__), ("add", "Add."), "use functools.wraps")

    def test_retry(self):
        """2. retry: gives up after the last try, and only for the given errors"""
        calls = []

        @h.retry(times=3, on=(OSError, TimeoutError))
        def work(errors):
            calls.append(1)
            if len(calls) <= len(errors):
                raise errors[len(calls) - 1]
            return "ok"

        self.assertEqual((work([OSError(), TimeoutError()]), len(calls)), ("ok", 3))
        for errors, kind, count in (([OSError()] * 9, OSError, 3), ([KeyError()], KeyError, 1)):
            calls.clear()
            with self.assertRaises(kind):
                work(errors)
            self.assertEqual(len(calls), count)

    def test_validated(self):
        """3. validated: works for positional, named and default arguments"""
        @h.validated(age=lambda a: a >= 0, name=bool)
        def person(name, age=0):
            return name, age

        self.assertEqual((person("Ana"), person(age=3, name="Ben")), (("Ana", 0), ("Ben", 3)))
        with self.assertRaisesRegex(ValueError, "age"):
            person("Ana", -1)
        with self.assertRaisesRegex(ValueError, "name"):
            person(name="")

    def test_ttl_cache(self):
        """4. ttl_cache: remembers, then forgets"""
        now, calls = [0], []

        @h.ttl_cache(10, clock=lambda: now[0])
        def load(key):
            calls.append(key)

        load("a"), load("a"), load("b")
        self.assertEqual(calls, ["a", "b"])
        now[0] = 9
        load("a")
        self.assertEqual(len(calls), 2)
        now[0] = 10
        load("a")
        self.assertEqual(calls, ["a", "b", "a"])

    def test_timer(self):
        """5. timer: measures, also after an error"""
        ticks = iter([5, 8, 10, 17])
        with h.timer(lambda: next(ticks)) as t:
            pass
        self.assertEqual(t.seconds, 3)
        with self.assertRaises(KeyError):
            with h.timer(lambda: next(ticks)) as t:
                raise KeyError
        self.assertEqual(t.seconds, 7)

    def test_working_directory(self):
        """6. working_directory: comes back, also after an error"""
        before = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            with self.assertRaises(RuntimeError):
                with h.working_directory(folder):
                    self.assertEqual(os.path.realpath(os.getcwd()), os.path.realpath(folder))
                    raise RuntimeError
            self.assertEqual(os.getcwd(), before)

    def test_suppress(self):
        """7. suppress: only the given errors"""
        with h.suppress(KeyError, ValueError):
            int("x")
        with h.suppress(LookupError):
            {}["x"]
        with self.assertRaises(TypeError), h.suppress(KeyError):
            len(5)
