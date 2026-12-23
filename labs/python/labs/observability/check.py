import io
import json
import math
import os
import subprocess
import unittest
from pathlib import Path

import observe as o
import yaml
from flask import Flask, abort
from prometheus_client import CollectorRegistry

PARENT = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"


class Observability(unittest.TestCase):
    def setUp(self):
        self.app, self.registry, self.stream, self.seen = Flask("demo"), CollectorRegistry(), io.StringIO(), []
        o.instrument(self.app, self.registry, self.stream)

        @self.app.get("/orders/<int:id>")
        def order(id):
            self.seen.append((o.headers_for_call()["traceparent"], self.registry.get_sample_value("http_requests_open")))
            return {"id": id}

        @self.app.get("/broken")
        def broken():
            raise ValueError("no money")

        @self.app.get("/secret")
        def secret():
            abort(403)

        @self.app.get("/health/live")
        def live():
            return "ok"

        self.client = self.app.test_client()

    def lines(self):
        return [json.loads(line) for line in self.stream.getvalue().splitlines()]

    def test_logs(self):
        """1. One JSON line per request, also for exceptions"""
        self.client.get("/orders/7?token=abc")
        self.assertEqual(self.client.get("/broken").status_code, 500)
        self.client.get("/secret")
        good, bad, refused = self.lines()
        self.assertLessEqual({"time", "level", "event", "method", "route", "path", "status", "ms", "trace_id"}, set(good))
        self.assertEqual([good[k] for k in ("level", "event", "method", "route", "path", "status")], ["info", "request", "GET", "/orders/<int:id>", "/orders/7", 200])
        self.assertNotIn("abc", self.stream.getvalue(), "the part after ? often contains secrets")
        self.assertEqual((bad["level"], bad["status"], bad.get("error"), "error" in good), ("error", 500, "ValueError: no money", False))
        self.assertEqual((refused["level"], refused["status"]), ("warning", 403))
        self.assertNotIn("no money", self.client.get("/broken").text, "visitors must not see the exception")

    def test_trace(self):
        """2. and 3. The trace ID is taken over, passed on, and in the answer"""
        answer = self.client.get("/orders/1", headers={"traceparent": PARENT})
        self.assertEqual(answer.headers["X-Trace-Id"], "4bf92f3577b34da6a3ce929d0e0e4736")
        call = self.seen[0][0].split("-")
        self.assertEqual((call[0], call[1], len(call[2])), ("00", "4bf92f3577b34da6a3ce929d0e0e4736", 16))
        self.assertNotEqual(call[2], "00f067aa0ba902b7", "each call is a new span")
        for bad in (None, "", "nonsense", PARENT.upper(), PARENT.replace("4bf92f3577b34da6a3ce929d0e0e4736", "0" * 32), PARENT + "\n"):
            self.assertIsNone(o.read_trace(bad), repr(bad))
        ids = {self.client.get("/orders/1", headers={"traceparent": "bad"}).headers["X-Trace-Id"] for _ in range(3)}
        self.assertEqual((len(ids), {len(i) for i in ids}), (3, {32}))
        self.assertEqual(self.lines()[0]["trace_id"], "4bf92f3577b34da6a3ce929d0e0e4736")
        self.assertNotIn("4bf92f3577b34da6a3ce929d0e0e4736", o.headers_for_call()["traceparent"], "after the request its ID is forgotten")

    def test_metrics(self):
        """4. Metrics with the pattern of the route"""
        for path in ("/orders/1", "/orders/2", "/broken", "/a", "/b"):
            self.client.get(path)
        value = self.registry.get_sample_value
        self.assertEqual(value("http_requests_total", {"method": "GET", "route": "/orders/<int:id>", "status": "200"}), 2)
        self.assertEqual(value("http_requests_total", {"method": "GET", "route": "/broken", "status": "500"}), 1)
        self.assertEqual(value("http_requests_total", {"method": "GET", "route": "unknown", "status": "404"}), 2)
        self.assertEqual(value("http_request_seconds_count", {"route": "/orders/<int:id>"}), 2)
        self.assertEqual((self.seen[0][1], value("http_requests_open")), (1, 0), "one open request during the call, none afterwards")

    def test_quiet(self):
        """5. /metrics and health pages stay out"""
        self.client.get("/health/live")
        answer = self.client.get("/metrics")
        self.assertIn("http_requests_open 0.0", answer.text)
        self.assertNotIn("health", self.client.get("/metrics").text)
        self.assertEqual(self.lines(), [])

    def test_budget(self):
        """6. error_budget and burn_rate"""
        self.assertEqual((o.error_budget(0.999, 1_000_000, 250), o.error_budget(0.99, 1000, 20)), ((1000, 0.75), (10, -1)))
        self.assertEqual((o.burn_rate(0.999, 10_000, 10), o.burn_rate(0.999, 10_000, 144), o.burn_rate(0.999, 0, 0)), (1, 14.4, 0))

    def test_quantile(self):
        """7. quantile"""
        buckets = [(0.1, 50), (0.5, 90), (1, 100), (math.inf, 100)]
        for q, expected in ((0.5, 0.1), (0.25, 0.05), (0.7, 0.3), (0.95, 0.75)):
            self.assertAlmostEqual(o.quantile(buckets, q), expected, msg=f"q={q}")
        self.assertEqual(o.quantile([(0.1, 0), (1, 1), (math.inf, 10)], 0.9), 1)
        self.assertIsNone(o.quantile([(1, 0), (math.inf, 0)], 0.5))

    def test_alerts(self):
        """8. Alerts with a severity and a page that helps"""
        rules = [rule for group in yaml.safe_load(Path("alerts.yaml").read_text(encoding="utf-8"))["groups"] for rule in group["rules"]]
        self.assertGreaterEqual(len(rules), 2)
        for rule in rules:
            self.assertIn(rule["labels"]["severity"], ("page", "ticket"))
            self.assertTrue(rule["annotations"]["summary"] and rule["annotations"]["runbook_url"].startswith("https://"))
            self.assertRegex(rule["expr"], r"http_request(s_total|_seconds|s_open)", "use the metrics of your app")
        self.assertTrue(any("5.." in rule["expr"] and rule["labels"]["severity"] == "page" for rule in rules), "somebody must wake up when visitors get errors")
        self.assertTrue(any(rule["labels"]["severity"] == "ticket" for rule in rules), "not everything is worth a night")

    @unittest.skipUnless(os.environ.get("LAB_DOCKER"), "set LAB_DOCKER=1 to check the rules with promtool")
    def test_promtool(self):
        """9. promtool accepts the rules"""
        result = subprocess.run(["docker", "run", "--rm", "-i", "--entrypoint", "promtool", "prom/prometheus", "check", "rules"], input=Path("alerts.yaml").read_text(encoding="utf-8"), capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
