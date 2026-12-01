#!/usr/bin/env python3
"""Compatibility wrapper for the Roslyn symbol index."""
from __future__ import annotations
import subprocess, sys

def main() -> int:
    args = list(sys.argv[1:])
    if not args:
        print("usage: gen_symbol_index.py <library> [--limit N] [--path-contains TEXT]", file=sys.stderr)
        return 2
    cmd = ["dotnet", "run", "docs/tools/symbol_index.cs", "--"] + args
    return subprocess.call(cmd)

if __name__ == "__main__":
    raise SystemExit(main())
