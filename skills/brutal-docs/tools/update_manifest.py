#!/usr/bin/env python3
"""Refresh source-manifest.sha256 from docs, samples, framework source, and pinned packages."""
from __future__ import annotations
import hashlib, json, os
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REPO = ROOT.parents[1]
PINS = REPO / "docs" / "tools" / "package_versions.json"
CACHE = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))

def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main() -> int:
    lines = []
    for base in ("docs", "samples"):
        for p in sorted((REPO / base).rglob("*")):
            if p.is_file() and not any(part in {"bin", "obj"} for part in p.parts):
                lines.append(f"{digest(p)}  {p.relative_to(REPO).as_posix()}")
    for p in sorted(REPO.glob("Brutal.*/**/*.cs")):
        if p.is_file() and not any(part in {"bin", "obj"} for part in p.parts):
            lines.append(f"{digest(p)}  @framework/{p.relative_to(REPO).as_posix()}")
    pins = json.loads(PINS.read_text(encoding="utf-8"))
    for lib, version in sorted(pins.items()):
        pid = "Ahwoo.BRUTAL." + lib.removeprefix("Brutal.")
        dll = CACHE / pid.lower() / version / "lib" / "net10.0" / f"{lib}.dll"
        if dll.exists():
            lines.append(f"{digest(dll)}  @package/{pid}@{version}/{lib}.dll")
    (ROOT / "source-manifest.sha256").write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
    print(f"wrote {len(lines)} manifest entries")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
