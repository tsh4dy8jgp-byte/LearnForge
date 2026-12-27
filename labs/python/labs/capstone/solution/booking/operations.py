"""What the people who run the application need: JSON logs, trace IDs, metrics, and two questions about health."""

import json
import logging
import os
import re
import secrets
import sys
import time
from datetime import UTC, datetime
from pathlib import Path

from flask import Response, abort, g, got_request_exception, has_request_context, request
from prometheus_client import CONTENT_TYPE_LATEST, CollectorRegistry, Counter, Gauge, Histogram, generate_latest
from prometheus_client.core import GaugeMetricFamily
from sqlalchemy import func, select, text

from .db import get_db
from .models import Job

QUIET = {"/metrics", "/health", "/health/live", "/health/ready"}
# The versions of the tables in their order. The last one is what this code needs.
REVISIONS = sorted(path.name.split("_")[0] for path in (Path(__file__).parent / "migrations/versions").glob("[0-9]*.py"))
log = logging.getLogger("booking.request")


class JsonFormatter(logging.Formatter):
    """One line for each event. extra={"data": {...}} adds fields."""

    def format(self, record):
        line = {"time": datetime.fromtimestamp(record.created, UTC).isoformat(timespec="milliseconds"), "level": record.levelname.lower(), "event": record.getMessage(), **getattr(record, "data", {})}
        if has_request_context() and "trace" in g:
            line["trace_id"] = g.trace
        if record.exc_info:
            line["exception"] = self.formatException(record.exc_info)
        return json.dumps(line, ensure_ascii=False, default=str)


def configure_logging():
    logger = logging.getLogger("booking")
    for handler in list(logger.handlers):
        logger.removeHandler(handler)
    handler = logging.StreamHandler(sys.stdout)
    handler.setFormatter(JsonFormatter())
    logger.addHandler(handler)
    logger.setLevel(logging.INFO)


class Jobs:
    """Counts the mails at the moment when Prometheus asks."""

    def __init__(self, sessions):
        self.sessions = sessions

    def collect(self):
        try:
            with self.sessions() as session:
                counts = dict(session.execute(select(Job.state, func.count()).where(Job.state != "done").group_by(Job.state)).all())
        except Exception:
            # Without the database the other numbers are still worth reading.
            return
        for state, description in (("waiting", "Mails that must still be sent"), ("dead", "Mails that were given up")):
            yield GaugeMetricFamily(f"booking_jobs_{state}", description, value=counts.get(state, 0))

    def describe(self):
        return []


def init_app(app):
    registry = CollectorRegistry()
    registry.register(Jobs(app.extensions["sessions"]))
    total = Counter("http_requests_total", "Finished requests", ["method", "route", "status"], registry=registry)
    seconds = Histogram("http_request_seconds", "Duration of requests", ["route"], buckets=(0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10), registry=registry)
    opened = Gauge("http_requests_open", "Requests in progress", registry=registry)

    @app.before_request
    def begin():
        match = re.fullmatch(r"00-([0-9a-f]{32})-[0-9a-f]{16}-[0-9a-f]{2}", request.headers.get("traceparent", ""))
        g.trace = match[1] if match and int(match[1], 16) else secrets.token_hex(16)
        g.start = time.perf_counter()
        g.counted = request.path not in QUIET
        if g.counted:
            opened.inc()

    def remember(_app, exception, **_):
        g.problem = type(exception).__name__

    got_request_exception.connect(remember, app, weak=False)

    @app.after_request
    def end(response):
        response.headers["X-Trace-Id"] = g.trace
        if g.counted:
            duration, route, status = time.perf_counter() - g.start, request.url_rule.rule if request.url_rule else "unknown", response.status_code
            total.labels(request.method, route, status).inc()
            seconds.labels(route).observe(duration)
            data = {"method": request.method, "route": route, "path": request.path, "status": status, "ms": round(duration * 1000, 1)}
            if "problem" in g:
                data["error"] = g.problem
            log.log(logging.ERROR if status >= 500 else logging.WARNING if status >= 400 else logging.INFO, "request", extra={"data": data})
        return response

    @app.teardown_request
    def leave(_error):
        if g.pop("counted", False):
            opened.dec()

    @app.get("/health/live")
    def live():
        return {"status": "ok"}

    @app.get("/health/ready")
    def ready():
        """The database answers, and its tables are not older than this code. Newer ones are fine: migrations only add."""
        try:
            if app.extensions["engine"].dialect.name == "postgresql":
                get_db().execute(text("SET LOCAL statement_timeout = 2000"))
            current = get_db().scalar(text("SELECT version_num FROM alembic_version"))
        except Exception as error:
            return {"status": "no database", "error": type(error).__name__}, 503
        if current is None or current in REVISIONS[:-1]:
            return {"status": "old tables", "found": current, "needed": REVISIONS[-1]}, 503
        return {"status": "ok", "version": app.config["APP_VERSION"]}

    @app.get("/metrics")
    def metrics():
        # gunicorn listens on two ports. Visitors reach only the first one.
        if app.config["METRICS_PORT"] and request.environ.get("SERVER_PORT") != app.config["METRICS_PORT"]:
            abort(404)
        return Response(generate_latest(registry), content_type=CONTENT_TYPE_LATEST)


def heartbeat():
    """The worker shows that it is alive. The liveness probe looks at the age of this file."""
    if path := os.environ.get("HEARTBEAT"):
        Path(path).touch()
