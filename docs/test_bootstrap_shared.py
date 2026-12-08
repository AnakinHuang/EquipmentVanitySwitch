"""Offline regression fixtures; no external repository or network required."""
import contextlib
import io
import json
from pathlib import Path
import tempfile
import unittest
from bootstrap_shared import blob_sha, bootstrap, git


class BootstrapTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name) / "EVS"
        self.repo = Path(temp.name) / "Reference"
        (self.root / "docs").mkdir(parents=True)
        self.repo.mkdir()
        git("init", "-q", self.repo)
        self.files = {"docs/development_standard.md": b"sample standard\n", "docs/normalize_text.py": b"# sample script\n"}
        for i, data in enumerate(self.files.values()):
            path = self.repo / str(i)
            path.write_bytes(data)
            git("-C", self.repo, "hash-object", "-w", path)
        (self.root / "docs/shared_baseline.json").write_text(json.dumps({"files": {p: blob_sha(d) for p,d in self.files.items()}, "siblings": ["Reference"]}), encoding="utf-8")

    def run_import(self):
        with contextlib.redirect_stdout(io.StringIO()):
            bootstrap(self.root)

    def test_exact_import_and_idempotence(self):
        self.run_import()
        self.run_import()
        for p, d in self.files.items():
            self.assertEqual((self.root / p).read_bytes(), d)

    def test_existing_difference_blocks_all_writes(self):
        p = self.root / "docs/normalize_text.py"
        p.write_bytes(b"user change\n")
        with self.assertRaises(ValueError):
            self.run_import()
        self.assertEqual(p.read_bytes(), b"user change\n")
        self.assertFalse((self.root / "docs/development_standard.md").exists())

    def test_missing_blob_blocks_all_writes(self):
        p = self.root / "docs/shared_baseline.json"
        lock = json.loads(p.read_text())
        lock["files"]["docs/normalize_text.py"] = "0" * 40
        p.write_text(json.dumps(lock))
        with self.assertRaises(ValueError):
            self.run_import()
        self.assertFalse((self.root / "docs/development_standard.md").exists())

    def test_reference_status_unchanged(self):
        before = git("-C", self.repo, "status", "--porcelain")
        self.run_import()
        self.assertEqual(git("-C", self.repo, "status", "--porcelain"), before)


if __name__ == "__main__":
    unittest.main(verbosity=2)
