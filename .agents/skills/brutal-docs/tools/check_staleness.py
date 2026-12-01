#!/usr/bin/env python3
"""List docs pages whose framework source or pinned package changed."""
from __future__ import annotations
import hashlib, os
from pathlib import Path
from page_map import find_checkout, pages_for

ROOT = Path(__file__).resolve().parents[1]
CACHE = Path(os.environ.get("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))

def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()

REPO = find_checkout()

def main() -> int:
    if REPO is None:
        print("source tree absent; skipping source-manifest comparison")
        return 0
    manifest = ROOT / "source-manifest.sha256"
    if not manifest.exists():
        print("source-manifest.sha256 missing")
        return 2
    normal, framework, packages = {}, {}, {}
    for line in manifest.read_text(encoding="utf-8").splitlines():
        if "  " not in line:
            continue
        value, path = line.split("  ", 1)
        if path.startswith("@framework/"):
            framework[path.removeprefix("@framework/")] = value
        elif path.startswith("@package/"):
            spec = path.removeprefix("@package/")
            package, assembly = spec.split("/", 1)
            packages[(package, assembly)] = value
        else:
            normal[path] = value
    changed: list[str] = []
    for path, value in normal.items():
        full = REPO / path
        if not full.exists() or digest(full) != value:
            changed.append(path)
    for path, value in framework.items():
        full = REPO / path
        if not full.exists() or digest(full) != value:
            changed.append("@framework/" + path)
    for (package, assembly), value in packages.items():
        pid, version = package.rsplit("@", 1)
        path = CACHE / pid.lower() / version / "lib" / "net10.0" / assembly
        if not path.exists() or digest(path) != value:
            changed.append(f"@package/{package}/{assembly}")
    print(f"manifest covers framework source: {'yes' if framework else 'no'} ({len(framework)} files)")
    print(f"manifest covers pinned packages: {'yes' if packages else 'no'} ({len(packages)} assemblies)")
    print(f"manifest covers docs/samples: {len(normal)} files")
    if not changed:
        print("STALENESS: clean")
        return 0
    print(f"STALENESS: {len(changed)} changed source/package file(s)")
    pages = []
    for path in changed:
        if path.startswith("@package/"):
            library = path.rsplit("/", 1)[1].removesuffix(".dll")
            candidates = pages_for(library)
        elif path.startswith("@framework/"):
            candidates = pages_for(path.removeprefix("@framework/").split("/", 1)[0])
        else:
            candidates = [path] if path.endswith(".md") else []
        for page in candidates:
            if page not in pages:
                pages.append(page)
    print("Pages to regenerate:")
    for page in sorted(pages):
        print(f"  {page}")
    return 1

if __name__ == "__main__":
    raise SystemExit(main())
