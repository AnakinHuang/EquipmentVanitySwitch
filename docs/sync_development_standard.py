"""Verify/recover the exact tracked standard from the adjacent MSL checkout."""
import hashlib
from pathlib import Path
import subprocess

from normalize_text import normalized

root = Path(__file__).resolve().parents[1]
source = root.parent / "MovementSpeedLimiter"
relative = "docs/development_standard.md"
destination = root / relative

try:
    expected = subprocess.check_output(["git", "-C", str(root), "show", "HEAD:" + relative])
    data = subprocess.check_output(["git", "-C", str(source), "show", "HEAD:" + relative])
    if data != expected:
        raise ValueError("Adjacent MSL and SBM HEAD standards differ; synchronize both repositories first.")
    if destination.is_symlink():
        raise ValueError("Unexpected standard symlink.")
    if destination.exists() and normalized(destination.read_bytes()) != expected:
        raise ValueError("Local standard content differs from HEAD; preserve and review it manually.")
    destination.write_bytes(data)
except (OSError, UnicodeError, ValueError, subprocess.CalledProcessError) as exc:
    raise SystemExit(str(exc)) from exc

actual = hashlib.sha1(b"blob " + str(len(data)).encode() + b"\0" + data).hexdigest()
print("Shared development standard verified:", actual)
print("Run docs/check_release.py to verify the canonical hash.")
