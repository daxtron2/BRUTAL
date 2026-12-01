# RenderDoc ImGui window

**Subsystem:** `renderdoc-imgui`
**Libraries:** `Brutal.RenderDoc.ImGui` (`Brutal.RenderDocApi`)
**Sample:** [`samples/Docs/DocsRenderDocImGui.cs`](../../samples/Docs/DocsRenderDocImGui.cs) pinned to `Ahwoo.BRUTAL.RenderDoc.ImGui@2026.10.3`

**Verification scope:** both (source and `Ahwoo.BRUTAL.RenderDoc.ImGui@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.RenderDoc.ImGui@2026.10.3`: None found.

## Purpose

`Brutal.RenderDoc.ImGui` adds one Dear ImGui window that controls `Brutal.RenderDoc` from inside the running application. The package contains a single public type, `RenderDocWindow`, in namespace `Brutal.RenderDocApi`. **Verified** (`Brutal.RenderDoc.ImGui/RenderDocWindow.cs`, `RenderDocWindow`; the pinned package exports exactly one type, asserted by `samples/Docs/DocsRenderDocImGui.cs`).

The window shows the RenderDoc load state in its title and exposes one load or unload button. When the API is loaded it also draws the capture options and lists the captures. It adds a `View` > `RenderDoc` item to the main menu bar that toggles the window. **Verified** (`RenderDocWindow.cs`, `DrawWindow`, `DrawWindowContent`, `DrawMenuBar`; the sample sets `Visible`, draws frames through `OnImGui`, and finds the window by its state title).

The package depends on `Ahwoo.BRUTAL.RenderDoc` and `Ahwoo.BRUTAL.ImGui`, and it contains no native code. **Verified** (`Ahwoo.BRUTAL.RenderDoc.ImGui@2026.10.3` nuspec dependency group for `net10.0`; `Brutal.RenderDoc.ImGui/` holds one source file, one `GlobalUsings.cs`, and licence notices).

A `RenderDocWindow` can be constructed with neither RenderDoc nor the imgui native library loaded. Construction allocates one managed `ImInputString` and touches no native entry point. **Verified** (`RenderDocWindow.cs`, `Instance` and `CaptureFilePathTemplate` initializers, `Brutal.ImGui/ImString/ImInputString.cs`, `ImInputString(int, ReadOnlySpan<byte>)` allocates a byte array; `samples/Docs/DocsRenderDocImGui.cs` constructs instances and asserts `RenderDoc.ApiLoaded` stays false).

The checkout has no project files, so this page documents the single source file. Runtime results quoted here come from the sample, which runs against the pinned package. **Verified** (the repository root holds no `.sln`, `.csproj`, `.props` or `.targets` file; `dotnet run samples/Docs/DocsRenderDocImGui.cs` exits 0 with 41 passing assertions on a machine without RenderDoc).

The sample exercises the not-loaded and failed-load drawing paths. It does not exercise the available block, the capture options, the capture list, or the replay-UI calls. **Verified** (`samples/Docs/DocsRenderDocImGui.cs`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `RenderDocWindow` | `Brutal.RenderDocApi` | Non-sealed class that draws the RenderDoc window, the menu item, and one load or unload button. | **Verified** (`RenderDocWindow.cs`, `RenderDocWindow`, `OnImGui`; package surface asserted by the sample) |

The public surface is one static field, `Instance`, one instance field, `Visible`, and one method, `OnImGui`. It declares no public property, event, nested type or additional constructor. **Verified** (`RenderDocWindow.cs`; `samples/Docs/DocsRenderDocImGui.cs` asserts the reflection surface).

## Lifecycle

1. Use `RenderDocWindow.Instance`, or create a new `RenderDocWindow` with `new()`. The constructor is implicit and empty. `Instance` is created when the type initializer runs. **Verified** (`RenderDocWindow.cs`, `public static readonly RenderDocWindow Instance = new();`; the sample constructs two instances and shows they differ from `Instance`).
2. Leave `Visible` at its default `false` if the window should stay closed. The menu bar is still drawn on every frame. **Verified** (`RenderDocWindow.cs`, `Visible`, `DrawMenuBar`; the sample draws a hidden frame and gets 32 menu-bar vertices with no `RenderDoc` window in the context).
3. Call `OnImGui()` once per frame between `ImGui.NewFrame` and `ImGui.Render`. It runs `OnUpdate`, `DrawMenuBar`, then `DrawWindow`. **Verified** (`RenderDocWindow.cs`, `OnImGui`; the sample calls it inside headless frames).
4. `OnUpdate` increments a private frame counter. It returns immediately when `RenderDoc.IsAvailable` is false. Otherwise it clears a pending trigger index once `RenderDoc.NumCaptures` grows past it and logs `TriggerCapture finished`. **Verified** (`RenderDocWindow.cs`, `OnUpdate`, `frameCount`, `triggerCaptureIndex`).
5. `DrawMenuBar` builds the main menu bar with `View` > `RenderDoc`. The item is selected while `Visible` is true, and activating it flips `Visible`. **Verified** (`RenderDocWindow.cs`, `DrawMenuBar`, `ImGui.MenuItem(..., selected: Visible)`).
6. `DrawWindow` returns when `Visible` is false. Otherwise it builds the title from `RenderDoc.State`, calls `ImGui.Begin` with `ref Visible`, and draws the content when `Begin` returns true. The window name ends with the `###RenderDoc` ID suffix. **Verified** (`RenderDocWindow.cs`, `DrawWindow`, `$"RenderDoc {status}###RenderDoc"`).
7. `DrawWindowContent` draws a `Help` link in the top right, then the available-content block when `RenderDoc.IsAvailable`, then the load or unload button. The button is drawn last because its label depends on `RenderDoc.ApiLoaded`. **Verified** (`RenderDocWindow.cs`, `DrawWindowContent`).
8. The load path calls `RenderDoc.LoadApi()` and logs the result. The unload path calls `RenderDoc.RemoveHooks()` and logs the result. **Verified** (`RenderDocWindow.cs`, `LoadApi`, `UnloadApi`, `Log.Info`).
9. The available-content block draws the overlay enable checkbox and overlay flag list, an open or focus button, a `More` tree, a capture options tree, and a captures table with a `TriggerCapture` button. **Verified** (`RenderDocWindow.cs`, `DrawWindowContentWhenAvailable`).
10. The open or focus button checks `RenderDoc.IsTargetControlConnected` and calls `ShowReplayUI` when connected, otherwise `LaunchReplayUI(true, null)`. **Verified** (`RenderDocWindow.cs`, `OpenUI`).
11. `TriggerCapture` calls `RenderDoc.TriggerCapture()`, stores the current capture count, and logs the request. The stored index is what `OnUpdate` later resolves. **Verified** (`RenderDocWindow.cs`, `triggerCaptureIndex = RenderDoc.NumCaptures`).
12. There is no disposal path in the type. Closing the window only clears `Visible`, and the type holds no ImGui handle or disposable resource. The unload button detaches the RenderDoc API. **Verified** (`RenderDocWindow.cs`, `Visible` is the only close path, `UnloadApi` calls `RemoveHooks`).

### Drawing the available block

The overlay checkbox uses `Unsafe.As<OverlayBits, int>` on a local copy and writes the whole `OverlayBits` value back when it changes. The flag list enumerates `Enum.GetValues<OverlayBits>()`, skips the zero value and `OverlayBits.All`, and shows one checkbox per flag. **Verified** (`RenderDocWindow.cs`, `DrawWindowContentWhenAvailable`, `EnumFlagField`, `EnumFlagFieldRow`).

The capture options tree reflects over the public properties of `RenderDoc.CaptureOptions` and draws a checkbox for `bool`, an `InputFloat` for `float`, and an `InputInt` for `uint`. The path template is edited through a static `ImInputString(256)`. **Verified** (`RenderDocWindow.cs`, the `Capture options` block; `static readonly ImInputString CaptureFilePathTemplate = new(256);`).

The captures table reads `RenderDoc.NumCaptures` on every frame and calls `RenderDoc.TryGetCapture(i, out path, out time)` per row. It shows `N/A` for both the time and file cells when the lookup fails, and shows the file name through `Utf8.Path.GetFileName`. **Verified** (`RenderDocWindow.cs`, the captures table block).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [renderdoc](renderdoc.md) | Every control and status value comes from `RenderDoc`. The window reads `State`, `IsAvailable`, `ApiLoaded`, `Version`, `OverlayBits`, `NumCaptures`, `CaptureFilePathTemplate`, `IsTargetControlConnected`, and `CaptureOptions`. It calls `LoadApi`, `RemoveHooks`, `ShowReplayUI`, `LaunchReplayUI`, `SetActiveWindow`, `UnloadCrashHandler`, `TriggerCapture`, and `TryGetCapture`. See [Brutal.RenderDoc API](../api/renderdoc.md). | **Verified** (`RenderDocWindow.cs`, all listed members) |
| Uses [imgui](imgui.md) | The type draws with `ImGui.BeginMainMenuBar`, `BeginMenu`, `MenuItem`, `Begin`, `End`, `Checkbox`, `CheckboxFlags`, `Button`, `TreeNode`, `TreePop`, `InputFloat`, `InputInt`, `InputText`, `BeginTable`, `TextLinkOpenURL`, and the cursor helpers. See [Dear ImGui bindings](../api/imgui.md). | **Verified** (`RenderDocWindow.cs`, `DrawMenuBar`, `DrawWindowContent`; the sample produces draw data from headless frames) |
| Uses [strings](strings.md) | `ImInputString` holds the path template, `ImString` labels are UTF-8 literals, and `Utf8.Path.GetFileName` shortens a capture path. | **Verified** (`RenderDocWindow.cs`, `CaptureFilePathTemplate`, `Utf8.Path.GetFileName`, `"Help"u8`; `Brutal.ImGui/ImString/ImInputString.cs`) |
| Uses [logging](logging.md) | Load, unload, open, and trigger results are logged with `Log.Info` on the `RenderDoc` category shared with `Brutal.RenderDoc`. | **Verified** (`RenderDocWindow.cs`, `Log.Info`; `Brutal.RenderDoc/Manual/Logger.cs`, `Logger.Log`) |

## Related pages

- [RenderDoc capture control](renderdoc.md) and [Brutal.RenderDoc API](../api/renderdoc.md)
- [Dear ImGui bindings](imgui.md) and [Brutal.ImGui API](../api/imgui.md)
- [Brutal.RenderDoc.ImGui API](../api/renderdoc-imgui.md)

## Constraints and gotchas

- `OnImGui` must run inside an ImGui frame. Calling it with no context crashes the process inside the native imgui library with access violation `0xC0000005`. **Verified** (`samples/Docs/DocsRenderDocImGui.cs` never calls it outside `NewFrame`/`Render`; a local probe run that called it without a context exited 5 at `ImGui.BeginMainMenuBar`).
- Construction does not load RenderDoc or imgui. A window object therefore exists in processes that have neither library. **Verified** (`RenderDocWindow.cs`, the `Instance` and `CaptureFilePathTemplate` initializers; `Brutal.ImGui/ImString/ImInputString.cs` is managed; `samples/Docs/DocsRenderDocImGui.cs` constructs instances before any native call and asserts `RenderDoc.ApiLoaded` stays false).
- `Instance` and a `new RenderDocWindow()` are different windows with separate `Visible` flags. Assigning one does not affect the other. **Verified** (`samples/Docs/DocsRenderDocImGui.cs`, `Visible` is per instance).
- The first visible frame draws an auto-sized window whose size is not settled. The sample measures the second visible frame. **Verified** (`samples/Docs/DocsRenderDocImGui.cs`, the warm-up frame; draw data shows 32 vertices on the first frame and 178 on the second).
- The window title includes the state and, when loaded, the API version plus `(connected)` for an attached target. **Verified** (`RenderDocWindow.cs`, the `status` switch; the sample finds `RenderDoc (not loaded)###RenderDoc` and `RenderDoc (loading failed)###RenderDoc`).
- A failed `LoadApi` is final for the process, and the window then shows `(loading failed)` with the action button labelled `Unload RenderDoc`. The label follows `ApiLoaded`, which stays true after a failed load. **Verified** (`RenderDocWindow.cs`, the label expression `RenderDoc.ApiLoaded ? "Unload RenderDoc" : "Load RenderDoc"`; `samples/Docs/DocsRenderDocImGui.cs` reaches the failed-load state and finds the `(loading failed)` window).
- The load or unload button is the last widget drawn in the window content. **Verified** (`RenderDocWindow.cs`, `DrawWindowContent`).
- The source comment says loading late may still capture incorrectly and unloading is not guaranteed to detach. The code does not enforce or measure either statement. **Unverified** (`RenderDocWindow.cs`, the comment above the load button, and the linked RenderDoc API documentation).
- The `uint` capture options are converted to `int` for `InputInt`, and the `int` is passed back to `SetValue`. The source marks the path with a `TODO actually uint...` comment. **Verified** (`RenderDocWindow.cs`, the `uint` branch of the capture options loop).
- The `uint` capture option path is incomplete according to its source comment, and no sample edits a capture option. **Unverified** (`RenderDocWindow.cs`, `TODO actually uint...`).
- `OpenUI` calls `ShowReplayUI` when `RenderDoc.IsTargetControlConnected` is true, and otherwise calls `LaunchReplayUI(true, null)`. **Verified** (`RenderDocWindow.cs`, `OpenUI`).
- The window draws no capture progress indicator. After `TriggerCapture`, the only feedback is the log line written when `NumCaptures` grows. **Verified** (`RenderDocWindow.cs`, `OnUpdate`, `triggerCaptureIndex`).

## Minimal example

```csharp
// An ImGui context with a font atlas exists.
var window = new RenderDocWindow();
window.Visible = true;

ImGui.NewFrame();
// Recycled once per frame: interpolated ImString values live in this arena.
ImString.SharedStorage.Reset();
window.OnImGui();
ImGui.Render();

var drawData = ImGui.GetDrawData();
Check(drawData.Valid, "OnImGui produced valid draw data");
Check(!ImGui.Internal.FindWindowByName("RenderDoc (not loaded)###RenderDoc"u8).IsNull(), "the window exists");
```

[Full sample](../../samples/Docs/DocsRenderDocImGui.cs). It creates no native device and starts no capture.

## Inferences

None.
