# GLI textures

**Subsystem:** `gli`
**Libraries:** `Brutal.Gli` (`Brutal.GliApi`)
**Sample:** [`samples/Docs/DocsGli.cs`](../../samples/Docs/DocsGli.cs) pinned to `Ahwoo.Brutal.Gli@2026.10.2`

**Package differences:** Pinned `Ahwoo.Brutal.Gli@2026.10.2`: none found.

## Purpose

`Brutal.Gli` binds the native GLI texture library. The managed surface is one handle class, `Gli.Texture`, plus the value types its overloads accept: `Gli.Target`, `Gli.Format`, `Gli.Swizzle`, and `Gli.Swizzles`. **Verified** (`Brutal.Gli/Gli.cs`, `Gli.Texture`, `Brutal.Gli/Types/Target.cs`, `Gli.Target`, `Brutal.Gli/Types/Format.cs`, `Gli.Format`, `Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzle`, `Gli.Swizzles`).

A `Texture` can create its own storage, load a container file, load from a byte buffer, or construct from another `Texture` with a target and format. It reports the texture's shape, format, mip level count, layer count, and face count, hands out pointers into the instance data, and saves the storage to a container file. **Verified** (`Brutal.Gli/Gli.cs`, `Texture` constructors, `Data`, `ImageData`, `ImageSize`, `ImageExtent`, `ImageRowPitch`, `Save`).

The native entry points are declared with `[LibraryImport("gli")]` and are internal. Callers use `Gli.Texture` and the enums. **Verified** (`Brutal.Gli/Gli.cs`, `Gli.PInvoke`).

The sample in `samples/Docs/DocsGli.cs` builds and runs against `Ahwoo.Brutal.Gli@2026.10.2`. **Verified** (`dotnet build samples/Docs/DocsGli.cs` and `dotnet run samples/Docs/DocsGli.cs`, exit 0). Behavior confirmed by running it is verified against that package, not against this checkout. The checkout has no project files. **Verified** (`find` at the repository root: no `.sln`, `.csproj`, or `Directory.*` files).

## Key types

| Type | Role | Source |
| --- | --- | --- |
| `Gli` | Static container for the nested types and the internal native entry points. Declares no public member of its own. | **Verified** (`Brutal.Gli/Gli.cs`, `Gli`) |
| `Gli.Texture` | Handle for one native texture instance. `IDisposable`, finalizer, nullable handle. | **Verified** (`Brutal.Gli/Gli.cs`, `Gli.Texture`) |
| `Gli.Target` | Shape of the storage: 1D, 2D, 3D, rect, cube, and their array forms. | **Verified** (`Brutal.Gli/Types/Target.cs`, `Gli.Target`) |
| `Gli.Format` | Texel format, including compressed block formats and depth/stencil formats. | **Verified** (`Brutal.Gli/Types/Format.cs`, `Gli.Format`) |
| `Gli.Swizzle` | One channel selector: red, green, blue, alpha, zero, or one. | **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzle`) |
| `Gli.Swizzles` | Four channel selectors passed by value to the create constructors. | **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzles`) |
| `GliTargetExtensions` | Predicates and a dimension count for `Gli.Target`. | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions`) |

## Lifecycle

1. Construct a `Texture`. `new Texture()` asks the native library for an empty texture. `new Texture(path)` and `new Texture(ReadOnlySpan<byte>)` load a container from disk or memory. `new Texture(target, format, extent, layers, faces, levels, swizzles)` allocates storage. **Verified** (`Brutal.Gli/Gli.cs`, `Texture` constructors).
2. Check `IsNull()` after a load. The file and memory constructors pass the native result straight through, and a failed load leaves the handle at zero instead of throwing. **Verified** (`Brutal.Gli/Gli.cs`, `Texture(string)`, `Texture(ReadOnlySpan<byte>)`, `IsNull`, `samples/Docs/DocsGli.cs` prints `Missing file handle is null: True`).
3. Write or read the pixels. `Data` returns the start of the instance data and `ImageData(level, layer, face)` returns the start of one image. `ImageRowPitch(level)` gives the byte stride between rows, and the sample strides rows by that value. **Verified** (`Brutal.Gli/Gli.cs`, `Data`, `ImageData`, `ImageRowPitch`, `samples/Docs/DocsGli.cs` strides rows by `ImageRowPitch(0)` and writes through `ImageData(0)`).
4. Optionally save. `Save(filePath)` writes the storage and selects the container from the file extension. The sample writes the same 8x8 RGBA8 storage as `.dds` and `.ktx`, checks that the two files start with different magic numbers (`0x20534444` and `0x58544BAB`), and reloads both with identical payloads. A save whose parent directory does not exist, or whose extension has no writer (`.xyz`), returns `false` without throwing and leaves no file behind. **Verified** (`Brutal.Gli/Gli.cs`, `Save`, `samples/Docs/DocsGli.cs` prints `Container magic: .dds=0x20534444 .ktx=0x58544BAB`, `Extension selects the container: True`, and `Save failure returns false: True`).
5. Dispose. `Dispose` and the finalizer both call the private `Release`, which swaps the handle to zero with `Interlocked.Exchange` and calls the native release only if the old value was non-zero. A second dispose, or a dispose racing the finalizer, cannot release twice. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Release`, `~Texture`, `Dispose`).

Metadata is read lazily and cached in fields on first access. `Data`, `Size`, `Extent`, `Format`, `Layers`, `Levels`, `Faces`, `Target`, `BlockSize`, `BlockExtent`, and `IsCompressed` keep their first result, and re-query native code only while the cached value is still the default (`0`, the zero extent, or `null` for `IsCompressed`). `ImageRowPitch` caches per level in an array sized to `Levels` when the instance is constructed. **Verified** (`Brutal.Gli/Gli.cs`, `Texture` fields, `ImageRowPitch`, `Texture(nint)`).

`BlockSize` and `BlockExtent` describe one texel for an uncompressed format and one compressed block otherwise. The sample reports a `1x1x1` texel block of 4 bytes for RGBA8, and `4x4x1` blocks of 8 bytes for DXT1 and 16 bytes for DXT5, each with `Size` equal to the block count times `BlockSize` (`32` and `64` bytes for 8x8). **Verified** (`Brutal.Gli/Gli.cs`, `Texture.BlockSize`, `Texture.BlockExtent`, `Texture.Size`, `samples/Docs/DocsGli.cs` prints `Uncompressed block: 1x1x1 texel, 4 bytes`, `DXT1: compressed=True block=4x4 texels, 8 bytes, size=32 bytes`, and `DXT5: compressed=True block=4x4 texels, 16 bytes, size=64 bytes`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Numerics` | `int3` carries the extent arguments and return values. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture` extent members, `samples/Docs/DocsGli.cs` builds `new int3(8, 8, 1)`) |
| Uses `Brutal.Core` | `Texture` implements `Brutal.INullable`, and the internal native declarations return `Bool8`. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture`, `PInvoke.iscompressed`, `samples/Docs/DocsGli.cs` reflection line prints `Brutal.INullable, System.IDisposable`) |
| Used by `Brutal.Texture` | The `Brutal.TextureApi.Gli` namespace creates `Gli.Texture` instances, converts to and from `Gli.Format` and `Gli.Target`, and passes `Gli.Swizzles.Identity`. | **Verified** (`Brutal.Texture/Gli/GliConversionUtils.cs`, `GliConversionUtils.ToGliTexture`, `Brutal.Texture/Gli/GliTexture.cs`, `GliTexture`, `Brutal.Texture/Gli/GliTextureLoader.cs`, `GliTextureLoader`) |

The [numerics](numerics.md) and [core](core.md) dependency pages document those types.

## Constraints and gotchas

- Every public member except `IsNull()` and `Dispose` passes the handle to native code without a null check. Use `IsNull()` first. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Data`, `Texture.Levels`, `Texture.Release`).
- The constructor comment states that reading `Levels` on a null handle would dereference a null native pointer. **Unverified** (`Brutal.Gli/Gli.cs`, `Texture(nint)` comment).
- `ImageRowPitch(level)` indexes the per-level cache array directly, so a level at or above `Levels` throws `IndexOutOfRangeException`. On a null handle the array is empty, so every level throws. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.ImageRowPitch`, `Texture(nint)`).
- `default(Gli.Swizzles)` does not mean identity. The field initialisers run only in `new Swizzles()`, which `Identity` calls, so a defaulted struct sets all four channels to `Red`. The sample prints `default(Swizzles): R=Red G=Red B=Red A=Red`. **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Swizzles.R`, `samples/Docs/DocsGli.cs`).
- `Gli.Swizzle.Last` is an alias for `One`, not for `Alpha`. `ChannelLast` is the alias for `Alpha`. **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzle`).
- The pointer from `Data` or `ImageData` points into native storage owned by the instance. It is valid only until `Dispose`, and the class makes no copy. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Data`, `Texture.Release`).
- `Save` chooses the container from the file extension. The same storage saved as `.dds` and `.ktx` produces the DDS and KTX magic numbers, and both files reload with the original payload. **Verified** (`Brutal.Gli/Gli.cs`, `Save`, `samples/Docs/DocsGli.cs` prints `Container magic: .dds=0x20534444 .ktx=0x58544BAB` and `Extension selects the container: True`).
- `Save` returns `false` instead of throwing when it cannot write. A path with a missing parent directory and an extension with no writer both return `false` and create no file. **Verified** (`Brutal.Gli/Gli.cs`, `Save`, `samples/Docs/DocsGli.cs` prints `Save failure returns false: True`).
- Both view constructors share the source texture's storage. Their `Data` pointer equals the source's, their `Size` matches, and a write through either handle is visible through the other. **Verified** (`Brutal.Gli/Gli.cs`, `Texture(Texture, Target, Format, Swizzles)`, `Texture(Texture, Target, Format, long, ..., Swizzles)`, `samples/Docs/DocsGli.cs` prints `Views share the source storage: True`).
- `Faces` reports the `faces` argument passed to the create constructor. Pass 6 for a cube map and 1 otherwise: a cube created with 6 faces reports `Faces=6`, `Size=1536` bytes for 8x8 RGBA8, and six independently addressable faces, while a 2D texture created with 1 reports `Faces=1`. The constructor does not enforce the convention, so a `Cube` created with 1 face reports 1. **Verified** (`Brutal.Gli/Gli.cs`, `Texture(Target, Format, int3, ...)`, `Texture.Faces`, `samples/Docs/DocsGli.cs` prints `Cube: faces=6 size=1536 bytes, each face has distinct storage` and `Cube created with faces=1 reports faces=1: True`).
- `Swizzles` has no validation. Any four `Gli.Swizzle` values, including repeated channels, are passed to native code. **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Swizzles`, `Brutal.Gli/Gli.cs`, `Texture(Target, Format, int3, ...)`, which forwards the struct unchanged).
- `Gli.Format` includes compressed block formats and depth/stencil formats in addition to colour texel formats. **Verified** (`Brutal.Gli/Types/Format.cs`, `Gli.Format`).

## Minimal example

```csharp
const int Width = 8;
const int Height = 8;

var extent = new int3(Width, Height, 1);

using var texture = new Gli.Texture(
    Gli.Target._2D,
    Gli.Format.RGBA8_UNorm_Pack8,
    extent,
    1,
    1,
    1,
    Gli.Swizzles.Identity
);

unsafe
{
    var rowPitch = checked((int)texture.ImageRowPitch(0));
    var pixels = texture.ImageData(0);
    for (var y = 0; y < Height; y++)
    {
        var row = pixels + y * rowPitch;
        for (var x = 0; x < Width; x++)
        {
            row[x * 4 + 0] = (byte)(x * 32);
            row[x * 4 + 1] = (byte)(y * 32);
            row[x * 4 + 2] = 128;
            row[x * 4 + 3] = 255;
        }
    }
}

var path = Path.Combine(Path.GetTempPath(), "DocsGli.dds");
if (!texture.Save(path))
    throw new InvalidOperationException($"Save failed: {path}");
```

The full sample fills every texel, saves the file, loads it back from disk and from memory, and compares the payloads: [`samples/Docs/DocsGli.cs`](../../samples/Docs/DocsGli.cs). It built and ran with `dotnet build samples/Docs/DocsGli.cs` and `dotnet run samples/Docs/DocsGli.cs`. **Verified** (exit code 0, against package `2026.10.2`).

## Related pages

- [numerics](../concepts/numerics.md)
- [core](../concepts/core.md)
- [gli API](../api/gli.md)
- [gli type index](../api/gli.index.md)
- [gli enum members](../api/gli.enums.md)

## Inferences

None
