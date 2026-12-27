import os
import subprocess
import sys
import tempfile
import tomllib
import unittest
import venv
import zipfile
from pathlib import Path


def run(*command, cwd=None):
    result = subprocess.run([str(c) for c in command], cwd=cwd, capture_output=True, text=True, encoding="utf-8", timeout=100)
    if result.returncode:
        raise AssertionError(f"{' '.join(Path(str(c)).name for c in command[:4])} failed:\n{(result.stdout + result.stderr)[-700:]}")
    return result.stdout.strip()


class Packaging(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temporary = tempfile.TemporaryDirectory()
        cls.folder = Path(cls.temporary.name)
        cls.python = cls.wheel = None

    @classmethod
    def tearDownClass(cls):
        cls.temporary.cleanup()

    def installed(self):
        if self.python is None:
            self.fail("first the package must build and install")
        return self.python

    def test_layout(self):
        """1. The src layout"""
        for name in ("__init__.py", "core.py", "cli.py", "stopwords.txt"):
            self.assertTrue(Path("src/wordtool", name).is_file(), f"src/wordtool/{name} is missing")

    def test_project(self):
        """2. pyproject.toml describes the project"""
        self.assertTrue(Path("pyproject.toml").is_file(), "pyproject.toml is missing")
        project = tomllib.loads(Path("pyproject.toml").read_text(encoding="utf-8"))["project"]
        self.assertEqual((project["name"], project["version"]), ("wordtool", "1.2.0"))
        self.assertIn("3.13", project["requires-python"])
        self.assertIn("pytest", " ".join(project["optional-dependencies"]["dev"]))
        self.assertEqual(project["scripts"]["wordtool"], "wordtool.cli:main")

    def test_build(self):
        """3. It builds, and the wheel holds the list of words but no tests"""
        self.assertTrue(Path("pyproject.toml").is_file(), "pyproject.toml is missing")
        run(sys.executable, "-m", "build", "--wheel", "--outdir", self.folder / "dist", ".")
        type(self).wheel = next((self.folder / "dist").glob("*.whl"))
        names = zipfile.ZipFile(self.wheel).namelist()
        self.assertIn("wordtool/stopwords.txt", names)
        self.assertFalse([n for n in names if "test" in n], "tests do not belong in the wheel")

    def test_install(self):
        """4. It installs into an empty environment and works in any folder"""
        self.assertIsNotNone(self.wheel, "first the package must build")
        venv.create(self.folder / "env", with_pip=True)
        scripts = self.folder / "env" / ("Scripts" if os.name == "nt" else "bin")
        python = scripts / ("python.exe" if os.name == "nt" else "python")
        run(python, "-m", "pip", "install", "--no-index", "--no-deps", self.wheel)
        (self.folder / "a.txt").write_text("The tea and the green tea", encoding="utf-8")
        (self.folder / "b.txt").write_text("green cup", encoding="utf-8")
        command = scripts / ("wordtool.exe" if os.name == "nt" else "wordtool")
        self.assertEqual(run(command, "top", "a.txt", "-n", "1", cwd=self.folder).split(), ["2", "tea"])
        self.assertEqual(run(command, "compare", "a.txt", "b.txt", cwd=self.folder), "0.33")
        type(self).python, type(self).command = python, command

    def test_version(self):
        """5. The version stands in pyproject.toml only"""
        python = self.installed()
        self.assertIn("1.2.0", run(self.command, "--version", cwd=self.folder))
        self.assertEqual(run(python, "-c", "import wordtool; print(wordtool.__version__)", cwd=self.folder), "1.2.0")
        self.assertFalse([p.name for p in Path("src").rglob("*.py") if "1.2.0" in p.read_text(encoding="utf-8")])

    def test_public(self):
        """6. The public names"""
        code = "import wordtool; print(sorted(wordtool.__all__), wordtool.count_words('tea')['tea'], wordtool.compare('a', 'a'))"
        self.assertEqual(run(self.installed(), "-c", code, cwd=self.folder), "['compare', 'count_words'] 1 1.0")
