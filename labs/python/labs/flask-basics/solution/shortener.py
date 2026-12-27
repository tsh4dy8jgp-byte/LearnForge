"""A link shortener. Start it with: flask --app shortener run --debug"""

import re
import secrets
from urllib.parse import urlsplit

from flask import Flask, abort, g, redirect, request, url_for
from werkzeug.exceptions import HTTPException

app = Flask(__name__)
links = {}  # code: {"url": ..., "count": ...}


# lab:begin Before each request choose g.request_id, after it add the header. Errors of all kinds become {"error": "..."}.
@app.before_request
def choose_request_id():
    sent = request.headers.get("X-Request-ID", "")
    g.request_id = sent if re.fullmatch(r"[A-Za-z0-9-]{1,64}", sent) else secrets.token_hex(8)


@app.after_request
def add_request_id(response):
    response.headers["X-Request-ID"] = g.request_id
    return response


@app.errorhandler(HTTPException)
def as_json(error):
    response = error.get_response()
    response.data = app.json.dumps({"error": error.description})
    response.content_type = "application/json"
    return response
# lab:end


def is_web_address(text):
    """True for http and https addresses with a host."""
    # lab:begin urlsplit raises ValueError for some broken texts. Anything that is not a text is wrong as well.
    if not isinstance(text, str) or re.search(r"\s", text):
        return False
    try:
        parts = urlsplit(text)
        return parts.scheme in ("http", "https") and bool(parts.hostname)
    except ValueError:
        return False
    # lab:end


@app.get("/")
def home():
    # lab:begin
    return f"<h1>Link shortener</h1><p>{len(links)} links</p>"
    # lab:end


# lab:begin POST /links, GET /links/<code>, DELETE /links/<code> and GET /<code>
@app.post("/links")
def create():
    data = request.get_json()
    url = data.get("url") if isinstance(data, dict) else None
    if not is_web_address(url):
        abort(422, "url must be an address with http or https")
    code = next((code for code, link in links.items() if link["url"] == url), None)
    status = 200 if code else 201
    if code is None:
        code = secrets.token_urlsafe(5)
        links[code] = {"url": url, "count": 0}
    return {"code": code, "short_url": url_for("follow", code=code, _external=True)}, status, {"Location": url_for("show", code=code)}


@app.get("/links/<code>")
def show(code):
    if code not in links:
        abort(404)
    return {"code": code, **links[code]}


@app.delete("/links/<code>")
def remove(code):
    if links.pop(code, None) is None:
        abort(404)
    return "", 204


@app.get("/<code>")
def follow(code):
    if code not in links:
        abort(404)
    if request.method == "GET":
        links[code]["count"] += 1
    return redirect(links[code]["url"], 302)
# lab:end
