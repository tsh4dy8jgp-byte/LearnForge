import re
import unittest
from pathlib import Path

import release as r
import yaml

ID = "0123456789abcdef0123456789abcdef01234567"


class CiCd(unittest.TestCase):
    def workflow(self):
        found = yaml.safe_load(Path(".github/workflows/ci.yml").read_text(encoding="utf-8"))
        found["on"] = found.pop(True, found.get("on"))  # YAML 1.1 reads the key "on" as true
        return found

    def jobs(self):
        """(all jobs, the job that publishes the image, the other jobs)"""
        jobs = self.workflow()["jobs"]
        publish = [name for name, job in jobs.items() if any("build-push-action" in step.get("uses", "") or "docker push" in step.get("run", "") for step in job["steps"])]
        self.assertEqual(len(publish), 1, "one job builds and publishes the image")
        return jobs, jobs[publish[0]], {name: job for name, job in jobs.items() if name != publish[0]}

    def test_parse(self):
        """1. parse"""
        self.assertEqual((r.parse("v1.4.2"), r.parse("v0.10.0")), ((1, 4, 2), (0, 10, 0)))
        for bad in ("1.4.2", "v1.4", "v1.4.2-rc", "v01.0.0", "v1.4.2\n", ""):
            with self.assertRaises(ValueError, msg=repr(bad)):
                r.parse(bad)

    def test_next(self):
        """2. next_version"""
        for current, messages, expected in (((1, 4, 2), ["fix: a", "docs: b"], (1, 4, 3)), ((1, 4, 2), ["fix: a", "feat(shop): b"], (1, 5, 0)), ((1, 4, 2), ["feat!: a", "fix: b"], (2, 0, 0)),
                                            ((1, 4, 2), ["fix(api)!: a"], (2, 0, 0)), ((1, 4, 2), ["fix: a\n\nBREAKING CHANGE: gone"], (2, 0, 0)), ((0, 3, 1), ["feat!: a"], (0, 4, 0)),
                                            ((1, 0, 0), ["docs: a", "Merge branch", "chore: x"], None), ((1, 0, 0), [], None), ((1, 0, 0), ["perf: a"], (1, 0, 1)), ((1, 0, 0), ["feature request: no"], None)):
            self.assertEqual(r.next_version(current, messages), expected, messages)

    def test_tags(self):
        """3. image_tags"""
        self.assertEqual(r.image_tags("tea", "1.4.2", ID), ["tea:1.4.2", "tea:1.4", "tea:1", "tea:sha-0123456"])
        self.assertEqual(r.image_tags("tea", "0.4.2", ID), ["tea:0.4.2", "tea:0.4", "tea:sha-0123456"])
        self.assertEqual(r.image_tags("tea", "2.0.0-rc.1", ID), ["tea:2.0.0-rc.1", "tea:sha-0123456"])

    def test_notes(self):
        """4. notes"""
        self.assertEqual(r.notes((1, 5, 0), ["feat: prices", "fix(shop): totals", "docs: x", "feat(api)!: new keys", "feat: search"]),
                         "## 1.5.0\n\n### Breaking changes\n- new keys\n\n### New\n- prices\n- search\n\n### Repaired\n- totals\n")

    def test_triggers(self):
        """5. When it runs, with which rights, and for how long"""
        workflow = self.workflow()
        self.assertIsInstance(workflow["on"], dict, "name the events one by one")
        self.assertIn("pull_request", workflow["on"])
        self.assertNotIn("pull_request_target", workflow["on"], "this event gives secrets to code from strangers")
        self.assertEqual(workflow["on"]["push"].get("branches"), ["main"])
        self.assertTrue(workflow["on"]["push"].get("tags"))
        self.assertEqual(workflow["permissions"], {"contents": "read"})
        self.assertIn("cancel-in-progress", workflow.get("concurrency", {}))
        for name, job in workflow["jobs"].items():
            self.assertLessEqual(job.get("timeout-minutes", 360), 30, f"{name} needs timeout-minutes")

    def test_tests(self):
        """6. Tests with two versions of Python and PostgreSQL"""
        _, _, others = self.jobs()
        job = next((job for job in others.values() if any("pytest" in step.get("run", "") for step in job["steps"])), None)
        self.assertIsNotNone(job, "no job runs pytest")
        versions = next((value for value in job["strategy"]["matrix"].values() if len(value) > 1), [])
        self.assertTrue(len(versions) >= 2 and all(isinstance(v, str) for v in versions), 'use two versions as texts: 3.10 without quotes is the number 3.1')
        database = next(service for service in job["services"].values() if service["image"].startswith("postgres:"))
        self.assertIn("--health-cmd", database.get("options", ""))

    def test_publish(self):
        """7. Publish after the tests, only for tags, with rights of its own"""
        _, publish, others = self.jobs()
        needs = publish.get("needs", [])
        self.assertTrue(set([needs] if isinstance(needs, str) else needs) & set(others), "publish only after the tests")
        self.assertRegex(publish.get("if", ""), r"tag", "publish only for tags")
        self.assertEqual(publish.get("permissions", {}).get("packages"), "write")
        self.assertNotIn("write", str([job.get("permissions") for job in others.values()]))
        self.assertNotIn("secrets.", str(others), "jobs for pull requests need no secrets")
        self.assertNotIn(":latest", str(publish))

    def test_pinned(self):
        """8. Actions with their full commit ID, and no foreign text in run"""
        jobs, _, _ = self.jobs()
        steps = [step for job in jobs.values() for step in job["steps"]]
        for step in steps:
            if "uses" in step and not step["uses"].startswith("./"):
                self.assertRegex(step["uses"], r"@[0-9a-f]{40}$", "a tag or a branch can be moved")
            self.assertFalse(re.search(r"\$\{\{", step.get("run", "")), f"pass values through env: {step.get('run')}")
