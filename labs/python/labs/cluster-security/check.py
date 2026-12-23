import unittest

import audit as a
from support import cluster, kube

GOOD = {"allowPrivilegeEscalation": False, "capabilities": {"drop": ["ALL"]}, "runAsNonRoot": True, "seccompProfile": {"type": "RuntimeDefault"}}
SECRETS = [{"apiVersion": "v1", "kind": "Secret", "metadata": {"name": name}, "stringData": data} for name, data in (("db", {"POSTGRES_USER": "tea", "POSTGRES_DB": "tea", "POSTGRES_PASSWORD": "only-for-this-test"}), ("tea-db", {"url": "postgresql+psycopg://tea:only-for-this-test@db/tea"}))]


def pod(security=GOOD, common=None, **spec):
    return {"spec": {"securityContext": common or {}, "containers": [{"name": "web", "securityContext": security}], **spec}}


def place(namespace, app, **labels):
    return {"namespace": namespace, "namespaceLabels": {"kubernetes.io/metadata.name": namespace, **labels}, "labels": {"app": app}}


class ClusterSecurity(unittest.TestCase):
    def test_audit_containers(self):
        """1. audit: containers"""
        self.assertEqual(a.audit(pod()), [])
        self.assertEqual(a.audit(pod({})), ["web: allowPrivilegeEscalation", "web: capabilities", "web: runAsNonRoot", "web: seccompProfile"])
        cases = {"web: privileged": {"privileged": True}, "web: runAsUser 0": {"runAsUser": 0}, "web: capabilities": {"capabilities": {"drop": ["ALL"], "add": ["SYS_ADMIN"]}}, "web: seccompProfile": {"seccompProfile": {"type": "Unconfined"}}}
        for expected, change in cases.items():
            self.assertEqual(a.audit(pod({**GOOD, **change})), [expected])
        self.assertEqual(a.audit(pod({**GOOD, "capabilities": {"drop": ["ALL"], "add": ["NET_BIND_SERVICE"]}})), [])

    def test_audit_pod(self):
        """1. audit: the pod, init containers, and which value wins"""
        some = {key: value for key, value in GOOD.items() if key not in ("runAsNonRoot", "seccompProfile")}
        common = {"runAsNonRoot": True, "seccompProfile": {"type": "RuntimeDefault"}}
        self.assertEqual(a.audit(pod(some, common)), [])
        self.assertEqual(a.audit(pod({**some, "runAsNonRoot": False}, common)), ["web: runAsNonRoot"])
        bad = pod(hostNetwork=True, hostPID=False, volumes=[{"name": "disk", "hostPath": {"path": "/"}}, {"name": "tmp", "emptyDir": {}}], initContainers=[{"name": "init", "securityContext": {**GOOD, "privileged": True}, "ports": [{"containerPort": 80, "hostPort": 80}]}])
        self.assertEqual(a.audit(bad), ["hostNetwork", "init: hostPort", "init: privileged", "volume disk"])

    def workload(self, file, kind, name):
        documents = kube.load(file)
        self.assertEqual(kube.problems(documents), [])
        found = kube.find(documents, kind, name)
        self.assertEqual(a.audit(kube.pod(found)), [])
        self.assertIs(kube.pod(found)["spec"].get("automountServiceAccountToken"), False)
        self.assertIs(kube.container(found)["securityContext"].get("readOnlyRootFilesystem"), True)
        return {mount["mountPath"].rstrip("/") for mount in kube.container(found).get("volumeMounts", [])}

    def test_app(self):
        """2. The app with few rights"""
        self.assertIn("/tmp", self.workload("app.yaml", "Deployment", "tea"))

    def test_database(self):
        """3. The database with few rights"""
        self.assertLessEqual({"/var/lib/postgresql", "/var/run/postgresql", "/tmp"}, self.workload("database.yaml", "StatefulSet", "db"))

    def test_allowed(self):
        """5. allowed: rules for connections"""
        def policy(name, types, selector=None, namespace="shop", **rules):
            return {"metadata": {"name": name, "namespace": namespace}, "spec": {"podSelector": {"matchLabels": selector} if selector else {}, "policyTypes": types, **rules}}
        tea, db, other = place("shop", "tea"), place("shop", "db"), place("blog", "tea", team="shop")
        self.assertTrue(a.allowed([], other, db, 5432))
        deny = policy("deny", ["Ingress"])
        self.assertEqual([a.allowed([deny], *pair, 5432) for pair in ((tea, db), (other, db), (db, other))], [False, False, True])
        only_tea = policy("db", ["Ingress"], {"app": "db"}, ingress=[{"from": [{"podSelector": {"matchLabels": {"app": "tea"}}}], "ports": [{"port": 5432}]}])
        self.assertEqual([a.allowed([deny, only_tea], *case) for case in ((tea, db, 5432), (tea, db, 22), (other, db, 5432), (db, tea, 5432), (tea, db, 5432, "UDP"))], [True, False, False, False, False])
        both = policy("and", ["Ingress"], ingress=[{"from": [{"namespaceSelector": {"matchLabels": {"team": "shop"}}, "podSelector": {"matchLabels": {"app": "tea"}}}]}])
        either = policy("or", ["Ingress"], ingress=[{"from": [{"namespaceSelector": {"matchLabels": {"team": "shop"}}}, {"podSelector": {"matchLabels": {"app": "tea"}}}]}])
        stranger = place("blog", "cron", team="shop")
        self.assertEqual([[a.allowed([p], who, db, 1) for who in (other, stranger, tea)] for p in (both, either)], [[True, False, False], [True, True, True]])
        closed = policy("out", ["Egress"], {"app": "tea"}, egress=[])
        self.assertEqual((a.allowed([closed, only_tea], tea, db, 5432), a.allowed([closed], db, tea, 1)), (False, True), "both sides must allow it")
        self.assertTrue(a.allowed([deny, policy("open", ["Ingress"], ingress=[{}])], other, db, 1), "a rule that is empty allows everything")

    def test_network(self):
        """4. Your rules: what must work, and what must not"""
        policies = kube.load("network.yaml")
        self.assertEqual(kube.problems(policies), [])
        for p in policies:
            p["metadata"].setdefault("namespace", "shop")
        tea, db, stranger = place("shop", "tea"), place("shop", "db"), place("shop", "something")
        dns = {"namespace": "kube-system", "namespaceLabels": {"kubernetes.io/metadata.name": "kube-system"}, "labels": {"k8s-app": "kube-dns"}}
        visitor, blog = place("gateway", "envoy", visitors="true"), place("blog", "blog")
        for source, target, port, protocol, expected in ((visitor, tea, 8000, "TCP", True), (tea, db, 5432, "TCP", True), (tea, dns, 53, "UDP", True), (db, dns, 53, "TCP", True), (visitor, db, 5432, "TCP", False), (blog, tea, 8000, "TCP", False),
                                                         (stranger, db, 5432, "TCP", False), (stranger, tea, 8000, "TCP", False), (tea, blog, 80, "TCP", False), (db, tea, 8000, "TCP", False), (tea, dns, 6443, "TCP", False)):
            self.assertEqual(a.allowed(policies, source, target, port, protocol), expected, f"{source['namespace']}/{source['labels']} -> {target['namespace']}/{target['labels']}:{port}")

    def test_rbac(self):
        """6. The deployer may do its work and nothing more"""
        documents = kube.load("rbac.yaml")
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        rights = {(resource, verb) for rule in kube.find(documents, "Role")["rules"] for resource in rule["resources"] for verb in rule["verbs"]}
        self.assertLessEqual({("deployments", "get"), ("deployments", "patch"), ("pods", "list"), ("pods/log", "get")}, rights)
        self.assertFalse([r for r in rights if "*" in r or r[0] in ("secrets", "pods/exec", "roles", "rolebindings") or r in {("pods", "create"), ("pods", "patch"), ("deployments", "delete")}])

    def test_namespace(self):
        """7. The namespace enforces the standard"""
        documents = kube.load("namespace.yaml")
        self.assertEqual(kube.find(documents, "Namespace", "shop")["metadata"]["labels"].get("pod-security.kubernetes.io/enforce"), "restricted")

    @cluster.needed
    def test_cluster(self):
        """8. On the cluster: the app works, and every attack fails"""
        labels = {key: value for key, value in kube.load("namespace.yaml")[0]["metadata"]["labels"].items()}
        here = cluster.Cluster(self, labels)
        here.apply(SECRETS, "database.yaml", "app.yaml", "network.yaml", "rbac.yaml")
        here.rollout("statefulset/db", "deployment/tea")
        here.until(lambda: here.kubectl("exec", "deployment/tea", "--", "flask", "--app", "tea", "init-db", ok=None) is not None and here.ask("deployment/tea", "http://127.0.0.1:8000/teas")[0] == 200, message="the app does not reach its database")
        self.assertIn("read-only", here.kubectl("exec", "deployment/tea", "--", "python", "-c", "open('/srv/x', 'w')", ok=False).lower())
        self.assertEqual(here.python("deployment/tea", "import os; print(os.path.exists('/var/run/secrets/kubernetes.io'))"), "False")
        self.assertIn("violates PodSecurity", here.kubectl("run", "bad", "--image=tea:1.0.0", "--privileged", ok=False))
        spy = {"apiVersion": "v1", "kind": "Pod", "metadata": {"name": "spy", "labels": {"app": "spy"}}, "spec": {"securityContext": {"runAsNonRoot": True, "seccompProfile": {"type": "RuntimeDefault"}}, "containers": [{"name": "spy", "image": "tea:1.0.0", "command": ["sleep", "300"], "securityContext": {"allowPrivilegeEscalation": False, "capabilities": {"drop": ["ALL"]}}}]}}
        here.apply([spy])
        here.wait("pod/spy", "condition=Ready")
        address = here.get("pod", "db-0")["status"]["podIP"]
        attempt = f"import socket\ntry:\n    socket.create_connection(({address!r}, 5432), 3)\n    print('open')\nexcept OSError as e:\n    print('closed')"
        self.assertEqual(here.python("deployment/tea", attempt), "open")
        here.until(lambda: here.python("pod/spy", attempt) == "closed", 20, "a stranger reaches the database. Step 4 has proved your rules, so the network plugin of this cluster does not enforce them")
        who = f"--as=system:serviceaccount:{here.namespace}:deployer"
        answers = [here.kubectl("auth", "can-i", *question.split(), who, ok=None).strip() for question in ("patch deployments", "get pods/log", "get secrets", "create pods/exec", "create pods", "delete deployments")]
        self.assertEqual(answers, ["yes", "yes", "no", "no", "no", "no"])
