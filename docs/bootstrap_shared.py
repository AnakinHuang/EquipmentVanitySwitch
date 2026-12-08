"""Import exact pinned shared files; never modify reference repositories."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def blob_sha(data):
    return hashlib.sha1(b"blob " + str(len(data)).encode("ascii") + b"\0" + data).hexdigest()


def git(*args):
    return subprocess.run(["git", *map(str, args)], check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE).stdout


def read_blob(repo, sha):
    try:
        data = git("-C", repo, "cat-file", "blob", sha)
    except subprocess.CalledProcessError:
        return None
    if blob_sha(data) != sha:
        raise ValueError(f"Blob verification failed: {sha}")
    return data


def bootstrap(root, references=(), fetch=False):
    lock = json.loads((root / "docs/shared_baseline.json").read_text(encoding="utf-8"))
    # Resolve all bytes and check every destination before writing anything.
    pending = {}
    repos = [Path(p) for p in references] + [root.parent / p for p in lock["siblings"]]
    for rel, sha in lock["files"].items():
        dest = root / rel
        if dest.is_symlink() or dest.parent.is_symlink():
            raise ValueError(f"Unexpected symlink: {rel}")
        if dest.exists():
            if blob_sha(dest.read_bytes()) != sha:
                raise ValueError(f"Existing file differs from pinned blob; no files overwritten: {rel}")
            continue
        data = None
        for repo in repos:
            if repo.is_dir():
                data = read_blob(repo, sha)
                if data is not None:
                    break
        pending[rel] = data
    missing = [p for p, data in pending.items() if data is None]
    if missing and fetch:
        with tempfile.TemporaryDirectory(prefix="evm-reference-") as tmp:
            git("init", "--bare", "-q", tmp)
            git("-C", tmp, "fetch", "--no-tags", "--depth=1", "https://github.com/" + lock["source_repository"] + ".git", lock["source_commit"])
            if git("-C", tmp, "rev-parse", "FETCH_HEAD").decode().strip() != lock["source_commit"]:
                raise ValueError("Reference commit mismatch")
            for rel in missing:
                pending[rel] = read_blob(tmp, lock["files"][rel])
    missing = [p for p, data in pending.items() if data is None]
    if missing:
        raise ValueError("Pinned Git blobs unavailable; no files written: " + ", ".join(missing) + ". Supply --reference PATH or --fetch.")
    for rel, data in pending.items():
        if blob_sha(data) != lock["files"][rel] or (root / rel).exists():
            raise ValueError(f"Pre-write check failed: {rel}")
    for rel, data in pending.items():
        dest = root / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        with dest.open("xb") as f:
            f.write(data)
        print("Imported:", rel, lock["files"][rel])
    print(f"Shared baseline verified: {len(lock['files'])}/{len(lock['files'])}; imported {len(pending)}.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference", action="append", default=[], help="Additional existing reference repo")
    parser.add_argument("--fetch", action="store_true", help="Fetch the pinned commit into a disposable repo if needed")
    args = parser.parse_args()
    try:
        bootstrap(ROOT, args.reference, args.fetch)
    except (OSError, ValueError, subprocess.CalledProcessError) as exc:
        if isinstance(exc, subprocess.CalledProcessError):
            print(exc.stderr.decode(errors="replace"))
        raise SystemExit(str(exc)) from exc
