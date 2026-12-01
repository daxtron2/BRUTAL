#!/usr/bin/env python3
"""Build one package-assembly symbol index file per documented library."""
from __future__ import annotations
import json, os, subprocess, sys, tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REPO = ROOT.parents[1]
OUT = REPO / "docs" / "symbols"
PINS = REPO / "docs" / "tools" / "package_versions.json"

def main() -> int:
    pins = json.loads(PINS.read_text(encoding="utf-8"))
    cache = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))
    resolver = {}
    for p in cache.glob("*/*/lib/*/*.dll"):
        resolver.setdefault(p.name.lower(), p)
    for p in cache.glob("*/*/ref/*/*.dll"):
        resolver.setdefault(p.name.lower(), p)
    entries = []
    for lib, version in sorted(pins.items()):
        pid = "Ahwoo.BRUTAL." + lib.removeprefix("Brutal.")
        dll = cache / pid.lower() / version / "lib" / "net10.0" / f"{lib}.dll"
        if not dll.exists():
            print(f"SKIP {lib}: missing {dll}", file=sys.stderr)
            continue
        entries.append({
            "Library": lib,
            "Package": f"{pid}@{version}",
            "Assembly": str(dll),
        })
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("*.symbols.txt"):
        old.unlink()
    lines = [f"resolver\t{p}" for p in resolver.values()]
    lines += [f"package\t{e['Library']}\t{e['Package']}\t{e['Assembly']}" for e in entries]
    with tempfile.NamedTemporaryFile("w", suffix=".tsv", delete=False, encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")
        manifest = handle.name
    cmd = ["dotnet", "run", str(ROOT / "tools" / "package_symbol_index.cs"), "--", manifest, str(OUT)]
    result = subprocess.run(cmd, cwd=REPO)
    Path(manifest).unlink(missing_ok=True)
    if result.returncode != 0:
        return result.returncode
    files = sorted(OUT.glob("*.symbols.txt"))
    total_lines = sum(sum(1 for _ in f.open(encoding="utf-8")) for f in files)
    total_bytes = sum(f.stat().st_size for f in files)
    print(f"TOTAL FILES {len(files)} TOTAL LINES {total_lines} TOTAL BYTES {total_bytes}")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
