import ast
import importlib.util
import os
import subprocess
import sys
import unittest
from pathlib import Path

import notes

BEFORE = Path(__file__).parent / "solution" / "notes_before.py"


def old_app():
    spec = importlib.util.spec_from_file_location("notes_before_original", BEFORE)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.MAX = 3
    return module.app


def story(client):
    """The same visit for the old and the new application."""
    steps = [client.post("/", data={"title": "  green   tea "}), client.get("/"), client.post("/", data={"title": ""}), client.post("/api/notes", json={"title": "<b>mug</b>"}), client.get("/api/notes"),
             client.post("/api/notes", json={"title": "x" * 61}), client.post("/api/notes", json={"title": "pot"}), client.post("/api/notes", json={"title": "too many"}), client.post("/", data={"title": "too many"}),
             client.delete("/api/notes/1"), client.delete("/api/notes/1"), client.post("/api/notes", json={"title": "again"}), client.get("/api/notes")]
    return [(r.status_code, r.headers.get("Location"), r.json if r.is_json else [text for text in ("1: green tea", "&lt;b&gt;") if text in r.text]) for r in steps]


class FlaskStructure(unittest.TestCase):
    def test_same(self):
        """The new application behaves like the old one"""
        new = notes.create_app({"TESTING": True, "MAX_NOTES": 3})
        for number, (before, after) in enumerate(zip(story(old_app().test_client()), story(new.test_client())), start=1):
            self.assertEqual(before, after, f"step {number} of the visit")

    def test_two_apps(self):
        """2. Two apps do not share notes"""
        a, b = (notes.create_app({"TESTING": True}).test_client() for _ in range(2))
        a.post("/api/notes", json={"title": "x"})
        self.assertEqual((len(a.get("/api/notes").json), len(b.get("/api/notes").json)), (1, 0))

    def test_settings(self):
        """3. Settings: order of sources, and clear errors"""
        from notes import settings
        self.assertEqual(settings.load({}, {"SECRET_KEY": "s", "MAX_NOTES": "7"})["MAX_NOTES"], 7)
        self.assertEqual(settings.load({"MAX_NOTES": 2}, {"SECRET_KEY": "s", "MAX_NOTES": "7"})["MAX_NOTES"], 2)
        self.assertEqual(settings.load({"TESTING": True}, {})["MAX_NOTES"], 100)
        for config, env, names in (({}, {}, ["SECRET_KEY"]), ({}, {"MAX_NOTES": "many"}, ["SECRET_KEY", "MAX_NOTES"]), ({"TESTING": True, "MAX_NOTES": 0}, {}, ["MAX_NOTES"])):
            with self.assertRaises(ValueError) as caught:
                settings.load(config, env)
            for name in names:
                self.assertIn(name, str(caught.exception))

    def test_layers(self):
        """4. and 6. store.py and rules.py know nothing of Flask"""
        from notes.rules import clean_title
        self.assertEqual(clean_title(" a  b "), "a b")
        for bad in ("", None, "  ", "x" * 61):
            with self.assertRaises(ValueError):
                clean_title(bad)
        for name in ("store.py", "rules.py"):
            nodes = list(ast.walk(ast.parse(Path("notes", name).read_text(encoding="utf-8"))))
            modules = [alias.name for n in nodes if isinstance(n, ast.Import) for alias in n.names] + [n.module or "" for n in nodes if isinstance(n, ast.ImportFrom)]
            self.assertFalse([module for module in modules if module.startswith("flask")], f"{name} imports Flask")
        self.assertEqual(type(notes.create_app({"TESTING": True}).extensions["notes"]).__name__, "NoteStore")

    def test_blueprints(self):
        """5. Two blueprints, and no app at module level"""
        app = notes.create_app({"TESTING": True})
        self.assertEqual(len(app.blueprints), 2)
        prefixes = {rule.endpoint.split(".")[0] for rule in app.url_map.iter_rules() if rule.rule.startswith("/api")}
        self.assertEqual(len(prefixes), 1)
        for path in Path("notes").rglob("*.py"):
            for node in ast.parse(path.read_text(encoding="utf-8")).body:
                if isinstance(node, ast.Assign) and isinstance(node.value, ast.Call):
                    self.assertNotIn(ast.unparse(node.value.func), ("Flask", "flask.Flask", "create_app"), f"{path} creates an app when it is imported")

    def test_command(self):
        """7. flask --app notes seed 5"""
        result = notes.create_app({"TESTING": True}).test_cli_runner().invoke(args=["seed", "5"])
        self.assertEqual(result.exit_code, 0, result.output)
        environment = {**os.environ, "SECRET_KEY": "s", "PYTHONDONTWRITEBYTECODE": "1"}
        shown = subprocess.run([sys.executable, "-m", "flask", "--app", "notes", "seed", "5"], env=environment, capture_output=True, text=True, timeout=30)
        self.assertEqual(shown.returncode, 0, shown.stderr[-400:])
