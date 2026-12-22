import http.client
import json
import os
import re
import runpy
import signal
import socket
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from pathlib import Path
from unittest import mock

import capacity
import front
import yaml


def seconds(text):
    match = re.fullmatch(r"(\d+)(s|m|)", str(text))
    return int(match[1]) * (60 if match[2] == "m" else 1)


class Serving(unittest.TestCase):
    def settings(self, **environment):
        with mock.patch.dict(os.environ, environment):
            return runpy.run_path("gunicorn.conf.py")

    def test_settings(self):
        """1. and 2. gunicorn.conf.py: values from the environment, and good defaults"""
        found = self.settings()
        self.assertEqual([found.get(name) for name in ("bind", "workers", "threads", "timeout", "graceful_timeout")], ["0.0.0.0:8000", 2, 8, 30, 20])
        self.assertTrue(found.get("max_requests", 0) > 0 and found.get("max_requests_jitter", 0) > 0)
        changed = self.settings(BIND="127.0.0.1:9000", WEB_CONCURRENCY="3", THREADS="4")
        self.assertEqual((changed["bind"], changed["workers"], changed["threads"]), ("127.0.0.1:9000", 3, 4))
        if sys.platform == "linux":
            self.assertEqual(found.get("worker_tmp_dir"), "/dev/shm")

    @unittest.skipIf(os.name == "nt", "gunicorn needs Linux, macOS or WSL")
    def test_live(self):
        """3. and 5. A real gunicorn: log in JSON, and SIGTERM loses no request"""
        with socket.create_server(("127.0.0.1", 0)) as listener:
            port = listener.getsockname()[1]
        environment = {**os.environ, "BIND": f"127.0.0.1:{port}", "WEB_CONCURRENCY": "2", "TRUSTED_PROXIES": "0", "PYTHONDONTWRITEBYTECODE": "1"}
        with tempfile.TemporaryFile("w+", encoding="utf-8") as output:
            server = subprocess.Popen([sys.executable, "-m", "gunicorn", "front:create_app()"], env=environment, stdout=output, stderr=subprocess.PIPE, text=True)
            self.addCleanup(server.stderr.close)
            self.addCleanup(server.wait)
            self.addCleanup(server.kill)

            def ask(path):
                connection = http.client.HTTPConnection("127.0.0.1", port, timeout=15)
                try:
                    connection.request("GET", path, headers={"X-Forwarded-For": "6.6.6.6"})
                    response = connection.getresponse()
                    return response.status, json.loads(response.read())
                finally:
                    connection.close()

            for _ in range(100):
                try:
                    answer = ask("/?token=secret")
                    break
                except OSError:
                    time.sleep(0.1)
            else:
                server.kill()
                self.fail(f"gunicorn does not answer: {server.stderr.read()[-800:]}")
            self.assertEqual(answer[1]["visitor"], "127.0.0.1", "without a proxy the header must be ignored")
            results = []
            threads = [threading.Thread(target=lambda: results.append(ask("/slow/20"))) for _ in range(6)]
            for thread in threads:
                thread.start()
            time.sleep(0.7)
            server.send_signal(signal.SIGTERM)
            for thread in threads:
                thread.join()
            self.assertEqual((results, server.wait(15)), ([(200, {"done": True})] * 6, 0))
            output.seek(0)
            lines = [json.loads(line) for line in output.read().splitlines() if line.startswith("{")]
        self.assertEqual(len(lines), 7, "write one line of JSON for each request")
        self.assertEqual((lines[0]["method"], lines[0]["path"], lines[0]["status"]), ("GET", "/", "200"))
        self.assertTrue(int(lines[1]["ms"]) >= 1900 and lines[1]["ip"])
        self.assertNotIn("secret", str(lines), "the query string may contain secrets")

    def test_proxy(self):
        """4. ProxyFix trusts exactly the number of own proxies"""
        def visitor(proxies, header):
            with mock.patch.dict(os.environ, TRUSTED_PROXIES=str(proxies)):
                return front.create_app().test_client().get("/", headers={"X-Forwarded-For": header, "X-Forwarded-Proto": "https"}).json
        self.assertEqual(visitor(0, "6.6.6.6"), {"visitor": "127.0.0.1", "scheme": "http"})
        self.assertEqual(visitor(1, "6.6.6.6, 9.9.9.9"), {"visitor": "9.9.9.9", "scheme": "https"})

    def test_capacity(self):
        """6. capacity.py"""
        self.assertEqual([capacity.threads_needed(200, 0.2), capacity.threads_needed(200, 0.2, 1), capacity.threads_needed(1, 0.01)], [58, 40, 1])
        self.assertEqual((capacity.connections(4, 3, 5, 10), capacity.connections(1, 2, 5, 0, others=3)), (180, 13))
        self.assertEqual([capacity.copies_allowed(100, 2, 5, 5), capacity.copies_allowed(100, 3, 5, 10), capacity.copies_allowed(100, 9, 10, 10)], [3, 1, 0])

    def test_nginx(self):
        """7. nginx.conf: headers, limits, timeouts and static files"""
        text = re.sub(r"#.*", "", Path("nginx.conf").read_text(encoding="utf-8"))
        for part in ("server web:8000", "proxy_pass http://app", "proxy_set_header Host $host", "proxy_set_header X-Forwarded-Proto $scheme", "proxy_set_header X-Forwarded-For", "client_max_body_size", "location /static/", "max-age=31536000"):
            self.assertIn(part, " ".join(text.split()))
        read = re.search(r"proxy_read_timeout\s+(\S+);", text)
        self.assertTrue(read and seconds(read[1]) > self.settings()["timeout"], "proxy_read_timeout must be longer than the timeout of gunicorn")

    def test_compose(self):
        """8. compose.yaml: only the proxy has a door, and stopping has enough time"""
        services = yaml.safe_load(Path("compose.yaml").read_text(encoding="utf-8"))["services"]
        open_doors = [name for name, service in services.items() if service.get("ports")]
        self.assertEqual([services[name]["image"].split(":")[0] for name in open_doors], ["nginx"])
        web = services["web"]
        self.assertGreater(seconds(web.get("stop_grace_period", "10s")), self.settings()["graceful_timeout"])
        self.assertEqual(str(web["environment"]["TRUSTED_PROXIES"]), "1")

    @unittest.skipUnless(os.environ.get("LAB_DOCKER"), "set LAB_DOCKER=1 to test nginx.conf with a real nginx")
    def test_real_nginx(self):
        """A real nginx accepts the configuration"""
        path = Path("nginx.conf").resolve()
        result = subprocess.run(["docker", "run", "--rm", "--add-host", "web:127.0.0.1", "-v", f"{path}:/etc/nginx/conf.d/default.conf:ro", "nginx:1.29-alpine", "nginx", "-t"], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
