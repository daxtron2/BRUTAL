# Brutal.Texture.Abstractions API

**Namespace:** `Brutal.TextureApi.Abstractions`
**Library:** `Brutal.Texture.Abstractions`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Texture.Abstractions@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Texture.Abstractions@2026.10.3`: None found.

All public types in this library are hand-written. The library has eleven source files under `Extensions/`, `Format/`, `ITextureImplementations/`, `Layout/` and `Upload/`, with no `Generated/` folder and no `*.gen.cs` file. **Verified** (`Brutal.Texture.Abstractions/` file listing).

Behavior confirmed by the sample is verified against the pinned package, not against this checkout. The sample is `samples/Docs/DocsTextureAbstractions.cs`.

## Hand-written types

### Namespace `Brutal.TextureApi.Abstractions`

#### `BlockCount3`

```csharp
public record struct BlockCount3(int X, int Y, int Z) { }
```

- **Parameters:** `X`, `Y` and `Z` are block counts on each axis.
- **Returns:** a value type with positional record equality.
- **Behavior:** a container only. The type applies no validation and no arithmetic.
- **Verified** (`Brutal.Texture.Abstractions/Layout/BlockCount3.cs`, `BlockCount3`; `samples/Docs/DocsTextureAbstractions.cs` compares `new BlockCount3(2, 2, 1)`).

#### `FormatDescriptor`

```csharp
public readonly record struct FormatDescriptor
{
    [Flags]
    public enum DescriptorFlags
    {
        None = 0,
        PackedBit = 1,
        CompressedBit = 2,
        DepthBit = 4,
        StencilBit = 8,
        PlanarBit = 16,
    }

    public FormatDescriptor(
        DescriptorFlags flags,
        uint blockSizeInBits,
        uint blockWidth,
        uint blockHeight,
        uint blockDepth,
        uint minBlockX,
        uint minBlockY);

    public bool IsBlockCompressed { get; }
    public bool IsPacked { get; }
    public bool IsDepth { get; }
    public bool IsStencil { get; }
    public bool IsPlanar { get; }
    public ByteSize BlockSizeInBytes { get; }
    public TexelCount3 BlockExtent { get; }
    public DescriptorFlags Flags { get; }
    public uint BlockSizeInBits { get; }
    public uint BlockWidth { get; }
    public uint BlockHeight { get; }
    public uint BlockDepth { get; }
    public uint MinBlocksX { get; }
    public uint MinBlocksY { get; }
}
```

- **Parameters:** `flags` sets the predicate bits. `blockSizeInBits` is the bit size of one block. `blockWidth`, `blockHeight` and `blockDepth` are the block extent in texels. `minBlockX` and `minBlockY` are minimum block counts.
- **Returns:** a value type whose record equality covers all stored fields.
- **Behavior:** the constructor stores its arguments without validation. `BlockSizeInBytes` is `BlockSizeInBits >> 3`, so a bit size that is not a multiple of 8 is truncated. `BlockExtent` is `(BlockWidth, BlockHeight, BlockDepth)`. Each `Is*` property tests its flag bit. **Verified** (`Brutal.Texture.Abstractions/Format/FormatDescriptor.cs`, `FormatDescriptor`, `BlockSizeInBytes` and `BlockExtent`; `samples/Docs/DocsTextureAbstractions.cs` checks a 32-bit, 4-byte, 1x1x1 RGBA8 descriptor and a 64-bit, 8-byte, 4x4x1 BC1 descriptor).
- **Threading or ordering:** immutable and safe to share.
- **Exceptions:** none.
- **Verified** (`Brutal.Texture.Abstractions/Format/FormatDescriptor.cs`, members above).

The enum member list with values is in [`texture-abstractions.enums.md`](texture-abstractions.enums.md).

#### `TextureFormatExtensions`

```csharp
public static class TextureFormatExtensions
{
    extension(TextureFormat format)
    {
        public FormatDescriptor Descriptor();
    }
}
```

- **Parameters:** the extension receiver is the `TextureFormat` value.
- **Returns:** the `FormatDescriptor` for that format.
- **Behavior:** a switch maps each handled format to a flag, a bit size and a block extent. The switch covers uncompressed 8-, 16-, 32- and 64-bit formats, packed 16- and 32-bit formats, depth and stencil formats, BCn, ETC2, EAC, ASTC, PVRTC and planar formats. `TextureFormat.Undefined` returns a descriptor with zero block size and a 1x1x1 block. `MinBlocksX` and `MinBlocksY` are always 1. **Verified** (`Brutal.Texture.Abstractions/Extensions/TextureFormatExtensions.cs`, `Descriptor`; `samples/Docs/DocsTextureAbstractions.cs` asserts RGBA8 as 32 bits and BC1 as 64 bits with a 4x4x1 block).
- **Threading or ordering:** each call builds a new value and holds no state. Safe to call concurrently.
- **Exceptions:** `NotImplementedException` when the format has no case. **Verified** (`Extensions/TextureFormatExtensions.cs`, `default` branch).

#### `ImageExtent`

```csharp
public readonly record struct ImageExtent
{
    public ImageExtent(
        TexelCount3 level0ImageTexelDimensions,
        int mipLevel,
        TexelCount3 blockTexelDimensions);

    public BlockCount3 Blocks { get; }
    public TexelCount3 Texels { get; }
    public int Level { get; init; }

    public static BlockCount3 InBlocks(
        TexelCount3 imageTexelDimensions,
        TexelCount3 blockTexelDimensions);
}
```

- **Parameters:** `level0ImageTexelDimensions` is the full-size extent. `mipLevel` is the level index. `blockTexelDimensions` is the texel extent of one block.
- **Returns:** texel and block extents for the requested level.
- **Behavior:** `Texels` is each axis shifted right by `mipLevel`, with no lower clamp. `Blocks` divides each texel axis by the block extent, rounds up and clamps to at least 1. `InBlocks` performs the division, rounding and clamp without a level. **Verified** (`Brutal.Texture.Abstractions/Layout/ImageExtent.cs`, constructor and `InBlocks`; `samples/Docs/DocsTextureAbstractions.cs` reads level 1 as texels `4x4x0`, blocks `4x4x1`, and rounds a 7x5 BC1 image to 2x2 blocks).
- **Threading or ordering:** immutable after construction and safe to share.
- **Exceptions:** the constructor documents `ArgumentOutOfRangeException` for a negative level but has no check. The sample passes `-1` and reads `Level == -1`, texels `0x0x0` and blocks `1x1x1`. **Verified** (`Layout/ImageExtent.cs`, constructor and summary comment; `samples/Docs/DocsTextureAbstractions.cs` negative level assertions).

#### `TextureImageMemoryLayout`

```csharp
public class TextureImageMemoryLayout
{
    public TextureImageMemoryLayout(
        ImageExtent extent,
        ByteSize rowPitch,
        ByteSize blockSizeInBytes);

    public ImageExtent Extent { get; }
    public ByteSize RowPitch { get; }
    public ByteSize RowPadBytes { get; }
    public ByteSize RowExtentBytes { get; }
    public bool IsRowPadded { get; }
}
```

- **Parameters:** `extent` is the level extent, `rowPitch` is the byte distance between row starts, and `blockSizeInBytes` is the byte size of one block.
- **Returns:** a layout object for one mip level.
- **Behavior:** `RowPadBytes` is `RowPitch - Extent.Blocks.X * blockSizeInBytes`. `RowExtentBytes` is `RowPitch - RowPadBytes`, which equals the block width in bytes. `IsRowPadded` is `RowPadBytes > 0`. A `RowPitch` below the row extent wraps the unsigned subtraction, so the constructor does not validate its inputs. **Verified** (`Brutal.Texture.Abstractions/Layout/TextureImageMemoryLayout.cs`, constructor and properties; `samples/Docs/DocsTextureAbstractions.cs` reads zero padding for a packed RGBA8 mip chain and 224 padding bytes for the `Defaults.Uncompressed` layout).
- **Threading or ordering:** immutable after construction. Safe to share.
- **Exceptions:** none.

#### `TextureMemoryLayout`

```csharp
public class TextureMemoryLayout
{
    public TextureMemoryLayout(ITexture texture);

    public FormatDescriptor Descriptor { get; }

    public TextureImageMemoryLayout ImageLayout(int level);
}
```

- **Parameters:** `texture` supplies the format, the largest extent, the level count and each level's row pitch. `level` is the zero-based mip level.
- **Returns:** `Descriptor` is `texture.Format.Descriptor()`. `ImageLayout` returns the layout for one level.
- **Behavior:** the constructor reserves one `Lazy<TextureImageMemoryLayout>` per level. The first `ImageLayout` call for a level builds and caches it. Each layout uses `new ImageExtent(texture.Extent, level, descriptor.BlockExtent)`, `texture.RowPitch(level)` and `descriptor.BlockSizeInBytes`. **Verified** (`Brutal.Texture.Abstractions/Layout/TextureMemoryLayout.cs`, constructor and `ImageLayoutForLevel`; `samples/Docs/DocsTextureAbstractions.cs` checks reference equality for repeated calls and reads the layout for all four levels).
- **Threading or ordering:** the `Lazy` instances are created with `LazyThreadSafetyMode.ExecutionAndPublication`, so the first access per level is thread-safe. **Verified** (`Layout/TextureMemoryLayout.cs`, `new Lazy<TextureImageMemoryLayout>(..., true)`).
- **Exceptions:** `ImageLayout` throws `ArgumentOutOfRangeException` when `level` is negative or at least `texture.LevelCount`. **Verified** (`Layout/TextureMemoryLayout.cs`, `ImageLayout` range check).

#### `GenericTexture`

```csharp
public class GenericTexture : ITexture
{
    public struct CreateInfo
    {
        public required TextureFormat Format;
        public required TexelCount3 Extent;
        public required int LayerCount;
        public required int LevelCount;
        public required int FaceCount;
        public required bool IsCubemap;
        public required bool IsArray;
        public required int DimensionCount;
    }

    public struct CreateImageRange
    {
        public required ByteSize StartByteOffset;
        public required ByteSize ByteLength;
        public required ByteSize RowPitch;
    }

    public unsafe GenericTexture(
        CreateInfo info,
        ByteSize memAllocSize,
        ReadOnlySpan<CreateImageRange> imageRanges = new());

    public unsafe GenericTexture(ITexture texture);

    public static class Defaults
    {
        public static GenericTexture Uncompressed(
            TextureFormat format,
            int2 extent,
            int levels = 1,
            int layers = 1,
            int faces = 1);

        public static GenericTexture RGB8UNorm(int2 extent);

        public static GenericTexture RGBA8UNorm(int2 extent);
    }

    public unsafe Span<byte> Data { get; }
    public unsafe Span<byte> ImageData(int level, int layer, int face);

    public TexelCount3 Extent { get; }
    public int Width { get; }
    public int Height { get; }
    public int Depth { get; }
    public TextureFormat Format { get; }
    public int LayerCount { get; }
    public int LevelCount { get; }
    public int FaceCount { get; }
    public bool IsCubemap { get; }
    public bool IsArray { get; }
    public int DimensionCount { get; }

    public ByteSize RowPitch(int level);
    public void Destroy();
}
```

- **Parameters:** `CreateInfo` declares the format and the texture counts. `memAllocSize` is the allocation in bytes. `imageRanges` holds one `CreateImageRange` per level, layer and face. `CreateImageRange` gives the image's start offset, byte length and row pitch.
- **Returns:** a `GenericTexture` that owns its native allocation.
- **Behavior:** the constructor rejects a zero `LevelCount`, `LayerCount` or `FaceCount` with `TextureException`. It allocates `memAllocSize` zeroed bytes through `Mem.AllocZeroed`. With one level, one layer and one face and no ranges, it requires `memAllocSize` to be a multiple of `X * Y * Z` and sets the image row pitch to `memAllocSize / Z / Y`. Otherwise it requires exactly `LevelCount * LayerCount * FaceCount` ranges in level, layer, face order. It then sums `blockCountX * blockCountY * blockCountZ * BlockSizeInBytes` over all levels and throws `TextureException` when `memAllocSize` is smaller. **Verified** (`Brutal.Texture.Abstractions/ITextureImplementations/GenericTexture.cs`, constructor and `BuildImageMemoryRanges`; `samples/Docs/DocsTextureAbstractions.cs` checks zeroed memory, four ranges totaling 340 bytes, an undersized allocation and a single-level size that is not a multiple of the extent volume).
- **Returns of members:** `Data` spans the whole allocation. `ImageData` spans one image using the range for `(level, layer, face)`. `Width`, `Height` and `Depth` read `Extent.X`, `Extent.Y` and `Extent.Z`. **Verified** (`ITextureImplementations/GenericTexture.cs`, `Data`, `ImageData`, `Width`, `Height`, `Depth`; `samples/Docs/DocsTextureAbstractions.cs` reads spans of 256, 64, 16 and 4 bytes).
- **Behavior of the copy constructor:** `GenericTexture(ITexture)` allocates and copies `texture.Data` with `Mem.AllocAndCopy`. It then records each image's offset as `ImageData(...)` minus the start of `texture.Data`, plus `texture.RowPitch(level)`. **Verified** (`ITextureImplementations/GenericTexture.cs`, second constructor and `BuildImageMemoryRangesFromTextureMips`).
- **Behavior of `Defaults`:** `RGB8UNorm` and `RGBA8UNorm` create one level, one layer and one face of an 8-bit format with no row padding. `Uncompressed` sets `IsArray` when `layers > 1` and `IsCubemap` when `faces == 6`, rejects a block-compressed format, and builds `levels` ranges whose `RowPitch` is the level's total byte length. Its `MakeInfo` helper hard-codes `LevelCount`, `LayerCount` and `FaceCount` to 1, so `levels` above 1 produces a range count mismatch and throws `TextureException`. **Verified** (`ITextureImplementations/GenericTexture.cs`, `Defaults` and `MakeInfo`; `samples/Docs/DocsTextureAbstractions.cs` asserts the multi-level throw and prints `pitch0=256 rowPad0=224`).
- **Threading or ordering:** no synchronization. `Data` and `ImageData` return spans over the same allocation, so concurrent writes to overlapping ranges race. `Destroy` has no disposed flag.
- **Exceptions:** the constructor throws `TextureException` as described. `RowPitch` throws `ArgumentOutOfRangeException` when `level` is negative or at least `LevelCount`. **Verified** (`ITextureImplementations/GenericTexture.cs`, constructor and `RowPitch`; `samples/Docs/DocsTextureAbstractions.cs` range assertion).
- **Verified** (`Brutal.Texture.Abstractions/ITextureImplementations/GenericTexture.cs`, all members above; `samples/Docs/DocsTextureAbstractions.cs` runs the default and multi-level paths).

#### `StageUploadRegions`

```csharp
public class StageUploadRegions
{
    public List<StagingRegion> StageBufferRegions = [];
    public List<UploadRegion> CopyToImageRegions = [];
    public ByteSize RequiredBufferSizeBytes;
}
```

- **Parameters:** the type has no constructor. `UploadRegions.Build` fills the three public fields.
- **Returns:** the combined copy plan.
- **Behavior:** `StageBufferRegions` holds the copies out of the texture. `CopyToImageRegions` holds the copies from the staging buffer to images. `RequiredBufferSizeBytes` is the end offset of the last staging region, or zero when there are no regions. **Verified** (`Brutal.Texture.Abstractions/Upload/StageUploadRegions.cs`, fields; `Upload/UploadRegions.cs`, `minimumRequiredBytes`; `samples/Docs/DocsTextureAbstractions.cs` prints `requiredBuffer=340`).
- **Threading or ordering:** the lists are mutable and have no synchronization.
- **Exceptions:** none.

#### `StagingRegion`

```csharp
public class StagingRegion
{
    public ByteSize SourceStartOffset;
    public ByteSize DestinationOffset;
    public ByteSize SizeInBytes;
    public int RowWidthInBlocks;
    public ByteSize BlockSizeBytes;
    public required ByteSize RowPitch;
}
```

- **Parameters:** all members are public fields. `RowPitch` is a required member and must be set by an object initializer.
- **Returns:** one source-to-staging copy.
- **Behavior:** `SourceStartOffset` is relative to `ITexture.Data`. `DestinationOffset` is relative to the staging buffer. `SizeInBytes` is the byte length copied. `RowWidthInBlocks`, `BlockSizeBytes` and `RowPitch` describe the row layout. `RowPitch` is supplied, never derived. A KTX v1-style 5x5 RGB8 texture whose rows are padded from 15 to 16 bytes stages with 5 blocks, a 3-byte block size and a 16-byte pitch, so `RowPitch` exceeds `RowWidthInBlocks * BlockSizeBytes`. **Verified** (`Brutal.Texture.Abstractions/Upload/StagingRegion.cs`, fields; `Upload/UploadRegions.cs`, `UpdateStageRegion`; `Brutal.Texture/Ktx/KtxTexture.cs`, `IsRow4BytePadded`; `samples/Docs/DocsTextureAbstractions.cs` reads source 0, destination 0, size 340, 8 blocks, 4 bytes per block and pitch 32, then reads the padded 5x5 staging region).
- **Threading or ordering:** mutable and unsynchronized.
- **Exceptions:** none. Construction without `RowPitch` is a compile-time error. **Verified** (`Brutal.Texture.Abstractions/Upload/StagingRegion.cs`, `required` modifier; `samples/Docs/DocsTextureAbstractions.cs` checks the reflection-visible `RequiredMemberAttribute`).

#### `UploadRegion`

```csharp
public class UploadRegion
{
    public ByteSize BufferOffset;
    public int BaseLayer { get; set; }
    public int LayerCount { get; set; }
    public int BaseLevel { get; set; }
}
```

- **Parameters:** `BufferOffset` is a public field. The three layer and level members are settable properties.
- **Returns:** one copy from the staging buffer into a slice of the destination image.
- **Behavior:** the region covers `LayerCount` array layers or cube faces starting at `BaseLayer`, inside mip level `BaseLevel`. **Verified** (`Brutal.Texture.Abstractions/Upload/UploadRegion.cs`, members; `Upload/UploadRegions.cs`, `NewUploadRegion` and the `LayerCount` increment; `samples/Docs/DocsTextureAbstractions.cs` prints one region per level with offsets 0, 256, 320 and 336).
- **Threading or ordering:** mutable and unsynchronized.
- **Exceptions:** none.

#### `UploadRegions`

```csharp
public class UploadRegions
{
    public enum Mode
    {
        BatchUploadRegions,
        UploadRegionPerImage,
    }

    public static StageUploadRegions Build(ITexture texture);
    public static StageUploadRegions Build(
        ITexture texture,
        int firstLevel,
        int maximumLevelCount,
        Mode mode = Mode.BatchUploadRegions);
}
```

- **Parameters:** `texture` is the source texture. `firstLevel` is the first level to include. `maximumLevelCount` caps the number of levels. `mode` selects region grouping.
- **Returns:** a `StageUploadRegions` with the staging regions, upload regions and required buffer size.
- **Behavior:** the builder walks levels, then layers, then faces, from `firstLevel`. It re-bases the output level as `level - firstLevel`. Each image read advances through `texture.ImageData`. It aligns each new upload region's buffer offset to the least common multiple of 4 and the block size. `BatchUploadRegions` starts a new upload region when the level changes, so all layers and faces of a level share a region. `UploadRegionPerImage` starts a new region for every image. Contiguous mip levels still merge into a single staging region, so the not-squashed behavior applies only to the image-copy list. **Verified** (`Brutal.Texture.Abstractions/Upload/UploadRegions.cs`, `BuildInternal`, `NewUploadRegion`, `CalculateLcm4AndTexelBlockSize`; `samples/Docs/DocsTextureAbstractions.cs` gets four upload regions in both modes for four single-image levels, prints re-based levels `0,1` for a two-level subset, and sees one 340-byte staging copy span all four levels).
- **Threading or ordering:** each `Build` call creates its own builder instance and lists, so separate calls do not share state. No other synchronization.
- **Exceptions:** `ArgumentOutOfRangeException` when `firstLevel >= texture.LevelCount` or `maximumLevelCount <= 0`. **Verified** (`Upload/UploadRegions.cs`, `Build` range checks; `samples/Docs/DocsTextureAbstractions.cs` asserts both).

For a 3D texture, `ImageData(level, layer, face)` is called once per layer and face and the same span is reused for each depth slice while the source offset advances by the span length. **Verified** (`Upload/UploadRegions.cs`, `depthSlices` loop).

## Generated bindings

None. All eleven source files are hand-written, with no generated file and no generated folder. **Verified** (`Brutal.Texture.Abstractions/` file listing).

## Skipped public types

None. All sixteen public type declarations in the type index are documented above, including the three nested types of `GenericTexture` and the two nested enums.

## Full type index

[`texture-abstractions.index.md`](texture-abstractions.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Texture.Abstractions --output docs/api/texture-abstractions.index.md --enums-output docs/api/texture-abstractions.enums.md --command "python docs/tools/gen_type_index.py Brutal.Texture.Abstractions --output docs/api/texture-abstractions.index.md --enums-output docs/api/texture-abstractions.enums.md"`.

Full enum member list with values: [`texture-abstractions.enums.md`](texture-abstractions.enums.md).

## Related pages

- [core](../concepts/core.md)
- [memory](../concepts/memory.md)
- [numerics](../concepts/numerics.md)
- [texture abstractions](../concepts/texture-abstractions.md)

## Inferences

None.
