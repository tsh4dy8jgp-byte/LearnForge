"""Runs a lab on a real cluster, in a namespace of its own that disappears at the end.

LAB_CLUSTER=1 uses the present context of kubectl, but only if it is a local cluster (kind-..., minikube, docker-desktop,
rancher-desktop, k3d-..., orbstack). To use any other cluster, write the name of its context into LAB_CLUSTER.
"""

import json
import os
import subprocess
import time
import unittest
import uuid
from pathlib import Path

import yaml

KUBECTL = os.environ.get("LAB_KUBECTL", "kubectl")
LOCAL = ("kind-", "k3d-", "minikube", "docker-desktop", "rancher-desktop", "orbstack")
wanted = os.environ.get("LAB_CLUSTER")
needed = unittest.skipUnless(wanted, "set LAB_CLUSTER=1 to run this step on your cluster")


def context():
    if wanted != "1":
        return wanted
    name = subprocess.run([KUBECTL, "config", "current-context"], capture_output=True, text=True, check=True).stdout.strip()
    if not name.startswith(LOCAL):
        raise AssertionError(f"{name} does not look like a cluster on your own computer. Set LAB_CLUSTER={name} if you really mean it.")
    return name


class Cluster:
    """cluster = Cluster(test) creates a namespace and removes it after the test."""

    def __init__(self, test, labels=None):
        self.test, self.context, self.namespace = test, context(), f"lab-{uuid.uuid4().hex[:8]}"
        self.kubectl("create", "namespace", self.namespace)
        test.addCleanup(self.kubectl, "delete", "namespace", self.namespace, "--wait=false", ok=None)
        if labels:
            self.kubectl("label", "namespace", self.namespace, *[f"{key}={value}" for key, value in labels.items()])

    def kubectl(self, *arguments, ok=True, stdin=None, timeout=180):
        """Run kubectl in the namespace and return its output. ok=False expects an error, ok=None accepts both."""
        result = subprocess.run([KUBECTL, "--context", self.context, "--namespace", self.namespace, *arguments], input=stdin, capture_output=True, text=True, timeout=timeout)
        if ok is not None:
            self.test.assertEqual(result.returncode == 0, ok, f"kubectl {' '.join(arguments)}\n{result.stdout}{result.stderr}"[-1800:])
        return result.stdout + (result.stderr if ok is False else "")

    def apply(self, *sources, ok=True):
        """Apply files, folders or lists of documents."""
        output = ""
        for source in sources:
            text = "---\n".join(yaml.safe_dump(d) for d in source) if isinstance(source, list) else None
            output += self.kubectl("apply", "-f", "-" if text else str(Path(source)), stdin=text, ok=ok)
        return output

    def get(self, kind, name=None, selector=None):
        found = json.loads(self.kubectl("get", kind, *([name] if name else []), *(["-l", selector] if selector else []), "-o", "json"))
        return found if name else found["items"]

    def rollout(self, *names, seconds=120):
        for name in names:
            self.kubectl("rollout", "status", name, f"--timeout={seconds}s", timeout=seconds + 10)

    def wait(self, target, condition, seconds=120):
        self.kubectl("wait", target, f"--for={condition}", f"--timeout={seconds}s", timeout=seconds + 10)

    def until(self, question, seconds=60, message="this did not happen in time"):
        """Ask again until the answer is true, and return it."""
        limit = time.monotonic() + seconds
        while time.monotonic() < limit:
            if answer := question():
                return answer
            time.sleep(1)
        self.test.fail(message)

    def python(self, target, code):
        """Run Python in a container and return what it prints."""
        return self.kubectl("exec", target, "--", "python", "-c", code).strip()

    def ask(self, target, url):
        """(status, text) of a GET request from within the cluster. Status 0 means no connection."""
        code = f"import urllib.request, urllib.error\ntry:\n    r = urllib.request.urlopen({url!r}, timeout=3)\nexcept urllib.error.HTTPError as e:\n    r = e\nexcept OSError as e:\n    print(0, e)\n    raise SystemExit\nprint(r.status, r.read().decode())"
        status, _, text = self.python(target, code).partition(" ")
        return int(status), text
