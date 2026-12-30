#!/usr/bin/env python3
"""Check tracked Unity asset file/meta pairs and GUID uniqueness without editing assets."""
from pathlib import Path
import re
import subprocess
import sys

def validate(root, tracked):
    problems = []
    guids = {}
    paths = set(tracked)
    for path in sorted(paths):
        if not path.endswith(".meta"):
            if path + ".meta" not in paths:
                problems.append(f"missing tracked metadata: {path}")
            continue
        physical = root / path
        if not physical.is_file():
            problems.append(f"missing file: {path}")
            continue
        match = re.search(rb"^guid: ([0-9a-f]{32})\r?$", physical.read_bytes(), re.M)
        if not match:
            problems.append(f"invalid GUID: {path}")
            continue
        guid = match[1]
        if guid in guids:
            problems.append(f"duplicate GUID: {path} and {guids[guid]}")
        guids[guid] = path
    return problems, len(guids)

def main():
    root = Path(__file__).resolve().parents[1]
    result = subprocess.check_output(["git", "ls-files", "-z", "--", "Assets"], cwd=root)
    tracked = [p.decode("utf-8") for p in result.split(b"\0") if p]
    problems, count = validate(root, tracked)
    if problems:
        print("\n".join(problems), file=sys.stderr)
        return 1
    print(f"UNITY META PASS: {count} unique GUIDs; all tracked asset files have metadata")
    return 0

if __name__ == "__main__":
    sys.exit(main())
