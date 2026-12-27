"""Settings for gunicorn. It reads this file by itself: gunicorn "front:create_app()"."""

import json
import os
import sys

# lab:begin bind, workers (WEB_CONCURRENCY), threads (THREADS), timeout, graceful_timeout, max_requests, max_requests_jitter, worker_tmp_dir
bind = os.environ.get("BIND", "0.0.0.0:8000")
workers = int(os.environ.get("WEB_CONCURRENCY", "2"))
threads = int(os.environ.get("THREADS", "8"))
timeout = 30
graceful_timeout = 20
# A new worker now and then limits the harm of a slow memory leak. The chance keeps workers from ending together.
max_requests = 5000
max_requests_jitter = 500
if sys.platform == "linux":
    worker_tmp_dir = "/dev/shm"
# lab:end

# One JSON object for each request on standard output.
accesslog = "-"
# lab:begin access_log_format: a JSON text with the keys time, method, path, status, ms and ip. %(U)s is the path without the query string.
access_log_format = json.dumps({"time": "%(t)s", "method": "%(m)s", "path": "%(U)s", "status": "%(s)s", "ms": "%(M)s", "ip": "%(h)s"})
# lab:end
