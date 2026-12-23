import threading
import time
import unittest

import parallel as p


def finish(test, function, seconds=5):
    """Run the function in a thread, so that a deadlock becomes a failed step."""
    result = []

    def run():
        try:
            result.append((function(), None))
        except BaseException as error:
            result.append((None, error))

    thread = threading.Thread(target=run, daemon=True)
    thread.start()
    thread.join(seconds)
    test.assertFalse(thread.is_alive(), f"still waiting after {seconds} seconds: a deadlock, or a thread that never ends")
    value, error = result[0]
    if error:
        raise error
    return value


class ThreadsAndProcesses(unittest.TestCase):
    def test_fetch_all(self):
        """1. fetch_all: overlapping waits, order, errors as results"""
        def fetch(n):
            time.sleep(0.05 if n else 0.1)
            if n == 3:
                raise OSError("no route")
            return n * n

        start = time.perf_counter()
        results = p.fetch_all(fetch, range(8))
        self.assertLess(time.perf_counter() - start, 0.3)
        self.assertIsInstance(results.pop(3), OSError)
        self.assertEqual(results, [0, 1, 4, 16, 25, 36, 49])

    def test_limit(self):
        """2. fetch_all: never more than `workers` at the same time"""
        lock, state = threading.Lock(), {"now": 0, "peak": 0}

        def fetch(_):
            with lock:
                state["now"] += 1
                state["peak"] = max(state["peak"], state["now"])
            time.sleep(0.01)
            with lock:
                state["now"] -= 1

        p.fetch_all(fetch, range(12), workers=3)
        self.assertEqual(state["peak"], 3)

    def test_counter(self):
        """3. Counter: no lost counts"""
        counter = p.Counter(pause=lambda: time.sleep(0.0005))
        threads = [threading.Thread(target=lambda: [counter.add() for _ in range(5)]) for _ in range(8)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        self.assertEqual(counter.value, 40)

    def test_transfer(self):
        """4. transfer: no deadlock, no money lost"""
        a, b = p.Account(1, 1000), p.Account(2, 1000)

        def work():
            pause = lambda: time.sleep(0.002)
            threads = [threading.Thread(target=lambda x=x, y=y: [p.transfer(x, y, 10, pause) for _ in range(10)], daemon=True) for x, y in ((a, b), (b, a)) * 3]
            for thread in threads:
                thread.start()
            for thread in threads:
                thread.join()

        finish(self, work)
        self.assertEqual(a.cents + b.cents, 2000)
        self.assertEqual((p.transfer(a, b, 5000), a.cents + b.cents), (False, 2000))
        self.assertTrue(finish(self, lambda: p.transfer(a, a, 10), 2))
        self.assertEqual(a.cents + b.cents, 2000)

    def test_pipeline(self):
        """5. pipeline: all items, limited queue, errors, and an end"""
        produced, done = [], []

        def items():
            for n in range(30):
                produced.append(n)
                self.assertLessEqual(len(produced) - len(done), 5 + 3 + 2, "the queue must have a limited size")
                yield n

        def work(n):
            time.sleep(0.002)
            done.append(n)
            if n % 10 == 0:
                raise ValueError(n)
            return n * 2

        before = threading.active_count()
        results, errors = finish(self, lambda: p.pipeline(items(), work))
        self.assertEqual(sorted(results), [n * 2 for n in range(30) if n % 10])
        self.assertEqual(sorted(e.args[0] for e in errors), [0, 10, 20])
        self.assertEqual(threading.active_count(), before)
        self.assertEqual(finish(self, lambda: p.pipeline([], work)), ([], []))

    def test_primes(self):
        """6. count_primes: same result for every number of parts, with processes"""
        self.assertEqual([p.count_primes(n, parts=k) for n, k in ((0, 3), (10, 3), (100, 7), (1000, 8))], [0, 4, 25, 168])
        original = p.ProcessPoolExecutor
        self.addCleanup(setattr, p, "ProcessPoolExecutor", original)
        used = []
        p.ProcessPoolExecutor = lambda *args, **kwargs: (used.append(1), original(*args, **kwargs))[1]
        p.count_primes(50)
        self.assertTrue(used, "use ProcessPoolExecutor")

    def test_throttled(self):
        """7. throttled: a distance between all starts"""
        starts, lock = [], threading.Lock()

        @p.throttled(0.03)
        def call(n):
            with lock:
                starts.append(time.monotonic())
            return n

        begin = time.monotonic()
        self.assertEqual(sorted(p.fetch_all(call, range(6))), list(range(6)))
        self.assertGreaterEqual(max(starts) - begin, 0.14)
        self.assertLess(max(starts) - begin, 3)
        # With a clock that stands still, every call must wait for a moment of its own.
        waits = []
        planned = p.throttled(0.5, clock=lambda: 100.0, sleep=waits.append)(lambda n: n)
        self.assertEqual(sorted(p.fetch_all(planned, range(4))), list(range(4)))
        self.assertEqual(sorted(round(wait, 3) for wait in waits if wait > 0), [0.5, 1.0, 1.5])
