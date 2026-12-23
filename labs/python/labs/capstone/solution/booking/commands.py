"""Commands for the people who run the application."""

import secrets
import signal
import threading
from pathlib import Path

import click
from alembic import command
from alembic.config import Config
from sqlalchemy import select, update
from sqlalchemy.exc import DBAPIError

from .accounts import digest
from .db import get_db, now
from .jobs import work_once
from .models import ApiKey, User
from .operations import heartbeat


def init_app(app):
    @app.cli.command("init-db")
    def init_db():
        """Create or update the tables."""
        config = Config()
        config.set_main_option("script_location", str(Path(__file__).parent / "migrations"))
        with app.extensions["engine"].begin() as connection:
            config.attributes["connection"] = connection
            command.upgrade(config, "head")

    @app.cli.command("make-organiser")
    @click.argument("email")
    def make_organiser(email):
        """Allow a person to create workshops."""
        if get_db().execute(update(User).where(User.email == email.lower()).values(organiser=True)).rowcount == 0:
            raise click.ClickException(f"{email} is not registered")
        get_db().commit()

    @app.cli.command("make-key")
    @click.argument("email")
    def make_key(email):
        """Print a new API key. It cannot be shown again."""
        id = get_db().scalar(select(User.id).where(User.email == email.lower()))
        if id is None:
            raise click.ClickException(f"{email} is not registered")
        key = secrets.token_urlsafe(32)
        get_db().add(ApiKey(key_hash=digest(key), user_id=id))
        get_db().commit()
        click.echo(key)

    @app.cli.command("work")
    @click.option("--once", is_flag=True, help="End when nothing is due.")
    def work(once):
        """Send waiting mails."""
        stop = threading.Event()
        if not once:
            # Finish the present job before the container ends.
            signal.signal(signal.SIGTERM, lambda *_: stop.set())
        while not stop.is_set():
            heartbeat()
            try:
                busy = work_once(app.extensions["sessions"], app.config["MAILER"], now())
            except DBAPIError as error:
                if once:
                    raise
                # The database starts again, or its tables are not there yet. Both pass.
                app.logger.warning("worker_waits_for_database", extra={"data": {"error": type(error.orig).__name__}})
                stop.wait(5)
                continue
            if not busy:
                if once:
                    return
                stop.wait(2)
