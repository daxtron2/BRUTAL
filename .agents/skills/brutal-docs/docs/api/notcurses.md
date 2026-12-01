# Brutal.NotCurses API

**Namespace:** `Brutal.NotCursesApi`
**Library:** `Brutal.NotCurses`
**Package version:** `2026.10.1` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.NotCurses@2026.10.1`)
**Package differences:** Pinned `Ahwoo.Brutal.NotCurses@2026.10.1`: the package has 93 public types, the checkout index has 71. The 22 extra package types are the 19 nested `*.Handle` structs that the `[InteropHandle]` generator adds at build time and the three compiler-generated fixed-buffer structs `NcInput.<EffText>e__FixedBuffer`, `NcInput.<Utf8>e__FixedBuffer`, and `NcPalette.<Chans>e__FixedBuffer`. No checkout type is missing from the package. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.NotCurses --version 2026.10.1 --assembly Brutal.NotCurses --library Brutal.NotCurses`, output `checkout types: 71`, `package types: 93`, `missing from checkout index: 22`, `missing from package: 0`).

The checkout has no project files, so this page documents `Brutal.NotCurses/` source. **Verified** (no `.csproj` or `.sln` in the repository root). `samples/Docs/DocsNotCurses.cs` pins `Ahwoo.Brutal.NotCurses@2026.10.1`, `Ahwoo.Brutal.Core@2026.10.4`, and `Ahwoo.Brutal.Numerics@2026.10.2`. Results quoted from running it are verified against those packages, not against this checkout.

## Hand-written types

### Namespace `Brutal.NotCursesApi`

#### `NotCurses`

```csharp
public static partial class NotCurses
{
    public static string Version { get; }
}
```

- **Returns:** `Version` returns the native version string.
- **Behavior:** The getter calls `PInvoke.notcurses_version()`. That import is declared with `StringMarshallingCustomType = typeof(InteropStringMarshaller)`, so a native null pointer becomes `string.Empty`. The class holds no other hand-written member apart from the private `Dll` constant.
- **Threading or ordering:** Callable from any thread. The first call loads the native libraries and keeps them loaded for the process.
- **Verified** (`Brutal.NotCurses/NotCurses.cs`, `NotCurses.Version`; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, `PInvoke.notcurses_version`; `Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`; the sample printed `NotCurses.Version: 3.0.17`)

#### `NotCursesHandle`

```csharp
public readonly unsafe partial struct NotCursesHandle : IDisposable
{
    public static NotCursesHandle Init(NotCursesOptions options = default);
    public NcPlaneHandle Blit(NcVisualHandle visual, NcVisualOptions options = default);
    public void Dispose();
}
```

- **Parameters:** `Init` takes an optional `NotCursesOptions` by value. `Blit` takes a visual handle and an optional `NcVisualOptions` by value.
- **Returns:** `Init` returns an initialized handle. `Blit` returns the plane the visual was blitted to.
- **Behavior:** `Init` takes the address of its `options` parameter and calls `notcurses_core_init` with a null `FILE*`, which selects `stdout`. A null result throws `InvalidOperationException`. `Blit` calls `ncvisual_blit(this, visual, &options)`. The comment explains the wrapper exists because the native name lacks the `notcurses_` prefix that the generator keys on. `Dispose` calls the generated `Stop()`, which calls `notcurses_stop` and throws `NcResultException` on a non-zero result. `Dispose` does not record that it ran, so a second call issues a second `notcurses_stop`.
- **Threading or ordering:** The handle owns terminal state for the whole process. Create it once, use it from one thread, and dispose or stop it before the process exits to restore the terminal.
- **Exceptions:** `InvalidOperationException` when initialization fails. `NcResultException` from `Stop`, `Render`, `Refresh`, and other checked members.
- **Verified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Init`, `Blit`, `Dispose`; `Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, `Stop`, `Render`, `Refresh`)

##### Generated instance members

`Generated/Handles/NotCursesHandle.gen.cs` adds 60 public members to the same partial struct. The families are:

| Family | Members |
| --- | --- |
| Lifecycle and drawing | `Stop`, `Render`, `Refresh`, `DropPlanes`, `EnterAlternateScreen`, `LeaveAlternateScreen` |
| Standard planes and geometry | `StdPlane`, `StdPlaneConst`, `StdDim`, `StdDimYx`, `StdDimYxConst`, `TermDimYx`, `Top`, `Bottom` |
| Capabilities | `CanUtf8`, `CanTrueColor`, `CanChangeColor`, `CanFade`, `CanBraille`, `CanHalfBlock`, `CanQuadrant`, `CanSextant`, `CanOctant`, `CanPixel`, `CanOpenImages`, `CanOpenVideos`, `SupportedStyles`, `CheckPixelSupport`, `Capabilities`, `DetectedTerminal` |
| Input | `Get`, `GetBlocking`, `GetNblock`, `GetVec`, `InputReadyFd`, `MiceEnable`, `MiceDisable`, `LineSigsEnable`, `LineSigsDisable` |
| Cursor and colors | `Cursor`, `CursorYx`, `CursorEnable`, `CursorDisable`, `DefaultForeground`, `DefaultBackground`, `PaletteSize` |
| Diagnostics | `At`, `AtYx`, `Stats`, `StatsReset`, `StatsAlloc`, `Debug` |

- **Returns:** `Can*` members return `Bool8`. Dimension and palette members return `uint`. `At` and `DetectedTerminal` return `string`. Members with an `out` parameter write the native value and return the handle, a count, or `void`.
- **Behavior:** Each member forwards to one `PInvoke` entry point. Status-returning members throw `NcResultException` when the result is non-zero. `At`, `Get`, `GetBlocking`, `GetNblock`, `Stats`, `StatsAlloc`, and `StatsReset` return the raw result without a check.
- **Verified** (`Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, the listed members)

#### `NcDirectHandle`

```csharp
public readonly unsafe partial struct NcDirectHandle : IDisposable
{
    public static NcDirectHandle Init(RefString8 termtype = default, NcDirectOption flags = default);
    public static NcDirectHandle Init(string? termtype, NcDirectOption flags = default);
    public void PutStr(string text);
    public void Dispose();
}
```

- **Parameters:** `termtype` names the terminfo entry. A default `RefString8` or a `null` string leaves `$TERM` in charge. `flags` is a bitmask over `NcDirectOption`. `PutStr` takes UTF-8 text.
- **Returns:** `Init` returns a direct-mode handle. `PutStr` returns `void`.
- **Behavior:** `Init(RefString8, NcDirectOption)` calls `ncdirect_core_init(termtype, null, flags)` and throws `InvalidOperationException` when the result is null. The string overload encodes through the internal `ScratchBuffer` with a 256-byte stack allocation and calls the `RefString8` overload. `PutStr(string)` encodes the text the same way and calls the generated `PutStr(0, RefString8)`, where channel `0` means the terminal defaults. `Dispose` calls `Stop()` and throws `NcResultException` on failure.
- **Threading or ordering:** Direct mode does not take over the terminal, so it can share `stdout` with ordinary writes. Init once, write, then dispose.
- **Exceptions:** `InvalidOperationException` on init failure. `NcResultException` from `Stop` and from write members whose native result is negative.
- **Verified** (`Brutal.NotCurses/NcDirectHandle.cs`, `Init`, `PutStr`, `Dispose`; `Brutal.NotCurses/ScratchBuffer.cs`, `ScratchBuffer(string, Span<byte>)`)

`ScratchBuffer` is an internal `ref struct`. It encodes into the caller's stack span when the text fits, otherwise it rents from `ArrayPool<byte>.Shared` and returns the array in `Dispose`. It null-terminates the buffer and exposes `Bytes` without the terminator. **Verified** (`Brutal.NotCurses/ScratchBuffer.cs`, `ScratchBuffer`, `Dispose`)

##### Generated instance members

`Generated/Handles/NcDirectHandle.gen.cs` adds 68 public members. The families are:

| Family | Members |
| --- | --- |
| Output | `PutStr(ulong, RefString8)`, `PutEgc`, `PrintfAligned`, `Flush`, `Clear` |
| Style and color | `SetStyles`, `OffStyles`, `OnStyles`, `Styles`, `SupportedStyles`, `SetFgRgb`, `SetFgRgb8`, `SetFgPalindex`, `SetFgDefault`, `SetBgRgb`, `SetBgRgb8`, `SetBgPalindex`, `SetBgDefault` |
| Geometry and palette | `DimX`, `DimY`, `PaletteSize`, `DetectedTerminal` |
| Cursor | `Cursor`, `CursorYx`, `CursorMove`, `CursorUp`, `CursorDown`, `CursorLeft`, `CursorRight`, `CursorPush`, `CursorPop`, `CursorEnable`, `CursorDisable`, `CanGetCursor` |
| Boxes and lines | `AsciiBox`, `LightBox`, `HeavyBox`, `DoubleBox`, `RoundedBox`, `HlineInterp`, `VlineInterp` |
| Input | `Get`, `GetBlocking`, `GetNblock`, `InputReadyFd`, `ReadLine` |
| Images | `RenderImage`, `RenderFrame`, `RasterFrame`, `Stream`, `CheckPixelSupport` |
| Capabilities and stop | `CanUtf8`, `CanTrueColor`, `CanChangeColor`, `CanBraille`, `CanHalfBlock`, `CanQuadrant`, `CanSextant`, `CanOctant`, `CanFade`, `CanOpenImages`, `CanOpenVideos`, `Capabilities`, `Stop` |

- **Returns:** `PutStr`, `PutEgc`, `ReadLine`, and the geometry getters return managed values. `Can*` members return `Bool8`. `Get*` members return `uint`.
- **Behavior:** Write members throw when the native result is less than zero. Status members throw when it is not zero. `DimX`, `DimY`, `PaletteSize`, `Styles`, and the capability members return the native value unchecked.
- **Verified** (`Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`, the listed members)

#### `NcVisualHandle`

```csharp
public readonly unsafe partial struct NcVisualHandle : IDisposable
{
    public static NcVisualHandle FromRgba(ReadOnlySpan<byte> rgba, int rows, int cols);
    public void Dispose();
}
```

- **Parameters:** `rgba` is a flat row-major RGBA8888 buffer of `rows * cols * 4` bytes, `rows` is the image height, `cols` is the image width.
- **Returns:** A non-null visual handle, or an exception.
- **Behavior:** `FromRgba` throws `ArgumentException` with parameter name `rgba` when the span is shorter than `rows * cols * 4`. Otherwise it pins the span and calls `ncvisual_from_rgba(ptr, rows, cols * 4, cols)`, so the row stride is derived from `cols`. A null result throws `InvalidOperationException`. The source comment states that the native call copies the pixels. **Unverified** (`Brutal.NotCurses/NcVisualHandle.cs`, `FromRgba` summary). `Dispose` calls `Destroy()`.
- **Threading or ordering:** A visual does not require an initialized `NotCursesHandle`. The sample created a 2x2 visual and read its pixels without a terminal. Blitting requires a `NotCursesHandle`.
- **Exceptions:** `ArgumentException` for a short buffer. `InvalidOperationException` when the native visual is null.
- **Verified** (`Brutal.NotCurses/NcVisualHandle.cs`, `FromRgba`, `Dispose`; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, `PInvoke.ncvisual_from_rgba`; the sample built a 2x2 visual and printed `pixel(0,0)=0xffff0000 pixel(0,1)=0xff00ff00 pixel(1,0)=0xff0000ff pixel(1,1)=0xffffffff`)

##### Generated instance members

`Generated/Handles/NcVisualHandle.gen.cs` adds 11 public members: `At(uint2)`, `Set(uint2, uint)`, `Polyfill(uint2, uint)`, `Resize(int, int)`, `ResizeNoninterpolative(int, int)`, `Rotate(double)`, `Decode`, `DecodeLoop`, `Destroy`, `Free`, and `SimpleStreamer`.

- **Returns:** `At` returns the pixel at a coordinate as `uint`. The other members return `void`.
- **Behavior:** `At`, `Set`, and `Polyfill` index `y` then `x`. `Destroy` and `Free` return without a result check. The remaining members throw `NcResultException` when the native result is non-zero.
- **Verified** (`Brutal.NotCurses/Generated/Handles/NcVisualHandle.gen.cs`, the listed members)

#### `NcResultException`

```csharp
public class NcResultException : Exception
{
    public int Result { get; }
    public string FunctionName { get; }

    public NcResultException(string functionName, int result);
}
```

- **Parameters:** `functionName` is the native function name, `result` is the value the native call returned.
- **Returns:** The `Message` property is `"{functionName} failed with result {result}."`.
- **Behavior:** The generated wrappers construct this type at the call site. It carries the name and result as properties and adds no other state.
- **Verified** (`Brutal.NotCurses/NcResultException.cs`, `NcResultException`; the sample printed `notcurses_render failed with result -1.` and read back both properties)

#### `TimeSpec`

```csharp
[StructLayout(LayoutKind.Sequential)]
public struct TimeSpec
{
    public long Sec;
    public long Nsec;
}
```

- **Parameters:** `Sec` is `time_t` seconds, `Nsec` is nanoseconds.
- **Behavior:** The struct is a blittable mirror of POSIX `struct timespec`, used for input timeouts and fade durations. The struct measures 16 bytes on the test machine, with `Sec` at offset 0 and `Nsec` at offset 8.
- **Threading or ordering:** No state is shared. It is a plain value type passed through `Ptr<TimeSpec>`.
- **Verified** (`Brutal.NotCurses/TimeSpec.cs`, `TimeSpec`; the sample printed `Unsafe.SizeOf<TimeSpec>() == 16`, offsets `0,8`)

## Generated bindings

Generator: unknown. No file under `Brutal.NotCurses/Generated/` carries an `<auto-generated>` marker or a generator header. The first line of `Generated/NotCurses.gen.cs` is `using System.Runtime.InteropServices;`. **Verified** (`Brutal.NotCurses/Generated/NotCurses.gen.cs:1`, `Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs:1`, `Brutal.NotCurses/Generated/Constants.gen.cs:1`).

Native source: notcurses. Every import names the library `notcurses-core` or `notcurses-ffi`, and `notcurses_core_init` is the init entry point. **Verified** (`Brutal.NotCurses/Generated/NotCurses.gen.cs`, 594 `[LibraryImport]` declarations: 368 for `notcurses-core` and 226 for `notcurses-ffi`). The bundled notice states that `Brutal.NotCurses.dll` is generated from the notcurses public C headers, that the shipped libraries report version 3.0.17, and that the build omits the multimedia and C++ layers. **Unverified** (`Brutal.NotCurses/LICENSES/BRUTAL-NOTCURSES-THIRD-PARTY-NOTICES.txt`, the `Ahwoo.BRUTAL.NotCurses` section, "Version 3.0.17"). The running library reported version `3.0.17`. **Verified** (sample printed `NotCurses.Version: 3.0.17`).

The generated surface holds the raw interop layer, the constants, the enums, the native layout structs, and one method per native function on the matching handle struct. The hand-written surface adds the four static factories, the two `IDisposable` contracts, `Blit`, the string conveniences, `NcResultException`, and `TimeSpec`.

`NotCurses.PInvoke` is the nested class that declares the 594 entry points. `NotCurses.Constants` holds 282 public constants, including the box-drawing glyph strings, the key codes, the style bits, and the channel masks. **Verified** (`Brutal.NotCurses/Generated/NotCurses.gen.cs`, `PInvoke`; `Brutal.NotCurses/Generated/Constants.gen.cs`, `Constants`)

Nineteen handle structs carry `[InteropHandle]`. The attribute and its marshaller live in `Brutal.Interop`, and the `Ahwoo.Brutal.Interop` analyzer adds the nested `Handle` type at build time. The resulting structs expose `IsNull()`. The checkout cannot show those members, which is why the index lists 19 fewer types than the package. **Verified** (`Brutal.NotCurses/Generated/Handles/*.gen.cs`, the `[InteropHandle]` attributes; `Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`; `docs/tools/compare_types.py` output; the sample called `IsNull()` on five handle types)

| Handle | Native object | Generated members | Created by |
| --- | --- | --- | --- |
| `NotCursesHandle` | `struct notcurses` | 81 | `NotCursesHandle.Init` |
| `NcDirectHandle` | `struct ncdirect` | 68 | `NcDirectHandle.Init` |
| `NcPlaneHandle` | `ncplane` | 178 | `NotCursesHandle.StdPlane`, `StdDim`, `NcPlaneHandle.Create`, `NcPlaneHandle.Dup`, `NcPlaneHandle.Reparent`, `NotCursesHandle.Blit` |
| `NcVisualHandle` | `ncvisual` | 11 | `NcVisualHandle.FromRgba`, `NotCurses.PInvoke.ncvisual_from_*` |
| `NcReaderHandle` | `ncreader` | 11 | `PInvoke.ncreader_create` |
| `NcMenuHandle` | `ncmenu` | 15 | `PInvoke.ncmenu_create` |
| `NcSelectorHandle` | `ncselector` | 9 | `PInvoke.ncselector_create` |
| `NcMultiSelectorHandle` | `ncmultiselector` | 5 | `PInvoke.ncmultiselector_create` |
| `NcReelHandle` | `ncreel` | 11 | `PInvoke.ncreel_create` |
| `NcTreeHandle` | `nctree` | 13 | `PInvoke.nctree_create` |
| `NcTabbedHandle` | `nctabbed` | 25 | `PInvoke.nctabbed_create` |
| `NcTabHandle` | `nctab` | 9 | `NcTabbedHandle` accessors |
| `NcProgBarHandle` | `ncprogbar` | 4 | `PInvoke.ncprogbar_create` |
| `NcUPlotHandle` | `ncuplot` | 5 | `PInvoke.ncuplot_create` |
| `NcDPlotHandle` | `ncdplot` | 5 | `PInvoke.ncdplot_create` |
| `NcFdPlaneHandle` | `ncfdplane` | 2 | `PInvoke.ncfdplane_create` |
| `NcSubProcHandle` | `ncsubproc` | 2 | `PInvoke.ncsubproc_createv`, `ncsubproc_createvp`, `ncsubproc_createvpe` |
| `NcTabletHandle` | `nctablet` | 2 | `NcReelHandle` accessors |
| `NcFadectxHandle` | `ncfadectx` | 2 | `PInvoke.ncfadectx_setup` |

**Verified** (`Brutal.NotCurses/Generated/Handles/`, the 19 handle files and their public member counts; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, the `*_create` imports)

Some generated getters discard a native integer result and throw when it is non-zero. `NcPlaneHandle.AbsX`, `AbsY`, `X`, and `Y` drop the coordinate returned by `ncplane_abs_x`, `ncplane_abs_y`, `ncplane_x`, and `ncplane_y`. `NcReelHandle.TabletCount` drops the tablet count returned by `ncreel_tabletcount`. A non-zero coordinate or count raises `NcResultException`, so read those values through `AbsYx`, `Yx`, `Abs(out int2)`, or `Yx(out int2)` instead. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `AbsX`, `AbsY`, `X`, `Y`, `Abs(out int2)`, `Yx(out int2)`; `Brutal.NotCurses/Generated/Handles/NcReelHandle.gen.cs`, `TabletCount`; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, `PInvoke.ncplane_abs_x`, returns `int`)

`NcPlaneHandle` also carries 22 string convenience extension methods in `StringExtensions`. Each encodes its `string` argument with a 256-byte `ScratchBuffer` and calls the `RefString8` overload. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `StringExtensions`)

`StringExtensions` is one partial static class spread across seven generated handle files. It holds 35 public string overloads for `NcPlaneHandle`, `NcDirectHandle`, `NcReaderHandle`, `NcMenuHandle`, `NcSelectorHandle`, `NcTabHandle`, and `NcTabbedHandle`. **Verified** (`Brutal.NotCurses/Generated/Handles/*.gen.cs`, the `StringExtensions` declarations)

The 25 generated structs mirror the native option, input, cell, and statistics layouts. They carry public fields, and the native field comments are kept as `//` comments. Fixed-size arrays appear as `fixed` buffers, for example `NcPalette.Chans[256]` and `NcInput.Utf8[5]`. **Verified** (`Brutal.NotCurses/Generated/Structs/`, the 25 files; the sample printed `NcPalette holds 256 channels of 4 bytes (actual 1024)`)

| Struct group | Types |
| --- | --- |
| Initialization | `NotCursesOptions`, `NcPlaneOptions`, `NcFdPlaneOptions` |
| Visual | `NcVisualOptions`, `NcVGeom` |
| Cell and color | `NcCell`, `NcPalette`, `NcCapabilities` |
| Input | `NcInput` |
| Widgets | `NcMenuOptions`, `NcMenuSection`, `NcMenuItem`, `NcSelectorOptions`, `NcSelectorItem`, `NcMultiSelectorOptions`, `NcMSelectorItem`, `NcReelOptions`, `NcTreeOptions`, `NcTreeItem`, `NcTabbedOptions`, `NcPlotOptions`, `NcProgBarOptions`, `NcReaderOptions`, `NcSubProcOptions` |
| Diagnostics | `NcStats` |

**Verified** (`Brutal.NotCurses/Generated/Structs/`, the 25 files)

The 21 enums are ordered as `NcAlign` is declared. Fifteen carry `[Flags]` and six do not. **Verified** (`Brutal.NotCurses/Generated/Enums/`, the 21 files)

| Enum | Declaration |
| --- | --- |
| `NcAlign` | `public enum NcAlign` |
| `NcAlpha` | `[Flags] public enum NcAlpha : ulong` |
| `NcBlitter` | `public enum NcBlitter` |
| `NcBoxOption` | `[Flags] public enum NcBoxOption` |
| `NcDirectOption` | `[Flags] public enum NcDirectOption : ulong` |
| `NcInType` | `public enum NcInType` |
| `NcKeyModifier` | `[Flags] public enum NcKeyModifier` |
| `NcLogLevel` | `public enum NcLogLevel` |
| `NcMenuOption` | `[Flags] public enum NcMenuOption : ulong` |
| `NcMiceEvent` | `[Flags] public enum NcMiceEvent` |
| `NcPixelImpl` | `public enum NcPixelImpl` |
| `NcPlaneOption` | `[Flags] public enum NcPlaneOption : ulong` |
| `NcPlotOption` | `[Flags] public enum NcPlotOption : uint` |
| `NcProgbarOption` | `[Flags] public enum NcProgbarOption : uint` |
| `NcReaderOption` | `[Flags] public enum NcReaderOption : ulong` |
| `NcReelOption` | `[Flags] public enum NcReelOption : ulong` |
| `NcScale` | `public enum NcScale` |
| `NcStyle` | `[Flags] public enum NcStyle : uint` |
| `NcTabbedOption` | `[Flags] public enum NcTabbedOption : ulong` |
| `NcVisualOption` | `[Flags] public enum NcVisualOption : ulong` |
| `NotCursesOption` | `[Flags] public enum NotCursesOption : ulong` |

**Verified** (`Brutal.NotCurses/Generated/Enums/`, the 21 files)

## Known discrepancies

The hand-written comments in `NotCursesHandle.cs`, `NcDirectHandle.cs`, and `NcVisualHandle.cs` point at `Generated/Wrappers.gen.cs` for the generated members. No such file exists in the checkout. The generated members live in `Generated/Handles/*.gen.cs`. **Verified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Dispose` comment; `Brutal.NotCurses/Generated/Handles/`, the actual layout; no `Wrappers.gen.cs` on disk).

## Full type index

[`notcurses.index.md`](notcurses.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.NotCurses --output docs/api/notcurses.index.md --enums-output docs/api/notcurses.enums.md`.

Full enum member list with values: [`notcurses.enums.md`](notcurses.enums.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The 19 `*.Handle` package types and their `Pointer` and `IsNull()` members come from the `Ahwoo.Brutal.Interop` analyzer, even though the checkout cannot run it. | The source marks all 19 structs with `[InteropHandle]`, the attribute and marshaller are in `Brutal.Interop`, and the package ships `analyzers/dotnet/cs/Brutal.Interop.SourceGenerators.dll`. The generated bodies are not in the checkout. | high |
| The generated members are produced from the notcurses C headers, which is why parameter names and comments match the header text. | The third-party notice states generation from the public C headers, and the field comments in the structs read like header text. No generator source is in the checkout. | medium |
