"""A client for exchange rates that survives bad days of its provider."""

import asyncio
import hashlib
import hmac
import json
import threading
import time
from decimal import Decimal, InvalidOperation

import httpx

TRIES, FAILURES, PAUSE, HOUR = 3, 5, 30, 3600


class UnknownCurrency(Exception):
    """The provider does not know this currency. Another try does not help."""


class RatesUnavailable(Exception):
    """No rate at the moment. Later it may work."""


class RateClient:
    """transport, clock and sleep can be replaced in tests."""

    def __init__(self, base_url="https://rates.example", transport=None, clock=time.monotonic, sleep=time.sleep):
        self.clock, self.sleep = clock, sleep
        # lab:begin Every call needs a timeout of two seconds: httpx.Client(..., timeout=2.0).
        # lab:give self.http = httpx.Client(base_url=base_url, transport=transport, timeout=None)
        self.http = httpx.Client(base_url=base_url, transport=transport, timeout=2.0)
        # lab:end
        self.lock = threading.Lock()
        self.failures, self.blocked_until = 0, 0.0
        self.last = {}  # currency: (rate, time)

    def rate(self, currency):
        """The rate as a Decimal. Raise UnknownCurrency or RatesUnavailable, and nothing else."""
        # lab:begin Ask the breaker first, call self._try_often, then tell the breaker how it went. UnknownCurrency is no failure of the provider.
        with self.lock:
            if self.clock() < self.blocked_until:
                raise RatesUnavailable("the provider is down, not asked again yet")
        try:
            rate = self._try_often(currency)
        except RatesUnavailable:
            with self.lock:
                self.failures += 1
                if self.failures >= FAILURES:
                    self.blocked_until = self.clock() + PAUSE
            raise
        except UnknownCurrency:
            self.failures = 0
            raise
        with self.lock:
            self.failures = 0
            self.last[currency] = rate, self.clock()
        return rate
        # lab:end

    def _try_often(self, currency):
        """Up to three tries. Pauses of 0.2 and 0.4 seconds, or Retry-After up to five seconds for 429."""
        # lab:begin Retry httpx.TransportError, 429, 502, 503 and 504. Give up at once for a Retry-After above five seconds.
        for number in range(TRIES):
            pause = 0.2 * 2**number
            try:
                response = self.http.get(f"/rates/{currency}")
            except httpx.TransportError as error:
                reason = type(error).__name__
            else:
                if response.status_code == 200:
                    return self._read(response)
                if response.status_code == 404:
                    raise UnknownCurrency(currency)
                reason = f"status {response.status_code}"
                if response.status_code == 429:
                    wanted = response.headers.get("Retry-After", "")
                    pause = float(wanted) if wanted.isdecimal() else pause
                    if pause > 5:
                        break
                elif response.status_code not in (502, 503, 504):
                    break
            if number < TRIES - 1:
                self.sleep(pause)
        raise RatesUnavailable(reason)
        # lab:end

    @staticmethod
    def _read(response):
        """The rate from {"rate": "1.08"}. Everything that is not a positive number is RatesUnavailable."""
        # lab:begin json() raises ValueError. Decimal("NaN") exists: is_finite().
        try:
            rate = Decimal(str(response.json()["rate"]))
        except (ValueError, KeyError, TypeError, InvalidOperation) as error:
            raise RatesUnavailable("the answer makes no sense") from error
        if not rate.is_finite() or rate <= 0:
            raise RatesUnavailable("the answer makes no sense")
        return rate
        # lab:end

    def rate_or_last(self, currency):
        """(rate, age in seconds). The age is 0 for a fresh rate. Raise RatesUnavailable if the last one is older than an hour."""
        # lab:begin
        try:
            return self.rate(currency), 0
        except RatesUnavailable:
            rate, since = self.last.get(currency, (None, 0))
            age = self.clock() - since
            if rate is None or age > HOUR:
                raise
            return rate, age
        # lab:end

    async def all_rates(self, currencies):
        """{currency: rate or exception}, with at most four calls at once."""
        # lab:begin asyncio.Semaphore(4), asyncio.to_thread(self.rate, ...) and gather with return_exceptions=True
        gate, currencies = asyncio.Semaphore(4), list(currencies)

        async def one(currency):
            async with gate:
                return await asyncio.to_thread(self.rate, currency)

        return dict(zip(currencies, await asyncio.gather(*map(one, currencies), return_exceptions=True)))
        # lab:end


class Webhooks:
    """Checks messages that the provider sends to us."""

    def __init__(self, secret, clock=time.time):
        self.secret, self.clock, self.seen = secret, clock, set()

    def verify(self, body, headers):
        """Return the message as a dict, or None if we have had it already. Raise ValueError if it is not genuine.

        X-Timestamp holds seconds, X-Signature the HMAC-SHA256 in hex over timestamp + b"." + body.
        """
        # lab:begin Check the signature first, then the age (at most 300 seconds), and only then read the JSON.
        timestamp, given = headers.get("X-Timestamp", ""), headers.get("X-Signature", "")
        expected = hmac.new(self.secret, timestamp.encode() + b"." + body, hashlib.sha256).hexdigest()
        if not hmac.compare_digest(expected.encode(), given.encode()):
            raise ValueError("the signature is wrong")
        if abs(self.clock() - int(timestamp)) > 300:
            raise ValueError("the message is too old")
        message = json.loads(body)
        if message["id"] in self.seen:
            return None
        self.seen.add(message["id"])
        return message
        # lab:end
