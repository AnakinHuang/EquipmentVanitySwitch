"""Verify/recover the tracked standard; staged rollout may have different adjacent pins."""
import argparse
import hashlib
from pathlib import Path
import subprocess

from normalize_text import normalized

parser = argparse.ArgumentParser()
parser.add_argument("--require-joint", action="store_true", help="Require all five adjacent HEAD standards to match.")
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
relative = "docs/development_standard.md"
destination = root / relative
others = ("MovementSpeedLimiter", "LiveModConfig", "ProjectileEffectOpacity", "EquipmentVanitySwitch")

try:
    data = subprocess.check_output(["git", "-C", str(root), "show", "HEAD:" + relative])
    if destination.is_symlink():
        raise ValueError("Unexpected standard symlink.")
    if destination.exists() and normalized(destination.read_bytes()) != data:
        raise ValueError("Local standard content differs from HEAD; preserve and review it manually.")
    pending = []
    for name in others:
        source = root.parent / name
        try:
            adjacent = subprocess.check_output(["git", "-C", str(source), "show", "HEAD:" + relative],
                                                stderr=subprocess.DEVNULL)
            if adjacent != data:
                pending.append(name + " (different tracked revision)")
        except (OSError, subprocess.CalledProcessError):
            pending.append(name + " (not available)")
    if args.require_joint and pending:
        raise ValueError("Joint DS not synchronized: " + ", ".join(pending))
    destination.write_bytes(data)
except (OSError, UnicodeError, ValueError, subprocess.CalledProcessError) as exc:
    raise SystemExit(str(exc)) from exc

actual = hashlib.sha1(b"blob " + str(len(data)).encode() + b"\0" + data).hexdigest()
print("Local tracked development standard verified:", actual)
if pending:
    print("Staged rollout / joint verification pending:", ", ".join(pending))
else:
    print("Adjacent tracked DS bytes match in all five repositories.")
print("Run docs/check_release.py to verify this repository's canonical pin.")
