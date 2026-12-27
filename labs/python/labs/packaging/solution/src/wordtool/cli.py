"""The command wordtool."""

import argparse
from pathlib import Path

from . import __version__
from .core import compare, count_words


def main(argv=None):
    parser = argparse.ArgumentParser(prog="wordtool")
    parser.add_argument("--version", action="version", version=__version__)
    commands = parser.add_subparsers(dest="command", required=True)
    top = commands.add_parser("top", help="show the most common words")
    top.add_argument("file", type=Path)
    top.add_argument("-n", type=int, default=5)
    both = commands.add_parser("compare", help="compare two files")
    both.add_argument("files", type=Path, nargs=2)
    options = parser.parse_args(argv)
    if options.command == "top":
        for word, count in count_words(options.file.read_text(encoding="utf-8")).most_common(options.n):
            print(f"{count:5} {word}")
    else:
        first, second = (path.read_text(encoding="utf-8") for path in options.files)
        print(f"{compare(first, second):.2f}")
    return 0


if __name__ == "__main__":
    main()
