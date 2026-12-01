# Brutal.Sdl.Ttf API

**Namespace:** `Brutal.SdlApi.Ttf`
**Library:** `Brutal.Sdl.Ttf`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Sdl.Ttf@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Sdl.Ttf@2026.10.3`: 21 public package types against 20 checkout types. The one package-only type is the source-generated nested handle `TtfFont.Handle`. No checkout type is absent from the package. The package carries 8 enums with 34 members.

The checkout has no project files, so this page documents `Brutal.Sdl.Ttf/` source and the pinned package. `samples/Docs/DocsSdlTtf.cs` pins `Ahwoo.Brutal.Sdl.Ttf@2026.10.3`. Results quoted from running it are verified against that package, not against this checkout.

## Hand-written types

### Namespace `Brutal.SdlApi.Ttf`

#### `SdlTtf`

```csharp
public static unsafe partial class SdlTtf
{
    internal const string Dll = "SDL3_ttf";
    internal static readonly LogCategory TraceLog;

    public static unsafe partial class PInvoke { }
}
```

- **Behavior:** Static root and namespace container. The hand-written file declares the import name, the `SdlTtf` log category, and the nested `PInvoke` class with its native resolver. The generated partial declarations in the same class add the 115 ergonomic methods.
- **Fields:** `Dll` is the name every generated `[LibraryImport]` imports against. `TraceLog` is `LogCategory.Make("SdlTtf")`, and every generated wrapper calls `TraceLog.Trace()` before its native call.
- **Threading or ordering:** The nested `PInvoke` static constructor runs before the first resolved import. It calls `Sdl.PInvoke.GetVersion()` to load SDL 3, which SDL3_ttf links against, then installs the resolver. No other lock exists on the public surface.
- **Verified** (`Brutal.Sdl.Ttf/SdlTtf.cs`, `SdlTtf.Dll`, `SdlTtf.TraceLog`, `PInvoke` static constructor; `Brutal.Sdl.Ttf/Generated/SdlTtf.PInvoke.gen.cs`, `Version`, `OpenFont`; `Brutal.Sdl.Ttf/Generated/Libraries/SdlTtf.Ergonomic.gen.cs`, `Version`)

#### `SdlTtf.PInvoke`

```csharp
public static unsafe partial class PInvoke
{
    private static nint _nativeHandle;
    private static readonly Lock ResolveLock;

    static PInvoke();
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath);
    private static string[] Candidates();
}
```

- **Behavior:** Hosts 117 `[LibraryImport(Dll, EntryPoint = "TTF_*")]` partial methods, one per native function. The resolver answers only the name `SDL3_ttf` and returns zero for every other name, leaving those to the default resolver.
- **Candidates:** Windows tries `SDL3_ttf.dll` and `SDL3_ttf`. macOS tries `libSDL3_ttf.dylib` and `SDL3_ttf`. Other platforms try `libSDL3_ttf.so.0`, `libSDL3_ttf.so`, and `SDL3_ttf`.
- **Returns:** Resolution caches the first successful `NativeLibrary.Load`. If all candidates fail, it throws `DllNotFoundException` whose message lists each candidate and its OS error.
- **Threading or ordering:** Resolution is serialized by `ResolveLock`, and the cached handle is shared by every entry point in the assembly.
- **Verified** (`Brutal.Sdl.Ttf/SdlTtf.cs`, `Resolve`, `Candidates`, `ResolveLock`; `Brutal.Sdl.Ttf/Generated/SdlTtf.PInvoke.gen.cs`, 117 `EntryPoint = "TTF_*"` declarations)

## Generated bindings

Generator: `Brutal.Sdl.Generate`, named in every generated file header.
Native source: the SDL_ttf 3 C API. The generated files name no header path; the imports and doc comments name `TTF_*` functions and SDL_ttf 3.0.0 and later. The pinned native package `Ahwoo.Brutal.Sdl.Ttf.Native@2026.10.3` ships `SDL3_ttf.dll` file version 3.2.2.0.

Every member under `Brutal.Sdl.Ttf/Generated/` is generated. The only hand-written source file is `Brutal.Sdl.Ttf/SdlTtf.cs`, plus `Brutal.Sdl.Ttf/GlobalUsings.cs`. The generated ergonomic methods are thin wrappers: they call one `PInvoke` method, convert a C `byte` boolean with `!= 0`, and convert a null handle or null surface into `SdlException` for the named factories. **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Constants.gen.cs`, header; `Brutal.Sdl.Ttf/Generated/SdlTtf.PInvoke.gen.cs`, header; `Brutal.Sdl.Ttf/Generated/Libraries/SdlTtf.Ergonomic.gen.cs`, `OpenFont`, `RenderTextSolid`; `Ahwoo.Brutal.Sdl.Ttf.Native@2026.10.3`, `SDL3_ttf.dll` version).

Two raw entry points have no ergonomic wrapper: `PInvoke.GetTextEngine(TtfText*)` and `PInvoke.GetGpuTextDrawData(TtfText*)`. The other 115 imports each have one ergonomic method. **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.PInvoke.gen.cs`, `GetTextEngine`, `GetGpuTextDrawData`; name comparison against `SdlTtf.Ergonomic.gen.cs`).

### Namespace `Brutal.SdlApi.Ttf`

#### `SdlTtf` generated ergonomic surface

The generated partial adds 115 `public static` methods. Every one is listed below by area. The signature of each member is in `Brutal.Sdl.Ttf/Generated/Libraries/SdlTtf.Ergonomic.gen.cs`; the table gives the member name and the behaviour that differs from a one-to-one forward.

| Area | Members |
| --- | --- |
| Lifecycle and version | `Version`, `GetFreeTypeVersion`, `GetHarfBuzzVersion`, `Init`, `Quit`, `WasInit` |
| Font opening and properties | `OpenFont`, `OpenFontIO`, `OpenFontWithProperties`, `CopyFont`, `CloseFont`, `GetFontProperties`, `GetFontGeneration`, `GetNumFontFaces` |
| Font configuration | `SetFontSize`, `SetFontSizeDPI`, `SetFontStyle`, `SetFontOutline`, `SetFontHinting`, `SetFontSDF`, `SetFontWrapAlignment`, `SetFontLineSkip`, `SetFontKerning`, `SetFontDirection`, `SetFontScript`, `SetFontLanguage`, `AddFallbackFont`, `RemoveFallbackFont`, `ClearFallbackFonts` |
| Font queries | `GetFontSize`, `GetFontDPI`, `GetFontStyle`, `GetFontOutline`, `GetFontHinting`, `GetFontSDF`, `GetFontWeight`, `GetFontWrapAlignment`, `GetFontHeight`, `GetFontAscent`, `GetFontDescent`, `GetFontLineSkip`, `GetFontKerning`, `GetFontDirection`, `GetFontScript`, `GetFontFamilyName`, `GetFontStyleName`, `FontIsFixedWidth`, `FontIsScalable`, `FontHasGlyph`, `GetGlyphScript`, `StringToTag`, `TagToString` |
| Glyph access | `GetGlyphImage`, `GetGlyphImageForIndex`, `GetGlyphMetrics`, `GetGlyphKerning` |
| String measurement | `GetStringSize`, `GetStringSizeWrapped`, `MeasureString` |
| Surface rendering | `RenderTextSolid`, `RenderTextSolidWrapped`, `RenderGlyphSolid`, `RenderTextShaded`, `RenderTextShadedWrapped`, `RenderGlyphShaded`, `RenderTextBlended`, `RenderTextBlendedWrapped`, `RenderGlyphBlended`, `RenderTextLCD`, `RenderTextLCDWrapped`, `RenderGlyphLCD` |
| Text engines | `CreateSurfaceTextEngine`, `DrawSurfaceText`, `DestroySurfaceTextEngine`, `CreateRendererTextEngine`, `CreateRendererTextEngineWithProperties`, `DrawRendererText`, `DestroyRendererTextEngine`, `CreateGpuTextEngine`, `CreateGpuTextEngineWithProperties`, `DestroyGpuTextEngine`, `SetGpuTextEngineWinding`, `GetGpuTextEngineWinding` |
| Text objects | `CreateText`, `GetTextProperties`, `SetTextEngine`, `SetTextFont`, `GetTextFont`, `SetTextDirection`, `GetTextDirection`, `SetTextScript`, `GetTextScript`, `SetTextColor`, `SetTextColorFloat`, `GetTextColor`, `GetTextColorFloat`, `SetTextPosition`, `GetTextPosition`, `SetTextWrapWidth`, `GetTextWrapWidth`, `SetTextWrapWhitespaceVisible`, `TextWrapWhitespaceVisible`, `SetTextString`, `InsertTextString`, `AppendTextString`, `DeleteTextString`, `GetTextSize`, `GetTextSubString`, `GetTextSubStringForLine`, `GetTextSubStringsForRange`, `GetTextSubStringForPoint`, `GetPreviousTextSubString`, `GetNextTextSubString`, `UpdateText`, `DestroyText` |

Key signatures:

```csharp
public static int Version()
public static void GetFreeTypeVersion(out int major, out int minor, out int patch)
public static void GetHarfBuzzVersion(out int major, out int minor, out int patch)
public static void Init()
public static void Quit()
public static int WasInit()

public static TtfFont OpenFont(string file, float ptsize)
public static TtfFont OpenFontIO(nint src, bool closeio, float ptsize)
public static TtfFont OpenFontWithProperties(uint props)
public static TtfFont CopyFont(TtfFont existing_font)
public static void CloseFont(TtfFont font)

public static bool GetFontDPI(TtfFont font, out int hdpi, out int vdpi)
public static bool SetFontSizeDPI(TtfFont font, float ptsize, int hdpi, int vdpi)
public static bool GetGlyphMetrics(
    TtfFont font,
    uint ch,
    out int minx,
    out int maxx,
    out int miny,
    out int maxy,
    out int advance
)

public static bool GetStringSize(TtfFont font, string text, nuint length, int* w, int* h)
public static bool GetStringSizeWrapped(TtfFont font, string text, nuint length, int wrap_width, int* w, int* h)
public static bool MeasureString(
    TtfFont font,
    string text,
    nuint length,
    int max_width,
    int* measured_width,
    nuint* measured_length
)

public static SdlSurface* RenderTextSolid(TtfFont font, string text, nuint length, SdlColor fg)
public static SdlSurface* RenderTextBlended(TtfFont font, string text, nuint length, SdlColor fg)
public static SdlSurface* RenderTextShaded(TtfFont font, string text, nuint length, SdlColor fg, SdlColor bg)

public static TtfTextEngine* CreateSurfaceTextEngine()
public static bool DrawSurfaceText(TtfText* text, int x, int y, SdlSurface* surface)
public static void DestroySurfaceTextEngine(TtfTextEngine* engine)

public static TtfText* CreateText(TtfTextEngine* engine, TtfFont font, string text, nuint length)
public static bool GetTextSize(TtfText* text, out int w, out int h)
public static bool GetTextColor(TtfText* text, out byte r, out byte g, out byte b, out byte a)
public static TtfSubString[] GetTextSubStringsForRange(TtfText* text, int offset, int length)
public static void DestroyText(TtfText* text)
```

- **Parameters:** `file` is a UTF-8 file path. `src` is an `SDL_IOStream` pointer, and `closeio` makes the font close that stream when it is disposed. `ptsize` is the point size. `length` is a UTF-8 byte count, and 0 means null-terminated text. `ch` and `glyph_index` are Unicode codepoints and glyph indices. `wrap_width` and `max_width` are pixels.
- **Returns:** The `Open*` and `CopyFont` factories return a non-null `TtfFont` or throw. The `Create*Engine` and `CreateText` factories return non-null raw pointers or throw. The `Render*` members return an `SdlSurface*` the caller owns, or throw. `GetStringSize` and `MeasureString` return the native success flag and write through pointers.
- **Behavior:** Each member forwards to one `PInvoke` method. `GetTextSubStringsForRange` copies the native array into a managed `TtfSubString[]` and frees the native array with `Sdl.PInvoke.Free`. `OpenFontWithProperties` reads the `SdlTtf.Constants.PropFontCreate*` property names (filename, IO stream, IO-stream offset, size, horizontal and vertical DPI, face, existing font); the native factory rejects a set with no source, a missing (zero) size, or an out-of-range face, and the wrapper turns each rejection into `SdlException`. `OpenFontIO` follows `closeio`: true means disposing the font closes the stream, false leaves it for the caller to close with `Sdl.PInvoke.CloseIO`. `SetFontLanguage` accepts `null!` and returns `true`, because the custom string marshaller passes a null pointer and the native side resets to the default language. `AddFallbackFont` compares neither size nor style: it links any non-null font, and a mismatched fallback draws its glyphs at its own point size. The four `RenderText*Wrapped` members return a taller surface than the single-line render, and the solid form's width stays within `wrap_width`. `GetGlyphKerning` and `GetGlyphImageForIndex` write through `out` parameters; the substring navigators `GetPreviousTextSubString` and `GetNextTextSubString` return `false` for a substring whose offset no longer matches its cluster index.
- **Exceptions:** `SdlException` from `Init`, `OpenFont`, `OpenFontIO`, `OpenFontWithProperties`, `CopyFont`, every `Create*` factory, every `Render*` member, and `GetTextSubStringsForRange` when the native call reports failure. The glyph accessors are exceptions to that rule: `GetGlyphImage` and `GetGlyphImageForIndex` forward the native pointer and return null on failure, so callers must null-check them.
- **Threading or ordering:** Most members are documented for the thread that created the font, text object, or engine. The binding adds no thread affinity check.
- **Verified** (`Brutal.Sdl.Ttf/Generated/Libraries/SdlTtf.Ergonomic.gen.cs`, all listed members; `Brutal.Sdl.Ttf/Generated/SdlTtf.PInvoke.gen.cs`, the corresponding imports; `Brutal.Sdl.Ttf/Generated/SdlTtf.Constants.gen.cs`, `PropFontCreate*`; `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs`, `OpenIO`, `CloseIO`; `Brutal.Sdl/Generated/Sdl.Structs.gen.cs`, `SdlIOStreamInterface`; `samples/Docs/DocsSdlTtf.cs`, checks `OpenFontWithProperties without a size throws SdlException`, `the iostream offset property starts the loader at the offset`, `OpenFontIO(closeio: true) opens the font`, `OpenFontIO(closeio: true) leaves the stream open until the font is disposed`, `disposing a font opened with closeio: true closed the custom stream once`, `disposing a font opened with closeio: false leaves its stream open`, `CloseIO called the custom stream's close callback once`, `SetFontLanguage(null!) succeeds`, `AddFallbackFont accepts a fallback of a different style`, `wrapped solid is taller than one line`, `GetGlyphKerning('A', 'V') succeeds`, `GetGlyphImageForIndex on an out-of-range index returns null`, `GetNextTextSubString rejects a stale substring`)

#### `SdlTtf.Constants`

```csharp
public static class Constants
{
    public const int FontWeightThin = 100;
    public const int FontWeightExtraLight = 200;
    public const int FontWeightLight = 300;
    public const int FontWeightNormal = 400;
    public const int FontWeightMedium = 500;
    public const int FontWeightSemiBold = 600;
    public const int FontWeightBold = 700;
    public const int FontWeightExtraBold = 800;
    public const int FontWeightBlack = 900;
    public const int FontWeightExtraBlack = 950;

    public const int StyleNormal = 0;
    public const int StyleBold = 1;
    public const int StyleItalic = 2;
    public const int StyleUnderline = 4;
    public const int StyleStrikethrough = 8;

    public const int SubstringTextStart = 256;
    public const int SubstringLineStart = 512;
    public const int SubstringLineEnd = 1024;
    public const int SubstringTextEnd = 2048;
    public const int SubstringDirectionMask = 255;

    public const string PropFontCreateExistingFont = "SDL_ttf.font.create.existing_font";
    public const string PropFontCreateFaceNumber = "SDL_ttf.font.create.face";
    public const string PropFontCreateFilenameString = "SDL_ttf.font.create.filename";
    public const string PropFontCreateHorizontalDpiNumber = "SDL_ttf.font.create.hdpi";
    public const string PropFontCreateIostreamAutocloseBoolean = "SDL_ttf.font.create.iostream.autoclose";
    public const string PropFontCreateIostreamOffsetNumber = "SDL_ttf.font.create.iostream.offset";
    public const string PropFontCreateIostreamPointer = "SDL_ttf.font.create.iostream";
    public const string PropFontCreateSizeFloat = "SDL_ttf.font.create.size";
    public const string PropFontCreateVerticalDpiNumber = "SDL_ttf.font.create.vdpi";
    public const string PropFontOutlineLineCapNumber = "SDL_ttf.font.outline.line_cap";
    public const string PropFontOutlineLineJoinNumber = "SDL_ttf.font.outline.line_join";
    public const string PropFontOutlineMiterLimitNumber = "SDL_ttf.font.outline.miter_limit";
    public const string PropGpuTextEngineAtlasTextureSize = "SDL_ttf.gpu_text_engine.create.atlas_texture_size";
    public const string PropGpuTextEngineDevice = "SDL_ttf.gpu_text_engine.create.device";
    public const string PropRendererTextEngineAtlasTextureSize = "SDL_ttf.renderer_text_engine.create.atlas_texture_size";
    public const string PropRendererTextEngineRenderer = "SDL_ttf.renderer_text_engine.create.renderer";
}
```

- **Behavior:** Copies the native `TTF_FONT_WEIGHT_*`, `TTF_STYLE_*`, `TTF_SUBSTRING_*`, and `TTF_PROP_*` macro values. The five style constants mirror `TtfFontStyleFlags`. Four substring constants mirror `TtfSubStringFlags`, and `SubstringDirectionMask` is the separate direction mask.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Constants.gen.cs`, `Constants`; 36 `public const` declarations)

#### `TtfFont`

```csharp
[InteropHandle]
public readonly unsafe partial struct TtfFont : IDisposable
{
    public void Dispose();
}
```

- **Behavior:** Wraps one opaque `TTF_Font` pointer. The `[InteropHandle]` source generator adds the `Pointer` property of type `TtfFont.Handle`, `IsNull()`, the `IInteropHandle<Handle,TtfFont>` implementation, and the `[NativeMarshalling]` attribute. `Dispose` returns early on `IsNull()` and otherwise calls `SdlTtf.PInvoke.CloseFont(this)`.
- **Members:** 59 instance methods forward to the static surface: `AddFallback`, `ClearFallbackFonts`, `Close`, `Copy`, `HasGlyph`, `IsFixedWidth`, `IsScalable`, `GetAscent`, `GetDPI`, `GetDescent`, `GetDirection`, `GetFamilyName`, `GetGeneration`, `GetHeight`, `GetHinting`, `GetKerning`, `GetLineSkip`, `GetOutline`, `GetProperties`, `GetSDF`, `GetScript`, `GetSize`, `GetStyle`, `GetStyleName`, `GetWeight`, `GetWrapAlignment`, `GetGlyphImage`, `GetGlyphImageForIndex`, `GetGlyphKerning`, `GetGlyphMetrics`, `GetNumFaces`, `GetStringSize`, `GetStringSizeWrapped`, `MeasureString`, `RemoveFallback`, `RenderGlyphBlended`, `RenderGlyphLCD`, `RenderGlyphShaded`, `RenderGlyphSolid`, `RenderTextBlended`, `RenderTextBlendedWrapped`, `RenderTextLCD`, `RenderTextLCDWrapped`, `RenderTextShaded`, `RenderTextShadedWrapped`, `RenderTextSolid`, `RenderTextSolidWrapped`, `SetDirection`, `SetHinting`, `SetKerning`, `SetLanguage`, `SetLineSkip`, `SetOutline`, `SetSDF`, `SetScript`, `SetSize`, `SetSizeDPI`, `SetStyle`, `SetWrapAlignment`.
- **Disposal:** A `readonly` struct is copyable. Dispose frees the native font but cannot clear the caller's copy, so a second dispose on the same value or a copy frees it twice.
- **Returns:** The instance getters return the same values as the static getters. The instance setters and render methods return the same flags and pointers as the static methods.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Handles.gen.cs`, `TtfFont`, `Dispose`; `Brutal.Sdl.Ttf/Generated/SdlTtf.HandleMethods.gen.cs`, the 59 instance members; `samples/Docs/DocsSdlTtf.cs`, `font.Pointer.Value`, `font.IsNull()`, `Dispose on a default handle is a no-op`)

##### `TtfFont.Handle`

- **Behavior:** Nested value type generated by the `[InteropHandle]` source generator. The package exposes it as a public constructor plus `Value`, `ToString`, `GetHashCode`, `Equals`, and `Deconstruct`. The checkout has no source declaration for it, so it is absent from the generated type index.
- **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Sdl.Ttf --version 2026.10.3 --assembly Brutal.Sdl.Ttf --library Brutal.Sdl.Ttf`, one package-only type `Brutal.SdlApi.Ttf.TtfFont.Handle`; `dotnet run docs/tools/list_public_members.cs -- <package dll>`, the `TtfFont.Handle` rows)

#### `TtfTextEngine`

```csharp
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct TtfTextEngine
{
    public uint version;
    public void* userdata;
    public delegate* unmanaged[Cdecl]<void*, TtfText*, byte> CreateText;
    public delegate* unmanaged[Cdecl]<void*, TtfText*, void> DestroyText;
}
```

- **Behavior:** Native engine header. The surface, renderer, and GPU engines all return a pointer to this struct. The two function pointers are the native callbacks that create and destroy text for the engine.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfTextEngine`)

#### `TtfTextData`

```csharp
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct TtfTextData
{
    public TtfFont font;
    public SdlFColor color;
    public byte needs_layout_update;
    public nint layout;
    public int x;
    public int y;
    public int w;
    public int h;
    public int num_ops;
    public TtfDrawOperation* ops;
    public int num_clusters;
    public TtfSubString* clusters;
    public uint props;
    public byte needs_engine_update;
    public TtfTextEngine* engine;
    public void* engine_text;
}
```

- **Behavior:** Layout record reachable through `TtfText.internal`. It holds the font, float color, position, measured rectangle, draw-operation array, cluster array, property set, and engine state.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfTextData`)

#### `TtfText`

```csharp
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct TtfText
{
    public byte* text;
    public int num_lines;
    public int refcount;
    public TtfTextData* @internal;
}
```

- **Behavior:** Text object returned by `CreateText`. `text` points at the UTF-8 bytes, `num_lines` is the laid-out line count, and `@internal` points at the `TtfTextData` layout. It is a raw pointer type at the API boundary, not an `IDisposable` handle.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfText`; `Brutal.Sdl.Ttf/Generated/Libraries/SdlTtf.Ergonomic.gen.cs`, `CreateText`, `DestroyText`)

#### `TtfGpuAtlasDrawSequence`

```csharp
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct TtfGpuAtlasDrawSequence
{
    public nint atlas_texture;
    public SdlFPoint* xy;
    public SdlFPoint* uv;
    public int num_vertices;
    public int* indices;
    public int num_indices;
    public TtfImageType image_type;
    public TtfGpuAtlasDrawSequence* next;
}
```

- **Behavior:** One entry in the GPU draw list returned by `PInvoke.GetGpuTextDrawData`. Each entry names an atlas texture, vertex arrays, an index array, and the glyph image type.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfGpuAtlasDrawSequence`; `Brutal.Sdl.Ttf/Generated/SdlTtf.PInvoke.gen.cs`, `GetGpuTextDrawData`)

#### `TtfSubString`

```csharp
[StructLayout(LayoutKind.Sequential)]
public partial struct TtfSubString
{
    public TtfSubStringFlags flags;
    public int offset;
    public int length;
    public int line_index;
    public int cluster_index;
    public SdlRect rect;
}
```

- **Behavior:** Describes one substring of a text object. `offset` and `length` are byte positions. `flags` carries the text-start, line-start, line-end, and text-end bits. `rect` is the pixel rectangle. `line_index` and `cluster_index` identify the layout line and the cluster the substring came from; the navigators reject a substring whose `offset` no longer matches `clusters[cluster_index].offset`.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfSubString`; the sample reads `flags`, `offset`, `length`, `line_index`, `cluster_index`, and `rect`, and navigates with `GetPreviousTextSubString` and `GetNextTextSubString`)

#### `TtfFillOperation`

```csharp
[StructLayout(LayoutKind.Sequential)]
public partial struct TtfFillOperation
{
    public TtfDrawCommand cmd;
    public SdlRect rect;
}
```

- **Behavior:** Fill member of `TtfDrawOperation`. `cmd` is `TtfDrawCommand.Fill` and `rect` is the filled rectangle.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfFillOperation`)

#### `TtfCopyOperation`

```csharp
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct TtfCopyOperation
{
    public TtfDrawCommand cmd;
    public int text_offset;
    public TtfFont glyph_font;
    public uint glyph_index;
    public SdlRect src;
    public SdlRect dst;
    public void* reserved;
}
```

- **Behavior:** Copy member of `TtfDrawOperation`. It copies one glyph from `glyph_font` at `glyph_index` from the source rectangle to the destination rectangle. `reserved` is unused.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfCopyOperation`)

#### `TtfDrawOperation`

```csharp
[StructLayout(LayoutKind.Explicit)]
public partial struct TtfDrawOperation
{
    [FieldOffset(0)] public TtfDrawCommand cmd;
    [FieldOffset(0)] public TtfFillOperation fill;
    [FieldOffset(0)] public TtfCopyOperation copy;
}
```

- **Behavior:** Explicit-layout union discriminated by `cmd`. Read `fill` when `cmd` is `TtfDrawCommand.Fill` and `copy` when it is `TtfDrawCommand.Copy`. `Noop` carries no payload.
- **Verified** (`Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfDrawOperation`; `Generated/Enums/TtfDrawCommand.gen.cs`, `Noop`, `Fill`, `Copy`)

#### Enums

```csharp
public enum TtfDirection : uint
public enum TtfDrawCommand : uint
[Flags] public enum TtfFontStyleFlags : uint
public enum TtfGpuTextEngineWinding
public enum TtfHintingFlags
public enum TtfHorizontalAlignment
public enum TtfImageType : uint
[Flags] public enum TtfSubStringFlags : uint
```

- **Behavior:** `TtfDirection` selects left-to-right, right-to-left, top-to-bottom, or bottom-to-top layout, with `Invalid` as zero. `TtfDrawCommand` tags a `TtfDrawOperation`. `TtfFontStyleFlags` combines `Normal`, `Bold`, `Italic`, `Underline`, and `Strikethrough`. `TtfGpuTextEngineWinding` selects clockwise or counter-clockwise triangle winding. `TtfHintingFlags` is a single-value enum, not a flag set, with `Normal`, `Light`, `Mono`, `None`, `LightSubpixel`, and `Invalid`. `TtfHorizontalAlignment` selects `Left`, `Center`, or `Right`. `TtfImageType` reports `Alpha`, `Color`, or `Sdf` glyph images. `TtfSubStringFlags` combines `TextStart`, `LineStart`, `LineEnd`, and `TextEnd`; `SubstringDirectionMask` is a separate constant.
- **Verified** (`Brutal.Sdl.Ttf/Generated/Enums/`, the eight enum files; `Brutal.Sdl.Ttf/Generated/SdlTtf.Constants.gen.cs`, `SubstringDirectionMask`)


## Skipped public types

| Type | Reason |
| --- | --- |
| None | All 20 checkout types and the package-only `TtfFont.Handle` are documented above. |

## Full type index

[`sdl-ttf.index.md`](sdl-ttf.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Sdl.Ttf --output docs/api/sdl-ttf.index.md --enums-output docs/api/sdl-ttf.enums.md`.

Full enum member list with values: [`sdl-ttf.enums.md`](sdl-ttf.enums.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The renderer and GPU text engines follow the same lifecycle as the surface engine. | All three return `TtfTextEngine*`, all text objects come from `CreateText` on that pointer, and every engine has a matching `Destroy*TextEngine`. Only the surface engine was run. | low |


