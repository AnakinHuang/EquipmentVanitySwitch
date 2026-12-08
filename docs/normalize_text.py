"""Shared native localization checks; never reserialize HJSON."""
import argparse
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[1]
STANDARD = "docs/development_standard.md"
SIMPLE_QUOTED = re.compile(r'^[ \t]*[\w.-]+:[ \t]+"([^"\\\r\n]+)"[ \t]*$')


def normalized(raw):
    raw.decode("utf-8-sig")
    if raw.startswith(b"\xef\xbb\xbf"):
        raw = raw[3:]
    raw = raw.replace(b"\r\n", b"\n")
    if b"\r" in raw:
        raise ValueError("Unexpected isolated CR; review manually.")
    return raw if raw.endswith(b"\n") else raw + b"\n"


def redundant_quotes(text):
    """Lint only a conservative, simple scalar subset, outside multiline text.

    Do not infer that complex HJSON values can be unquoted. The target native
    serializer, not this lint, is the authority on all other formatting.
    """
    multiline = False
    for number, line in enumerate(text.splitlines(), 1):
        # Unknown comment layout: do not attempt to parse the rest of the file.
        if not multiline and "/*" in line:
            return
        if line.strip() == "'''" or re.fullmatch(r"[ \t]*[\w.-]+:[ \t]*'''[ \t]*", line):
            multiline = not multiline
            continue
        if multiline or "'''" in line:
            continue
        match = SIMPLE_QUOTED.fullmatch(line)
        if match is None:
            continue
        value = match[1]
        if value != value.strip() or not value[0].isalpha():
            continue
        if value in {"true", "false", "null"}:
            continue
        plain = re.sub(r"\{[0-9]+\}", "0", value)
        if all(ch.isalnum() or ch in " _-" for ch in plain):
            yield number


def localization_issues(raw):
    try:
        clean = normalized(raw)
    except (UnicodeError, ValueError) as exc:
        return [str(exc)]
    issues = []
    if clean != raw:
        issues.append("UTF-8 without BOM, LF and final newline required; run docs/normalize_text.py")
    issues.extend(f"line {n}: redundant quotes around simple scalar; use native serializer form"
                  for n in redundant_quotes(clean.decode("utf-8")))
    return issues


def git(root, *args):
    return subprocess.check_output(["git", "-C", str(root), *args])


def prepare(root, preflight=False):
    paths = sorted((root / "Localization").rglob("*.hjson")) + [root / STANDARD]
    allowed = {p.relative_to(root).as_posix() for p in paths}
    if preflight:
        if git(root, "diff", "--cached", "--name-only", "-z"):
            raise ValueError("Staged changes present; no files changed.")
        if git(root, "ls-files", "--others", "--exclude-standard", "-z"):
            raise ValueError("Untracked files present; no files changed.")
        dirty = {p.decode("utf-8") for p in git(root, "diff", "--no-renames", "--name-only", "-z").split(b"\0") if p}
        if dirty - allowed:
            raise ValueError("Other tracked changes: " + ", ".join(sorted(dirty - allowed)) + "; no files changed.")
    changes = []
    for path in paths:
        rel = path.relative_to(root).as_posix()
        if path.is_symlink():
            raise ValueError(f"Unexpected symlink: {rel}")
        old = path.read_bytes()
        new = normalized(old)
        if preflight or rel == STANDARD:
            if new != git(root, "show", "HEAD:" + rel):
                raise ValueError(f"{rel} differs from HEAD beyond byte normalization; review diff, no files changed.")
        if rel != STANDARD:
            issues = localization_issues(new)
            if issues:
                raise ValueError(f"{rel}: " + "; ".join(issues) + "; no files changed.")
        if old != new:
            changes.append((path, old, new))
    return changes


def run(root, preflight=False):
    changes = prepare(root, preflight)
    # Finish validating all candidates before writing any of them.
    for path, old, _ in changes:
        if path.read_bytes() != old:
            raise ValueError(f"File changed during validation: {path}")
    for path, _, new in changes:
        path.write_bytes(new)
        print("Normalized:", path.relative_to(root))
    if preflight and git(root, "status", "--porcelain", "--untracked-files=all"):
        raise ValueError("Working tree still not clean; review git status.")
    print(f"Normalized {len(changes)} file(s)." + (" Clean preflight PASS." if preflight else " Run docs/check_release.py next."))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preflight", action="store_true", help="Only normalize bytes proven equal to HEAD; reject all other changes.")
    args = parser.parse_args()
    try:
        run(ROOT, args.preflight)
    except (OSError, UnicodeError, ValueError, subprocess.CalledProcessError) as exc:
        raise SystemExit(str(exc)) from exc
