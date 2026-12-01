# Packages

Latest published NuGet versions and nuspec dependency ranges for every documented package.

**Checked:** 2026-12-01. Stable versions are used unless a dependency requires a prerelease.

**Version command:** each package ID was queried against the NuGet flat-container index:

```python
import json, urllib.request

package_id = "Ahwoo.Brutal.Core"
url = f"https://api.nuget.org/v3-flatcontainer/{package_id.lower()}/index.json"
versions = json.load(urllib.request.urlopen(url))["versions"]
latest_stable = [v for v in versions if "-" not in v][-1]
```

**Dependency source:** the `.nuspec` file in the local NuGet cache. Only the `net10.0` dependency group was read. Every documented nuspec has exactly one group, `targetFramework="net10.0"`. Dependency IDs are matched case-insensitively.

```text
%USERPROFILE%\.nuget\packages\ahwoo.<package>\<version>\ahwoo.<package>.nuspec
```

**Coverage:** 48 of the repository's 48 package entries have version, `net10.0` nuspec, and range checks. Those are the 29 documented subsystem libraries, `Brutal.Maths` (documented inside `numerics`), the five large libraries and their documented add-ons, and the native empty packages `Brutal.FreeType` and `Brutal.ZLib`. No package entry is unchecked. This file is updated at the start of every documentation wave. The version query and the temp-project restore are rerun, and any change is recorded here.

## Wave checks

| Date | Wave | Coverage | Latest versions | Restore resolution |
| --- | --- | --- | --- | --- |
| 2026-10-27 | Phase 3a | 30 / 48 | No change | No change. `Microsoft.Extensions.ObjectPool` resolved `11.0.0-preview.5.26302.115` |
| 2026-10-27 | Phase 3b pilots | 32 / 48 | `Brutal.Fmod` `2026.10.4`, `Brutal.Sdl` `2026.10.3` | Both packages resolved their declared dependencies. `Brutal.Sdl` depends on `Brutal.Sdl.Native` `2026.10.3`. |
| 2026-10-28 | Phase 3b large libraries | 44 / 48 | Vulkan family `2026.10.3`, Jolt `2026.10.4`, ImGui family `2026.10.3`, FreeType `2026.10.2`, ZLib `2026.10.2` | All declared dependencies resolved. `System.CommandLine` resolves `2.0.9`; `Microsoft.Extensions.*` resolves `10.0.0`; `ObjectPool` resolves the preview `11.0.0-preview.5.26302.115`. |
| 2026-10-28 | Phase 3b add-ons | 48 / 48 | Sdl.Image/Ttf/Mixer `2026.10.3`, RenderDoc.ImGui `2026.10.3` | All declared dependencies resolve; native packages match parent versions. |
| 2026-12-01 | Upstream refresh | 48 / 48 | Ahwoo versions unchanged; external latest table refreshed to Logging `11.0.0`, ObjectPool `11.0.0`, System.CommandLine `3.0.0` | No change; all 48 packages are latest stable and cached nuspec ranges match. |

## Latest published versions

| Package | Latest published |
| --- | --- |
| `Brutal.Core` | `2026.10.4` |
| `Brutal.Numerics` | `2026.10.2` |
| `Brutal.Maths` | `2026.10.3` |
| `Brutal.Interop` | `2026.10.2` |
| `Brutal.Memory` | `2026.10.2` |
| `Brutal.Collections` | `2026.10.2` |
| `Brutal.Strings` | `2026.10.2` |
| `Brutal.Concurrency` | `2026.10.2` |
| `Brutal.Logging` | `2026.10.3` |
| `Brutal.Localization` | `2026.10.3` |
| `Brutal.Glfw` | `2026.10.5` |
| `Brutal.OpenGl` | `2026.10.2` |
| `Brutal.Stb` | `2026.10.3` |
| `Brutal.Ktx` | `2026.10.2` |
| `Brutal.Gli` | `2026.10.2` |
| `Brutal.ShaderC` | `2026.10.3` |
| `Brutal.Texture` | `2026.10.3` |
| `Brutal.Slang` | `2026.10.3` |
| `Brutal.Texture.Abstractions` | `2026.10.3` |
| `Brutal.Render.Mesh` | `2026.10.2` |
| `Brutal.MeshOptimizer` | `2026.10.2` |
| `Brutal.OpenAl` | `2026.10.3` |
| `Brutal.RakNet` | `2026.10.3` |
| `Brutal.Box2D` | `2026.10.2` |
| `Brutal.Gltf` | `2026.10.3` |
| `Brutal.RenderDoc` | `2026.10.3` |
| `Brutal.NotCurses` | `2026.10.1` |
| `Brutal.NativeFileDialog` | `2026.10.3` |
| `Brutal.Monitor.Common` | `2026.10.3` |
| `Brutal.Monitor.Host` | `2026.10.3` |
| `Brutal.Fmod` | `2026.10.4` |
| `Brutal.Sdl` | `2026.10.3` |
| `Brutal.Vulkan` | `2026.10.3` |
| `Brutal.Vulkan.Abstractions` | `2026.10.3` |
| `Brutal.Vulkan.Vma` | `2026.10.3` |
| `Brutal.Jolt` | `2026.10.4` |
| `Brutal.ImGui` | `2026.10.3` |
| `Brutal.ImGui.Abstractions` | `2026.10.3` |
| `Brutal.ImGui.Backends` | `2026.10.3` |
| `Brutal.ImGui.Extensions` | `2026.10.3` |
| `Brutal.ImGui.FreeType` | `2026.10.3` |
| `Brutal.ImPlot` | `2026.10.3` |
| `Brutal.FreeType` | `2026.10.2` |
| `Brutal.RenderDoc.ImGui` | `2026.10.3` |
| `Brutal.Sdl.Image` | `2026.10.3` |
| `Brutal.Sdl.Ttf` | `2026.10.3` |
| `Brutal.Sdl.Mixer` | `2026.10.3` |
| `Brutal.ZLib` | `2026.10.2` |

All 48 documented packages are listed at these versions; each sample pins the packages it uses. `Brutal.NotCurses` is at `2026.10.1` because that is its latest published version.

## Dependencies and ranges

A plain version in a nuspec, such as `2026.10.4`, is a **minimum inclusive** range. The tables show the normalized form, `>= 2026.10.4`. Exact pins use brackets, such as `[2026.10.4]`. None of these nuspecs uses brackets or an upper bound.

| Package | Latest | `net10.0` dependencies, normalized |
| --- | --- | --- |
| `Brutal.Core` | `2026.10.4` | `CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Microsoft.Extensions.Logging` `>= 10.0.0` (resolved 10.0.0)<br>`Microsoft.Extensions.Logging.Console` `>= 10.0.0` (resolved 10.0.0) |
| `Brutal.Maths` | `2026.10.3` | `Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Numerics` | `2026.10.2` | `CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Microsoft.Extensions.Logging` `>= 10.0.0` (resolved 10.0.0)<br>`Microsoft.Extensions.Logging.Console` `>= 10.0.0` (resolved 10.0.0)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4) |
| `Brutal.Interop` | `2026.10.2` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4) |
| `Brutal.Memory` | `2026.10.2` | `Microsoft.Extensions.Logging` `>= 10.0.0` (resolved 10.0.0)<br>`Microsoft.Extensions.Logging.Console` `>= 10.0.0` (resolved 10.0.0)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4) |
| `Brutal.Collections` | `2026.10.2` | `CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Microsoft.Extensions.Logging.Console` `>= 10.0.0` (resolved 10.0.0)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Strings` | `2026.10.2` | `CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Microsoft.Extensions.Logging` `>= 10.0.0` (resolved 10.0.0)<br>`Microsoft.Extensions.Logging.Console` `>= 10.0.0` (resolved 10.0.0)<br>`Microsoft.Extensions.ObjectPool` `>= 11.0.0-preview.5.26302.115` (resolved 11.0.0-preview.5.26302.115)<br>`Ahwoo.BRUTAL.Collections` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Concurrency` | `2026.10.2` | none |
| `Brutal.Logging` | `2026.10.3` | `Microsoft.Extensions.Logging` `>= 10.0.0` (resolved 10.0.0)<br>`Microsoft.Extensions.Logging.Console` `>= 10.0.0` (resolved 10.0.0)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Localization` | `2026.10.3` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Glfw` | `2026.10.5` | `Ahwoo.BRUTAL.Glfw.Native` `>= 2026.10.5` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.OpenGl` | `2026.10.2` | `Ahwoo.BRUTAL.OpenGl.Native` `>= 2026.10.2` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Stb` | `2026.10.3` | `Ahwoo.BRUTAL.Stb.Native` `>= 2026.10.3` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Ktx` | `2026.10.2` | `Ahwoo.BRUTAL.Ktx.Native` `>= 2026.10.2` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Gli` | `2026.10.2` | `Ahwoo.BRUTAL.Gli.Native` `>= 2026.10.2` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.ShaderC` | `2026.10.3` | `Ahwoo.BRUTAL.ShaderC.Native` `>= 2026.10.3` (resolved, native)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Texture` | `2026.10.3` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Gli` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Ktx` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Stb` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Slang` | `2026.10.3` | `Ahwoo.BRUTAL.Slang.Native` `>= 2026.10.3` (resolved, native)<br>`CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Texture.Abstractions` | `2026.10.3` | `Ahwoo.BRUTAL.Texture` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Render.Mesh` | `2026.10.2` | `Ahwoo.BRUTAL.Render.Common` `>= 2026.10.2` (resolved, native)<br>`Ahwoo.BRUTAL.Collections` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.MeshOptimizer` | `2026.10.2` | `Ahwoo.BRUTAL.MeshOptimizer.Native` `>= 2026.10.2` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.OpenAl` | `2026.10.3` | `Ahwoo.BRUTAL.OpenAl.Native` `>= 2026.10.3` (resolved, native)<br>`CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.RakNet` | `2026.10.3` | `Ahwoo.BRUTAL.RakNet.Native` `>= 2026.10.3` (resolved, native)<br>`CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Box2D` | `2026.10.2` | `Ahwoo.BRUTAL.Box2D.Native` `>= 2026.10.2` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Gltf` | `2026.10.3` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Texture` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.RenderDoc` | `2026.10.3` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.NotCurses` | `2026.10.1` | `Ahwoo.BRUTAL.NotCurses.Native` `>= 2026.10.1` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.NativeFileDialog` | `2026.10.3` | `Ahwoo.BRUTAL.NativeFileDialog.Native` `>= 2026.10.3` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Monitor.Common` | `2026.10.3` | none |
| `Brutal.Monitor.Host` | `2026.10.3` | `Ahwoo.BRUTAL.Monitor.Common` `>= 2026.10.3` (latest 2026.10.3)<br>`Microsoft.Extensions.Logging.Abstractions` `>= 10.0.0` (resolved 10.0.0)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Fmod` | `2026.10.4` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Sdl` | `2026.10.3` | `Ahwoo.BRUTAL.Sdl.Native` `>= 2026.10.3` (resolved, native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Vulkan` | `2026.10.3` | `Ahwoo.BRUTAL.Vulkan.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Vulkan.Abstractions` | `2026.10.3` | `Ahwoo.BRUTAL.Vulkan` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Collections` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.Vulkan.Vma` | `2026.10.3` | `Ahwoo.BRUTAL.Vulkan.Abstractions` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Vulkan.Vma.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.Vulkan` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Jolt` | `2026.10.4` | `Ahwoo.BRUTAL.Jolt.Native` `>= 2026.10.4` (native)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.ImGui` | `2026.10.3` | `Ahwoo.BRUTAL.ImGui.Native` `>= 2026.10.3` (native)<br>`CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Localization` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Memory` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Numerics` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Strings` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.ImGui.Abstractions` | `2026.10.3` | `Ahwoo.BRUTAL.ImGui.Extensions` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.ImGui` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3)<br>`System.CommandLine` `>= 2.0.9` (resolved 2.0.9) |
| `Brutal.ImGui.Backends` | `2026.10.3` | `Ahwoo.BRUTAL.ImGui` `>= 2026.10.3` (latest 2026.10.3)<br>`CommunityToolkit.HighPerformance` `>= 8.4.2` (resolved 8.4.2)<br>`Ahwoo.BRUTAL.Glfw` `>= 2026.10.5` (latest 2026.10.5)<br>`Ahwoo.BRUTAL.OpenGl` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Vulkan.Abstractions` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.ImGui.Extensions` | `2026.10.3` | `Ahwoo.BRUTAL.ImGui` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.ImGui.FreeType` | `2026.10.3` | `Ahwoo.BRUTAL.ImGui.FreeType.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.ImGui` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.ImPlot` | `2026.10.3` | `Ahwoo.BRUTAL.ImPlot.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.ImGui` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.FreeType` | `2026.10.2` | `Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.ZLib` `>= 2026.10.2` (latest 2026.10.2) |
| `Brutal.RenderDoc.ImGui` | `2026.10.3` | `Ahwoo.BRUTAL.RenderDoc` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.ImGui` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Sdl.Image` | `2026.10.3` | `Ahwoo.BRUTAL.Sdl.Image.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.Sdl` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Sdl.Ttf` | `2026.10.3` | `Ahwoo.BRUTAL.Sdl.Ttf.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.Sdl` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.Sdl.Mixer` | `2026.10.3` | `Ahwoo.BRUTAL.Sdl.Mixer.Native` `>= 2026.10.3` (native)<br>`Ahwoo.BRUTAL.Sdl` `>= 2026.10.3` (latest 2026.10.3)<br>`Ahwoo.BRUTAL.Core` `>= 2026.10.4` (latest 2026.10.4)<br>`Ahwoo.BRUTAL.Interop` `>= 2026.10.2` (latest 2026.10.2)<br>`Ahwoo.BRUTAL.Logging` `>= 2026.10.3` (latest 2026.10.3) |
| `Brutal.ZLib` | `2026.10.2` | none |

## Comparison basis

- A dependency on another documented package is compared against the **latest published version in the table above**.
- An external dependency is compared against the **resolved version** from temporary `net10.0` projects that referenced the pinned packages and ran `dotnet restore`. The Phase 3a project covered the 29 subsystem packages; a second project covered the 13 large-library packages, including FreeType, ZLib, and RenderDoc.ImGui. The Fmod and Sdl pilot dependencies were read directly from their nuspecs.
- The native packages resolve to their parent package versions. They are not listed in the resolved table below.

| External dependency | Resolved version | Latest stable |
| --- | --- | --- |
| `CommunityToolkit.HighPerformance` | `8.4.2` | `8.4.2` |
| `Microsoft.Extensions.Logging` | `10.0.0` | `11.0.0` |
| `Microsoft.Extensions.Logging.Console` | `10.0.0` | `11.0.0` |
| `Microsoft.Extensions.Logging.Abstractions` | `10.0.0` | `11.0.0` |
| `Microsoft.Extensions.ObjectPool` | `11.0.0-preview.5.26302.115` | `11.0.0` |
| `System.CommandLine` | `2.0.9` | `3.0.0` |

The resolved versions come from `obj/project.assets.json` in that temporary project. The file is not part of this repository.

## Excluded dependency pairs

**Documented pairs: none.** Every dependency on another documented package uses a minimum equal to or below that package's latest published version.

**No external pair excludes latest stable.** The dependency is used: `Brutal.Strings/StringBuilder/StringBuilderPool.cs`, `StringBuilderPool<TChar>` derives from `DefaultObjectPool<StringBuilder<TChar>>` and its nested policy implements `IPooledObjectPolicy<StringBuilder<TChar>>`. `Brutal.Strings` requires `Microsoft.Extensions.ObjectPool >= 11.0.0-preview.5.26302.115`. That range includes both the resolved prerelease `11.0.0-preview.5.26302.115` and the latest stable `11.0.0`. The earlier stable `10.0.15` is below the minimum and is excluded, but it is not latest. **Verified** (`Ahwoo.Brutal.Strings@2026.10.2` nuspec, temp-project assets, NuGet index on 2026-12-01).

| Package | Dependency | Normalized range | Compared version | Result |
| --- | --- | --- | --- | --- |
| `Brutal.Strings` | `Microsoft.Extensions.ObjectPool` | `>= 11.0.0-preview.5.26302.115` | latest stable `11.0.0` | Included |
| `Brutal.Strings` | `Microsoft.Extensions.ObjectPool` | `>= 11.0.0-preview.5.26302.115` | resolved `11.0.0-preview.5.26302.115` | Included |

Every native dependency range includes its resolved parent version. No nuspec declares an exact version, an upper bound, or a range that excludes the documented latest version.

## What compare_types.py checks

`docs/tools/compare_types.py` compares **type identity by default** and optional **member names plus parameter counts** with `--members`.

- Namespace and type name.
- Generic arity, rendered as `Name<arity>`.
- Presence on each side.
- Package-only types, reported as missing from the checkout index.
- Checkout-only types, reported as missing from the package.

With `--members`, it lists public methods, properties, fields, and events for types present on both sides. It excludes constructors, enum members, and delegate compiler methods. The source side is the Roslyn scanner. The package side is metadata from `docs/tools/list_public_members.cs`.

Compiler-generated `*e__FixedBuffer` types are excluded from the type comparison. Their metadata carries `[CompilerGenerated]`. They remain listed in the generated-types pages for explanation.

It cannot detect:

- Method, constructor, property, field, or event signatures.
- Parameter names, parameter order, optional values, or default arguments.
- Return types.
- Generic constraints.
- Base types, implemented interfaces, or attribute usage.
- Member accessibility, `sealed`, `abstract`, `readonly`, or `ref` modifiers.
- Enum member names or values.
- Struct layout, field offsets, or fixed-buffer sizes.
- Nested-type relationships beyond the name that appears in the index.
- Constants and their values.
- Native exports or native library contents.
- Runtime behavior, threading, or exceptions.

Member rows that exist only in the package include members emitted by `[InteropHandle]` and fixed-buffer fields that the syntax scanner cannot see. The tool reports those rows but does not classify them automatically.
