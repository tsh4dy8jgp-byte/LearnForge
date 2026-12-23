import asyncio
import contextlib
import time
import unittest

import crawler as c


class Asyncio(unittest.IsolatedAsyncioTestCase):
    async def test_fetch_all(self):
        """1. fetch_all: overlapping waits, results in order"""
        async def fetch(n):
            await asyncio.sleep(0.05 if n % 2 else 0.02)
            return n * n

        start = time.perf_counter()
        self.assertEqual(await c.fetch_all(fetch, range(20)), [n * n for n in range(20)])
        self.assertLess(time.perf_counter() - start, 0.3)
        self.assertEqual(await c.fetch_all(fetch, []), [])

    async def test_limit(self):
        """2. fetch_all: respects the limit"""
        site = c.FakeSite({str(n): [] for n in range(12)}, wait=0.005)
        await c.fetch_all(site.fetch, site.pages, limit=4)
        self.assertEqual(site.peak, 4)

    async def test_timeout(self):
        """3. with_timeout: returns a default and cancels the work"""
        state = []

        async def work(seconds):
            try:
                await asyncio.sleep(seconds)
                return "done"
            except asyncio.CancelledError:
                state.append("cancelled")
                raise

        self.assertEqual(await c.with_timeout(work(0), 1), "done")
        self.assertEqual((await c.with_timeout(work(5), 0.02, "late"), state), ("late", ["cancelled"]))

    async def test_retry(self):
        """4. with_retry: growing pauses, and other errors pass"""
        pauses, calls = [], []

        async def sleep(seconds):
            pauses.append(seconds)

        def failing(count, error=ConnectionError):
            async def work():
                calls.append(1)
                if len(calls) <= count:
                    raise error
                return "ok"
            return work

        self.assertEqual((await c.with_retry(failing(2), 3, 1, sleep), pauses), ("ok", [1, 2]))
        for count, error, tries in ((9, ConnectionError, 4), (9, KeyError, 1), (9, asyncio.CancelledError, 1)):
            calls.clear(), pauses.clear()
            with self.assertRaises(error):
                await c.with_retry(failing(count, error), 4, 1, sleep)
            self.assertEqual((len(calls), len(pauses)), (tries, tries - 1))

    async def test_crawl(self):
        """5. crawl: every page once, broken links left out, levels at the same time"""
        site = c.FakeSite({"/": ["/a", "/b", "/a"], "/a": ["/", "/c"], "/b": ["/c", "/gone"], "/c": ["/"]}, wait=0.02)
        self.assertEqual(await c.crawl(site.fetch, "/"), site.pages)
        self.assertEqual(sorted(site.log), ["/", "/a", "/b", "/c", "/gone"])
        self.assertGreaterEqual(site.peak, 2)
        chain = c.FakeSite({str(n): [str(n + 1)] for n in range(50)}, wait=0)
        self.assertEqual(len(await c.crawl(chain.fetch, "0", most=7)), 7)
        self.assertEqual(len(chain.log), 7)

    async def test_first(self):
        """6. first_success: quickest good answer, the rest cancelled"""
        finished = []

        def mirror(name, seconds, error=None):
            async def ask():
                await asyncio.sleep(seconds)
                if error:
                    raise error
                finished.append(name)
                return name
            return ask

        start = time.perf_counter()
        self.assertEqual(await c.first_success([mirror("slow", 0.4), mirror("bad", 0, OSError()), mirror("quick", 0.02)]), "quick")
        self.assertLess(time.perf_counter() - start, 0.2)
        self.assertEqual(len(asyncio.all_tasks()), 1, "tasks are still running")
        with self.assertRaises(OSError):
            await c.first_success([mirror("a", 0, KeyError()), mirror("b", 0.02, OSError())])

    async def test_heartbeat(self):
        """7. heartbeat: counts, and cleans up"""
        stopped, seen = [], []
        async with contextlib.aclosing(c.heartbeat(0.001, lambda: stopped.append(1))) as beats:
            async for n in beats:
                seen.append(n)
                if n == 3:
                    break
        self.assertEqual((seen, stopped), ([1, 2, 3], [1]))

    async def test_checksum(self):
        """8. checksum: the loop goes on"""
        ticks = 0

        async def tick():
            nonlocal ticks
            while True:
                await asyncio.sleep(0.01)
                ticks += 1

        task = asyncio.create_task(tick())
        self.assertEqual(await c.checksum(b"abc"), sum(b"abc"))
        task.cancel()
        self.assertGreater(ticks, 2, "the event loop was blocked")
