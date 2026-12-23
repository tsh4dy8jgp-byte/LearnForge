"""The interface of the tool shed."""

from datetime import UTC, datetime

from flask import Blueprint, abort, request, url_for
from sqlalchemy import select, update
from sqlalchemy.exc import IntegrityError
from sqlalchemy.orm import joinedload

from .db import get_db
from .models import Loan, Tool

bp = Blueprint("toolshed", __name__)


def text_field(name):
    """A text of 1 to 80 characters from the JSON of the request, otherwise 422."""
    data = request.get_json()
    value = data.get(name) if isinstance(data, dict) else None
    if not isinstance(value, str) or not 1 <= len(value.strip()) <= 80:
        abort(422, f"{name} must be a text with 1 to 80 characters")
    return value.strip()


@bp.post("/tools")
def add_tool():
    """201 with id and name, 409 if the name exists."""
    # lab:begin Commit, and roll back after an IntegrityError.
    session, tool = get_db(), Tool(name=text_field("name"))
    session.add(tool)
    try:
        session.commit()
    except IntegrityError:
        session.rollback()
        abort(409, "this tool exists already")
    return {"id": tool.id, "name": tool.name}, 201
    # lab:end


@bp.get("/tools/<int:id>")
def show_tool(id):
    """id, name and borrowed_by, which is null if the tool is there."""
    # lab:begin
    session = get_db()
    tool = session.get(Tool, id) or abort(404)
    member = session.scalar(select(Loan.member).where(Loan.tool_id == id, Loan.returned.is_(None)))
    return {"id": tool.id, "name": tool.name, "borrowed_by": member}
    # lab:end


@bp.get("/tools")
def list_tools():
    """{"items": [{"id", "name"}], "next": address or null}, by id. limit is 1 to 50, 20 by default. after is the last id seen."""
    # lab:begin Load one row more than needed. Then you know whether there is a following page.
    limit = min(max(request.args.get("limit", 20, type=int), 1), 50)
    after = request.args.get("after", 0, type=int)
    tools = get_db().scalars(select(Tool).where(Tool.id > after).order_by(Tool.id).limit(limit + 1)).all()
    page = tools[:limit]
    following = url_for(".list_tools", limit=limit, after=page[-1].id) if len(tools) > limit else None
    return {"items": [{"id": tool.id, "name": tool.name} for tool in page], "next": following}
    # lab:end


@bp.post("/tools/<int:id>/loans")
def borrow(id):
    """201 if the member gets the tool, 409 if it is out, 404 if there is no such tool."""
    # lab:begin Do not look first whether the tool is there. Insert, and let the unique index decide.
    session, member = get_db(), text_field("member")
    if session.get(Tool, id) is None:
        abort(404)
    session.add(Loan(tool_id=id, member=member, taken=datetime.now(UTC)))
    try:
        session.commit()
    except IntegrityError:
        session.rollback()
        abort(409, "somebody has this tool")
    return {"tool": id, "member": member}, 201
    # lab:end


@bp.delete("/tools/<int:id>/loans")
def give_back(id):
    """204, or 409 if the tool is not borrowed."""
    # lab:begin One UPDATE with a condition, then rowcount
    session = get_db()
    if session.execute(update(Loan).where(Loan.tool_id == id, Loan.returned.is_(None)).values(returned=datetime.now(UTC))).rowcount == 0:
        abort(409, "this tool is not borrowed")
    session.commit()
    return "", 204
    # lab:end


@bp.get("/members/<member>/loans")
def history(member):
    """[{"tool": name, "open": true or false}], newest first."""
    # lab:begin At most two queries
    loans = get_db().scalars(select(Loan).where(Loan.member == member).options(joinedload(Loan.tool)).order_by(Loan.id.desc()))
    return [{"tool": loan.tool.name, "open": loan.returned is None} for loan in loans]
    # lab:end
