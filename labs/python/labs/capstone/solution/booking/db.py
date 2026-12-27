"""One session for each request."""

from datetime import UTC

from flask import current_app, g
from sqlalchemy import create_engine
from sqlalchemy.orm import sessionmaker


def init_app(app):
    engine = create_engine(app.config["DATABASE_URL"], pool_pre_ping=True)
    app.extensions["engine"], app.extensions["sessions"] = engine, sessionmaker(engine, expire_on_commit=False)
    app.teardown_appcontext(close_db)


def get_db():
    if "db" not in g:
        g.db = current_app.extensions["sessions"]()
    return g.db


def close_db(error=None):
    if session := g.pop("db", None):
        session.close()


def now():
    """The present time in UTC without a time zone, as it is stored."""
    return current_app.config["CLOCK"]().astimezone(UTC).replace(tzinfo=None)
