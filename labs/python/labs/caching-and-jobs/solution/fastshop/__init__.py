"""The fast shop. create_app needs an engine and a Redis client, so that tests can pass their own."""

import json

from flask import Flask, make_response, request
from sqlalchemy import func, select
from sqlalchemy.orm import Session

from .cache import Cache
from .jobs import enqueue
from .models import Base, Order


def report_key(shop, month):
    """The key contains everything on which the report depends."""
    # lab:begin
    return f"report:v1:{shop}:{month}"
    # lab:end


def create_app(engine, redis):
    app = Flask(__name__)
    cache = Cache(redis)
    Base.metadata.create_all(engine)

    def report(shop, month):
        with Session(engine) as session:
            count, cents = session.execute(select(func.count(Order.id), func.coalesce(func.sum(Order.cents), 0)).where(Order.shop == shop, Order.month == month)).one()
        return json.dumps({"shop": shop, "month": month, "orders": count, "cents": int(cents)})

    @app.post("/orders")
    def create():
        """Save the order and the job "order_mail" together. Then forget the report. Answer 202 with the id."""
        # lab:begin flush() gives you the id before the commit.
        with Session(engine) as session, session.begin():
            order = Order(**{name: request.json[name] for name in ("shop", "month", "cents", "email")})
            session.add(order)
            session.flush()
            enqueue(session, "order_mail", {"order_id": order.id})
            id = order.id
        cache.forget(report_key(request.json["shop"], request.json["month"]))
        return {"id": id}, 202
        # lab:end

    @app.get("/reports/<shop>/<month>")
    def show(shop, month):
        """The report from the cache (300 seconds), with an ETag and Cache-Control: private, no-cache."""
        # lab:begin response.add_etag() and response.make_conditional(request)
        response = make_response(cache.cached(report_key(shop, month), 300, lambda: report(shop, month)))
        response.content_type = "application/json"
        response.headers["Cache-Control"] = "private, no-cache"
        response.add_etag()
        return response.make_conditional(request)
        # lab:end

    app.extensions["report"] = report
    return app
