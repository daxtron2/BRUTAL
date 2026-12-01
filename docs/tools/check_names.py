#!/usr/bin/env python3
"""Check generated C# names against the documented C-to-C# rules."""
from __future__ import annotations
import argparse, os, re, subprocess, sys
from collections import Counter

RULES = {
    "Brutal.Vulkan": {
        "type": r"^(Vk|StdVideo|Vulkan|IVulkan|VK)[A-Za-z0-9]*$|^[A-Z][A-Za-z0-9]*Extensions$|^[A-Z][A-Za-z0-9]*FunctionTable$",
        "member": r"^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$",
        "constant": r"^[A-Z][A-Z0-9_]*$",
        "field": r"^[A-Za-z_][A-Za-z0-9_]*$",
        "note": "Vulkan spec types keep `Vk`/`StdVideo`; methods, properties, and enum members are PascalCase. Generated struct fields preserve C names. Constants are SCREAMING_SNAKE_CASE.",
    },
    "Brutal.Jolt": {
        "type": r"^[A-Z][A-Za-z0-9]*$",
        "member": r"^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$",
        "constant": r"^[A-Z][A-Za-z0-9]*$",
        "note": "Jolt types and members are PascalCase. Generated PInvoke entry points keep the `Type_Method` form.",
    },
    "Brutal.ImGui": {
        "type": r"^(Im|stb|stbrp)[A-Za-z0-9]*(?:_[0-9]+)?$|^[A-Z][A-Za-z0-9]*(?:_[0-9]+)?$",
        "member": r"^[A-Z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$",
        "constant": r"^[A-Z][A-Z0-9_]*$",
        "field": r"^[A-Za-z_][A-Za-z0-9_]*$",
        "property": r"^[A-Za-z_][A-Za-z0-9_]*$",
        "enum": r"^[A-Za-z_][A-Za-z0-9_]*$",
        "note": "Dear ImGui and stb types keep their `Im`/`stb`/`stbrp` prefix; methods and properties are PascalCase. Generated struct fields and enum members preserve native names.",
    },
    "Brutal.Fmod": {
        "type": r"^[A-Z][A-Za-z0-9]*$",
        "member": r"^[A-Z][A-Za-z0-9]*$",
        "constant": r"^[A-Z][A-Za-z0-9]*$",
        "note": "FMOD types and members are PascalCase with no `FMOD_` prefix and no underscores.",
    },
    "Brutal.Sdl": {
        "type": r"^Sdl[A-Za-z0-9]*$|^[A-Z][A-Za-z0-9]*$",
        "member": r"^[A-Z][A-Za-z0-9]*$",
        "constant": r"^[A-Z][A-Za-z0-9]*$",
        "field": r"^[A-Za-z_][A-Za-z0-9_]*$",
        "note": "SDL types keep the `Sdl` prefix; methods and properties are PascalCase. Generated struct fields preserve snake_case and C names.",
    },
}

def symbols(library: str) -> list[str]:
    out = subprocess.check_output(["dotnet", "run", "docs/tools/symbol_index.cs", "--", library], text=True, encoding="utf-8")
    return [line for line in out.splitlines() if line.strip()]

def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("library", choices=sorted(RULES))
    ap.add_argument("--output")
    args = ap.parse_args()
    rule = RULES[args.library]
    rows = []
    total = 0
    for line in symbols(args.library):
        parts = line.split("|")
        if len(parts) != 6:
            continue
        ns, kind, declaring, signature, modifiers, path = parts
        if "/Generated/" not in path:
            continue
        if kind in {"method", "constructor"}:
            name = signature.split("(")[0].split(" ")[-1].split(".")[-1]
        elif kind in {"property", "field", "event"}:
            name = signature.split("{")[0].strip().split(" ")[-1]
        elif kind == "enum-member":
            parts = signature.split()
            name = parts[1] if len(parts) > 1 else ""
        else:
            name = signature.split(" ")[-1]
        if kind in {"class", "struct", "interface", "enum", "delegate", "record", "record-struct"}:
            total += 1
            check = name.split("<")[0]
            pattern = rule["type"]
            if not re.match(pattern, check):
                rows.append((kind, name, "type name", path))
        elif kind in {"method", "constructor", "property", "field", "event"}:
            total += 1
            if kind == "field" and "const" in modifiers.split():
                if not re.match(rule.get("constant", r"^[A-Z][A-Za-z0-9]*$"), name):
                    rows.append((kind, name, "constant name", path))
            elif kind == "property" and "property" in rule:
                if not re.match(rule["property"], name):
                    rows.append((kind, name, "property name", path))
            elif kind == "field" and "field" in rule:
                if not re.match(rule["field"], name):
                    rows.append((kind, name, "field name", path))
            elif not re.match(rule["member"], name):
                rows.append((kind, name, "member name", path))
        elif kind == "enum-member":
            total += 1
            pattern = rule.get("enum", rule["member"])
            if not re.match(r"^_[0-9][A-Za-z0-9]*$", name) and not re.match(pattern, name):
                rows.append((kind, name, "enum member name", path))
    rows.sort(key=lambda row: (row[0], row[2], row[1]))
    groups = Counter((kind, which) for kind, _, which, _ in rows)
    target = args.output or f"docs/api/{args.library.replace('Brutal.', '').lower()}.exceptions.md"
    os.makedirs(os.path.dirname(target), exist_ok=True)
    with open(target, "w", encoding="utf-8", newline="\n") as f:
        f.write(f"# {args.library} naming exceptions\n\n")
        f.write(rule["note"] + "\n\n")
        matched = total - len(rows)
        percent = (100.0 * matched / total) if total else 100.0
        f.write(f"Generated source only. {len(rows)} exception{'s' if len(rows) != 1 else ''}.\n\n")
        f.write(f"Rule coverage: {matched} / {total} symbols ({percent:.2f}%).\n\n")
        if rows:
            f.write("| Kind | Rule | Count |\n| --- | --- | ---: |\n")
            for (kind, which), count in sorted(groups.items()):
                f.write(f"| `{kind}` | {which} | {count} |\n")
            f.write("\n")
            f.write("| Kind | Symbol | Rule | Source |\n| --- | --- | --- | --- |\n")
            for kind, name, which, path in rows:
                f.write(f"| `{kind}` | `{name}` | {which} | `{path}` |\n")
        else:
            f.write("None.\n")
    matched = total - len(rows)
    percent = (100.0 * matched / total) if total else 100.0
    print(f"{target}: {len(rows)} exceptions; coverage {matched}/{total} ({percent:.2f}%)")
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
