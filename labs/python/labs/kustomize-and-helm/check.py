import copy
import os
import shlex
import shutil
import subprocess
import unittest
from pathlib import Path

import merge as m
from support import kube

KUBECTL = os.environ.get("LAB_KUBECTL", "kubectl")
# For example: LAB_HELM="docker run --rm -v {here}:/work -w /work alpine/helm"
HELM = os.environ.get("LAB_HELM", "helm")


class KustomizeAndHelm(unittest.TestCase):
    def test_merge_maps(self):
        """1. merge: maps, null and other values"""
        base = {"a": 1, "b": {"c": 2, "d": 3}, "e": [1, 2]}
        before = copy.deepcopy(base)
        self.assertEqual(m.merge(base, {"a": 9, "b": {"c": None, "x": 4}, "e": [3], "f": {"g": None, "h": 1}}), {"a": 9, "b": {"d": 3, "x": 4}, "e": [3], "f": {"h": 1}})
        self.assertEqual(base, before, "the base must stay unchanged")

    def test_merge_lists(self):
        """1. merge: lists with names"""
        base = {"containers": [{"name": "web", "image": "tea", "env": [{"name": "A", "value": "1"}, {"name": "B", "value": "2"}]}, {"name": "old"}]}
        patch = {"containers": [{"name": "web", "env": [{"name": "B", "value": "3"}, {"name": "C", "value": "4"}]}, {"name": "old", "$patch": "delete"}, {"name": "extra", "image": "x"}]}
        self.assertEqual(m.merge(base, patch), {"containers": [{"name": "web", "image": "tea", "env": [{"name": "A", "value": "1"}, {"name": "B", "value": "3"}, {"name": "C", "value": "4"}]}, {"name": "extra", "image": "x"}]})

    def test_files(self):
        """2. to 4. The base knows nothing about its overlays"""
        base = Path("k8s/base")
        text = "".join(path.read_text(encoding="utf-8") for path in base.glob("*.yaml"))
        for word in ("tea-test", "production", "replicas"):
            self.assertNotIn(word, text)
        for overlay in ("test", "production"):
            found = kube.load(f"k8s/overlays/{overlay}/kustomization.yaml")[0]
            self.assertIn("../../base", found["resources"])
            self.assertFalse([p for p in Path(f"k8s/overlays/{overlay}").glob("*.yaml") if "containerPort" in p.read_text(encoding="utf-8")], "name only the differences")

    def build(self, overlay):
        result = subprocess.run([KUBECTL, "kustomize", f"k8s/overlays/{overlay}"], capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr)
        documents = kube.parse(result.stdout)
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        return documents

    @unittest.skipUnless(shutil.which(KUBECTL), "install kubectl to build the overlays")
    def test_overlays(self):
        """3. and 4. The finished files of both overlays"""
        for overlay, namespace, copies, image, memory, greeting, budgets in (("test", "tea-test", 1, "tea:1.1.0", "128Mi", "Test", 0), ("production", "tea", 3, "tea:1.0.0", "256Mi", None, 1)):
            documents = self.build(overlay)
            tea = kube.find(documents, "Deployment")
            web = kube.container(tea)
            self.assertEqual({d["metadata"].get("namespace") for d in documents}, {namespace})
            self.assertEqual((tea["spec"]["replicas"], web["image"], web["resources"]["limits"]["memory"], web["resources"]["requests"]["memory"]), (copies, image, memory, memory), overlay)
            settings = kube.find(documents, "ConfigMap")
            self.assertRegex(settings["metadata"]["name"], r"^tea-\w{8,}$", "use a configMapGenerator")
            self.assertEqual(settings["data"]["GREETING"], greeting or settings["data"]["GREETING"])
            self.assertEqual(len([d for d in documents if d["kind"] == "PodDisruptionBudget"]), budgets)

    def template(self, *values, ok=True):
        command = [part.replace("{here}", str(Path.cwd())) for part in shlex.split(HELM)]
        result = subprocess.run([*command, "template", "shop", "chart", *[part for value in values for part in ("--set", value)]], capture_output=True, text=True)
        self.assertEqual(result.returncode == 0, ok, result.stderr)
        return kube.parse(result.stdout) if ok else result.stderr

    @unittest.skipUnless(shutil.which(shlex.split(HELM)[0]), "install helm to build the chart")
    def test_chart(self):
        """5. and 6. The chart: names from the release, values, rules and a checksum"""
        documents = self.template()
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        app = kube.find(documents, "Deployment")
        self.assertEqual((app["metadata"]["name"], kube.container(app)["image"], app["spec"]["replicas"]), ("shop", "tea:1.0.0", 1))
        changed = self.template("replicas=3", "image.tag=1.1.0", 'greeting=He said: "tea"', "resources=null")
        other = kube.find(changed, "Deployment")
        self.assertEqual((other["spec"]["replicas"], kube.container(other)["image"], kube.container(other).get("resources")), (3, "tea:1.1.0", None))
        self.assertEqual(kube.find(changed, "ConfigMap")["data"]["GREETING"], 'He said: "tea"')
        first, second = (kube.pod(d)["metadata"].get("annotations") for d in (app, kube.find(self.template("greeting=Changed"), "Deployment")))
        self.assertTrue(first and first != second, "a changed setting must change the pod template")
        for wrong in ("replicas=many", "replicas=0", "image.repository=", "colour=red"):
            self.template(wrong, ok=False)
