# Texture abstractions

**Subsystem:** `texture-abstractions`
**Libraries:** `Brutal.Texture.Abstractions` (`Brutal.TextureApi.Abstractions`)
**Sample:** [`samples/Docs/DocsTextureAbstractions.cs`](../../samples/Docs/DocsTextureAbstractions.cs) pinned to `Ahwoo.Brutal.Texture.Abstractions@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Texture.Abstractions@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Texture.Abstractions@2026.10.3`: None found.

Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

The library turns a `TextureFormat` value into block and bit-size facts through `FormatDescriptor`. **Verified** (`Brutal.Texture.Abstractions/Extensions/TextureFormatExtensions.cs`, `TextureFormatExtensions.Descriptor`).

It computes how each mip level of an `ITexture` is laid out in memory: texel extent, block extent, row pitch and row padding. **Verified** (`Brutal.Texture.Abstractions/Layout/TextureMemoryLayout.cs`, `TextureMemoryLayout.ImageLayout`).

It supplies `GenericTexture`, a CPU-side `ITexture` that allocates its own zeroed memory and tracks the byte range of every level, layer and face. **Verified** (`Brutal.Texture.Abstractions/ITextureImplementations/GenericTexture.cs`, `GenericTexture` and `GenericTexture.Defaults`).

It builds two linked region lists for a GPU upload: source regions in the texture data, and destination regions in a staging buffer that map to image copies. **Verified** (`Brutal.Texture.Abstractions/Upload/UploadRegions.cs`, `UploadRegions.BuildInternal`).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `FormatDescriptor` | `Brutal.TextureApi.Abstractions` | Block size in bits and bytes, block texel extent, format flags | **Verified** (`Format/FormatDescriptor.cs`, `FormatDescriptor`) |
| `TextureFormatExtensions` | `Brutal.TextureApi.Abstractions` | `Descriptor()` extension that maps a `TextureFormat` to a `FormatDescriptor` | **Verified** (`Extensions/TextureFormatExtensions.cs`, `TextureFormatExtensions.Descriptor`) |
| `ImageExtent` | `Brutal.TextureApi.Abstractions` | Extent of one mip level in texels and whole blocks | **Verified** (`Layout/ImageExtent.cs`, `ImageExtent`) |
| `BlockCount3` | `Brutal.TextureApi.Abstractions` | Block counts on three axes | **Verified** (`Layout/BlockCount3.cs`, `BlockCount3`) |
| `TextureImageMemoryLayout` | `Brutal.TextureApi.Abstractions` | Row pitch, row padding and row extent for one mip level | **Verified** (`Layout/TextureImageMemoryLayout.cs`, `TextureImageMemoryLayout`) |
| `TextureMemoryLayout` | `Brutal.TextureApi.Abstractions` | Caches one `TextureImageMemoryLayout` per level of an `ITexture` | **Verified** (`Layout/TextureMemoryLayout.cs`, `TextureMemoryLayout`) |
| `GenericTexture` | `Brutal.TextureApi.Abstractions` | Owned-memory `ITexture` built from `CreateInfo` and optional image ranges | **Verified** (`ITextureImplementations/GenericTexture.cs`, `GenericTexture`) |
| `StageUploadRegions` | `Brutal.TextureApi.Abstractions` | Result of `UploadRegions.Build`: staging regions, image regions and buffer size | **Verified** (`Upload/StageUploadRegions.cs`, `StageUploadRegions`) |
| `StagingRegion` | `Brutal.TextureApi.Abstractions` | Source offset, destination offset, byte size, row width and row pitch of one copy | **Verified** (`Upload/StagingRegion.cs`, `StagingRegion`) |
| `UploadRegion` | `Brutal.TextureApi.Abstractions` | Buffer offset plus base level, base layer and layer count of one image copy | **Verified** (`Upload/UploadRegion.cs`, `UploadRegion`) |
| `UploadRegions` | `Brutal.TextureApi.Abstractions` | Static builder for `StageUploadRegions` over a mip range | **Verified** (`Upload/UploadRegions.cs`, `UploadRegions`) |

## Lifecycle

1. Read the format facts with `texture.Format.Descriptor()`. The call throws `NotImplementedException` for a format that the switch does not handle. **Verified** (`Extensions/TextureFormatExtensions.cs`, `Descriptor` default branch).
2. Build the per-level layout. `TextureMemoryLayout.ImageLayout(level)` creates `ImageExtent` from the texture's largest extent, shifts it by the level, and divides the texel extent by the descriptor block extent. **Verified** (`Layout/TextureMemoryLayout.cs`, `ImageLayoutForLevel`).
3. Create a `GenericTexture`. A `CreateInfo` names the format and counts, `memAllocSize` sets the allocation, and one `CreateImageRange` per level, layer and face supplies byte offset, byte length and row pitch. **Verified** (`ITextureImplementations/GenericTexture.cs`, `GenericTexture(CreateInfo, ByteSize, ReadOnlySpan<CreateImageRange>)`).
4. Fill data through `Data` or `ImageData(level, layer, face)`. Both return spans over the owned allocation, so writes go directly to texture memory. **Verified** (`ITextureImplementations/GenericTexture.cs`, `Data` and `ImageData`, `samples/Docs/DocsTextureAbstractions.cs` reads lengths and zeroed bytes).
5. Build the copy plan with `UploadRegions.Build(texture)` or the level-range overload. The result holds staging regions, upload regions and `RequiredBufferSizeBytes`. **Verified** (`Upload/UploadRegions.cs`, `UploadRegions.Build`, `samples/Docs/DocsTextureAbstractions.cs` prints one staging region and four upload regions for four mips).
6. Copy each `StagingRegion` from `SourceStartOffset` to `DestinationOffset` in a staging buffer of at least `RequiredBufferSizeBytes`. Then issue one image copy per `UploadRegion` using `BufferOffset`, `BaseLevel`, `BaseLayer` and `LayerCount`. **Verified** (`Upload/StageUploadRegions.cs`, field comments, `Upload/UploadRegion.cs`).
7. Call `GenericTexture.Destroy()` to free the allocation. **Verified** (`ITextureImplementations/GenericTexture.cs`, `Destroy` calls `FreeData` which calls `Mem.Free`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Depends on `Brutal.Texture` | Implements `ITexture`, reads `TextureFormat`, `TexelCount3` and throws `TextureException`. The [texture](texture.md) page documents that contract. | **Verified** (`ITextureImplementations/GenericTexture.cs`, class declaration and `throw new TextureException`. Also `Brutal.Texture/ITexture.cs`, `ITexture`) |
| Depends on `Brutal.Memory` | `ByteSize` sizes every offset, pitch and length, and `Mem.AllocZeroed`, `Mem.AllocAndCopy` and `Mem.Free` manage `GenericTexture` memory. See [memory](memory.md). | **Verified** (`ITextureImplementations/GenericTexture.cs`, constructor and `FreeData`) |
| Depends on `Brutal.Core` | `ByteSize` and `ElementCount` live in the `Brutal` namespace, and `Brutal.Pointers.Extensions` supplies `AsPointer`. See [core](core.md). | **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `Upload/UploadRegions.cs`, `using Brutal.Pointers.Extensions`) |
| Depends on `Brutal.Numerics` | `GenericTexture.Defaults` takes `int2` extents. See [numerics](numerics.md). | **Verified** (`ITextureImplementations/GenericTexture.cs`, `Defaults.RGBA8UNorm`, `using Brutal.Numerics`) |
| Read by loaders | Any `ITexture` can be passed to `TextureMemoryLayout` and `UploadRegions.Build`. The sample uses `GenericTexture`. See [gli](gli.md) for a loader that produces `ITexture`. | **Verified** (`Upload/UploadRegions.cs`, `Build(ITexture)` parameter) |

## Constraints and gotchas

- `Descriptor()` reports `MinBlocksX` and `MinBlocksY` as `1` for every format, because the local values are initialized to 1 and never changed. **Verified** (`Extensions/TextureFormatExtensions.cs`, `Descriptor`, `minBlocksX` and `minBlocksY`).
- `TextureFormat.Undefined` returns a descriptor with `BlockSizeInBits == 0`. **Verified** (`Extensions/TextureFormatExtensions.cs`, `case TextureFormat.Undefined`).
- `FormatDescriptor.BlockSizeInBytes` truncates with `BlockSizeInBits >> 3`. **Verified** (`Format/FormatDescriptor.cs`, `BlockSizeInBytes`).
- The `FormatDescriptor` remark says planar formats are not represented well. No code or sample contradicts it, and the planar cases set only `PlanarBit` with one block per texel. **Unverified** (`Format/FormatDescriptor.cs`, type remark).
- `ImageExtent` shifts all three texel axes, so a 2D texture with `Z == 1` reports `Texels.Z == 0` from mip 1 onward. Block counts are clamped to at least 1. **Verified** (`Layout/ImageExtent.cs`, constructor, `samples/Docs/DocsTextureAbstractions.cs` prints level 1 as `4x4x0` with blocks `4x4x1`).
- The `ImageExtent` comment says a negative level throws `ArgumentOutOfRangeException`. The constructor has no check. The sample passes `-1` and gets `Level == -1`, zero texels and one block. **Verified** (`Layout/ImageExtent.cs`, constructor, `samples/Docs/DocsTextureAbstractions.cs` negative level assertions).
- `TextureImageMemoryLayout` does not check that `RowPitch` covers the row. A smaller pitch wraps the unsigned subtraction in `RowPadBytes`. **Verified** (`Layout/TextureImageMemoryLayout.cs`, constructor, `RowPadBytes = RowPitch - Extent.Blocks.X * blockSizeInBytes`).
- `TextureMemoryLayout.ImageLayout` caches each level in a `Lazy<TextureImageMemoryLayout>` with thread-safe publication. Repeated calls for a level return the same instance. **Verified** (`Layout/TextureMemoryLayout.cs`, `_imageLayouts`, `samples/Docs/DocsTextureAbstractions.cs` reference equality check).
- A `GenericTexture` with one level, one layer and one face may omit `imageRanges`. The constructor then requires `memAllocSize` to be a multiple of `X * Y * Z` and derives the row pitch as `memAllocSize / Z / Y`. **Verified** (`ITextureImplementations/GenericTexture.cs`, `BuildImageMemoryRanges`, single-image branch).
- With more than one level, layer or face, `GenericTexture` requires exactly `LevelCount * LayerCount * FaceCount` ranges in level, layer, face order. **Verified** (`ITextureImplementations/GenericTexture.cs`, `BuildImageMemoryRanges`, range loop).
- `GenericTexture` zeroes the allocation and rejects an allocation smaller than the sum of block counts times block size. **Verified** (`ITextureImplementations/GenericTexture.cs`, constructor, `samples/Docs/DocsTextureAbstractions.cs` zeroed-memory and undersized-allocation assertions).
- `GenericTexture.Defaults.Uncompressed` sets each level's `RowPitch` to that level's whole byte length, not to the width of one row. For 8x8 RGBA8 the sample reads a pitch of 256 bytes and 224 padding bytes. **Verified** (`ITextureImplementations/GenericTexture.cs`, `Defaults.Uncompressed`, `samples/Docs/DocsTextureAbstractions.cs` prints `pitch0=256 rowPad0=224`).
- `GenericTexture.Defaults.Uncompressed` builds `levels` image ranges but its `MakeInfo` helper hard-codes `LevelCount`, `LayerCount` and `FaceCount` to 1. Passing `levels: 2` throws `TextureException` for a range count mismatch. **Verified** (`ITextureImplementations/GenericTexture.cs`, `Defaults.Uncompressed` and `MakeInfo`, `samples/Docs/DocsTextureAbstractions.cs` asserts the throw).
- The `GenericTexture` remark says the class has only a single mip level. The constructor, `LevelCount` and the sample's four-level texture contradict it. **Verified** (`ITextureImplementations/GenericTexture.cs`, type remark and `LevelCount`, `samples/Docs/DocsTextureAbstractions.cs` four-level range checks).
- `GenericTexture` has no finalizer and does not implement `IDisposable`. There is no disposed flag, so each `Destroy()` call frees the same pointer. **Verified** (`ITextureImplementations/GenericTexture.cs`, class declaration and `Destroy`).
- `UploadRegions` aligns each new upload region's buffer offset to the least common multiple of 4 and the format block size. For RGBA8 that granularity is 4 bytes. **Verified** (`Upload/UploadRegions.cs`, `CalculateLcm4AndTexelBlockSize` and `AlignOffsetToNextLcm`).
- Staging regions merge only when the source and destination offsets are contiguous. A merged region keeps the row width, block size and row pitch of its first image. The sample reads one merged 340-byte region whose row pitch is the level 0 value of 32. **Verified** (`Upload/UploadRegions.cs`, `UpdateStageRegion` and `ContinuesCurrentStageRegion*`, `samples/Docs/DocsTextureAbstractions.cs` staging region output).
- The `UploadRegions` remark says it does not squash all mips into one copy for staging even when valid. The staging half is wrong: four tightly packed mips merge into one 340-byte staging copy because their source and staging offsets are contiguous. The image-copy half holds: `BuildInternal` starts a new `UploadRegion` whenever the output level changes, so the same four mips produce four regions with distinct `BaseLevel`, one layer each. **Verified** (`Upload/UploadRegions.cs`, `BuildInternal` output-level check and `UpdateStageRegion`, `samples/Docs/DocsTextureAbstractions.cs` one staging region, four upload regions, and its contiguity and distinct-level assertions).
- `UploadRegions.Build` re-bases the requested `firstLevel` to level 0 in the output. **Verified** (`Upload/UploadRegions.cs`, `outputLevel = level - firstLevel`, `samples/Docs/DocsTextureAbstractions.cs` subset assertion).
- For a 3D texture the builder calls `ImageData(level, layer, face)` once per layer and face, then reuses that same span for every depth slice while advancing the source offset by the span length. **Verified** (`Upload/UploadRegions.cs`, `depthSlices` loop and `AddImageData`).
- `StagingRegion.RowPitch` is a `required` field and is copied from the level's row pitch; it is never derived from `RowWidthInBlocks * BlockSizeBytes`. A KTX v1-style 5x5 RGB8 texture with rows padded from 15 to 16 bytes stages as 5 blocks of 3 bytes with a 16-byte pitch, matching `KtxTexture.IsRow4BytePadded`. **Verified** (`Upload/StagingRegion.cs`, `RowPitch`; `Upload/UploadRegions.cs`, `UpdateStageRegion`; `Brutal.Texture/Ktx/KtxTexture.cs`, `IsRow4BytePadded`; `samples/Docs/DocsTextureAbstractions.cs` padded-row assertions).

## Minimal example

```csharp
var info = new GenericTexture.CreateInfo
{
    Format = rgba8,
    Extent = new TexelCount3(Width, Height, 1),
    LayerCount = 1,
    LevelCount = LevelCount,
    FaceCount = 1,
    IsCubemap = false,
    IsArray = false,
    DimensionCount = 2,
};

var mipped = new GenericTexture(info, ByteSize.Of(offset), ranges);
var memoryLayout = new TextureMemoryLayout(mipped);
var layout = memoryLayout.ImageLayout(0);
var staged = UploadRegions.Build(mipped);
```

The full sample also asserts the RGBA8 and BC1 descriptors, the per-level layouts, the staging and upload regions, and the range and allocation exceptions. It stages a KTX v1-style padded 5x5 RGB8 texture to show that `StagingRegion.RowPitch` stays wider than the packed row. See [DocsTextureAbstractions.cs](../../samples/Docs/DocsTextureAbstractions.cs).

## Related pages

- [core](core.md)
- [memory](memory.md)
- [numerics](numerics.md)
- [gli](gli.md)

## Inferences

None.
