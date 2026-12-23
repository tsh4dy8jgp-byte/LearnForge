"""A polite crawler for a fake network. Nothing leaves your computer."""

import asyncio
import time


class FakeSite:
    """pages: {address: [links]}. fetch waits a little, and raises ConnectionError for unknown addresses."""

    def __init__(self, pages, wait=0.01):
        self.pages, self.wait = pages, wait
        self.log, self.running, self.peak = [], 0, 0

    async def fetch(self, address):
        self.log.append(address)
        self.running += 1
        self.peak = max(self.peak, self.running)
        try:
            await asyncio.sleep(self.wait)
        finally:
            self.running -= 1
        if address not in self.pages:
            raise ConnectionError(address)
        return self.pages[address]


async def fetch_all(fetch, addresses, limit=100):
    """Return the results in the order of the input. At most `limit` calls of fetch run at the same time."""
    # lab:begin A TaskGroup (or gather) and a Semaphore
    gate = asyncio.Semaphore(limit)

    async def one(address):
        async with gate:
            return await fetch(address)

    async with asyncio.TaskGroup() as group:
        tasks = [group.create_task(one(address)) for address in addresses]
    return [task.result() for task in tasks]
    # lab:end


async def with_timeout(work, seconds, default=None):
    """Await `work` and return its result, or the default if it takes longer than `seconds`."""
    # lab:begin
    try:
        async with asyncio.timeout(seconds):
            return await work
    except TimeoutError:
        return default
    # lab:end


async def with_retry(function, times=3, pause=0.01, sleep=asyncio.sleep):
    """Await function() at most `times` times while it raises ConnectionError.

    Sleep pause, 2 * pause, 4 * pause ... between the tries. Raise the last error. Other errors pass through at once.
    """
    # lab:begin
    for attempt in range(times):
        try:
            return await function()
        except ConnectionError:
            if attempt == times - 1:
                raise
            await sleep(pause * 2**attempt)
    # lab:end


async def crawl(fetch, start, most=100, limit=5):
    """Follow links from the start page. Return {address: links} for all pages that could be loaded.

    Load no address twice and at most `most` addresses. Pages of one level are loaded at the same time.
    Addresses that raise ConnectionError are left out.
    """
    # lab:begin Work level by level: load all pages of a level with fetch_all, then collect their new links.
    async def safe(address):
        try:
            return await fetch(address)
        except ConnectionError:
            return None

    pages, seen, level = {}, {start}, [start]
    while level:
        following = []
        for address, links in zip(level, await fetch_all(safe, level, limit)):
            if links is None:
                continue
            pages[address] = links
            for link in links:
                if link not in seen and len(seen) < most:
                    seen.add(link)
                    following.append(link)
        level = following
    return pages
    # lab:end


async def first_success(functions):
    """Start all functions at once. Return the first result that is not an error, and cancel the rest.

    If all of them fail, raise the last error.
    """
    # lab:begin asyncio.as_completed delivers tasks in the order in which they finish. Cancel in finally, and await the cancelled tasks.
    tasks = [asyncio.create_task(function()) for function in functions]
    error = ValueError("no functions")
    try:
        for finished in asyncio.as_completed(tasks):
            try:
                return await finished
            except Exception as problem:
                error = problem
        raise error
    finally:
        for task in tasks:
            task.cancel()
        await asyncio.gather(*tasks, return_exceptions=True)
    # lab:end


async def heartbeat(seconds, on_stop):
    """Yield 1, 2, 3 ... with a pause before each number. Call on_stop() when the consumer stops, however that happens."""
    # lab:begin
    # lab:give yield 0
    count = 0
    try:
        while True:
            await asyncio.sleep(seconds)
            count += 1
            yield count
    finally:
        on_stop()
    # lab:end


def slow_checksum(data):
    """Blocks for a moment, like a large calculation in a library. Do not change it."""
    time.sleep(0.1)
    return sum(data) % 65521


async def checksum(data):
    """Return slow_checksum(data) without stopping the event loop."""
    # lab:begin
    return await asyncio.to_thread(slow_checksum, data)
    # lab:end


if __name__ == "__main__":
    site = FakeSite({"/": ["/a", "/b"], "/a": ["/", "/c"], "/b": ["/broken"], "/c": []}, wait=0.2)
    print(asyncio.run(crawl(site.fetch, "/")))
