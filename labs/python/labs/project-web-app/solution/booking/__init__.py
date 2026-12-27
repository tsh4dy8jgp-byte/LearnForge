"""Workshop booking. The contract is in README.md."""

import logging
import os
from datetime import UTC, datetime

from flask import Flask, g, render_template, request
from werkzeug.exceptions import HTTPException

from . import accounts, api, commands, db, pages
from .service import Conflict, Unknown


class LogMailer:
    """Writes mails to the log. Good for development."""

    def send(self, to, subject, text, key):
        logging.getLogger("booking.mail").info("to=%s subject=%s key=%s", to, subject, key)


def create_app(config=None):
    app = Flask(__name__)
    app.config.from_mapping(
        SECRET_KEY=os.environ.get("SECRET_KEY"),
        DATABASE_URL=os.environ.get("DATABASE_URL", "sqlite:///booking.db"),
        HTTPS=os.environ.get("HTTPS") == "1",
        CLOCK=lambda: datetime.now(UTC),
        MAILER=LogMailer(),
        MAX_CONTENT_LENGTH=100_000,
    )
    app.config.update(config or {})
    if not app.config["SECRET_KEY"]:
        raise RuntimeError("missing setting: SECRET_KEY")
    app.config.update(SESSION_COOKIE_HTTPONLY=True, SESSION_COOKIE_SAMESITE="Lax", SESSION_COOKIE_SECURE=app.config["HTTPS"])

    db.init_app(app)
    commands.init_app(app)
    accounts.init_app(app)
    app.register_blueprint(accounts.bp)
    app.register_blueprint(pages.bp)
    app.register_blueprint(api.bp)

    def show_error(status, title, text):
        if request.path.startswith("/api/"):
            return api.problem(status, title)
        return render_template("error.html", status=status, title=title, text=text), status

    @app.errorhandler(HTTPException)
    def http_error(error):
        return show_error(error.code, error.name, error.description)

    @app.errorhandler(Conflict)
    def conflict(error):
        return show_error(409, "This is not possible", str(error))

    @app.errorhandler(Unknown)
    def unknown(error):
        return show_error(404, "Not found", str(error))

    @app.after_request
    def security_headers(response):
        response.headers.setdefault("Content-Security-Policy", "default-src 'self'; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'")
        response.headers.setdefault("X-Content-Type-Options", "nosniff")
        response.headers.setdefault("Referrer-Policy", "strict-origin-when-cross-origin")
        if g.get("user"):
            response.headers.setdefault("Cache-Control", "private, no-cache")
        return response

    @app.get("/health")
    def health():
        return {"status": "ok"}

    return app
