"""The tea shop after the repair. Each repair has a comment with its reason."""

import ipaddress
import secrets
import sqlite3
from pathlib import Path
from urllib.parse import urljoin, urlsplit

import httpx
from flask import Flask, abort, g, redirect, render_template_string, request, send_from_directory, session
from werkzeug.security import check_password_hash, generate_password_hash

HERE = Path(__file__).parent
SCHEMA = """
CREATE TABLE IF NOT EXISTS user (id INTEGER PRIMARY KEY, name TEXT UNIQUE, password TEXT, email TEXT);
CREATE TABLE IF NOT EXISTS product (id INTEGER PRIMARY KEY, name TEXT);
CREATE TABLE IF NOT EXISTS orders (id INTEGER PRIMARY KEY, user_id INTEGER REFERENCES user(id), text TEXT);
CREATE TABLE IF NOT EXISTS comment (id INTEGER PRIMARY KEY, text TEXT);
"""


def fetch(url):
    """One GET request without following redirects: (status, headers, content)."""
    response = httpx.get(url, timeout=3, follow_redirects=False)
    return response.status_code, response.headers, response.content


def resolve(host):
    """All IP addresses of a host as texts."""
    import socket
    return [item[4][0] for item in socket.getaddrinfo(host, 443, proto=socket.IPPROTO_TCP)]


def is_public(url, resolve):
    """https, and every address of the host is public. A server could still change its address between this check and
    the request, so a real shop also sends such requests from a machine that cannot reach the internal network."""
    parts = urlsplit(url)
    if parts.scheme != "https" or not parts.hostname:
        return False
    try:
        addresses = [ipaddress.ip_address(text) for text in resolve(parts.hostname)]
    except (OSError, ValueError):
        return False
    return bool(addresses) and all(address.is_global and not address.is_multicast for address in addresses)


def picture_kind(content):
    """The type from the first bytes. The name and the type sent by the visitor may be wrong."""
    if content.startswith(b"\x89PNG\r\n\x1a\n"):
        return "png"
    if content.startswith(b"\xff\xd8\xff"):
        return "jpg"
    return None


def create_app(config=None):
    app = Flask(__name__)
    app.config.update(SECRET_KEY="only for this lab", DATABASE="shop.db", UPLOADS="uploads", FETCH=fetch, RESOLVE=resolve, MAX_CONTENT_LENGTH=1_000_000)
    app.config.update(SESSION_COOKIE_HTTPONLY=True, SESSION_COOKIE_SAMESITE="Lax")
    app.config.update(config or {})
    uploads = Path(app.config["UPLOADS"]).resolve()
    uploads.mkdir(parents=True, exist_ok=True)

    with sqlite3.connect(app.config["DATABASE"]) as connection:
        connection.executescript(SCHEMA)
        if not connection.execute("SELECT 1 FROM user").fetchone():
            for name in ("ana", "ben"):
                connection.execute("INSERT INTO user (name, password, email) VALUES (?, ?, ?)", (name, generate_password_hash(f"{name}-password"), f"{name}@example.org"))
            connection.executemany("INSERT INTO product (name) VALUES (?)", [("Oolong",), ("Green tea",), ("Black tea",)])
            connection.executemany("INSERT INTO orders (user_id, text) VALUES (?, ?)", [(1, "Ana: 2 x Oolong"), (2, "Ben: 1 x Green tea")])
    connection.close()

    @app.before_request
    def open_database():
        g.db = sqlite3.connect(app.config["DATABASE"])
        g.db.row_factory = sqlite3.Row

    @app.teardown_request
    def close_database(error):
        g.db.close()

    @app.before_request
    def check_token():
        # Another site can send our cookie, but it cannot read the token in our forms.
        if "csrf" not in session:
            session["csrf"] = secrets.token_urlsafe(24)
        if request.method == "POST" and "user" in session:
            given = request.form.get("csrf") or request.headers.get("X-CSRF-Token", "")
            if not secrets.compare_digest(given.encode(), session["csrf"].encode()):
                abort(400, "The form is out of date. Please load the page again.")

    @app.after_request
    def second_line(response):
        response.headers.setdefault("Content-Security-Policy", "default-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'self'")
        response.headers.setdefault("X-Content-Type-Options", "nosniff")
        response.headers.setdefault("Referrer-Policy", "strict-origin-when-cross-origin")
        return response

    def user_id():
        return session.get("user") or abort(401)

    @app.get("/search")
    def search():
        q = request.args.get("q", "")
        # The input is a value and never a part of the command.
        rows = g.db.execute("SELECT id, name FROM product WHERE name LIKE ? ORDER BY name", (f"%{q}%",)).fetchall()
        return render_template_string("<ul>{% for row in rows %}<li>{{ row.name }}</li>{% endfor %}</ul>", rows=rows)

    @app.route("/comments", methods=["GET", "POST"])
    def comments():
        if request.method == "POST":
            g.db.execute("INSERT INTO comment (text) VALUES (?)", (request.form["text"],))
            g.db.commit()
            return redirect("/comments", 303)
        rows = g.db.execute("SELECT text FROM comment ORDER BY id").fetchall()
        return render_template_string('{% for row in rows %}<p>{{ row.text }}</p>{% endfor %}<form method="post"><input type="hidden" name="csrf" value="{{ session.csrf }}"><textarea name="text"></textarea><button>Send</button></form>', rows=rows)

    @app.route("/login", methods=["GET", "POST"])
    def login():
        if request.method == "POST":
            row = g.db.execute("SELECT id, password FROM user WHERE name = ?", (request.form["name"],)).fetchone()
            if row is None or not check_password_hash(row["password"], request.form["password"]):
                abort(401)
            session.clear()
            session["user"] = row["id"]
            # Only paths of our own site. Browsers read // and /\\ as the start of another host.
            target = request.args.get("next", "/account")
            if not target.startswith("/") or target[1:2] in ("/", "\\") or any(ord(sign) < 32 for sign in target):
                target = "/account"
            return redirect(target, 303)
        return render_template_string('<form method="post"><input name="name"><input name="password" type="password"><button>Log in</button></form>')

    @app.get("/orders/<int:id>")
    def order(id):
        # The owner belongs into the query. An order of somebody else looks like one that does not exist.
        row = g.db.execute("SELECT text FROM orders WHERE id = ? AND user_id = ?", (id, user_id())).fetchone() or abort(404)
        return render_template_string("<p>{{ text }}</p>", text=row["text"])

    @app.route("/account", methods=["GET", "POST"])
    def account():
        id = user_id()
        if request.method == "POST":
            g.db.execute("UPDATE user SET email = ? WHERE id = ?", (request.form["email"], id))
            g.db.commit()
            return redirect("/account", 303)
        email = g.db.execute("SELECT email FROM user WHERE id = ?", (id,)).fetchone()["email"]
        return render_template_string('<form method="post"><input type="hidden" name="csrf" value="{{ session.csrf }}"><input name="email" value="{{ email }}"><button>Save</button></form>', email=email)

    @app.get("/manual")
    def manual():
        # send_from_directory answers 404 for every path that leaves the folder.
        return send_from_directory(HERE / "manuals", request.args["name"], mimetype="text/plain")

    @app.post("/picture")
    def picture():
        """Load a picture from another website and show it."""
        user_id()
        url = request.form["url"]
        for _ in range(3):
            # Checked again after each redirect.
            if not is_public(url, app.config["RESOLVE"]):
                abort(422, "Please use an https address of a public website.")
            status, headers, content = app.config["FETCH"](url)
            if status not in (301, 302, 303, 307, 308):
                kind = picture_kind(content) or abort(422, "This is not a PNG or JPEG picture.")
                return content, 200, {"Content-Type": "image/png" if kind == "png" else "image/jpeg"}
            url = urljoin(url, headers["Location"])
        abort(422)

    @app.post("/upload")
    def upload():
        """Save a photo and answer with its address."""
        user_id()
        content = request.files["photo"].read()
        kind = picture_kind(content) or abort(422, "This is not a PNG or JPEG picture.")
        # A name of our own. The one from the visitor could contain a path or replace a photo of somebody else.
        name = f"{secrets.token_hex(16)}.{kind}"
        (uploads / name).write_bytes(content)
        return {"address": f"/uploads/{name}"}, 201

    @app.get("/uploads/<name>")
    def uploaded(name):
        return send_from_directory(uploads, name)

    return app
