# RenderDoc capture control

**Subsystem:** `renderdoc`
**Libraries:** `Brutal.RenderDoc` (`Brutal.RenderDocApi`)
**Sample:** [`samples/Docs/DocsRenderDoc.cs`](../../samples/Docs/DocsRenderDoc.cs) pinned to `Ahwoo.Brutal.RenderDoc@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.RenderDoc@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.RenderDoc@2026.10.3`: None found.

## Purpose

`Brutal.RenderDoc` binds RenderDoc's in-application API. The API is not a managed library. It is a native library that the process loads at runtime, and the entry point `RENDERDOC_GetAPI` returns a struct of 27 C function pointers. **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `RenderDoc.TryLoadApi`, `Brutal.RenderDoc/Generated/Structs/RenderDocApi.gen.cs`, `RenderDocApi`).

The generated layer turns that struct into static methods on `RenderDoc`. The hand-written layer adds loading, state tracking, API version comparison, overlay and capture-option helpers, and a capture lookup that returns a managed path. **Verified** (`Brutal.RenderDoc/Generated/RenderDoc.gen.cs`, `Brutal.RenderDoc/Generated/CaptureOptions.gen.cs`, `Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `Brutal.RenderDoc/Manual/Logger.cs`).

The library is optional at runtime. A missing native library or a missing export makes `LoadApi` return false and leaves the API unavailable, so the same build runs with and without RenderDoc installed. **Verified** (`RenderDoc.TryLoadApi`, `RenderDoc.LoadApi`, `samples/Docs/DocsRenderDoc.cs` prints `LoadApi=False ApiLoaded=True IsAvailable=False State=LoadFail Version=-1.-1.-1` on a machine without RenderDoc).

The library does not touch a graphics API. The capture entry points take `nint` device and window handles, and the caller supplies the handles of its own device and window. **Verified** (`Brutal.RenderDoc/Manual/Typedefs.manual.cs`, `DevicePointer` and `WindowHandle` are `nint`, `Brutal.RenderDoc/Generated/RenderDoc.gen.cs`, `StartFrameCapture(DevicePointer, WindowHandle)`).

The sample builds and runs against `Ahwoo.Brutal.RenderDoc@2026.10.3`. Runtime results quoted in this page are verified against that package. **Verified** (`dotnet build samples/Docs/DocsRenderDoc.cs` and `dotnet run samples/Docs/DocsRenderDoc.cs`, exit 0, 47 assertion lines printed). Type-level claims come from this checkout, which has no project files. **Verified** (repository root contains no `.sln`, `.csproj` or `Directory.*` files).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `RenderDoc` | `Brutal.RenderDocApi` | Static controller: load, unload, version, options, overlay, capture, and capture listing. | **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `RenderDoc`, `Brutal.RenderDoc/Generated/RenderDoc.gen.cs`, `RenderDoc`) |
| `RenderDoc.InitOptions` | `Brutal.RenderDocApi` | Load configuration: minimum version, search paths, overlay switch, command-line gate. | **Verified** (`RenderDoc.manual.cs`, `RenderDoc.InitOptions`) |
| `RenderDoc.ControllerState` | `Brutal.RenderDocApi` | Three-state summary derived from `ApiLoaded` and `IsAvailable`. | **Verified** (`RenderDoc.manual.cs`, `RenderDoc.State`) |
| `RenderDoc.CaptureOptions` | `Brutal.RenderDocApi` | Typed get and set properties for the 14 capture options. | **Verified** (`Generated/CaptureOptions.gen.cs`, `RenderDoc.CaptureOptions`) |
| `ApiVersion` | `Brutal.RenderDocApi` | Record struct with packed comparison, operators, and UTF-8/UTF-16 formatting. | **Verified** (`RenderDoc.manual.cs`, `ApiVersion`) |
| `ApiVersionAttribute` | `Brutal.RenderDocApi` | Metadata that records the minimum API version of a member. | **Verified** (`RenderDoc.manual.cs`, `ApiVersionAttribute`) |
| `Logger` | `Brutal.RenderDocApi` | Static `LogCategory` named `RenderDoc`. | **Verified** (`Brutal.RenderDoc/Manual/Logger.cs`, `Logger.Log`) |
| `RenderDocApi` | `Brutal.RenderDocApi` | Generated explicit-layout struct of native function pointers, size 216. | **Verified** (`Generated/Structs/RenderDocApi.gen.cs`, `RenderDocApi`) |
| `ApiVersions`, `CaptureOption`, `InputButton`, `OverlayBits` | `Brutal.RenderDocApi` | Generated native enums. | **Verified** (`Generated/Enums/*.gen.cs`) |

## Lifecycle

1. Choose whether to load at startup. `new RenderDoc.InitOptions(args)` sets its internal load switch to true only when an argument equals `--RenderDoc` with `OrdinalIgnoreCase` comparison. The parameterless `InitOptions` constructor leaves the switch on. **Verified** (`RenderDoc.manual.cs`, `RenderDoc.InitOptions(string[])`, `samples/Docs/DocsRenderDoc.cs` asserts `Initialize returns false when the command line lacks --RenderDoc` and `the command-line gate does not attempt a load`).
2. Call `RenderDoc.Initialize(options)` or `RenderDoc.LoadApi(...)`. `Initialize` returns false without loading when the command-line gate is off. **Verified** (`RenderDoc.manual.cs`, `RenderDoc.Initialize(InitOptions)`, `samples/Docs/DocsRenderDoc.cs`).
3. `LoadApi` sets `ApiLoaded` before it tries anything. It then scans every module of the current process for a file matching `(lib)?renderdoc(\.dll|\.so|\.dylib)(\.\d+)?`, skipping paths that contain `Brutal`, and tries each match. When no module matches, it tries the custom search paths, or `DefaultSearchPaths` when the custom span is empty. **Verified** (`RenderDoc.manual.cs`, `RenderDoc.LoadApi`, `RenderDoc.TryLoadApi(ReadOnlySpan<string>, ...)`, `RenderDoc.DefaultSearchPaths`).
4. Each candidate goes through `NativeLibrary.TryLoad` and `NativeLibrary.TryGetExport(libHandle, "RENDERDOC_GetAPI", ...)`. The export is called as `int RENDERDOC_GetAPI(ApiVersions, RenderDocApi**)`, and a return value of zero means failure. **Verified** (`RenderDoc.manual.cs`, `RenderDoc.TryLoadApi(string, ...)`).
5. On success, `GetApiVersion` fills `Version` and the state becomes `LoadSuccess`. On failure, `Version` is set to `-1.-1.-1`, a debug message is logged, and the state becomes `LoadFail`. **Verified** (`RenderDoc.manual.cs`, `LoadApi`, `ApiVersion UnknownVersion`, `State`, `samples/Docs/DocsRenderDoc.cs` asserts `Version stays -1.-1.-1 after a failed load` and `State is LoadFail after a failed load`).
6. Configure the overlay after a successful load. `InitOptions.ShowOverlay = false` clears the `Enabled` bit with `OverlayBits &= ~OverlayBits.Enabled`. **Verified** (`RenderDoc.manual.cs`, `RenderDoc.Initialize`, `Generated/RenderDoc.gen.cs`, `OverlayBits` property, `Generated/Enums/OverlayBits.gen.cs`, `Enabled`).
7. Set capture options through `RenderDoc.CaptureOptions` or the overloads `SetCaptureOption(CaptureOption, uint)`, `SetCaptureOption(CaptureOption, float)`, and `SetCaptureOption(CaptureOption, bool)`. The bool overload writes 1 or 0 through the 32-bit setter, and `GetCaptureOptionBool` reads the 32-bit getter and compares it to zero. **Verified** (`RenderDoc.manual.cs`, `GetCaptureOptionBool`, `SetCaptureOption(CaptureOption, bool)`, `Generated/RenderDoc.gen.cs`, `SetCaptureOption(CaptureOption, uint)`).
8. Start a capture. `TriggerCapture` requests one capture from the RenderDoc UI, while `StartFrameCapture(device, window)` and `EndFrameCapture(device, window)` bound an explicit frame range. `EndFrameCapture` returns `uint`, and `DiscardFrameCapture` discards an in-progress frame without writing a file. **Verified** (`Generated/RenderDoc.gen.cs`, `TriggerCapture`, `StartFrameCapture`, `EndFrameCapture`, `DiscardFrameCapture`).
9. Set the output path template with `SetCaptureFilePathTemplate` or the `CaptureFilePathTemplate` property. Both take and return UTF-8 bytes, because `String8In` is `ReadOnlySpan<byte>` and `String8Return` is `ReadOnlySpan<byte>`. **Verified** (`Generated/RenderDoc.gen.cs`, `SetCaptureFilePathTemplate`, `CaptureFilePathTemplate`, `Manual/Typedefs.manual.cs`).
10. Read the capture list. `NumCaptures` counts entries, `GetCapture` fills a caller buffer and reports the required length and a timestamp, and `TryGetCapture` wraps both calls, trims the null terminator, and converts the timestamp from Unix seconds. **Verified** (`Generated/RenderDoc.gen.cs`, `NumCaptures`, `GetCapture`, `Manual/RenderDoc.manual.cs`, `TryGetCapture`).
11. Remove the hooks with `RemoveHooks`. The method calls the native hook removal only when an API is loaded, then resets `ApiLoaded` to false, clears the pointer, and resets `Version` to `-1.-1.-1`. **Verified** (`Manual/RenderDoc.manual.cs`, `RemoveHooks`).

### Loading behaviour

`LoadApi` is one-shot per process. The first call sets `ApiLoaded`, and every later call returns `IsAvailable` without retrying, so a failed load cannot be repaired by a second call. **Verified** (`Manual/RenderDoc.manual.cs`, `LoadApi` early return, `samples/Docs/DocsRenderDoc.cs` asserts `the failed state persists because ApiLoaded stays true` and `Initialize returns false and does not retry after a failed load`).

The default search path list has exactly one entry, `C:\Program Files\RenderDoc\renderdoc.dll`. The relative `renderdoc.dll` entry is commented out. Every `InitOptions` created by the parameterless constructor shares the same static array, so writing to `SearchPaths` of one instance changes the default seen by later instances. **Verified** (`Manual/RenderDoc.manual.cs`, `DefaultSearchPaths`, `InitOptions.SearchPaths = DefaultSearchPaths`, `samples/Docs/DocsRenderDoc.cs` asserts `every default InitOptions shares one search path array`).

### API version checks

`ApiVersion` stores `Major`, `Minor`, and `Patch` and compares them through one packed integer, `Major * 10000 + Minor * 100 + Patch`. The operators `<`, `>`, `<=`, and `>=` use the packed value, and `CompareTo` does the same. **Verified** (`Manual/RenderDoc.manual.cs`, `ApiVersion`, `ApiVersion.CompareTo`, the four operators, `samples/Docs/DocsRenderDoc.cs` prints `packed collision: 1.0.100 vs 1.1.0 CompareTo=0 equal=False`).

The packed form collides across the minor and patch fields. `1.0.100` and `1.1.0` both pack to 10100, so `CompareTo` returns zero and both `<=` and `>=` are true, while `==` and `!=` use the record fields and report the versions as different. **Verified** (`Manual/RenderDoc.manual.cs`, `readonly int _packed`, record equality, `samples/Docs/DocsRenderDoc.cs` asserts `the packed form collides across minor and patch`, `field equality rejects the packed collision`, and `both ordering operators accept the packed collision`).

Every member in the generated `RenderDoc.gen.cs` carries `[ApiVersion(major, minor, patch)]`. Only the members newer than 1.0 enforce it, and they do so with a hand-written call to `EnsureApiVersion`. `EnsureApiVersion` throws `NotSupportedException` when `Version` is lower than the requested version and `VersionCheckEnabled` is true. **Verified** (`Generated/RenderDoc.gen.cs`, `[ApiVersion]` on every member of that file, `EnsureApiVersion(1, 1)` in `TriggerMultiFrameCapture`, `EnsureApiVersion(1, 2)` in `SetCaptureFileComments`, `EnsureApiVersion(1, 4)` in `DiscardFrameCapture`, `EnsureApiVersion(1, 5)` in `ShowReplayUI`, `EnsureApiVersion(1, 6)` in `SetCaptureTitle`, `Manual/RenderDoc.manual.cs`, `EnsureApiVersion`).

`LoadApi` passes its `minimumRequired` value to the native entry point, and the native side may return a higher version. The requested minimum is not stored, so a caller cannot query it later. **Verified** (`Manual/RenderDoc.manual.cs`, `TryLoadApi`, which forwards `minimumRequired`, and `LoadApi`, which reads the returned version with `GetApiVersion`).

### Path templates

The template is a UTF-8 string owned by RenderDoc. `CaptureFilePathTemplate` wraps the native pointer with `Utf8.GetNullTerminatedSpan`, so the returned span is a view over native memory and is not copied. **Verified** (`Generated/RenderDoc.gen.cs`, `CaptureFilePathTemplate`, `Brutal.Strings/Unicode/Utf8.cs`, `GetNullTerminatedSpan` returns `MemoryMarshal.CreateReadOnlySpanFromNullTerminated`).

`GetCapture` reports a `pathlength` that includes the null terminator, and `TryGetCapture` allocates `pathlength - 1` bytes for the second call. The timestamp is a Unix timestamp in seconds and is converted with `DateTimeOffset.FromUnixTimeSeconds(...).DateTime`. **Verified** (`Manual/RenderDoc.manual.cs`, `TryGetCapture`).

### Logging

`Logger.Log` is a `LogCategory` created by `LogCategory.Make("RenderDoc")`. It is created when the `Logger` type is first touched and is shared with every other `LogCategory.Make("RenderDoc")` call. **Verified** (`Manual/Logger.cs`, `Logger.Log`, `samples/Docs/DocsRenderDoc.cs` asserts `Logger.Log is the shared category instance`).

The controller writes to that category at three points: `Trace` when a candidate library exposes the export, `Debug` when the API loads or when the search fails, and `Error` when `RENDERDOC_GetAPI` returns zero. **Verified** (`Manual/RenderDoc.manual.cs`, `TryLoadApi` and `LoadApi`, `samples/Docs/DocsRenderDoc.cs` prints `log [RenderDoc] Debug: RenderDoc: couldn't load API`).

Logging is opt-in through `Brutal.Logging`. `LogSystem.IsEnabled` is false by default, so the controller's messages are dropped until the application initializes logging. The sample initializes `LogSystem` before the load attempt to capture the message. **Verified** (`Brutal.Logging/LogSystem.cs`, `IsEnabled = false`, `LogCategory.Log` early return, `samples/Docs/DocsRenderDoc.cs` asserts `the RenderDoc category is enabled after Initialize` and `a failed load logs the failure`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `logging` | The library creates the `RenderDoc` category and logs load results through it. See [logging](logging.md). | **Verified** (`Manual/Logger.cs`, `LogCategory.Make("RenderDoc")`, `Manual/RenderDoc.manual.cs`, `Log.Trace`, `Log.Debug`, `Log.Error`) |
| Uses `strings` | UTF-8 path and comment parameters are `ReadOnlySpan<byte>`, and the path template getter uses `Utf8.GetNullTerminatedSpan`. `TryGetCapture` builds a `String8` from the filled buffer. See [strings](strings.md). | **Verified** (`Manual/Typedefs.manual.cs`, `String8In`, `String8Out`, `String8Return`, `Manual/RenderDoc.manual.cs`, `TryGetCapture`, `new String8(pathSpan)`, `Brutal.Strings/Unicode/Utf8.cs`, `GetNullTerminatedSpan`) |
| Uses `numerics` | `GlobalUsings.cs` imports `Brutal.Numerics`, and no file in the library names a type from it. | **Verified** (`Brutal.RenderDoc/GlobalUsings.cs`, `global using Brutal.Numerics;`, absence of `float2`, `float3`, `float4x4` in `Manual/` and `Generated/`) |
| Used by a renderer | The capture entry points take the caller's device and window handles as `nint`, plus one `bool` for the replay-UI connection. The library creates neither. | **Verified** (`Manual/Typedefs.manual.cs`, `DevicePointer`, `WindowHandle`, `Generated/RenderDoc.gen.cs`, `StartFrameCapture`, `EndFrameCapture`, `LaunchReplayUI`) |
| Used by an overlay or monitor | `Brutal.RenderDoc.ImGui` consumes this library. Its page is not written yet. | **Verified** (`Brutal.RenderDoc.ImGui/` exists and references `Brutal.RenderDocApi`; page absent from `docs/api/`) |

## Related pages

- [logging](logging.md) and [logging API](../api/logging.md)
- [strings](strings.md) and [strings API](../api/strings.md)
- [Brutal.RenderDoc API](../api/renderdoc.md)

## Constraints and gotchas

- A failed load is final for the process. `ApiLoaded` stays true, and later `LoadApi` or `Initialize` calls return false without a retry. **Verified** (`Manual/RenderDoc.manual.cs`, `LoadApi`, `samples/Docs/DocsRenderDoc.cs`).
- `IsAvailable` is the only safe gate before calling a generated member. Every generated member dereferences the private `Api` pointer, which is null after a failed load. **Verified** (`Manual/RenderDoc.manual.cs`, `private static RenderDocApi* Api`, `Generated/RenderDoc.gen.cs`, `Api->` in every member).
- The native entry point is called with the requested `ApiVersions` value, not with the highest known version, and RenderDoc may return a higher version than requested. **Verified** (`Manual/RenderDoc.manual.cs`, `TryLoadApi(string, ...)` forwards `minimumRequired`, `Generated/Enums/ApiVersions.gen.cs` doc comment).
- `VersionCheckEnabled` defaults to true and is a plain mutable static field. Setting it to false disables every `EnsureApiVersion` check in the process. **Verified** (`Manual/RenderDoc.manual.cs`, `VersionCheckEnabled`, `EnsureApiVersion`, `samples/Docs/DocsRenderDoc.cs`).
- `Version` is `-1.-1.-1` before a load and after a failed load. It is set only after a successful load. **Verified** (`Manual/RenderDoc.manual.cs`, `UnknownVersion`, `LoadApi`, `samples/Docs/DocsRenderDoc.cs`).
- `ApiVersion` equality does not agree with its ordering at the packed boundary. `CompareTo`, `<`, `>`, `<=`, and `>=` use the packed integer, while `==` and `!=` compare the three record fields. **Verified** (`Manual/RenderDoc.manual.cs`, `ApiVersion._packed`, `samples/Docs/DocsRenderDoc.cs`).
- The `[ApiVersion]` attribute is metadata only. The members annotated 1.0 never call `EnsureApiVersion`, so the attribute does not enforce anything for them. **Verified** (`Generated/RenderDoc.gen.cs`, the 1.0-annotated members and the five `EnsureApiVersion` calls).
- The `OverlayBits` property setter calls `MaskOverlayBits(0, value)`, which replaces every overlay bit. To clear one bit, read the property, mask it, and write it back, as `Initialize` does. **Verified** (`Generated/RenderDoc.gen.cs`, `OverlayBits` setter, `Manual/RenderDoc.manual.cs`, `Initialize`).
- `InitOptions.SearchPaths` is a public field, and the default instances share one array. Changing an element changes the default for later instances in the same process. **Verified** (`Manual/RenderDoc.manual.cs`, `DefaultSearchPaths`, `InitOptions.SearchPaths`, `samples/Docs/DocsRenderDoc.cs`).
- `TryGetCapture` takes an `int` index, casts it to `uint`, and returns false when either native call fails. The returned `DateTime` has `Kind` `Unspecified` because `DateTimeOffset.DateTime` drops the offset. **Verified** (`Manual/RenderDoc.manual.cs`, `TryGetCapture`).
- Calling `RemoveHooks` after a failed load is safe: the native call is skipped and the managed state is reset. **Verified** (`Manual/RenderDoc.manual.cs`, `RemoveHooks`).
- The relative `renderdoc.dll` search path is commented out with a note that the DLL loads but the replay UI connection does not work. That note is a comment claim. **Unverified** (`Manual/RenderDoc.manual.cs`, the commented `renderdoc.dll` line).
- Loading as early as possible is a recommendation in the `LoadApi` doc comment, because late loading may attach without capturing. The code does not enforce or measure this. **Unverified** (`Manual/RenderDoc.manual.cs`, `LoadApi` summary).
- `RemoveHooks` is not guaranteed to detach once hooks are installed. That limit is stated in the `LoadApi` doc comment and in the RenderDoc documentation it links. **Unverified** (`Manual/RenderDoc.manual.cs`, `LoadApi` summary).

## Minimal example

```csharp
Check(!RenderDoc.ApiLoaded, "ApiLoaded is false before the first load attempt");
Check(!RenderDoc.IsAvailable, "IsAvailable is false before the first load attempt");
Check(RenderDoc.State == RenderDoc.ControllerState.NotLoaded, "State is NotLoaded before the first load attempt");

var missingPath = Path.Combine(Path.GetTempPath(), $"brutal-renderdoc-docs-{Guid.NewGuid():N}", "renderdoc.dll");
var loaded = RenderDoc.LoadApi(ApiVersions.V1_6_0, missingPath);
Check(RenderDoc.ApiLoaded, "ApiLoaded is true after a load attempt, even when it fails");
Check(loaded == RenderDoc.IsAvailable, "LoadApi returns IsAvailable");

if (RenderDoc.IsAvailable)
{
    RenderDoc.GetApiVersion(out var major, out var minor, out var patch);
    Check(RenderDoc.Version == new ApiVersion(major, minor, patch), "Version matches GetApiVersion");
}
else
{
    Check(RenderDoc.State == RenderDoc.ControllerState.LoadFail, "State is LoadFail after a failed load");
    Check(RenderDoc.Version == new ApiVersion(-1, -1, -1), "Version stays -1.-1.-1 after a failed load");
}
```

[Full sample](../../samples/Docs/DocsRenderDoc.cs). It never triggers a capture and never installs hooks.

## Inferences

None.
