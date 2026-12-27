"""The interface for programs."""

from flask import Blueprint, current_app, request

from .store import TooMany

bp = Blueprint("api", __name__, url_prefix="/api")


@bp.errorhandler(ValueError)
def invalid(error):
    return {"error": str(error)}, 422


@bp.errorhandler(TooMany)
def full(error):
    return {"error": str(error)}, 409


@bp.errorhandler(KeyError)
def unknown(error):
    return {"error": "not found"}, 404


@bp.get("/notes")
def index():
    return [{"id": id, "title": title} for id, title in current_app.extensions["notes"].all()]


@bp.post("/notes")
def add():
    id, title = current_app.extensions["notes"].add(request.get_json().get("title"))
    return {"id": id, "title": title}, 201


@bp.delete("/notes/<int:id>")
def remove(id):
    current_app.extensions["notes"].remove(id)
    return "", 204
