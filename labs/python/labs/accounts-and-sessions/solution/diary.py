"""A diary for many people that stays private. Start it with: flask --app diary run"""

import hashlib
import re
import secrets
import time
from functools import wraps

from flask import Flask, abort, current_app, g, request
from sqlalchemy import ForeignKey, String, create_engine, delete, func, select
from sqlalchemy.exc import IntegrityError
from sqlalchemy.orm import DeclarativeBase, Mapped, Session, mapped_column
from sqlalchemy.pool import StaticPool
from werkzeug.exceptions import HTTPException
from werkzeug.security import check_password_hash, generate_password_hash

WEEK, TEN_MINUTES = 7 * 24 * 3600, 600
COMMON = {"password1234", "123456789012", "qwertyuiop12", "iloveyou1234"}


class Base(DeclarativeBase):
    pass


class User(Base):
    __tablename__ = "user"
    id: Mapped[int] = mapped_column(primary_key=True)
    email: Mapped[str] = mapped_column(String(200), unique=True)
    password_hash: Mapped[str]
    role: Mapped[str] = mapped_column(default="member")


class Login(Base):
    """One row for each session. The table never holds the token itself."""

    __tablename__ = "login"
    id: Mapped[int] = mapped_column(primary_key=True)
    token_hash: Mapped[str] = mapped_column(unique=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"), index=True)
    expires: Mapped[float]


class Failure(Base):
    __tablename__ = "failure"
    id: Mapped[int] = mapped_column(primary_key=True)
    email: Mapped[str] = mapped_column(index=True)
    time: Mapped[float]


class Entry(Base):
    __tablename__ = "entry"
    id: Mapped[int] = mapped_column(primary_key=True)
    user_id: Mapped[int] = mapped_column(ForeignKey("user.id"), index=True)
    text: Mapped[str]


def create_app(config=None):
    app = Flask(__name__)
    app.config.update(CLOCK=time.time, DATABASE_URL="sqlite://", HASH_METHOD="scrypt")
    app.config.update(config or {})
    options = {"poolclass": StaticPool, "connect_args": {"check_same_thread": False}} if app.config["DATABASE_URL"] == "sqlite://" else {}
    engine = app.extensions["engine"] = create_engine(app.config["DATABASE_URL"], **options)
    Base.metadata.create_all(engine)
    # The hash for people who do not exist. It makes both answers take the same time.
    app.extensions["dummy_hash"] = generate_password_hash(secrets.token_hex(8), app.config["HASH_METHOD"])

    @app.before_request
    def open_session():
        g.db = Session(engine)

    @app.teardown_request
    def close_session(error):
        g.db.close()

    app.register_error_handler(HTTPException, lambda error: ({"error": error.description}, error.code))
    for rule, method, view in ROUTES:
        app.add_url_rule(rule, methods=[method], view_func=view, endpoint=view.__name__)
    return app


def fields(*names):
    """The named texts from the JSON of the request. 422 if one is missing, empty or not a text."""
    data = request.get_json()
    values = [data.get(name) if isinstance(data, dict) else None for name in names]
    if not all(isinstance(value, str) and value.strip() for value in values):
        abort(422, f"needed: {', '.join(names)}")
    return values


def digest(token):
    return hashlib.sha256(token.encode()).hexdigest()


def check_new_password(password):
    """422 for fewer than 12 characters and for a password in COMMON, whatever the case."""
    # lab:begin
    if len(password) < 12 or password.lower() in COMMON:
        abort(422, "please choose a longer or less common password")
    # lab:end


def register():
    """201 with the id. The address is stored in lower case and without spaces at the ends. 409 if it is known."""
    # lab:begin generate_password_hash(password, current_app.config["HASH_METHOD"])
    email, password = fields("email", "password")
    email = email.strip().lower()
    if not re.fullmatch(r"[^@\s]+@[^@\s]+", email):
        abort(422, "this is not an address")
    check_new_password(password)
    user = User(email=email, password_hash=generate_password_hash(password, current_app.config["HASH_METHOD"]))
    g.db.add(user)
    try:
        g.db.commit()
    except IntegrityError:
        g.db.rollback()
        abort(409, "this address is registered already")
    return {"id": user.id}, 201
    # lab:end


def login():
    """200 and the cookie "session", 401 for a wrong password or an unknown address, 429 after five failures in ten minutes."""
    # lab:begin Count failures first. Always calculate a hash. Then store a new Login and set the cookie: httponly, secure, samesite.
    email, password = fields("email", "password")
    email, now = email.strip().lower(), current_app.config["CLOCK"]()
    recent = select(func.count(Failure.id)).where(Failure.email == email, Failure.time > now - TEN_MINUTES)
    if g.db.scalar(recent) >= 5:
        abort(429, "too many tries, please wait")
    user = g.db.scalar(select(User).where(User.email == email))
    if not check_password_hash(user.password_hash if user else current_app.extensions["dummy_hash"], password) or user is None:
        g.db.add(Failure(email=email, time=now))
        g.db.commit()
        abort(401, "address or password is wrong")
    token = secrets.token_urlsafe(32)
    g.db.add(Login(token_hash=digest(token), user_id=user.id, expires=now + WEEK))
    g.db.commit()
    response = current_app.make_response({"id": user.id})
    response.set_cookie("session", token, max_age=WEEK, httponly=True, secure=True, samesite="Lax")
    return response
    # lab:end


def login_required(view):
    """Fill g.user and g.login from the cookie, or answer 401."""

    @wraps(view)
    def wrapper(*args, **kwargs):
        # lab:begin
        query = select(Login).where(Login.token_hash == digest(request.cookies.get("session", "")), Login.expires > current_app.config["CLOCK"]())
        g.login = g.db.scalar(query)
        if g.login is None:
            abort(401, "please log in")
        g.user = g.db.get(User, g.login.user_id)
        # lab:end
        return view(*args, **kwargs)

    return wrapper


@login_required
def logout():
    """204. The row disappears, so the token is worthless, and the cookie is deleted."""
    # lab:begin
    g.db.delete(g.login)
    g.db.commit()
    response = current_app.make_response(("", 204))
    response.delete_cookie("session")
    return response
    # lab:end


@login_required
def change_password():
    """204 for {"old", "new"}. 403 if the old password is wrong. All other sessions of the user end, this one goes on."""
    # lab:begin
    old, new = fields("old", "new")
    if not check_password_hash(g.user.password_hash, old):
        abort(403, "the old password is wrong")
    check_new_password(new)
    g.user.password_hash = generate_password_hash(new, current_app.config["HASH_METHOD"])
    g.db.execute(delete(Login).where(Login.user_id == g.user.id, Login.id != g.login.id))
    g.db.commit()
    return "", 204
    # lab:end


def own_entry(id):
    """The entry, if it belongs to g.user. Otherwise 404, so that nobody learns that it exists."""
    # lab:begin
    return g.db.scalar(select(Entry).where(Entry.id == id, Entry.user_id == g.user.id)) or abort(404)
    # lab:end


@login_required
def list_entries():
    """[{"id", "text"}] of the user, newest first."""
    # lab:begin
    return [{"id": entry.id, "text": entry.text} for entry in g.db.scalars(select(Entry).where(Entry.user_id == g.user.id).order_by(Entry.id.desc()))]
    # lab:end


@login_required
def add_entry():
    # lab:begin 201 with id and text
    entry = Entry(user_id=g.user.id, text=fields("text")[0])
    g.db.add(entry)
    g.db.commit()
    return {"id": entry.id, "text": entry.text}, 201
    # lab:end


@login_required
def show_entry(id):
    entry = own_entry(id)
    return {"id": entry.id, "text": entry.text}


@login_required
def change_entry(id):
    entry = own_entry(id)
    entry.text = fields("text")[0]
    g.db.commit()
    return {"id": entry.id, "text": entry.text}


@login_required
def delete_entry(id):
    """204. The owner and administrators may delete."""
    # lab:begin
    entry = g.db.get(Entry, id) if g.user.role == "admin" else own_entry(id)
    if entry is None:
        abort(404)
    g.db.delete(entry)
    g.db.commit()
    return "", 204
    # lab:end


ROUTES = [
    ("/register", "POST", register), ("/login", "POST", login), ("/logout", "POST", logout), ("/password", "POST", change_password),
    ("/entries", "GET", list_entries), ("/entries", "POST", add_entry),
    ("/entries/<int:id>", "GET", show_entry), ("/entries/<int:id>", "PUT", change_entry), ("/entries/<int:id>", "DELETE", delete_entry),
]
