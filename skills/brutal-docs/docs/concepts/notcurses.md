# NotCurses terminal output

**Subsystem:** `notcurses`
**Libraries:** `Brutal.NotCurses` (`Brutal.NotCursesApi`)
**Sample:** [`samples/Docs/DocsNotCurses.cs`](../../samples/Docs/DocsNotCurses.cs) pinned to `Ahwoo.Brutal.NotCurses@2026.10.1`

**Verification scope:** both (source and `Ahwoo.Brutal.NotCurses@2026.10.1`)
**Package differences:** Pinned `Ahwoo.Brutal.NotCurses@2026.10.1`: the package has 93 public types against 71 in the checkout index. The difference is 19 nested `*.Handle` structs that the `[InteropHandle]` generator adds at build time and three compiler-generated fixed-buffer structs. No checkout type is missing from the package. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.NotCurses --version 2026.10.1 --assembly Brutal.NotCurses --library Brutal.NotCurses`).

The checkout has no project files, so this page documents `Brutal.NotCurses/` source. **Verified** (no `.csproj` or `.sln` in the repository root). The sample pins `Ahwoo.Brutal.NotCurses@2026.10.1`, `Ahwoo.Brutal.Core@2026.10.4`, and `Ahwoo.Brutal.Numerics@2026.10.2`, and its results are verified against those packages.

## Purpose

`Brutal.NotCurses` binds notcurses, a library for drawing text, cells, and images on a terminal. The managed surface has three entry points:

| Entry point | Terminal involvement | Use |
| --- | --- | --- |
| `NotCursesHandle` | Fullscreen. Takes the terminal over, owns the alternate screen, input, and a stack of planes. | A TUI or a full-screen renderer. |
| `NcDirectHandle` | Direct. Writes inline and never takes the terminal over. | A command-line tool that colors a few lines. |
| `NcVisualHandle` | None. Holds decoded or supplied pixels. | Image data before it is blitted to a plane. |

**Verified** (the three types and their factories: `Brutal.NotCurses/NotCursesHandle.cs`, `Init`; `Brutal.NotCurses/NcDirectHandle.cs`, `Init`; `Brutal.NotCurses/NcVisualHandle.cs`, `FromRgba`). The source comments describe fullscreen mode as taking the terminal over and direct mode as leaving it alone. **Unverified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Init` comment; `Brutal.NotCurses/NcDirectHandle.cs`, class remark).

The binding is generated from the notcurses C headers, with hand-written factories and disposal on top. It declares 594 native imports split across `notcurses-core` and `notcurses-ffi`. **Verified** (`Brutal.NotCurses/Generated/NotCurses.gen.cs`, 594 `[LibraryImport]` attributes, 368 for `notcurses-core` and 226 for `notcurses-ffi`). The managed assembly loaded and reported native version `3.0.17` without a terminal. **Verified** (sample printed `NotCurses.Version: 3.0.17`).

Multiple contexts exist. Direct mode needs a terminal and an entry in the terminfo database. **Verified** (the sample's `NcDirectHandle.Init("xterm-256color")` threw `InvalidOperationException: ncdirect_core_init failed.` under a redirected stdout). Fullscreen mode has the same requirement because initialization queries the terminal. **Unverified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Init` comment, "Throws if the terminal is incompatible").

Visual work does not need a terminal. The sample created a 2x2 RGBA visual and read four pixels back without initializing any terminal handle. **Verified** (sample printed `pixel(0,0)=0xffff0000 pixel(0,1)=0xff00ff00 pixel(1,0)=0xff0000ff pixel(1,1)=0xffffffff`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `NotCurses` | `Brutal.NotCursesApi` | Static class with `Version` and the nested `PInvoke` and `Constants` types. | **Verified** (`Brutal.NotCurses/NotCurses.cs`, `NotCurses.Version`; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, `PInvoke`; `Brutal.NotCurses/Generated/Constants.gen.cs`, `Constants`) |
| `NotCursesHandle` | `Brutal.NotCursesApi` | Fullscreen context. `Init`, `Blit`, `Dispose`, plus 60 generated members for planes, input, rendering, capabilities, and stats. | **Verified** (`Brutal.NotCurses/NotCursesHandle.cs`, `NotCursesHandle`; `Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`) |
| `NcDirectHandle` | `Brutal.NotCursesApi` | Direct context. `Init`, `PutStr`, `Dispose`, plus 68 generated members for inline output, styles, boxes, cursor moves, and image display. | **Verified** (`Brutal.NotCurses/NcDirectHandle.cs`, `NcDirectHandle`; `Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`) |
| `NcPlaneHandle` | `Brutal.NotCursesApi` | One plane: a rectangular cell grid with its own cursor, colors, and z-order. 178 generated members. | **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `NcPlaneHandle`) |
| `NcVisualHandle` | `Brutal.NotCursesApi` | Pixel buffer. `FromRgba` builds one from RGBA8888 bytes, `At` reads a pixel, `Blit` or `RenderFrame` draws it. | **Verified** (`Brutal.NotCurses/NcVisualHandle.cs`, `FromRgba`; `Brutal.NotCurses/Generated/Handles/NcVisualHandle.gen.cs`, `At`) |
| `NcResultException` | `Brutal.NotCursesApi` | Failure result from a generated wrapper, carrying the native function name and result. | **Verified** (`Brutal.NotCurses/NcResultException.cs`) |
| `TimeSpec` | `Brutal.NotCursesApi` | POSIX `timespec` mirror for input timeouts and fade durations. 16 bytes. | **Verified** (`Brutal.NotCurses/TimeSpec.cs`; the sample printed size 16 and offsets 0,8) |
| `NcPalette` | `Brutal.NotCursesApi` | 256 entry RGB palette, 1024 bytes. | **Verified** (`Brutal.NotCurses/Generated/Structs/NcPalette.gen.cs`; the sample printed 1024) |
| `NotCursesOptions`, `NcPlaneOptions`, `NcVisualOptions` | `Brutal.NotCursesApi` | Native option structs for init, plane creation, and blitting. | **Verified** (`Brutal.NotCurses/Generated/Structs/NotCursesOptions.gen.cs`, `NcPlaneOptions.gen.cs`, `NcVisualOptions.gen.cs`) |
| 15 widget handles | `Brutal.NotCursesApi` | `NcReaderHandle`, `NcMenuHandle`, `NcSelectorHandle`, `NcMultiSelectorHandle`, `NcReelHandle`, `NcTabletHandle`, `NcTreeHandle`, `NcTabbedHandle`, `NcTabHandle`, `NcProgBarHandle`, `NcUPlotHandle`, `NcDPlotHandle`, `NcFdPlaneHandle`, `NcSubProcHandle`, `NcFadectxHandle`. | **Verified** (`Brutal.NotCurses/Generated/Handles/`, 19 handle files) |

Every handle is a `readonly struct` over one native pointer. A default value is null, and `IsNull()` reports that. The sample asserted this for five handle types. **Verified** (`Brutal.NotCurses/Generated/Handles/*.gen.cs`, the empty `[InteropHandle]` partial declarations; sample printed `PASS default(NotCursesHandle).IsNull()` and the same for `NcDirectHandle`, `NcPlaneHandle`, `NcVisualHandle`, and `NcReaderHandle`).

## Lifecycle

1. Load the native libraries. The first call to any member that reaches `PInvoke` loads `notcurses-core` and `notcurses-ffi`. **Verified** (sample printed `NotCurses.Version: 3.0.17` with no init call).
2. Choose a context. Call `NotCursesHandle.Init(options)` for fullscreen or `NcDirectHandle.Init(termtype, flags)` for direct output. Both factories return a null-checked handle or throw. **Verified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Init`; `Brutal.NotCurses/NcDirectHandle.cs`, `Init`).
3. Obtain a plane. `NotCursesHandle.StdPlane()` returns the standard plane. `StdDim(out uint2)` also writes its size. `NcPlaneHandle.Create` makes a child plane. `NcDirectHandle` has no plane member. **Verified** (`Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, `StdPlane`, `StdDim`; `Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `Create`).
4. Write content. On a plane use `PutStr`, `PutEgc`, `PutText`, `Printf`, `Hline`, `Box`, or the `StringExtensions` overloads. In direct mode use `PutStr(channels, text)` or the hand-written `PutStr(string)`. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `PutStr`, `PutEgc`, `Printf`; `Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`, `PutStr`; `Brutal.NotCurses/NcDirectHandle.cs`, `PutStr`).
5. Present. Fullscreen mode calls `Render()` to draw the plane stack. Direct mode has no render call, and `Flush()` forwards to `ncdirect_flush`. **Verified** (`Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, `Render`; `Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`, `Flush`).
6. Read input when needed. `Get(out TimeSpec, out NcInput)` waits up to a deadline, `GetNblock` polls, and `GetBlocking` waits forever. All three return a `uint` and do not throw. **Verified** (`Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, `Get`, `GetNblock`, `GetBlocking`).
7. Draw images. `NcVisualHandle.FromRgba` builds a visual from pixels, or a `PInvoke.ncvisual_from_*` import loads one from a file. `NotCursesHandle.Blit` returns the child plane it created. **Verified** (`Brutal.NotCurses/NcVisualHandle.cs`, `FromRgba`; `Brutal.NotCurses/NotCursesHandle.cs`, `Blit`; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, `PInvoke.ncvisual_from_rgba`).
8. Destroy children before the context. `NcPlaneHandle.Destroy`, `FamilyDestroy`, and each widget's `Destroy` release their native objects. `NcVisualHandle.Dispose` calls `Destroy`. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `Destroy`, `FamilyDestroy`; `Brutal.NotCurses/NcVisualHandle.cs`, `Dispose`).
9. Stop the context. `NotCursesHandle.Dispose` and `NcDirectHandle.Dispose` call `Stop`, which calls `notcurses_stop` or `ncdirect_stop`. A non-zero result throws `NcResultException`. **Verified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Dispose`; `Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, `Stop`; `Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`, `Stop`).

Step 4 is the only step the sample reached on the direct side. The sample stops at step 2 because the captured environment is not a terminal. **Verified** (sample printed `BLOCKED direct api: InvalidOperationException: ncdirect_core_init failed.`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [core](core.md) | `Bool8` is the return type of every capability query, `Ptr` and `Ptr<T>` carry pointer parameters, and `ByteSize64` carries EGC byte counts. | **Verified** (`Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`, `CanUtf8`; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, `ncplane_putegc`; `Brutal.NotCurses/TimeSpec.cs`, `Ptr<TimeSpec>` parameters) |
| Uses [interop](interop.md) | Every handle struct is marked `[InteropHandle]`, and the generated wrappers pass the handle as a value through the interop marshaller. | **Verified** (`Brutal.NotCurses/Generated/Handles/*.gen.cs`, `[InteropHandle]`; `Brutal.Interop/InteropHandleMarshaller.cs`) |
| Uses [numerics](numerics.md) | Coordinates and sizes are `int2` and `uint2`, with `x` in the first component. | **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `CursorMove(int2)`; `NcDirectHandle.CursorMove(int2)`) |
| Uses [strings](strings.md) | Plane, reader, and menu text parameters use `RefString8`, and `StringExtensions` encodes managed strings through `ScratchBuffer`. | **Verified** (`Brutal.NotCurses/ScratchBuffer.cs`; `Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `StringExtensions`) |
| Calls native `notcurses-core` and `notcurses-ffi` | 368 and 226 imports. Native binaries come from the `Ahwoo.BRUTAL.NotCurses.Native` dependency, which ships `win-x64`, `linux-x64`, and `osx-arm64` folders. | **Verified** (`Brutal.NotCurses/Generated/NotCurses.gen.cs`; `~/.nuget/packages/ahwoo.brutal.notcurses.native/2026.10.1/runtimes/`) |

## Related pages

- [core](core.md)
- [interop](interop.md)
- [numerics](numerics.md)
- [strings](strings.md)
- [notcurses API](../api/notcurses.md)

## Constraints and gotchas

- A direct-mode or fullscreen context needs a real terminal and a terminfo entry. Under a redirected stdout on Windows, `NcDirectHandle.Init("xterm-256color")` threw `InvalidOperationException` with the message `ncdirect_core_init failed.`. **Verified** (sample run output).
- Visual creation and pixel access do not need a terminal. The sample read a 2x2 visual's four pixels with no context initialized. **Verified** (sample run output).
- The generated wrappers use two different result checks. Status functions throw when the result is not zero, and byte or count functions throw when it is negative. `PutStr` on a plane returns the native count and throws below zero. `CursorEnable` throws on any non-zero result. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `PutStr`; `Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs`, `CursorEnable`).
- Several getters return the raw native result and never throw. `Get`, `GetBlocking`, `GetNblock`, `At`, `Stats`, `StatsAlloc`, and `StatsReset` fall in this group. **Verified** (`Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, the listed members).
- Coordinates are mixed by design. Methods ending in `Yx` take `y` then `x`, and `int2` and `uint2` parameters store `x` in the first component. The generated `out uint2` overloads rebuild the vector as `new uint2(x, y)`. **Verified** (`Brutal.NotCurses/Generated/Handles/NotCursesHandle.gen.cs`, `AtYx`, `StdDim`).
- `Dispose` on both context handles calls `Stop` unconditionally. A second `Dispose` issues a second native stop. **Verified** (`Brutal.NotCurses/NotCursesHandle.cs`, `Dispose`; `Brutal.NotCurses/NcDirectHandle.cs`, `Dispose`).
- The `out` overloads of functions that take an options struct zero that struct before the call. `NcPlaneHandle.Create(out NcPlaneOptions)` therefore passes an all-zero option set, so use the `Ptr<NcPlaneOptions>` overload to supply real values. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `Create`).
- Only the four hand-written factories exist. Widget handles such as `NcMenuHandle` and `NcReaderHandle` have no managed factory and must be created through `NotCurses.PInvoke.ncmenu_create` and similar imports. **Verified** (`Brutal.NotCurses/Generated/Handles/NcMenuHandle.gen.cs`, `NcReaderHandle.gen.cs`, no static create member; `Brutal.NotCurses/Generated/NotCurses.gen.cs`, the `*_create` imports).
- Several generated getters drop a native `int` result and throw when it is non-zero. `NcPlaneHandle.X()`, `Y()`, `AbsX()`, and `AbsY()` discard the coordinate, so a plane at a non-zero coordinate raises `NcResultException`. Use `Yx(out int2)` or `Abs(out int2)` to read coordinates. **Verified** (`Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `X`, `Y`, `AbsX`, `AbsY`, `Yx`).
- `NcVisualHandle.FromRgba` requires at least `rows * cols * 4` bytes and derives the row stride as `cols * 4`. A short span throws `ArgumentException` with the parameter name `rgba`. **Verified** (sample printed `RGBA buffer is 3 bytes but 16 were expected. (Parameter 'rgba')`).
- Managed string overloads encode into a 256-byte stack buffer and fall back to an `ArrayPool<byte>` rent for longer text. The pooled array is returned in `Dispose`. **Verified** (`Brutal.NotCurses/ScratchBuffer.cs`, `ScratchBuffer`, `Dispose`; `Brutal.NotCurses/NcDirectHandle.cs`, `PutStr`).
- `NcPalette` is fixed at 256 channels and 1024 bytes, and `Constants.PALETTESIZE` is 256. The direct-mode `PaletteSize()` value could not be asserted because init failed. **Verified** for the struct and constant (sample printed `NcPalette holds 256 channels of 4 bytes (actual 1024)` and `Constants.PALETTESIZE == 256`). The direct-mode value is **Unverified**.
- The package ships `win-x64`, `linux-x64`, and `osx-arm64` binaries. The package README calls Windows support experimental and says the build omits the multimedia and C++ layers. **Unverified** (`~/.nuget/packages/ahwoo.brutal.notcurses/2026.10.1/README.md`; `Brutal.NotCurses/LICENSES/BRUTAL-NOTCURSES-THIRD-PARTY-NOTICES.txt`).
- The hand-written comments name `Generated/Wrappers.gen.cs`, which does not exist. The generated members live in `Generated/Handles/*.gen.cs`. **Verified** (`Brutal.NotCurses/NotCursesHandle.cs` comment; no such file in the checkout).

## Minimal example

The visual path needs no terminal, so it runs anywhere:

```csharp
byte[] rgba =
[
    0x00, 0x00, 0xFF, 0xFF, // (0,0) red
    0x00, 0xFF, 0x00, 0xFF, // (0,1) green
    0xFF, 0x00, 0x00, 0xFF, // (1,0) blue
    0xFF, 0xFF, 0xFF, 0xFF, // (1,1) white
];

using var visual = NcVisualHandle.FromRgba(rgba, rows: 2, cols: 2);
Check("FromRgba returns a non-null visual", !visual.IsNull());

uint ReadPixel(uint y, uint x)
{
    return visual.At(new uint2(x, y));
}

Check("visual pixel (0,0) is opaque red 0xffff0000", ReadPixel(0, 0) == 0xFFFF0000);
```

The direct path needs a terminal:

```csharp
using var direct = NcDirectHandle.Init("xterm-256color");

var rows = direct.DimY();
var cols = direct.DimX();
var paletteSize = direct.PaletteSize();

direct.PutStr("BRUTAL notcurses direct mode: one line written\n");

Check("direct DimY() > 0", rows > 0);
Check("direct DimX() > 0", cols > 0);
Check($"direct PaletteSize() == 256 (actual {paletteSize})", paletteSize == 256);
```

The full sample also asserts handle nullness, struct sizes and offsets, constants, enum values, and the `NcResultException` message, and it records the direct-mode blocker: [`samples/Docs/DocsNotCurses.cs`](../../samples/Docs/DocsNotCurses.cs). It built with `dotnet build samples/Docs/DocsNotCurses.cs` and ran with `dotnet run samples/Docs/DocsNotCurses.cs`, exit code 0, final line `ALL CHECKS PASSED`. **Verified** (against `Ahwoo.Brutal.NotCurses@2026.10.1`).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| On a real terminal, `NcDirectHandle.DimY()`, `DimX()`, and `PaletteSize()` return values greater than zero and 256 respectively, so the blocked assertions would pass. | The stored terminal dimensions are queried from the terminal, `Constants.PALETTESIZE` and `NcPalette` are fixed at 256, and only the terminal-less environment blocked the run. No terminal run was observed. | medium |
| The 594 declared imports cover the exported surface of the shipped notcurses 3.0.17 binaries. | Every import names one of the two shipped libraries, and the running library reported 3.0.17. No export table was compared. | medium |
| The Windows build behaves like the Linux and macOS builds for plane and widget calls. | The sample exercised only visual calls on Windows, and the README calls Windows support experimental. | low |
