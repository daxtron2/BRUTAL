# Brutal.Stb API

**Namespace:** `Brutal.StbApi`
**Library:** `Brutal.Stb`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Stb@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Stb@2026.10.3`: none found.

The checkout has no project files, so this page documents `Brutal.Stb/` source and the pinned package. `samples/Docs/DocsStb.cs` pins `Ahwoo.Brutal.Stb@2026.10.3`, `Ahwoo.Brutal.Strings@2026.10.2`, and `Ahwoo.Brutal.Numerics@2026.10.2`. Results quoted from running it are verified against that package, not against this checkout.

## Hand-written types

### Namespace `Brutal.StbApi`

#### `Stb`

```csharp
public static partial class Stb
```

- **Behavior:** Static container for every decode, encode, probe, and failure-reason entry point. The class is `partial` because the nested `DataType` enum is declared in a second file. It declares no state and no constructor.
- **Native entry points:** `internal static partial class PInvoke` holds the `[LibraryImport("stb")]` declarations. None of them are public.
- **Verified** (`Brutal.Stb/Stb.cs`, `Stb`, `Stb.PInvoke`, `Brutal.Stb/DataType.cs`, `Stb.DataType`)

Decode members:

```csharp
public static unsafe StbImage8 Load(string fileName, int desiredChannels = 0)
public static unsafe StbImage8 LoadFromMemory(ReadOnlySpan<byte> buffer, int desiredChannels = 0)
public static unsafe StbImage16 Load16(string fileName, int desiredChannels = 0)
public static unsafe StbImage16 Load16FromMemory(ReadOnlySpan<byte> buffer, int desiredChannels = 0)
public static unsafe StbImageF LoadF(string fileName, int desiredChannels = 0)
public static unsafe StbImageF LoadFFromMemory(ReadOnlySpan<byte> buffer, int desiredChannels = 0)
```

- **Parameters:** `fileName` is a file path, marshalled as UTF-8. `buffer` holds a complete encoded image. `desiredChannels` of 0 keeps the channel count of the source, and `desiredChannels` of 1 to 4 requests a fixed output channel count.
- **Returns:** An image struct whose `Channels` is `desiredChannels` when that argument is non-zero and the source channel count otherwise.
- **Behavior:** Each member calls one native function, then constructs the image struct from the returned pointer and the four native outputs. A null pointer is stored without a check. On failure the struct holds a null pointer and reports zero width, zero height, and zero channels.
- **Exceptions:** `ArgumentOutOfRangeException` when `desiredChannels` is negative or greater than 4. The check runs before the native call.
- **Threading or ordering:** No synchronization. Each call allocates its own native buffer.
- **Verified** (`Brutal.Stb/Stb.cs`, `Load`, `LoadFromMemory`, `Load16`, `Load16FromMemory`, `LoadF`, `LoadFFromMemory`, `ValidateDesiredChannels`, `samples/Docs/DocsStb.cs` prints `[ok] desiredChannels=3 sets channel count: 3`, `[ok] desiredChannels=-1 throws`, `[ok] missing file returns a null image`, `[ok] Load16FromMemory sample equals byte*257: 8224`)

`desiredChannels` 1 requests grey and 2 requests grey plus alpha. `LoadFromMemory` decoding a neutral RGBA source returns one grey sample per pixel for 1, and grey then alpha for 2; for colour input the grey sample stays between the smallest and largest source component of its pixel. **Verified** (`Brutal.Stb/Stb.cs`, `ValidateDesiredChannels` comment, `samples/Docs/DocsStb.cs` prints `[ok] desiredChannels=1 reports 1 channel: 1`, `[ok] desiredChannels=1 gives the grey value of a neutral pixel: 0 mismatched samples`, `[ok] desiredChannels=2 reports 2 channels: 2`, `[ok] desiredChannels=2 stores grey then alpha: 0 mismatched pixels`, `[ok] desiredChannels=1 grey stays between the source components: 0 pixels outside the component range`).

PNG encode members:

```csharp
public static bool WritePng(
    string fileName,
    int width,
    int height,
    int channels,
    ReadOnlySpan<byte> data,
    int rowStrideInBytes = 0
)

public static bool WritePng(string fileName, StbImage8 image)
```

- **Parameters:** `fileName` is the output path, marshalled as UTF-8. `width`, `height`, and `channels` describe the rectangle. `data` points at the top-left pixel. `rowStrideInBytes` is the byte distance from the start of one row to the start of the next, and 0 means `width * channels`.
- **Returns:** `true` when the native writer reports success, `false` otherwise.
- **Behavior:** Pixels are written from left to right and top to bottom, with `channels` interleaved 8-bit samples per pixel. PNG output keeps the component count of the input. The stride argument allows writing a sub-rectangle of a larger buffer. The `StbImage8` overload passes `image.Width * image.Channels` as the stride. The data span is passed to native code without a length check. The remarks give the channel order as 1 = Y, 2 = YA, 3 = RGB, 4 = RGBA. The sample confirms the 3- and 4-channel orders. **Unverified** for the 1- and 2-channel orders (`Brutal.Stb/Stb.cs`, `WritePng` remarks).
- **Threading or ordering:** The call is synchronous and reads `data` before it returns. It writes one file at `fileName`.
- **Exceptions:** None raised by the library.
- **Verified** (`Brutal.Stb/Stb.cs`, `WritePng` and its remarks, `samples/Docs/DocsStb.cs` prints `[ok] WritePng with the default stride returns true`, `[ok] default stride assumes width*channels`, `[ok] PNG keeps the 3 input components: 3`, `[ok] WritePng returns false for an unwritable path`)

BMP, TGA, and HDR encode members:

```csharp
public static bool WriteBmp(string fileName, int width, int height, int channels, ReadOnlySpan<byte> data)
public static bool WriteBmp(string fileName, StbImage8 image)

public static bool WriteTga(string fileName, int width, int height, int channels, ReadOnlySpan<byte> data)
public static bool WriteTga(string fileName, StbImage8 image)

public static bool WriteHdr(string fileName, int width, int height, int channels, ReadOnlySpan<float> data)
public static bool WriteHdr(string fileName, StbImageF image)
```

- **Parameters:** The same rectangle description as `WritePng`. `data` for HDR is one `float` per channel. No member accepts a row stride.
- **Returns:** `true` when the native writer reports success, `false` otherwise.
- **Behavior:** `WriteBmp` and `WriteTga` take 8-bit interleaved samples. `WriteHdr` takes linear float samples and writes three channels, so alpha is dropped. The image overloads pass `image.Width`, `image.Height`, `image.Channels`, and `image.AsSpan()`.
- **Threading or ordering:** Synchronous. Each call writes one file.
- **Exceptions:** None raised by the library.
- **Verified** (`Brutal.Stb/Stb.cs`, `WriteBmp`, `WriteTga`, `WriteHdr`, `samples/Docs/DocsStb.cs` prints `[ok] WriteBmp(image) returns true`, `[ok] WriteTga(image) returns true`, `[ok] TGA payload matches the source pixels`, `[ok] WriteHdr returns true`, `[ok] HDR file reports 3 channels: 3`)

The `WriteBmp` remarks state that BMP output expands Y to RGB and does not output alpha. The sample found a 32-bit BGRA file that reloads with four channels and the generated alpha values intact. Record the sample result. **Known discrepancy** (`Brutal.Stb/Stb.cs`, `WriteBmp` remarks, `samples/Docs/DocsStb.cs` prints `[ok] BMP reload reports 4 channels: 4` and `[ok] BMP keeps alpha and restores top-down order`).

The Y-expansion part of the remark holds: a one-channel BMP reloads with three channels, and red, green, and blue all equal the input Y. **Verified** (`Brutal.Stb/Stb.cs`, `WriteBmp` remarks, `samples/Docs/DocsStb.cs` prints `[ok] mono BMP reload reports 3 channels: 3` and `[ok] mono BMP expands Y into R, G, and B: 0 mismatched pixels`).

Monochrome HDR input is replicated across the three written channels: a one-channel float image reloads with three channels whose red, green, and blue samples are identical and match the input Y within RGBE precision. **Verified** (`Brutal.Stb/Stb.cs`, `WriteHdr` remarks, `samples/Docs/DocsStb.cs` prints `[ok] mono HDR reload reports 3 channels: 3` and `[ok] mono HDR replicates Y into R, G, and B: 0 mismatched pixels`).

JPEG encode members:

```csharp
public static bool WriteJpg(
    string fileName,
    int width,
    int height,
    int channels,
    ReadOnlySpan<byte> data,
    int quality
)

public static bool WriteJpg(string fileName, StbImage8 image, int quality)
```

- **Parameters:** The same rectangle description as `WritePng`, plus `quality` from 1 (lowest) to 100 (highest). `quality` has no default value.
- **Returns:** `true` when the native writer reports success, `false` otherwise.
- **Behavior:** Writes baseline JPEG. Alpha is ignored, and a reloaded file has three channels. The image overload passes `image.AsSpan()` and forwards `quality`.
- **Threading or ordering:** Synchronous. Each call writes one file.
- **Exceptions:** None raised by the library.
- **Verified** (`Brutal.Stb/Stb.cs`, `WriteJpg`, `samples/Docs/DocsStb.cs` prints `[ok] WriteJpg(image, 90) returns true`, `[ok] JPEG drops alpha and reports 3 channels: 3`)

The remarks state that progressive JPEG is not written. The sample walks the encoded file's marker segments up to the start of scan and finds a baseline `SOF0` frame (`0xFFC0`) and no progressive `SOF2` frame. **Verified** (`Brutal.Stb/Stb.cs`, `WriteJpg` remarks, `samples/Docs/DocsStb.cs` prints `[ok] JPEG frame is baseline SOF0: 0xFFC0` and `[ok] JPEG has no progressive SOF2 frame: 0xFFC0`).

Probe members:

```csharp
public static bool IsHdr(string fileName)
public static bool IsHdrFromMemory(ReadOnlySpan<byte> buffer)
public static bool Is16Bit(string fileName)
public static bool Is16BitFromMemory(ReadOnlySpan<byte> buffer)
```

- **Parameters:** A file path or a byte buffer holding encoded image data.
- **Returns:** `true` when the data carries the tested property, `false` otherwise.
- **Behavior:** `IsHdr` tests for a Radiance RGBE header. `Is16Bit` tests whether the encoded data is 16-bit per channel. Both have a buffer counterpart.
- **Threading or ordering:** Synchronous and read-only.
- **Exceptions:** None raised by the library.
- **Verified** (`Brutal.Stb/Stb.cs`, `IsHdr`, `IsHdrFromMemory`, `Is16Bit`, `Is16BitFromMemory`, `samples/Docs/DocsStb.cs` prints `[ok] IsHdrFromMemory on PNG is false`, `[ok] Is16BitFromMemory on PNG is false`, `[ok] HDR is detected by IsHdr`)

Failure member:

```csharp
public static unsafe bool TryGetFailureReason([NotNullWhen(true)] out string? failureReason)
```

- **Parameters:** `failureReason` receives the reason text.
- **Returns:** `true` when the native reason string is non-null and non-empty, `false` otherwise.
- **Behavior:** Reads the native last-failure state and decodes it with `Utf8.GetString`. When the native function returns a null pointer, `failureReason` is set to null. When nothing has failed, `failureReason` is null or empty and the return is `false`. The member takes no image or file argument.
- **Threading or ordering:** The native state carries no handle, so the result describes the most recent failed native call.
- **Exceptions:** None raised by the library.
- **Verified** (`Brutal.Stb/Stb.cs`, `TryGetFailureReason`, `samples/Docs/DocsStb.cs` prints `[ok] TryGetFailureReason reports the load failure: Unable to open file`)

#### `Stb.DataType`

```csharp
public enum DataType
{
    _8Bit,
    _16Bit,
    Float,
}
```

- **Values:** `_8Bit` is 0, `_16Bit` is 1, and `Float` is 2. The declaration has no explicit underlying type and no explicit member values.
- **Behavior:** Tags a channel width. No member of `Brutal.Stb` reads or returns it. `Brutal.Texture` maps `TextureFormat` to it with `ToStbDataType` and uses it as `LoadSettings.ForceDataType` to choose between `Load`, `Load16`, and `LoadF`.
- **Verified** (`Brutal.Stb/DataType.cs`, `Stb.DataType`, `Brutal.Texture/Stb/StbDataTypeExtensions.cs`, `ToStbDataType`, `Brutal.Texture/Stb/StbTextureLoader.cs`, `LoadSettings.ForceDataType`, `Loader`)

#### `StbImage8`

```csharp
public readonly unsafe struct StbImage8(byte* inData, int inWidth, int inHeight, int inChannels)
    : INullable,
        IDisposable
```

Members:

```csharp
public readonly byte* Data;
public readonly int Width;
public readonly int Height;
public readonly int Channels;

public Span<byte> AsSpan()
public Span<T> AsSpan<T>()
    where T : IVector<T, byte>
public void Dispose()
public bool IsNull()
```

- **Parameters:** The public primary constructor takes the data pointer, width, height, and channel count, and stores them in the fields without validation.
- **Behavior:** `Data` points at the top-left pixel of a native allocation with `Width * Height * Channels` elements, stored as interleaved bytes with no padding. `AsSpan()` returns a span of that length over the native memory. `AsSpan<T>()` reinterprets the same memory as `Width * Height` vectors. `Dispose()` calls `Stb.PInvoke.stbi_image_free` on `Data` and keeps no disposed flag. `IsNull()` returns `Data == null`.
- **Threading or ordering:** No synchronization. A span remains valid until `Dispose`, and the struct makes no copy.
- **Exceptions:** `AsSpan<T>()` throws `InvalidOperationException` when `T.ComponentCount` differs from `Channels`.
- **Verified** (`Brutal.Stb/StbImage8.cs`, `StbImage8`, `AsSpan`, `AsSpan<T>()`, `Dispose`, `IsNull`, `samples/Docs/DocsStb.cs` prints `[ok] AsSpan length is width*height*channels: 128`, `[ok] AsSpan<byte4> length is pixel count: 32`, `[ok] AsSpan<byte4> rejects a 3-channel image`)

#### `StbImage16`

```csharp
public readonly unsafe struct StbImage16(ushort* inData, int inWidth, int inHeight, int inChannels)
    : INullable,
        IDisposable
```

Members:

```csharp
public readonly ushort* Data;
public readonly int Width;
public readonly int Height;
public readonly int Channels;

public Span<ushort> AsSpan()
public Span<T> AsSpan<T>()
    where T : IVector<T, ushort>
public void Dispose()
public bool IsNull()
```

- **Behavior:** The same shape as `StbImage8` with `ushort` samples. `AsSpan()` covers `Width * Height * Channels` samples. `AsSpan<T>()` requires a vector whose component type is `ushort` and whose component count equals `Channels`.
- **Threading or ordering:** No synchronization. Spans alias native memory until `Dispose`.
- **Exceptions:** `InvalidOperationException` from `AsSpan<T>()` on a component-count mismatch.
- **Verified** (`Brutal.Stb/StbImage16.cs`, `StbImage16`, `AsSpan`, `AsSpan<T>()`, `Dispose`, `IsNull`, `samples/Docs/DocsStb.cs` prints `[ok] Load16FromMemory channel count: 4`)

#### `StbImageF`

```csharp
public readonly unsafe struct StbImageF(float* inData, int inWidth, int inHeight, int inChannels)
    : INullable,
        IDisposable
```

Members:

```csharp
public readonly float* Data;
public readonly int Width;
public readonly int Height;
public readonly int Channels;

public Span<float> AsSpan()
public Span<T> AsSpan<T>()
    where T : IVector<T, float>
public void Dispose()
public bool IsNull()
```

- **Behavior:** The same shape as `StbImage8` with `float` samples. Samples decoded from 8-bit sources are sRGB-to-linear converted. `AsSpan<T>()` requires a vector whose component type is `float` and whose component count equals `Channels`.
- **Threading or ordering:** No synchronization. Spans alias native memory until `Dispose`.
- **Exceptions:** `InvalidOperationException` from `AsSpan<T>()` on a component-count mismatch.
- **Verified** (`Brutal.Stb/StbImageF.cs`, `StbImageF`, `AsSpan`, `AsSpan<T>()`, `Dispose`, `IsNull`, `samples/Docs/DocsStb.cs` prints `[ok] LoadFFromMemory converts sRGB to linear: actual=0.047775757 expected=0.047775757`)

## Generated bindings

None. Every file in `Brutal.Stb/` is hand-written and carries no auto-generated header. The native declarations in `Stb.PInvoke` are hand-written `[LibraryImport("stb")]` partial methods. **Verified** (`Brutal.Stb/` listing, `Brutal.Stb/Stb.cs`, `Stb.PInvoke`).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All five index declarations are documented above. |

## Full type index

| Type | Namespace | Kind | Source |
| --- | --- | --- | --- |
| [`Stb`](#stb) | `Brutal.StbApi` | static class | `Brutal.Stb/DataType.cs`, `Brutal.Stb/Stb.cs` |
| [`Stb.DataType`](#stbdatatype) | `Brutal.StbApi` | enum | `Brutal.Stb/DataType.cs` |
| [`StbImage8`](#stbimage8) | `Brutal.StbApi` | struct | `Brutal.Stb/StbImage8.cs` |
| [`StbImage16`](#stbimage16) | `Brutal.StbApi` | struct | `Brutal.Stb/StbImage16.cs` |
| [`StbImageF`](#stbimagef) | `Brutal.StbApi` | struct | `Brutal.Stb/StbImageF.cs` |

This is the complete public surface of `Brutal.Stb`. **Verified** (`python docs/tools/gen_type_index.py Brutal.Stb` lists five types).

[`stb.index.md`](stb.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Stb --output docs/api/stb.index.md --enums-output docs/api/stb.enums.md`.

Full enum member list with values: [`stb.enums.md`](stb.enums.md).

## Inferences

None
