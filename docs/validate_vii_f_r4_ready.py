#!/usr/bin/env python3
"""EVS VII-F r4: pinned sync and scoped tests, then filtered evidence export.
Does not build the Mod, edit configs, upload logs, or claim runtime acceptance.
"""
import argparse
import datetime as dt
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile

BRANCH = "feature/v4.1.1-antisocial-style-equipment"
SOURCE_PIN = "6edff97c878b068d35c94a099fdc45ab623a4ae2"
DOCS_PIN = "e0545e883375598615ef8810f80390e9d489755b"
RUNNER_PIN = "464593f675e3dfc45bf5b213ed71c810cb9724cb"
PREVIOUS_RUNNER_PIN = "f285aea3fe7fde5391c762b4f8c2a07db82d9355"
DS = "1390b9ad751f9dbcae217c4c0083b4a1434335db"
NAME = "EquipmentVanitySwitch"

TARGET_HASH = "a77d5c150323acb3cf12dd13c5ce2b928eeced9b99768cd59f71a81a68027141"
CECIL_HASH = "831dca77470d85cb6ffbea3072daa7a3df5b7c9fcfd9c3f43674a9be99d4bfcf"
MVID = "8805824b-0d0b-4ae4-a8c3-1512ad3fe91c"

PY_TESTS = [("test_normalize_text.py", 12), ("test_bootstrap_shared.py", 4)]
CS_TESTS = [
    ("VanitySlotPolicyTests", 77),
    ("FunctionalAccessoryPolicyTests", 52),
    ("AccessoryExecutionTests", 23),
    ("AccessoryOccupancyTests", 12),
    ("FunctionalArmorPolicyTests", 31),
    ("ArmorSetPolicyTests", 15),
    ("EquipmentObservationTests", 27),
]
NATIVE_TESTS = [
    ("Native argument layout", 8),
    ("Native functional anchors", 8),
    ("Native armor set anchors", 10),
]
TOTAL = sum(n for _, n in PY_TESTS + CS_TESTS + NATIVE_TESTS)
assert TOTAL == 279

SNAPSHOT_FILES = [
    f"Localization/Config/en-US_Mods.{NAME}.hjson",
    f"Localization/Config/zh-Hans_Mods.{NAME}.hjson",
    "docs/development_standard.md",
]


def now():
    return dt.datetime.now().astimezone().isoformat()


def sha(path):
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def blob(data):
    return hashlib.sha1(b"blob " + str(len(data)).encode("ascii") + b"\0" + data).hexdigest()


def metadata(path):
    return {
        "sha256": sha(path),
        "bytes": path.stat().st_size,
        "mtime_ns": path.stat().st_mtime_ns,
    } if path.is_file() else None


def require(ok, message):
    if not ok:
        raise RuntimeError(message)


def passed_count(output, n, label=None):
    prefix = re.escape(label) + r":\s*" if label else r"(?:[^\r\n]*?:\s*)?"
    return bool(re.search(r"(?m)^" + prefix + rf"{n}/{n}\s+PASS\s*$", output))


def py_pass(output, n):
    return bool(
        re.search(rf"(?m)^Ran {n} tests? in ", output)
        and re.search(r"(?m)^OK\s*$", output)
    )


def discover_tml(explicit=None):
    if explicit:
        candidate = Path(explicit).expanduser().resolve()
        require((candidate / "tModLoader.dll").is_file(), "Missing tModLoader.dll in --tml path: " + str(candidate))
        require(sha(candidate / "tModLoader.dll") == TARGET_HASH, "Pinned tModLoader.dll hash mismatch: " + str(candidate))
        return candidate

    roots = set()
    env_path = os.environ.get("TML_DIR")
    if env_path:
        roots.add(Path(env_path).expanduser())

    if os.name == "nt":
        try:
            import winreg
            registry_locations = [
                (winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam"),
                (winreg.HKEY_LOCAL_MACHINE, r"Software\Valve\Steam"),
                (winreg.HKEY_LOCAL_MACHINE, r"Software\WOW6432Node\Valve\Steam"),
            ]
            access = winreg.KEY_READ | getattr(winreg, "KEY_WOW64_64KEY", 0)
            for hive, key in registry_locations:
                try:
                    with winreg.OpenKey(hive, key, 0, access) as handle:
                        for value in ("SteamPath", "InstallPath"):
                            try:
                                raw, _ = winreg.QueryValueEx(handle, value)
                                if raw:
                                    roots.add(Path(raw))
                            except OSError:
                                pass
                except OSError:
                    pass
        except ImportError:
            pass

    libraries = set(roots)
    for root in list(roots):
        vdf = root / "steamapps" / "libraryfolders.vdf"
        if not vdf.is_file():
            continue
        try:
            content = vdf.read_text(encoding="utf-8", errors="replace")
        except OSError:
            continue
        for raw in re.findall(r'"(?:path|[0-9]+)"\s*"([^"]+)"', content, flags=re.IGNORECASE):
            libraries.add(Path(raw.replace("\\\\", "\\")))

    candidates = set()
    for library in libraries:
        candidate = library / "steamapps" / "common" / "tModLoader"
        if (candidate / "tModLoader.dll").is_file():
            candidates.add(candidate.resolve())
    matching = [p for p in candidates if sha(p / "tModLoader.dll") == TARGET_HASH]
    if len(matching) == 1:
        return matching[0]
    if len(matching) > 1:
        raise RuntimeError("Multiple Steam tModLoader installs match the pinned assembly; pass --tml: " +
                           "; ".join(map(str, sorted(matching))))
    raise RuntimeError(
        "Could not uniquely discover the pinned tModLoader install. "
        "Pass --tml PATH or set TML_DIR. Candidates: " +
        ("; ".join(map(str, sorted(candidates))) if candidates else "(none)")
    )


class Runner:
    def __init__(self, folder, repo, tml):
        self.folder = folder
        self.repo = repo
        self.tml = tml
        self.log = folder / "runner.log"
        self.pin = None

    def note(self, message):
        print(message, flush=True)
        with self.log.open("a", encoding="utf-8") as f:
            f.write(f"[{now()}] {message}\n")

    def run(self, args, cwd=None, binary=False, allow_fail=False, timeout=300):
        args = [str(x) for x in args]
        self.note("$ " + subprocess.list2cmdline(args))
        result = subprocess.run(
            args, cwd=cwd or self.repo, stdout=subprocess.PIPE,
            stderr=subprocess.PIPE, timeout=timeout
        )
        out = result.stdout.decode("utf-8", errors="replace")
        err = result.stderr.decode("utf-8", errors="replace")
        with self.log.open("a", encoding="utf-8") as f:
            f.write((f"[binary stdout: {len(result.stdout)} bytes]\n" if binary else out) +
                    "\n" + err + f"\nexit={result.returncode}\n")
        if not binary and out.strip():
            print(out.strip(), flush=True)
        if err.strip():
            print(err.strip(), flush=True)
        if not allow_fail:
            require(result.returncode == 0, f"Command failed ({result.returncode}): {args[0]} {args[1]}")
        return result if binary or allow_fail else out + "\n" + err

    def git(self, *args, binary=False):
        return self.run(["git", "-C", self.repo, *args], binary=binary)

    def git_text(self, *args):
        return self.git(*args, binary=True).stdout.decode("utf-8", errors="replace").strip()

    def raw_git(self, *args):
        return self.git(*args, binary=True).stdout

    def stopped(self):
        ps = (
            r"$ErrorActionPreference='Stop'; "
            r"$p=Get-CimInstance Win32_Process | Where-Object { "
            r"$_.Name -match '^tModLoader.*\.exe$' -or "
            r"($_.Name -eq 'dotnet.exe' -and $_.CommandLine -match 'tModLoader\.dll') }; "
            r"if ($p) { $p.ProcessId -join ',' }"
        )
        output = self.run(
            ["powershell.exe", "-NoProfile", "-Command", ps],
            binary=True
        ).stdout.decode("utf-8", errors="replace").strip()
        require(not output, "Close tModLoader client/server completely before this phase. PIDs: " + output)

    def safe_git_state(self):
        top = Path(self.git_text("rev-parse", "--show-toplevel")).resolve()
        require(top == self.repo.resolve(), "Wrong Git repository root")
        require(self.git_text("branch", "--show-current") == BRANCH, "Wrong branch; no branch switch performed")
        origin = self.git_text("remote", "get-url", "origin").lower().rstrip("/")
        allowed = {
            "https://github.com/anakinhuang/equipmentvanityswitch.git",
            "https://github.com/anakinhuang/equipmentvanityswitch",
            "git@github.com:anakinhuang/equipmentvanityswitch.git",
            "ssh://git@github.com/anakinhuang/equipmentvanityswitch.git",
            "ssh://git@ssh.github.com:443/anakinhuang/equipmentvanityswitch.git",
        }
        require(origin in allowed, "Unexpected origin: " + origin)
        for flag in self.raw_git("ls-files", "-v", "-z").split(b"\0"):
            require(not flag or (not flag[:1].islower() and flag[:1] != b"S"),
                    "Hidden/skip-worktree index entries; review manually")
        for name in ("MERGE_HEAD", "CHERRY_PICK_HEAD", "REVERT_HEAD", "rebase-merge", "rebase-apply", "sequencer"):
            path = Path(self.git_text("rev-parse", "--git-path", name))
            path = path if path.is_absolute() else self.repo / path
            require(not path.exists(), "Unfinished Git operation: " + name)

    def status(self):
        return self.raw_git("status", "--porcelain=v1", "-z", "--untracked-files=all",
                            "--ignore-submodules=none")

    def save_diff(self, stage):
        commands = [
            ("working", ["diff", "--binary", "HEAD", "--"]),
            ("staged", ["diff", "--binary", "--cached", "--"]),
            ("status", ["status", "--porcelain=v1", "--untracked-files=all"]),
        ]
        for suffix, args in commands:
            (self.folder / f"{stage}_{suffix}.txt").write_bytes(self.raw_git(*args))

    def target(self):
        self.tml = discover_tml(self.tml)
        target = self.tml / "tModLoader.dll"
        cecil = self.tml / "Libraries/mono.cecil/0.11.6/lib/netstandard2.0/Mono.Cecil.dll"
        require(cecil.is_file(), "Missing pinned Mono.Cecil assembly: " + str(cecil))
        require(sha(cecil) == CECIL_HASH, "Pinned Mono.Cecil hash mismatch: " + str(cecil))
        return target, cecil

    def snapshot(self, stage, ref=None):
        result = {}
        for rel in SNAPSHOT_FILES:
            dest = self.folder / stage / NAME / rel
            dest.parent.mkdir(parents=True, exist_ok=True)
            data = self.raw_git("show", f"{ref}:{rel}") if ref else (self.repo / rel).read_bytes()
            dest.write_bytes(data)
            result[rel] = {
                "sha256": hashlib.sha256(data).hexdigest(),
                "git_blob": blob(data),
                "bytes": len(data),
            }
        return result

    def test(self, report, name, expected, args, validate):
        self.note(f"=== {name}: expected {expected} ===")
        record = {"expected": expected, "started": now(), "status": "RUNNING"}
        report["tests"][name] = record
        try:
            output = self.run(args, timeout=600)
            require(validate(output), f"{name}: exact {expected}/{expected} PASS result not found")
            record.update(status="PASS", passed=expected)
        except Exception:
            record.update(status="FAIL")
            raise
        finally:
            record["finished"] = now()
            write_json(self.folder / "sync_report.json", report)

    def fixtures(self, report, target, cecil):
        with tempfile.TemporaryDirectory(prefix="EVS_VII_F_r4_Cecil_") as tmp:
            root = Path(tmp)
            docs = self.repo / "docs"
            for name in ("native_argument_layout_tests", "native_functional_anchors_tests",
                         "native_armor_set_anchors_tests"):
                shutil.copyfile(docs / (name + ".cs.txt"), root / (name + ".cs"))
            shutil.copyfile(self.repo / "Common/Vanity/NativeArgumentLayout.cs",
                            root / "NativeArgumentLayout.cs")
            import xml.sax.saxutils as xml
            project = (
                '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                '<TargetFramework>net8.0</TargetFramework></PropertyGroup><ItemGroup>'
                f'<Reference Include="Mono.Cecil"><HintPath>{xml.escape(str(cecil))}</HintPath>'
                '</Reference></ItemGroup></Project>'
            )
            (root / "Probe.csproj").write_text(project, encoding="utf-8")
            program = (
                "using System;\nusing Mono.Cecil;\n"
                "internal static class Program { static int Main(string[] args) { "
                "using var a=AssemblyDefinition.ReadAssembly(args[0]);\n"
                f'if(a.MainModule.Mvid!=new Guid("{MVID}"))'
                'throw new InvalidOperationException("Target MVID mismatch");\n'
                'Console.WriteLine("Target MVID: "+a.MainModule.Mvid);\n'
                "NativeArgumentLayoutTests.Run(a);NativeFunctionalAnchorsTests.Run(a);"
                "NativeArmorSetAnchorsTests.Run(a);return 0; }}\n"
            )
            (root / "Program.cs").write_text(program, encoding="utf-8")
            self.run(["dotnet", "build", root / "Probe.csproj", "-c", "Release",
                      "--ignore-failed-sources", "-v:q"], timeout=600)
            output = self.run(["dotnet", root / "bin/Release/net8.0/Probe.dll", target], timeout=180)
            (self.folder / "native_fixture_tests.txt").write_text(output, encoding="utf-8")
            for name, expected in NATIVE_TESTS:
                ok = passed_count(output, expected, name)
                report["tests"][name] = {
                    "expected": expected, "passed": expected if ok else 0,
                    "status": "PASS" if ok else "FAIL",
                }
                require(ok, "Missing exact target fixture result: " + name)

    def sync(self):
        report = {
            "runner": "VII_F_r4",
            "source_pin": SOURCE_PIN,
            "docs_pin": DOCS_PIN,
            "runner_parent": RUNNER_PIN,
            "ds": DS,
            "started": now(),
            "status": "STARTED",
            "expected_total": TOTAL,
            "repo": str(self.repo),
            "tests": {},
            "manual_build_reload": "NOT_RUN_BY_RUNNER",
            "full_client_log": "NOT_COPIED",
        }
        try:
            self.stopped()
            self.safe_git_state()
            self.pin = self.git_text("rev-parse", "HEAD")
            report["pin"] = self.pin
            require(self.git_text("rev-parse", "HEAD^") == RUNNER_PIN and
                    self.git_text("rev-parse", "HEAD^^") == PREVIOUS_RUNNER_PIN and
                    self.git_text("rev-parse", "HEAD^^^") == DOCS_PIN and
                    self.git_text("rev-parse", "HEAD^^^^") == SOURCE_PIN,
                    "Unexpected pinned commit chain; pull the reviewed r4 branch and do not cherry-pick partial commits")
            self.git("fetch", "origin", BRANCH)
            require(self.git_text("rev-parse", "FETCH_HEAD") == self.pin,
                    "Local HEAD differs from origin. Run git pull --ff-only origin " + BRANCH)
            require(not self.status(), "Dirty worktree; review manually before running tests")
            target, cecil = self.target()
            report["target"] = {
                "path": str(target), "sha256": sha(target),
                "cecil_sha256": sha(cecil), "mvid_expected": MVID,
            }
            self.run([sys.executable, "docs/normalize_text.py", "--preflight"])
            self.run([sys.executable, "docs/check_release.py"])
            require(not self.status(), "Structural checks changed the worktree")
            require(blob((self.repo / "docs/development_standard.md").read_bytes()) == DS,
                    "Canonical Development Standard blob mismatch")
            report["before_build"] = self.snapshot("before_build")
            for name, expected in PY_TESTS:
                self.test(report, name, expected,
                          [sys.executable, "docs/" + name],
                          lambda output, n=expected: py_pass(output, n))
            with tempfile.TemporaryDirectory(prefix="EVS_VII_F_r4_policy_") as tmp:
                isolated = Path(tmp)
                archive = self.raw_git("archive", "--format=zip", self.pin)
                import io
                with zipfile.ZipFile(io.BytesIO(archive)) as z:
                    z.extractall(isolated)
                for name, expected in CS_TESTS:
                    self.test(
                        report, name, expected,
                        ["dotnet", "run", "--project", isolated / f"docs/tests/{name}.csproj",
                         "--configuration", "Release", "--artifacts-path",
                         isolated / "artifacts" / name],
                        lambda output, n=expected: passed_count(output, n),
                    )
            self.fixtures(report, target, cecil)
            passed = sum(x.get("passed", 0) for x in report["tests"].values())
            require(passed == TOTAL, f"Suite total mismatch: {passed}/{TOTAL}")
            self.stopped()
            require(self.git_text("rev-parse", "HEAD") == self.pin and not self.status(),
                    "Unexpected source changes during tests")
            self.target()
            log = self.tml / "tModLoader-Logs" / "client.log"
            report["client_log_before_build"] = metadata(log)
            report["status"] = "SYNC_AND_SCOPED_TESTS_PASS"
            report["passed_total"] = passed
            self.note(f"=== {passed}/{TOTAL} automated checks PASS; Build + Reload NOT RUN ===")
        except Exception as exc:
            report["status"] = "BLOCKED"
            report["error"] = str(exc)
            self.note("BLOCKED: " + str(exc))
            try:
                self.save_diff("blocked")
            except Exception:
                pass
        finally:
            report["finished"] = now()
            write_json(self.folder / "sync_report.json", report)
            archive = self.pack("sync")
            print("Evidence ZIP:", archive)
        return 0 if report["status"] == "SYNC_AND_SCOPED_TESTS_PASS" else 1

    def export(self):
        report = {
            "runner": "VII_F_r4_EXPORT",
            "started": now(),
            "status": "EXPORT_ONLY",
            "full_client_log": "NOT_COPIED",
            "manual_runtime_acceptance": "NOT_CLAIMED",
        }
        try:
            self.stopped()
            self.safe_git_state()
            prior = json.loads((self.folder / "sync_report.json").read_text(encoding="utf-8"))
            head = self.git_text("rev-parse", "HEAD")
            require(prior.get("pin") == head and
                    prior.get("status") == "SYNC_AND_SCOPED_TESTS_PASS",
                    "No successful scoped test report for this exact HEAD")
            self.target()
            report["head"] = head
            report["target"] = {"sha256": sha(self.tml / "tModLoader.dll")}
            self.save_diff("after_build")
            report["after_build"] = self.snapshot("after_build")
            before = prior.get("before_build", {})
            report["localization_changes"] = {
                rel: ("UNCHANGED" if report["after_build"][rel]["sha256"] == before.get(rel, {}).get("sha256")
                      else "CHANGED_REVIEW_VISUALLY")
                for rel in SNAPSHOT_FILES if rel.startswith("Localization/")
            }
            log = self.tml / "tModLoader-Logs" / "client.log"
            require(log.is_file(), "Missing client.log after Build + Reload")
            report["client_log"] = metadata(log)
            report["client_log_changed"] = report["client_log"] != prior.get("client_log_before_build")
            lines = log.read_text(encoding="utf-8", errors="replace").splitlines()
            selected = [
                f"{i}: {line}" for i, line in enumerate(lines, 1)
                if "[EVS]" in line or "EquipmentVanitySwitch" in line
            ]
            (self.folder / "EVS_log_extract.txt").write_text(
                "\n".join(selected[-500:]) + ("\n" if selected else ""), encoding="utf-8"
            )
            report["filtered_evs_lines"] = len(selected)
            report["full_client_log"] = "REMAINS_LOCAL"
            report["status"] = "EXPORT_CAPTURED" if report["client_log_changed"] else "REVIEW_REQUIRED"
            report["review_note"] = (
                "Filtered EVS lines only. The complete client.log remains in the local tModLoader log folder. "
                "This export does not certify the manual acceptance checklist."
            )
            self.note("Filtered EVS evidence captured; full client.log remains local.")
        except Exception as exc:
            report["status"] = "BLOCKED"
            report["error"] = str(exc)
            self.note("EXPORT BLOCKED: " + str(exc))
        finally:
            report["finished"] = now()
            write_json(self.folder / "export_report.json", report)
            archive = self.pack("export")
            print("Evidence ZIP:", archive)
        return 0 if report["status"] == "EXPORT_CAPTURED" else 1

    def pack(self, kind):
        path = self.folder.parent / (self.folder.name + "_" + kind + ".zip")
        with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
            for file in sorted(self.folder.rglob("*")):
                if file.is_file():
                    z.write(file, file.relative_to(self.folder).as_posix())
        with zipfile.ZipFile(path) as z:
            require(z.testzip() is None, "ZIP CRC failure")
        return path


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("phase", choices=["sync", "export"], nargs="?", default="sync")
    parser.add_argument(
        "--mod-sources", type=Path,
        default=Path.home() / "Documents" / "My Games" / "Terraria" / "tModLoader" / "ModSources",
    )
    parser.add_argument("--tml", type=Path, default=None,
                        help="Explicit tModLoader install path; otherwise Steam registry/libraryfolders.vdf discovery")
    parser.add_argument("--evidence", type=Path, default=Path.home() / "Desktop" / "QoL_Validation")
    parser.add_argument("--run", type=Path, help="Existing sync run directory for export")
    args = parser.parse_args()

    if args.phase == "sync":
        if args.run:
            parser.error("--run is only for export")
        args.evidence.mkdir(parents=True, exist_ok=True)
        folder = args.evidence / ("VII_F_r4_" + dt.datetime.now().strftime("%Y%m%d_%H%M%S_%f"))
        folder.mkdir()
    else:
        if not args.run:
            parser.error("Specify --run with the exact run directory printed by sync")
        folder = args.run.resolve()
        require(folder.is_dir(), "Run directory not found")

    print("Run directory:", folder, flush=True)
    repo_path = args.mod_sources.expanduser().resolve() / NAME
    runner = Runner(folder, repo_path, args.tml.expanduser().resolve() if args.tml else None)
    return runner.sync() if args.phase == "sync" else runner.export()


if __name__ == "__main__":
    sys.exit(main())
