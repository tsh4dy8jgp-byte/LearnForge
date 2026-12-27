import json
import unittest

import scaling as s
from support import cluster, kube

FILES = ("app.yaml", "scaler.yaml", "budget.yaml")
CLIENT = """
import collections, json, signal, time, urllib.request
count, go = collections.Counter(), [True]
signal.signal(signal.SIGTERM, lambda *_: go.clear())
print("ready", flush=True)
end = time.monotonic() + 90
while go and time.monotonic() < end:
    try:
        count[str(urllib.request.urlopen("http://tea/", timeout=5).status)] += 1
    except Exception as error:
        count[type(error).__name__] += 1
    time.sleep(0.01)
print(json.dumps(count), flush=True)
"""


class HealthAndScaling(unittest.TestCase):
    def documents(self):
        documents = kube.load(*FILES)
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        return documents

    def test_desired(self):
        """1. desired"""
        cases = {(4, 90, 60): 6, (4, 65, 60): 4, (4, 55, 60): 4, (4, 67, 60): 5, (4, 20, 60): 2, (8, 90, 60): 10, (2, 1, 60): 1}
        self.assertEqual({case: s.desired(*case) for case in cases}, cases)
        self.assertEqual((s.desired(4, 10, 60, least=3), s.desired(4, 900, 60, most=6), s.desired(1, 60, 60, least=2)), (3, 6, 2))

    def test_qos(self):
        """2. qos"""
        both = {"cpu": "1", "memory": "64Mi"}
        cases = [({}, "BestEffort"), ({"requests": both, "limits": both}, "Guaranteed"), ({"limits": both}, "Guaranteed"), ({"requests": both}, "Burstable"), ({"limits": {"memory": "64Mi"}}, "Burstable"), ({"requests": {**both, "cpu": "500m"}, "limits": both}, "Burstable")]
        self.assertEqual([s.qos(resources) for resources, _ in cases], [name for _, name in cases])

    def test_schedule(self):
        """3. schedule"""
        nodes = {"a": (2, 4), "b": (3, 2)}
        self.assertEqual(s.schedule({"p1": (1, 1), "p2": (1, 1), "p3": (1, 1), "p4": (1, 1), "p5": (1, 1), "p6": (1, 1)}, nodes), {"p1": "b", "p2": "a", "p3": "b", "p4": "a", "p5": None, "p6": None})
        self.assertEqual(s.schedule({"large": (4, 1), "memory": (0.5, 3), "small": (0.5, 0.5)}, nodes), {"large": None, "memory": "a", "small": "b"})

    def test_restart(self):
        """4. restart_after"""
        self.assertEqual([s.restart_after({}), s.restart_after({"periodSeconds": 5, "timeoutSeconds": 3, "failureThreshold": 2})], [31, 13])

    def test_probes(self):
        """5. Three probes, and liveness does not ask the database"""
        web = kube.container(kube.find(self.documents(), "Deployment", "tea"))
        for probe, path in (("startupProbe", "/health/live"), ("readinessProbe", "/health/ready"), ("livenessProbe", "/health/live")):
            self.assertEqual(web.get(probe, {}).get("httpGet", {}).get("path"), path, probe)
        start = web["startupProbe"]
        self.assertGreaterEqual(start.get("periodSeconds", 10) * start.get("failureThreshold", 3), 20, "give the app at least 20 seconds for its start")
        self.assertTrue(20 <= s.restart_after(web["livenessProbe"]) <= 90, "neither nervous nor sleepy")

    def test_resources(self):
        """5. Requests and limits, the end, and spreading"""
        spec = kube.pod(kube.find(self.documents(), "Deployment", "tea"))["spec"]
        web = spec["containers"][0]
        requests, limits = web["resources"]["requests"], web["resources"].get("limits", {})
        self.assertEqual(kube.quantity(requests["memory"]), kube.quantity(limits["memory"]), "request and limit for memory")
        self.assertTrue(kube.quantity("20m") <= kube.quantity(requests["cpu"]) <= 1)
        pause = web.get("lifecycle", {}).get("preStop", {}).get("sleep", {}).get("seconds", 0)
        self.assertGreaterEqual(pause, 3, "lifecycle.preStop.sleep")
        self.assertGreater(spec.get("terminationGracePeriodSeconds", 30), pause + 30, "preStop and the 30 seconds of gunicorn must fit")
        self.assertIn("kubernetes.io/hostname", [rule["topologyKey"] for rule in spec.get("topologySpreadConstraints", [])])

    def test_scaler(self):
        """6. The autoscaler decides alone about the number"""
        documents = self.documents()
        spec = kube.find(documents, "HorizontalPodAutoscaler")["spec"]
        metric = spec["metrics"][0]["resource"]
        self.assertEqual((spec["minReplicas"], spec["maxReplicas"], metric["name"], metric["target"]["averageUtilization"]), (2, 6, "cpu", 70))
        self.assertNotIn("replicas", kube.find(documents, "Deployment", "tea")["spec"], "each apply would set the number back")

    def test_budget(self):
        """7. The budget lets one pod go"""
        self.assertEqual(kube.find(self.documents(), "PodDisruptionBudget")["spec"].get("maxUnavailable"), 1)

    @cluster.needed
    def test_cluster(self):
        """8. On the cluster: two updates under load without a lost request"""
        here = cluster.Cluster(self)
        here.apply(*FILES)
        here.until(lambda: here.get("deployment", "tea")["status"].get("readyReplicas") == 2, message="the autoscaler has not raised the number to 2")
        here.apply([{"apiVersion": "v1", "kind": "Pod", "metadata": {"name": "client"}, "spec": {"restartPolicy": "Never", "containers": [{"name": "client", "image": "tea:1.0.0", "command": ["python", "-c", CLIENT]}]}}])
        here.wait("pod/client", "condition=Ready")
        for _ in range(2):
            here.kubectl("rollout", "restart", "deployment/tea")
            here.rollout("deployment/tea")
        here.until(lambda: len(here.get("pods", selector="app=tea")) == 2, message="old pods do not end")
        here.kubectl("exec", "client", "--", "python", "-c", "import os, signal; os.kill(1, signal.SIGTERM)")
        here.wait("pod/client", "jsonpath={.status.phase}=Succeeded")
        count = json.loads(here.kubectl("logs", "client").splitlines()[-1])
        self.assertGreater(count.pop("200"), 300)
        self.assertEqual(count, {}, "requests were lost")
