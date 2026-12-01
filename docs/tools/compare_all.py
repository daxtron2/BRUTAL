#!/usr/bin/env python3
"""Run type, member, and per-kind checks for every pinned library."""
from __future__ import annotations
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))


def main() -> int:
    pins = json.load(open(os.path.join(ROOT, "docs", "tools", "package_versions.json"), encoding="utf-8"))
    libs = sorted(d for d in os.listdir(ROOT) if d.startswith("Brutal.") and os.path.isdir(os.path.join(ROOT, d)))
    failures = 0
    print("library|types|package|missing|extra|kind-mismatch|class|struct|interface|enum|delegate|members|package-only|checkout-only")
    for lib in libs:
        version = pins.get(lib)
        if not version:
            print(f"{lib}|no pin||||||||")
            failures += 1
            continue
        package_id = "Ahwoo.BRUTAL." + lib[len("Brutal."):]
        cmd = [sys.executable, os.path.join(ROOT, "docs", "tools", "compare_types.py"),
               "--package-id", package_id, "--version", version,
               "--assembly", lib, "--library", lib, "--members"]
        proc = subprocess.run(cmd, capture_output=True, text=True, cwd=ROOT)
        out = proc.stdout

        def value(pattern: str) -> str:
            match = re.search(pattern, out, re.M)
            return match.group(1) if match else "?"

        kinds = {}
        for kind in ("class", "struct", "interface", "enum", "delegate"):
            match = re.search(rf"  {kind}: checkout (\d+), package (\d+)", out)
            kinds[kind] = f"{match.group(1)}/{match.group(2)}" if match else "0/0"
        line = "|".join([
            lib,
            value(r"checkout types: (\d+)"),
            value(r"package types: (\d+)"),
            value(r"missing from checkout index: (\d+)"),
            value(r"missing from package: (\d+)"),
            value(r"kind mismatches: (\d+)"),
            kinds["class"],
            kinds["struct"],
            kinds["interface"],
            kinds["enum"],
            kinds["delegate"],
            value(r"checkout members: (\d+)"),
            value(r"package-only members: (\d+)"),
            value(r"checkout-only members: (\d+)"),
        ])
        print(line)
        if proc.returncode != 0 and value(r"kind mismatches: (\d+)") != "0":
            failures += 1
    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
