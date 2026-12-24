#!/usr/bin/env python3
"""Run local build jobs with bounded, project-owned cleanup; no global cache sweeps."""
import argparse
import pathlib
import plistlib
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
MAC = re.compile(r"(?:Terms of Survival (QA|Demo) v|cyber(_demo)?_v)(\d+\.\d+\.\d+)\.app")


def bundle(path):
    try:
        info = plistlib.loads((path / "Contents/Info.plist").read_bytes())
        exe = path / "Contents/MacOS" / info["CFBundleExecutable"]
        version = tuple(map(int, info["CFBundleShortVersionString"].split(".")))
        if path.resolve() != path or not exe.is_file() or not exe.stat().st_size:
            return None
        return version, info["CFBundleIdentifier"]
    except (OSError, KeyError, ValueError, plistlib.InvalidFileException):
        return None


def mac_groups(root):
    groups = {}
    for path in (root / "Builds/Mac").glob("*.app"):
        match = MAC.fullmatch(path.name)
        meta = bundle(path)
        if not match or not meta:
            continue
        edition = match[1] or ("Demo" if match[2] else "QA")
        version = tuple(map(int, match[3].split(".")))
        expected = "games.deege.cyber.demo" if edition == "Demo" else "com.Unity-Technologies.URP-Blank"
        if meta == (version, expected):
            groups.setdefault(edition, {}).setdefault(version, []).append(path)
    return groups


def inactive(path):
    """Fail closed if process inspection is unavailable or reports an open file."""
    result = subprocess.run(["/usr/sbin/lsof", "-nP", "+D", str(path)], capture_output=True)
    return result.returncode == 1 and not result.stdout and not result.stderr


def prune_mac(root, apply=False):
    for edition, versions in mac_groups(root).items():
        ordered = sorted(versions, reverse=True)
        if apply and not all(inactive(path) for version in ordered[:2] for path in versions[version]):
            print("Keeping older", edition, "apps because a newer replacement is in use")
            continue
        for version in ordered[2:]:
            for path in versions[version]:
                print("Candidate:", path)
                if apply and inactive(path):
                    shutil.rmtree(path)
                    print("Removed inactive", edition, path.name)


def valid_ios_product(derived):
    for path in (derived / "Build/Products").glob("*/*.app"):
        try:
            info = plistlib.loads((path / "Info.plist").read_bytes())
            exe = path / info["CFBundleExecutable"]
            if info["CFBundleIdentifier"] == "games.deege.cyber.qa" and exe.is_file() and exe.stat().st_size:
                return True
        except (OSError, KeyError, ValueError, plistlib.InvalidFileException):
            continue
    return False


def finish_xcode(derived, returncode):
    intermediate = derived / "Build/Intermediates.noindex"
    if returncode or not valid_ios_product(derived):
        print("Keeping scratch for failure/diagnosis:", derived)
        return
    if intermediate.is_dir() and intermediate.resolve() == intermediate and inactive(intermediate):
        shutil.rmtree(intermediate)
        print("Removed job-owned intermediates; product preserved:", derived)
    else:
        print("Keeping intermediates (missing or in use):", intermediate)


def xcode_command(args):
    if "-derivedDataPath" in args or any(a.startswith("-derivedDataPath=") for a in args):
        raise ValueError("The wrapper allocates its own unique DerivedData path")
    parent = ROOT / "Builds/XcodeScratch"
    parent.mkdir(parents=True, exist_ok=True)
    derived = pathlib.Path(tempfile.mkdtemp(prefix="qa-", dir=parent)).resolve()
    print("Owned DerivedData:", derived, flush=True)
    completed = subprocess.run(["xcodebuild", "-derivedDataPath", str(derived), *args], cwd=ROOT)
    finish_xcode(derived, completed.returncode)
    return completed.returncode


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    prune = sub.add_parser("mac-retention", help="list old numbered local apps; apply explicitly")
    prune.add_argument("--apply", action="store_true")
    mac = sub.add_parser("mac", help="run the existing Unity local build then retain two numbered versions")
    mac.add_argument("edition", choices=["qa", "demo"])
    mac.add_argument("--unity", default="/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity")
    xcode = sub.add_parser("xcode", help="invoke xcodebuild with isolated DerivedData")
    xcode.add_argument("args", nargs=argparse.REMAINDER)
    options = parser.parse_args()
    if options.command == "mac-retention":
        prune_mac(ROOT, options.apply)
        return 0
    if options.command == "mac":
        method = "Smoke" if options.edition == "qa" else "Demo"
        result = subprocess.run([options.unity, "-batchmode", "-quit", "-disableAudio",
                                 "-projectPath", str(ROOT), "-executeMethod", "Cyber.LocalBuild." + method])
        if result.returncode == 0:
            prune_mac(ROOT, True)
        return result.returncode
    args = options.args[1:] if options.args[:1] == ["--"] else options.args
    return xcode_command(args)


if __name__ == "__main__":
    sys.exit(main())
