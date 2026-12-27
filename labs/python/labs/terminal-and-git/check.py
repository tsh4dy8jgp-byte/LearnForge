import os
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path


def bash():
    """Git for Windows brings its own bash, which is the one that knows git."""
    git = shutil.which("git")
    beside = Path(git).resolve().parent.parent / "bin" / "bash.exe" if git else None
    return str(beside) if beside and beside.exists() else shutil.which("bash")


class TerminalAndGit(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.folder = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        cls.addClassCleanup(cls.folder.cleanup)
        env = {**os.environ, "GIT_CONFIG_GLOBAL": os.devnull, "GIT_CONFIG_NOSYSTEM": "1", "GIT_EDITOR": "true"}
        cls.env = env
        script = Path("commands.sh").read_text(encoding="utf-8")
        cls.result = subprocess.run([bash(), "-c", script], cwd=cls.folder.name, env=env, capture_output=True, text=True, timeout=60)
        cls.repo = Path(cls.folder.name) / "shop"

    def git(self, *arguments):
        result = subprocess.run(["git", *arguments], cwd=self.repo, env=self.env, capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stderr or f"git {' '.join(arguments)} failed")
        return result.stdout.strip()

    def test_runs(self):
        """1. The script runs to its end and leaves nothing uncommitted"""
        self.assertEqual(self.result.returncode, 0, self.result.stderr[-600:])
        self.assertEqual(self.git("branch", "--show-current"), "main")
        self.assertEqual(self.git("status", "--porcelain"), "")

    def test_readme(self):
        """2. The first commit is called Add readme and holds README.md"""
        first = self.git("rev-list", "--max-parents=0", "HEAD")
        self.assertEqual(self.git("log", "-1", "--format=%s", first), "Add readme")
        self.assertEqual(self.git("show", f"{first}:README.md"), "Open from 9 to 17")

    def test_ignore(self):
        """3. Logs, .env and .venv are ignored"""
        for name in ("app.log", ".env", ".venv/bin/python"):
            self.assertEqual(self.git("check-ignore", name), name)

    def test_merge(self):
        """4. prices.csv arrived through a merge commit"""
        self.assertIn("prices.csv", self.git("ls-tree", "--name-only", "HEAD"))
        self.assertGreaterEqual(len(self.git("rev-list", "--merges", "HEAD").split()), 1, "use --no-ff to keep a merge commit")
        self.assertNotIn("prices.csv", self.git("log", "--first-parent", "--no-merges", "--name-only", "--format=", "HEAD"), "commit it on the branch, not on main")

    def test_conflict(self):
        """5. The conflict is solved and both branches are in the history"""
        self.assertEqual((self.repo / "README.md").read_text(encoding="utf-8").strip(), "Open from 8 to 18")
        self.assertGreaterEqual(len(self.git("rev-list", "--merges", "HEAD").split()), 2)

    def test_revert(self):
        """6. oops.txt was committed and then reverted"""
        self.assertFalse((self.repo / "oops.txt").exists())
        self.assertGreaterEqual(len(self.git("log", "--format=%h", "--", "oops.txt").split()), 2)
        self.assertIn("This reverts commit", self.git("log", "--format=%b", "HEAD"))

    def test_tag(self):
        """7. v1.0.0 is an annotated tag on the last commit"""
        self.assertEqual(self.git("cat-file", "-t", "v1.0.0"), "tag")
        self.assertEqual(self.git("rev-parse", "v1.0.0^{commit}"), self.git("rev-parse", "HEAD"))
