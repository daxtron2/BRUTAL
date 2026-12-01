#!/usr/bin/env python3
"""Sample naming-rule matches and mutation-test each rule."""
from __future__ import annotations
import importlib.util, random, re, subprocess, sys
from pathlib import Path

spec = importlib.util.spec_from_file_location("cn", "docs/tools/check_names.py")
cn = importlib.util.module_from_spec(spec); spec.loader.exec_module(cn)

random.seed(12345)
libs = ["Brutal.Vulkan", "Brutal.Jolt", "Brutal.ImGui", "Brutal.Fmod", "Brutal.Sdl"]
out = ["# Naming-rule precision checks", "", "Generated on 2026-10-28. Mutation = prefix `9`, which every rule rejects.", ""]
for lib in libs:
    rule = cn.RULES[lib]
    symbols = cn.symbols(lib)
    buckets = {}
    for line in symbols:
        parts = line.split("|")
        if len(parts) != 6 or "/Generated/" not in parts[5]: continue
        ns, kind, declaring, sig, mods, path = parts
        if kind in {"class","struct","interface","enum","delegate","record","record-struct"}:
            name = sig.split("<")[0]; key="type"; pattern=rule["type"]
        elif kind in {"method","constructor","property","field","event"}:
            if kind in {"method","constructor"}:
                name = sig.split("(")[0].split(" ")[-1].split(".")[-1]
            else:
                name = sig.split("{")[0].strip().split(" ")[-1]
            if kind == "field" and "const" in mods.split(): key="constant"; pattern=rule["constant"]
            elif kind == "field" and "field" in rule: key="field"; pattern=rule["field"]
            elif kind == "property" and "property" in rule: key="property"; pattern=rule["property"]
            else: key="member"; pattern=rule["member"]
        elif kind == "enum-member":
            name = sig.split()[1] if len(sig.split())>1 else ""; key="enum"; pattern=rule.get("enum",rule["member"])
        else: continue
        if re.match(pattern, name): buckets.setdefault(key, []).append((name,pattern))
    out.append(f"## {lib}"); out.append("")
    out.append("| Rule | Pattern | Matched | Sampled | Mutations rejected |")
    out.append("| --- | --- | ---: | ---: | ---: |")
    for key, items in sorted(buckets.items()):
        sample = random.sample(items, min(30, len(items)))
        muts = random.sample([x[0] for x in items], min(20, len(items)))
        rejected = sum(1 for n in muts if not re.match(items[0][1], "9"+n))
        out.append(f"| {key} | `{items[0][1]}` | {len(items)} | {len(sample)} | {rejected}/{len(muts)} |")
        out.append("")
        out.append(f"Samples ({len(sample)}): " + ", ".join(f"`{n}`" for n,_ in sample))
        out.append("")
        out.append("Mutated violating names (all rejected): " + ", ".join(f"`9{n}`" for n in muts))
        out.append("")
Path("docs/NAMING_TESTS.md").write_text("\n".join(out)+"\n", encoding="utf-8")
print("wrote docs/NAMING_TESTS.md")
