import tempfile
import threading
import unittest
from pathlib import Path

import orders_api as o
from sqlalchemy import text


class RestApis(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.app = o.create_app({"DATABASE_URL": f"sqlite:///{Path(self.folder.name, 'orders.db')}"})
        self.addCleanup(self.app.extensions["engine"].dispose)
        self.client, self.key = self.app.test_client(), o.new_key(self.app, "test")

    def call(self, method, path, key=None, headers=None, **more):
        return self.client.open(path, method=method, headers={"Authorization": f"Bearer {key or self.key}", **(headers or {})}, **more)

    def create(self, product="tea", count=2, **headers):
        return self.call("POST", "/api/orders", json={"product": product, "count": count}, headers={k.replace("_", "-"): v for k, v in headers.items()})

    def sql(self, command):
        with self.app.extensions["engine"].begin() as connection:
            result = connection.execute(text(command))
            return result.all() if result.returns_rows else None

    def test_schemas(self):
        """1. NewOrder and ChangeOrder are strict"""
        for data in ({}, {"product": "tea"}, {"product": "", "count": 1}, {"product": "x" * 81, "count": 1}, {"product": "tea", "count": 0}, {"product": "tea", "count": 101}, {"product": "tea", "count": "5"}, {"product": "tea", "count": 1, "x": 1}):
            with self.assertRaises(o.ValidationError, msg=data):
                o.NewOrder.model_validate(data)
        for data in ({"count": 0}, {"product": None}, {"status": "sent"}):
            with self.assertRaises(o.ValidationError, msg=data):
                o.ChangeOrder.model_validate(data)
        o.ChangeOrder.model_validate({})

    def test_problems(self):
        """2. All errors have the same shape"""
        invalid = self.call("POST", "/api/orders", json={"product": "", "colour": "red"})
        self.assertEqual(sorted(e["field"] for e in invalid.json["errors"]), ["colour", "count", "product"])
        broken = self.call("POST", "/api/orders", data="{", content_type="application/json")
        for response, status in ((invalid, 422), (broken, 400), (self.call("GET", "/api/orders/99"), 404), (self.call("GET", "/nothing"), 404), (self.call("DELETE", "/api/orders"), 405), (self.client.get("/api/orders"), 401)):
            self.assertEqual((response.status_code, response.mimetype), (status, "application/problem+json"))
            self.assertEqual(response.json["status"], status)
            self.assertTrue(response.json["title"] and response.json["type"])

    def test_create_and_list(self):
        """3. Create, read, filter and page"""
        first = self.create()
        self.assertEqual((first.status_code, first.json, first.headers["ETag"]), (201, {"id": 1, "product": "tea", "count": 2, "status": "open"}, '"1"'))
        self.assertEqual(self.call("GET", first.headers["Location"]).json, first.json)
        for n in range(6):
            self.create(f"p{n}")
        self.sql("UPDATE orders SET status = 'sent' WHERE id IN (2, 4, 6)")
        seen, address = [], "/api/orders?status=open&limit=2"
        while address:
            page = self.call("GET", address).json
            seen += [order["id"] for order in page["items"]]
            address = page["next"]
        self.assertEqual(seen, [1, 3, 5, 7])
        self.sql("INSERT INTO orders (product, count, status, internal_note, version) WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 80) SELECT 'x', 1, 'open', '', 1 FROM n")
        self.assertEqual(len(self.call("GET", "/api/orders?limit=100000").json["items"]), 50)

    def test_patch(self):
        """4. PATCH: 428, 412, and only the given fields"""
        self.create()
        def patch(data, tag=None):
            return self.call("PATCH", "/api/orders/1", json=data, headers={"If-Match": tag} if tag else {})
        self.assertEqual((patch({"count": 3}).status_code, patch({"count": 3}, '"7"').status_code), (428, 412))
        changed = patch({"count": 3}, '"1"')
        self.assertEqual((changed.status_code, changed.json["count"], changed.json["product"], changed.headers["ETag"]), (200, 3, "tea", '"2"'))
        self.assertEqual((patch({"count": 9}, '"1"').status_code, patch({"count": 0}, '"2"').status_code), (412, 422))
        self.assertEqual(self.call("GET", "/api/orders/1").json["count"], 3)

    def test_cancel(self):
        """5. Cancel: twice is fine, too late is 409"""
        self.create(), self.create()
        self.sql("UPDATE orders SET status = 'sent' WHERE id = 2")
        answers = [self.call("POST", f"/api/orders/{id}/cancel") for id in (1, 1, 2, 9)]
        self.assertEqual([a.status_code for a in answers], [200, 200, 409, 404])
        self.assertEqual(answers[1].json["status"], "cancelled")

    def test_idempotency(self):
        """6. Idempotency-Key: repeated, different content, other clients"""
        first, again = self.create(Idempotency_Key="k1"), self.create(Idempotency_Key="k1")
        self.assertEqual((again.status_code, again.json, again.headers["Location"]), (201, first.json, first.headers["Location"]))
        self.assertEqual(self.create(count=5, Idempotency_Key="k1").status_code, 422)
        other = self.call("POST", "/api/orders", key=o.new_key(self.app, "other"), json={"product": "tea", "count": 2}, headers={"Idempotency-Key": "k1"})
        self.assertNotEqual(other.json["id"], first.json["id"], "keys of different clients have nothing to do with each other")
        self.assertEqual(len(self.sql("SELECT * FROM orders")), 2)

    def test_idempotency_race(self):
        """6. Idempotency-Key: eight equal requests at the same moment"""
        barrier, answers = threading.Barrier(8), []

        def send():
            client = self.app.test_client()
            barrier.wait()
            answers.append(client.post("/api/orders", json={"product": "tea", "count": 1}, headers={"Authorization": f"Bearer {self.key}", "Idempotency-Key": "same"}))

        threads = [threading.Thread(target=send) for _ in range(8)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        self.assertEqual({(a.status_code, a.json.get("id")) for a in answers}, {(201, 1)})
        self.assertEqual(len(self.sql("SELECT * FROM orders")), 1)

    def test_keys(self):
        """7. API keys: hashed, and with rights"""
        reader = o.new_key(self.app, "reader", "read")
        self.assertEqual(self.call("GET", "/api/orders", key=reader).status_code, 200)
        self.assertEqual(self.call("POST", "/api/orders", key=reader, json={"product": "tea", "count": 1}).status_code, 403)
        wrong = self.call("GET", "/api/orders", key="wrong")
        self.assertEqual((wrong.status_code, wrong.headers.get("WWW-Authenticate")), (401, "Bearer"))
        self.assertEqual(self.client.get("/api/orders", headers={"Authorization": f"Basic {self.key}"}).status_code, 401)
        self.assertNotIn(self.key, str(self.sql("SELECT * FROM api_key")))

    def test_openapi(self):
        """8. The description fits the application"""
        description = self.client.get("/api/openapi.json").json
        self.assertTrue(description["openapi"].startswith("3."))
        real = {(rule.rule.replace("<int:id>", "{id}"), method.lower()) for rule in self.app.url_map.iter_rules() if rule.rule.startswith("/api/orders") for method in rule.methods - {"HEAD", "OPTIONS"}}
        self.assertEqual({(path, method) for path, operations in description["paths"].items() for method in operations}, real)
        self.assertEqual(description["components"]["schemas"]["NewOrder"]["properties"]["count"]["maximum"], 100)

    def test_note(self):
        """The internal note never leaves the server"""
        self.create()
        answers = [self.call("GET", "/api/orders"), self.call("GET", "/api/orders/1"), self.call("POST", "/api/orders/1/cancel"), self.client.get("/api/openapi.json")]
        self.assertFalse([a for a in answers if "internal" in a.text or "margin" in a.text])
        self.assertIn("margin", str(self.sql("SELECT * FROM orders")))
