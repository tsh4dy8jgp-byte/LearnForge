"""A small tea list. It travels through all stops about containers and Kubernetes. You do not have to change it.

Settings from the environment: DATABASE_URL, APP_VERSION and GREETING.
"""

import os
import socket
import time

from flask import Flask, request
from sqlalchemy import String, create_engine, select, text
from sqlalchemy.exc import IntegrityError, SQLAlchemyError
from sqlalchemy.orm import DeclarativeBase, Mapped, Session, mapped_column
from sqlalchemy.pool import StaticPool


class Base(DeclarativeBase):
    pass


class Tea(Base):
    __tablename__ = "tea"
    id: Mapped[int] = mapped_column(primary_key=True)
    name: Mapped[str] = mapped_column(String(80), unique=True)


def create_app():
    app = Flask(__name__)
    url = os.environ.get("DATABASE_URL", "sqlite://")
    if url == "sqlite://":  # in memory, only for trying things out
        engine = create_engine(url, poolclass=StaticPool, connect_args={"check_same_thread": False})
        Base.metadata.create_all(engine)
    else:
        engine = create_engine(url, pool_pre_ping=True, connect_args={"connect_timeout": 2} if url.startswith("postgresql") else {})

    @app.get("/")
    def index():
        return {"greeting": os.environ.get("GREETING", "Hello"), "version": os.environ.get("APP_VERSION", "dev"), "host": socket.gethostname()}

    @app.get("/teas")
    def teas():
        with Session(engine) as session:
            return list(session.scalars(select(Tea.name).order_by(Tea.name)))

    @app.post("/teas")
    def add():
        name = str(request.get_json().get("name", "")).strip()
        if not 1 <= len(name) <= 80:
            return {"error": "name must have 1 to 80 characters"}, 422
        with Session(engine) as session:
            session.add(Tea(name=name))
            try:
                session.commit()
            except IntegrityError:
                return {"error": "this tea exists already"}, 409
        return {"name": name}, 201

    @app.get("/slow/<int:seconds>")
    def slow(seconds):
        """Takes its time. Good for watching what happens to open requests."""
        time.sleep(min(seconds, 20))
        return {"slept": min(seconds, 20)}

    @app.get("/health/live")
    def live():
        return {"status": "ok"}

    @app.get("/health/ready")
    def ready():
        try:
            with Session(engine) as session:
                session.execute(text("SELECT 1"))
        except SQLAlchemyError as error:
            app.logger.warning("not ready: %s", type(error).__name__)
            return {"status": "no database"}, 503
        return {"status": "ok"}

    @app.cli.command("init-db")
    def init_db():
        """Create the tables that are missing."""
        Base.metadata.create_all(engine)
        print("tables are ready")

    return app
