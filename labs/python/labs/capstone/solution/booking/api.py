"""The interface for programs. Errors follow RFC 9457."""

from functools import wraps

from flask import Blueprint, g, jsonify, request, url_for
from sqlalchemy import select

from . import service
from .accounts import digest
from .db import get_db, now
from .models import ApiKey, User, Workshop

bp = Blueprint("api", __name__, url_prefix="/api")


def problem(status, title):
    response = jsonify(type="about:blank", title=title, status=status)
    response.status_code, response.content_type = status, "application/problem+json"
    if status == 401:
        response.headers["WWW-Authenticate"] = "Bearer"
    return response


def key_required(view):
    @wraps(view)
    def wrapper(*args, **kwargs):
        kind, _, key = request.headers.get("Authorization", "").partition(" ")
        if kind.lower() == "bearer":
            g.user = get_db().scalar(select(User).join(ApiKey, ApiKey.user_id == User.id).where(ApiKey.key_hash == digest(key.strip())))
        if g.user is None:
            return problem(401, "A valid API key is needed")
        return view(*args, **kwargs)

    return wrapper


@bp.get("/workshops")
def workshops():
    limit, after = min(max(request.args.get("limit", 20, type=int), 1), 50), request.args.get("after", 0, type=int)
    rows = get_db().execute(service.coming(now()).where(Workshop.id > after).order_by(Workshop.id).limit(limit + 1)).all()
    items = [{"id": w.id, "title": w.title, "starts": w.starts.isoformat() + "Z", "places": w.places, "free": w.places - taken, "price_cents": w.price_cents} for w, taken in rows[:limit]]
    return {"items": items, "next": url_for(".workshops", limit=limit, after=items[-1]["id"]) if len(rows) > limit else None}


@bp.post("/workshops/<int:id>/bookings")
@key_required
def book(id):
    status = service.book(get_db(), g.user, id, now())
    get_db().commit()
    return {"workshop": id, "status": status}, 201


@bp.delete("/workshops/<int:id>/bookings")
@key_required
def cancel(id):
    service.cancel(get_db(), g.user, id, now())
    get_db().commit()
    return "", 204


@bp.get("/me/bookings")
@key_required
def mine():
    return [{"workshop": workshop.id, "title": workshop.title, "status": booking.status} for booking, workshop in get_db().execute(service.bookings_of(g.user))]
