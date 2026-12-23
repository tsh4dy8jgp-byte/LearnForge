"""Several things at the same time, without corrupted data."""

import queue
import threading
import time
from concurrent.futures import ProcessPoolExecutor, ThreadPoolExecutor
from functools import wraps


def fetch_all(fetch, addresses, workers=8):
    """Call fetch(address) for each address in a pool. Return the results in the order of the input.

    If a call raises an exception, the exception object stands in its place.
    """
    # lab:begin
    def safe(address):
        try:
            return fetch(address)
        except Exception as error:
            return error

    with ThreadPoolExecutor(max_workers=workers) as pool:
        return list(pool.map(safe, addresses))
    # lab:end


class Counter:
    """Counts events from many threads. `pause` makes the race easy to see. Leave it where it is."""

    def __init__(self, pause=lambda: None):
        self.value = 0
        self._pause = pause
        self._lock = threading.Lock()

    def add(self):
        # lab:begin Protect reading and writing together.
        # lab:give value = self.value
        # lab:give self._pause()
        # lab:give self.value = value + 1
        with self._lock:
            value = self.value
            self._pause()
            self.value = value + 1
        # lab:end


class Account:
    def __init__(self, number, cents):
        self.number, self.cents, self.lock = number, cents, threading.Lock()


def transfer(source, target, cents, pause=lambda: None):
    """Move money while holding both locks. Return False if there is not enough money. Call pause between the two locks."""
    # lab:begin Two transfers in opposite directions must not wait for each other. Lock the smaller number first. Think of source is target.
    if source is target:
        return source.cents >= cents
    first, second = sorted((source, target), key=lambda account: account.number)
    with first.lock:
        pause()
        with second.lock:
            if source.cents < cents:
                return False
            source.cents -= cents
            target.cents += cents
            return True
    # lab:end


def pipeline(items, work, consumers=3, size=5):
    """One producer puts items into a queue of limited size, consumers call work(item).

    Return (results, errors), both in any order. An error in work must not stop a consumer. All threads end.
    """
    # lab:begin Put one stop sign for each consumer into the queue at the end.
    jobs, results, errors, stop = queue.Queue(maxsize=size), [], [], object()

    def consume():
        while (item := jobs.get()) is not stop:
            try:
                results.append(work(item))
            except Exception as error:
                errors.append(error)

    threads = [threading.Thread(target=consume) for _ in range(consumers)]
    for thread in threads:
        thread.start()
    for item in items:
        jobs.put(item)
    for _ in threads:
        jobs.put(stop)
    for thread in threads:
        thread.join()
    return results, errors
    # lab:end


def primes_between(start, stop):
    """How many primes lie in range(start, stop)? Pure calculation."""
    return sum(n > 1 and all(n % d for d in range(2, int(n**0.5) + 1)) for n in range(start, stop))


def count_primes(limit, workers=2, parts=8):
    """Count the primes below limit with a pool of processes."""
    # lab:begin Split range(limit) into parts without a gap and without an overlap.
    edges = [limit * n // parts for n in range(parts + 1)]
    with ProcessPoolExecutor(max_workers=workers) as pool:
        return sum(pool.map(primes_between, edges, edges[1:]))
    # lab:end


def throttled(seconds, clock=time.monotonic, sleep=time.sleep):
    """Decorator: at least `seconds` lie between the starts of two calls, for all threads together."""
    # lab:begin Reserve the next free moment while holding a lock. Sleep after you have released it.
    def decorate(function):
        lock, state = threading.Lock(), {"free": None}

        @wraps(function)
        def wrapper(*args, **kwargs):
            with lock:
                now = clock()
                start = now if state["free"] is None else max(now, state["free"])
                state["free"] = start + seconds
            if start > now:
                sleep(start - now)
            return function(*args, **kwargs)

        return wrapper

    return decorate
    # lab:end


if __name__ == "__main__":
    for workers in (1, 2, 4):
        begin = time.perf_counter()
        print(count_primes(200_000, workers), f"primes with {workers} processes: {time.perf_counter() - begin:.2f} s")
