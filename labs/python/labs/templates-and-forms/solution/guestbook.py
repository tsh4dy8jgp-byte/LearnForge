"""A guest book. Start it with: flask --app guestbook run --debug"""

import hmac
import secrets
from datetime import UTC, datetime

from flask import Flask, abort, flash, redirect, render_template, request, session, url_for

app = Flask(__name__)
app.secret_key = secrets.token_bytes(32)  # new at every start: fine for practice, not for production
app.config["CLOCK"] = lambda: datetime.now(UTC)
entries = []  # {"name": ..., "text": ..., "time": ...}, oldest first
PAGE_SIZE = 5


@app.template_filter("ago")
def ago(moment):
    """"just now" (below one minute), "1 minute ago", "5 minutes ago", "3 hours ago", "2 days ago"."""
    # lab:begin app.config["CLOCK"]() returns the current time.
    seconds = int((app.config["CLOCK"]() - moment).total_seconds())
    for size, name in ((86400, "day"), (3600, "hour"), (60, "minute")):
        if seconds >= size:
            count = seconds // size
            return f"{count} {name}{'s' if count > 1 else ''} ago"
    return "just now"
    # lab:end


@app.context_processor
def csrf():
    """Makes csrf_token() available in all templates."""
    # lab:begin Store a random token in the session if there is none yet.
    def csrf_token():
        return session.setdefault("csrf", secrets.token_urlsafe(24))

    return {"csrf_token": csrf_token}
    # lab:end


@app.before_request
def check_csrf():
    """Every POST needs the token of the session in the field csrf_token, otherwise 400."""
    # lab:begin hmac.compare_digest compares without giving hints through its running time. encode() both texts.
    if request.method == "POST":
        expected, sent = session.get("csrf", ""), request.form.get("csrf_token", "")
        if not expected or not hmac.compare_digest(expected.encode(), sent.encode()):
            abort(400, "The form is too old. Please load the page again.")
    # lab:end


@app.get("/")
def index():
    """Entries, newest first, PAGE_SIZE for each page. A page that does not exist gives 404, except the empty first one."""
    # lab:begin
    page = request.args.get("page", 1, type=int)
    pages = max(1, -(-len(entries) // PAGE_SIZE))
    if not 1 <= page <= pages:
        abort(404)
    newest = entries[::-1][(page - 1) * PAGE_SIZE : page * PAGE_SIZE]
    return render_template("index.html", entries=newest, page=page, pages=pages)
    # lab:end


def validate(form):
    """Return (values, errors). values holds the texts without spaces at the ends, errors a message for each wrong field."""
    # lab:begin name: 1 to 40 characters, text: 1 to 500
    values = {name: form.get(name, "").strip() for name in ("name", "text")}
    errors = {}
    for name, label, limit in (("name", "a name", 40), ("text", "a text", 500)):
        if not values[name]:
            errors[name] = f"Please write {label}."
        elif len(values[name]) > limit:
            errors[name] = f"Please use at most {limit} characters."
    return values, errors
    # lab:end


@app.route("/new", methods=["GET", "POST"])
def new():
    # lab:begin POST, redirect, GET
    values, errors = {"name": "", "text": ""}, {}
    if request.method == "POST":
        values, errors = validate(request.form)
        if not errors:
            entries.append({**values, "time": app.config["CLOCK"]()})
            flash("Thank you. Your entry is saved.")
            return redirect(url_for("index"), 303)
    return render_template("new.html", values=values, errors=errors), 422 if errors else 200
    # lab:end
