import tempfile
import threading
import time
import unittest
from datetime import datetime, timedelta
from pathlib import Path

import fakeredis
import fastshop
from fastshop import jobs
from fastshop.cache import Cache
from fastshop.models import Base, Job, MailSent
from sqlalchemy import create_engine, event, select
from sqlalchemy.orm import Session

NOW = datetime(2026, 12, 1, 12)


class Mailer:
    def __init__(self, failures=0):
        self.sent, self.failures = [], failures

    def send(self, to, text, key):
        if self.failures:
            self.failures -= 1
            raise ConnectionError("mail server is down")
        self.sent.append((to, key))


class CachingAndJobs(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.engine = create_engine(f"sqlite:///{Path(folder.name, 'shop.db')}", connect_args={"timeout": 10})
        self.addCleanup(self.engine.dispose)
        Base.metadata.create_all(self.engine)
        self.server = fakeredis.FakeServer()
        self.redis = fakeredis.FakeRedis(server=self.server, decode_responses=True)

    def rows(self, model):
        with Session(self.engine) as session:
            return session.scalars(select(model)).all()

    def add(self, kind="x", payload=None, count=1):
        with Session(self.engine) as session, session.begin():
            for n in range(count):
                jobs.enqueue(session, kind, payload or {"n": n})

    def test_cached(self):
        """1. cached stores the result, and works without Redis"""
        cache, calls = Cache(self.redis), []
        def calculate():
            calls.append(1)
            return f"value {len(calls)}"
        self.assertEqual([cache.cached("k", 60, calculate) for _ in range(3)], ["value 1"] * 3)
        self.assertTrue(0 < self.redis.ttl("k") <= 60)
        cache.forget("k")
        self.assertEqual(cache.cached("k", 60, calculate), "value 2")
        self.server.connected = False
        self.assertEqual(cache.cached("k", 60, calculate), "value 3")
        cache.forget("k")

    def test_lock(self):
        """2. Twenty requests at once calculate one time"""
        calls, results, barrier = [], [], threading.Barrier(20)

        def calculate():
            calls.append(1)
            time.sleep(0.15)
            return "result"

        def ask():
            cache = Cache(fakeredis.FakeRedis(server=self.server, decode_responses=True))
            barrier.wait()
            results.append(cache.cached("popular", 60, calculate))

        threads = [threading.Thread(target=ask) for _ in range(20)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        self.assertEqual((len(calls), results), (1, ["result"] * 20))

    def test_lock_after_error(self):
        """2. An error while calculating leaves no lock behind"""
        cache = Cache(self.redis)
        with self.assertRaises(ZeroDivisionError):
            cache.cached("k", 60, lambda: str(1 / 0))
        started = time.perf_counter()
        self.assertEqual(cache.cached("k", 60, lambda: "ok"), "ok")
        self.assertLess(time.perf_counter() - started, 1)

    def test_reports(self):
        """3. Each shop and month has its own report, and a new order refreshes it"""
        client = fastshop.create_app(self.engine, self.redis).test_client()
        def order(shop, month, cents):
            self.assertEqual(client.post("/orders", json={"shop": shop, "month": month, "cents": cents, "email": "a@example.org"}).status_code, 202)
        def cents(shop, month):
            return client.get(f"/reports/{shop}/{month}").json["cents"]
        order("north", "2026-11", 100), order("north", "2026-12", 200), order("south", "2026-12", 400)
        self.assertEqual([cents(*key) for key in (("north", "2026-11"), ("north", "2026-12"), ("south", "2026-12"))], [100, 200, 400])
        queries = []
        event.listen(self.engine, "before_cursor_execute", lambda *args: queries.append(args[2]))
        cents("north", "2026-12"), cents("south", "2026-12")
        self.assertEqual(queries, [], "the second visit must come from the cache")
        order("north", "2026-12", 1)
        queries.clear()
        self.assertEqual((cents("south", "2026-12"), queries), (400, []), "only one report may be forgotten")
        self.assertEqual(cents("north", "2026-12"), 201)

    def test_enqueue(self):
        """4. enqueue belongs to the transaction of the caller"""
        with Session(self.engine) as session:
            jobs.enqueue(session, "x", {})
            session.rollback()
        self.assertEqual(self.rows(Job), [])
        client = fastshop.create_app(self.engine, self.redis).test_client()
        client.post("/orders", json={"shop": "n", "month": "m", "cents": 1, "email": "a@example.org"})
        self.assertEqual([(job.kind, job.payload, job.state) for job in self.rows(Job)], [("order_mail", {"order_id": 1}, "waiting")])

    def test_work(self):
        """5. Workers: every job runs once, also with four workers"""
        self.add(count=20)
        done = []

        def worker():
            while jobs.work_once(self.engine, {"x": lambda session, payload: done.append(payload["n"])}, NOW):
                pass

        threads = [threading.Thread(target=worker) for _ in range(4)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        self.assertEqual((sorted(done), {job.state for job in self.rows(Job)}), (list(range(20)), {"done"}))

    def test_retries(self):
        """6. Tries after 1, 2, 4 and 8 minutes, then the job is dead"""
        self.add()
        runs = []

        def handler(session, payload):
            runs.append(minute)
            session.add(MailSent(order_id=len(runs)))
            raise ValueError("broken")

        for minute in range(40):
            jobs.work_once(self.engine, {"x": handler}, NOW + timedelta(minutes=minute))
        job = self.rows(Job)[0]
        self.assertEqual((runs, job.state), ([0, 1, 3, 7, 15], "dead"))
        self.assertIn("broken", job.error)
        self.assertEqual(self.rows(MailSent), [], "what a failed handler has written must be rolled back")

    def test_killed(self):
        """7. The job of a dead worker is free again after five minutes"""
        self.add()

        def killed(session, payload):
            raise SystemExit

        with self.assertRaises(SystemExit):
            jobs.work_once(self.engine, {"x": killed}, NOW)
        ok = {"x": lambda session, payload: None}
        self.assertFalse(jobs.work_once(self.engine, ok, NOW + timedelta(minutes=4)))
        self.assertTrue(jobs.work_once(self.engine, ok, NOW + timedelta(minutes=5)))

    def test_mail(self):
        """8. One mail for each order, whatever happens"""
        client = fastshop.create_app(self.engine, self.redis).test_client()
        client.post("/orders", json={"shop": "n", "month": "m", "cents": 1, "email": "a@example.org"})
        self.add("order_mail", {"order_id": 1})
        mailer = Mailer(failures=1)
        for minute in range(5):
            while jobs.work_once(self.engine, {"order_mail": jobs.send_order_mail(mailer)}, NOW + timedelta(minutes=minute)):
                pass
        self.assertEqual(mailer.sent, [("a@example.org", "order-1")])
        self.assertEqual({job.state for job in self.rows(Job)}, {"done"})

    def test_headers(self):
        """9. The browser may ask with an ETag, and nobody else may store the report"""
        client = fastshop.create_app(self.engine, self.redis).test_client()
        first = client.get("/reports/north/2026-12")
        self.assertEqual((first.mimetype, first.headers["Cache-Control"]), ("application/json", "private, no-cache"))
        again = client.get("/reports/north/2026-12", headers={"If-None-Match": first.headers["ETag"]})
        self.assertEqual((again.status_code, again.data), (304, b""))
