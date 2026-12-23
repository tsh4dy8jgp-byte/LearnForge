"""Builds a container image with nothing but the standard library."""

import hashlib
import io
import json
import sys
import tarfile
from pathlib import PurePosixPath

WHITEOUT = ".wh."


def digest(data):
    """ "sha256:" and the hash of the bytes in hex."""
    # lab:begin
    return "sha256:" + hashlib.sha256(data).hexdigest()
    # lab:end


def removed(path):
    """The marker that hides a file of an earlier layer: app/key.pem -> app/.wh.key.pem"""
    # lab:begin
    path = PurePosixPath(path)
    return str(path.with_name(WHITEOUT + path.name))
    # lab:end


def layer(files):
    """A tar archive of {path: bytes}. Equal files give equal bytes: sorted, time 0, owner 0, mode 0o644."""
    # lab:begin tarfile.open(fileobj=..., mode="w"), TarInfo(path) with size, and addfile
    buffer = io.BytesIO()
    with tarfile.open(fileobj=buffer, mode="w", format=tarfile.USTAR_FORMAT) as archive:
        for path in sorted(files):
            entry = tarfile.TarInfo(path)
            entry.size, entry.mode, entry.mtime = len(files[path]), 0o644, 0
            archive.addfile(entry, io.BytesIO(files[path]))
    return buffer.getvalue()
    # lab:end


def contents(data):
    """{path: bytes} of one layer or any other tar archive."""
    with tarfile.open(fileobj=io.BytesIO(data)) as archive:
        return {entry.name: archive.extractfile(entry).read() for entry in archive if entry.isfile()}


def flatten(layers):
    """{path: bytes} that a container sees. Later layers win. Markers hide a file, or a folder with everything in it."""
    # lab:begin First apply all markers of a layer to what was there before, then add its files.
    seen = {}
    for data in layers:
        files = contents(data)
        for path in files:
            name = PurePosixPath(path)
            if name.name.startswith(WHITEOUT):
                hidden = str(name.with_name(name.name.removeprefix(WHITEOUT)))
                seen = {old: value for old, value in seen.items() if old != hidden and not old.startswith(hidden + "/")}
        seen |= {path: value for path, value in files.items() if not PurePosixPath(path).name.startswith(WHITEOUT)}
    return seen
    # lab:end


def leaked(layers):
    """Sorted paths of files that no container sees any more, but that everybody can take out of the image."""
    # lab:begin
    visible = flatten(layers)
    everything = {path for data in layers for path in contents(data) if not PurePosixPath(path).name.startswith(WHITEOUT)}
    return sorted(everything - set(visible))
    # lab:end


def dump(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":")).encode()


def build(layers, config, name):
    """The image as a tar archive that `docker load` understands. config is, for example, {"Cmd": ["/app/run"], "User": "10001"}."""
    # lab:begin Collect blobs: {digest: bytes}. Each reference is {"mediaType", "digest", "size"}. Config, then manifest, then index.
    blobs = {}

    def reference(kind, data):
        blobs[digest(data)] = data
        return {"mediaType": f"application/vnd.oci.image.{kind}", "digest": digest(data), "size": len(data)}

    layer_references = [reference("layer.v1.tar", data) for data in layers]
    image = {"architecture": "amd64", "os": "linux", "config": config, "rootfs": {"type": "layers", "diff_ids": [digest(data) for data in layers]}}
    config_reference = reference("config.v1+json", dump(image))
    manifest = {"schemaVersion": 2, "mediaType": "application/vnd.oci.image.manifest.v1+json", "config": config_reference, "layers": layer_references}
    manifest_reference = reference("manifest.v1+json", dump(manifest))
    manifest_reference["annotations"] = {"io.containerd.image.name": f"docker.io/library/{name}", "org.opencontainers.image.ref.name": name.split(":")[-1]}

    def place(reference):
        return "blobs/" + reference["digest"].replace(":", "/")

    files = {place({"digest": key}): data for key, data in blobs.items()}
    files["oci-layout"] = dump({"imageLayoutVersion": "1.0.0"})
    files["index.json"] = dump({"schemaVersion": 2, "manifests": [manifest_reference]})
    # Older versions of Docker read this file.
    files["manifest.json"] = dump([{"Config": place(config_reference), "RepoTags": [name], "Layers": [place(item) for item in layer_references]}])
    return layer(files)
    # lab:end


def verify(archive):
    """Sorted paths under blobs/ whose content does not fit the name."""
    # lab:begin
    return sorted(path for path, data in contents(archive).items() if path.startswith("blobs/") and digest(data) != path.removeprefix("blobs/").replace("/", ":"))
    # lab:end


if __name__ == "__main__":
    demo = [layer({"app/hello.txt": b"hello\n", "app/key.pem": b"secret\n"}), layer({removed("app/key.pem"): b""})]
    with open(sys.argv[1], "wb") as file:
        file.write(build(demo, {"Cmd": ["/app/hello.txt"], "User": "10001", "Env": ["GREETING=hello"]}, "tiny:1"))
    print("Files in the container:", ", ".join(flatten(demo)), "| can still be taken out:", ", ".join(leaked(demo)))
