#!/usr/bin/env python3
"""Build NAVIGATION.json for the BRUTAL documentation skill."""
from __future__ import annotations
import json, re
from pathlib import Path
from page_map import concept_for

ROOT = Path(__file__).resolve().parents[1]

def title_and_summary(path: Path) -> tuple[str, str]:
    text = path.read_text(encoding="utf-8")
    title = path.stem
    summary = ""
    lines = text.splitlines()
    for line in lines:
        if line.startswith("# "):
            title = line[2:].strip()
            break
    in_code = False
    for line in lines:
        if line.startswith("```"):
            in_code = not in_code
        if in_code or not line.strip() or line.startswith("#") or line.startswith("**"):
            continue
        summary = re.sub(r"\*\*", "", line.strip())
        break
    return title, summary

def kind(rel: str) -> str:
    if rel.startswith("concepts/"):
        return "concept"
    if rel.startswith("api/"):
        return "api"
    if rel.startswith("tools/"):
        return "tool"
    return "reference"

def build() -> dict:
    docs = []
    for p in sorted((ROOT / "docs").rglob("*.md")):
        rel = p.relative_to(ROOT).as_posix()
        title, summary = title_and_summary(p)
        docs.append({"path": rel, "title": title, "kind": kind(rel.removeprefix("docs/")), "summary": summary})
    samples = []
    for p in sorted((ROOT / "samples").rglob("*.cs")):
        rel = p.relative_to(ROOT).as_posix()
        text = p.read_text(encoding="utf-8")
        packages = re.findall(r"#:package\s+(\S+)", text)
        samples.append({"path": rel, "documentation": "/Docs/" in "/" + rel, "packages": packages})
    symbols = []
    for p in sorted((ROOT / "docs" / "symbols").glob("*.symbols.txt")):
        rel = p.relative_to(ROOT).as_posix()
        library = p.name.removesuffix(".symbols.txt")
        symbols.append({"path": rel, "library": library, "concept": concept_for(library).relative_to(ROOT).as_posix(), "lines": sum(1 for _ in p.open(encoding="utf-8")), "bytes": p.stat().st_size})
    return {
        "name": "brutal-docs",
        "documentation_root": "docs",
        "samples_root": "samples",
        "docs": docs,
        "symbols": symbols,
        "samples": samples,
        "counts": {"docs": len(docs), "symbols": len(symbols), "symbol_lines": sum(s["lines"] for s in symbols), "symbol_bytes": sum(s["bytes"] for s in symbols), "samples": len(samples), "doc_samples": sum(s["documentation"] for s in samples)},
    }

if __name__ == "__main__":
    data = build()
    out = ROOT / "NAVIGATION.json"
    out.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8", newline="\n")
    print(f"wrote {out}: {data['counts']}")
