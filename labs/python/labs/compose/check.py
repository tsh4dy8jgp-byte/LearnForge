import json
import os
import subprocess
import time
import unittest
import urllib.error
import urllib.request
import uuid
from pathlib import Path

import yaml
from support.dockerfile import exec_form


def as_map(value):
    """Environment and depends_on may be a list or a map."""
    if isinstance(value, list):
        return dict(item.partition("=")[::2] for item in value)
    return value or {}


class Compose(unittest.TestCase):
    def setUp(self):
        self.file = yaml.safe_load(Path("compose.yaml").read_text(encoding="utf-8"))
        self.services = self.file["services"]

    def service(self, name):
        self.assertIn(name, self.services, f"there is no service {name}")
        return self.services[name]

    def test_db(self):
        """2. db: version, health check, volume, no published port"""
        db = self.service("db")
        self.assertRegex(db["image"], r"^postgres:\d", "name the version of PostgreSQL")
        self.assertIn("pg_isready", str(db.get("healthcheck", {}).get("test")))
        self.assertNotIn("ports", db)
        places = [v if isinstance(v, str) else f"{v['source']}:{v['target']}" for v in db.get("volumes", [])]
        named = [place for place in places if place.split(":")[0] in (self.file.get("volumes") or {})]
        self.assertTrue(named, "use a named volume")
        old = int(db["image"].split(":")[1].split("-")[0].split(".")[0]) < 18
        self.assertEqual(named[0].split(":")[1], "/var/lib/postgresql/data" if old else "/var/lib/postgresql")

    def test_migrate(self):
        """3. migrate: once, after the database is healthy"""
        migrate = self.service("migrate")
        self.assertIn("init-db", str(migrate.get("command")))
        self.assertEqual(as_map(migrate.get("depends_on")).get("db", {}).get("condition"), "service_healthy")
        self.assertNotIn(migrate.get("restart", "no"), ("always", "unless-stopped"), "a task that has ended must not start again")

    def test_web(self):
        """4. web: after migrate, only on this computer, starts again"""
        web = self.service("web")
        self.assertEqual(as_map(web.get("depends_on")).get("migrate", {}).get("condition"), "service_completed_successfully")
        self.assertIn(web.get("restart"), ("always", "unless-stopped", "on-failure"))
        for port in web["ports"]:
            address = port.split(":")[0] if isinstance(port, str) else port.get("host_ip")
            self.assertEqual(address, "127.0.0.1", "publish the port only on 127.0.0.1")
        self.assertIn("@db", as_map(web.get("environment")).get("DATABASE_URL", ""))

    def test_secret(self):
        """5. The password comes from .env, and an empty one is refused"""
        text = Path("compose.yaml").read_text(encoding="utf-8")
        self.assertIn("${DB_PASSWORD:?", text)
        self.assertIn("${DB_PASSWORD", as_map(self.service("db")["environment"])["POSTGRES_PASSWORD"])
        self.assertIn(".env", Path(".gitignore").read_text(encoding="utf-8").split())
        self.assertIn("DB_PASSWORD=", Path(".env.example").read_text(encoding="utf-8"))
        self.assertIn(".env", Path(".dockerignore").read_text(encoding="utf-8").split())

    def test_networks(self):
        """6. Two networks: whoever is in front does not see the database"""
        web, db = set(self.service("web").get("networks", [])), set(self.service("db").get("networks", []))
        self.assertTrue(web & db, "web and db need a common network")
        self.assertTrue(web - db, "web needs a second network for the proxy, without db")
        self.assertLessEqual(web | db, set(self.file.get("networks") or {}), "name the networks at the end of the file")

    def test_override(self):
        """7. compose.override.yaml is only for development"""
        web = yaml.safe_load(Path("compose.override.yaml").read_text(encoding="utf-8"))["services"]["web"]
        self.assertIn("--debug", str(web.get("command")))
        self.assertTrue(any("/app/tea" in str(volume) for volume in web.get("volumes", [])))
        command = self.service("web").get("command")
        self.assertNotIn("--debug", str(command))
        self.assertTrue(command is None or isinstance(command, list) or exec_form(command))

    @unittest.skipUnless(os.environ.get("LAB_DOCKER"), "set LAB_DOCKER=1 to start everything")
    def test_live(self):
        """8. Everything starts, and a tea survives new containers"""
        port = "18000"
        # With LAB_IMAGE the check uses an image that you have built already.
        environment = {**os.environ, "DB_PASSWORD": "only-for-this-check", "PORT": port, "COMPOSE_PROJECT_NAME": f"lab{uuid.uuid4().hex[:8]}"}
        files = ["-f", "compose.yaml"]
        if image := os.environ.get("LAB_IMAGE"):
            Path("compose.lab.json").write_text(json.dumps({"services": {name: {"image": image} for name in ("web", "migrate")}}), encoding="utf-8")
            files += ["-f", "compose.lab.json"]
            self.addCleanup(Path("compose.lab.json").unlink)

        def compose(*arguments, ok=True, **change):
            result = subprocess.run(["docker", "compose", *files, *arguments], env={**environment, **change}, capture_output=True, text=True)
            self.assertEqual(result.returncode == 0, ok, result.stderr[-1500:])
            return result.stdout

        def ask(path, data=None):
            request = urllib.request.Request(f"http://127.0.0.1:{port}{path}", None if data is None else json.dumps(data).encode(), {"Content-Type": "application/json"})
            for _ in range(100):
                try:
                    return json.load(urllib.request.urlopen(request, timeout=5))
                except urllib.error.HTTPError:
                    raise
                except OSError:
                    time.sleep(0.1)
            self.fail("the app does not answer")

        compose("config", ok=False, DB_PASSWORD="")
        self.addCleanup(compose, "down", "-v")
        start = ["up", "-d", "--no-build"] if image else ["up", "-d", "--build"]
        compose(*start)
        ask("/teas", {"name": "Oolong"})
        compose("down")
        compose(*start)
        self.assertEqual(ask("/teas"), ["Oolong"])
