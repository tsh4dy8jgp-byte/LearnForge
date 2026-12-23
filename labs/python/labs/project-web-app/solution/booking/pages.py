"""Pages for people."""

from datetime import datetime

from flask import Blueprint, abort, g, redirect, render_template, request, url_for

from . import service
from .accounts import login_required, organiser_required
from .db import get_db, now
from .models import Workshop

bp = Blueprint("pages", __name__)


@bp.get("/")
def index():
    return render_template("index.html", workshops=get_db().execute(service.coming(now()).order_by(Workshop.starts, Workshop.id).limit(200)).all())


@bp.route("/workshops/new", methods=["GET", "POST"])
@organiser_required
def new_workshop():
    if request.method == "GET":
        return render_template("new.html", errors={}, form={})
    form, errors, starts, places = request.form, {}, None, 0
    title = form.get("title", "").strip()
    if not 1 <= len(title) <= 120:
        errors["title"] = "Please enter a title with at most 120 characters."
    try:
        starts = datetime.strptime(form.get("starts", ""), "%Y-%m-%dT%H:%M")
    except ValueError:
        errors["starts"] = "Please enter a date and a time."
    if starts and starts <= now():
        errors["starts"] = "The start must be in the future."
    try:
        places = int(form.get("places", ""))
    except ValueError:
        pass
    if not 1 <= places <= 500:
        errors["places"] = "Please enter a number from 1 to 500."
    if errors:
        return render_template("new.html", errors=errors, form=form), 422
    workshop = Workshop(title=title, starts=starts, places=places)
    get_db().add(workshop)
    get_db().commit()
    return redirect(url_for(".workshop", id=workshop.id), 303)


@bp.get("/workshops/<int:id>")
def workshop(id):
    row = get_db().execute(service.coming(datetime.min).where(Workshop.id == id)).first() or abort(404, "There is no such workshop.")
    return render_template("workshop.html", workshop=row[0], taken=row[1], over=row[0].starts <= now())


@bp.post("/workshops/<int:id>/book")
@login_required
def book(id):
    service.book(get_db(), g.user, id, now())
    get_db().commit()
    return redirect(url_for(".mine"), 303)


@bp.post("/workshops/<int:id>/cancel")
@login_required
def cancel(id):
    service.cancel(get_db(), g.user, id, now())
    get_db().commit()
    return redirect(url_for(".mine"), 303)


@bp.get("/me")
@login_required
def mine():
    return render_template("mine.html", bookings=get_db().execute(service.bookings_of(g.user)).all(), now=now())
