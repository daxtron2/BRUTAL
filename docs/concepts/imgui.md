# Dear ImGui bindings

**Subsystem:** `imgui`
**Libraries:** `Brutal.ImGui` (`Brutal.ImGuiApi`, `Brutal.ImGuiApi.Internal`), add-ons `Brutal.ImGui.Abstractions`, `Brutal.ImGui.Backends`, `Brutal.ImGui.Extensions`, `Brutal.ImGui.FreeType`, and `Brutal.ImPlot` (`Brutal.ImPlotApi`)
**Sample:** [`samples/Docs/DocsImGui.cs`](../../samples/Docs/DocsImGui.cs) pinned to `Ahwoo.BRUTAL.ImGui@2026.10.3`, `Ahwoo.BRUTAL.ImGui.Abstractions@2026.10.3`, and `Ahwoo.BRUTAL.ImPlot@2026.10.3`

**Verification scope:** both (source and `Ahwoo.BRUTAL.ImGui@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.ImGui@2026.10.3`: raw package 444 types; comparison 428 package types and 428 checkout types, with 0 checkout-only and 0 kind mismatches. The 16 package-only types are compiler-generated fixed buffers, listed in [`imgui.generated-types.md`](../api/imgui.generated-types.md) and excluded from the comparison. Pinned `Ahwoo.BRUTAL.ImGui.Abstractions@2026.10.3`: 20 package types, 20 checkout types, 0 checkout-only, 0 kind mismatches. Pinned `Ahwoo.BRUTAL.ImGui.Backends@2026.10.3`: 7/7. Pinned `Ahwoo.BRUTAL.ImGui.Extensions@2026.10.3`: 2/2. Pinned `Ahwoo.BRUTAL.ImGui.FreeType@2026.10.3`: 3/3. Pinned `Ahwoo.BRUTAL.ImPlot@2026.10.3`: 115/115. Every comparison was run with `docs/tools/compare_types.py` at version `2026.10.3`.

## Purpose

`Brutal.ImGui` binds the Dear ImGui C++ immediate-mode GUI library at version 1.92.2 of the `RocketWerkz/imgui` fork, branch `v1.92.2-docking-brutal`. **Verified** (`Brutal.ImGui/Generated/Macros.gen.cs`, `Constants.IMGUI_VERSION` is `"1.92.2"` and `IMGUI_VERSION_NUM` is `19220`; generated doc comments link `github.com/RocketWerkz/imgui/blob/v1.92.2-docking-brutal/imgui.h`).

The model is immediate mode. The caller submits widget calls every frame between `ImGui.NewFrame` and `ImGui.Render`, and ImGui returns one `ImDrawData` describing the triangles to draw. There is no retained widget tree to update and no managed event per widget. **Verified** (`Brutal.ImGui/Generated/Functions/ImGui.gen.cs`, `NewFrame`, `Render`, `GetDrawData`; the sample reads the draw data after `Render`).

The core package contains bindings only. It creates no window, polls no input, and uploads no texture. Those duties belong to `Brutal.ImGui.Backends`, which supplies a GLFW platform backend and OpenGL and Vulkan renderer backends. **Verified** (`Brutal.ImGui/` has no window or device code; `Brutal.ImGui.Backends/PlatformBackends/` and `Brutal.ImGui.Backends/RendererBackends/` hold the three backend classes).

Six packages make up the family.

| Package | Adds | Public types |
| --- | --- | --- |
| `Brutal.ImGui` | Core bindings, string and vector helpers, draw-list helpers, va_list packing, dock layout types, `Interop` trampoline helper | 428 |
| `Brutal.ImGui.Abstractions` | `ConsoleWindow`, `TerminalInterface`, terminal commands, console colors, `TableString`, `ImGuiUtils` | 20 |
| `Brutal.ImGui.Backends` | `IPlatformBackend`, `IRendererBackend`, `GlfwBackend`, `OpenGlBackend`, `VulkanBackend` | 7 |
| `Brutal.ImGui.Extensions` | `ImGuiEx` widget helpers, `ImGuiCompatibilityEx` obsolete shims | 2 |
| `Brutal.ImGui.FreeType` | FreeType font loader entry points and loader flags | 3 |
| `Brutal.ImPlot` | ImPlot 0.17 bindings, `Constants.IMPLOT_AUTO_COL`, span-based `PlotLine` and `PlotShaded` | 115 |

Counts are **Verified** by `docs/tools/compare_types.py --package-id <id> --version 2026.10.3 --assembly <assembly> --library <library>`.

Two layers exist in the core package. `Brutal.ImGui/Generated/` holds 496 `.gen.cs` files and `Brutal.ImGui/Generated-Internal/` holds 612, 1,108 in total. They carry 590 public and 556 internal `[LibraryImport("imgui")]` declarations, the `ImGui` function wrappers, 84 enum files, 115 struct files, 7 delegate files, 42 function-extension files, 2 inline-array files, and `Constants`. The package holds 30 hand-written `.cs` files outside the generated trees, 22 under `Brutal.ImGui/Manual/`, six under `Brutal.ImGui/ImString/`, plus `Core/VaList.cs` and `GlobalUsings.cs`: the string types, `ImVector<T>`, `ImColor8`, the typed handle wrappers, `ImDrawList` overloads, `ImGuiTextFilter` construction, `ImGuiListClipper.Dispose`, the dock structs, `Interop`, `VaList`, and the `ImGui.Internal` bridge. **Verified** (`find Brutal.ImGui -name '*.gen.cs' | wc -l` reports 1,108; the per-directory counts and `LibraryImport` totals come from the same tree; the hand-written file list comes from `find Brutal.ImGui -name '*.cs' ! -name '*.gen.cs'`).

The naming rule validator reports 3,857 of 3,863 symbols conforming, 99.84%. The six exceptions are generated inline-array structs whose names end in `_<n>`, such as `float2_5`, `byte_17`, and `Ptr_byte__13`. **Verified** (`python docs/tools/check_names.py Brutal.ImGui` prints `6 exceptions; coverage 3857/3863 (99.84%)`; [`imgui.exceptions.md`](../api/imgui.exceptions.md)). No package uses C# extension blocks; `grep -rn "extension("` over all six source trees returns no match.

The sample builds and runs against the pinned packages. A headless Windows run of the preceding version exited 0 with 92 `PASS` lines and `ALL CHECKS PASSED` (Windows 11 Pro 10.0.26200, .NET SDK 10.0.403). The extended sample adds deterministic checks for the arena throw, allocation before the context, the font-atlas count across `CreateContext` and the first `NewFrame`, an auto-sized window's first frame, the `AddCallback` user-data copy, and the `ImGuiDockNodeSettings` field offsets; it declares 122 `PASS`/`FAIL` check sites and exits non-zero on any failure. The native behaviors behind those checks were reproduced out of process against `imgui.dll` 1.92.2 (1.92.2 `GetVersion`, font count 0 then 1, `CmdListsCount` 0 then 1, callback data copied to a different pointer, and a parsed `[Docking][Data]` block read back through the managed struct). That evidence verifies package behavior, not checkout behavior: the checkout has no project files. **Verified** (no `.sln` or `.csproj` in the repository root).

The native library comes from `Ahwoo.BRUTAL.ImGui.Native@2026.10.3`, which carries `imgui.dll` for win-x64, `libimgui.so` for linux-x64, and `libimgui.dylib` for osx-arm64. **Verified** (restored package `runtimes/` layout; the dependency is declared in the `Ahwoo.BRUTAL.ImGui@2026.10.3` nuspec). The core package installs no `DllImportResolver`; the runtime resolves the bare import name `imgui` through the default probing of those native assets. **Verified** (no `SetDllImportResolver` call under `Brutal.ImGui/`; the only `NativeLibrary.Load` is `Manual/Interop.cs`).

## Key types

All core types are in `Brutal.ImGuiApi` unless the table says otherwise.

| Type | Role | Evidence |
| --- | --- | --- |
| `ImGui` | Abstract partial class holding every hand-written and generated static entry point. It is abstract rather than static so add-on packages can derive from it. | **Verified** (`Brutal.ImGui/Manual/Functions/ImGui.cs`, the comment above `public abstract partial class ImGui`; `Brutal.ImGui.Extensions/Compatibility/ImGui.Compatibility.cs`, `ImGuiCompatibilityEx : ImGui`) |
| `ImGui.Internal` | Nested abstract class that exposes the `imgui_internal.h` surface. It derives from `ImGui`, and its nested `PInvoke` derives from `Brutal.ImGuiApi.Internal.PInvoke`. | **Verified** (`Brutal.ImGui/Manual/ImGui.Internal.cs`, both declarations) |
| `ImString` | UTF-8 `ref struct` for labels and text, with an interpolation handler, implicit conversions from `string`, spans, `String8`, `LString`, and `Ptr<byte>`, and an arena backing store. | **Verified** (`Brutal.ImGui/ImString/ImString.cs`; `ImString.Interpolation.cs`; `ImString.ToString.cs`) |
| `ImInputString` | Heap-allocated mutable UTF-8 buffer with a null terminator, for `InputText` and friends. | **Verified** (`Brutal.ImGui/ImString/ImInputString.cs`, `Buffer`, `Length`, `GetPinnableReference`) |
| `ImVector<T>` | `IList<T>` over a native buffer allocated with `ImGui.MemAlloc` and freed with `ImGui.MemFree`. Capacity starts at 8 and grows by half. | **Verified** (`Brutal.ImGui/Manual/ImVector.cs`, `DEFAULT_CAPACITY`, `EnsureCapacity`, `GetGrownCapacity`) |
| `ImColor8` | 8-bit RGBA color that converts to and from `uint`, `byte4`, `float4`, `Color.Preset`, and `ImGuiCol`. | **Verified** (`Brutal.ImGui/Manual/ImColor8.cs`, the conversion operators and `AsUint`, `AsByte4`, `AsFloat4`) |
| `ImGuiID`, `ImGuiKeyChord`, `ImTextureID`, `ImFontAtlasRectId` | Typed wrappers for the native `ImGuiID`, `ImGuiKeyChord`, `ImTextureID`, and `ImFontAtlasRectId` aliases. | **Verified** (`Brutal.ImGui/Manual/Typedefs/`, one file per type) |
| `ImGuiTextFilter` | Filter widget with a hand-written constructor that seeds and builds a filter from an `ImString`. | **Verified** (`Brutal.ImGui/Manual/StructExtensions/ImGuiTextFilter.cs`, the constructor; `Generated/Functions/ImGuiTextFilter.gen.cs`, `Draw`, `PassFilter`, `Build`, `Clear`, `IsActive`) |
| `ImGuiListClipper` | Generated clipper struct plus a hand-written `IDisposable` implementation whose `Dispose` calls `End`. | **Verified** (`Brutal.ImGui/Manual/Structs/ImGuiListClipper.cs`, `Dispose`; `Generated/Functions/ImGuiListClipper.gen.cs`, `Begin`, `Step`, `End`) |
| `ImDrawListExtensions` | Hand-written `AddImage`, `AddImageQuad`, and `AddCallback<T>` overloads added to the generated extension class. | **Verified** (`Brutal.ImGui/Manual/Functions/ImDrawList.cs`) |
| `ImDrawCmd` | Generated struct with a hand-written `GetTexID` that resolves the texture id or asserts it was uploaded. | **Verified** (`Brutal.ImGui/Manual/StructExtensions/ImDrawCmd.cs`, `GetTexID`) |
| `ImGuiDockRequest`, `ImGuiDockPreviewData`, `ImGuiDockNodeSettings`, `ImGuiDockRequestType`, `ImGuiDockPreviewData_DockRectsDraw` | Explicit-layout mirrors of internal structures that `imgui_internal.h` only forward declares. Sizes are 64, 312, and 36 bytes. | **Verified** (`Brutal.ImGui/Manual/ImGuiCpp.cs`; the sample asserts the three sizes) |
| `Interop` | Trampoline factory for viewport callbacks that return `float2`. It loads the `imgui` library and writes the managed pointer into `Platform_<Name>_ManagedFunctionPointer`, then returns `Get_<Name>_InteropPointer()`. | **Verified** (`Brutal.ImGui/Manual/Interop.cs`, `CreateTrampoline`, `LibraryName`) |
| `ImException` | Exception thrown by `ImGui.Assert`. | **Verified** (`Brutal.ImGui/Manual/ImAssert.cs`) |
| `VaList`, `VariadicArgument` | `Brutal.VariadicArgument` and `Brutal.VaList` pack C-style varargs for the few `vprintf`-shaped entry points such as `TextV`. | **Verified** (`Brutal.ImGui/Core/VaList.cs`) |
| `ConsoleWindow`, `TerminalInterface` | Ring-buffered log console and a reflection-driven command interface, both independent of the ImGui backends. | **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/ConsoleWindow.cs`; `ConsoleWindow/Terminal/TerminalInterface.cs`) |
| `ImGuiUtils` | `SetLastFocusOnAppearing` and `TextShadow` helpers. | **Verified** (`Brutal.ImGui.Abstractions/ImGuiUtils.cs`) |
| `IPlatformBackend`, `IRendererBackend` | One-method interfaces, `NewFrame`, both extending `IDisposable`. | **Verified** (`Brutal.ImGui.Backends/Interfaces/IPlatformBackend.cs`; `IRendererBackend.cs`) |
| `GlfwBackend` | GLFW window backend that forwards input, cursors, gamepads, monitors, clipboard, and multi-viewport data. | **Verified** (`Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs`) |
| `OpenGlBackend`, `VulkanBackend` | Renderer backends that upload textures and draw the draw lists. | **Verified** (`Brutal.ImGui.Backends/RendererBackends/OpenGlBackend.cs`; `VulkanBackend.cs`) |
| `ImGuiEx`, `ImGuiCompatibilityEx` | Generic widget helpers and an obsolete-API shim class. | **Verified** (`Brutal.ImGui.Extensions/ImGui.extensions.cs`; `Compatibility/`) |
| `ImGuiFreeType` | Three entry points: `GetFontLoader`, two `SetAllocatorFunctions` overloads, and `DebugEditFontLoaderFlags`. | **Verified** (`Brutal.ImGui.FreeType/Generated/Functions/ImGuiFreeType.gen.cs`) |
| `ImPlot` | ImPlot bindings. The hand-written members add span-based `PlotLine` and `PlotShaded`. | **Verified** (`Brutal.ImPlot/Manual/PlotLine.manual.cs`; `PlotShaded.manual.cs`) |

## Lifecycle

1. Call `ImGui.CreateContext()`. It returns an `ImGuiContextPtr`, and the new context becomes current. `DestroyContext()` with no argument destroys the current context. **Verified** (`Brutal.ImGui/Generated/Functions/ImGui.gen.cs`, `CreateContext`, `DestroyContext`; the sample asserts `GetCurrentContext` matches the returned pointer and is null after destruction).
2. Read `ImGui.GetIO()` and configure it. `IniFilename` is a `Ptr<byte>`, so assigning `null` disables `imgui.ini` writes. `DisplaySize` is a `float2` and `DeltaTime` is a `float`. **Verified** (`Brutal.ImGui/Generated/Structs/ImGuiIO.gen.cs`, `IniFilename`, `ImGuiIOPtr.DisplaySize`, `ImGuiIOPtr.DeltaTime`; the sample sets all three).
3. For a frame with no window or renderer, OR `ImGuiBackendFlags.RendererHasTextures` into `io.BackendFlags` before the frame so ImGui builds the font atlas during `NewFrame`, and keep `DisplaySize` non-zero. **Verified against the package** (`samples/Docs/DocsImGui.cs`; without the flag, `NewFrame` crashed with an access violation at `ImGui+PInvoke.NewFrame`, so the flag is required in this build).
4. Do not add a font unless a custom one is wanted. `CreateContext` leaves `io.Fonts.Fonts` empty and `io.FontDefault` null; the first `NewFrame` that builds the atlas adds the default font as `Fonts[0]` and still leaves `io.FontDefault` null (ImGui falls back to `Fonts[0]`), provided the renderer claimed `ImGuiBackendFlags.RendererHasTextures`. **Verified against the package** (`io.Fonts.Fonts.Count` is 0 after `CreateContext` and 1 after the first `NewFrame`, `Fonts[0]` is non-null, and `io.FontDefault` stays null; `samples/Docs/DocsImGui.cs`; the same sequence was reproduced out of process against `imgui.dll` 1.92.2).
5. Construct the platform and renderer backends after the context, in that order. `GlfwBackend` writes `io.BackendPlatformUserData` and throws `InvalidOperationException` when it is already non-zero. `OpenGlBackend` and `VulkanBackend` write `io.BackendRendererUserData` and set the renderer flags. **Verified** (`GlfwBackend.cs`, the `io.BackendPlatformUserData is not 0` guard; `OpenGlBackend.cs` and `VulkanBackend.cs`, the renderer-user-data assignments).
6. Per frame, call `platform.NewFrame()`, then `renderer.NewFrame()`, then `ImGui.NewFrame()`. The platform backend sets `DisplaySize` from the window size, sets `DisplayFramebufferScale`, and computes `DeltaTime` with a 1/60 fallback on the first frame or a non-monotonic clock. **Verified** (`GlfwBackend.cs`, `NewFrame`; `OpenGlBackend.NewFrame` and `VulkanBackend.NewFrame` are empty).
7. Reset the string arena once per frame: `ImString.SharedStorage.Reset()`. Interpolated `ImString` values allocate there. **Verified** (`ImString.cs`, `SharedStorage`; the sample resets it after each `NewFrame`).
8. Submit widgets. `ImGui.Begin` returns `false` when the window is collapsed or clipped, and `ImGui.End` must be called regardless. **Verified** (`Brutal.ImGui/Generated/Functions/ImGui.gen.cs`, `Begin`, `End`; the generated `Begin` comment states the pairing rule, and the sample observes `true` for an uncollapsed window).
9. Call `ImGui.Render()`. The returned `ImGuiDrawDataPtr` from `GetDrawData()` carries `CmdListsCount`, `TotalVtxCount`, `TotalIdxCount`, `DisplaySize`, and `FramebufferScale`. **Verified** (`Generated/Structs/ImDrawData.gen.cs`; the sample reads all but `FramebufferScale`).
10. Pass the draw data to `renderer.RenderDrawData(drawData)` for OpenGL, or `RenderDrawData(drawData, commandBuffer)` for Vulkan. Both backends upload pending textures while rendering. **Verified** (`OpenGlBackend.RenderDrawData`, `VulkanBackend.RenderDrawData`; `OpenGlBackend.UpdateTexture`).
11. Dispose the renderer backend first and the platform backend second. Each removes its flags and frees the `GCHandle` stored in the `Backend*UserData` slot. **Verified** (`OpenGlBackend.Dispose`; `VulkanBackend.Dispose`; `GlfwBackend.Dispose`).
12. Call `ImGui.DestroyContext()` last, and `ImPlot.DestroyContext()` before it when ImPlot is used. **Verified** (`samples/Hello/HelloImPlot.cs` disposes in that order; the sample asserts the current context is null after destruction).

The sample follows steps 1 to 4, 7 to 9 (without backends), and 12, plus an auto-sized first frame and an ImPlot frame between steps 9 and 12 (`samples/Docs/DocsImGui.cs`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [interop](interop.md) | `ImVector<T>`, `ImString`, and the generated pointers all use `Brutal.Pointers.Ptr`. The dock structs hold `Ptr<ImGuiWindow>` and `Ptr<ImGuiDockNode>` fields rather than managed references. | **Verified** (`Brutal.ImGui/Manual/ImVector.cs`, `_data`; `Manual/ImGuiCpp.cs`, `DockTargetWindow`, `UndockTargetNode`) |
| Uses [logging](logging.md) | `ConsoleWindowLogger` implements `Microsoft.Extensions.Logging.ILogger` and forwards formatted messages to `ConsoleWindow.OnLog`, which maps `LogLevel` to a console color. | **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/ConsoleWindow.cs`, `ConsoleWindowLogger.Log`, `ConsoleWindow.OnLog`) |
| Uses [strings](strings.md) | `ImString` is backed by `Brutal.Strings.ArenaStringBuilder` and `StringBuilder8`; interpolation and alignment delegate to those types. | **Verified** (`Brutal.ImGui/ImString/ImString.cs`, `Storage : ArenaStringBuilder`; `ArenaStringBuilder.cs`) |
| Uses [memory](memory.md) | `ImVector<T>` allocates through `ImGui.MemAlloc` and frees through `ImGui.MemFree`. Those are global allocator functions, documented as not reliant on the current context, so a vector can be created before `CreateContext`. | **Verified** (`Manual/ImVector.cs`, `EnsureCapacity`, `Clear`; `Generated/PInvoke/MemAlloc.gen.cs`, the remark; the sample allocates and frees before `CreateContext`) |
| Uses [numerics](numerics.md) | Positions, sizes, and colors are `float2`, `float4`, `byte4`, `short2`, and `floatRect` from `Brutal.Numerics`. | **Verified** (`Manual/ImGuiCpp.cs`, `short2 Pos`; `Manual/ImColor8.cs`, `float4`, `byte4`) |
| Hosted by [glfw](glfw.md) | `GlfwBackend` subscribes to `GlfwWindow` input events, stores a `GCHandle` to the window in `ImGuiViewport.PlatformHandle`, and hooks the Win32 window procedure. | **Verified** (`Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs`, the constructor and `WindowsNative.SetWindowLongPtrW`) |
| Rendered by [opengl](opengl.md) | `OpenGlBackend` creates a shader, VAO, and buffers on construction and draws with `OpenGl` bindings. | **Verified** (`Brutal.ImGui.Backends/RendererBackends/OpenGlBackend.cs`, `CreateDeviceObjects`, `RenderDrawData`) |
| Rendered by [vulkan](vulkan.md) | `VulkanBackend` takes `DeviceEx`, `Queue`, `VkRenderPass`, image counts, sample count, descriptor pool size, and a minimum allocation size in its `CreateInfo`. | **Verified** (`Brutal.ImGui.Backends/RendererBackends/VulkanBackend.cs`, `CreateInfo`) |
| Uses [generated types](generated-types.md) | Generated structs, enums, pointer wrappers, and `PInvoke` wrappers follow the repository generator rules; the package-only fixed buffers are listed on that page. | **Verified** (`docs/api/imgui.generated-types.md`, 16 fixed buffers) |
| Compatibility layer | `ImGuiCompatibilityEx` derives from `ImGui` and forwards obsolete signatures to current ones. Some shims throw `NotImplementedException` instead of forwarding. | **Verified** (`Brutal.ImGui.Extensions/Compatibility/ImGui.Compatibility.Obsolete.cs`, `SetWindowFontScale`) |

## Related pages

- [interop](interop.md)
- [logging](logging.md)
- [strings](strings.md)
- [memory](memory.md)
- [numerics](numerics.md)
- [glfw](glfw.md)
- [opengl](opengl.md)
- [vulkan](vulkan.md)
- [generated types](generated-types.md)
- [imgui API](../api/imgui.md)
- [imgui type index](../api/imgui.index.md)
- [imgui generated types](../api/imgui.generated-types.md)

## Constraints and gotchas

- `ImString` storage is a single shared arena of 8 MiB (`ImString.SharedStorage`), and there is no per-thread arena and no lock. Resetting it invalidates every `ImString` produced since the previous reset. **Verified** (`Brutal.ImGui/ImString/ImString.cs`, `SharedStorage`, `Storage(int capacity)`; no lock in `ImString` or `ArenaStringBuilder`).
- `ArenaStringBuilder` has a fixed capacity. Beginning a chunk past the end or appending more than the remaining bytes throws `ArgumentOutOfRangeException` from `StringBuilder<TChar>.GrowBy`; the buffer never reallocates, so that throw is the only failure mode. **Verified against the package** (`ArenaStringBuilder.cs`, `Append`; `Brutal.Strings/StringBuilder/StringBuilder.cs`, `GrowBy`; the sample asserts the exception type after filling an 8-byte arena).
- `ImString.ToString()` caches by a 32-bit hash of the UTF-8 bytes in a static dictionary, and `ImString.CacheToString` controls the cache. Two different strings with the same hash share one cached `string`. **Verified** (`ImString.ToString.cs`, `StringPool`, `SharedStringPool`, `CacheToString`).
- `ImString.TryFormat` into `Span<char>` returns `Utf8.ToUtf16(...) != OperationStatus.Done`, so it returns `false` when the conversion succeeds. Use `GetChars` or `ToString` for UTF-16 output. **Verified** (`ImString.cs`, `TryFormat(Span<char>, ...)`; the sample asserts `false` plus the written character count).
- `ImString` cannot be boxed to `ISpanFormattable` because it is a `ref struct`. Call its `TryFormat` overloads directly. **Verified** (the sample's `(ISpanFormattable)hello` cast does not compile; the direct call does).
- `ImString.Null` and `ImString.Empty` differ. `Null` marks an explicitly null value, `Empty` is a null-terminated empty string, `IsNull()` covers both the unset span and `Null`, `IsUnset` marks only the unset form, and `IsEmpty` is a length test. **Verified** (`ImString.cs`, `Null`, `Empty`, `IsSet`, `IsUnset`, `IsNull`, `IsEmpty`; the sample checks these members).
- `ImInputString(int capacity)` requires `capacity >= 1`, and content must be shorter than the capacity because the last byte is reserved for the null terminator. Violations throw `ArgumentOutOfRangeException` for the capacity and a plain `Exception` with the message `Length must be less than Capacity to accommodate null-terminator.` for the content. **Verified against the package** (both checks in `samples/Docs/DocsImGui.cs`; `ImInputString.cs`, `SetValue`, `ValidateLength`).
- `ImInputString.SetValue(ReadOnlySpan<char>)` converts UTF-16 into the existing buffer, then validates the resulting byte length. A value that does not fit throws instead of truncating. **Verified against the package** (`ImInputString.cs`, `SetValue(ReadOnlySpan<char>)`; an out-of-range UTF-16 value throws in a local run, and the UTF-8 path is asserted by the sample).
- `ImVector<T>` allocates through `ImGui.MemAlloc` and frees through `ImGui.MemFree`. Those are global functions, documented as not reliant on the current context, so a vector is valid without a context and can be created before `CreateContext`. **Verified against the package** (`Manual/ImVector.cs`, `EnsureCapacity`, `Clear`; `Generated/PInvoke/MemAlloc.gen.cs`, the remark "Those functions are not reliant on the current context"; `MemAlloc` and `MemFree` were called with no current context in an out-of-process probe, and the sample asserts an `ImVector<int>` add, index, and clear before `CreateContext`).
- `ImVector<T>.Count` can be set. Growing clears the new slots with `Mem.Clear`, but the setter never shrinks the allocation. `Clear` frees the buffer, while `Reset` keeps it and sets the count to zero. **Verified** (`Manual/ImVector.cs`, `Count`, `Clear`, `Reset`; the sample asserts both behaviors).
- `ImVector<T>.Insert`, `RemoveAt`, the indexer, and `Count` validate their arguments and throw `ArgumentOutOfRangeException` outside the valid range. **Verified** (`Manual/ImVector.cs`, those members).
- `ImColor8` converts implicitly from `uint`, `byte4`, `Color.Preset`, and `ImGuiCol`, but only explicitly from `float4`. The conversion from `ImGuiCol` calls `ImGui.GetColorU32`, so it reads the current style. **Verified** (`Manual/ImColor8.cs`, the operators; the sample compares it with `ImGui.GetColorU32`).
- `ImTextureID` converts implicitly to `nint` and explicitly from `nint`, and `ImTextureID.Invalid` is `0`. `ImFontAtlasRectId.Invalid` is `-1`. **Verified** (`Manual/Typedefs/ImTextureID.cs`; `ImFontAtlasRectId.cs`; the sample checks both).
- The dock structs are hand-mirrored explicit layouts for types that `imgui_internal.h` forward declares. The sample asserts the declared sizes 64, 312, and 36 and the `0.5f` default of `ImGuiDockRequest.DockSplitRatio`. It also loads a `[Docking][Data]` block with known values and reads every `ImGuiDockNodeSettings` field back out of the native `DockContext.NodesSettings` vector, which verifies the offsets of `ID`, `ParentNodeId`, `ParentWindowId`, `SelectedTabId`, `SplitAxis`, `Depth`, `Flags`, `Pos`, `Size`, and `SizeRef`. **Verified against the package** (`Manual/ImGuiCpp.cs`; `Generated/Structs/ImGuiContext.gen.cs`, `DockContext`; an out-of-process probe of `imgui.dll` 1.92.2 parsed an equivalent block and reported those values at those offsets; `samples/Docs/DocsImGui.cs`). The offsets of `ImGuiDockRequest` and `ImGuiDockPreviewData` remain **Unverified** (see the table below): no public API deterministically queues a request or creates a preview without interactive dragging.
- `ImGuiTextFilter(ImString defaultFilter = default)` copies at most 256 bytes of the filter text and calls `Build` only when the value is not null. A longer default filter is truncated. **Verified** (`Manual/StructExtensions/ImGuiTextFilter.cs`, `InputBufSize`, the constructor).
- `ImGuiOnceUponAFrame` is a class, not a struct, because the implicit `bool` operator advances the stored frame number. Use one shared instance per site. **Verified** (`Manual/Structs/ImGuiOnceUponAFrame.cs`, `_refFrame`; the sample sees `true` then `false` in one frame).
- `ImGui.Assert` throws `ImException` and is only a managed check. It does not call the native `IM_ASSERT`. **Verified** (`Manual/ImAssert.cs`, `Assert`; the sample catches the exception).
- `ImDrawListExtensions.AddCallback<T>` passes a pointer to the `in T` argument and `sizeof(T)` to the native draw command, and ImGui copies those bytes into a buffer owned by the draw list; the submitted `ImDrawCmd.UserCallbackData` points at that copy, not at the caller's object. **Verified against the package** (`Manual/Functions/ImDrawList.cs`, `AddCallback`; `Generated/Functions/ImDrawList.gen.cs`, the native remark on `userdata_size`; the copy was reproduced out of process against `imgui.dll` 1.92.2, and the sample asserts that the submitted callback command's `UserCallbackData` differs from the source address and holds the original 8 bytes after the source was mutated).
- The font atlas is created empty. `CreateContext` leaves `io.Fonts.Fonts` empty and `io.FontDefault` null; the first `NewFrame` that builds the atlas adds the default font as `Fonts[0]` and leaves `io.FontDefault` null, and it requires `ImGuiBackendFlags.RendererHasTextures`. Adding a default font by hand is unnecessary. **Verified against the package** (`Generated/Structs/ImGuiIO.gen.cs`, `Fonts`, `FontDefault`; an out-of-process probe of `imgui.dll` 1.92.2 reported a count of 0 after context creation, 1 after the first `NewFrame`, non-null `Fonts[0]`, and a null `io.FontDefault`; the sample asserts those values).
- A window submitted for the first time without a size has zero size during that frame, so it contributes no draw list even when it contains items; its size is computed at the end of the frame. Call `ImGui.SetNextWindowSize` to draw it on the first frame. **Verified against the package** (an out-of-process probe of `imgui.dll` 1.92.2 produced `CmdListsCount == 0` for a first-frame auto-sized window containing text and `1` on its next frame; the sample asserts the zero case before the sized window's `>= 1`).
- `Interop.CreateTrampoline` loads the `imgui` library at call time and requires native exports named `Platform_<FunctionName>_ManagedFunctionPointer` and `Get_<FunctionName>_InteropPointer`. A missing export throws `EntryPointNotFoundException`. **Verified** (`Manual/Interop.cs`, `CreateTrampoline`, `NativeLibrary.GetExport`).
- `VaList` packs an Amd64 System V header only on Linux, and every argument occupies a 64-bit slot. Strings are copied into the same buffer after the slots. Supported types are `char`, `int`, `uint`, `long`, `ulong`, `float`, `double`, and `string`; `VariadicArgument.Convert` throws `ArgumentException` for anything else. **Verified** (`Core/VaList.cs`, `VaListHeader`, `Pack`, `VariadicArgument.Convert`; the sample observes a size of 8 for one `int` on Windows).
- `GlfwBackend` requires that `io.BackendPlatformUserData` is zero, which means no other platform backend is installed. It throws `InvalidOperationException` otherwise. **Verified** (`PlatformBackends/GlfwBackend.cs`, the constructor guard).
- `GlfwBackend.NewFrame` sets `DisplaySize` from the current window size on every frame, so a caller-set `DisplaySize` is overwritten. It also sets `DeltaTime` to 1/60 on the first frame. **Verified** (`GlfwBackend.cs`, `NewFrame`).
- On Windows, `GlfwBackend` replaces the window procedure with `WindowsNative.WndProcDelegate` and restores the previous pointer in `Dispose`. A failure to read the previous procedure throws `InvalidOperationException`. **Verified** (`GlfwBackend.cs`, the constructor and `Dispose`).
- `GlfwBackend` copies the clipboard text into an internal `NativeList<byte>` because `Glfw.Clipboard` returns a managed string. ImGui receives a pointer to that cache. **Verified** (`GlfwBackend.cs`, `_cachedClipboardText`, `GetClipboardText`).
- `OpenGlBackend` creates its shader and buffers in the constructor, so a current OpenGL context is required before construction. It reads `GL_MAJOR_VERSION` and `GL_MINOR_VERSION` and enables clip-origin handling at version 4.50 or later, or when `GL_ARB_clip_control` is present. **Verified** (`RendererBackends/OpenGlBackend.cs`, the constructor). The source comment that the port assumes 4.1+ and does not support forward-compatible contexts is **Unverified**: exercising it needs live GL 3.3 and forward-compatible contexts, and the sample creates no GL device.
- `VulkanBackend` validates its `CreateInfo`: `DescriptorPoolSize` must be positive, `MinImageCount` at least 2, and `ImageCount` at least `MinImageCount`. Violations throw a plain `Exception` from the private `Assert`, not `ImException`. **Verified** (`RendererBackends/VulkanBackend.cs`, the constructor and the private `Assert`).
- `VulkanBackend.RenderDrawData` requires a recording `CommandBuffer` from the caller and does not begin or end the render pass. **Verified** (`VulkanBackend.cs`, `RenderDrawData(ImDrawDataPtr, CommandBuffer)` forwards to the pipeline overload; the render pass comes from `CreateInfo`).
- `ImGuiEx` generic enum helpers use `Unsafe.As<T, int>` and throw `ArgumentException` when the enum is not four bytes wide. **Verified** (`Brutal.ImGui.Extensions/ImGui.extensions.cs`, `CheckEnumIsIntSized`).
- `ImGuiEx.ColorPicker3` and `ColorEdit3` take `ref float4` and pass a `float3*` to the native call, applying the no-alpha flag. The `float4.W` component is not read. **Verified** (`ImGui.extensions.cs`, both methods and their remarks; the sample checks HSV conversion only).
- `ImGuiCompatibilityEx.SetWindowFontScale` throws `NotImplementedException`. The remaining shims forward to current APIs and are marked `[Obsolete(..., error: false)]`. **Verified** (`Compatibility/ImGui.Compatibility.Obsolete.cs`).
- `ImGuiFreeType` imports from `imgui_freetype`, which ships as `imgui_freetype.dll` for win-x64 in `Ahwoo.BRUTAL.ImGui.FreeType.Native@2026.10.3`. That DLL imports `freetype.dll`, which in turn imports `zlib.dll` and `png18.dll`; none of the three is shipped by an ImGui package, so calling any member raises `DllNotFoundException` unless those native assets are present. **Verified against the package** (generated `LibraryImport("imgui_freetype")`; restored native package layout; a load attempt fails with the missing-dependency error until the three DLLs are placed beside it).
- ImPlot keeps its own context. Create it with `ImPlot.CreateContext`, call `ImPlot.SetImGuiContext(imGuiContext)` so it can find the ImGui context, and destroy it before the ImGui context. **Verified** (`Brutal.ImPlot/Generated/Functions/ImPlot.gen.cs`, `CreateContext`, `SetImGuiContext`, `DestroyContext`; the sample asserts non-null creation and null after destruction).
- `ImPlot.Constants.IMPLOT_AUTO` is `-1`, and `IMPLOT_AUTO_COL` is the `float4(0, 0, 0, -1)` sentinel. **Verified** (`Brutal.ImPlot/Generated/Macros.gen.cs`, `IMPLOT_AUTO`; `Manual/Macros.manual.cs`, `IMPLOT_AUTO_COL`; the sample checks both).
- The span-based `PlotLine` overloads reinterpret each `float2` or `double2` as an x/y pair and pass a stride of `sizeof(float2)` or `sizeof(double2)`. The data therefore must be a tightly packed interleaved array. **Verified** (`Brutal.ImPlot/Manual/PlotLine.manual.cs`, both overloads).
- `ConsoleWindow.Print` only appends to a locked pending buffer; `SwapBuffers` moves pending messages into the ring buffer and is called first by `Draw`. Printing before the first `Draw` is therefore safe. **Verified** (`Brutal.ImGui.Abstractions/ConsoleWindow/ConsoleWindow.cs`, `AddPendingMessage`, `SwapBuffers`, `Draw`; the sample prints and swaps without a frame).
- The pending text buffer is 1 MiB per buffer and overflow only trips a `Debug.Assert` before the write is skipped. **Verified** (`ConsoleWindow.cs`, `PENDING_TEXT_BUFFER_SIZE`, `AddPendingMessage`).
- `ConsoleWindow.ClearConsole` marks the next `SwapBuffers` to reset the ring buffer, so the clear is deferred until the next swap. **Verified** (`ConsoleWindow.cs`, `ClearConsole`, `SwapBuffers`; the sample observes position 0 only after the second swap).
- `TerminalInterface` lowercases command names in `TerminalActionAttribute` and in the parser. It splits one input string on `;` outside quotes, splits a command at the first whitespace, and splits arguments with `System.CommandLine` unless the command uses `ArgParseMode.Unparsed`. **Verified** (`ConsoleWindow/Terminal/TerminalCallbackAttribute.cs`, `CommandName`; `Terminal/TerminalParser.cs`, `SplitToCommands`, `SplitCommand`, `SplitToArgs`; the sample exercises all three).
- `TerminalInterface.Execute` returns `false` only when a command throws `TerminalInterfaceException`, and it then raises `OnOutput` with `TerminalInterfaceOutputType.Error`. An unknown command name is logged through the static `Log` category and still returns `true`. **Verified** (`TerminalInterface.cs`, `Execute`, `ProcessCommand`, `OutputProcessCommandError`; the sample asserts all three outcomes).
- `TerminalInterface.RegisterObject` registers every method carrying `TerminalActionAttribute`, public or private, static or instance, and throws `TerminalInterfaceException` for a signature that no `Action` delegate can represent. `UnregisterObject` drops every command registered from that object. **Verified** (`TerminalInterface.cs`, `GetMethodInfos`, `RegisterObject`, `UnregisterObject`; the sample registers private instance methods on a helper class and unregisters them).
- `ImGuiUtils` members call ImGui widgets and therefore must run inside a frame. `TextShadow` returns early for an empty `ImString`. **Verified** (`Brutal.ImGui.Abstractions/ImGuiUtils.cs`, `TextShadow`, `SetLastFocusOnAppearing`).
- The sample cannot exercise `GlfwBackend`, `OpenGlBackend`, `VulkanBackend`, or `ImGuiFreeType`: they need a window, a graphics device, or the FreeType native dependency chain. Their entries above are verified from source, not from this run. **Verified** (`samples/Docs/DocsImGui.cs` pins only the core, Abstractions, and ImPlot packages).

## Unverified items

| Item | Status |
| --- | --- |
| Dock struct field offsets match native `offsetof` (sizes were asserted). | **Partially blocked.** `ImGuiDockNodeSettings` offsets are sample-verified through native `[Docking][Data]` parsing (fields at 0, 4, 8, 12, 16, 17, 20, 24, 28, and 32 all read back the parsed values). `ImGuiDockRequest` and `ImGuiDockPreviewData` offsets remain unverified: no public API deterministically queues a dock request or creates a preview without interactive dragging, and `imgui.dll` exports no `offsetof` probe. |
| `OpenGlBackend` assumes GL 4.1+ and no forward-compatible profile. | **Blocked.** Needs live GL 3.3 and forward-compatible contexts; the sample creates no GL device. |
| `GlfwBackend` Vulkan multi-viewport path. | **Blocked.** Needs a GLFW Vulkan window and a Vulkan device plus a swapchain. |
| FreeType loader behavior, allocator overrides, and flag editor. | **Blocked.** `Ahwoo.BRUTAL.ImGui.FreeType.Native@2026.10.3` ships only `imgui_freetype.dll`, which imports `freetype.dll`; that file (and its own `zlib.dll`/`png18.dll` dependencies) is not in any ImGui package, so the loader cannot be loaded from the documented pins. |
| OpenGL and Vulkan backend rendering. | **Blocked.** Needs a matching GPU device and a swapchain/render pass. |

## Verification map

| Claim group | Evidence |
| --- | --- |
| Context creation/destruction, the font atlas count across creation and the first frame, auto-sized first-frame draw lists, headless frames, draw data, `AddCallback` user-data copying, `ImString`/`ImInputString`/`ArenaStringBuilder`, `ImVector<T>` including allocation without a context, `ImColor8`, filters, dock layout sizes and `ImGuiDockNodeSettings` offsets, va_list packing, console, terminal, compatibility shims, and ImPlot drawing. | **Sample checks grounded in native behavior** (`samples/Docs/DocsImGui.cs`, 122 check sites; the native behaviors were reproduced out of process against `imgui.dll` 1.92.2). |
| GLFW platform backend, OpenGL and Vulkan renderer backends, FreeType loader behavior, multi-viewport paths, and GPU rendering. | **Source-read only** or not run; the residual items and their blockers are listed above. |
| P/Invoke entry-point names. | **Source-read.** ImGui has no explicit native names, so `docs/PINVOKE_NAMES.md` records 0 independently validated names. |

## Naming coverage

| Bucket | Count | Basis |
| --- | ---: | --- |
| Validated against a native name | 0 | No ImGui `[LibraryImport]` has an explicit `EntryPoint` or independent native-name field. |
| Matched by a rule only | 3,857 | Generated symbols accepted by `check_names.py`. |
| Exempt, other | 6 | Generated inline-array type names. |
| **Denominator** | **3,863** | Generated source symbols. |

None of the 3,857 rule-matched symbols has independent native-name validation. The 6 exempt symbols are generated inline-array type names.
## Minimal example

```csharp
var io = ImGui.GetIO();
io.IniFilename = null; // Do not write imgui.ini.
// Claim a texture-capable renderer so ImGui builds the font atlas during the frame.
io.BackendFlags |= ImGuiBackendFlags.RendererHasTextures;

ImGui.NewFrame();
// Recycled once per frame: interpolated ImString values live in this arena.
ImString.SharedStorage.Reset();
// An auto-sized window has zero size on its first frame, so give it one.
ImGui.SetNextWindowSize(new float2(300f, 120f), ImGuiCond.Always);
if (ImGui.Begin("DocsImGui"u8))
{
    ImGui.Text("headless frame"u8);
}
ImGui.End();
ImGui.Render();

var drawData = ImGui.GetDrawData();
Console.WriteLine($"{drawData.CmdListsCount} lists, {drawData.TotalVtxCount} vertices");
```

The full sample also allocates and frees an `ImVector` before the context, fills an arena, asserts the first-frame font count and the auto-sized window's empty first frame, exercises `AddCallback` user-data copying and the `ImGuiDockNodeSettings` offsets, sets `DisplaySize` and `DeltaTime`, checks the draw data fields, adds an ImPlot frame, and destroys the context: [`samples/Docs/DocsImGui.cs`](../../samples/Docs/DocsImGui.cs). The snippet above is the sized baseline frame from that sample.

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The managed wrappers behave the same on macOS and Linux as on the observed Windows run. Only `GlfwBackend` and `Interop` branch on the operating system; the core wrappers call the same native entry points. | `GlfwBackend.cs` checks `OperatingSystem.IsWindows()` and `IsMacOS()`; `VaList` branches on `Platform.IsLinux`. Only Windows was run. | medium |
| The sample's vertex-count inequality holds for any font atlas, even though the exact counts differ. | The sample asserts `withPlot.TotalVtxCount > baselineVertices`; plot geometry adds vertices beyond the text window's background and text, so the inequality does not depend on the atlas. | medium |
