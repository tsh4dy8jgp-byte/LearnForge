"""Pages for people."""

from flask import Blueprint, abort, current_app, redirect, render_template, request, url_for

from .store import TooMany

bp = Blueprint("pages", __name__)


@bp.get("/")
def index():
    return render_template("index.html", notes=current_app.extensions["notes"].all())


@bp.post("/")
def add():
    try:
        current_app.extensions["notes"].add(request.form.get("title"))
    except ValueError:
        abort(422)
    except TooMany:
        abort(409)
    return redirect(url_for(".index"), 303)
