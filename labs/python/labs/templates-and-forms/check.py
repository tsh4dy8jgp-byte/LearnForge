import unittest
from datetime import UTC, datetime, timedelta
from html.parser import HTMLParser

import guestbook as g

NOW = datetime(2026, 3, 1, 12, tzinfo=UTC)


class Page(HTMLParser):
    """A flat list of elements: tag, attributes and the text inside."""

    def __init__(self, text):
        super().__init__()
        self.elements, self._open = [], []
        self.feed(text)

    def handle_starttag(self, tag, attrs):
        element = {"tag": tag, "text": "", **dict(attrs)}
        self.elements.append(element)
        if tag not in ("meta", "input", "link", "br"):
            self._open.append(element)

    def handle_endtag(self, tag):
        while self._open and self._open.pop()["tag"] != tag:
            pass

    def handle_data(self, data):
        for element in self._open:
            element["text"] += data

    def all(self, tag=None, **attributes):
        names = {name.replace("_", "-"): value for name, value in attributes.items()}
        return [e for e in self.elements if (tag is None or e["tag"] == tag) and all(e.get(k) == v for k, v in names.items())]

    def one(self, tag=None, **attributes):
        found = self.all(tag, **attributes)
        assert len(found) == 1, f"expected exactly one <{tag or 'element'}> with {attributes}, found {len(found)}"
        return found[0]


class TemplatesAndForms(unittest.TestCase):
    def setUp(self):
        g.entries.clear()
        g.app.config.update(TESTING=True, CLOCK=lambda: NOW)
        self.client = g.app.test_client()

    def fill(self, count):
        g.entries.extend({"name": f"N{n}", "text": f"text {n}", "time": NOW - timedelta(minutes=count - n)} for n in range(1, count + 1))

    def token(self):
        return Page(self.client.get("/new").text).one("input", name="csrf_token")["value"]

    def send(self, name="Ana", text="Hi", **more):
        return self.client.post("/new", data={"name": name, "text": text, "csrf_token": self.token(), **more})

    def test_layout(self):
        """1. Every page has a language, a title, one h1 and a main area"""
        for path in ("/", "/new"):
            page = Page(self.client.get(path).text)
            self.assertEqual((page.one("html").get("lang"), bool(page.one("title")["text"].strip()), len(page.all("h1")), len(page.all("main"))), ("en", True, 1, 1))

    def test_pages(self):
        """2. Newest first, five for each page, links between the pages"""
        self.assertEqual(self.client.get("/").status_code, 200)
        self.fill(12)
        first, second, third = (Page(self.client.get(f"/?page={n}").text) for n in (1, 2, 3))
        self.assertEqual([[e["text"] for e in page.all("h2")] for page in (first, second, third)], [["N12", "N11", "N10", "N9", "N8"], ["N7", "N6", "N5", "N4", "N3"], ["N2", "N1"]])
        self.assertEqual([(len(p.all("a", rel="prev")), len(p.all("a", rel="next"))) for p in (first, second, third)], [(0, 1), (1, 1), (1, 0)])
        self.assertEqual(second.one("a", rel="next")["href"], "/?page=3")
        self.assertEqual([self.client.get(f"/?page={n}").status_code for n in (0, 4)], [404, 404])

    def test_validate(self):
        """3. The rules for name and text"""
        self.assertEqual(g.validate({"name": " Ana ", "text": "x" * 500}), ({"name": "Ana", "text": "x" * 500}, {}))
        self.assertEqual([sorted(g.validate(form)[1]) for form in ({}, {"name": "x" * 41, "text": "ok"}, {"name": "  ", "text": "x" * 501})], [["name", "text"], ["name"], ["name", "text"]])

    def test_errors(self):
        """4. Errors: 422, values stay, messages belong to their field"""
        response = self.send(name='x" onfocus="alert(1)' + "x" * 40, text=" ")
        page = Page(response.text)
        self.assertEqual((response.status_code, len(g.entries)), (422, 0))
        field = page.one("input", name="name")
        self.assertTrue(field["value"].startswith('x" onfocus='), "the typed value must stay, and be escaped")
        for name in ("name", "text"):
            control = page.one(id=name)
            self.assertEqual(control.get("aria-invalid"), "true")
            self.assertTrue(page.one(id=control["aria-describedby"])["text"].strip())
            self.assertTrue(page.one("label", **{"for": name}))
        self.assertIsNone(Page(self.client.get("/new").text).one(id="name").get("aria-invalid"))

    def test_saved(self):
        """5. After saving: 303, and a message that shows once"""
        response = self.send()
        self.assertEqual((response.status_code, response.headers.get("Location")), (303, "/"))
        self.assertEqual((g.entries[0]["name"], g.entries[0]["text"], g.entries[0]["time"]), ("Ana", "Hi", NOW))
        self.assertTrue(Page(self.client.get("/").text).one(role="status")["text"].strip())
        self.assertEqual(Page(self.client.get("/").text).all(role="status"), [])

    def test_token(self):
        """6. Without the token of this session nothing is saved"""
        self.assertEqual(self.client.post("/new", data={"name": "a", "text": "b"}).status_code, 400)
        other = g.app.test_client()
        foreign = Page(other.get("/new").text).one("input", name="csrf_token")["value"]
        self.assertNotEqual(foreign, self.token())
        self.assertEqual([self.send(csrf_token=value).status_code for value in (foreign, "", "ü")], [400, 400, 400])
        self.assertEqual(g.entries, [])

    def test_ago(self):
        """7. The filter ago"""
        cases = {0: "just now", 59: "just now", 60: "1 minute ago", 3599: "59 minutes ago", 7200: "2 hours ago", 86400: "1 day ago", 10**6: "11 days ago"}
        with g.app.app_context():
            self.assertEqual({s: g.ago(NOW - timedelta(seconds=s)) for s in cases}, cases)

    def test_text(self):
        """8. HTML in entries stays text"""
        self.send(name="<b>x</b>", text="one\ntwo <script>alert(1)</script>")
        page = Page(self.client.get("/").text)
        self.assertEqual((page.one("h2")["text"], page.all("script"), page.all("b")), ("<b>x</b>", [], []))
        self.assertIn("one\ntwo <script>", page.one("p", **{"class": "text"})["text"])
