#!/usr/bin/env python3
"""Validate generated P/Invoke C# names against native entry names."""
from pathlib import Path
import re

libs = {
    "Vulkan": ["Brutal.Vulkan/Generated/PInvoke"],
    "Jolt": ["Brutal.Jolt/Generated/PInvoke"],
    "ImGui": ["Brutal.ImGui/Generated/PInvoke"],
    "ImGui.FreeType": ["Brutal.ImGui.FreeType/Generated/PInvoke"],
    "Fmod": [
        "Brutal.Fmod/FmodCoreApi/Generated",
        "Brutal.Fmod/FmodStudioApi/Generated",
    ],
}
pat_attr = re.compile(r'^\[LibraryImport\("([^"]+)"(?:,\s*EntryPoint\s*=\s*"([^"]+)")?\)\]')
pat_method = re.compile(r'public\s+static\s+(?:unsafe\s+)?partial\s+[\w<>,\[\]\?\*\. ]+\s+(\w+)\s*\(')
pat_href = re.compile(r'html/(vk\w+)\.html')

def fmod_contract(name: str, native: str) -> bool:
    for prefix in ("FMOD5_", "FMOD_Studio_"):
        if native.startswith(prefix):
            native = native[len(prefix):]
            break
    return native.replace("_", "").lower() == name.lower()

for lib, roots in libs.items():
    files = [f for root in roots for f in Path(root).rglob("*.cs")]
    total = explicit = named = exact = contract = 0
    mismatches = []
    for f in files:
        text = f.read_text(encoding="utf-8")
        matches = list(re.finditer(r'(?=\[LibraryImport)', text))
        for idx, mt in enumerate(matches):
            seg = text[mt.start():matches[idx + 1].start() if idx + 1 < len(matches) else len(text)]
            a = pat_attr.match(seg)
            if not a: continue
            m = pat_method.search(seg)
            if not m: continue
            total += 1
            name = m.group(1)
            native = a.group(2)
            if native:
                explicit += 1
                named += 1
                if name == native:
                    exact += 1
                elif lib == "Jolt" and native == "Jolt_" + name:
                    contract += 1
                elif lib == "Fmod" and fmod_contract(name, native):
                    contract += 1
                else:
                    mismatches.append((str(f), name, native))
            elif lib == "Vulkan":
                before = text[max(0, mt.start() - 4000):mt.start()]
                summary = before.rfind("/// <summary>")
                if summary >= 0:
                    before = before[summary:]
                hrefs = pat_href.findall(before)
                if hrefs:
                    named += 1
                    if name == hrefs[0]: exact += 1
                    else: mismatches.append((str(f), name, hrefs[0]))
    print(f"{lib}: files={len(files)} declarations={total} explicit_native_name={explicit} independently_named={named} exact={exact} contract={contract} mismatched={len(mismatches)}")
    for x in mismatches[:20]: print("  MISMATCH", *x)
    if lib.startswith("ImGui"):
        print("  no explicit EntryPoint; native name is the C# method name used by LibraryImport")
