"""The restructured application. Start it with: flask --app notes run"""

import os

import click
from flask import Flask

from . import api, pages, settings
from .store import NoteStore


def create_app(config=None):
    """Build an app. config overrides the values from the environment."""
    app = Flask(__name__)
    app.config.update(settings.load(config or {}, os.environ))
    app.extensions["notes"] = NoteStore(app.config["MAX_NOTES"])
    app.register_blueprint(pages.bp)
    app.register_blueprint(api.bp)

    @app.cli.command("seed")
    @click.argument("count", type=int)
    def seed(count):
        """Add example notes."""
        for n in range(1, count + 1):
            app.extensions["notes"].add(f"Example {n}")
        click.echo(f"{count} notes added")

    return app
