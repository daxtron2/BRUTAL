#!/usr/bin/env python3
"""Search BRUTAL documentation by literal text or regular expression."""
from __future__ import annotations
import argparse, os, re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"

def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("query")
    ap.add_argument("--regex", action="store_true")
    ap.add_argument("--glob", default="*.md")
    ap.add_argument("--path", default="", help="only files whose relative path contains this text")
    ap.add_argument("--limit", type=int, default=50)
    args = ap.parse_args()
    try:
        pattern = re.compile(args.query if args.regex else re.escape(args.query), re.IGNORECASE)
    except re.error as exc:
        ap.error(str(exc))
    shown = 0
    for path in sorted(DOCS.rglob(args.glob)):
        rel = path.relative_to(ROOT).as_posix()
        if args.path and args.path.lower() not in rel.lower():
            continue
        try:
            lines = path.read_text(encoding="utf-8").splitlines()
        except UnicodeDecodeError:
            continue
        for number, line in enumerate(lines, 1):
            if pattern.search(line):
                print(f"{path.relative_to(ROOT).as_posix()}:{number}: {line.strip()}")
                shown += 1
                if shown >= args.limit:
                    print(f"... limit {args.limit} reached")
                    return 0
    if shown == 0:
        print(f"no matches for {args.query!r}")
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
