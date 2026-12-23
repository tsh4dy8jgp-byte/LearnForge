"""Works out versions, image tags and release notes. The pipeline calls it: python release.py tags NAME VERSION COMMIT"""

import re
import sys

GROUPS = [("breaking", "Breaking changes"), ("feat", "New"), ("fix", "Repaired"), ("perf", "Faster")]


def parse(tag):
    """ "v1.4.2" -> (1, 4, 2). Raise ValueError for everything else, also for v1.4 and v01.0.0."""
    # lab:begin re.fullmatch, and no leading zeros
    match = re.fullmatch(r"v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)", tag)
    if not match:
        raise ValueError(f"{tag} is no version like v1.4.2")
    return tuple(map(int, match.groups()))
    # lab:end


def kind(message):
    """ "feat(shop): add prices" -> ("feat", "add prices"). A ! before the colon or BREAKING CHANGE: in the text -> "breaking"."""
    # lab:begin The first line decides, the rest may contain BREAKING CHANGE:. Unknown messages -> ("other", first line)
    first, _, rest = message.strip().partition("\n")
    match = re.match(r"(\w+)(\([^)]*\))?(!)?: *(.+)", first)
    if not match:
        return "other", first
    breaking = match[3] or re.search(r"^BREAKING[ -]CHANGE: ", rest, re.MULTILINE)
    return ("breaking" if breaking else match[1].lower()), match[4]
    # lab:end


def next_version(current, messages):
    """The next version, or None if no message asks for a release. Before 1.0.0 a breaking change raises only the second number."""
    # lab:begin feat raises the second number, fix and perf the third. The largest change wins.
    kinds = {kind(message)[0] for message in messages}
    major, minor, patch = current
    if "breaking" in kinds:
        return (major + 1, 0, 0) if major else (0, minor + 1, 0)
    if "feat" in kinds:
        return major, minor + 1, 0
    if kinds & {"fix", "perf"}:
        return major, minor, patch + 1
    return None
    # lab:end


def image_tags(name, version, commit):
    """All names of the image. version is "1.4.2" or "2.0.0-rc.1", commit the full ID.

    1.4.2 -> name:1.4.2, name:1.4, name:1, name:sha-0123456. Not name:0 for 0.x, and only the exact name and sha for a pre-release.
    """
    # lab:begin
    tags = [version]
    if "-" not in version:
        major, minor, _ = version.split(".")
        tags.append(f"{major}.{minor}")
        if major != "0":
            tags.append(major)
    return [f"{name}:{tag}" for tag in [*tags, f"sha-{commit[:7]}"]]
    # lab:end


def notes(version, messages):
    """Release notes in Markdown: "## 1.5.0", then a heading and a list for each group of GROUPS that is not empty."""
    # lab:begin Other messages, such as docs: and chore:, are left out.
    changes = [kind(message) for message in messages]
    parts = [f"## {'.'.join(map(str, version))}"]
    for name, title in GROUPS:
        lines = [f"- {text}" for group, text in changes if group == name]
        if lines:
            parts.append(f"### {title}\n" + "\n".join(lines))
    return "\n\n".join(parts) + "\n"
    # lab:end


if __name__ == "__main__" and sys.argv[1:2] == ["tags"]:
    parse(f"v{sys.argv[3].split('-')[0]}")
    print(",".join(image_tags(*sys.argv[2:5])))
