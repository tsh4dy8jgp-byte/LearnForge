"""Tests the contract in README.md over HTTP. With LAB_DATABASE_URL it runs on PostgreSQL in a database of its own."""

import os
import re
import tempfile
import threading
import unittest
import uuid
from datetime import UTC, datetime, timedelta
from html.parser import HTMLParser
from pathlib import Path

from booking import create_app
from sqlalchemy import create_engine, inspect, make_url, text

PASSWORD = "a long enough phrase"
START = datetime(2027, 1, 15, 18, tzinfo=UTC)


class Hidden(HTMLParser):
    """The hidden fields of all forms of a page, as a browser would send them."""

    def __init__(self, html):
        super().__init__()
        self.fields = {}
        self.feed(html)

    def handle_starttag(self, tag, attributes):
        attributes = dict(attributes)
        if tag == "input" and attributes.get("type") == "hidden":
            self.fields[attributes["name"]] = attributes.get("value", "")


class Mailer:
    def __init__(self):
        self.sent, self.down = [], False

    def send(self, to, subject, text, key):
        if self.down:
            raise ConnectionError("mail server is down")
        self.sent.append((to, subject, key))


class ProjectWebApp(unittest.TestCase):
    def setUp(self):
        self.now, self.mailer, server = datetime(2027, 1, 1, 12, tzinfo=UTC), Mailer(), os.environ.get("LAB_DATABASE_URL")
        if server:
            name = f"lab_{uuid.uuid4().hex}"
            admin = create_engine(server, isolation_level="AUTOCOMMIT")
            with admin.connect() as connection:
                connection.execute(text(f"CREATE DATABASE {name}"))

            def drop():
                with admin.connect() as connection:
                    connection.execute(text(f"DROP DATABASE {name} WITH (FORCE)"))
                admin.dispose()

            self.addCleanup(drop)
            self.url = make_url(server).set(database=name).render_as_string(hide_password=False)
        else:
            folder = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
            self.addCleanup(folder.cleanup)
            self.url = f"sqlite:///{Path(folder.name, 'booking.db')}"
        self.app = create_app({"SECRET_KEY": "test", "DATABASE_URL": self.url, "CLOCK": lambda: self.now, "MAILER": self.mailer})
        self.command("init-db")

    def command(self, *args, ok=True):
        result = self.app.test_cli_runner().invoke(args=args)
        self.assertEqual(result.exit_code == 0, ok, f"flask {' '.join(args)}: {result.output} {result.exception or ''}")
        return result.output.strip()

    def submit(self, client, page, fields=None, path=None):
        """Open a page and send its form."""
        return client.post(path or page, data={**Hidden(client.get(page).text).fields, **(fields or {})})

    def person(self, name, organiser=False):
        client, email = self.app.test_client(), f"{name}@example.org"
        self.assertEqual(self.submit(client, "/register", {"email": email, "password": PASSWORD}).status_code, 303)
        self.assertEqual(self.submit(client, "/login", {"email": email, "password": PASSWORD}).status_code, 303)
        if organiser:
            self.command("make-organiser", email)
        return client

    def workshop(self, client, title="Pottery", places=2, starts="2027-01-15T18:00"):
        response = self.submit(client, "/workshops/new", {"title": title, "starts": starts, "places": places})
        self.assertEqual(response.status_code, 303, response.text)
        return int(response.headers["Location"].rsplit("/", 1)[1])

    def act(self, client, action, id):
        return self.submit(client, "/me", path=f"/workshops/{id}/{action}").status_code

    def statuses(self, client):
        return re.findall(r"\b(booked|waiting)\b", client.get("/me").text)

    def key(self, name):
        return {"Authorization": f"Bearer {self.command('make-key', f'{name}@example.org').splitlines()[-1]}"}

    def table_text(self):
        engine = create_engine(self.url)
        with engine.connect() as connection:
            content = str([connection.execute(text(f'SELECT * FROM "{table}"')).all() for table in inspect(engine).get_table_names()])
        engine.dispose()
        return content

    def test_start(self):
        """Milestone 1: settings, health and init-db"""
        before = os.environ.pop("SECRET_KEY", None)
        try:
            with self.assertRaisesRegex(RuntimeError, "SECRET_KEY"):
                create_app({"DATABASE_URL": self.url})
        finally:
            if before:
                os.environ["SECRET_KEY"] = before
        answer = self.app.test_client().get("/health")
        self.assertEqual((answer.status_code, answer.json), (200, {"status": "ok"}))
        self.command("init-db")
        broken = create_app({"SECRET_KEY": "x", "DATABASE_URL": "postgresql+psycopg://nobody@127.0.0.1:9/none"})
        self.assertEqual(broken.test_client().get("/health").status_code, 200, "health must not ask the database")

    def test_accounts(self):
        """Milestone 1: register, log in, log out"""
        client = self.app.test_client()
        def register(email, password=PASSWORD):
            return self.submit(client, "/register", {"email": email, "password": password}).status_code
        self.assertEqual([register("Ana@example.org"), register("ana@EXAMPLE.org"), register("ana"), register("b@example.org", "short")], [303, 409, 422, 422])
        def login(password, email="ana@example.org"):
            return self.submit(client, "/login", {"email": email, "password": password}).status_code
        self.assertEqual((client.get("/me").status_code, login("wrong"), login(PASSWORD, "x@example.org"), login(PASSWORD), client.get("/me").status_code), (401, 401, 401, 303, 200))
        cookies = {key[-1] if isinstance(key, tuple) else key: cookie.value for key, cookie in client._cookies.items()}
        self.assertEqual((self.submit(client, "/me", path="/logout").status_code, client.get("/me").status_code), (303, 401))
        for name, value in cookies.items():
            client.set_cookie(name, value)
        self.assertEqual(client.get("/me").status_code, 401, "a copy of the old cookie still works after logging out")
        content = self.table_text()
        self.assertNotIn(PASSWORD, content)

    def test_guessing(self):
        """Milestone 1: five failed logins, then 429"""
        self.person("ana")
        client = self.app.test_client()
        codes = [self.submit(client, "/login", {"email": "ana@example.org", "password": "wrong"}).status_code for _ in range(5)]
        right = {"email": "ana@example.org", "password": PASSWORD}
        self.assertEqual((codes, self.submit(client, "/login", right).status_code), ([401] * 5, 429))
        self.now += timedelta(minutes=11)
        self.assertEqual(self.submit(client, "/login", right).status_code, 303)

    def test_forgery(self):
        """Milestone 1: forms without a token are refused"""
        lin = self.person("lin", organiser=True)
        id = self.workshop(lin)
        self.assertEqual([lin.post(path).status_code for path in (f"/workshops/{id}/book", "/logout", "/workshops/new")], [400] * 3)
        self.assertEqual(lin.get("/me").status_code, 200)

    def test_workshops(self):
        """Milestone 2: organisers create workshops, everybody sees them"""
        ana, lin, visitor = self.person("ana"), self.person("lin", organiser=True), self.app.test_client()
        self.command("make-organiser", "nobody@example.org", ok=False)
        self.assertEqual((visitor.get("/workshops/new").status_code, ana.get("/workshops/new").status_code), (401, 403))
        self.assertEqual(self.submit(ana, "/me", {"title": "x", "starts": "2027-02-01T10:00", "places": 1}, "/workshops/new").status_code, 403)
        for wrong in ({"title": " "}, {"starts": "2026-12-31T10:00"}, {"starts": "tomorrow"}, {"places": 0}, {"places": 501}, {"places": "x"}):
            fields = {"title": "x", "starts": "2027-02-01T10:00", "places": 5, **wrong}
            self.assertEqual(self.submit(lin, "/workshops/new", fields).status_code, 422, wrong)
        later = self.workshop(lin, "Later <b>one</b>", 8, "2027-03-01T10:00")
        self.workshop(lin, "Earlier", 3, "2027-02-01T10:00")
        page = visitor.get("/").text
        self.assertLess(page.index("Earlier"), page.index("Later"))
        self.assertIn("8 of 8 places free", page)
        self.assertNotIn("<b>one", page)
        self.assertEqual((visitor.get(f"/workshops/{later}").status_code, visitor.get("/workshops/999").status_code), (200, 404))
        self.now = datetime(2027, 2, 1, 10, tzinfo=UTC)
        self.assertNotIn("Earlier", visitor.get("/").text)

    def test_booking(self):
        """Milestone 3: book, wait, cancel, move up in order"""
        lin = self.person("lin", organiser=True)
        id = self.workshop(lin, places=1)
        ana, ben, cem = (self.person(name) for name in ("ana", "ben", "cem"))
        self.assertEqual([self.act(client, "book", id) for client in (ana, ben, cem, ana)], [303, 303, 303, 409])
        self.assertEqual([self.statuses(client) for client in (ana, ben, cem, lin)], [["booked"], ["waiting"], ["waiting"], []])
        self.assertIn("0 of 1 places free", lin.get("/").text)
        self.assertEqual((self.act(lin, "cancel", id), self.act(ana, "book", 999), self.act(ana, "cancel", id)), (404, 404, 303))
        self.assertEqual([self.statuses(client) for client in (ana, ben, cem)], [[], ["booked"], ["waiting"]])
        self.assertEqual((self.act(ana, "book", id), self.act(cem, "cancel", id), self.act(ben, "cancel", id)), (303, 303, 303))
        self.assertEqual(self.statuses(ana), ["booked"])
        client = self.app.test_client()
        self.assertEqual(self.submit(client, "/login", path=f"/workshops/{id}/book").status_code, 401)

    def test_deadline(self):
        """Milestone 3: nothing changes after the start"""
        lin = self.person("lin", organiser=True)
        id = self.workshop(lin, places=5)
        self.person("ana"), self.person("ben")
        self.now, ana, ben = START - timedelta(seconds=1), self.app.test_client(), self.app.test_client()
        for client, name in ((ana, "ana"), (ben, "ben")):  # the first sessions have ended by now
            self.submit(client, "/login", {"email": f"{name}@example.org", "password": PASSWORD})
        self.assertEqual(self.act(ana, "book", id), 303)
        self.now = START
        self.assertEqual((self.act(ben, "book", id), self.act(ana, "cancel", id)), (409, 409))

    def together(self, actions):
        """Run all actions at the same moment and return their results."""
        results, barrier = [None] * len(actions), threading.Barrier(len(actions))

        def run(number, action):
            barrier.wait()
            results[number] = action()

        threads = [threading.Thread(target=run, args=item) for item in enumerate(actions)]
        for thread in threads:
            thread.start()
        for thread in threads:
            thread.join()
        return results

    def test_race(self):
        """Milestone 3: ten people at the same moment, three places, then five cancel together"""
        id = self.workshop(self.person("lin", organiser=True), places=3)
        keys = [(self.person(f"p{n}"), self.key(f"p{n}"))[1] for n in range(10)]
        path = f"/api/workshops/{id}/bookings"
        answers = self.together([lambda key=key: self.app.test_client().post(path, headers=key) for key in keys])
        self.assertEqual([a.status_code for a in answers], [201] * 10, "a request failed under load")
        self.assertEqual(sum(a.json["status"] == "booked" for a in answers), 3)
        leavers = [key for key, a in zip(keys, answers) if a.json["status"] == "booked"] + [key for key, a in zip(keys, answers) if a.json["status"] == "waiting"][:2]
        self.assertEqual({a.status_code for a in self.together([lambda key=key: self.app.test_client().delete(path, headers=key) for key in leavers])}, {204})
        rest = [self.app.test_client().get("/api/me/bookings", headers=key).json for key in keys if key not in leavers]
        self.assertEqual(sorted(row[0]["status"] for row in rest), ["booked"] * 3 + ["waiting"] * 2)
        again = self.together([lambda: self.app.test_client().post(path, headers=leavers[0]) for _ in range(4)])
        self.assertEqual(sorted(a.status_code for a in again), [201, 409, 409, 409], "one person has booked twice")

    def test_mails(self):
        """Milestone 4: mails belong to the booking and survive a failure"""
        id = self.workshop(self.person("lin", organiser=True), places=1)
        ana, ben = self.person("ana"), self.person("ben")
        self.mailer.down = True
        self.act(ana, "book", id), self.act(ana, "book", id), self.act(ben, "book", id)
        self.command("work", "--once")
        self.assertEqual((self.mailer.sent, self.statuses(ana)), ([], ["booked"]))
        self.mailer.down = False
        self.command("work", "--once")
        self.assertEqual(self.mailer.sent, [], "the next try is due after one minute")
        self.now += timedelta(minutes=1)
        self.command("work", "--once"), self.command("work", "--once")
        self.assertEqual(sorted(mail[:2] for mail in self.mailer.sent), [("ana@example.org", "Your place is booked"), ("ben@example.org", "You are on the waiting list")])
        self.act(ana, "cancel", id)
        self.command("work", "--once")
        self.assertEqual(self.mailer.sent[2][:2], ("ben@example.org", "You have moved up"))
        self.assertEqual(len({mail[2] for mail in self.mailer.sent}), 3)

    def test_mails_give_up(self):
        """Milestone 4: after five tries a mail is set aside"""
        id = self.workshop(self.person("lin", organiser=True))
        tries = []
        self.mailer.send = lambda *args, **more: tries.append(self.now) or 1 / 0
        self.act(self.person("ana"), "book", id)
        start = self.now
        for minute in range(30):
            self.now = start + timedelta(minutes=minute)
            self.command("work", "--once")
        self.assertEqual([(time - start).seconds // 60 for time in tries], [0, 1, 3, 7, 15])

    def test_api(self):
        """Milestone 4: the API"""
        lin, client = self.person("lin", organiser=True), self.app.test_client()
        ids = [self.workshop(lin, f"W{n}", n + 1) for n in range(5)]
        self.person("ana")
        key = self.key("ana")
        self.assertNotIn(key["Authorization"].split()[1], self.table_text())
        path = f"/api/workshops/{ids[0]}/bookings"
        self.assertEqual((client.post(path, headers=key).json, client.post(path, headers=key).status_code), ({"workshop": ids[0], "status": "booked"}, 409))
        seen, address = [], "/api/workshops?limit=2"
        while address:
            page = client.get(address).json
            seen, address = seen + page["items"], page["next"]
        self.assertEqual([item["id"] for item in seen], ids)
        self.assertLessEqual({"id": ids[0], "title": "W0", "starts": "2027-01-15T18:00:00Z", "places": 1, "free": 0}.items(), seen[0].items())
        self.assertEqual(client.get("/api/me/bookings", headers=key).json, [{"workshop": ids[0], "title": "W0", "status": "booked"}])
        for response, status in ((client.post(path), 401), (client.get("/api/me/bookings", headers={"Authorization": "Bearer x"}), 401), (client.delete(path, headers=self.key("lin")), 404), (client.post("/api/workshops/999/bookings", headers=key), 404), (client.post(path, headers=key), 409), (client.get("/api/nothing"), 404)):
            self.assertEqual((response.status_code, response.mimetype, response.json["status"]), (status, "application/problem+json", status))
        self.assertEqual(client.delete(path, headers=key).status_code, 204)
        self.command("make-key", "nobody@example.org", ok=False)
