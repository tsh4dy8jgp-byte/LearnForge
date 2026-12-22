"""Tests the contract in README.md: the app, the files, and on demand Compose and a cluster."""

import contextlib
import http.cookiejar
import importlib.util
import json
import os
import re
import secrets
import socket
import subprocess
import sys
import tempfile
import time
import unittest
import urllib.parse
import urllib.request
import uuid
from datetime import UTC, datetime, timedelta
from pathlib import Path
from unittest import mock

import yaml
from booking import create_app
from sqlalchemy import text
from support import cluster, kube
from support.dockerfile import read

LABS = Path(__file__).parent.parent
DOCKER = unittest.skipUnless(os.environ.get("LAB_DOCKER"), "set LAB_DOCKER=1 to build the image and start Compose")
KUBECTL = os.environ.get("LAB_KUBECTL", "kubectl")
PASSWORD = "a long enough phrase"


def load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


rules = load("rules", LABS / "cluster-security/solution/audit.py")

# Runs outside of the tests as well: in the web pod. Books a place like a person with a browser.
VISITOR = r'''
import http.cookiejar, re, sys, urllib.error, urllib.parse, urllib.request
class Stay(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args): return None
class Person:
    def __init__(self, base): self.base, self.opener = base, urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), Stay)
    def ask(self, path, data=None):
        try: answer = self.opener.open(self.base + path, urllib.parse.urlencode(data).encode() if data else None, timeout=10)
        except urllib.error.HTTPError as error: answer = error
        return answer.status, answer.read().decode(), answer.headers.get("Location", "")
    def submit(self, page, fields, path=None):
        hidden = {}
        for tag in re.findall(r"<input[^>]*>", self.ask(page)[1]):
            values = dict(re.findall(r'(\w+)="([^"]*)"', tag))
            if values.get("type") == "hidden": hidden[values["name"]] = values["value"]
        return self.ask(path or page, {**hidden, **fields})
    def enter(self, email, password): return [self.submit(page, {"email": email, "password": password})[0] for page in ("/register", "/login")]
'''


class Capstone(unittest.TestCase):
    def app(self, **config):
        folder = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.addCleanup(folder.cleanup)
        app = create_app({"SECRET_KEY": "test", "DATABASE_URL": f"sqlite:///{Path(folder.name, 'booking.db')}", **config})
        result = app.test_cli_runner().invoke(args=["init-db"])
        self.assertEqual(result.exit_code, 0, result.output)
        return app

    def test_web_project(self):
        """Before you start: the contract of the web project still holds"""
        module = load("web_project", LABS / "project-web-app/check.py")
        result = unittest.TestResult()
        result.buffer = True
        unittest.defaultTestLoader.loadTestsFromModule(module).run(result)
        self.assertEqual([str(test).split()[0] for test, _ in result.failures + result.errors], [], "run: python lab.py check project-web-app, with these files")

    # Milestone 1

    def test_image(self):
        """Milestone 1: requirements and Dockerfile"""
        lines = [line for line in Path("requirements.txt").read_text(encoding="utf-8").splitlines() if line.strip() and not line.startswith(("#", " ", "-"))]
        self.assertTrue(lines and all("==" in line for line in lines), "exact versions")
        stages = read("Dockerfile")
        self.assertGreaterEqual(len(stages), 2, "two stages")
        user = stages[-1].last("USER")
        self.assertTrue(user and re.fullmatch(r"[1-9]\d*(:\d+)?", str(user).split()[-1]), "USER needs a number above 0")
        self.assertIn("VERSION", Path("Dockerfile").read_text(encoding="utf-8"))
        self.assertTrue(Path(".dockerignore").is_file())

    def test_compose(self):
        """Milestone 1: compose.yaml"""
        source = Path("compose.yaml").read_text(encoding="utf-8")
        services = yaml.safe_load(source)["services"]
        self.assertLessEqual({"db", "migrate", "web", "worker", "mail"}, set(services))
        for name in ("SECRET_KEY", "DB_PASSWORD"):
            self.assertRegex(source, rf"\$\{{{name}:\?", f"demand {name} with ${{{name}:?...}}")
        for name, service in services.items():
            for port in service.get("ports", []):
                self.assertTrue(str(port).startswith("127.0.0.1:"), f"{name} is open for the whole network")
        self.assertNotIn("ports", services["db"])
        self.assertNotIn("ports", services["worker"])
        for name in ("web", "db", "worker"):
            self.assertIn("healthcheck", services[name], f"{name} needs a health check")

    def test_mailer(self):
        """Milestone 1: SMTP_URL, the same Message-ID for the same job, and no endless waiting"""
        import socketserver
        import threading

        class Smtp(socketserver.StreamRequestHandler):
            def handle(self):
                self.wfile.write(b"220 test\r\n")
                for line in self.rfile:
                    command = line[:4].upper()
                    if command == b"DATA":
                        self.wfile.write(b"354 go\r\n")
                        self.server.mails.append(b"".join(iter(self.rfile.readline, b".\r\n")).decode())
                    self.wfile.write(b"221 bye\r\n" if command == b"QUIT" else b"250 ok\r\n")

        server = socketserver.ThreadingTCPServer(("127.0.0.1", 0), Smtp)
        server.mails, server.daemon_threads = [], True
        threading.Thread(target=server.serve_forever, daemon=True).start()
        self.addCleanup(server.server_close)
        self.addCleanup(server.shutdown)
        # smtplib asks for the name of the computer. On some computers the answer takes half a minute.
        self.enterContext(mock.patch.object(socket, "getfqdn", lambda name="": "localhost"))
        before = os.environ.get("SMTP_URL")
        os.environ["SMTP_URL"] = f"smtp://127.0.0.1:{server.server_address[1]}"
        try:
            mailer = self.app().config["MAILER"]
        finally:
            os.environ.pop("SMTP_URL") if before is None else os.environ.update(SMTP_URL=before)
        for key in ("job-1", "job-1", "job-2"):
            mailer.send("ana@example.org", "Your place is booked", "Pottery", key)
        ids = [re.search(r"(?im)^Message-ID:\s*(<\S+@\S+>)", mail)[1] for mail in server.mails]
        self.assertEqual((ids[0] == ids[1], ids[0] == ids[2]), (True, False))
        self.assertTrue(all("ana@example.org" in mail and "Pottery" in mail for mail in server.mails))

    # Milestone 2

    def test_health(self):
        """Milestone 2: live and ready"""
        broken = create_app({"SECRET_KEY": "x", "DATABASE_URL": "postgresql+psycopg://nobody@127.0.0.1:9/none"}).test_client()
        self.assertEqual((broken.get("/health/live").status_code, broken.get("/health/ready").status_code), (200, 503))
        app = self.app()
        client, engine = app.test_client(), app.extensions["engine"]
        found = [client.get("/health/ready").status_code]
        for revision in ("0001", "9999"):
            with engine.begin() as connection:
                current = connection.scalar(text("SELECT version_num FROM alembic_version"))
                connection.execute(text("UPDATE alembic_version SET version_num = :v"), {"v": first_revision() if revision == "0001" else "zz-of-the-future"})
            found.append(client.get("/health/ready").status_code)
            with engine.begin() as connection:
                connection.execute(text("UPDATE alembic_version SET version_num = :v"), {"v": current})
        self.assertEqual(found, [200, 503, 200], "ready with fitting tables, not with old ones, but with newer ones")

    def test_metrics(self):
        """Milestone 2: metrics"""
        client = self.app().test_client()
        for path in ("/", "/", "/workshops/77", "/nothing", "/health/live"):
            client.get(path)
        page = client.get("/metrics").text
        self.assertRegex(page, r'http_requests_total\{(?=[^}]*route="/")(?=[^}]*status="200")(?=[^}]*method="GET")[^}]*\} 2\.0')
        self.assertRegex(page, r'route="/workshops/<int:\w+>"')
        self.assertRegex(page, r"(?m)^booking_jobs_waiting 0\.0$")
        self.assertNotRegex(page, r'route="/(nothing|workshops/77|health)', "patterns, not addresses")
        client.application.config["METRICS_PORT"] = "9000"
        self.assertEqual((client.get("/metrics").status_code, client.get("/metrics", base_url="http://pod:9000").status_code), (404, 200), "METRICS_PORT closes the public port")

    def test_logs(self):
        """Milestone 2: one JSON line for each request, with a trace ID and without secrets"""
        code = f"""
import tempfile, booking
app = booking.create_app({{"SECRET_KEY": "x", "DATABASE_URL": "sqlite://"}})
answer = app.test_client().get("/login?token=abcdef", headers={{"traceparent": "00-{'ab' * 16}-{'cd' * 8}-01"}})
print("ID", answer.headers["X-Trace-Id"])
"""
        result = subprocess.run([sys.executable, "-c", code], capture_output=True, text=True, env={**os.environ, "PYTHONPATH": os.getcwd(), "PYTHONDONTWRITEBYTECODE": "1"})
        self.assertEqual(result.returncode, 0, result.stderr[-900:])
        lines = [json.loads(line) for line in result.stdout.splitlines() if line.startswith("{")]
        requests = [line for line in lines if line.get("event") == "request"]
        self.assertEqual(len(requests), 1)
        self.assertLessEqual({"level", "method", "route", "status", "ms", "trace_id"}, set(requests[0]))
        self.assertEqual((requests[0]["trace_id"], "ID " + "ab" * 16 in result.stdout, "abcdef" in result.stdout + result.stderr), ("ab" * 16, True, False))

    def overlay(self, name):
        result = subprocess.run([KUBECTL, "kustomize", f"k8s/overlays/{name}"], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        documents = kube.parse(result.stdout)
        self.assertFalse([d for d in documents if d["kind"] == "Secret"], "no Secret in Git")
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents + kube.load("k8s/secrets.example.yaml")), [])
        for workload in kube.workloads(documents):
            title, spec = kube.title(workload), kube.pod(workload)["spec"]
            self.assertEqual(rules.audit(kube.pod(workload)), [], title)
            self.assertIs(spec.get("automountServiceAccountToken"), False, title)
            for container in spec["containers"]:
                self.assertIs(container["securityContext"].get("readOnlyRootFilesystem"), True, title)
                self.assertTrue({"cpu", "memory"} <= set(container.get("resources", {}).get("requests", {})) and "memory" in container["resources"].get("limits", {}), f"{title}: requests, and a limit for memory")
        return documents

    @unittest.skipUnless(subprocess.run([KUBECTL, "version", "--client"], capture_output=True).returncode == 0 if __import__("shutil").which(KUBECTL) else False, "install kubectl to build the overlays")
    def test_overlays(self):
        """Milestone 2: both overlays"""
        test, production = self.overlay("test"), self.overlay("production")
        self.assertEqual({d["metadata"].get("namespace") for d in test if d["kind"] != "Namespace"}, {"booking-test"})
        self.assertEqual({d["metadata"].get("namespace") for d in production if d["kind"] != "Namespace"}, {"booking"})
        for documents, image in ((test, r"^booking:1\.1\.0$"), (production, r"^[\w.-]+\.[a-z]+/.+:\d+\.\d+\.\d+$")):
            images = {kube.container(kube.find(documents, kind, name))["image"] for kind, name in (("Deployment", "web"), ("Deployment", "worker"), ("Job", "migrate"))}
            self.assertEqual(len(images), 1, "web, worker and migration use the same image")
            self.assertRegex(images.pop(), image)
            web = kube.container(kube.find(documents, "Deployment", "web"))
            self.assertEqual([web[probe]["httpGet"]["path"] for probe in ("readinessProbe", "livenessProbe")], ["/health/ready", "/health/live"])
            self.assertIn("livenessProbe", kube.container(kube.find(documents, "Deployment", "worker")), "how do you notice that the worker hangs?")
            self.assertIn("pg_dump", str(kube.container(kube.find(documents, "CronJob", "backup"))))
        scaler = kube.find(production, "HorizontalPodAutoscaler")["spec"]
        self.assertEqual((scaler["minReplicas"], scaler["maxReplicas"]), (2, 6))
        kube.find(production, "PodDisruptionBudget")
        kube.find(production, "HTTPRoute")
        self.assertTrue(any(d.get("data", {}).get("HTTPS") == "1" for d in production if d["kind"] == "ConfigMap"))
        kube.find(test, "Deployment", "mail")

    @unittest.skipUnless(__import__("shutil").which(KUBECTL), "install kubectl to build the overlays")
    def test_network(self):
        """Milestone 2: who may talk to whom"""
        for overlay, namespace in (("test", "booking-test"), ("production", "booking")):
            documents = self.overlay(overlay)
            # Blocks of addresses are for targets outside of the cluster and do not matter here.
            policies = [d for d in documents if d["kind"] == "NetworkPolicy" and "ipBlock" not in str(d)]

            def place(name):
                found = next(d for d in kube.workloads(documents) if d["metadata"]["name"] == name)
                return {"namespace": namespace, "namespaceLabels": {"kubernetes.io/metadata.name": namespace}, "labels": kube.pod(found)["metadata"]["labels"]}
            def outside(name, **labels):
                return {"namespace": name, "namespaceLabels": {"kubernetes.io/metadata.name": name}, "labels": labels}
            stranger = {**place("web"), "labels": {"app": "stranger"}}
            cases = [(place(name), place("db"), 5432, True) for name in ("web", "worker", "migrate", "backup")]
            cases += [(stranger, place("db"), 5432, False), (outside("gateway"), place("web"), 8000, True), (outside("gateway"), place("web"), 9000, False), (outside("other"), place("web"), 8000, False), (outside("gateway"), place("db"), 5432, False), (place("web"), outside("other"), 80, False)]
            if overlay == "test":
                cases += [(place("worker"), place("mail"), 1025, True), (place("web"), place("mail"), 1025, False)]
            for source, target, port, expected in cases:
                self.assertEqual(rules.allowed(policies, source, target, port), expected, f"{overlay}: {source['labels'] or source['namespace']} -> {target['labels'] or target['namespace']}:{port}")

    # Milestone 3

    def test_price(self):
        """Milestone 3: a price, and tables that fit version 1.0.0 too"""
        app = self.app()
        with app.extensions["engine"].begin() as connection:
            # This is what version 1.0.0 writes.
            connection.execute(text("INSERT INTO workshop (id, title, starts, places, version) VALUES (1, 'Old', :starts, 5, 0)"), {"starts": datetime.now(UTC).replace(tzinfo=None) + timedelta(days=9)})
        space = {}
        exec(VISITOR, space)
        client = app.test_client()

        def submit(page, fields):
            hidden = dict(re.findall(r'<input[^>]*type="hidden"[^>]*name="(\w+)"[^>]*value="([^"]*)"', client.get(page).text)) or {m[1]: m[0] for m in re.findall(r'value="([^"]*)"[^>]*type="hidden"[^>]*name="(\w+)"', client.get(page).text)}
            return client.post(page, data={**hidden, **fields}).status_code
        self.assertEqual([submit(page, {"email": "org@example.org", "password": PASSWORD}) for page in ("/register", "/login")], [303, 303])
        app.test_cli_runner().invoke(args=["make-organiser", "org@example.org"])
        base = {"title": "New", "starts": (datetime.now(UTC) + timedelta(days=8)).strftime("%Y-%m-%dT%H:%M"), "places": 3}
        self.assertEqual([submit("/workshops/new", {**base, "price": price}) for price in ("12.50", "12,50", "", "-1", "1.005", "free")], [303, 303, 303, 422, 422, 422])
        items = client.get("/api/workshops").json["items"]
        self.assertEqual([(item["title"], item["price_cents"]) for item in items], [("Old", 0), ("New", 1250), ("New", 1250), ("New", 0)])

    def test_pipeline(self):
        """Milestone 3: the pipeline"""
        workflow = yaml.safe_load(Path(".github/workflows/release.yml").read_text(encoding="utf-8"))
        self.assertEqual(workflow["permissions"], {"contents": "read"})
        steps = [step for job in workflow["jobs"].values() for step in job["steps"]]
        for step in steps:
            if "uses" in step:
                self.assertRegex(step["uses"], r"@[0-9a-f]{40}$")
            self.assertNotIn("${{", step.get("run", ""), "pass values through env")
        self.assertTrue(any("pytest" in step.get("run", "") for step in steps))
        publish = [job for job in workflow["jobs"].values() if "write" == job.get("permissions", {}).get("packages")]
        self.assertEqual(len(publish), 1)
        self.assertTrue("tag" in publish[0].get("if", "") and publish[0].get("needs"), "only for tags, and after the tests")

    def test_on_call(self):
        """Milestone 3: alerts, and a page for each of them"""
        rules_ = [rule for group in yaml.safe_load(Path("alerts.yaml").read_text(encoding="utf-8"))["groups"] for rule in group["rules"]]
        text_ = "".join(rule["expr"] for rule in rules_)
        for metric in ("http_requests_total", "http_request_seconds_bucket", "booking_jobs_waiting"):
            self.assertIn(metric, text_)
        self.assertTrue(any(rule["labels"]["severity"] == "page" for rule in rules_))
        headings = {line.lstrip("# ").strip().lower() for line in Path("docs/on-call.md").read_text(encoding="utf-8").splitlines() if line.startswith("#")}
        for rule in rules_:
            self.assertRegex(rule["annotations"].get("runbook_url", ""), rf"(?i)#{rule['alert']}$")
        self.assertLessEqual({rule["alert"].lower() for rule in rules_} | {"restore"}, headings)

    # On demand

    @DOCKER
    def test_docker(self):
        """Compose: register, book a place, and the mail arrives"""
        def free():
            with contextlib.closing(socket.socket()) as s:
                s.bind(("127.0.0.1", 0))
                return s.getsockname()[1]
        port, mail, project = free(), free(), f"lab-{uuid.uuid4().hex[:8]}"
        env = {**os.environ, "PORT": str(port), "MAIL_PORT": str(mail), "DB_PASSWORD": secrets.token_hex(8), "SECRET_KEY": secrets.token_hex(16)}

        def compose(*arguments, ok=True):
            result = subprocess.run(["docker", "compose", "--project-name", project, *arguments], capture_output=True, text=True, env=env)
            if ok:
                self.assertEqual(result.returncode, 0, (result.stdout + result.stderr)[-1500:])
            return result.stdout
        self.addCleanup(compose, "down", "--volumes", "--timeout", "3", ok=False)
        # LAB_DOCKER_BUILD holds extra options for docker build, for example behind a proxy.
        built = subprocess.run(["docker", "build", "--quiet", "--tag", "booking:1.1.0", "--build-arg", "VERSION=1.1.0", *os.environ.get("LAB_DOCKER_BUILD", "").split(), "."], capture_output=True, text=True)
        self.assertEqual(built.returncode, 0, built.stderr[-1500:])
        compose("up", "--detach", "--wait", "--no-build")
        space = {}
        exec(VISITOR, space)
        base = f"http://127.0.0.1:{port}"
        person = space["Person"](base)
        self.assertEqual(person.enter("org@example.org", PASSWORD), [303, 303])
        self.assertEqual(person.ask("/metrics")[0], 404, "/metrics must not be public")
        compose("exec", "-T", "web", "flask", "--app", "booking", "make-organiser", "org@example.org")
        status, _, place = person.submit("/workshops/new", {"title": "Pottery", "starts": "2099-01-15T18:00", "places": "2", "price": "5"})
        self.assertEqual(status, 303)
        self.assertEqual(person.submit("/me", {}, f"{urllib.parse.urlsplit(place).path}/book")[0], 303)
        for _ in range(40):
            with urllib.request.urlopen(f"http://127.0.0.1:{mail}/api/v1/messages") as answer:
                messages = json.load(answer)["messages"]
            if messages:
                break
            time.sleep(0.5)
        self.assertEqual([(m["To"][0]["Address"], m["Subject"]) for m in messages], [("org@example.org", "Your place is booked")])
        user = subprocess.run(["docker", "inspect", "booking:1.1.0", "--format", "{{.Config.User}}"], capture_output=True, text=True).stdout.strip()
        self.assertNotIn(user, ("", "0", "root"))

    @cluster.needed
    def test_cluster(self):
        """Cluster: install, book, mail, backup and restore"""
        documents = [d for d in self.overlay("test") if d["kind"] != "Namespace"]
        here = cluster.Cluster(self, {"pod-security.kubernetes.io/enforce": "restricted"})
        examples = kube.load("k8s/secrets.example.yaml")
        for document in documents + examples:
            document["metadata"]["namespace"] = here.namespace
        here.apply(examples + documents)
        here.wait("job/migrate", "condition=complete", 180)
        here.rollout("statefulset/db", "deployment/web", "deployment/worker", "deployment/mail")
        code = VISITOR + f"""
import subprocess
person = Person("http://127.0.0.1:8000")
print(person.enter("org@example.org", "{PASSWORD}"))
subprocess.run(["flask", "--app", "booking", "make-organiser", "org@example.org"], check=True)
status, _, place = person.submit("/workshops/new", {{"title": "Pottery", "starts": "2099-01-15T18:00", "places": "2", "price": "5"}})
print(status, person.submit("/me", {{}}, urllib.parse.urlsplit(place).path + "/book")[0], person.ask("/metrics")[0], Person("http://127.0.0.1:9000").ask("/metrics")[0])
"""
        self.assertEqual(here.python("deployment/web", code).splitlines(), ["[303, 303]", "303 303 404 200"])
        mails = here.until(lambda: json.loads(here.kubectl("exec", "deployment/mail", "--", "wget", "-qO-", "http://127.0.0.1:8025/api/v1/messages"))["messages"], message="no mail has arrived")
        self.assertEqual(mails[0]["Subject"], "Your place is booked")
        here.kubectl("create", "job", "now", "--from=cronjob/backup")
        here.wait("job/now", "condition=complete")
        # Restore into a second database, through a pod that may use the volume of the backups.
        backup = kube.find(documents, "CronJob", "backup")["spec"]["jobTemplate"]["spec"]
        backup["template"]["spec"]["containers"][0]["command"] = ["sh", "-ec", 'export PGPASSWORD="$POSTGRES_PASSWORD"; until pg_isready -h db -t 3; do sleep 1; done; createdb -h db -U "$POSTGRES_USER" restored; pg_restore -h db -U "$POSTGRES_USER" -d restored --exit-on-error "$(ls /backups/*.dump | tail -1)"; psql -h db -U "$POSTGRES_USER" -d restored -Atc "SELECT status, price_cents FROM booking JOIN workshop ON workshop.id = workshop_id"']
        here.apply([{"apiVersion": "batch/v1", "kind": "Job", "metadata": {"name": "restore"}, "spec": {**backup, "backoffLimit": 0}}])
        here.wait("job/restore", "condition=complete")
        self.assertEqual(here.kubectl("logs", "job/restore").strip().splitlines()[-1], "booked|500")


def first_revision():
    """The first revision of the learner's migrations."""
    for path in Path("booking/migrations/versions").glob("*.py"):
        source = path.read_text(encoding="utf-8")
        if re.search(r"down_revision[^=\n]*= *None", source):
            return re.search(r"(?m)^revision[^=\n]*= *['\"]([^'\"]+)", source)[1]
    raise AssertionError("no first revision found")
