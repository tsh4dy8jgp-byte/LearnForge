"""Reads a Dockerfile well enough to check it. It does not replace `docker build --check`."""

import json
import re
from pathlib import Path


class Stage:
    def __init__(self, image, name, steps):
        self.image, self.name, self.steps = image, name, steps

    def all(self, instruction):
        """The arguments of every instruction of this kind, in order."""
        return [argument for name, argument in self.steps if name == instruction]

    def last(self, instruction):
        return (self.all(instruction) or [None])[-1]

    def index(self, instruction, part=""):
        """Position of the first instruction of this kind that contains the text. Raise AssertionError if there is none."""
        for number, (name, argument) in enumerate(self.steps):
            if name == instruction and part in argument:
                return number
        raise AssertionError(f"no {instruction} with {part!r} in the stage {self.name or self.image}")


def read(path):
    """A list of stages. Lines that end with a backslash are joined, comments are dropped, ARGs before FROM are filled in."""
    lines = [line for line in Path(path).read_text(encoding="utf-8").splitlines() if not re.match(r"\s*#", line)]
    text = re.sub(r"\\\s*\n", " ", "\n".join(lines))
    stages, arguments = [], {}
    for line in filter(str.strip, text.splitlines()):
        name, _, argument = line.strip().partition(" ")
        name, argument = name.upper(), " ".join(argument.split())
        if name == "ARG" and not stages:
            key, _, value = argument.partition("=")
            arguments[key] = value
        elif name == "FROM":
            words = [word for word in argument.split() if not word.startswith("--")]
            image = re.sub(r"\$\{?(\w+)\}?", lambda match: arguments.get(match[1], match[0]), words[0])
            stages.append(Stage(image, words[2] if len(words) > 2 else None, []))
        else:
            assert stages, f"{name} before the first FROM"
            stages[-1].steps.append((name, argument))
    assert stages, "the Dockerfile has no FROM"
    return stages


def exec_form(argument):
    """The list of ["a", "b"], or None for the shell form."""
    try:
        value = json.loads(argument or "")
    except ValueError:
        return None
    return value if isinstance(value, list) else None
