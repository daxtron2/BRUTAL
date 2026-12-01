# stb image decode and encode

**Subsystem:** `stb`
**Libraries:** `Brutal.Stb` (`Brutal.StbApi`)
**Sample:** [`samples/Docs/DocsStb.cs`](../../samples/Docs/DocsStb.cs) pinned to `Ahwoo.Brutal.Stb@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Stb@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Stb@2026.10.3`: none found.

## Purpose

`Brutal.Stb` binds a native library named `stb` for image decode and encode. Decode reads a file or a byte buffer into an owned pixel buffer with 8-bit, 16-bit, or 32-bit float channels. Encode writes PNG, BMP, TGA, HDR, or JPEG from a caller-supplied pixel span. **Verified** (`Brutal.Stb/Stb.cs`, `Stb.Load`, `Stb.Load16`, `Stb.LoadF`, `Stb.WritePng`, `Stb.WriteBmp`, `Stb.WriteTga`, `Stb.WriteHdr`, `Stb.WriteJpg`).

The managed surface is one static class `Stb` and three image structs, `StbImage8`, `StbImage16`, and `StbImageF`. All native declarations are hand-written `[LibraryImport("stb")]` members of an internal nested class, `Stb.PInvoke`. **Verified** (`Brutal.Stb/Stb.cs`, `Stb.PInvoke`, `Brutal.Stb/StbImage8.cs`, `StbImage8`).

Decode returns native memory that the caller owns. The image struct exposes the pointer, the dimensions, and the channel count, hands out spans over that memory, and frees it in `Dispose`. **Verified** (`Brutal.Stb/StbImage8.cs`, `StbImage8.Data`, `StbImage8.AsSpan`, `StbImage8.Dispose`).

Encode requires a file name. No overload accepts a destination buffer or a `Stream`, and `PInvoke` declares no in-memory writer. The sample therefore encodes to a temporary file, reads the bytes back with `File.ReadAllBytes`, and decodes them with `LoadFromMemory`. **Verified** (`Brutal.Stb/Stb.cs`, `Stb.WritePng`, `Stb.PInvoke`, `samples/Docs/DocsStb.cs`).

Load failure does not throw. A failed decode returns an image whose `Data` is null, and a failed write returns `false`. `Stb.TryGetFailureReason` reports the reason for the most recent native failure. **Verified** (`Brutal.Stb/Stb.cs`, `Stb.TryGetFailureReason`, `samples/Docs/DocsStb.cs` prints `[ok] missing file returns a null image` and `[ok] TryGetFailureReason reports the load failure: Unable to open file`).

The library ships `stb_image` 2.30 and `stb_image_write` 1.16 at commit `f58f558`, and only those two headers are compiled in. **Unverified** (`Brutal.Stb/LICENSES/BRUTAL-STB-THIRD-PARTY-NOTICES.txt`).

The checkout has no project files, so this page documents `Brutal.Stb/` source and the pinned package. The sample built and ran with exit code 0 against `Ahwoo.Brutal.Stb@2026.10.3`. Behavior confirmed by that run is verified against the package, not against this checkout. **Verified** (`dotnet build samples/Docs/DocsStb.cs`, `dotnet run samples/Docs/DocsStb.cs`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Stb` | `Brutal.StbApi` | Static class with the decode, encode, probe, and failure-reason entry points. | **Verified** (`Brutal.Stb/Stb.cs`, `Stb`) |
| `Stb.DataType` | `Brutal.StbApi` | Enum tagging channel width: `_8Bit`, `_16Bit`, `Float`. No member of `Brutal.Stb` uses it. | **Verified** (`Brutal.Stb/DataType.cs`, `Stb.DataType`, with no reference in `Stb.cs`, `StbImage8.cs`, `StbImage16.cs`, or `StbImageF.cs`) |
| `StbImage8` | `Brutal.StbApi` | Decode result with one byte per channel. Read-only struct over native memory, `IDisposable`, `INullable`. | **Verified** (`Brutal.Stb/StbImage8.cs`, `StbImage8`) |
| `StbImage16` | `Brutal.StbApi` | Decode result with one `ushort` per channel. | **Verified** (`Brutal.Stb/StbImage16.cs`, `StbImage16`) |
| `StbImageF` | `Brutal.StbApi` | Decode result with one `float` per channel. | **Verified** (`Brutal.Stb/StbImageF.cs`, `StbImageF`) |

## Lifecycle

1. Decode with a width-specific entry point. `Load` and `LoadFromMemory` return `StbImage8`, `Load16` and `Load16FromMemory` return `StbImage16`, and `LoadF` and `LoadFFromMemory` return `StbImageF`. `desiredChannels` is validated in managed code against the range 0 to 4 before the native call. **Verified** (`Brutal.Stb/Stb.cs`, `Load`, `LoadFromMemory`, `Load16`, `Load16FromMemory`, `LoadF`, `LoadFFromMemory`, `ValidateDesiredChannels`).
2. Check `IsNull()` before reading. The three load families pass the native pointer straight into the struct constructor, so an allocation failure, a corrupt file, or a missing file produces a struct with a null `Data` field instead of an exception. The tested 8-bit path leaves width, height, and channel count at zero. **Verified** (`Brutal.Stb/Stb.cs`, `Load`, `Brutal.Stb/StbImage8.cs`, `IsNull`, `samples/Docs/DocsStb.cs` prints `[ok] null image has zero dimensions` and `[ok] null image AsSpan is empty: 0`).
3. Read the pixels. `Data` is the address of the top-left pixel. `AsSpan()` covers `Width * Height * Channels` elements, and `AsSpan<T>()` covers `Width * Height` vectors when `T.ComponentCount` equals `Channels`. **Verified** (`Brutal.Stb/StbImage8.cs`, `AsSpan`, `samples/Docs/DocsStb.cs` prints `[ok] AsSpan length is width*height*channels: 128` and `[ok] AsSpan<byte4> length is pixel count: 32`).
4. Encode or probe. Each writer has a raw overload taking width, height, channel count, and a span, plus a convenience overload taking an image struct. `IsHdr` and `Is16Bit` answer from a file, and `IsHdrFromMemory` and `Is16BitFromMemory` answer from a buffer. **Verified** (`Brutal.Stb/Stb.cs`, `WritePng`, `WriteBmp`, `WriteTga`, `WriteHdr`, `WriteJpg`, `IsHdr`, `Is16Bit`).
5. Dispose the image exactly once. `Dispose` calls `stbi_image_free` on `Data` with no null check and no disposed flag. Disposing a null image is safe. **Verified** (`Brutal.Stb/StbImage8.cs`, `Dispose`, `samples/Docs/DocsStb.cs` prints `[ok] Dispose on a null image does not throw`).

Decode fills a native buffer with a fixed layout. Pixels are stored as scanlines from top to bottom and from left to right, each pixel holds `Channels` interleaved samples, and there is no padding between pixels or between scanlines. The sample writes rows with a padded stride and decodes them back to a contiguous `Width * Height * Channels` span. **Verified** (`Brutal.Stb/Stb.cs`, `Load` remarks on interleaved components and absence of padding, `samples/Docs/DocsStb.cs` prints `[ok] every RGBA byte round-trips: 0 mismatched bytes` and `[ok] no padding between decoded scanlines`).

Encoding takes a read-only span whose first element is the top-left pixel of a left-to-right, top-to-bottom rectangle. `WritePng` accepts a row stride so a sub-rectangle of a larger buffer can be written. The sample encodes a 4-channel buffer padded by four bytes per row and a 3-channel buffer, and both decode to the same bytes. **Verified** (`Brutal.Stb/Stb.cs`, `WritePng`, `rowStrideInBytes`, `samples/Docs/DocsStb.cs` prints `[ok] every RGBA byte round-trips: 0 mismatched bytes` and `[ok] PNG keeps RGB values`).

The writer remarks give the channel order as 1 = Y, 2 = YA, 3 = RGB, 4 = RGBA. The sample writes one-channel BMP and HDR data, whose reloaded files hold the Y value in all three colour channels, and writes three- and four-channel data. The two-channel YA order is not tested. **Verified** for 1 = Y (`samples/Docs/DocsStb.cs` prints `[ok] mono BMP expands Y into R, G, and B: 0 mismatched pixels` and `[ok] mono HDR replicates Y into R, G, and B: 0 mismatched pixels`). **Unverified** for 2 = YA (`Brutal.Stb/Stb.cs`, `WritePng` remarks).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [`Brutal.Strings`](strings.md) | `TryGetFailureReason` decodes the native reason pointer with `Utf8.GetString`. | **Verified** (`Brutal.Stb/Stb.cs`, `TryGetFailureReason`) |
| Uses [`Brutal.Core`](core.md) | The image structs implement `Brutal.INullable`, and the native writers return `Bool32`, which converts to `bool` implicitly. | **Verified** (`Brutal.Stb/StbImage8.cs`, `StbImage8`, `Brutal.Stb/Stb.cs`, `PInvoke.stbi_write_png`) |
| Uses [`Brutal.Numerics`](numerics.md) | `AsSpan<T>()` is constrained to `IVector<T, TElement>`, so `byte4`, `ushort3`, and `float4` can view a decode result as vectors. | **Verified** (`Brutal.Stb/StbImage8.cs`, `AsSpan<T>()`, `samples/Docs/DocsStb.cs` calls `AsSpan<byte4>()`) |
| Used by `Brutal.Texture` | `Brutal.TextureApi.Stb.Loader` calls `Load`, `Load16`, `LoadF`, the memory variants, `IsHdr`, `Is16Bit`, and `TryGetFailureReason`. `StbTexture8`, `StbTexture16`, and `StbTextureF` wrap the image structs and dispose them in `FreeNativeResources`. `Stb.DataType` selects the decode width in `LoadSettings.ForceDataType`. The [texture](texture.md) page documents that loader surface. | **Verified** (`Brutal.Texture/Stb/StbTextureLoader.cs`, `Loader`, `Brutal.Texture/Stb/StbTexture8.cs`, `FreeNativeResources`, `Brutal.Texture/Stb/StbDataTypeExtensions.cs`, `ToStbDataType`) |

## Related pages

- [strings](strings.md)
- [numerics](numerics.md)
- [core](core.md)
- [stb API](../api/stb.md)
- [stb type index](../api/stb.index.md)
- [stb enum members](../api/stb.enums.md)

## Constraints and gotchas

- A `desiredChannels` outside 0 to 4 throws `ArgumentOutOfRangeException` before the native call. The check rejects negative values and values above 4. **Verified** (`Brutal.Stb/Stb.cs`, `ValidateDesiredChannels`, `samples/Docs/DocsStb.cs` prints `[ok] desiredChannels=-1 throws` and `[ok] desiredChannels=5 throws`).
- `Channels` is the output channel count, not the source count. When `desiredChannels` is non-zero, the struct stores that number and the native source count is read into a local and discarded. Ask an RGBA PNG for 3 channels and `Channels` is 3 with alpha dropped. **Verified** (`Brutal.Stb/Stb.cs`, `Load`, `Load16`, `LoadF`, `samples/Docs/DocsStb.cs` prints `[ok] desiredChannels=3 sets channel count: 3`).
- `desiredChannels` 1 requests greyscale and 2 requests greyscale plus alpha. `LoadFromMemory` decoding a neutral RGBA source with R = G = B returns one sample per pixel holding exactly that grey value for 1, and two samples per pixel holding grey followed by the source alpha for 2. For colour input the single grey sample stays between the smallest and largest source component of each pixel. **Verified** (`samples/Docs/DocsStb.cs` prints `[ok] desiredChannels=1 gives the grey value of a neutral pixel: 0 mismatched samples`, `[ok] desiredChannels=2 stores grey then alpha: 0 mismatched pixels`, and `[ok] desiredChannels=1 grey stays between the source components: 0 pixels outside the component range`).
- No member reports the source channel count. **Verified** (`Brutal.Stb/Stb.cs`, every load entry point passes `channelsInFile` as a native output into a local variable only).
- A failed decode returns a null image with zero width, height, and channel count. No load entry point throws for a missing file or corrupt bytes. **Verified** (`samples/Docs/DocsStb.cs` prints `[ok] missing file returns a null image`, `[ok] corrupt buffer returns a null image`).
- A failed write returns `false`. The sample gets `false` from `WritePng` for a path in a directory that does not exist. **Verified** (`Brutal.Stb/Stb.cs`, `WritePng`, `samples/Docs/DocsStb.cs` prints `[ok] WritePng returns false for an unwritable path`).
- `TryGetFailureReason` takes no image argument. It reads native state that carries no handle, so the string describes the most recent failed native call. **Verified** (`Brutal.Stb/Stb.cs`, `TryGetFailureReason`, `PInvoke.stbi_failure_reason`).
- `AsSpan<T>()` throws `InvalidOperationException` when `T.ComponentCount` differs from `Channels`. The message names both counts. **Verified** (`Brutal.Stb/StbImage8.cs`, `AsSpan<T>()`, `samples/Docs/DocsStb.cs` prints `[ok] AsSpan<byte4> rejects a 3-channel image`).
- The image structs are copyable value types that share one pointer and carry no disposed flag. `Dispose` frees the pointer unconditionally, so dispose one copy only and do not read spans after disposal. **Verified** (`Brutal.Stb/StbImage8.cs`, `Data`, `Dispose`).
- Spans from `AsSpan` and `AsSpan<T>` alias native memory. They are valid until `Dispose` and the library makes no copy. **Verified** (`Brutal.Stb/StbImage8.cs`, `AsSpan`, which constructs a `Span` over `Data`).
- Float decode converts 8-bit source samples from sRGB to linear with `pow(sample / 255, 2.2)`. The sample decodes the same PNG twice: the byte value 64 becomes `0.047775757`, the value of `pow(64 / 255.0, 2.2)`. **Verified** (`samples/Docs/DocsStb.cs` prints `[ok] LoadFFromMemory converts sRGB to linear: actual=0.047775757 expected=0.047775757`).
- In the sample, 16-bit decode of an 8-bit PNG scales samples by 257: byte 32 becomes 8224 and byte 255 becomes 65535. **Verified** (`samples/Docs/DocsStb.cs` prints `[ok] Load16FromMemory sample equals byte*257: 8224`).
- The `WritePng` stride argument of 0 means `width * channels`. The sample encodes with the default and with an explicit padded stride, and both decode to the source pixels. **Verified** (`Brutal.Stb/Stb.cs`, `WritePng`, `samples/Docs/DocsStb.cs` prints `[ok] default stride assumes width*channels`).
- `WritePng` keeps the component count of the input data. Encoding a 3-channel span produces a file that decodes with `Channels == 3`. **Verified** (`samples/Docs/DocsStb.cs` prints `[ok] PNG keeps the 3 input components: 3`).
- The writers do not check that the span is long enough for `width * height * channels`. A short span is passed to native code as-is. **Verified** (`Brutal.Stb/Stb.cs`, `WritePng`, `WriteBmp`, `WriteTga`, `WriteJpg`, none of which read `data.Length`).
- `WriteBmp` takes 8-bit data only and has no stride argument. Its comment states that BMP output does not include alpha. **Known discrepancy:** the sample writes a 32-bit BGRA BMP, and reloading it yields four channels with the generated alpha values intact. Record the sample result, not the comment. **Verified** (`Brutal.Stb/Stb.cs`, `WriteBmp` remarks, `samples/Docs/DocsStb.cs` prints `[ok] BMP reload reports 4 channels: 4` and `[ok] BMP keeps alpha and restores top-down order`).
- A one-channel BMP input is expanded to RGB in the file format. The file reloads with three channels, and red, green, and blue hold the input Y value for every pixel. **Verified** (`samples/Docs/DocsStb.cs` prints `[ok] mono BMP reload reports 3 channels: 3` and `[ok] mono BMP expands Y into R, G, and B: 0 mismatched pixels`).
- `WriteHdr` takes `ReadOnlySpan<float>` and its output reloads with three channels. A reloaded HDR sample matches the linear input to RGBE precision. **Verified** (`Brutal.Stb/Stb.cs`, `WriteHdr` remarks, `samples/Docs/DocsStb.cs` prints `[ok] HDR file reports 3 channels: 3` and `[ok] HDR sample is within RGBE precision`).
- One-channel HDR input is replicated across the three written channels. The file reloads with three channels, and red, green, and blue are identical and equal the input Y within RGBE precision. **Verified** (`Brutal.Stb/Stb.cs`, `WriteHdr` remarks, `samples/Docs/DocsStb.cs` prints `[ok] mono HDR reload reports 3 channels: 3` and `[ok] mono HDR replicates Y into R, G, and B: 0 mismatched pixels`).
- `WriteJpg` has no default quality. The quality argument is required on both overloads, and JPEG output reloads with three channels. **Verified** (`Brutal.Stb/Stb.cs`, `WriteJpg`, `samples/Docs/DocsStb.cs` prints `[ok] JPEG drops alpha and reports 3 channels: 3`).
- JPEG output is baseline, not progressive: the encoded file contains a `SOF0` frame marker (`0xFFC0`) and no `SOF2` marker. **Verified** (`Brutal.Stb/Stb.cs`, `WriteJpg` remarks, `samples/Docs/DocsStb.cs` prints `[ok] JPEG frame is baseline SOF0: 0xFFC0` and `[ok] JPEG has no progressive SOF2 frame: 0xFFC0`).
- Native settings for PNG compression level and TGA RLE are not bound. The public API offers no way to change them. **Verified** (`Brutal.Stb/Stb.cs`, `Stb.PInvoke`, which declares no global variable access).
- File name parameters are marshalled as UTF-8 through `StringMarshalling.Utf8`. **Verified** (`Brutal.Stb/Stb.cs`, `PInvoke.stbi_load`, `PInvoke.stbi_write_png`).
- `Stb.DataType` is declared by this library but no member of `Brutal.Stb` uses it. Consumers use it as a decode-width selector. **Verified** (`Brutal.Stb/DataType.cs`, `Stb.DataType`, `Brutal.Texture/Stb/StbTextureLoader.cs`, `LoadSettings.ForceDataType`).

## Minimal example

Excerpt from [`samples/Docs/DocsStb.cs`](../../samples/Docs/DocsStb.cs). `Check` is a local helper that prints one line per assertion.

```csharp
var encoded = Stb.WritePng(pngPath, Width, Height, Channels, padded, rowStride);
Check("WritePng returns true", encoded);
Check("encoded file exists", File.Exists(pngPath), pngPath);
var pngBytes = File.ReadAllBytes(pngPath);

using var decoded = Stb.LoadFromMemory(pngBytes);
Check("LoadFromMemory is not null", decoded.IsNotNull());
Check("decoded width", decoded.Width == Width, decoded.Width.ToString());
Check("decoded height", decoded.Height == Height, decoded.Height.ToString());
Check("decoded channel count", decoded.Channels == Channels, decoded.Channels.ToString());
```

The full sample generates an 8x4 RGBA image, encodes it with a four-byte row pad, decodes the bytes, and compares every pixel. It also covers requested channel counts (including 1 and 2), 16-bit and float decode, failure returns, HDR, BMP (including one-channel input), TGA, and JPEG output: [`samples/Docs/DocsStb.cs`](../../samples/Docs/DocsStb.cs). It ran with `dotnet run samples/Docs/DocsStb.cs`, printing 78 `[ok]` lines, `0 failure(s)`, and exit code 0. **Verified** (run against `Ahwoo.Brutal.Stb@2026.10.3`).

## Inferences

None
