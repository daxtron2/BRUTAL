#!/usr/bin/env python3
"""Search package symbol indexes and print the owning concept page."""
from __future__ import annotations
import argparse, os, re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SYMBOLS = ROOT / "docs" / "symbols"

from page_map import concept_for

def concept_path(stem: str) -> str:
    return concept_for(stem).relative_to(ROOT).as_posix()

def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("query")
    ap.add_argument("--regex", action="store_true")
    ap.add_argument("--library", default="")
    ap.add_argument("--limit", type=int, default=50)
    args = ap.parse_args()
    try:
        pattern = re.compile(args.query if args.regex else re.escape(args.query), re.IGNORECASE)
    except re.error as exc:
        ap.error(str(exc))
    shown = 0
    for file in sorted(SYMBOLS.glob("*.symbols.txt")):
        stem = file.name.removesuffix(".symbols.txt")
        if args.library and args.library.lower() not in stem.lower():
            continue
        concept = concept_path(stem)
        for number, line in enumerate(file.read_text(encoding="utf-8").splitlines(), 1):
            if pattern.search(line):
                print(f"[{stem}] {line}")
                print(f"  concept: {concept}")
                shown += 1
                if shown >= args.limit:
                    print(f"... limit {args.limit} reached")
                    return 0
    if shown == 0:
        print(f"no symbol matches for {args.query!r}")
        return 1
    return 0

if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except BrokenPipeError:
        os._exit(0)
    except OSError as exc:
        if exc.errno in (22, 32, 109):
            os._exit(0)
        raise
