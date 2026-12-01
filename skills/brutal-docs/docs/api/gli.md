# Brutal.Gli API

**Namespace:** `Brutal.GliApi`
**Library:** `Brutal.Gli`
**Package version:** `2026.10.2` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Gli@2026.10.2`: none found.

The checkout has no project files, so this page documents `Brutal.Gli/` source. **Verified** (`find` at the repository root: no `.sln`, `.csproj`, or `Directory.*` files). `samples/Docs/DocsGli.cs` pins `Ahwoo.Brutal.Gli@2026.10.2`. Results quoted from running it are verified against that package, not against this checkout.

## Hand-written types

### Namespace `Brutal.GliApi`

#### `Gli`

`public static partial class Gli` declares no members outside its nested types. The nested public types are `Texture`, `Format`, `Swizzle`, `Swizzles`, and `Target`. Each has its own entry below.

- **Behavior:** Static container. It declares no public member outside its nested types. The class is `partial` and split across `Gli.cs` for `Texture` and `Types/` for the enums and struct.
- **Native entry points:** `internal static partial class PInvoke` holds the `[LibraryImport("gli")]` declarations. None are public.
- **Verified** (`Brutal.Gli/Gli.cs`, `Gli`, `Gli.PInvoke`, `Brutal.Gli/Types/Format.cs`, `Gli.Format`, `Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzle`, `Gli.Swizzles`, `Brutal.Gli/Types/Target.cs`, `Gli.Target`)

#### `Gli.Format`

Declaration: `public enum Format` in namespace `Brutal.GliApi`.

- **Values:** Uncompressed formats, depth and stencil formats, and compressed block formats. Names encode the channel set (`R`, `RG`, `RGB`, `BGR`, `RGBA`, `BGRA`), a numeric interpretation suffix (`_UNorm`, `_SNorm`, `_UScaled`, `_SScaled`, `_UInt`, `_SInt`, `_SFloat`, `_UFloat`, `_SRGB`) with a bit width where one applies, and a storage suffix (`_PackN` or `_BlockN`).
- **Aliases:** `Undefined` is `0`. `First` equals `RG4_UNorm_Pack8`. `Last` equals `RG3B2_UNorm_Pack8`, the final declared member.
- **Full list:** the enum appendix lists every member with its value. It is linked once at the bottom of this page.
- **Behavior:** The enum is the format argument for `Texture` creation and the value returned by `Texture.Format`. It imposes no constraints of its own. Targets and formats are combined by the caller and passed to native code.
- **Verified** (`Brutal.Gli/Types/Format.cs`, `Gli.Format`, `Brutal.Gli/Gli.cs`, `Texture.Format`, `Texture(Target, Format, int3, ...)`, `samples/Docs/DocsGli.cs` prints `format=RGBA8_UNorm_Pack8` after creation)

Families, with representative members:

| Family | Example members |
| --- | --- |
| Packed low-bit | `RG4_UNorm_Pack8`, `RGBA4_UNorm_Pack16`, `R5G6B5_UNorm_Pack16`, `RGB5A1_UNorm_Pack16`, `RG3B2_UNorm_Pack8` |
| 8-bit channels | `R8_UNorm_Pack8`, `RGB8_SRGB_Pack8`, `BGR8_UInt_Pack8`, `RGBA8_UNorm_Pack8`, `BGRA8_SRGB_Pack8`, `RGBA8_UNorm_Pack32`, `BGR8_SRGB_Pack32` |
| 10:10:10:2 | `RGB10A2_UNorm_Pack32`, `BGR10A2_SInt_Pack32` |
| 16-bit channels | `R16_SFloat_Pack16`, `RG16_UNorm_Pack16`, `RGBA16_UInt_Pack16` |
| 32-bit channels | `R32_SFloat_Pack32`, `RGB32_SInt_Pack32`, `RGBA32_UInt_Pack32` |
| 64-bit channels | `R64_SFloat_Pack64`, `RGBA64_UInt_Pack64` |
| Special floats | `RG11B10_UFloat_Pack32`, `RGB9E5_UFloat_Pack32` |
| Depth and stencil | `D16_UNorm_Pack16`, `D32_SFloat_Pack32`, `S8_UInt_Pack8`, `D24_UNorm_S8_UInt_Pack32` |
| DXT, ATI, BP | `RGB_DXT1_SRGB_Block8`, `RGBA_DXT5_UNorm_Block16`, `R_ATI1N_SNorm_Block8`, `RGBA_BP_SRGB_Block16` |
| ETC and EAC | `RGB_ETC2_UNorm_Block8`, `RGBA_ETC2_SRGB_Block16`, `R_EAC_SNorm_Block8` |
| ASTC | `RGBA_ASTC_4X4_UNorm_Block16`, `RGBA_ASTC_12X12_SRGB_Block16` |
| PVRTC | `RGB_PVRTC1_8X8_UNorm_Block32`, `RGBA_PVRTC2_8X4_SRGB_Block8` |
| Legacy compressed | `RGB_ETC_UNorm_Block8`, `RGB_ATC_UNorm_Block8`, `RGBA_ATCA_UNorm_Block16` |
| Luminance and alpha | `L8_UNorm_Pack8`, `A8_UNorm_Pack8`, `LA16_UNorm_Pack16` |

The full member list is in `Brutal.Gli/Types/Format.cs`. No member carries a comment that states channel order or conversion behavior. **Verified** (`Brutal.Gli/Types/Format.cs`, `Gli.Format`)

#### `Gli.Swizzle`

```csharp
public enum Swizzle
{
    Red,
    Green,
    Blue,
    Alpha,
    Zero,
    One,
    First = Red,
    ChannelFirst = Red,
    ChannelLast = Alpha,
    Last = One,
}
```

- **Values:** `Red`, `Green`, `Blue`, `Alpha`, `Zero`, and `One`. `Zero` and `One` select a constant channel rather than a source channel.
- **Aliases:** `First` and `ChannelFirst` equal `Red`. `ChannelLast` equals `Alpha`. `Last` equals `One`, so `Last` is not the counterpart of `ChannelLast`.
- **Behavior:** Used as the four channel selectors in `Gli.Swizzles`. The enum imposes no combination rules.
- **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzle`, `samples/Docs/DocsGli.cs` prints the swizzle names for `default(Swizzles)` and `Swizzles.Identity`)

#### `Gli.Swizzles`

```csharp
[StructLayout(LayoutKind.Sequential)]
public struct Swizzles()
{
    public Swizzle R = Swizzle.Red;
    public Swizzle G = Swizzle.Green;
    public Swizzle B = Swizzle.Blue;
    public Swizzle A = Swizzle.Alpha;

    public static Swizzles Identity => new Swizzles();
}
```

- **Fields:** `R`, `G`, `B`, `A`, each a `Gli.Swizzle`. The field initialisers run in the declared parameterless constructor, so `new Swizzles()` selects `Red`, `Green`, `Blue`, `Alpha`.
- **Returns (`Identity`):** A new `Swizzles` built by that constructor.
- **Behavior:** Passed by value to `Texture(target, format, extent, layers, faces, levels, swizzles)` and to both view constructors. There is no validation, so repeated or constant channels reach native code unchanged.
- **Size and layout:** 16 bytes, with the four 32-bit enum fields at byte offsets 0, 4, 8, and 12.
- **Ordering:** `default(Swizzles)` bypasses the constructor and zeroes the fields, so all four channels become `Red`. Use `Swizzles.Identity` for the identity swizzle.
- **Behavior with `create`:** Passing `Swizzles.Identity` by value to the create constructor returns a texture that reports the requested target, format, extent, layers, faces, and levels.
- **Verified** (`Brutal.Gli/Types/Swizzle.cs`, `Swizzles`, `Swizzles.Identity`, `Brutal.Gli/Gli.cs`, `Texture(Target, Format, int3, ...)`, `samples/Docs/DocsGli.cs` prints `default(Swizzles): R=Red G=Red B=Red A=Red`, `Swizzles.Identity: R=Red G=Green B=Blue A=Alpha`, `sizeof(Swizzles)=16`, `Swizzles layout: size=16 R=0 G=4 B=8 A=12`, and `Create metadata matches request: True`)

#### `Gli.Target`

```csharp
public enum Target
{
    _1D,
    _1DArray,
    _2D,
    _2DArray,
    _3D,
    Rect,
    RectArray,
    Cube,
    CubeArray,
}
```

- **Values:** `_1D`, `_1DArray`, `_2D`, `_2DArray`, `_3D`, `Rect`, `RectArray`, `Cube`, `CubeArray`. The leading underscore avoids a digit-initial identifier.
- **Behavior:** Passed to the create and view constructors and returned by `Texture.Target`. Shape predicates live in `GliTargetExtensions`, not on the enum.
- **Verified** (`Brutal.Gli/Types/Target.cs`, `Gli.Target`, `Brutal.Gli/Gli.cs`, `Texture.Target`, `samples/Docs/DocsGli.cs` prints `target=_2D` after creation and after reload)

#### `Gli.Texture`

```csharp
[NativeMarshalling(typeof(NativeTextureMarshaller))]
public sealed unsafe class Texture : INullable, IDisposable
```

- **Interfaces:** `Brutal.INullable` and `System.IDisposable`. **Verified** (`Brutal.Gli/Gli.cs`, `Texture`, `samples/Docs/DocsGli.cs` prints `Texture interfaces: Brutal.INullable, System.IDisposable`).
- **Handle:** The private `Impl` field holds the native handle. `IsNull()` returns `Impl == 0`. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Impl`, `Texture.IsNull`).
- **Marshalling:** The class is annotated with `[NativeMarshalling]`, and an internal `NativeTextureMarshaller` converts between `Texture` and the raw handle. **Verified** (`Brutal.Gli/Gli.cs`, `NativeTextureMarshaller`).

##### Constructors

| Signature | Native call | Behavior | Tag |
| --- | --- | --- | --- |
| `Texture()` | `createEmpty` | Creates an empty texture. No failure check. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture()`) |
| `Texture(string filePath)` | `load` with UTF-8 name marshalling | Loads a container file. A failed load yields a null handle instead of an exception. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture(string)`, `PInvoke.load`, `samples/Docs/DocsGli.cs` prints `Missing file handle is null: True` for an absent path) |
| `Texture(ReadOnlySpan<byte> data)` | `loadFromMemory(data, data.Length)` | Loads a container from memory. Same failure rule as the file constructor. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture(ReadOnlySpan<byte>)`, `samples/Docs/DocsGli.cs` reloads the saved file through this constructor) |
| `Texture(Target target, Format format, int3 extent, long layers, long faces, long levels, Swizzles swizzles)` | `create` | Allocates storage. `extent` is width, height, depth. `layers`, `faces`, and `levels` become the values reported by `Layers`, `Faces`, and `Levels`. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture(Target, Format, int3, ...)`, `samples/Docs/DocsGli.cs` creates 8x8x1 at 1/1/1 and reports extent `8x8x1`, size `256` bytes) |
| `Texture(Texture texture, Target target, Format format, long baseLayer, long maxLayer, long baseFace, long maxFace, long baseLevel, long maxLevel, Swizzles swizzles)` | `createFromExistingSubset` | Creates a texture from another texture with base and max layer, face, and level bounds. The doc comment says the target and format may be reinterpreted. Storage is shared with the source. | **Verified** (`Brutal.Gli/Gli.cs`, constructor and `PInvoke.createFromExistingSubset`, `samples/Docs/DocsGli.cs` finds the view `Data` pointer equal to the source's and sees writes in both directions) |
| `Texture(Texture texture, Target target, Format format, Swizzles swizzles)` | `createFromExisting` | Creates a texture from another texture with a target and format. Storage is shared with the source. | **Verified** (`Brutal.Gli/Gli.cs`, constructor and `PInvoke.createFromExisting`, `samples/Docs/DocsGli.cs` finds the view `Data` pointer equal to the source's and sees writes in both directions) |

The `faces` parameter doc comment says to pass 6 for cube maps and 1 otherwise. A cube created with 6 faces reports `Faces=6`, six independently addressable faces, and `Size` covering all six, while a non-cube created with 1 reports `Faces=1`. `Faces` is the constructor argument unchanged: the target does not enforce the count, so a `Cube` created with 1 face reports 1. **Verified** (`Brutal.Gli/Gli.cs`, `Texture(Target, Format, int3, ...)` parameter comment, `Texture.Faces`, `samples/Docs/DocsGli.cs` prints `Cube: faces=6 size=1536 bytes, each face has distinct storage` and `Cube created with faces=1 reports faces=1: True`).

##### Properties

| Member | Type | Behavior | Tag |
| --- | --- | --- | --- |
| `Data` | `byte*` | Start of the instance data. Caches the pointer after the first non-null result. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Data`, `samples/Docs/DocsGli.cs` copies `Size` bytes from it) |
| `Size` | `long` | Memory size of the instance data in bytes. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Size`, run reports `size=256` for 8x8 RGBA8) |
| `Extent` | `int3` | Extent of level 0: width, height, depth. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Extent`, run reports `8x8x1`) |
| `BlockSize` | `long` | Size of one block in bytes. The block is one texel for uncompressed formats and one compressed block otherwise. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.BlockSize`, `samples/Docs/DocsGli.cs` reports 4 bytes for RGBA8 as a one-texel block, and 8 bytes for DXT1 and 16 bytes for DXT5 as 4x4 blocks) |
| `IsCompressed` | `bool` | Whether the format is compressed. Caches the first result, including `false`. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.IsCompressed`, run reports `compressed=False` for RGBA8 and `compressed=True` for DXT1 and DXT5) |
| `BlockExtent` | `int3` | Size of one block in texels. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.BlockExtent`, run reports a `1x1x1` texel block for RGBA8 and a `4x4x1` block for DXT1 and DXT5) |
| `Format` | `Format` | The instance format. Re-queries while the cached value is `Undefined`. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Format`) |
| `Layers` | `long` | Number of layers. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Layers`, run reports `layers=1`) |
| `Levels` | `long` | Number of mip levels. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Levels`, run reports `levels=1`) |
| `Faces` | `long` | Number of faces. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Faces`, run reports `faces=1` for a 2D texture and `faces=6` for a cube created with 6 faces) |
| `Target` | `Target` | The instance target. Re-queries while the cached value is `_1D` (the enum's zero value). | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Target`, run reports `target=_2D` after creation and after reload) |

Each property stores its first result in a field and returns the field while the field still holds the default value. Caching is per instance and is not invalidated. **Verified** (`Brutal.Gli/Gli.cs`, `Texture` fields and property bodies).

##### Methods

| Signature | Returns | Behavior | Tag |
| --- | --- | --- | --- |
| `bool IsNull()` | `bool` | True when the native handle is zero. Does not call native code. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.IsNull`) |
| `void Dispose()` | — | Calls `Release`, then suppresses finalization. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Dispose`) |
| `byte* ImageData(int level, int layer = 0, int face = 0)` | `byte*` | Pointer to the image data of one level, layer, and face. No bounds check and no caching. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.ImageData`, `samples/Docs/DocsGli.cs` writes through the returned pointer) |
| `long ImageSize(int level)` | `long` | Size in bytes of one mip level. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.ImageSize`, run reports `size=256` for level 0) |
| `int3 ImageExtent(int level)` | `int3` | Extent of one mip level, in texels. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.ImageExtent`, run reports `8x8` for level 0) |
| `long ImageRowPitch(int level)` | `long` | Row pitch in bytes for one mip level. Cached per level. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.ImageRowPitch`, the sample strides rows with it) |
| `bool Save(string filePath)` | `bool` | Saves the storage to a file. The container is chosen from the extension. Returns `false` when it cannot write. | **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Save`, `samples/Docs/DocsGli.cs` writes `.dds` and `.ktx` with headers `0x20534444` and `0x58544BAB` and reloads both, and gets `false` for a missing parent directory and for an unsupported `.xyz` extension) |

##### Finalizer and release

`~Texture` calls the private `Release`. `Release` calls `Interlocked.Exchange(ref Impl, 0)` and invokes `PInvoke.release` only when the previous value was non-zero, so `Dispose` racing the finalizer cannot double-free. **Verified** (`Brutal.Gli/Gli.cs`, `~Texture`, `Texture.Release`).

##### Threading and ordering

- Release is atomic. No other member synchronizes. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Release` and the unsynchronized property bodies).
- The cached fields and the per-level row-pitch array are written without synchronization, so concurrent first access can call native code more than once but does not corrupt the handle. **Verified** (`Brutal.Gli/Gli.cs`, `Texture` fields).
- Pointers from `Data` and `ImageData` stay valid only while the instance is alive. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.Data`, `Texture.Release`).

##### Exceptions

- `ImageRowPitch(level)` throws `IndexOutOfRangeException` when `level` is at or above `Levels`, because it indexes the per-level cache array directly. On a null handle the array is empty, so every level throws. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.ImageRowPitch`, `Texture(nint)`).
- No member throws a custom exception type. A failed load produces a null handle. `Save` returns `false` rather than throwing when it cannot write; the sample observes `false` for a missing parent directory and for an unsupported extension. **Verified** (`Brutal.Gli/Gli.cs`, `Texture.IsNull`, `Texture.Save`, `samples/Docs/DocsGli.cs` prints `Save failure returns false: True`).

#### `GliTargetExtensions`

```csharp
public static class GliTargetExtensions
{
    public static int DimensionCount(this Gli.Target target);
    public static bool Is1d(this Gli.Target target);
    public static bool Is2d(this Gli.Target target);
    public static bool Is3d(this Gli.Target target);
    public static bool IsArray(this Gli.Target target);
    public static bool IsCube(this Gli.Target target);
    public static bool IsRect(this Gli.Target target);
}
```

| Method | Returns true or a value for | Tag |
| --- | --- | --- |
| `Is1d` | `_1D`, `_1DArray` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.Is1d`) |
| `Is2d` | `_2D`, `_2DArray`, `Rect`, `RectArray` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.Is2d`) |
| `Is3d` | `_3D` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.Is3d`) |
| `IsArray` | `_1DArray`, `_2DArray`, `CubeArray` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.IsArray`) |
| `IsCube` | `Cube`, `CubeArray` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.IsCube`) |
| `IsRect` | `Rect`, `RectArray` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.IsRect`) |
| `DimensionCount` | `1` for 1D targets, `3` for `_3D`, and `2` for every other target, including `Cube` and `CubeArray` | **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions.DimensionCount`, run prints `_1D=1 _2DArray=2 _3D=3 Cube=2`) |

- **Parameters:** The target to test, passed by value as an extension receiver.
- **Exceptions:** None. Every method compares the enum value and returns a constant.
- **Verified** (`Brutal.Gli/Types/Target.cs`, `GliTargetExtensions`)

## Generated bindings

None. `Brutal.Gli/` contains no `Generated/` or `Generated-Internal/` directory and no `*.gen.cs` file. The native entry points are `[LibraryImport]` partial methods in the internal `Gli.PInvoke` class, which the .NET source generator expands at build time, no generated source is checked in. **Verified** (`Brutal.Gli` directory listing, `Brutal.Gli/Gli.cs`, `Gli.PInvoke`).

## Skipped public types

None. The generated index lists seven types, and every one has an entry above. `Gli.PInvoke` and `Gli.NativeTextureMarshaller` are `internal`, so the index does not list them.

## Full type index

[`gli.index.md`](gli.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Gli --output docs/api/gli.index.md --enums-output docs/api/gli.enums.md --command "python docs/tools/gen_type_index.py Brutal.Gli --output docs/api/gli.index.md --enums-output docs/api/gli.enums.md"`.

Full enum member list with values: [`gli.enums.md`](gli.enums.md).

## Related pages

- [core](../concepts/core.md)
- [numerics](../concepts/numerics.md)

## Inferences

None
