# Brutal.RenderDoc API

**Namespace:** `Brutal.RenderDocApi`
**Library:** `Brutal.RenderDoc`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.RenderDoc@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.RenderDoc@2026.10.3`: None found.

The checkout has no project files, so this page documents `Brutal.RenderDoc/`. **Verified** (repository root contains no `.sln`, `.csproj` or `Directory.*` files). `samples/Docs/DocsRenderDoc.cs` pins `Ahwoo.Brutal.RenderDoc@2026.10.3`. Results quoted from running it are verified against that package, not against this checkout. **Verified** (`dotnet build samples/Docs/DocsRenderDoc.cs` and `dotnet run samples/Docs/DocsRenderDoc.cs`, exit 0, 47 assertions printed).

The comparison covered the type list and every public member and enum constant of the pinned assembly, including nested types. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.RenderDoc --version 2026.10.3 --assembly Brutal.RenderDoc --library Brutal.RenderDoc` printed `checkout types: 12`, `package types: 12`, `missing from checkout index: 0`, `missing from package: 0`; a metadata dump of the assembly matched the source declarations, field offsets aside, and the 101 enum constants matched the enum appendix).

## Hand-written types

Five public types are declared by hand across `Manual/RenderDoc.manual.cs`, `Manual/Logger.cs`, and the two aliases files. `RenderDoc` is split between hand-written and generated partial files.

### Namespace `Brutal.RenderDocApi`

#### `RenderDoc`

```csharp
public static unsafe partial class RenderDoc
{
    public enum ControllerState { NotLoaded, LoadFail, LoadSuccess }

    public struct InitOptions
    {
        internal bool LoadApi = true;
        public ApiVersions MinimumRequired = ApiVersions.V1_0_0;
        public string[] SearchPaths = DefaultSearchPaths;
        public bool ShowOverlay = true;
        public InitOptions();
        public InitOptions(string[] commandLineArgs);
    }

    public static ControllerState State { get; }
    public static bool Initialize();
    public static bool Initialize(InitOptions options);

    public static bool ApiLoaded { get; }
    public static bool IsAvailable { get; }
    public static bool LoadApi(
        ApiVersions minimumRequired = ApiVersions.V1_0_0,
        params ReadOnlySpan<string> customSearchPaths
    );
    public static void RemoveHooks();

    public static ApiVersion Version { get; }
    public static bool VersionCheckEnabled;

    public static void GetApiVersion(out int major, out int minor, out int patch);
    public static int SetCaptureOption(CaptureOption opt, uint val);
    public static int SetCaptureOption(CaptureOption opt, float val);
    public static void SetCaptureOption(CaptureOption opt, bool value);
    public static uint GetCaptureOptionU32(CaptureOption opt);
    public static float GetCaptureOptionF32(CaptureOption opt);
    public static bool GetCaptureOptionBool(CaptureOption opt);
    public static void SetFocusToggleKeys(ReadOnlySpan<InputButton> keys);
    public static void SetCaptureKeys(ReadOnlySpan<InputButton> keys);

    public static OverlayBits OverlayBits { get; set; }
    public static void MaskOverlayBits(OverlayBits And, OverlayBits Or);
    public static void UnloadCrashHandler();

    public static void SetCaptureFilePathTemplate(ReadOnlySpan<byte> pathtemplate);
    public static ReadOnlySpan<byte> CaptureFilePathTemplate { get; set; }
    public static uint NumCaptures { get; }
    public static bool GetCapture(uint idx, Span<byte> filename, out uint pathlength, out ulong timestamp);
    public static bool TryGetCapture(int index, [NotNullWhen(true)] out String8? path, out DateTime time);
    public static void TriggerCapture();
    public static bool IsTargetControlConnected { get; }
    public static bool LaunchReplayUI(bool connectTargetControl, ReadOnlySpan<byte> cmdline);
    public static void SetActiveWindow(nint device, nint wndHandle);
    public static void StartFrameCapture(nint device, nint wndHandle);
    public static bool IsFrameCapturing { get; }
    public static uint EndFrameCapture(nint device, nint wndHandle);
    public static void TriggerMultiFrameCapture(uint numFrames);
    public static void SetCaptureFileComments(ReadOnlySpan<byte> filePath, ReadOnlySpan<byte> comments);
    public static uint DiscardFrameCapture(nint device, nint wndHandle);
    public static bool ShowReplayUI();
    public static void SetCaptureTitle(ReadOnlySpan<byte> title);
}
```

- **Parameters:** `minimumRequired` is an `ApiVersions` value passed to the native entry point. `customSearchPaths` replaces the default list when the span is not empty. `opt` is a `CaptureOption`. `device` and `wndHandle` are `nint` aliases for `DevicePointer` and `WindowHandle`. `filename` is a caller-owned UTF-8 buffer, and `pathlength` reports the required size including the null terminator. `filePath`, `comments`, `title`, `cmdline`, and `pathtemplate` are UTF-8 bytes.
- **Returns:** `LoadApi` and `Initialize` return true only when an API is available. `SetCaptureOption(uint)` and `SetCaptureOption(float)` return the native `int` result. `GetCapture`, `TryGetCapture`, `LaunchReplayUI`, `ShowReplayUI`, and `IsTargetControlConnected` return native booleans. `EndFrameCapture` and `DiscardFrameCapture` return `uint`. The property getters mirror the native getters.
- **Behavior:** `LoadApi` scans the modules of the current process for a RenderDoc library, then tries the search paths. It sets `ApiLoaded` before the attempt, and `IsAvailable` reports whether the pointer came back non-null. `Version` is read through `GetApiVersion` after a successful load and is `-1.-1.-1` otherwise. `Initialize` applies `ShowOverlay` by clearing `OverlayBits.Enabled` only after a successful load. `RemoveHooks` calls the native hook removal when loaded and always resets the managed state. `TryGetCapture` calls `GetCapture` twice, returns false when either call fails, and converts the Unix timestamp with `DateTimeOffset.FromUnixTimeSeconds`.
- **Threading or ordering:** `LoadApi` locks `typeof(RenderDoc)` and rechecks `ApiLoaded` inside the lock, which prevents a double load. No other member takes a lock. The static fields `Version`, `ApiLoaded`, `Api`, and `VersionCheckEnabled` are unsynchronized.
- **Exceptions:** `EnsureApiVersion` throws `NotSupportedException` with the message `API <{apiName}> requires RenderDoc version {apiVersion}, current version is {Version}.`. The public members that reach it are `TriggerMultiFrameCapture`, `SetCaptureFileComments`, `DiscardFrameCapture`, `ShowReplayUI`, and `SetCaptureTitle`. No member throws when the API is missing, and every member dereferences the null pointer in that case.
- **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `RenderDoc`, `Brutal.RenderDoc/Generated/RenderDoc.gen.cs`, `RenderDoc`, `Brutal.RenderDoc/Generated/CaptureOptions.gen.cs`, `CaptureOptions`, `samples/Docs/DocsRenderDoc.cs`).

#### `RenderDoc.InitOptions`

```csharp
public struct InitOptions
{
    internal bool LoadApi = true;
    public ApiVersions MinimumRequired = ApiVersions.V1_0_0;
    public string[] SearchPaths = DefaultSearchPaths;
    public bool ShowOverlay = true;
    public InitOptions();
    public InitOptions(string[] commandLineArgs);
}
```

- **Parameters:** `commandLineArgs` is checked for an element equal to `--RenderDoc` with `StringComparer.OrdinalIgnoreCase`.
- **Returns:** nothing.
- **Behavior:** The parameterless constructor leaves the internal load switch on. The `string[]` constructor sets it to whether the flag was found and leaves `MinimumRequired`, `SearchPaths`, and `ShowOverlay` at their initializers. `SearchPaths` points at the static `DefaultSearchPaths` array, so default instances share it. The internal `LoadApi` field is not part of the public surface. `Initialize` reads it.
- **Threading or ordering:** A struct copy copies the `SearchPaths` reference. Writing to an element changes the shared default array.
- **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `RenderDoc.InitOptions`, `RenderDoc.Initialize`, `samples/Docs/DocsRenderDoc.cs` asserts `MinimumRequired defaults to V1_0_0`, `ShowOverlay defaults to true`, `the default search path is the Program Files DLL`, `every default InitOptions shares one search path array`, and `Initialize returns false when the command line lacks --RenderDoc`).

#### `RenderDoc.ControllerState`

```csharp
public enum ControllerState
{
    NotLoaded,
    LoadFail,
    LoadSuccess,
}
```

- **Behavior:** `State` maps the two flags: `NotLoaded` when `ApiLoaded` is false, `LoadFail` when `ApiLoaded` is true and `IsAvailable` is false, and `LoadSuccess` otherwise.
- **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `RenderDoc.State`, `samples/Docs/DocsRenderDoc.cs` prints `State=NotLoaded` before the attempt and `State=LoadFail` after the failed attempt).

#### `ApiVersion`

```csharp
public readonly record struct ApiVersion(int Major, int Minor, int Patch)
    : IComparable<ApiVersion>,
        IUtf8SpanFormattable,
        ISpanFormattable
{
    public int CompareTo(ApiVersion other);
    public static bool operator <(ApiVersion left, ApiVersion right);
    public static bool operator >(ApiVersion left, ApiVersion right);
    public static bool operator <=(ApiVersion left, ApiVersion right);
    public static bool operator >=(ApiVersion left, ApiVersion right);
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
    public bool TryFormat(Span<char> utf16Destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider);
    public override string ToString();
}
```

- **Parameters:** the primary constructor takes the three version components. Both `TryFormat` methods ignore `format` and `provider`.
- **Returns:** `CompareTo` returns the sign of the packed difference. `ToString` and both formatters produce `{Major}.{Minor}.{Patch}`.
- **Behavior:** Each instance packs the components as `Major * 10000 + Minor * 100 + Patch` in a private field used by `CompareTo` and the four operators. Equality is the record's field-by-field equality, which includes the packed field and the three properties.
- **Threading or ordering:** The type is immutable.
- **Exceptions:** none.
- **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `ApiVersion`, `samples/Docs/DocsRenderDoc.cs` asserts `CompareTo is zero for equal versions`, `ISpanFormattable writes 1.2.3`, `IUtf8SpanFormattable writes 1.2.3`, `the packed form collides across minor and patch`, `field equality rejects the packed collision`, and `both ordering operators accept the packed collision`).

#### `ApiVersionAttribute`

```csharp
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
public sealed class ApiVersionAttribute(int major, int minor, int patch = 0) : Attribute
{
    public readonly ApiVersion MinVersion = new(major, minor, patch);
}
```

- **Parameters:** `major`, `minor`, and `patch` default the missing component to zero.
- **Returns:** nothing.
- **Behavior:** Records a minimum API version as metadata. The attribute is applied to generated members. It does not enforce anything by itself, and the five members annotated above 1.0 call `EnsureApiVersion` explicitly.
- **Verified** (`Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `ApiVersionAttribute`, `Brutal.RenderDoc/Generated/RenderDoc.gen.cs`, the `[ApiVersion]` annotations and `EnsureApiVersion` calls, `samples/Docs/DocsRenderDoc.cs` asserts the annotations of `RemoveHooks`, `TriggerMultiFrameCapture`, and `ShowReplayUI`).

#### `Logger`

```csharp
public static class Logger
{
    public static LogCategory Log = LogCategory.Make("RenderDoc");
}
```

- **Parameters:** none.
- **Returns:** none.
- **Behavior:** Holds one mutable static `LogCategory`. `LogCategory.Make` returns the existing category for the name, so the field and later `Make("RenderDoc")` calls return the same instance. The type is initialized the first time `Logger` or `Log` is touched.
- **Threading or ordering:** `LogCategory.Make` is not synchronized. The field is not `readonly`.
- **Verified** (`Brutal.RenderDoc/Manual/Logger.cs`, `Logger.Log`, `Brutal.Logging/LogCategory.cs`, `LogCategory.Make`, `samples/Docs/DocsRenderDoc.cs` asserts `Logger.Log is the shared category instance`).

## Generated bindings

Generator: not named. No generated file carries a header comment, so the generator name is not recorded.

Native source: RenderDoc's in-application API. The generated enum comments keep the native `eRENDERDOC_*` names, the struct layout ends at the 1.6.0 function, and the version changelog in `RenderDocApi.gen.cs` matches the RenderDoc API history. The package notice names RenderDoc 1.42. **Verified** (`Brutal.RenderDoc/Generated/Enums/*.gen.cs`, the `eRENDERDOC_*` comments, `Brutal.RenderDoc/Generated/Structs/RenderDocApi.gen.cs`, the changelog, `Brutal.RenderDoc/LICENSES/BRUTAL-RENDERDOC-THIRD-PARTY-NOTICES.txt`, `RenderDoc 1.42`).

Generated code covers the mechanical parts: the 27-field explicit-layout `RenderDocApi` struct, the four native enums, the static wrappers on `RenderDoc`, and the typed `RenderDoc.CaptureOptions` properties. Hand-written code covers loading, state, version comparison, the bool option and capture helpers, and the logger. No per-member prose is written for generated declarations. The index and enum appendix carry the complete lists.

| Generated group | Contents | Source |
| --- | --- | --- |
| Interop struct | `RenderDocApi`, `[StructLayout(LayoutKind.Explicit, Size = 216)]`, 27 `delegate* unmanaged[Cdecl]` fields at offsets 0 to 208, from `GetAPIVersion` to `SetCaptureTitle`. | **Verified** (`Generated/Structs/RenderDocApi.gen.cs`, `RenderDocApi`) |
| Enums | `ApiVersions` (13 members, `V1_0_0 = 10000` to `V1_6_0 = 10600`), `CaptureOption` (14 members, `AllowVSync = 0` to `SoftMemoryLimit = 13`), `InputButton` (64 members, printable keys at their ASCII values, `NonPrintable = 0x100` to `Max = 283`), `OverlayBits` (`[Flags]`, `Enabled = 0x1` to `All = 0x7ffffff`). Members and values are in the enum appendix. | **Verified** (`Generated/Enums/`, the four `*.gen.cs` files) |
| API wrappers | The 27 static members of `RenderDoc` that forward to the struct fields, plus the `OverlayBits` getter and setter. Each carries `[ApiVersion]`. | **Verified** (`Generated/RenderDoc.gen.cs`, `RenderDoc`) |
| Capture option properties | `RenderDoc.CaptureOptions` with 12 `bool` properties, one `float` property (`DelayForDebugger`), and one `uint` property (`SoftMemoryLimit`), each reading and writing through the hand-written helpers. | **Verified** (`Generated/CaptureOptions.gen.cs`, `RenderDoc.CaptureOptions`) |

## Skipped public types

| Type | Reason |
| --- | --- |
| `RenderDoc.CaptureOptions` | Generated property container; summarized in the generated bindings table and listed in the index. |
| `RenderDocApi` | Generated interop struct of native function pointers; not called directly by callers. |
| `ApiVersions` | Generated enum; declaration and members are in the enum appendix. |
| `CaptureOption` | Generated enum; declaration and members are in the enum appendix. |
| `InputButton` | Generated enum; declaration and members are in the enum appendix. |
| `OverlayBits` | Generated flags enum; declaration and members are in the enum appendix. |

## Full type index

[`renderdoc.index.md`](renderdoc.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.RenderDoc --output docs/api/renderdoc.index.md --enums-output docs/api/renderdoc.enums.md --command "python docs/tools/gen_type_index.py Brutal.RenderDoc --output docs/api/renderdoc.index.md --enums-output docs/api/renderdoc.enums.md"`.

Full enum member list with values: [`renderdoc.enums.md`](renderdoc.enums.md).

## Inferences

None.
