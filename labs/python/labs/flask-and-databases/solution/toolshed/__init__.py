"""The tool shed. Start it with: flask --app toolshed run"""

import os

from flask import Flask
from werkzeug.exceptions import HTTPException

from . import db, routes


def create_app(config=None):
    app = Flask(__name__)
    app.config["DATABASE_URL"] = os.environ.get("DATABASE_URL", "sqlite:///toolshed.db")
    app.config.update(config or {})
    db.init_app(app)
    app.register_blueprint(routes.bp)
    app.register_error_handler(HTTPException, lambda error: ({"error": error.description}, error.code))
    return app
