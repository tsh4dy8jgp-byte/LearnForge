"""Makes pods restart when their settings change.

python checksum.py config.yaml app.yaml writes the checksum of all ConfigMaps into the annotation of the pod template.
"""

import hashlib
import json
import re
import sys
from pathlib import Path

import yaml

ANNOTATION = "learnforge.example/config"


def checksum(documents):
    """16 hex digits that depend on the names and values of all ConfigMaps, but not on their order or on other kinds."""
    # lab:begin json.dumps with sort_keys=True gives equal texts for equal settings.
    settings = {document["metadata"]["name"]: document.get("data", {}) for document in documents if document["kind"] == "ConfigMap"}
    return hashlib.sha256(json.dumps(settings, sort_keys=True).encode()).hexdigest()[:16]
    # lab:end


if __name__ == "__main__":
    value = checksum(list(yaml.safe_load_all(Path(sys.argv[1]).read_text(encoding="utf-8"))))
    path = Path(sys.argv[2])
    path.write_text(re.sub(rf"({re.escape(ANNOTATION)}: ).*", rf'\g<1>"{value}"', path.read_text(encoding="utf-8")), encoding="utf-8")
    print(value)
