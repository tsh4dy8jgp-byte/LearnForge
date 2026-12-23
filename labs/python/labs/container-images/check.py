import hashlib
import json
import os
import subprocess
import tempfile
import unittest
from pathlib import Path

import tinyimage as t


class ContainerImages(unittest.TestCase):
    def image(self):
        self.layers = [t.layer({"app/a.txt": b"one", "app/key": b"secret"}), t.layer({"app/a.txt": b"two", t.removed("app/key"): b""})]
        return t.contents(t.build(self.layers, {"Cmd": ["/app/a.txt"], "User": "10001"}, "learnforge-lab:1"))

    def test_digest(self):
        """1. digest"""
        self.assertEqual(t.digest(b""), "sha256:e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")

    def test_layer(self):
        """2. layer: the same files give the same bytes"""
        a, b = t.layer({"x": b"1", "a/b": b"2"}), t.layer({"a/b": b"2", "x": b"1"})
        self.assertEqual((a, t.contents(a)), (b, {"a/b": b"2", "x": b"1"}))
        self.assertNotEqual(a, t.layer({"a/b": b"2", "x": b"3"}))

    def test_removed(self):
        """3. removed"""
        self.assertEqual((t.removed("app/key.pem"), t.removed("key")), ("app/.wh.key.pem", ".wh.key"))

    def test_flatten(self):
        """4. flatten: later layers win, markers hide"""
        layers = [t.layer({"a": b"1", "dir/x": b"x", "dir/y": b"y", "directory": b"stays"}), t.layer({"a": b"2", "b": b"3"}), t.layer({t.removed("dir"): b"", t.removed("b"): b"", "dir/new": b"n"})]
        self.assertEqual(t.flatten(layers), {"a": b"2", "directory": b"stays", "dir/new": b"n"})
        self.assertEqual(t.flatten([t.layer({t.removed("a"): b""}), t.layer({"a": b"back"})]), {"a": b"back"})

    def test_build(self):
        """5. build: index, manifest, config and layers belong together"""
        files = self.image()

        def blob(reference):
            data = files["blobs/" + reference["digest"].replace(":", "/")]
            self.assertEqual((len(data), "sha256:" + hashlib.sha256(data).hexdigest()), (reference["size"], reference["digest"]))
            return data

        self.assertEqual(json.loads(files["oci-layout"]), {"imageLayoutVersion": "1.0.0"})
        manifest = json.loads(blob(json.loads(files["index.json"])["manifests"][0]))
        config = json.loads(blob(manifest["config"]))
        self.assertEqual([blob(item) for item in manifest["layers"]], self.layers)
        self.assertEqual((config["config"]["User"], config["rootfs"]["diff_ids"]), ("10001", [t.digest(data) for data in self.layers]))
        old = json.loads(files["manifest.json"])[0]
        self.assertEqual((old["RepoTags"], [files[path] for path in old["Layers"]]), (["learnforge-lab:1"], self.layers))

    def test_verify(self):
        """6. verify finds changed parts"""
        files = self.image()
        self.assertEqual(t.verify(t.layer(files)), [])
        victim = sorted(path for path in files if path.startswith("blobs/"))[1]
        self.assertEqual(t.verify(t.layer({**files, victim: files[victim] + b" "})), [victim])

    def test_leaked(self):
        """7. leaked: what was deleted too late"""
        self.image()
        self.assertEqual(t.leaked(self.layers), ["app/key"])
        self.assertEqual(t.leaked(self.layers[:1]), [])

    @unittest.skipUnless(os.environ.get("LAB_DOCKER"), "set LAB_DOCKER=1 to load the image into Docker")
    def test_docker(self):
        """8. Docker accepts the image"""
        self.image()
        with tempfile.TemporaryDirectory() as folder:
            Path(folder, "image.tar").write_bytes(t.build(self.layers, {"Cmd": ["/app/a.txt"], "User": "10001"}, "learnforge-lab:1"))
            subprocess.run(["docker", "load", "-i", str(Path(folder, "image.tar"))], check=True, capture_output=True, text=True)
            try:
                shown = subprocess.run(["docker", "image", "inspect", "learnforge-lab:1", "--format", "{{.Config.User}}"], check=True, capture_output=True, text=True)
                self.assertEqual(shown.stdout.strip(), "10001")
                id = subprocess.run(["docker", "create", "learnforge-lab:1"], check=True, capture_output=True, text=True).stdout.strip()
                subprocess.run(["docker", "cp", f"{id}:/app", folder], check=True, capture_output=True)
                subprocess.run(["docker", "rm", id], check=True, capture_output=True)
                self.assertEqual({path.name: path.read_bytes() for path in Path(folder, "app").iterdir()}, {"a.txt": b"two"})
            finally:
                subprocess.run(["docker", "image", "rm", "learnforge-lab:1"], capture_output=True)
