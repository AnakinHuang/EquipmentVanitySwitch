"""Shared regression tests, no third-party Python or game dependencies."""
import contextlib
import io
from pathlib import Path
import subprocess
import tempfile
import unittest

from normalize_text import localization_issues, normalized, prepare, run


class LocalizationTests(unittest.TestCase):
    def test_native_plain_and_required_quotes(self):
        text = 'Custom: Custom Group {0}\nCustomZh: 自定义合集{0}\nTitle: "[c/FF9696:Safe]"\nCount: "{0} items"\nEmpty: ""\nLiteral: "true"\nNumber: "42"\nSpace: " x "\nEscape: "a\\nb"\n'
        self.assertEqual(localization_issues(text.encode()), [])

    def test_redundant_quotes_en_and_zh(self):
        text = 'Custom: "Custom Group {0}"\nCustomZh: "自定义合集{0}"\n'
        self.assertEqual(len(localization_issues(text.encode())), 2)

    def test_multiline_is_not_rewritten(self):
        text = "Tooltip:\n\t'''\n\tExample: \"Custom Group {0}\"\n\t'''\n"
        self.assertEqual(localization_issues(text.encode()), [])

    def test_byte_normalization_idempotent(self):
        raw = b"\xef\xbb\xbfName: Hello\r\nOther: World"
        clean = b"Name: Hello\nOther: World\n"
        self.assertEqual(normalized(raw), clean)
        self.assertEqual(normalized(clean), clean)

    def test_isolated_cr_rejected(self):
        with self.assertRaises(ValueError):
            normalized(b"Name: a\rb\n")

    def test_invalid_utf8_rejected(self):
        self.assertTrue(localization_issues(b"Name: \xff\n"))


class GitPreflightTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.loc = self.root / "Localization/Config/en-US.hjson"
        self.standard = self.root / "docs/development_standard.md"
        for path, content in ((self.loc, b"Name: Custom Group {0}\n"), (self.standard, b"Standard\n"), (self.root / "code.cs", b"source\n")):
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(content)
        self.git("init", "-q")
        self.git("config", "core.autocrlf", "false")
        self.git("add", ".")
        self.git("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-qm", "fixture")

    def git(self, *args):
        return subprocess.check_output(["git", "-C", str(self.root), *args])

    def test_safe_preflight_cleans_only_bytes(self):
        self.loc.write_bytes(b"\xef\xbb\xbfName: Custom Group {0}\r\n")
        with contextlib.redirect_stdout(io.StringIO()):
            run(self.root, True)
        self.assertEqual(self.loc.read_bytes(), b"Name: Custom Group {0}\n")
        self.assertEqual(self.git("status", "--porcelain"), b"")

    def test_translation_edit_preserved(self):
        raw = b"Name: New translation\r\n"
        self.loc.write_bytes(raw)
        with self.assertRaises(ValueError):
            run(self.root, True)
        self.assertEqual(self.loc.read_bytes(), raw)

    def test_serializer_quote_drift_not_silently_restored(self):
        raw = b'Name: "Custom Group {0}"\n'
        self.loc.write_bytes(raw)
        with self.assertRaises(ValueError):
            run(self.root, True)
        self.assertEqual(self.loc.read_bytes(), raw)

    def test_other_source_edit_blocks_all_writes(self):
        raw = b"\xef\xbb\xbfName: Custom Group {0}\r\n"
        self.loc.write_bytes(raw)
        (self.root / "code.cs").write_bytes(b"changed\n")
        with self.assertRaises(ValueError):
            run(self.root, True)
        self.assertEqual(self.loc.read_bytes(), raw)

    def test_staged_and_untracked_are_rejected(self):
        self.loc.write_bytes(b"Name: Changed\n")
        self.git("add", str(self.loc))
        with self.assertRaises(ValueError):
            prepare(self.root, True)
        self.git("restore", "--staged", str(self.loc))
        self.git("restore", str(self.loc))
        (self.root / "new.txt").write_text("keep", encoding="utf-8")
        with self.assertRaises(ValueError):
            prepare(self.root, True)

    def test_standard_content_change_blocks_all_writes(self):
        raw = b"\xef\xbb\xbfName: Custom Group {0}\r\n"
        self.loc.write_bytes(raw)
        self.standard.write_bytes(b"Different standard\n")
        with self.assertRaises(ValueError):
            run(self.root, True)
        self.assertEqual(self.loc.read_bytes(), raw)


if __name__ == "__main__":
    unittest.main(verbosity=2)
