"""One session for each request."""

from flask import current_app, g
from sqlalchemy import create_engine
from sqlalchemy.orm import sessionmaker

from .models import Base


def init_app(app):
    """Create the engine from DATABASE_URL, store engine and session factory in app.extensions, register teardown and the command init-db."""
    # lab:begin app.extensions["engine"] and app.extensions["sessions"]. The command calls Base.metadata.create_all(engine).
    engine = create_engine(app.config["DATABASE_URL"])
    app.extensions["engine"], app.extensions["sessions"] = engine, sessionmaker(engine)
    app.teardown_appcontext(close_db)

    @app.cli.command("init-db")
    def init_db():
        """Create the tables."""
        Base.metadata.create_all(engine)
    # lab:end


def get_db():
    """The session of this request. The first call opens it."""
    # lab:begin
    if "db" not in g:
        g.db = current_app.extensions["sessions"]()
    return g.db
    # lab:end


def close_db(error=None):
    # lab:begin
    if session := g.pop("db", None):
        session.close()
    # lab:end
