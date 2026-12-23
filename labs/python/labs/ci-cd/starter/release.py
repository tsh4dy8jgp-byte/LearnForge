"""Works out versions, image tags and release notes. The pipeline calls it: python release.py tags NAME VERSION COMMIT"""

import re
import sys

GROUPS = [("breaking", "Breaking changes"), ("feat", "New"), ("fix", "Repaired"), ("perf", "Faster")]


def parse(tag):
    """ "v1.4.2" -> (1, 4, 2). Raise ValueError for everything else, also for v1.4 and v01.0.0."""
    # TODO re.fullmatch, and no leading zeros
    raise NotImplementedError


def kind(message):
    """ "feat(shop): add prices" -> ("feat", "add prices"). A ! before the colon or BREAKING CHANGE: in the text -> "breaking"."""
    # TODO The first line decides, the rest may contain BREAKING CHANGE:. Unknown messages -> ("other", first line)
    raise NotImplementedError


def next_version(current, messages):
    """The next version, or None if no message asks for a release. Before 1.0.0 a breaking change raises only the second number."""
    # TODO feat raises the second number, fix and perf the third. The largest change wins.
    raise NotImplementedError


def image_tags(name, version, commit):
    """All names of the image. version is "1.4.2" or "2.0.0-rc.1", commit the full ID.

    1.4.2 -> name:1.4.2, name:1.4, name:1, name:sha-0123456. Not name:0 for 0.x, and only the exact name and sha for a pre-release.
    """
    # TODO 
    raise NotImplementedError


def notes(version, messages):
    """Release notes in Markdown: "## 1.5.0", then a heading and a list for each group of GROUPS that is not empty."""
    # TODO Other messages, such as docs: and chore:, are left out.
    raise NotImplementedError


if __name__ == "__main__" and sys.argv[1:2] == ["tags"]:
    parse(f"v{sys.argv[3].split('-')[0]}")
    print(",".join(image_tags(*sys.argv[2:5])))
