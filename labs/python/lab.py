#!/usr/bin/env python3
"""Run the labs of the Python course on your own computer.

    python lab.py list               show every lab
    python lab.py start loops        copy the starter files to work/loops
    python lab.py check loops        test your files, step by step
    python lab.py solution loops     print a model solution
    python lab.py verify             for authors: solutions pass, starters do not

Needs Python 3.13 or newer. Labs from "testing" onwards also need: pip install -r requirements.txt
"""

import argparse
import ast
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent
LABS = ROOT / "labs"
WORK = ROOT / "work"
TIMEOUT = 600 if os.environ.get("LAB_CLUSTER") or os.environ.get("LAB_DOCKER") else 120
SKIPPED = 3  # exit code of a check that cannot run on this computer
BEGIN = re.compile(r"^(?P<indent>\s*)(?P<open>#|--|<!--|\{#|//)\s*lab:begin\s*(?P<todo>.*?)\s*(?P<close>-->|#\})?\s*$")
GIVE = re.compile(r"^(?P<indent>\s*)(?:#|--|<!--|\{#|//)\s*lab:give ?(?P<code>.*?)\s*(?:-->|#\})?$")
END = re.compile(r"^\s*(?:#|--|<!--|\{#|//)\s*lab:end")


def starter(text: str, name: str) -> str:
    """Turn a model solution into a starter: every marked part becomes a TODO."""
    lines, given, inside, indent = [], False, False, ""
    for line in text.split("\n"):
        if begin := BEGIN.match(line):
            inside, given, indent = True, False, begin["indent"]
            close = f" {begin['close']}" if begin["close"] else ""
            lines.append(f"{indent}{begin['open']} TODO {begin['todo']}{close}")
        elif inside and (give := GIVE.match(line)):
            given = True
            lines.append(give["indent"] + give["code"] if give["code"] else "")
        elif inside and END.match(line):
            if name.endswith(".py") and indent and not given:
                lines.append(f"{indent}raise NotImplementedError")
            inside = False
        elif not inside:
            lines.append(line)
    return "\n".join(lines)


def solved(text: str) -> str:
    """Remove the markers from a model solution."""
    return "\n".join(line for line in text.split("\n") if not (BEGIN.match(line) or GIVE.match(line) or END.match(line)))


def find(name: str) -> Path:
    folder = LABS / name
    if not (folder / "check.py").is_file():
        names = [path.name for path in labs()]
        close = [n for n in names if name in n or n in name]
        raise SystemExit(f"There is no lab called {name!r}. " + (f"Did you mean {close[0]}?" if close else "Run: python lab.py list"))
    return folder


def labs() -> list[Path]:
    known = {path.parent.name: path.parent for path in LABS.glob("*/check.py")}
    order = json.loads((LABS / "order.json").read_text(encoding="utf-8")) if (LABS / "order.json").is_file() else []
    return [known[name] for name in order if name in known] + [path for name, path in sorted(known.items()) if name not in order]


def files(source: Path) -> list[Path]:
    return sorted(p for p in source.rglob("*") if p.is_file() and "__pycache__" not in p.parts)


def copy(folder: Path, target: Path, change, overwrite: bool) -> list[str]:
    """Write the lab's files to target. Files that already exist are left alone unless overwrite is set."""
    # A lab whose starter is laid out differently has its own starter folder.
    source = folder / ("starter" if change is starter and (folder / "starter").is_dir() else "solution")
    written = []
    for path in files(source):
        relative = path.relative_to(source)
        destination = target / relative
        if destination.exists() and not overwrite:
            continue
        text = change(path.read_text(encoding="utf-8"), path.name)
        # A file whose whole content is the exercise starts out missing.
        if text.strip():
            destination.parent.mkdir(parents=True, exist_ok=True)
            destination.write_text(text, encoding="utf-8")
            written.append(relative.as_posix())
    return written


class Steps(unittest.TestResult):
    """Print one line for each step instead of unittest's usual report."""

    def __init__(self) -> None:
        super().__init__()
        self.passed, self.missed = 0, 0
        self.skips = 0
        self.buffer = True

    def _line(self, test: unittest.TestCase, mark: str, detail: str = "") -> None:
        name = (test.shortDescription() or test.id().split(".")[-1]).strip()
        print(f"  {mark} {name}" + (f"\n        {detail}" if detail else ""), file=sys.__stdout__)

    def addSuccess(self, test):
        self.passed += 1
        self._line(test, "ok  ")

    def _missed(self, test, err):
        self.missed += 1
        kind, value, _ = err
        text = str(value).strip().replace("\n", "\n        ")
        if kind is NotImplementedError:
            text = "This step is still a TODO."
        elif not issubclass(kind, AssertionError):
            text = f"{kind.__name__}: {text}"
        self._line(test, "TODO" if kind is NotImplementedError else "miss", text[:900])

    def addFailure(self, test, err):
        self._missed(test, err)

    def addError(self, test, err):
        self._missed(test, err)

    def skipped_all(self) -> bool:
        return self.skips > 0 and self.passed == self.missed == 0

    def addSkip(self, test, reason):
        self.skips += 1
        self._line(test, "skip", reason)


def in_order(suite: unittest.TestSuite, source: str) -> list[unittest.TestCase]:
    """Run steps in the order they are written, not in alphabetical order."""
    lines = {node.name: node.lineno for node in ast.walk(ast.parse(source)) if isinstance(node, ast.FunctionDef)}

    def flat(item):
        if isinstance(item, unittest.TestSuite):
            for child in item:
                yield from flat(child)
        else:
            yield item

    return sorted(flat(suite), key=lambda test: lines.get(getattr(test, "_testMethodName", ""), 0))


def run_checks(folder: Path, target: Path) -> int:
    """Run inside a child process, with the learner's files first on the import path."""
    os.chdir(target)
    sys.path.insert(0, str(target))
    sys.path.insert(1, str(ROOT))
    sys.dont_write_bytecode = True
    path = folder / "check.py"
    source = path.read_text(encoding="utf-8")
    module = type(sys)("check")
    module.__file__ = str(path)
    sys.modules["check"] = module
    try:
        exec(compile(source, str(path), "exec"), module.__dict__)
    except ModuleNotFoundError as error:
        local = (target / f"{error.name}.py").exists() or any(p.stem == error.name for p in files(folder / "solution"))
        print(f"  Could not find {error.name}. " + ("Create that file first." if local else "Run: pip install -r requirements.txt"))
        return 1
    except NotImplementedError:
        print("  Your file stops while it is being imported. Finish the first TODO that is not inside a function.")
        return 1
    except Exception as error:
        print(f"  Your file could not be loaded.\n  {type(error).__name__}: {error}")
        return 1
    result = Steps()
    suite = unittest.defaultTestLoader.loadTestsFromModule(module)
    unittest.TestSuite(in_order(suite, source)).run(result)
    if result.skipped_all():
        print("  No step can run on this computer. See above for the reason.")
        return SKIPPED
    print(f"  {result.passed} of {result.passed + result.missed} steps done")
    return 0 if result.missed == 0 and result.passed else 1


def child(folder: Path, target: Path, capture: bool = False) -> subprocess.CompletedProcess:
    command = [sys.executable, str(ROOT / "lab.py"), "_run", folder.name, str(target)]
    env = {**os.environ, "PYTHONIOENCODING": "utf-8", "PYTHONUTF8": "1"}
    return subprocess.run(command, capture_output=capture, text=True, encoding="utf-8", timeout=TIMEOUT, env=env)


def verify(names: list[str]) -> int:
    """Every solution must pass its checks, and no starter may pass them all."""

    skipped: list[str] = []

    def one(folder: Path) -> tuple[str, list[str]]:
        problems = []
        with tempfile.TemporaryDirectory() as temporary:
            for label, change in (("solution", lambda text, name: solved(text)), ("starter", starter)):
                target = Path(temporary) / label
                target.mkdir()
                copy(folder, target, change, overwrite=True)
                try:
                    result = child(folder, target, capture=True)
                except subprocess.TimeoutExpired:
                    problems.append(f"{label} timed out")
                    continue
                if label == "solution" and result.returncode == SKIPPED:
                    skipped.append(folder.name)
                elif label == "solution" and result.returncode:
                    problems.append("the solution does not pass\n" + result.stdout + result.stderr[-2000:])
                if label == "starter" and not result.returncode:
                    problems.append("the starter already passes")
        return folder.name, problems

    chosen = [find(name) for name in names] or labs()
    failed = 0
    with ThreadPoolExecutor(max_workers=min(4, os.cpu_count() or 1)) as pool:
        for name, problems in pool.map(one, chosen):
            failed += bool(problems)
            if problems:
                print(f"{name}: {', '.join(problems)}")
    if skipped:
        print("not on this computer: " + ", ".join(sorted(skipped)))
    print(f"{len(chosen) - failed - len(skipped)} of {len(chosen)} labs verified")
    return 1 if failed else 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("list", help="show every lab")
    for name, text in (("start", "copy the starter files"), ("check", "test your files"), ("solution", "print a model solution")):
        sub = commands.add_parser(name, help=text)
        sub.add_argument("lab")
        if name == "start":
            sub.add_argument("--again", action="store_true", help="replace your files with fresh starter files")
    commands.add_parser("verify", help="for authors: test the labs themselves").add_argument("labs", nargs="*")
    hidden = commands.add_parser("_run")
    hidden.add_argument("lab")
    hidden.add_argument("target")
    args = parser.parse_args()

    if sys.version_info < (3, 13):
        raise SystemExit(f"These labs need Python 3.13 or newer. This is {sys.version.split()[0]}.")
    if args.command == "list":
        for folder in labs():
            print(f"{'started' if (WORK / folder.name).exists() else '       '}  {folder.name}")
        return 0
    if args.command == "verify":
        return verify(args.labs)
    folder = find(args.lab)
    target = WORK / folder.name
    if args.command == "_run":
        return run_checks(folder, Path(args.target))
    if args.command == "solution":
        for path in files(folder / "solution"):
            print(f"# ----- {path.relative_to(folder / 'solution').as_posix()} -----")
            print(solved(path.read_text(encoding="utf-8")))
        return 0
    if args.command == "start":
        if args.again and target.exists():
            kept = target.with_name(f"{target.name}.old")
            shutil.rmtree(kept, ignore_errors=True)
            target.rename(kept)
            print(f"Your earlier files are in {kept.relative_to(ROOT)}")
        target.mkdir(parents=True, exist_ok=True)
        written = copy(folder, target, starter, overwrite=False)
        print(f"{target.relative_to(ROOT)}: " + (", ".join(written) if written else "already started, nothing changed"))
        print(f"Edit the files, then run: python lab.py check {folder.name}")
        return 0
    if not target.exists():
        raise SystemExit(f"Start it first: python lab.py start {folder.name}")
    try:
        return child(folder, target).returncode
    except subprocess.TimeoutExpired:
        raise SystemExit(f"  Stopped after {TIMEOUT} seconds. Look for a loop that never ends.") from None


if __name__ == "__main__":
    sys.exit(main())
