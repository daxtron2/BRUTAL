#!/usr/bin/env python3
"""Build docs/SIZES.md from the checkout and local NuGet packages."""
from __future__ import annotations

import importlib.util
import json
import os
import re
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GEN = os.path.join(ROOT, "docs", "tools", "gen_type_index.py")
COMPARE = os.path.join(ROOT, "docs", "tools", "compare_types.py")
ROW = re.compile(r"^\| `([^`]+)` \| (\d+) \| (\w+) \| `([^`]+)` \| (.+) \|$")
METHOD = re.compile(
    r"public\s+(?:(?:static|async|virtual|override|sealed|unsafe|new|readonly|partial|extern)\s+)*"
    r"[\w<>\[\],.?* ]+?\s+([A-Za-z_]\w*)\s*\("
)

spec = importlib.util.spec_from_file_location("gen", GEN)
gen = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gen)


def version_key(text: str):
    return tuple(int(part) for part in re.findall(r"\d+", text))


def index_rows(library: str):
    out = subprocess.check_output([sys.executable, GEN, library], text=True, encoding="utf-8")
    rows = []
    for line in out.splitlines():
        match = ROW.match(line)
        if not match:
            continue
        name, arity, kind, ns, files = match.groups()
        paths = re.findall(r"`([^`]+)`", files)
        rows.append({"name": name, "arity": int(arity), "kind": kind, "ns": ns, "files": paths})
    return rows


def enum_members(library: str):
    with tempfile.TemporaryDirectory() as tmp:
        path = os.path.join(tmp, "enums.md")
        subprocess.check_output(
            [sys.executable, GEN, library, "--enums-output", path], text=True, encoding="utf-8"
        )
        count = 0
        with open(path, encoding="utf-8") as fh:
            for line in fh:
                if line.startswith("| `") and "| `None` |" not in line:
                    count += 1
        return count


def method_count(library: str):
    total = 0
    for dirpath, _, filenames in os.walk(library):
        for filename in filenames:
            if not filename.endswith(".cs"):
                continue
            path = os.path.join(dirpath, filename)
            with open(path, encoding="utf-8", errors="ignore") as fh:
                text = gen.strip_code(fh.read())
            total += len(METHOD.findall(text))
    return total


def generated(paths):
    return bool(paths) and all(
        "/Generated" in p or p.endswith(".gen.cs") or "Generated-Internal" in p for p in paths
    )


PINS = json.loads(open(os.path.join(ROOT, "docs", "tools", "package_versions.json"), encoding="utf-8").read())

def compare(library: str):
    suffix = library.lower()
    package = "ahwoo." + suffix
    cache = os.path.join(os.path.expanduser("~"), ".nuget", "packages", package)
    if not os.path.isdir(cache):
        return "not run: no local package", ""
    versions = [v for v in os.listdir(cache) if os.path.isdir(os.path.join(cache, v))]
    if not versions:
        return "not run: no versions in cache", ""
    pinned = PINS.get(library)
    version = pinned if pinned in versions else sorted(versions, key=version_key)[-1]
    label = "pinned" if pinned == version else "installed"
    dll = os.path.join(cache, version, "lib", "net10.0", library + ".dll")
    if not os.path.isfile(dll):
        return "not run: no net10.0 assembly", ""
    result = subprocess.run(
        [
            sys.executable,
            COMPARE,
            "--package-id",
            "Ahwoo." + library.split(".", 1)[1] if False else package,
            "--version",
            version,
            "--assembly",
            library,
            "--library",
            library,
        ],
        text=True,
        encoding="utf-8",
        capture_output=True,
    )
    out = result.stdout
    counts = dict(re.findall(r"(checkout types|package types|missing from checkout index|missing from package): (\d+)", out))
    if result.returncode == 0:
        return f"match ({label} {version})", f"{counts.get('checkout types', '?')}/{counts.get('package types', '?')} unique names"
    if counts:
        return (
            f"diff ({label} {version})",
            f"checkout {counts.get('checkout types', '?')}, package {counts.get('package types', '?')}, "
            f"package-only {counts.get('missing from checkout index', '?')}, checkout-only {counts.get('missing from package', '?')}",
        )
    return f"error ({version}): {result.stderr.strip().splitlines()[-1] if result.stderr.strip() else result.stdout.strip()[:80]}", ""


def main() -> int:
    libraries = sorted(
        d for d in os.listdir(ROOT) if d.startswith("Brutal.") and os.path.isdir(os.path.join(ROOT, d))
    )
    rows = []
    for library in libraries:
        os.chdir(ROOT)
        types = index_rows(library)
        hand = sum(1 for t in types if not generated(t["files"]))
        gen_count = sum(1 for t in types if generated(t["files"]))
        enums = sum(1 for t in types if t["kind"] == "enum")
        members = enum_members(library)
        methods = method_count(library)
        status, detail = compare(library)
        rows.append(
            {
                "library": library,
                "hand": hand,
                "gen": gen_count,
                "enums": enums,
                "members": members,
                "methods": methods,
                "status": status,
                "detail": detail,
            }
        )
        print(f"{library}: {hand} hand, {gen_count} generated, {enums} enums, {members} members, {methods} methods, {status}", flush=True)

    ranked = sorted(rows, key=lambda r: (r["hand"] + r["gen"]), reverse=True)
    lines = [
        "# BRUTAL library size table",
        "",
        "Generated by `docs/tools/lib_sizes.py`. Counts come from `docs/tools/gen_type_index.py` and a public-declaration scan. "
        "`Methods` counts public method and constructor declarations, including generated ones, and is an approximate declaration count.",
        "",
        "Comparison uses `docs/tools/compare_types.py` against the pinned sample version when one exists, otherwise the newest locally installed package. "
        "The tool compares unique type names after removing generic arity, so a library with arity variants can have more declarations than compared names.",
        "",
        "| Library | Hand-written types | Generated types | Enums | Enum members | Methods | Package comparison | Detail |",
        "| --- | --- | --- | --- | --- | --- | --- | --- |",
    ]
    for row in rows:
        lines.append(
            f"| `{row['library']}` | {row['hand']} | {row['gen']} | {row['enums']} | {row['members']} | {row['methods']} | {row['status']} | {row['detail']} |"
        )
    lines += ["", "## Five largest libraries", ""]
    for row in ranked[:5]:
        lines.append(
            f"- `{row['library']}`: {row['hand']} hand-written, {row['gen']} generated, {row['enums']} enums, {row['members']} enum members, {row['methods']} methods."
        )
    lines += [
        "",
        "### Proposed page split",
        "",
        "| Library | Split |",
        "| --- | --- |",
    ]
    for row in ranked[:5]:
        lines.append(f"| `{row['library']}` | See the split note in the review report. |")
    lines += [
        "",
        "## Mismatches against the type-listing tool",
        "",
        "The comparison column records every library whose installed package did not match the checkout type list. "
        "Libraries marked `not run` are listed with the reason.",
        "",
    ]
    out = "\n".join(lines) + "\n"
    with open(os.path.join(ROOT, "docs", "SIZES.md"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write(out)
    print("wrote docs/SIZES.md")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
