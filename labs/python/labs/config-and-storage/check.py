import json
import re
import unittest

import checksum as c
from support import cluster, kube

FILES = ("config.yaml", "secrets.example.yaml", "database.yaml", "migrate.yaml", "app.yaml", "backup.yaml")


class ConfigAndStorage(unittest.TestCase):
    def documents(self):
        documents = kube.load(*FILES)
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        return documents

    def test_config(self):
        """1. The ConfigMap"""
        documents = kube.load("config.yaml")
        self.assertEqual(kube.problems(documents), [])
        self.assertLessEqual({"GREETING", "WEB_CONCURRENCY"}, set(kube.find(documents, "ConfigMap", "tea")["data"]))

    def test_secrets(self):
        """2. The Secrets are examples without a real password"""
        documents = kube.load("secrets.example.yaml")
        self.assertEqual(kube.problems(documents), [])
        db, tea = kube.find(documents, "Secret", "db")["stringData"], kube.find(documents, "Secret", "tea-db")["stringData"]
        self.assertRegex(db["POSTGRES_PASSWORD"], r"(?i)change|example|replace|not-real")
        self.assertEqual(tea["url"], f"postgresql+psycopg://{db['POSTGRES_USER']}:{db['POSTGRES_PASSWORD']}@db/{db['POSTGRES_DB']}")
        others = "".join(open(name, encoding="utf-8").read() for name in FILES if not name.startswith("secrets"))
        self.assertNotIn(db["POSTGRES_PASSWORD"], others)

    def test_database(self):
        """3. The database: fixed name, storage at the right place, probes"""
        documents = self.documents()
        service, db = kube.find(documents, "Service", "db"), kube.find(documents, "StatefulSet", "db")
        self.assertEqual((service["spec"].get("clusterIP"), db["spec"]["serviceName"], db["spec"].get("replicas", 1)), ("None", "db", 1))
        postgres = kube.container(db)
        self.assertRegex(postgres["image"], r"^postgres:18")
        claim = db["spec"]["volumeClaimTemplates"][0]
        self.assertEqual([m["mountPath"] for m in postgres["volumeMounts"] if m["name"] == claim["metadata"]["name"]], ["/var/lib/postgresql"])
        self.assertGreaterEqual(kube.quantity(claim["spec"]["resources"]["requests"]["storage"]), kube.quantity("1Gi"))
        self.assertIn("pg_isready", str(postgres.get("readinessProbe")))

    def test_migrate(self):
        """4. The migration uses the image of the app"""
        documents = self.documents()
        job = kube.container(kube.find(documents, "Job"))
        self.assertEqual(job["image"], kube.container(kube.find(documents, "Deployment", "tea"))["image"])
        self.assertEqual((job.get("command", []) + job.get("args", []))[-1], "init-db")
        self.assertEqual(kube.environment(kube.find(documents, "Job"))["DATABASE_URL"], {"secretKeyRef": {"name": "tea-db", "key": "url"}})

    def test_app(self):
        """5. The app gets settings and the address of the database"""
        documents = self.documents()
        tea = kube.find(documents, "Deployment", "tea")
        self.assertEqual(kube.environment(tea)["DATABASE_URL"], {"secretKeyRef": {"name": "tea-db", "key": "url"}})
        self.assertIn({"configMapRef": {"name": "tea"}}, kube.container(tea).get("envFrom", []))
        kube.find(documents, "Service", "tea")

    def test_backup(self):
        """6. The backup: each night, one at a time, into a volume of its own"""
        documents = self.documents()
        backup = kube.find(documents, "CronJob")
        minute, hour, *rest = backup["spec"]["schedule"].split()
        self.assertTrue(minute.isdecimal() and hour.isdecimal() and rest == ["*", "*", "*"], "once each night")
        self.assertEqual(backup["spec"].get("concurrencyPolicy"), "Forbid")
        self.assertIn("pg_dump", str(kube.container(backup)))
        claims = [volume["persistentVolumeClaim"]["claimName"] for volume in kube.pod(backup)["spec"].get("volumes", []) if "persistentVolumeClaim" in volume]
        self.assertEqual(len(claims), 1, "write into a claim, not into the pod")
        kube.find(documents, "PersistentVolumeClaim", claims[0])

    def test_checksum(self):
        """7. checksum follows the settings, and app.yaml holds the present value"""
        def config(name, **data):
            return {"kind": "ConfigMap", "metadata": {"name": name}, "data": data}
        first = c.checksum([config("a", x="1", y="2"), config("b")])
        self.assertRegex(first, r"^[0-9a-f]{16}$")
        self.assertEqual(first, c.checksum([{"kind": "Secret", "metadata": {"name": "s"}}, config("b"), config("a", y="2", x="1")]))
        self.assertEqual(len({first, c.checksum([config("a", x="1", y="3"), config("b")]), c.checksum([config("a", x="1", y="2")])}), 3)
        annotations = kube.pod(kube.find(kube.load("app.yaml"), "Deployment", "tea"))["metadata"].get("annotations", {})
        self.assertEqual(annotations.get(c.ANNOTATION), c.checksum(kube.load("config.yaml")), "run python checksum.py config.yaml app.yaml")

    @cluster.needed
    def test_cluster(self):
        """8. On the cluster: the tea survives a new database pod, and the backup contains it"""
        here = cluster.Cluster(self)
        here.apply(*FILES)
        here.wait("job/tea-migrate", "condition=complete")
        here.rollout("statefulset/db", "deployment/tea")
        add = "import json, urllib.request; print(urllib.request.urlopen(urllib.request.Request('http://tea/teas', json.dumps({'name': 'Oolong'}).encode(), {'Content-Type': 'application/json'})).status)"
        self.assertEqual(here.python("deployment/tea", add), "201")
        self.assertIn("Welcome", here.ask("deployment/tea", "http://tea/")[1])
        before = here.get("pod", "db-0")["metadata"]["uid"]
        here.kubectl("delete", "pod", "db-0")
        here.until(lambda: here.get("pod", "db-0")["metadata"]["uid"] != before)
        here.rollout("statefulset/db")
        here.until(lambda: here.ask("deployment/tea", "http://127.0.0.1:8000/health/ready")[0] == 200)
        self.assertEqual(json.loads(here.ask("deployment/tea", "http://127.0.0.1:8000/teas")[1]), ["Oolong"])
        here.kubectl("create", "job", "now", "--from=cronjob/db-backup")
        here.wait("job/now", "condition=complete")
        self.assertRegex(here.kubectl("logs", "job/now"), re.compile(r"tea-\d{8}-\d{6}\.dump$", re.MULTILINE))
