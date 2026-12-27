import io
import tempfile
import unittest
from html.parser import HTMLParser
from pathlib import Path

import shop

PNG = b"\x89PNG\r\n\x1a\n" + b"0" * 20


class Hidden(HTMLParser):
    """Collects the hidden fields of a form, as a browser would send them."""

    def __init__(self, html):
        super().__init__()
        self.fields = {}
        self.feed(html)

    def handle_starttag(self, tag, attributes):
        attributes = dict(attributes)
        if tag == "input" and attributes.get("type") == "hidden":
            self.fields[attributes["name"]] = attributes.get("value", "")


class WebSecurity(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.folder, self.fetched = Path(folder.name), []
        self.web = {"https://pictures.example/tea.png": (200, {}, PNG), "https://pictures.example/moved": (302, {"Location": "https://pictures.example/tea.png"}, b""),
                    "https://evil.example/moved": (302, {"Location": "http://internal.example/keys"}, b""), "https://evil.example/page": (200, {}, b"<script>x</script>")}
        hosts = {"pictures.example": ["93.184.216.34"], "evil.example": ["93.184.216.35"], "internal.example": ["10.0.0.5"], "sneaky.example": ["93.184.216.34", "169.254.169.254"], "six.example": ["::1"]}

        def fetch(url):
            self.fetched.append(url)
            return self.web.get(url, (200, {}, PNG))

        def resolve(host):
            return hosts.get(host, [host.strip("[]")])

        self.app = shop.create_app({"DATABASE": str(self.folder / "shop.db"), "UPLOADS": str(self.folder / "uploads"), "FETCH": fetch, "RESOLVE": resolve})

    def visitor(self, name=None):
        client = self.app.test_client()
        if name:
            self.assertEqual(self.submit(client, "/login", {"name": name, "password": f"{name}-password"}).status_code, 303)
        return client

    def submit(self, client, page, fields, path=None, **more):
        """Open a page, fill in its form and send it, like a real visitor."""
        hidden = Hidden(client.get(page).text).fields
        return client.post(path or page, data={**hidden, **fields}, **more)

    def test_visitors(self):
        """Normal visitors notice no change"""
        ana = self.visitor("ana")
        self.assertIn("<li>Oolong</li>", ana.get("/search?q=oo").text)
        self.assertEqual(ana.get("/search?q=tea").text.count("<li>"), 2)
        self.assertEqual(self.submit(self.visitor(), "/comments", {"text": "Lovely 'tea'!"}).status_code, 303)
        self.assertIn("Lovely", ana.get("/comments").text)
        self.assertIn("Ana: 2 x Oolong", ana.get("/orders/1").text)
        self.assertEqual(self.submit(ana, "/account", {"email": "new@example.org"}).status_code, 303)
        self.assertIn("new@example.org", ana.get("/account").text)
        self.assertIn("80 degrees", ana.get("/manual?name=green-tea.txt").text)
        self.assertEqual(ana.get("/manual?name=white-tea.txt").status_code, 404)

    def test_visitors_pictures(self):
        """Normal visitors can still use pictures and links"""
        ana = self.visitor("ana")
        for address in ("https://pictures.example/tea.png", "https://pictures.example/moved"):
            answer = self.submit(ana, "/account", {"url": address}, "/picture")
            self.assertEqual((answer.status_code, answer.data), (200, PNG))
        saved = self.submit(ana, "/account", {"photo": (io.BytesIO(PNG), "tea.png")}, "/upload", content_type="multipart/form-data")
        self.assertEqual(saved.status_code, 201)
        shown = ana.get(saved.json["address"])
        self.assertEqual((shown.data, shown.mimetype), (PNG, "image/png"))
        client = self.app.test_client()
        answer = self.submit(client, "/login", {"name": "ben", "password": "ben-password"}, "/login?next=/orders/2")
        self.assertEqual(answer.headers["Location"], "/orders/2")

    def test_injection(self):
        """1. SQL injection in the search"""
        answer = self.visitor().get("/search", query_string={"q": "x' UNION SELECT id, password FROM user -- "})
        self.assertNotIn("scrypt", answer.text)
        self.assertEqual(self.visitor().get("/search?q=%27").status_code, 200, "a quotation mark is a normal text")

    def test_xss(self):
        """2. A script in a comment"""
        self.submit(self.visitor(), "/comments", {"text": "<script>steal()</script><img src=x onerror=steal()>"})
        page = self.visitor("ana").get("/comments").text
        self.assertNotIn("<script>steal", page)
        self.assertNotIn("<img", page)
        self.assertIn("&lt;script&gt;", page, "show the text, do not delete it")

    def test_orders(self):
        """3. The order of somebody else"""
        self.assertEqual([self.visitor("ana").get(f"/orders/{id}").status_code for id in (1, 2, 3)], [200, 404, 404])

    def test_csrf(self):
        """4. A form of another site changes the address"""
        ana, ben = self.visitor("ana"), self.visitor("ben")
        ana.post("/account", data={"email": "evil@example.org"})
        ana.post("/account", data={"email": "evil@example.org", **Hidden(ben.get("/account").text).fields})
        self.assertIn("ana@example.org", ana.get("/account").text)

    def test_redirect(self):
        """5. The login leads to a foreign site"""
        for target in ("https://evil.example/", "//evil.example/", "/\\evil.example/", "javascript:alert(1)", "evil.example", "/\t/evil.example"):
            client = self.app.test_client()
            hidden = Hidden(client.get("/login").text).fields
            answer = client.post("/login", query_string={"next": target}, data={**hidden, "name": "ana", "password": "ana-password"})
            self.assertEqual((answer.status_code, answer.headers["Location"]), (303, "/account"), target)

    def test_traversal(self):
        """6. Files outside of the folder manuals"""
        for name in ("../shop.py", "/etc/hostname", str(Path("shop.py").resolve()), "x/../../shop.py", ".."):
            answer = self.visitor().get("/manual", query_string={"name": name})
            self.assertEqual(answer.status_code, 404, name)

    def test_ssrf(self):
        """7. The server asks internal services"""
        ana = self.visitor("ana")
        for address in ("http://internal.example/keys", "https://internal.example/keys", "https://169.254.169.254/latest", "https://127.0.0.1/", "https://six.example/", "https://sneaky.example/", "file:///etc/passwd", "https://evil.example/moved", "http://pictures.example/tea.png"):
            self.assertEqual(self.submit(ana, "/account", {"url": address}, "/picture").status_code, 422, address)
        self.assertEqual(self.fetched, ["https://evil.example/moved"], "only the first, public address may be asked")

    def test_upload(self):
        """8. Files that are no pictures, too large, or have a path as a name"""
        ana = self.visitor("ana")

        def upload(content, name):
            return self.submit(ana, "/account", {"photo": (io.BytesIO(content), name)}, "/upload", content_type="multipart/form-data")

        self.assertEqual([upload(b"<script>x</script>", name).status_code for name in ("x.html", "x.png")], [422, 422])
        self.assertEqual(upload(PNG + b"0" * 1_100_000, "big.png").status_code, 413)
        first, second = upload(PNG, "../shop.db"), upload(PNG, "../shop.db")
        self.assertNotEqual(first.json["address"], second.json["address"])
        self.assertNotIn("shop.db", first.json["address"])
        self.assertEqual(len(list((self.folder / "uploads").iterdir())), 2)
        self.assertEqual(self.submit(ana, "/account", {"url": "https://evil.example/page"}, "/picture").status_code, 422)

    def test_headers(self):
        """9. The headers of the second line"""
        for path in ("/search", "/comments", "/nothing"):
            headers = self.visitor().get(path).headers
            self.assertIn("default-src 'self'", headers.get("Content-Security-Policy", ""))
            self.assertEqual(headers.get("X-Content-Type-Options"), "nosniff")
            self.assertTrue(headers.get("Referrer-Policy"))
