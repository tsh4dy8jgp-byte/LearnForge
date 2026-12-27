"""A small library. This file is correct. Do not change it, write tests for it.

1. GET /books lists all books by title, for everybody. ?q=... searches in the titles, and capital letters do not matter.
2. POST /books adds a book. Only librarians may do that: 401 without a login, 403 for members. An empty title is 422.
3. POST /books/<id>/loan borrows a book: 201. Without a login 401, for an unknown book 404, for a book that is out 409.
4. A person may have at most three books at the same time. The fourth is 409.
5. POST /books/<id>/return gives a book back: 204. Only the person who has it can do that. For all others it is 404.
6. GET /me/loans lists your books with the due day, 14 days after the loan. late is true from the day after the due day.
7. GET / shows all titles as a page. A title with HTML in it is shown as text.
"""

from datetime import date, timedelta

from flask import Flask, abort, current_app, render_template_string, request, session
from werkzeug.exceptions import HTTPException

USERS = {"ana": ("ana-password", "member"), "ben": ("ben-password", "member"), "lin": ("lin-password", "librarian")}
PAGE = "<!doctype html><title>Library</title><ul>{% for book in books %}<li>{{ book.title }}</li>{% endfor %}</ul>"


def create_app(config=None):
    """CLOCK is a function that returns the present day."""
    app = Flask(__name__)
    app.config.update(SECRET_KEY="only for this lab", CLOCK=date.today)
    app.config.update(config or {})
    app.extensions["books"] = {}
    app.register_error_handler(HTTPException, lambda error: ({"error": error.name}, error.code))

    def books():
        return sorted(app.extensions["books"].values(), key=lambda book: book["title"].lower())

    def user():
        return session.get("name") or abort(401)

    @app.post("/login")
    def login():
        name = request.json.get("name", "")
        if USERS.get(name, (None,))[0] != request.json.get("password"):
            abort(401)
        session.clear()
        session["name"] = name
        return "", 204

    @app.get("/")
    def index():
        return render_template_string(PAGE, books=books())

    @app.get("/books")
    def list_books():
        wanted = request.args.get("q", "").lower()
        return [{"id": book["id"], "title": book["title"], "available": book["by"] is None} for book in books() if wanted in book["title"].lower()]

    @app.post("/books")
    def add():
        name = user()
        if USERS[name][1] != "librarian":
            abort(403)
        title = str(request.json.get("title", "")).strip()
        if not title:
            abort(422)
        id = len(app.extensions["books"]) + 1
        app.extensions["books"][id] = {"id": id, "title": title, "by": None, "due": None}
        return {"id": id}, 201

    @app.post("/books/<int:id>/loan")
    def loan(id):
        name = user()
        book = app.extensions["books"].get(id) or abort(404)
        if book["by"] is not None:
            abort(409)
        if sum(other["by"] == name for other in books()) >= 3:
            abort(409)
        book.update(by=name, due=current_app.config["CLOCK"]() + timedelta(days=14))
        return {"due": book["due"].isoformat()}, 201

    @app.post("/books/<int:id>/return")
    def give_back(id):
        name = user()
        book = app.extensions["books"].get(id) or abort(404)
        if book["by"] != name:
            abort(404)
        book.update(by=None, due=None)
        return "", 204

    @app.get("/me/loans")
    def loans():
        name, today = user(), current_app.config["CLOCK"]()
        return [{"title": book["title"], "due": book["due"].isoformat(), "late": today > book["due"]} for book in books() if book["by"] == name]

    return app
