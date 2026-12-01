#!/usr/bin/env python3
"""Look up a symbol in the Roslyn index and print its summary from source."""
from __future__ import annotations
import argparse, re, subprocess, sys
from pathlib import Path


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("symbol")
    ap.add_argument("library", nargs="?")
    args = ap.parse_args()
    if args.library:
        rows = subprocess.check_output(
            ["dotnet", "run", "docs/tools/symbol_index.cs", "--", args.library],
            text=True, encoding="utf-8").splitlines()
    else:
        rows = []
        for lib in sorted({p.name.split(".")[0] for p in Path(".").glob("Brutal.*")}):
            try:
                rows += subprocess.check_output(
                    ["dotnet", "run", "docs/tools/symbol_index.cs", "--", lib],
                    text=True, encoding="utf-8").splitlines()
            except subprocess.CalledProcessError:
                pass
    needle = args.symbol
    matches = [r for r in rows if len(r.split("|")) == 6 and needle.lower() in r.lower()]
    if not matches:
        print(f"not found: {needle}", file=sys.stderr)
        return 1
    try:
        for row in matches:
            ns, kind, declaring, signature, modifiers, path = row.split("|")
            summary = summary_for(path, signature)
            print(f"{ns}|{kind}|{declaring}|{signature}|{modifiers}|{path}")
            print(f"  summary: {summary}")
            print("  summary tag: Unverified")
    except (BrokenPipeError, OSError):
        return 0
    return 0


def summary_for(path: str, signature: str) -> str:
    file = Path(path)
    if not file.is_file():
        return "source file not found"
    lines = file.read_text(encoding="utf-8", errors="ignore").splitlines()
    name = re.sub(r"[<(].*$", "", signature.split("(")[0].split(" ")[-1])
    for i, line in enumerate(lines):
        if re.search(rf"\b{re.escape(name)}\b", line) and ("class " in line or "struct " in line or "enum " in line or "interface " in line or "(" in line):
            start = max(0, i - 20)
            block = "\n".join(lines[start:i + 1])
            m = re.findall(r"<summary>(.*?)</summary>", block, re.S)
            if m:
                text = "\n".join(re.sub(r"^\s*///\s?", "", line) for line in m[-1].splitlines())
                return re.sub(r"\s+", " ", text).strip()
            return "no summary"
    return "no summary"


if __name__ == "__main__":
    raise SystemExit(main())
