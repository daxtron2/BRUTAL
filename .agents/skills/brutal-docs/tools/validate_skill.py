#!/usr/bin/env python3
"""Validate the exported BRUTAL documentation skill."""
from __future__ import annotations
import argparse, hashlib, json, os, re, subprocess, sys
from pathlib import Path
from page_map import find_checkout

ROOT = Path(__file__).resolve().parents[1]
REPO = find_checkout()
DOCS = ROOT / "docs"
SAMPLES = ROOT / "samples"
errors: list[str] = []

def check_layout() -> None:
    skill = ROOT / "SKILL.md"
    if not skill.exists():
        errors.append("SKILL.md is missing")
        return
    text = skill.read_text(encoding="utf-8")
    if not text.startswith("---\n"):
        errors.append("SKILL.md lacks frontmatter")
    else:
        end = text.find("\n---", 4)
        front = text[4:end] if end >= 0 else ""
        if not re.search(r"^name:\s*brutal-docs\s*$", front, re.M):
            errors.append("SKILL.md frontmatter name is not brutal-docs")
        if not re.search(r"^description:\s*\S", front, re.M):
            errors.append("SKILL.md frontmatter description is empty")
    for required in ["docs/INDEX.md", "docs/STATUS.md", "NAVIGATION.json", "samples/Docs"]:
        if not (ROOT / required).exists():
            errors.append(f"missing {required}")

def check_navigation() -> None:
    nav_path = ROOT / "NAVIGATION.json"
    if not nav_path.exists():
        errors.append("NAVIGATION.json is missing")
        return
    try:
        nav = json.loads(nav_path.read_text(encoding="utf-8"))
    except Exception as exc:
        errors.append(f"NAVIGATION.json is invalid: {exc}")
        return
    listed = {d["path"] for d in nav.get("docs", [])}
    actual = {p.relative_to(ROOT).as_posix() for p in DOCS.rglob("*.md")}
    for path in sorted(actual - listed):
        errors.append(f"documentation not indexed: {path}")
    for path in sorted(listed - actual):
        errors.append(f"index points to missing documentation: {path}")
    symbol_listed = {s["path"] for s in nav.get("symbols", [])}
    symbol_actual = {p.relative_to(ROOT).as_posix() for p in (DOCS / "symbols").glob("*.symbols.txt")}
    for path in sorted(symbol_actual - symbol_listed):
        errors.append(f"symbol index not listed: {path}")
    for path in sorted(symbol_listed - symbol_actual):
        errors.append(f"navigation lists missing symbol index: {path}")
    for entry in nav.get("symbols", []):
        concept = entry.get("concept", "")
        if not concept:
            errors.append(f"symbol index lacks owning concept: {entry.get('path')}")
        elif not (ROOT / concept).exists():
            errors.append(f"symbol index concept missing: {concept}")
    for path in sorted(symbol_actual):
        for number, line in enumerate((ROOT / path).read_text(encoding="utf-8").splitlines(), 1):
            if line and line.count("|") != 5:
                errors.append(f"{path}:{number}: symbol row does not have six fields")
    sample_listed = {s["path"] for s in nav.get("samples", [])}
    sample_actual = {p.relative_to(ROOT).as_posix() for p in SAMPLES.rglob("*.cs")}
    for path in sorted(sample_actual - sample_listed):
        errors.append(f"sample not indexed: {path}")
    for path in sorted(sample_listed - sample_actual):
        errors.append(f"index points to missing sample: {path}")

def check_sample_pins() -> None:
    pins = {}
    for line in (DOCS / "PACKAGES.md").read_text(encoding="utf-8").splitlines():
        match = re.match(r"\|\s*`(Brutal\.[^`]+)`\s*\|\s*`([^`]+)`\s*\|", line)
        if match:
            pins.setdefault(match.group(1), match.group(2))
    seen = 0
    for file in sorted((SAMPLES / "Docs").glob("Docs*.cs")):
        for number, line in enumerate(file.read_text(encoding="utf-8").splitlines(), 1):
            match = re.match(r"#:package\s+Ahwoo\.BRUTAL\.([^@]+)@([^\s]+)", line, re.IGNORECASE)
            if not match:
                continue
            seen += 1
            library = "Brutal." + match.group(1)
            version = match.group(2)
            expected = next((v for k, v in pins.items() if k.lower() == library.lower()), None)
            if expected is None:
                errors.append(f"{file.relative_to(ROOT)}:{number}: package not listed in PACKAGES.md: {library}")
            elif expected != version:
                errors.append(f"{file.relative_to(ROOT)}:{number}: {library} pinned {version}, PACKAGES.md says {expected}")
    print(f"sample package pins checked: {seen}")

def check_docs() -> None:
    for path in sorted(DOCS.rglob("*.md")):
        text = path.read_text(encoding="utf-8")
        lines = text.splitlines()
        intab = False
        width = None
        for number, line in enumerate(lines, 1):
            if line.startswith("|"):
                columns = line.count("|") - line.count("\\|")
                if not intab:
                    intab = True
                    width = columns
                elif columns != width:
                    errors.append(f"{path.relative_to(ROOT)}:{number}: malformed table row ({columns} vs {width})")
            else:
                intab = False
                width = None
        for match in re.finditer(r"\[[^\]]*\]\(([^)]+)\)", text):
            target = match.group(1).split("#")[0]
            if not target or "://" in target or target.startswith("mailto:") or "<" in target:
                continue
            resolved = (path.parent / target).resolve()
            try:
                resolved.relative_to(ROOT.resolve())
            except ValueError:
                errors.append(f"{path.relative_to(ROOT)}: link escapes skill root: {target}")
                continue
            if not resolved.exists():
                errors.append(f"{path.relative_to(ROOT)}: broken link: {target}")

def check_source_manifest() -> None:
    manifest = ROOT / "source-manifest.sha256"
    if not manifest.exists():
        errors.append("source-manifest.sha256 is missing")
        return
    if REPO is None:
        print("source tree absent; skipping source-manifest comparison")
        return
    expected = {}
    for line in manifest.read_text(encoding="utf-8").splitlines():
        digest, path = line.split("  ", 1)
        if path.startswith("@"):
            continue
        expected[path] = digest
    actual = {}
    for base in ("docs", "samples"):
        for path in (REPO / base).rglob("*"):
            if path.is_file() and not any(part in {"bin", "obj"} for part in path.parts):
                rel = path.relative_to(REPO).as_posix()
                actual[rel] = hashlib.sha256(path.read_bytes()).hexdigest()
    if actual != expected:
        for path in sorted(set(expected) - set(actual)):
            errors.append(f"source file removed or unreadable: {path}")
        for path in sorted(set(actual) - set(expected)):
            errors.append(f"source file added: {path}")
        for path in sorted(set(actual) & set(expected)):
            if actual[path] != expected[path]:
                errors.append(f"source file changed: {path}")
    for path, digest in sorted(expected.items()):
        copied = ROOT / path
        if not copied.exists():
            errors.append(f"copied file missing: {path}")
        elif hashlib.sha256(copied.read_bytes()).hexdigest() != digest:
            errors.append(f"copied file differs from source: {path}")

def build_samples() -> None:
    samples = sorted((SAMPLES / "Docs").glob("Docs*.cs"))
    if len(samples) != 38:
        errors.append(f"expected 38 documentation samples, found {len(samples)}")
    for sample in samples:
        result = subprocess.run(
            ["dotnet", "build", str(sample), "--nologo", "-v:q"],
            cwd=ROOT,
            capture_output=True,
            text=True,
        )
        if result.returncode != 0:
            errors.append(f"build failed: {sample.relative_to(ROOT)}\n{result.stdout[-1000:]}\n{result.stderr[-1000:]}")

def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--skip-build", action="store_true")
    args = ap.parse_args()
    check_layout()
    check_navigation()
    check_sample_pins()
    check_docs()
    check_source_manifest()
    if not args.skip_build:
        build_samples()
    if errors:
        for error in errors:
            print("ERROR:", error)
        print(f"VALIDATION FAILED: {len(errors)} error(s)")
        return 1
    print(f"VALIDATION PASSED: {len(list(DOCS.rglob('*.md')))} docs, {len(list((DOCS/'symbols').glob('*.symbols.txt')))} symbol indexes, {len(list((SAMPLES/'Docs').glob('Docs*.cs')))} documentation samples")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
