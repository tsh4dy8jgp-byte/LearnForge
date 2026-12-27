"""The application before the restructuring. Start it with: flask --app notes_before run"""

import os

from flask import Flask, abort, redirect, render_template_string, request, url_for

app = Flask(__name__)
app.secret_key = os.environ.get("SECRET_KEY", "dev")
MAX = int(os.environ.get("MAX_NOTES", "100"))
NOTES = {}
NEXT = 1
PAGE = """<!doctype html><title>Notes</title><h1>Notes</h1>
<ul>{% for id, title in notes %}<li>{{ id }}: {{ title }}</li>{% endfor %}</ul>
<form method="post" action="{{ url_for('add') }}"><label>Title <input name="title"></label><button>Add</button></form>"""


@app.get("/")
def index():
    return render_template_string(PAGE, notes=sorted(NOTES.items()))


def create(title):
    global NEXT
    title = " ".join((title or "").split())
    if not title or len(title) > 60:
        return None, 422
    if len(NOTES) >= MAX:
        return None, 409
    NOTES[NEXT] = title
    NEXT += 1
    return NEXT - 1, 201


@app.post("/")
def add():
    id, status = create(request.form.get("title"))
    if id is None:
        abort(status)
    return redirect(url_for("index"), 303)


@app.get("/api/notes")
def api_list():
    return [{"id": id, "title": title} for id, title in sorted(NOTES.items())]


@app.post("/api/notes")
def api_add():
    id, status = create(request.get_json().get("title"))
    if id is None:
        return {"error": "the title is not valid" if status == 422 else "there are too many notes"}, status
    return {"id": id, "title": NOTES[id]}, 201


@app.delete("/api/notes/<int:id>")
def api_delete(id):
    if NOTES.pop(id, None) is None:
        return {"error": "not found"}, 404
    return "", 204
