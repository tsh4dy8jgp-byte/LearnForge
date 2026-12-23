"""Logs, metrics and trace IDs for any Flask app: instrument(app, registry, stream)."""

import contextvars
import json
import math
import re
import secrets
import time
from datetime import UTC, datetime

from flask import Response, g, request
from prometheus_client import CONTENT_TYPE_LATEST, Counter, Gauge, Histogram, generate_latest
from werkzeug.exceptions import HTTPException

QUIET = {"/metrics", "/health", "/health/live", "/health/ready"}
trace = contextvars.ContextVar("trace", default=None)


def read_trace(header):
    """The trace ID from a header such as 00-<32 hex>-<16 hex>-01, or None if it is not valid. IDs that are all zeros are not valid."""
    # lab:begin Lower case hex digits only.
    match = re.fullmatch(r"00-([0-9a-f]{32})-([0-9a-f]{16})-[0-9a-f]{2}", header or "")
    if not match or not int(match[1], 16) or not int(match[2], 16):
        return None
    return match[1]
    # lab:end


def headers_for_call():
    """{"traceparent": ...} for a call to another service: the same trace ID, a new span ID. Without a request: a new trace ID."""
    # lab:begin secrets.token_hex(8) gives 16 hex digits.
    return {"traceparent": f"00-{trace.get() or secrets.token_hex(16)}-{secrets.token_hex(8)}-01"}
    # lab:end


def instrument(app, registry, stream):
    """Write one JSON line per request to stream, and collect metrics in registry. The pages in QUIET are neither logged nor counted.

    Line: time, level (info, warning from 400, error from 500), event "request", method, route, path, status, ms, trace_id.
    An exception that nobody handles adds "error": "ValueError: text" to the same line, and the visitor gets 500.
    Metrics: http_requests_total{method,route,status}, http_request_seconds{route}, http_requests_open.
    The route is the pattern, such as /orders/<int:id>. Addresses that do not exist all count as "unknown".
    """
    # lab:begin before_request, after_request, errorhandler(Exception), and a page /metrics. Keep the start in g.
    total = Counter("http_requests_total", "Finished requests", ["method", "route", "status"], registry=registry)
    seconds = Histogram("http_request_seconds", "Duration of requests", ["route"], buckets=(0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10), registry=registry)
    gauge = Gauge("http_requests_open", "Requests in progress", registry=registry)

    @app.before_request
    def begin():
        g.trace = read_trace(request.headers.get("traceparent")) or secrets.token_hex(16)
        g.token = trace.set(g.trace)
        g.error = None
        g.counted = request.path not in QUIET
        if g.counted:
            g.start = time.perf_counter()
            gauge.inc()

    @app.errorhandler(Exception)
    def failed(error):
        if isinstance(error, HTTPException):
            return error
        g.error = f"{type(error).__name__}: {error}"
        return {"error": "Something went wrong.", "trace_id": g.trace}, 500

    @app.after_request
    def end(response):
        response.headers["X-Trace-Id"] = g.trace
        if g.counted:
            duration = time.perf_counter() - g.start
            route = request.url_rule.rule if request.url_rule else "unknown"
            total.labels(request.method, route, response.status_code).inc()
            seconds.labels(route).observe(duration)
            line = {"time": datetime.now(UTC).isoformat(timespec="milliseconds"), "level": "error" if response.status_code >= 500 else "warning" if response.status_code >= 400 else "info", "event": "request",
                    "method": request.method, "route": route, "path": request.path, "status": response.status_code, "ms": round(duration * 1000, 1), "trace_id": g.trace}
            if g.error:
                line["error"] = g.error
            print(json.dumps(line), file=stream, flush=True)
        return response

    @app.teardown_request
    def leave(_error):
        if g.pop("counted", False):
            gauge.dec()
        if token := g.pop("token", None):
            trace.reset(token)

    @app.get("/metrics")
    def metrics():
        return Response(generate_latest(registry), content_type=CONTENT_TYPE_LATEST)
    # lab:end


def error_budget(goal, total, failed):
    """(failures allowed, share of the budget that is left). goal 0.999. The share may be negative. Round to 6 places."""
    # lab:begin
    allowed = total * (1 - goal)
    return round(allowed, 6), round(1 - failed / allowed, 6)
    # lab:end


def burn_rate(goal, total, failed):
    """How many times faster than planned the budget is used: share of failures / allowed share. 0 without requests. Round to 6 places."""
    # lab:begin
    return round(failed / total / (1 - goal), 6) if total else 0
    # lab:end


def quantile(buckets, q):
    """Like histogram_quantile of Prometheus. buckets: [(upper limit, number of values up to it)], growing, the last limit is math.inf.

    Find the first bucket that reaches q * total and assume that its values are spread evenly. In the last bucket the answer is the
    highest limit that is not infinite. Without values: None.
    """
    # lab:begin lower + (upper - lower) * (rank - before) / (count - before), starting with lower = before = 0
    total = buckets[-1][1]
    if not total:
        return None
    rank, lower, before = q * total, 0, 0
    for upper, count in buckets:
        if count >= rank and count > before:
            return lower if math.isinf(upper) else lower + (upper - lower) * (rank - before) / (count - before)
        lower, before = upper, count
    # lab:end
