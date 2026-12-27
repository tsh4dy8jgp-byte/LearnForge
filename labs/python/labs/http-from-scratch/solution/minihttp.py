"""A tiny web framework. Start it with python minihttp.py and open http://127.0.0.1:8000"""

import hashlib
import html
import mimetypes
import re
import socket
import sys
import traceback
from dataclasses import dataclass, field
from http import HTTPStatus
from pathlib import Path
from urllib.parse import parse_qsl, unquote


class BadRequest(ValueError):
    """The bytes are not a request that we understand."""


@dataclass
class Request:
    method: str
    path: str  # decoded, without the query
    query: dict[str, str] = field(default_factory=dict)
    headers: dict[str, str] = field(default_factory=dict)  # names in lower case
    body: bytes = b""

    @property
    def cookies(self):
        """The header cookie: "a=1; b=two" becomes {"a": "1", "b": "two"}."""
        # lab:begin
        pairs = (part.strip().partition("=") for part in self.headers.get("cookie", "").split(";"))
        return {name: value for name, sign, value in pairs if sign}
        # lab:end


def parse_request(data):
    """Read a complete request from bytes. Raise BadRequest if a part is missing or makes no sense."""
    # lab:begin Split at the first empty line. The first line has three parts. decode("latin-1") never fails for headers.
    head, separator, body = data.partition(b"\r\n\r\n")
    if not separator:
        raise BadRequest("the headers have no end")
    first, *lines = head.decode("latin-1").split("\r\n")
    match = re.fullmatch(r"([A-Z]+) (/\S*) HTTP/1\.[01]", first)
    if not match:
        raise BadRequest("the first line is wrong")
    headers = {}
    for line in lines:
        name, sign, value = line.partition(":")
        if not sign or not name or name != name.strip():
            raise BadRequest(f"a header is wrong: {line!r}")
        headers[name.lower()] = value.strip()
    length = headers.get("content-length", "0")
    if not length.isdecimal() or len(body) < int(length):
        raise BadRequest("the content is not complete")
    path, _, query = match[2].partition("?")
    return Request(match[1], unquote(path), dict(parse_qsl(query, keep_blank_values=True)), headers, body[: int(length)])
    # lab:end


class Response:
    def __init__(self, body="", status=200, content_type="text/html; charset=utf-8"):
        self.body = body.encode() if isinstance(body, str) else body
        self.status = status
        self.headers = [("Content-Type", content_type)]

    def set_cookie(self, name, value, max_age=None):
        """Set-Cookie with Path=/, HttpOnly and SameSite=Lax, and Max-Age if it is given."""
        # lab:begin Raise ValueError if the value contains ; , or a line break. It would add headers of its own.
        if re.search(r"[;,\s]", name + value):
            raise ValueError("not allowed in a cookie")
        age = f"; Max-Age={max_age}" if max_age is not None else ""
        self.headers.append(("Set-Cookie", f"{name}={value}; Path=/; HttpOnly; SameSite=Lax{age}"))
        # lab:end

    def to_bytes(self, with_body=True):
        """The whole response. Content-Length counts bytes, also when the body is left out for HEAD."""
        # lab:begin HTTPStatus(404).phrase is "Not Found". Add Connection: close.
        lines = [f"HTTP/1.1 {self.status} {HTTPStatus(self.status).phrase}", *(f"{name}: {value}" for name, value in self.headers)]
        if self.status != 304:
            lines.append(f"Content-Length: {len(self.body)}")
        lines.append("Connection: close")
        return "\r\n".join(lines).encode("latin-1") + b"\r\n\r\n" + (self.body if with_body else b"")
        # lab:end


class App:
    def __init__(self):
        self.routes = []  # (method, pattern, function)

    def route(self, path, method="GET"):
        """@app.route("/tea/<name>") passes the part of the path as the argument name. A part contains no slash."""
        # lab:begin Turn "<name>" into the group (?P<name>[^/]+). re.escape protects the rest. Return the function unchanged.
        parts = re.split(r"<(\w+)>", path)
        pattern = "".join(f"(?P<{part}>[^/]+)" if n % 2 else re.escape(part) for n, part in enumerate(parts))

        def register(function):
            self.routes.append((method, re.compile(pattern), function))
            return function

        return register
        # lab:end

    def handle(self, request):
        """Find the route and call function(request, **values). A text becomes a Response.

        404: no route fits. 405: only other methods fit, the header Allow lists them. HEAD uses the route for GET.
        500: the function raised an error. The traceback goes to stderr and not to the visitor.
        """
        # lab:begin Collect the methods of all routes whose pattern fits.
        fitting = {method: (function, match) for method, pattern, function in reversed(self.routes) if (match := pattern.fullmatch(request.path))}
        if not fitting:
            return Response("<h1>Not found</h1>", 404)
        method = "GET" if request.method == "HEAD" else request.method
        if method not in fitting:
            response = Response("<h1>Method not allowed</h1>", 405)
            response.headers.append(("Allow", ", ".join(sorted(fitting))))
            return response
        function, match = fitting[method]
        try:
            result = function(request, **match.groupdict())
            return result if isinstance(result, Response) else Response(result)
        except Exception:
            traceback.print_exc()
            return Response("<h1>Something went wrong</h1>", 500)
        # lab:end

    def answer(self, data):
        """From the bytes of a request to the bytes of the response. A broken request gives 400."""
        # lab:begin
        try:
            request = parse_request(data)
        except BadRequest as error:
            return Response(f"<h1>Bad request</h1><p>{html.escape(str(error))}</p>", 400).to_bytes()
        return self.handle(request).to_bytes(with_body=request.method != "HEAD")
        # lab:end

    def wsgi(self, environ, start_response):
        """The same App for any WSGI server."""
        # lab:begin Headers are in environ as HTTP_NAME. PATH_INFO is decoded as latin-1, so encode and decode it once.
        length = int(environ.get("CONTENT_LENGTH") or 0)
        headers = {key[5:].replace("_", "-").lower(): value for key, value in environ.items() if key.startswith("HTTP_")}
        path = environ.get("PATH_INFO", "/").encode("latin-1").decode("utf-8", "replace")
        query = dict(parse_qsl(environ.get("QUERY_STRING", ""), keep_blank_values=True))
        request = Request(environ["REQUEST_METHOD"], path, query, headers, environ["wsgi.input"].read(length) if length else b"")
        response = self.handle(request)
        start_response(f"{response.status} {HTTPStatus(response.status).phrase}", [*response.headers, ("Content-Length", str(len(response.body)))])
        return [b"" if request.method == "HEAD" else response.body]
        # lab:end


def static(folder, name, request):
    """Send a file from the folder with an ETag. 304 if the browser has this version. 404 if it is missing or outside of the folder."""
    # lab:begin resolve() and is_relative_to(). The ETag is a hash of the content in double quotes.
    root = Path(folder).resolve()
    path = (root / name).resolve()
    if not path.is_relative_to(root) or not path.is_file():
        return Response("<h1>Not found</h1>", 404)
    content = path.read_bytes()
    tag = f'"{hashlib.sha256(content).hexdigest()[:16]}"'
    known = request.headers.get("if-none-match") == tag
    response = Response(b"" if known else content, 304 if known else 200, mimetypes.guess_type(path.name)[0] or "application/octet-stream")
    response.headers.append(("ETag", tag))
    return response
    # lab:end


def receive(connection, limit=1_000_000):
    """Read until the headers and the announced content are there."""
    data = b""
    while len(data) < limit:
        chunk = connection.recv(65536)
        data += chunk
        head, separator, body = data.partition(b"\r\n\r\n")
        length = re.search(rb"\r\ncontent-length: *(\d+)", head, re.I)
        if not chunk or separator and len(body) >= int(length[1] if length else 0):
            break
    return data


def serve(app, port=8000):
    with socket.create_server(("127.0.0.1", port)) as server:
        print(f"http://127.0.0.1:{port}  (stop with Ctrl+C)")
        while True:
            connection, _ = server.accept()
            with connection:
                connection.settimeout(5)
                try:
                    if data := receive(connection):
                        connection.sendall(app.answer(data))
                except OSError as error:
                    print("connection:", error, file=sys.stderr)


app = App()


@app.route("/")
def home(request):
    visits = int(request.cookies.get("visits", "0") if request.cookies.get("visits", "0").isdecimal() else 0) + 1
    response = Response(f'<!doctype html><title>Tea</title><link rel="stylesheet" href="/static/site.css"><h1>Tea shop</h1><p>Visit number {visits}</p><a href="/tea/green">Green tea</a>')
    response.set_cookie("visits", str(visits), max_age=3600)
    return response


@app.route("/tea/<name>")
def tea(request, name):
    return f"<h1>{html.escape(name)}</h1>"


@app.route("/static/<name>")
def files(request, name):
    return static(Path(__file__).with_name("static"), name, request)


if __name__ == "__main__":
    serve(app)
