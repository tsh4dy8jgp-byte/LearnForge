"""A cache that may fail without harm."""

import secrets
import time

from redis.exceptions import RedisError


class Cache:
    def __init__(self, redis):
        self.redis = redis

    def cached(self, key, seconds, calculate):
        """The text stored under key, or calculate(). Only one of many callers calculates. Without Redis everybody does."""
        # lab:begin SET lock:<key> <token> NX EX 10 decides who calculates. The others look again every 20 ms, for at most five seconds.
        try:
            found, token = self.redis.get(key), secrets.token_hex(8)
            if found is not None:
                return found
            mine = self.redis.set(f"lock:{key}", token, nx=True, ex=10)
            limit = time.monotonic() + 5
            while not mine and time.monotonic() < limit:
                time.sleep(0.02)
                if (found := self.redis.get(key)) is not None:
                    return found
                mine = self.redis.set(f"lock:{key}", token, nx=True, ex=10)
        except RedisError:
            return calculate()
        try:
            value = calculate()
            self.quietly(lambda: self.redis.set(key, value, ex=seconds))
            return value
        finally:
            # Remove only our own lock. In production a small script does both steps at once.
            self.quietly(lambda: self.redis.get(f"lock:{key}") == token and self.redis.delete(f"lock:{key}"))
        # lab:end

    def forget(self, key):
        """Delete a key. If Redis is down, the TTL must do."""
        self.quietly(lambda: self.redis.delete(key))

    @staticmethod
    def quietly(action):
        try:
            action()
        except RedisError:
            pass
