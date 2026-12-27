"""The command minisearch."""

import argparse
import sys
from pathlib import Path

from .index import Index
from .query import QueryError
from .text import tokenize


def excerpt(text: str, words: set[str], around: int = 6) -> str:
    """Some words around the first hit."""
    parts = text.split()
    hit = next((n for n, part in enumerate(parts) if words & set(tokenize(part))), 0)
    return " ".join(parts[max(0, hit - around):hit + around + 1])


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(prog="minisearch")
    parser.add_argument("--index", type=Path, default=Path("index.json"), help="file of the index (default: index.json)")
    commands = parser.add_subparsers(dest="command", required=True)
    add = commands.add_parser("add", help="add all .txt files of a folder")
    add.add_argument("folder", type=Path)
    search = commands.add_parser("search", help="find documents")
    search.add_argument("query")
    search.add_argument("-n", type=int, default=10, help="how many results")
    commands.add_parser("stats", help="show the size of the index")
    options = parser.parse_args(argv)
    try:
        index = Index.load(options.index) if options.index.exists() else Index()
        if options.command == "add":
            for path in sorted(options.folder.rglob("*.txt")):
                index.add(str(path), path.read_text(encoding="utf-8"))
            index.save(options.index)
            print(f"{len(index)} documents")
        elif options.command == "stats":
            print(f"{len(index)} documents")
        else:
            results = index.search(options.query, options.n)
            for id, score in results:
                text = Path(id).read_text(encoding="utf-8") if Path(id).is_file() else ""
                print(f"{score:.2f}  {id}  {excerpt(text, set(tokenize(options.query)))}")
            return 0 if results else 1
    except (QueryError, ValueError, OSError) as error:
        print(f"minisearch: {error}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
