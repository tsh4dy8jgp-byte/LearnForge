import contextlib
import io
import tempfile
import threading
import unittest
from pathlib import Path
from wsgiref.util import setup_testing_defaults
from wsgiref.validate import validator

import minihttp as m


def split(data):
    head, _, body = data.partition(b"\r\n\r\n")
    first, *lines = head.decode("latin-1").split("\r\n")
    return int(first.split()[1]), {k.lower(): v for k, v in (line.split(": ", 1) for line in lines)}, body


def raw(line, *headers, body=b""):
    return "\r\n".join([line, "Host: x", *headers]).encode("latin-1") + b"\r\n\r\n" + body


class HttpFromScratch(unittest.TestCase):
    def setUp(self):
        self.app = app = m.App()

        @app.route("/")
        def home(request):
            return "héllo " + request.query.get("q", "-")

        @app.route("/tea/<name>/size/<size>")
        def tea(request, name, size):
            return m.Response(f"{name}|{size}", content_type="text/plain")

        @app.route("/a.b", method="POST")
        def post(request):
            return m.Response(request.body, 201)

        @app.route("/a.b", method="DELETE")
        def delete(request):
            raise RuntimeError("secret detail")

        self.returned = tea

    def test_parse(self):
        """1. parse_request: all parts"""
        r = m.parse_request(raw("POST /tea%20shop/%C3%A9?q=a+b&x=%26&y= HTTP/1.1", "X-Name:  Ana ", "Content-Length: 3", body=b"abcdef"))
        self.assertEqual((r.method, r.path, r.query, r.headers["x-name"], r.body), ("POST", "/tea shop/é", {"q": "a b", "x": "&", "y": ""}, "Ana", b"abc"))

    def test_bad(self):
        """1. parse_request: refuses broken requests"""
        for data in (b"", b"GET / HTTP/1.1\r\nHost: x\r\n", raw("GET /"), raw("GET tea HTTP/1.1"), raw("get / HTTP/1.1"), raw("GET / HTTP/1.1", "nonsense"),
                     raw("POST / HTTP/1.1", "Content-Length: 9", body=b"abc"), raw("POST / HTTP/1.1", "Content-Length: -1")):
            with self.assertRaises(m.BadRequest, msg=data):
                m.parse_request(data)
        self.assertEqual(split(self.app.answer(b"nonsense\r\n\r\n"))[0], 400)

    def test_response(self):
        """2. Response: status line and the length in bytes"""
        data = m.Response("café", 404).to_bytes()
        status, headers, body = split(data)
        self.assertTrue(data.startswith(b"HTTP/1.1 404 Not Found\r\n"))
        self.assertEqual((status, headers["content-length"], body.decode()), (404, "5", "café"))

    def test_routes(self):
        """3. route: values from the path, exact patterns"""
        self.assertEqual(split(self.app.answer(raw("GET /tea/green%20tea/size/large HTTP/1.1")))[2], b"green tea|large")
        self.assertEqual(split(self.app.answer(raw("GET /?q=x HTTP/1.1")))[2].decode(), "héllo x")
        for path in ("/tea/a/b/size/large", "/tea//size/large", "/axb", "/tea/a/size/large/"):
            self.assertEqual(split(self.app.answer(raw(f"GET {path} HTTP/1.1")))[0], 404, path)
        self.assertTrue(callable(self.returned), "the decorator must return the function")

    def test_errors(self):
        """4. handle: 405 with Allow, 500 without details"""
        status, headers, _ = split(self.app.answer(raw("GET /a.b HTTP/1.1")))
        self.assertEqual((status, headers["allow"]), (405, "DELETE, POST"))
        errors = io.StringIO()
        with contextlib.redirect_stderr(errors):
            status, _, body = split(self.app.answer(raw("DELETE /a.b HTTP/1.1")))
        self.assertEqual(status, 500)
        self.assertNotIn(b"secret", body)
        self.assertIn("secret detail", errors.getvalue(), "you need the traceback yourself")

    def test_head(self):
        """5. HEAD: the headers of GET, no content"""
        status, headers, body = split(self.app.answer(raw("HEAD / HTTP/1.1")))
        self.assertEqual((status, headers["content-length"], body), (200, "8", b""))

    def test_cookies(self):
        """6. Cookies: read, set, and no headers through the back door"""
        self.assertEqual(m.Request("GET", "/", headers={"cookie": "a=1; b=x=y;  c="}).cookies, {"a": "1", "b": "x=y", "c": ""})
        self.assertEqual(m.Request("GET", "/").cookies, {})
        response = m.Response("x")
        response.set_cookie("id", "7", max_age=60)
        cookie = split(response.to_bytes())[1]["set-cookie"]
        self.assertTrue(cookie.startswith("id=7;"))
        for part in ("HttpOnly", "SameSite=Lax", "Path=/", "Max-Age=60"):
            self.assertIn(part, cookie)
        for value in ("a;b", "a\r\nX: y"):
            with self.assertRaises(ValueError):
                response.set_cookie("id", value)

    def test_static(self):
        """7. static: type, ETag, 304, and nothing outside the folder"""
        with tempfile.TemporaryDirectory() as folder:
            Path(folder, "site").mkdir()
            Path(folder, "site-secret").mkdir()
            Path(folder, "site", "a.css").write_text("x", encoding="utf-8")
            Path(folder, "site-secret", "b.txt").write_text("secret", encoding="utf-8")

            def get(name, **headers):
                return split(m.static(Path(folder, "site"), name, m.Request("GET", "/", headers=headers)).to_bytes())

            status, headers, body = get("a.css")
            self.assertEqual((status, headers["content-type"], body), (200, "text/css", b"x"))
            self.assertEqual(get("a.css", **{"if-none-match": headers["etag"]})[0::2], (304, b""))
            Path(folder, "site", "a.css").write_text("y", encoding="utf-8")
            self.assertEqual(get("a.css", **{"if-none-match": headers["etag"]})[0], 200)
            for name in ("../site-secret/b.txt", "missing.css", ".", str(Path(folder, "site-secret", "b.txt"))):
                self.assertEqual(get(name)[0], 404, name)

    def test_wsgi(self):
        """8. wsgi: follows the standard"""
        def call(method, path, body=b"", query=""):
            environ, seen = {}, {}
            setup_testing_defaults(environ)
            environ |= {"REQUEST_METHOD": method, "PATH_INFO": path.encode().decode("latin-1"), "QUERY_STRING": query, "CONTENT_LENGTH": str(len(body)), "wsgi.input": io.BytesIO(body)}
            result = validator(self.app.wsgi)(environ, lambda status, headers, error=None: seen.update(status=status, headers=dict(headers)) or (lambda data: None))
            content = b"".join(result)
            result.close()
            return seen["status"], seen["headers"], content

        self.assertEqual(call("GET", "/", query="q=1")[0::2], ("200 OK", "héllo 1".encode()))
        self.assertEqual(call("GET", "/tea/ü/size/s")[2].decode(), "ü|s")
        self.assertEqual(call("POST", "/a.b", b"abc")[0::2], ("201 Created", b"abc"))

    def test_real(self):
        """8. A real client can talk to it"""
        import http.client
        import socket

        server = socket.create_server(("127.0.0.1", 0))
        self.addCleanup(server.close)

        def once():
            connection, _ = server.accept()
            with connection:
                connection.sendall(self.app.answer(m.receive(connection)))

        threading.Thread(target=once, daemon=True).start()
        client = http.client.HTTPConnection("127.0.0.1", server.getsockname()[1], timeout=5)
        client.request("POST", "/a.b", body=b"x" * 100_000)
        answer = client.getresponse()
        self.assertEqual((answer.status, len(answer.read())), (201, 100_000))
        client.close()
