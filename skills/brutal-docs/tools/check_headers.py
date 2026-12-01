#!/usr/bin/env python3
"""Verify copied demo samples and license files preserve copyright text."""
from __future__ import annotations
import hashlib, re, sys
from pathlib import Path
from page_map import find_checkout

ROOT = Path(__file__).resolve().parents[1]
REPO = find_checkout()
MARKER = re.compile(r"copyright|©", re.IGNORECASE)

def digest(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main() -> int:
    if REPO is None:
        print("source tree absent; skipping header comparison")
        return 0
    ok = True
    source_demo = REPO / "samples" / "Demo"
    copied_demo = ROOT / "samples" / "Demo"
    demos = sorted(source_demo.glob("*.cs"))
    missing = []
    for source in demos:
        copied = copied_demo / source.name
        if not copied.exists():
            print(f"MISSING COPY: {source.name}")
            ok = False
            continue
        if digest(source) != digest(copied):
            print(f"COPY DIFFERS: {source.name}")
            ok = False
        if not MARKER.search(source.read_text(encoding="utf-8")):
            missing.append(source.name)
    print(f"demo samples: {len(demos)}; with copyright header: {len(demos) - len(missing)}; without: {len(missing)}")
    for name in missing:
        print(f"  no copyright header: {name}")
    for name in ("LICENSE.txt", "NOTICE.txt"):
        source = REPO / name
        copied = ROOT / name
        if not copied.exists() or digest(source) != digest(copied):
            print(f"LICENSE COPY ISSUE: {name}")
            ok = False
        elif not MARKER.search(copied.read_text(encoding="utf-8")):
            print(f"LICENSE COPY LACKS COPYRIGHT: {name}")
            ok = False
    print("HEADERS:", "PASS" if ok else "FAIL")
    return 0 if ok else 1

if __name__ == "__main__":
    raise SystemExit(main())
