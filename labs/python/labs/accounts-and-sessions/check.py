import unittest
from unittest import mock

import diary as d
from sqlalchemy import text

GOOD = "a long enough phrase"


class AccountsAndSessions(unittest.TestCase):
    def setUp(self):
        self.now = 1_000_000.0
        # A quick hash keeps the check fast. The application itself uses the default.
        self.app = d.create_app({"CLOCK": lambda: self.now, "HASH_METHOD": "pbkdf2:sha256:1000"})

    def client(self, email=None, password=GOOD, register=True):
        client = self.app.test_client()
        if email:
            if register:
                self.assertEqual(client.post("/register", json={"email": email, "password": password}).status_code, 201)
            self.assertEqual(self.login(client, email, password), 200)
        return client

    def login(self, client, email, password=GOOD):
        return client.post("/login", json={"email": email, "password": password}, base_url="https://localhost").status_code

    def rows(self, table):
        with self.app.extensions["engine"].connect() as connection:
            return connection.execute(text(f'SELECT * FROM "{table}"')).all()

    def call(self, client, method, path, **more):
        return client.open(path, method=method, base_url="https://localhost", **more)

    def test_register(self):
        """1. register: rules for address and password, nothing readable in the database"""
        client = self.app.test_client()
        def register(email, password=GOOD):
            return client.post("/register", json={"email": email, "password": password}).status_code
        self.assertEqual((register(" Ana@Example.org "), register("ana@example.org")), (201, 409))
        self.assertEqual([register("b@example.org", p) for p in ("short", "x" * 11, "Password1234")] + [register("no address"), register("")], [422] * 5)
        self.assertEqual(client.post("/register", json=[]).status_code, 422)
        row = str(self.rows("user"))
        self.assertIn("ana@example.org", row)
        self.assertNotIn(GOOD, row)

    def test_login(self):
        """2. login: the same answer for a wrong password and an unknown address"""
        client = self.client("ana@example.org")
        answers = []
        for email in ("ana@example.org", "nobody@example.org"):
            with mock.patch.object(d, "check_password_hash", wraps=d.check_password_hash) as check:
                response = client.post("/login", json={"email": email, "password": "wrong"})
            answers.append((response.status_code, response.json, check.call_count))
        self.assertEqual(answers[0], answers[1], "status, text and work must be the same")
        self.assertEqual((answers[0][0], self.login(client, "ANA@example.org")), (401, 200))

    def test_cookie(self):
        """3. Sessions: a safe cookie, and only a hash in the database"""
        client = self.client("ana@example.org")
        response = client.post("/login", json={"email": "ana@example.org", "password": GOOD}, base_url="https://localhost")
        header = response.headers["Set-Cookie"]
        for part in ("HttpOnly", "Secure", "SameSite=Lax", "Max-Age=604800"):
            self.assertIn(part, header)
        token = header.split("=", 1)[1].split(";")[0]
        self.assertGreaterEqual(len(token), 32)
        self.assertNotIn(token, str(self.rows("login")))
        self.assertEqual(len(self.rows("login")), 2, "each login is a session of its own")

    def test_end(self):
        """3. Sessions end after seven days and with logout"""
        client = self.client("ana@example.org")
        token = client.get_cookie("session", domain="localhost").value
        self.assertEqual(self.call(client, "GET", "/entries").status_code, 200)
        self.now += 7 * 24 * 3600 + 1
        self.assertEqual(self.call(client, "GET", "/entries").status_code, 401)
        client = self.client("ana@example.org", register=False)
        token = client.get_cookie("session", domain="localhost").value
        self.assertEqual(self.call(client, "POST", "/logout").status_code, 204)
        client.set_cookie("session", token, domain="localhost", secure=True)
        self.assertEqual(self.call(client, "GET", "/entries").status_code, 401, "a stolen copy of the cookie still works after logout")

    def test_required(self):
        """4. Without a login every page answers 401"""
        client = self.app.test_client()
        for method, path in (("GET", "/entries"), ("POST", "/entries"), ("GET", "/entries/1"), ("PUT", "/entries/1"), ("DELETE", "/entries/1"), ("POST", "/logout"), ("POST", "/password")):
            self.assertEqual(self.call(client, method, path, json={}).status_code, 401, path)

    def test_entries(self):
        """5. Entries are private: strangers get 404"""
        ana, ben = self.client("ana@example.org"), self.client("ben@example.org")
        first = self.call(ana, "POST", "/entries", json={"text": "secret"})
        self.assertEqual((first.status_code, first.json["text"]), (201, "secret"))
        self.call(ana, "POST", "/entries", json={"text": "two"})
        path = f"/entries/{first.json['id']}"
        self.assertEqual([self.call(ben, method, path, json={"text": "x"}).status_code for method in ("GET", "PUT", "DELETE")], [404] * 3)
        self.assertEqual(self.call(ben, "GET", "/entries").json, [])
        self.assertEqual(self.call(ana, "PUT", path, json={"text": "new"}).json["text"], "new")
        self.assertEqual([e["text"] for e in self.call(ana, "GET", "/entries").json], ["two", "new"])
        self.assertEqual((self.call(ana, "DELETE", path).status_code, self.call(ana, "GET", path).status_code), (204, 404))
        self.assertEqual(self.call(ana, "POST", "/entries", json={"text": " "}).status_code, 422)

    def test_admin(self):
        """6. Administrators delete but do not read"""
        ana, boss = self.client("ana@example.org"), self.client("boss@example.org")
        with self.app.extensions["engine"].begin() as connection:
            connection.execute(text("""UPDATE "user" SET role = 'admin' WHERE email = 'boss@example.org'"""))
        path = f"/entries/{self.call(ana, 'POST', '/entries', json={'text': 'x'}).json['id']}"
        self.assertEqual([self.call(boss, method, path, json={"text": "y"}).status_code for method in ("GET", "PUT", "DELETE", "DELETE")], [404, 404, 204, 404])

    def test_password(self):
        """7. A new password ends the other sessions"""
        phone, laptop = self.client("ana@example.org"), self.client("ana@example.org", register=False)
        self.assertEqual(self.call(laptop, "POST", "/password", json={"old": "wrong", "new": GOOD + "!"}).status_code, 403)
        self.assertEqual(self.call(laptop, "POST", "/password", json={"old": GOOD, "new": "short"}).status_code, 422)
        self.assertEqual(self.call(laptop, "POST", "/password", json={"old": GOOD, "new": GOOD + "!"}).status_code, 204)
        self.assertEqual((self.call(laptop, "GET", "/entries").status_code, self.call(phone, "GET", "/entries").status_code), (200, 401))
        self.assertEqual((self.login(phone, "ana@example.org"), self.login(phone, "ana@example.org", GOOD + "!")), (401, 200))

    def test_guessing(self):
        """8. Five failures, then ten minutes of 429"""
        client = self.client("ana@example.org")
        codes = [self.login(client, "ana@example.org", "wrong") for _ in range(5)]
        self.assertEqual((codes, self.login(client, "ana@example.org")), ([401] * 5, 429))
        self.client("ben@example.org")
        self.now += 601
        self.assertEqual(self.login(client, "ana@example.org"), 200)
