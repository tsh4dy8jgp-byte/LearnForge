import unittest

import shortener as s


class FlaskBasics(unittest.TestCase):
    def setUp(self):
        s.links.clear()
        self.client = s.app.test_client()

    def add(self, url="https://example.org/a?b=1"):
        return self.client.post("/links", json={"url": url})

    def test_home(self):
        """1. GET / counts the links"""
        self.add()
        response = self.client.get("/")
        self.assertEqual((response.status_code, response.mimetype), (200, "text/html"))
        self.assertIn("1", response.text)

    def test_create(self):
        """2. POST /links: 201, code, short_url and Location"""
        response = self.add()
        self.assertEqual(response.status_code, 201, response.text)
        code = response.json["code"]
        self.assertEqual(response.json["short_url"], f"http://localhost/{code}")
        self.assertEqual(self.client.get(response.headers["Location"]).json["url"], "https://example.org/a?b=1")

    def test_invalid(self):
        """3. Refuses everything that is not a web address"""
        for url in ("", "example.org", "ftp://example.org", "javascript:alert(1)", "http://", "https:///x", "http://[broken", None, 5, "https://a b.org"):
            response = self.add(url)
            self.assertEqual((response.status_code, "error" in response.json), (422, True), url)
        for data in ([], {}, "x"):
            self.assertEqual(self.client.post("/links", json=data).status_code, 422, data)

    def test_same(self):
        """4. The same address keeps its code"""
        first, second, other = self.add(), self.add(), self.add("https://example.org/b")
        self.assertEqual((second.status_code, second.json), (200, first.json))
        self.assertNotEqual(other.json["code"], first.json["code"])

    def test_follow(self):
        """5. GET /<code> redirects and counts, HEAD does not count"""
        code = self.add().json["code"]
        for _ in range(2):
            response = self.client.get(f"/{code}")
            self.assertEqual((response.status_code, response.headers["Location"]), (302, "https://example.org/a?b=1"))
        self.assertEqual(self.client.head(f"/{code}").status_code, 302)
        self.assertEqual(self.client.get(f"/links/{code}").json["count"], 2)

    def test_delete(self):
        """6. GET and DELETE /links/<code>"""
        code = self.add().json["code"]
        response = self.client.delete(f"/links/{code}")
        self.assertEqual((response.status_code, response.data), (204, b""))
        self.assertEqual([call(f"{path}{code}").status_code for call, path in ((self.client.get, "/links/"), (self.client.delete, "/links/"), (self.client.get, "/"))], [404] * 3)

    def test_errors(self):
        """7. Every error is JSON"""
        cases = [(self.client.post("/links", data="{", content_type="application/json"), 400), (self.client.get("/nothing/here"), 404),
                 (self.client.put("/links"), 405), (self.client.post("/links", data={"url": "x"}), 415)]
        for response, status in cases:
            self.assertEqual((response.status_code, response.mimetype), (status, "application/json"))
            self.assertTrue(response.json["error"])
        self.assertIn("POST", cases[2][0].headers["Allow"])

    def test_request_id(self):
        """8. X-Request-ID: taken over or created, also for errors"""
        def id_for(value=None, path="/"):
            return self.client.get(path, headers={"X-Request-ID": value} if value else {}).headers["X-Request-ID"]

        self.assertEqual((id_for("abc-123"), id_for("a", "/x/y/z")), ("abc-123", "a"))
        self.assertNotIn(id_for("<script>"), ("<script>", ""))
        self.assertNotIn(id_for("a" * 65), ("a" * 65,))
        self.assertNotEqual(id_for(), id_for())
