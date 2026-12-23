# lab:begin python -m textkit notes.txt prints three lines: words: 19, minutes: 1, slug: why-small-modules-help
import sys
from pathlib import Path

from textkit import reading_minutes, slugify, word_count


def main(arguments):
    if len(arguments) != 1:
        print("usage: python -m textkit FILE", file=sys.stderr)
        return 2
    text = Path(arguments[0]).read_text(encoding="utf-8")
    print("words:", word_count(text))
    print("minutes:", reading_minutes(text))
    print("slug:", slugify(text.splitlines()[0]))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
# lab:end
