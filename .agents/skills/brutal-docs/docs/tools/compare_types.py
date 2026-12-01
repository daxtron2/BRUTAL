#!/usr/bin/env python3
"""Compare a pinned NuGet package's public types with the checkout index.

Usage:
  python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Concurrency \\
    --version 2026.10.1 --assembly Brutal.Concurrency --library Brutal.Concurrency
"""
from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
from collections import Counter

INDEX_ROW = re.compile(r"^\| `([^`]+)` \| (\d+) \| \w+ \| `([^`]+)` \|")


def package_assembly(package_id: str, version: str, assembly: str) -> str:
    root = os.environ.get("NUGET_PACKAGES")
    if not root:
        root = os.path.join(os.path.expanduser("~"), ".nuget", "packages")
    path = os.path.join(root, package_id.lower(), version, "lib", "net10.0", assembly + ".dll")
    if not os.path.isfile(path):
        raise FileNotFoundError(path)
    return path


def checkout_type_map(library: str) -> dict[tuple[str, str], str]:
    out = subprocess.check_output(
        ["dotnet", "run", "docs/tools/symbol_index.cs", "--", library,
         "--kind", "class", "--kind", "struct", "--kind", "interface",
         "--kind", "enum", "--kind", "record", "--kind", "record-struct",
         "--kind", "delegate"],
        text=True, encoding="utf-8",
    )
    types = {}
    for line in out.splitlines():
        parts = line.split("|")
        if len(parts) != 6:
            continue
        ns, kind, declaring, signature, modifiers, path = parts
        if kind not in {"class", "struct", "interface", "enum", "record", "record-struct", "delegate"}:
            continue
        qualified = signature if declaring == "-" else f"{declaring}.{signature}"
        types[(ns, qualified)] = "class" if kind == "record" else "struct" if kind == "record-struct" else kind
    return types


def checkout_types(library: str) -> set[tuple[str, str]]:
    return set(checkout_type_map(library))


def package_type_map(dll: str) -> dict[tuple[str, str], str]:
    out = subprocess.check_output(
        ["dotnet", "run", "docs/tools/list_public_types.cs", "--", dll],
        text=True,
        encoding="utf-8",
    )
    types = {}
    for line in out.splitlines():
        parts = line.split("\t")
        if len(parts) < 2:
            continue
        ns, name = parts[0], parts[1]
        kind = parts[2] if len(parts) > 2 else "unknown"
        compiler_generated = len(parts) > 3 and parts[3] == "1"
        if compiler_generated and "e__FixedBuffer" in name:
            continue
        types[(ns, name)] = kind
    return types


def package_types(dll: str) -> set[tuple[str, str]]:
    return set(package_type_map(dll))


TYPE_KINDS = {"class", "struct", "interface", "enum", "record", "record-struct", "delegate"}


def checkout_symbols(library: str) -> list[list[str]]:
    out = subprocess.check_output(
        ["dotnet", "run", "docs/tools/symbol_index.cs", "--", library],
        text=True, encoding="utf-8",
    )
    return [line.split("|") for line in out.splitlines() if len(line.split("|")) == 6]


def checkout_members(library: str, known_types: set[tuple[str, str]]) -> set[tuple[str, str, str, str, int]]:
    members = set()
    for ns, kind, declaring, signature, modifiers, path in checkout_symbols(library):
        if kind in TYPE_KINDS or kind in {"enum-member", "extension-property"} or declaring == "-":
            continue
        full = declaring
        if (ns, full) not in known_types:
            continue
        if kind == "constructor":
            continue
        if kind in {"method"}:
            open_index = method_open_paren(signature)
            if open_index < 0:
                continue
            head = signature[:open_index].rstrip()
            if " operator " in head:
                continue
            name = head.split(" ")[-1].split(".")[-1].split("<")[0]
            if "." in head.split("(")[0].split(" ")[-1]:
                continue
            params = signature[open_index + 1 : signature.rfind(")")]
            count = 0 if not params.strip() else len(split_params(params))
        elif kind == "indexer":
            name = "Item"
            members.add((ns, full, "property", name, 0))
            continue
        elif kind in {"property", "field", "event"}:
            name = signature.split("{")[0].strip().split(" ")[-1]
            if kind in {"property", "event"} and "." in name:
                continue
            count = 0
        else:
            continue
        members.add((ns, full, kind, name, count))
    return members


def split_params(text: str) -> list[str]:
    parts, depth, cur = [], 0, ""
    for ch in text:
        if ch in "<([{": depth += 1
        elif ch in ">)]}": depth -= 1
        if ch == "," and depth == 0:
            parts.append(cur); cur = ""
        else:
            cur += ch
    if cur.strip(): parts.append(cur)
    return parts


def sigindex(text: str, ch: str) -> int:
    return text.find(ch)


def method_open_paren(signature: str) -> int:
    end = signature.rfind(")")
    if end < 0:
        return -1
    depth = 0
    for index in range(end, -1, -1):
        char = signature[index]
        if char == ")":
            depth += 1
        elif char == "(":
            depth -= 1
            if depth == 0:
                return index
    return -1


def package_members_of(dll: str, known_types: set[tuple[str, str]], enum_types: set[tuple[str, str]], delegate_types: set[tuple[str, str]], source_methods: set[tuple[str, str, str]]) -> set[tuple[str, str, str, str, int]]:
    out = subprocess.check_output(["dotnet", "run", "docs/tools/list_public_members.cs", "--", dll], text=True, encoding="utf-8")
    members = set()
    for line in out.splitlines():
        parts = line.split("|")
        if len(parts) != 5: continue
        ns, full, kind, name, count = parts
        local = full[len(ns) + 1 :] if full.startswith(ns + ".") else full
        if (ns, local) not in known_types:
            continue
        if (ns, local) in delegate_types or kind == "constructor":
            continue
        # A compiler-generated accessor method has no source method row. Keep a
        # real method named get_*/set_* when the checkout scanner found it.
        if kind == "method" and (name.startswith("get_") or name.startswith("set_")) and (ns, local, name) not in source_methods:
            continue
        if kind == "field" and ((ns, local) in enum_types or name == "value__"):
            continue
        members.add((ns, local, kind, name, int(count)))
    return members


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--package-id", required=True)
    ap.add_argument("--version", required=True)
    ap.add_argument("--assembly", required=True)
    ap.add_argument("--library", required=True)
    ap.add_argument("--members", action="store_true")
    ap.add_argument("--all", action="store_true")
    args = ap.parse_args()

    dll = package_assembly(args.package_id, args.version, args.assembly)
    source_map = checkout_type_map(args.library)
    package_map = package_type_map(dll)
    source = set(source_map)
    package = set(package_map)

    missing = sorted(package - source)
    extra = sorted(source - package)
    kind_mismatch = sorted(
        (key, source_map[key], package_map[key])
        for key in source & package
        if source_map[key] != package_map[key]
    )
    print(f"package: {dll}")
    print(f"checkout types: {len(source)}")
    print(f"package types: {len(package)}")
    print(f"missing from checkout index: {len(missing)}")
    for ns, name in missing:
        print(f"  + {ns}.{name}")
    print(f"missing from package: {len(extra)}")
    for ns, name in extra:
        print(f"  - {ns}.{name}")
    print(f"kind mismatches: {len(kind_mismatch)}")
    for (ns, name), source_kind, package_kind in kind_mismatch:
        print(f"  ! {ns}.{name}: checkout {source_kind}, package {package_kind}")
    print("kind counts:")
    for kind in sorted(set(source_map.values()) | set(package_map.values())):
        print(f"  {kind}: checkout {sum(1 for v in source_map.values() if v == kind)}, package {sum(1 for v in package_map.values() if v == kind)}")
    if args.members:
        source_types_for_members = {(ns, name) for ns, name in source}
        enum_types = {(row[0], row[3]) for row in checkout_symbols(args.library) if row[1] == "enum"}
        delegate_types = {(row[0], row[3]) for row in checkout_symbols(args.library) if row[1] == "delegate"}
        source_members = checkout_members(args.library, source_types_for_members)
        source_methods = {(ns, declaring, name) for ns, declaring, kind, name, _ in source_members if kind == "method"}
        package_members = package_members_of(dll, source_types_for_members, enum_types, delegate_types, source_methods)
        smissing = sorted(package_members - source_members)
        sextra = sorted(source_members - package_members)
        print(f"checkout members: {len(source_members)}")
        print(f"package members: {len(package_members)}")
        print(f"package-only members: {len(smissing)}")
        for row in (smissing if args.all else smissing[:40]):
            print("  + " + "|".join(str(x) for x in row))
        print(f"checkout-only members: {len(sextra)}")
        for row in (sextra if args.all else sextra[:40]):
            print("  - " + "|".join(str(x) for x in row))
        if smissing or sextra:
            return 1
    return 0 if not missing and not extra and not kind_mismatch else 1


if __name__ == "__main__":
    raise SystemExit(main())
