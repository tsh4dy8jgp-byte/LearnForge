"""Register, log in and log out, and the token against forged requests."""

import hashlib
import secrets
from datetime import timedelta
from functools import wraps

from flask import Blueprint, abort, g, redirect, render_template, request, session, url_for
from sqlalchemy import delete, func, select
from sqlalchemy.exc import IntegrityError
from werkzeug.security import check_password_hash, generate_password_hash

from .db import get_db, now
from .models import Login, LoginFailure, User

bp = Blueprint("accounts", __name__)
WEEK, TEN_MINUTES = timedelta(days=7), timedelta(minutes=10)
# Checked for unknown addresses, so that both answers take the same time.
DUMMY = generate_password_hash(secrets.token_hex(8))


def digest(value):
    return hashlib.sha256(value.encode()).hexdigest()


def init_app(app):
    @app.before_request
    def load_user():
        """Read the user from the session, and refuse forms without the token."""
        g.user = None
        if request.path.startswith("/api/") or request.endpoint in ("health", "static"):
            return
        if "csrf" not in session:
            session["csrf"] = secrets.token_urlsafe(24)
        if token := session.get("login"):
            g.user = get_db().scalar(select(User).join(Login, Login.user_id == User.id).where(Login.token_hash == digest(token), Login.expires > now()))
        if request.method == "POST" and not secrets.compare_digest(request.form.get("csrf", "").encode(), session["csrf"].encode()):
            abort(400, "The form is out of date. Please load the page again.")

    app.jinja_env.globals["user"] = lambda: g.get("user")


def login_required(view):
    @wraps(view)
    def wrapper(*args, **kwargs):
        if g.user is None:
            abort(401, "Please log in first.")
        return view(*args, **kwargs)

    return wrapper


def organiser_required(view):
    @login_required
    @wraps(view)
    def wrapper(*args, **kwargs):
        if not g.user.organiser:
            abort(403, "Only organisers may do this.")
        return view(*args, **kwargs)

    return wrapper


def read_form():
    return request.form.get("email", "").strip().lower(), request.form.get("password", "")


@bp.route("/register", methods=["GET", "POST"])
def register():
    if request.method == "GET":
        return render_template("register.html", errors={}, email="")
    email, password = read_form()
    errors = {}
    if "@" not in email.strip("@") or len(email) > 200:
        errors["email"] = "Please enter a mail address."
    if len(password) < 12:
        errors["password"] = "Please use at least 12 characters."
    status = 422
    if not errors:
        get_db().add(User(email=email, password_hash=generate_password_hash(password)))
        try:
            get_db().commit()
            return redirect(url_for(".login"), 303)
        except IntegrityError:
            get_db().rollback()
            errors["email"], status = "This address is registered already.", 409
    return render_template("register.html", errors=errors, email=email), status


@bp.route("/login", methods=["GET", "POST"])
def login():
    if request.method == "GET":
        return render_template("login.html", email="", error=None)
    db, (email, password), time = get_db(), read_form(), now()
    if db.scalar(select(func.count(LoginFailure.id)).where(LoginFailure.email == email, LoginFailure.time > time - TEN_MINUTES)) >= 5:
        abort(429, "Too many tries. Please wait ten minutes.")
    user = db.scalar(select(User).where(User.email == email))
    if not check_password_hash(user.password_hash if user else DUMMY, password) or user is None:
        db.add(LoginFailure(email=email[:200], time=time))
        db.commit()
        return render_template("login.html", email=email, error="Address or password is wrong."), 401
    token = secrets.token_urlsafe(32)
    db.add(Login(token_hash=digest(token), user_id=user.id, expires=time + WEEK))
    db.commit()
    session.clear()
    session["login"] = token
    return redirect(url_for("pages.index"), 303)


@bp.post("/logout")
def logout():
    if token := session.get("login"):
        get_db().execute(delete(Login).where(Login.token_hash == digest(token)))
        get_db().commit()
    session.clear()
    return redirect(url_for("pages.index"), 303)
