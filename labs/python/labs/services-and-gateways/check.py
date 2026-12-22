import json
import os
import unittest
from collections import Counter

import routing as r
from support import cluster, kube

FILES = ("app.yaml", "service.yaml", "canary.yaml", "gateway.yaml", "route.yaml")


def service(target="http", selector=None):
    return {"metadata": {"name": "s"}, "spec": {"selector": {"app": "tea"} if selector is None else selector, "ports": [{"port": 80, **({"targetPort": target} if target else {})}, {"port": 9000}]}}


class ServicesAndGateways(unittest.TestCase):
    def test_endpoints(self):
        """1. endpoints"""
        def pod(ip, ready=True, ports=None, **labels):
            return {"ip": ip, "ready": ready, "labels": labels, "ports": {"http": 8000} if ports is None else ports}
        pods = [pod("10.0.0.2", app="tea", tier="web"), pod("10.0.0.1", app="tea"), pod("10.0.0.3", ready=False, app="tea"), pod("10.0.0.4", app="coffee"), pod("10.0.0.5", ports={"web": 1}, app="tea")]
        self.assertEqual(r.endpoints(service(), pods, 80), ["10.0.0.1:8000", "10.0.0.2:8000"])
        self.assertEqual(r.endpoints(service(8080), pods[:1], 80), ["10.0.0.2:8080"])
        self.assertEqual(r.endpoints(service(None), pods[:1], 80), ["10.0.0.2:80"])
        self.assertEqual(r.endpoints(service(selector={}), pods, 80), [], "an empty selector chooses no pods")
        with self.assertRaises(ValueError):
            r.endpoints(service(), pods, 443)

    def test_choose(self):
        """2. choose: host, path and headers"""
        def rule(name, value=None, kind="PathPrefix", **headers):
            match = {**({"path": {"type": kind, "value": value}} if value else {}), **({"headers": [{"name": k, "value": v} for k, v in headers.items()]} if headers else {})}
            return {"matches": [match], "backendRefs": [{"name": name}]}
        route = {"spec": {"hostnames": ["tea.org", "*.tea.org"], "rules": [rule("all", "/"), rule("api", "/api"), rule("exact", "/api/v1", "Exact"), rule("long", "/api/v1/teas"), rule("beta", "/api", beta="yes"), {"backendRefs": [{"name": "open"}]}]}}

        def name(host, path, headers=None):
            found = r.choose(route, host, path, headers)
            return found and found[0]["name"]

        cases = {("tea.org", "/"): "all", ("a.tea.org", "/x"): "all", ("other.org", "/"): None, ("eviltea.org", "/"): None, ("tea.org", "/api"): "api", ("tea.org", "/apis"): "all", ("tea.org", "/api/v1"): "exact", ("tea.org", "/api/v1/teas/3"): "long"}
        self.assertEqual({case: name(*case) for case in cases}, cases)
        self.assertEqual((name("tea.org", "/api", {"Beta": "yes"}), name("tea.org", "/api", {"beta": "no"})), ("beta", "api"))

    def test_split(self):
        """3. split: weights are shares"""
        def count(*weights):
            backends = [{"name": str(n), **({} if w is None else {"weight": w})} for n, w in enumerate(weights)]
            return [Counter(r.split(backends, n) for n in range(100))[str(n)] for n in range(len(weights))]
        self.assertEqual([count(90, 10), count(3, 1), count(None, None), count(0, 5), count(1, 1, 2)], [[90, 10], [75, 25], [50, 50], [0, 100], [25, 25, 50]])

    def test_files(self):
        """4. to 7. The files are valid, and all names lead somewhere"""
        documents = kube.load(*FILES)
        self.assertEqual(kube.problems(documents) + kube.broken_references(documents), [])
        listener = kube.find(documents, "Gateway", "public")["spec"]["listeners"][0]
        self.assertEqual((listener["protocol"], listener["port"], listener.get("hostname")), ("HTTP", 80, "*.example.org"))
        self.assertEqual(listener.get("allowedRoutes", {}).get("namespaces", {}).get("from", "Same"), "Same")
        self.assertEqual(kube.find(documents, "HTTPRoute", "tea")["spec"]["parentRefs"][0]["name"], "public")

    def follow(self, headers=None):
        """{image: number of 100 requests} for GET / on tea.example.org, calculated with the learner's functions."""
        documents = kube.load(*FILES)
        pods = []
        for deployment in (d for d in documents if d["kind"] == "Deployment"):
            template, web = kube.pod(deployment), kube.container(deployment)
            for _ in range(deployment["spec"]["replicas"]):
                pods.append({"ip": f"10.0.0.{len(pods) + 1}", "ready": True, "labels": template["metadata"]["labels"], "ports": {p.get("name"): p["containerPort"] for p in web["ports"]}, "image": web["image"]})
        counter = Counter()
        backends = r.choose(kube.find(documents, "HTTPRoute", "tea"), "tea.example.org", "/", headers)
        self.assertTrue(backends, "no rule of the route fits")
        for number in range(100):
            name = r.split(backends, number)
            port = next(b["port"] for b in backends if b["name"] == name)
            found = r.endpoints(kube.find(documents, "Service", name), pods, port)
            self.assertTrue(found, f"the Service {name} has no endpoints")
            images = {pod["image"] for pod in pods if any(address.split(":")[0] == pod["ip"] for address in found)}
            self.assertEqual(len(images), 1, f"the Service {name} mixes the versions {images}")
            counter[images.pop()] += 1
        return dict(counter)

    def test_follow(self):
        """6. and 7. A request through your files: 90 to 10, and the header leads to the new version"""
        self.assertEqual(self.follow(), {"tea:1.0.0": 90, "tea:1.1.0": 10})
        self.assertEqual(self.follow({"X-Canary": "always"}), {"tea:1.1.0": 100})
        self.assertEqual(self.follow({"X-Canary": "no"}), {"tea:1.0.0": 90, "tea:1.1.0": 10})

    @cluster.needed
    def test_cluster(self):
        """8. On the cluster: the Service answers. With LAB_GATEWAY=1 also the Gateway"""
        here = cluster.Cluster(self)
        here.apply("app.yaml", "service.yaml", "canary.yaml")
        here.rollout("deployment/tea", "deployment/tea-canary")
        answers = {json.loads(here.ask("deployment/tea", f"http://{name}")[1])["version"] for name in ("tea", "tea")}
        self.assertEqual(answers, {"1.0.0"})
        self.assertEqual(json.loads(here.ask("deployment/tea", "http://tea-canary")[1])["version"], "1.1.0")
        if not os.environ.get("LAB_GATEWAY"):
            return
        here.apply("gateway.yaml", "route.yaml")
        here.wait("gateway/public", "condition=Programmed")
        address = here.get("gateway", "public")["status"]["addresses"][0]["value"]
        code = f"""
import collections, json, urllib.request
def ask(headers):
    request = urllib.request.Request("http://{address}/", headers={{"Host": "tea.example.org", **headers}})
    return json.load(urllib.request.urlopen(request, timeout=5))["version"]
print(json.dumps([collections.Counter(ask({{}}) for _ in range(300)), collections.Counter(ask({{"x-canary": "always"}}) for _ in range(20))]))
"""
        shares, testers = json.loads(here.until(lambda: here.kubectl("exec", "deployment/tea", "--", "python", "-c", code, ok=None).strip(), message="the gateway does not answer"))
        self.assertTrue(10 <= shares["1.1.0"] <= 60, shares)
        self.assertEqual(testers, {"1.1.0": 20})
