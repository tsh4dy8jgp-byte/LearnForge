import fnmatch
import json
import os
import re
import shlex
import subprocess
import time
import unittest
import urllib.request
import uuid
from pathlib import Path

from support.dockerfile import exec_form, read


class Dockerfiles(unittest.TestCase):
    def stages(self):
        return read("Dockerfile")

    def test_ignore(self):
        """2. .dockerignore keeps secrets, history and leftovers out"""
        self.assertTrue(Path(".dockerignore").exists(), "there is no .dockerignore")
        lines = [line.strip().strip("/") for line in Path(".dockerignore").read_text(encoding="utf-8").splitlines() if line.strip() and not line.startswith("#")]
        for name in (".git", ".venv", ".env", "tests"):
            self.assertIn(name, lines)
        self.assertTrue(any(line.endswith("__pycache__") and line.startswith("**") for line in lines), "**/__pycache__ also finds the folder within tea")
        for needed in ("tea", "requirements.txt"):
            self.assertFalse([line for line in lines if fnmatch.fnmatch(needed, line)], f"{needed} is needed")

    def test_stages(self):
        """3. Two stages, and the second takes only the packages"""
        stages = self.stages()
        self.assertGreaterEqual(len(stages), 2, "use a stage for the installation and one for running")
        self.assertTrue([a for a in stages[-1].all("COPY") if a.startswith("--from=")], "take the packages from the first stage with COPY --from")
        self.assertFalse([a for a in stages[-1].all("RUN") if "pip install" in a], "the last stage must not install packages")

    def test_order(self):
        """4. The list of packages comes before the code"""
        install = next((s for s in self.stages() if any("install" in a for a in s.all("RUN"))), None)
        self.assertIsNotNone(install, "no stage installs the packages")
        step = install.index("RUN", "install -r" if any("install -r" in a for a in install.all("RUN")) else "install")
        copied = [argument for name, argument in install.steps[:step] if name in ("COPY", "ADD")]
        self.assertTrue([a for a in copied if "requirements.txt" in a], "copy requirements.txt before the installation")
        self.assertFalse([a for a in copied if a.split()[-2] in (".", "./", "*") or a.split()[-2].startswith("tea")], "code is copied before the installation")

    def test_versions(self):
        """5. Exact versions"""
        lines = [line.split("#")[0].strip() for line in Path("requirements.txt").read_text(encoding="utf-8").splitlines()]
        names = [line for line in lines if line and not line.startswith("--")]
        self.assertFalse([line for line in names if "==" not in line], "give each package a version with ==")
        self.assertFalse([line for line in names if line.startswith("pytest")], "tests do not belong into the image")
        for stage in self.stages():
            if stage.image in {other.name for other in self.stages()}:
                continue
            match = re.search(r"python:3\.(\d+)[\w.]*-slim", stage.image)
            self.assertTrue(match and int(match[1]) >= 13, f"{stage.image}: use python:3.14-slim, for example")

    def test_user(self):
        """6. No root, no secret, a server for production as a list"""
        last = self.stages()[-1]
        self.assertRegex(last.last("USER") or "", r"^[1-9]\d*(:\d+)?$", "USER needs a number above 0")
        for stage in self.stages():
            for argument in stage.all("ENV") + stage.all("ARG"):
                self.assertNotRegex(argument.upper(), r"PASSWORD|SECRET|TOKEN|API_KEY", "ENV and ARG can be read in the image")
        command = exec_form(last.last("CMD"))
        self.assertIsNotNone(command, 'write CMD as a list: CMD ["gunicorn", …]')
        self.assertEqual(command[0], "gunicorn")
        self.assertIn("0.0.0.0:8000", " ".join(command))

    def test_health(self):
        """7. HEALTHCHECK without curl"""
        check = self.stages()[-1].last("HEALTHCHECK")
        self.assertIsNotNone(check, "there is no HEALTHCHECK")
        self.assertIn("/health/live", check)
        self.assertNotIn("curl", check, "slim has no curl")

    def test_version_argument(self):
        """8. The version comes from --build-arg VERSION"""
        last = self.stages()[-1]
        self.assertGreater(last.index("ENV", "APP_VERSION"), last.index("ARG", "VERSION"))
        self.assertGreater(last.index("ARG", "VERSION"), last.index("COPY", "tea"), "put it below the large steps, because it changes with each release")

    @unittest.skipUnless(os.environ.get("LAB_DOCKER"), "set LAB_DOCKER=1 to build and test the image")
    def test_image(self):
        """The real image: version, user, read-only files, SIGTERM and size"""
        name = f"tea-lab-{uuid.uuid4().hex[:8]}"

        def docker(*arguments, ok=True):
            result = subprocess.run(["docker", *arguments], capture_output=True, text=True)
            self.assertFalse(ok and result.returncode, result.stderr[-1500:])
            return result.stdout.strip()

        # LAB_DOCKER_BUILD holds more options, for example for a proxy.
        docker("build", "-t", name, "--build-arg", "VERSION=9.8.7", *shlex.split(os.environ.get("LAB_DOCKER_BUILD", "")), ".")
        self.addCleanup(docker, "image", "rm", "-f", name, ok=False)
        docker("run", "-d", "--name", name, "--read-only", "--tmpfs", "/tmp", "--cap-drop", "ALL", "-p", "127.0.0.1::8000", name)
        self.addCleanup(docker, "rm", "-f", name, ok=False)
        address = f"http://{docker('port', name, '8000').splitlines()[0]}/"
        for _ in range(100):
            try:
                answer = json.load(urllib.request.urlopen(address, timeout=2))
                break
            except OSError:
                time.sleep(0.1)
        else:
            self.fail(f"the app does not answer:\n{docker('logs', name)}")
        self.assertEqual(answer["version"], "9.8.7")
        self.assertNotEqual(docker("exec", name, "id", "-u"), "0")
        started = time.monotonic()
        docker("stop", name)
        self.assertLess(time.monotonic() - started, 5, "the app does not react to SIGTERM")
        self.assertEqual(docker("inspect", name, "--format", "{{.State.ExitCode}}"), "0")
        size = int(docker("image", "inspect", name, "--format", "{{.Size}}")) / 1e6
        self.assertLess(size, 350, "the image is too large")
