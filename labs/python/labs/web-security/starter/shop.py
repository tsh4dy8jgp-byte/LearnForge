"""A tea shop full of security holes. FOR THIS LAB ONLY: never put it on a network.

Find the holes, reproduce them, and repair each cause. Visitors must not notice a change.
"""

import sqlite3
from pathlib import Path

import httpx
from flask import Flask, abort, g, redirect, render_template_string, request, session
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


def create_app(config=None):
    app = Flask(__name__)
    app.config.update(SECRET_KEY="only for this lab", DATABASE="shop.db", UPLOADS="uploads", FETCH=fetch, RESOLVE=resolve)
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

    def user_id():
        return session.get("user") or abort(401)

    @app.get("/search")
    def search():
        q = request.args.get("q", "")
        rows = g.db.execute("SELECT id, name FROM product WHERE name LIKE '%" + q + "%' ORDER BY name").fetchall()
        return render_template_string("<ul>{% for row in rows %}<li>{{ row.name }}</li>{% endfor %}</ul>", rows=rows)

    @app.route("/comments", methods=["GET", "POST"])
    def comments():
        if request.method == "POST":
            g.db.execute("INSERT INTO comment (text) VALUES (?)", (request.form["text"],))
            g.db.commit()
            return redirect("/comments", 303)
        rows = g.db.execute("SELECT text FROM comment ORDER BY id").fetchall()
        return render_template_string('{% for row in rows %}<p>{{ row.text|safe }}</p>{% endfor %}<form method="post"><textarea name="text"></textarea><button>Send</button></form>', rows=rows)

    @app.route("/login", methods=["GET", "POST"])
    def login():
        if request.method == "POST":
            row = g.db.execute("SELECT id, password FROM user WHERE name = ?", (request.form["name"],)).fetchone()
            if row is None or not check_password_hash(row["password"], request.form["password"]):
                abort(401)
            session["user"] = row["id"]
            return redirect(request.args.get("next", "/account"), 303)
        return render_template_string('<form method="post"><input name="name"><input name="password" type="password"><button>Log in</button></form>')

    @app.get("/orders/<int:id>")
    def order(id):
        user_id()
        row = g.db.execute("SELECT text FROM orders WHERE id = ?", (id,)).fetchone() or abort(404)
        return render_template_string("<p>{{ text }}</p>", text=row["text"])

    @app.route("/account", methods=["GET", "POST"])
    def account():
        id = user_id()
        if request.method == "POST":
            g.db.execute("UPDATE user SET email = ? WHERE id = ?", (request.form["email"], id))
            g.db.commit()
            return redirect("/account", 303)
        email = g.db.execute("SELECT email FROM user WHERE id = ?", (id,)).fetchone()["email"]
        return render_template_string('<form method="post"><input name="email" value="{{ email }}"><button>Save</button></form>', email=email)

    @app.get("/manual")
    def manual():
        path = HERE / "manuals" / request.args["name"]
        if not path.is_file():
            abort(404)
        return path.read_text(encoding="utf-8"), 200, {"Content-Type": "text/plain; charset=utf-8"}

    @app.post("/picture")
    def picture():
        """Load a picture from another website and show it."""
        user_id()
        url = request.form["url"]
        for _ in range(3):
            status, headers, content = app.config["FETCH"](url)
            if status not in (301, 302, 303, 307, 308):
                return content, 200, {"Content-Type": "image/png"}
            url = headers["Location"]
        abort(422)

    @app.post("/upload")
    def upload():
        """Save a photo and answer with its address."""
        user_id()
        file = request.files["photo"]
        file.save(uploads / file.filename)
        return {"address": f"/uploads/{file.filename}"}, 201

    @app.get("/uploads/<name>")
    def uploaded(name):
        path = uploads / name
        if not path.is_file():
            abort(404)
        kind = "text/html" if name.endswith(".html") else "image/png"
        return path.read_bytes(), 200, {"Content-Type": kind}

    return app
