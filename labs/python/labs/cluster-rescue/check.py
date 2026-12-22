import json
import signal
import time
import unittest
from pathlib import Path

import diagnose as d
from support import cluster, kube

BROKEN = Path(__file__).parent / "starter/cases"
CASES = ["1-prices", "2-orders", "3-report", "4-customers", "5-search", "6-blog", "7-stock", "8-mail", "9-invoices"]
REASONS = {"prices": "image", "orders": "crash", "report": "memory", "customers": "config", "search": "scheduling", "blog": "stopped", "stock": "ok", "mail": "ok", "invoices": "not ready"}


def pod(state=None, last=None, ready=False, restarts=0, scheduled="True"):
    container = {"name": "web", "ready": ready, "restartCount": restarts, "state": state or {"running": {}}, "lastState": last or {}}
    return {"status": {"conditions": [{"type": "PodScheduled", "status": scheduled}], **({"containerStatuses": [container]} if scheduled == "True" else {})}}


def ended(code, reason="Error"):
    return {"terminated": {"exitCode": code, "reason": reason}}


class ClusterRescue(unittest.TestCase):
    def test_explain(self):
        """1. explain"""
        if not hasattr(signal, "SIGKILL"):
            self.skipTest("Python on Windows does not know these signals. Use WSL")
        self.assertEqual([d.explain(code) for code in (0, 1, 3, 126, 127, 137, 139, 143)], ["finished", "error", "error", "not executable", "command not found", "SIGKILL", "SIGSEGV", "SIGTERM"])

    def test_reason(self):
        """2. reason"""
        def waiting(reason):
            return {"waiting": {"reason": reason}}
        cases = [("ok", pod(ready=True)), ("not ready", pod()), ("scheduling", pod(scheduled="False")), ("image", pod(waiting("ImagePullBackOff"))), ("config", pod(waiting("CreateContainerConfigError"))), ("starting", pod(waiting("ContainerCreating"))),
                 ("memory", pod(waiting("CrashLoopBackOff"), ended(137, "OOMKilled"), restarts=2)), ("memory", pod(ended(137, "OOMKilled"))), ("crash", pod(waiting("CrashLoopBackOff"), ended(1), restarts=3)), ("crash", pod(None, ended(3), True, 1)),
                 ("stopped", pod(None, ended(0, "Completed"), True, 4)), ("stopped", pod(waiting("CrashLoopBackOff"), ended(143), restarts=5)), ("starting", {"status": {}})]
        for expected, example in cases:
            self.assertEqual(d.reason(example), expected, json.dumps(example))

    def test_follow(self):
        """3. follow"""
        def service(**port):
            return {"spec": {"selector": {"app": "a"}, "ports": [{"port": 80, **port}]}}
        good = {"labels": {"app": "a", "x": "y"}, "ready": True, "ports": {"http": 8000}}
        cases = [(service(targetPort="http"), [good], "ok"), (service(targetPort=8000), [good], "ok"), (service(), [good], "port"), (service(targetPort="web"), [good], "port"), (service(targetPort="http"), [{**good, "ready": False}], "not ready"), (service(), [{**good, "labels": {"app": "b"}}], "selector"), (service(), [], "selector")]
        self.assertEqual([d.follow(s, pods) for s, pods, _ in cases], [expected for *_, expected in cases])

    def differences(self, name):
        """Lines that differ from the broken file, without comments."""
        def lines(path):
            return [line.rstrip() for line in path.read_text(encoding="utf-8").splitlines() if line.strip() and not line.strip().startswith("#")]
        old, new = lines(BROKEN / f"{name}.yaml"), lines(Path("cases") / f"{name}.yaml")
        return [line for line in old if line not in new], [line for line in new if line not in old]

    def test_files(self):
        """5. All nine files are repaired, each with a small change"""
        for name in CASES:
            with self.subTest(name):
                documents = kube.load(f"cases/{name}.yaml")
                self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
                gone, _ = self.differences(name)
                self.assertTrue(gone, "nothing has changed yet")
                self.assertLessEqual(len(gone), 3, "one fault needs one small change")
                app = kube.find(documents, "Deployment", name.split("-")[1])
                web = kube.container(app)
                self.assertGreaterEqual(app["spec"].get("replicas", 1), 1)
                self.assertIn(web["image"], ("tea:1.0.0", "tea:1.1.0"))
                broken = kube.container(kube.find(kube.load(str(BROKEN / f"{name}.yaml")), "Deployment", app["metadata"]["name"]))
                self.assertEqual({"readinessProbe", "livenessProbe", "resources", "command"} & set(broken), {"readinessProbe", "livenessProbe", "resources", "command"} & set(web), "repair it, do not remove it")

    def test_values(self):
        """5. The values that no tool can check"""
        def web(name):
            return kube.container(kube.find(kube.load(f"cases/{name}.yaml"), "Deployment", name.split("-")[1]))
        self.assertEqual(web("2-orders")["command"][-1], "tea:create_app()")
        limit = kube.quantity(web("3-report")["resources"]["limits"]["memory"])
        self.assertTrue(kube.quantity("170Mi") <= limit <= kube.quantity("1Gi"), "the report needs 150 MB and Python itself, but not a whole node")
        self.assertLessEqual(kube.quantity(web("5-search")["resources"]["requests"]["cpu"]), 1)
        self.assertIn(web("6-blog")["livenessProbe"]["httpGet"]["port"], ("http", 8000))
        self.assertIn("@invoices-db/", web("9-invoices")["env"][0]["value"])

    @cluster.needed
    def test_broken(self):
        """4. On the cluster: your diagnose.py names the causes of the broken versions"""
        here, found = cluster.Cluster(self), {}
        here.apply(BROKEN)

        def compare():
            for name in REASONS:
                pods = here.get("pods", selector=f"app={name}")
                found[name] = d.reason(pods[0]) if pods else "no pod"
            return found == REASONS
        try:
            here.until(compare, 60)
        except AssertionError:
            self.assertEqual(found, REASONS)

    @cluster.needed
    def test_repaired(self):
        """6. On the cluster: all nine applications work"""
        here = cluster.Cluster(self)
        here.apply("cases")
        here.rollout(*[f"deployment/{name}" for name in REASONS])
        self.assertEqual([here.ask("deployment/prices", f"http://{name}/health/live")[0] for name in ("stock", "mail")], [200, 200])

        def restarts():
            return here.get("pods", selector="app=blog")[0]["status"]["containerStatuses"][0]["restartCount"]
        before = restarts()
        time.sleep(15)
        self.assertEqual(restarts(), before, "blog is still started again and again")
