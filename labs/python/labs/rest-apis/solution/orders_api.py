"""An API for orders. Start it with: flask --app orders_api run"""

import hashlib
import json
import secrets
from functools import wraps

from flask import Flask, abort, g, jsonify, make_response, request, url_for
from pydantic import BaseModel, ConfigDict, Field, ValidationError
from sqlalchemy import CheckConstraint, String, create_engine, select, update
from sqlalchemy.exc import IntegrityError
from sqlalchemy.orm import DeclarativeBase, Mapped, Session, mapped_column
from sqlalchemy.pool import StaticPool
from werkzeug.exceptions import HTTPException


class Base(DeclarativeBase):
    pass


class Order(Base):
    __tablename__ = "orders"
    __table_args__ = (CheckConstraint("status IN ('open', 'sent', 'cancelled')"),)
    id: Mapped[int] = mapped_column(primary_key=True)
    product: Mapped[str] = mapped_column(String(80))
    count: Mapped[int]
    status: Mapped[str] = mapped_column(default="open")
    internal_note: Mapped[str] = mapped_column(default="margin 40 percent")
    version: Mapped[int] = mapped_column(default=1)


class Key(Base):
    """An API key. rights is "read" or "read write"."""

    __tablename__ = "api_key"
    hash: Mapped[str] = mapped_column(primary_key=True)
    name: Mapped[str]
    rights: Mapped[str]


class Answer(Base):
    """What was answered for an Idempotency-Key."""

    __tablename__ = "answer"
    owner: Mapped[str] = mapped_column(primary_key=True)
    key: Mapped[str] = mapped_column(primary_key=True)
    content_hash: Mapped[str]
    order_id: Mapped[int]
    body: Mapped[str]


class NewOrder(BaseModel):
    """product: 1 to 80 characters, count: 1 to 100. No other fields, and no texts in place of numbers."""

    # lab:begin ConfigDict(extra="forbid", strict=True) and Field(...)
    # lab:give product: str
    # lab:give count: int
    model_config = ConfigDict(extra="forbid", strict=True)
    product: str = Field(min_length=1, max_length=80)
    count: int = Field(ge=1, le=100)
    # lab:end


class ChangeOrder(BaseModel):
    """The same rules, but each field may be missing."""

    # lab:begin A field that is missing gets None. Use model_dump(exclude_unset=True) later.
    # lab:give product: str | None = None
    # lab:give count: int | None = None
    model_config = ConfigDict(extra="forbid", strict=True)
    product: str = Field(default="", min_length=1, max_length=80)
    count: int = Field(default=1, ge=1, le=100)
    # lab:end


class OrderOut(BaseModel):
    """What clients may see."""

    model_config = ConfigDict(from_attributes=True)
    id: int
    product: str
    count: int
    status: str


def problem(status, title, kind="about:blank", **more):
    """An error in the format of RFC 9457."""
    # lab:begin The media type is application/problem+json.
    response = jsonify({"type": kind, "title": title, "status": status, **more})
    response.status_code = status
    response.content_type = "application/problem+json"
    return response
    # lab:end


def invalid(error):
    """422 with errors: [{"field": "count", "message": "..."}] from a ValidationError."""
    # lab:begin error.errors() gives loc and msg
    errors = [{"field": ".".join(map(str, item["loc"])), "message": item["msg"]} for item in error.errors()]
    return problem(422, "The content is not valid", errors=errors)
    # lab:end


def needs(right):
    """Decorator: 401 without a known key in "Authorization: Bearer <key>", 403 if the key lacks the right. Fills g.key."""

    def decorate(view):
        @wraps(view)
        def wrapper(*args, **kwargs):
            # lab:begin The database holds only sha256 of the key. A 401 needs the header WWW-Authenticate: Bearer.
            kind, _, value = request.headers.get("Authorization", "").partition(" ")
            g.key = g.db.get(Key, hashlib.sha256(value.strip().encode()).hexdigest()) if kind.lower() == "bearer" else None
            if g.key is None:
                response = problem(401, "A valid API key is needed")
                response.headers["WWW-Authenticate"] = "Bearer"
                return response
            if right not in g.key.rights.split():
                return problem(403, f"This key does not have the right {right}")
            # lab:end
            return view(*args, **kwargs)

        return wrapper

    return decorate


def show(order, status=200, **headers):
    """The visible fields of an order with its ETag, for example "3" in quotes."""
    response = make_response(OrderOut.model_validate(order).model_dump(), status)
    response.headers["ETag"] = f'"{order.version}"'
    response.headers.update(headers)
    return response


@needs("read")
def list_orders():
    """{"items": [...], "next": address or null}. ?status= filters, ?limit= is at most 50, ?after= is the last id seen."""
    # lab:begin The address for the next page keeps the filter.
    limit, after, status = min(max(request.args.get("limit", 20, type=int), 1), 50), request.args.get("after", 0, type=int), request.args.get("status")
    query = select(Order).where(Order.id > after).order_by(Order.id).limit(limit + 1)
    if status:
        query = query.where(Order.status == status)
    found = g.db.scalars(query).all()
    filters = {"status": status} if status else {}
    following = url_for("list_orders", after=found[limit - 1].id, limit=limit, **filters) if len(found) > limit else None
    return {"items": [OrderOut.model_validate(order).model_dump() for order in found[:limit]], "next": following}
    # lab:end


@needs("write")
def create_order():
    """201 with Location and ETag. With Idempotency-Key: the same key and content give the same answer again."""
    # lab:begin Save Answer and Order in one transaction. If the insert fails, somebody else was faster: read their answer.
    content = NewOrder.model_validate(request.get_json())
    key, digest = request.headers.get("Idempotency-Key"), hashlib.sha256(json.dumps(content.model_dump(), sort_keys=True).encode()).hexdigest()

    def repeat():
        known = g.db.get(Answer, (g.key.hash, key)) if key else None
        if known is None:
            return None
        if known.content_hash != digest:
            return problem(422, "This Idempotency-Key was used for other content")
        response = make_response(json.loads(known.body), 201)
        response.headers.update({"Location": url_for("get_order", id=known.order_id), "ETag": '"1"'})
        return response

    if answer := repeat():
        return answer
    owner = g.key.hash
    order = Order(**content.model_dump())
    g.db.add(order)
    try:
        g.db.flush()
        if key:
            g.db.add(Answer(owner=owner, key=key, content_hash=digest, order_id=order.id, body=OrderOut.model_validate(order).model_dump_json()))
        g.db.commit()
    except IntegrityError:
        g.db.rollback()
        return repeat() or abort(409)
    return show(order, 201, Location=url_for("get_order", id=order.id))
    # lab:end


def find(id):
    return g.db.get(Order, id) or abort(404)


@needs("read")
def get_order(id):
    return show(find(id))


@needs("write")
def change_order(id):
    """PATCH: 428 without If-Match, 412 if the version is old, otherwise 200 with the new ETag."""
    # lab:begin The version belongs into the WHERE of the UPDATE. Then two clients cannot both win.
    changes = ChangeOrder.model_validate(request.get_json()).model_dump(exclude_unset=True)
    find(id)
    expected = request.headers.get("If-Match")
    if expected is None:
        return problem(428, "Send If-Match with the ETag of the order")
    number = expected.strip('"')
    version = int(number) if number.isdecimal() else -1
    changed = g.db.execute(update(Order).where(Order.id == id, Order.version == version).values(version=version + 1, **changes))
    if changed.rowcount == 0:
        return problem(412, "Somebody else has changed this order")
    g.db.commit()
    g.db.expire_all()
    return show(find(id))
    # lab:end


@needs("write")
def cancel_order(id):
    """200 with the order. 409 if it was sent. Cancelling twice is fine."""
    # lab:begin
    find(id)
    g.db.execute(update(Order).where(Order.id == id, Order.status == "open").values(status="cancelled", version=Order.version + 1))
    g.db.commit()
    g.db.expire_all()
    order = find(id)
    if order.status != "cancelled":
        return problem(409, f"The order cannot be cancelled, it is {order.status}")
    return show(order)
    # lab:end


def openapi():
    """The description of this API. The schemas of the request bodies come from Pydantic."""
    # lab:begin paths: {"/api/orders": {"get": {...}, "post": {...}}, ...}. An id in a path looks like {id}.
    def body(name):
        return {"content": {"application/json": {"schema": {"$ref": f"#/components/schemas/{name}"}}}}

    def operation(text, codes, request_schema=None, id=False):
        result = {"summary": text, "responses": {code: {"description": meaning} for code, meaning in codes.items()}}
        if id:
            result["parameters"] = [{"name": "id", "in": "path", "required": True, "schema": {"type": "integer"}}]
        if request_schema:
            result["requestBody"] = {"required": True, **body(request_schema)}
        for code in ("200", "201"):
            if code in codes and id or code in codes and request_schema:
                result["responses"][code] |= body("OrderOut")
        return result

    schemas = {model.__name__: model.model_json_schema(ref_template="#/components/schemas/{model}") for model in (NewOrder, ChangeOrder, OrderOut)}
    return {
        "openapi": "3.1.0",
        "info": {"title": "Orders", "version": "1.0.0"},
        "paths": {
            "/api/orders": {"get": operation("List orders", {"200": "A page of orders"}), "post": operation("Create an order", {"201": "Created", "422": "Not valid"}, "NewOrder")},
            "/api/orders/{id}": {"get": operation("One order", {"200": "The order", "404": "Unknown"}, id=True),
                                 "patch": operation("Change an order", {"200": "The changed order", "412": "Changed by others", "428": "If-Match is missing"}, "ChangeOrder", id=True)},
            "/api/orders/{id}/cancel": {"post": operation("Cancel an order", {"200": "The cancelled order", "409": "Sent already"}, id=True)},
        },
        "components": {"schemas": schemas},
    }
    # lab:end


def create_app(config=None):
    app = Flask(__name__)
    app.config.update(DATABASE_URL="sqlite://", MAX_CONTENT_LENGTH=100_000)
    app.config.update(config or {})
    options = {"poolclass": StaticPool, "connect_args": {"check_same_thread": False}} if app.config["DATABASE_URL"] == "sqlite://" else {"connect_args": {"timeout": 10}}
    engine = app.extensions["engine"] = create_engine(app.config["DATABASE_URL"], **options)
    Base.metadata.create_all(engine)

    @app.before_request
    def open_session():
        g.db = Session(engine)

    @app.teardown_request
    def close_session(error):
        g.db.close()

    app.register_error_handler(ValidationError, invalid)
    app.register_error_handler(HTTPException, lambda error: problem(error.code, error.name, detail=error.description))
    app.add_url_rule("/api/orders", view_func=list_orders)
    app.add_url_rule("/api/orders", view_func=create_order, methods=["POST"])
    app.add_url_rule("/api/orders/<int:id>", view_func=get_order)
    app.add_url_rule("/api/orders/<int:id>", view_func=change_order, methods=["PATCH"])
    app.add_url_rule("/api/orders/<int:id>/cancel", view_func=cancel_order, methods=["POST"])
    app.add_url_rule("/api/openapi.json", view_func=openapi)
    return app


def new_key(app, name, rights="read write"):
    """Create an API key, store only its hash, and return the key. This is the only time it can be seen."""
    value = secrets.token_urlsafe(24)
    with Session(app.extensions["engine"]) as session:
        session.add(Key(hash=hashlib.sha256(value.encode()).hexdigest(), name=name, rights=rights))
        session.commit()
    return value
