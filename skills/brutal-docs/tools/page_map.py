#!/usr/bin/env python3
"""Explicit library-to-page mapping for search and staleness checks."""
from __future__ import annotations
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

# library: (concept page stems, API page stems, include shared add-on page)
FAMILIES: dict[str, tuple[list[str], list[str], bool]] = {
    "Brutal.Vulkan": (["vulkan"], ["vulkan"], False),
    "Brutal.Vulkan.Abstractions": (["vulkan"], ["vulkan-abstractions"], False),
    "Brutal.Vulkan.Vma": (["vulkan"], ["vulkan-vma"], False),
    "Brutal.ImGui": (["imgui"], ["imgui"], False),
    "Brutal.ImGui.Abstractions": (["imgui"], ["imgui-abstractions"], True),
    "Brutal.ImGui.Backends": (["imgui"], ["imgui-backends"], True),
    "Brutal.ImGui.Extensions": (["imgui"], ["imgui-extensions"], True),
    "Brutal.ImGui.FreeType": (["imgui"], ["imgui-freetype"], True),
    "Brutal.ImPlot": (["imgui"], ["implot"], False),
    "Brutal.NativeFileDialog": (["native-file-dialog"], ["native-file-dialog"], False),
    "Brutal.Maths": (["numerics"], ["numerics"], False),
    "Brutal.Monitor.Common": (["monitor-common"], ["monitor-common"], False),
    "Brutal.Monitor.Host": (["monitor-host"], ["monitor-host"], False),
    "Brutal.Render.Mesh": (["render-mesh"], ["render-mesh"], False),
    "Brutal.RenderDoc.ImGui": (["renderdoc-imgui", "renderdoc"], ["renderdoc-imgui", "renderdoc"], False),
    "Brutal.Texture.Abstractions": (["texture-abstractions"], ["texture-abstractions"], False),
    "Brutal.Sdl.Image": (["sdl-image"], ["sdl-image"], False),
    "Brutal.Sdl.Mixer": (["sdl-mixer"], ["sdl-mixer"], False),
    "Brutal.Sdl.Ttf": (["sdl-ttf"], ["sdl-ttf"], False),
    "Brutal.FreeType": ([], [], False),
    "Brutal.ZLib": ([], [], False),
}

def find_checkout() -> Path | None:
    for candidate in (ROOT, *ROOT.parents):
        if (candidate / "docs").is_dir() and (candidate / "samples").is_dir() and any(candidate.glob("Brutal.*")):
            return candidate
    return None

def concept_for(library: str) -> Path:
    concepts, _, _ = FAMILIES.get(library, ([], [], False))
    if not concepts:
        concepts = [library.removeprefix("Brutal.").lower().replace(".", "-")]
    for stem in concepts:
        path = ROOT / "docs" / "concepts" / f"{stem}.md"
        if path.exists():
            return path
    return ROOT / "docs" / "INDEX.md"

def pages_for(library: str) -> list[str]:
    concepts, api, shared = FAMILIES.get(library, ([], [], False))
    if not concepts and not api:
        return []
    pages: list[str] = []
    for stem in concepts:
        pages.append(f"docs/concepts/{stem}.md")
    for stem in api:
        for path in sorted((ROOT / "docs" / "api").glob(f"{stem}*.md")):
            name = path.stem
            if name == stem or name.startswith(stem + ".") or name.startswith(stem + "-api") or name.startswith(stem + "-partitioners"):
                pages.append(path.relative_to(ROOT).as_posix())
    if shared:
        pages.append("docs/api/imgui-addons-api.md")
    return [p for p in dict.fromkeys(pages) if (ROOT / p).exists()]
