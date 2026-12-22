import asyncio
import hashlib
import hmac
import threading
import time
import unittest
from decimal import Decimal

import httpx
import rates as r


class CallingServices(unittest.TestCase):
    def client(self, *answers):
        """A client whose provider gives these answers one after the other. The last one repeats."""
        self.now, self.pauses, self.requests, answers = 1000.0, [], [], list(answers)

        def provider(request):
            self.requests.append(request)
            answer = answers.pop(0) if len(answers) > 1 else answers[0]
            if isinstance(answer, type):
                raise answer("simulated", request=request)
            return answer if isinstance(answer, httpx.Response) else httpx.Response(200, json={"rate": answer})

        return r.RateClient(transport=httpx.MockTransport(provider), clock=lambda: self.now, sleep=self.pauses.append)

    def test_rate(self):
        """1. A rate is a Decimal, and each call has a timeout"""
        self.assertEqual(self.client("1.08").rate("EUR"), Decimal("1.08"))
        self.assertEqual(self.requests[0].url.path, "/rates/EUR")
        self.assertEqual(set(self.requests[0].extensions["timeout"].values()), {2.0})

    def test_exceptions(self):
        """2. Only the exceptions of the module leave it"""
        with self.assertRaises(r.UnknownCurrency):
            self.client(httpx.Response(404)).rate("XXX")
        self.assertEqual(len(self.requests), 1)
        for bad in (httpx.ConnectError, httpx.ReadTimeout, httpx.RemoteProtocolError, httpx.Response(500), httpx.Response(401), httpx.Response(503)):
            with self.assertRaises(r.RatesUnavailable):
                self.client(bad).rate("EUR")

    def test_retry(self):
        """3. Retry: what may pass, three times, with growing pauses"""
        self.assertEqual(self.client(httpx.ConnectError, httpx.Response(503), "1.5").rate("EUR"), Decimal("1.5"))
        self.assertEqual([round(pause, 1) for pause in self.pauses], [0.2, 0.4])
        for answer, calls in ((httpx.Response(502), 3), (httpx.ReadTimeout, 3), (httpx.Response(400), 1), (httpx.Response(500), 1)):
            with self.assertRaises(r.RatesUnavailable):
                self.client(answer).rate("EUR")
            self.assertEqual((len(self.requests), len(self.pauses)), (calls, calls - 1), str(answer))

    def test_too_many(self):
        """3. Retry: 429 with Retry-After"""
        self.client(httpx.Response(429, headers={"Retry-After": "3"}), "2").rate("EUR")
        self.assertEqual(self.pauses, [3])
        with self.assertRaises(r.RatesUnavailable):
            self.client(httpx.Response(429, headers={"Retry-After": "60"})).rate("EUR")
        self.assertEqual((len(self.requests), self.pauses), (1, []))

    def test_nonsense(self):
        """4. Nonsense is not a price"""
        for answer in (0, -1, "abc", None, "NaN", "Infinity", httpx.Response(200, json=[]), httpx.Response(200, json={}), httpx.Response(200, text="<html>")):
            with self.assertRaises(r.RatesUnavailable, msg=str(answer)):
                self.client(answer).rate("EUR")

    def test_breaker(self):
        """5. The breaker: closed after five failures, one test after 30 seconds"""
        client = self.client(*[httpx.Response(500)] * 6, "2")

        def ask():
            try:
                return client.rate("EUR")
            except r.RatesUnavailable:
                return None

        [ask() for _ in range(9)]
        self.assertEqual(len(self.requests), 5)
        self.now += 31
        self.assertEqual((ask(), ask(), len(self.requests)), (None, None, 6), "after a failed test it closes again at once")
        self.now += 31
        self.assertEqual((ask(), ask(), len(self.requests)), (2, 2, 8))

    def test_last(self):
        """6. The last known rate, but at most an hour old"""
        client = self.client("1.5", httpx.Response(500))
        self.assertEqual(client.rate_or_last("EUR"), (Decimal("1.5"), 0))
        self.now += 600
        self.assertEqual(client.rate_or_last("EUR"), (Decimal("1.5"), 600))
        with self.assertRaises(r.RatesUnavailable):
            client.rate_or_last("CHF")
        self.now += 3001
        with self.assertRaises(r.RatesUnavailable):
            client.rate_or_last("EUR")

    def test_all(self):
        """7. Many rates, at most four calls at once"""
        lock, active, most = threading.Lock(), [0], [0]

        def provider(request):
            with lock:
                active[0] += 1
                most[0] = max(most[0], active[0])
            time.sleep(0.05)
            with lock:
                active[0] -= 1
            return httpx.Response(404) if request.url.path.endswith("XXX") else httpx.Response(200, json={"rate": "1.1"})

        client = r.RateClient(transport=httpx.MockTransport(provider))
        names = [f"C{n}" for n in range(11)] + ["XXX"]
        result = asyncio.run(client.all_rates(names))
        self.assertEqual((list(result), result["C3"], type(result["XXX"]), most[0]), (names, Decimal("1.1"), r.UnknownCurrency, 4))

    def test_webhooks(self):
        """8. Webhooks: signature, age and repetition"""
        hooks = r.Webhooks(b"secret", clock=lambda: 10_000)

        def headers(body, timestamp="9900", secret=b"secret"):
            return {"X-Timestamp": timestamp, "X-Signature": hmac.new(secret, timestamp.encode() + b"." + body, hashlib.sha256).hexdigest()}

        body = b'{"id": "e1", "rate": "2"}'
        self.assertEqual(hooks.verify(body, headers(body)), {"id": "e1", "rate": "2"})
        self.assertIsNone(hooks.verify(body, headers(body)))
        for bad in ({}, headers(body, secret=b"other"), headers(b"{}"), headers(body, "9000"), {**headers(body), "X-Timestamp": "9950"}, {**headers(body), "X-Signature": "ü"}):
            with self.assertRaises(ValueError):
                hooks.verify(body, bad)
