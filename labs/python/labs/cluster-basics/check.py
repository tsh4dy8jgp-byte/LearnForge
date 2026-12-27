import unittest

import controller as c
from support import cluster, kube


class ClusterBasics(unittest.TestCase):
    def test_reconcile(self):
        """1. reconcile"""
        pods = [c.Pod("a", "1"), c.Pod("b", "1", ready=False), c.Pod("c", "1"), c.Pod("d", "1")]
        self.assertEqual([c.reconcile(n, pods) for n in (6, 4, 3, 2, 0)], [(2, []), (0, []), (0, ["b"]), (0, ["b", "d"]), (0, ["b", "d", "c", "a"])])
        self.assertEqual(c.reconcile(2, []), (2, []))

    def test_limits(self):
        """2. limits: numbers, percentages, rounding"""
        cases = {(10, "25%", "25%"): (13, 8), (3, 1, 0): (4, 3), (4, "25%", "25%"): (5, 3), (3, 0, "25%"): (3, 2), (1, "25%", "25%"): (2, 1), (2, 0, 5): (2, 0), (3, "100%", 0): (6, 3)}
        self.assertEqual({case: c.limits(*case) for case in cases}, cases)

    def test_step(self):
        """3. rolling_step: one step within the limits"""
        old = [c.Pod(f"o{n}", "1") for n in range(3)]
        self.assertEqual(c.rolling_step(3, "2", old, 4, 3), (1, []))
        self.assertEqual(c.rolling_step(3, "2", [*old, c.Pod("n", "2", False)], 4, 3), (0, []))
        self.assertEqual(c.rolling_step(3, "2", [*old, c.Pod("n", "2")], 4, 3), (0, ["o0"]))
        self.assertEqual(c.rolling_step(3, "2", old, 3, 2), (0, ["o0"]))
        self.assertEqual(c.rolling_step(3, "2", [c.Pod("bad", "1", False), *old[:2]], 3, 2), (0, ["bad"]))
        self.assertEqual(c.rolling_step(2, "2", [c.Pod("a", "2"), c.Pod("b", "2")], 3, 2), (0, []))

    def test_rollout(self):
        """4. rollout: ends well, stays within the limits, and stops at a bad version"""
        for replicas, surge, unavailable in ((3, 1, 0), (10, "25%", "25%"), (4, 0, 1), (5, "100%", 0)):
            most, fewest = c.limits(replicas, surge, unavailable)
            pods, history = c.rollout(replicas, "2", [c.Pod(f"o{n}", "1") for n in range(replicas)], most, fewest, lambda version: True)
            self.assertEqual([(pod.version, pod.ready) for pod in pods], [("2", True)] * replicas)
            self.assertTrue(all(total <= most and ready >= fewest for total, ready in history), (most, fewest, history))
        pods, history = c.rollout(3, "bad", [c.Pod(f"o{n}", "1") for n in range(3)], 4, 3, lambda version: False)
        self.assertEqual((sum(pod.ready for pod in pods), len(pods), len(history)), (3, 4, 1), "visitors must not notice a version that never gets ready")

    def test_deployment(self):
        """5. deployment.yaml"""
        documents = kube.load("deployment.yaml")
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        tea = kube.find(documents, "Deployment", "tea")
        web = kube.container(tea)
        self.assertEqual((tea["spec"]["replicas"], web["image"], web["ports"][0]["containerPort"], web["ports"][0].get("name")), (3, "tea:1.0.0", 8000, "http"))
        strategy = tea["spec"].get("strategy", {}).get("rollingUpdate", {})
        most, fewest = c.limits(3, strategy.get("maxSurge", "25%"), strategy.get("maxUnavailable", "25%"))
        self.assertTrue(fewest >= 3 and most > 3, "during an update three pods must stay ready")
        self.assertIn("readinessProbe", web, "without a probe a pod counts as ready as soon as it has started")

    def test_job(self):
        """6. job.yaml"""
        documents = kube.load("job.yaml")
        self.assertEqual(kube.problems(documents), [])
        job = kube.find(documents, "Job")
        command = kube.container(job).get("command", []) + kube.container(job).get("args", [])
        self.assertEqual(command[-1:], ["init-db"])
        self.assertIn(kube.pod(job)["spec"].get("restartPolicy"), ("Never", "OnFailure"))
        self.assertEqual((job["spec"].get("backoffLimit"), job["spec"].get("ttlSecondsAfterFinished")), (2, 3600), "three tries are the first one and two more")

    @cluster.needed
    def test_cluster(self):
        """7. On the cluster: update, a version that does not exist, and back"""
        here = cluster.Cluster(self)
        here.apply("deployment.yaml", "job.yaml")
        here.rollout("deployment/tea")
        here.wait("job/tea-init", "condition=complete")
        here.kubectl("set", "image", "deployment/tea", "web=tea:1.1.0")
        here.rollout("deployment/tea")
        self.assertIn('"version":"1.1.0"', here.ask("deployment/tea", "http://127.0.0.1:8000/")[1].replace(" ", ""))
        here.kubectl("set", "image", "deployment/tea", "web=tea:9.9.9")
        here.until(lambda: any(s.get("state", {}).get("waiting", {}).get("reason") in ("ErrImagePull", "ImagePullBackOff") for pod in here.get("pods") for s in pod["status"].get("containerStatuses", [])), message="no pod has shown ErrImagePull")
        self.assertEqual(here.get("deployment", "tea")["status"]["availableReplicas"], 3)
        here.kubectl("rollout", "undo", "deployment/tea")
        here.rollout("deployment/tea")
