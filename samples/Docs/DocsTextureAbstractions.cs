/*
 * DocsTextureAbstractions
 *
 * Describes an RGBA8 format, builds an 8x8 RGBA8 texture with four mip levels,
 * queries the per-level memory layout, and builds the staging and upload regions
 * used to move the texture data into a GPU buffer.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Texture.Abstractions@2026.10.3
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Memory@2026.10.2
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.CompilerServices;
using Brutal;
using Brutal.Numerics;
using Brutal.TextureApi;
using Brutal.TextureApi.Abstractions;

const int Width = 8;
const int Height = 8;
const int BytesPerTexel = 4;
const int LevelCount = 4;

var rgba8 = TextureFormat.R8G8B8A8_UNorm;
var descriptor = rgba8.Descriptor();

Check(descriptor.BlockSizeInBits == 32, "RGBA8 block size in bits");
Check(descriptor.BlockSizeInBytes == ByteSize.Of(4), "RGBA8 block size in bytes");
Check(descriptor.BlockExtent == new TexelCount3(1, 1, 1), "RGBA8 block extent");
Check(!descriptor.IsBlockCompressed, "RGBA8 is not block compressed");
Check(!descriptor.IsPacked, "RGBA8 is not packed");
Check(!descriptor.IsDepth, "RGBA8 is not a depth format");
Check(!descriptor.IsStencil, "RGBA8 is not a stencil format");
Check(!descriptor.IsPlanar, "RGBA8 is not planar");

Console.WriteLine(
    $"RGBA8 descriptor: flags={descriptor.Flags} block={descriptor.BlockSizeInBits} bits/"
        + $"{descriptor.BlockSizeInBytes.Bytes} bytes extent={descriptor.BlockExtent.X}x{descriptor.BlockExtent.Y}x{descriptor.BlockExtent.Z}"
        + $" compressed={descriptor.IsBlockCompressed} packed={descriptor.IsPacked} depth={descriptor.IsDepth} stencil={descriptor.IsStencil} planar={descriptor.IsPlanar}"
);

// A block compressed format reports a 4x4 texel block and 8 bytes per block.
var bc1 = TextureFormat.BC1Rgb_UNorm_Block.Descriptor();
Check(bc1.IsBlockCompressed, "BC1 is block compressed");
Check(bc1.BlockSizeInBits == 64, "BC1 block size in bits");
Check(bc1.BlockSizeInBytes == ByteSize.Of(8), "BC1 block size in bytes");
Check(bc1.BlockExtent == new TexelCount3(4, 4, 1), "BC1 block extent");

// Block counts round up and never fall below 1.
var oddBlocks = new ImageExtent(new TexelCount3(7, 5, 1), 0, bc1.BlockExtent).Blocks;
Check(oddBlocks == new BlockCount3(2, 2, 1), "7x5 BC1 image uses 2x2 blocks");
Console.WriteLine(
    $"BC1 descriptor: block={bc1.BlockSizeInBytes.Bytes} bytes extent={bc1.BlockExtent.X}x{bc1.BlockExtent.Y}x{bc1.BlockExtent.Z}"
        + $" blocks for 7x5={oddBlocks.X}x{oddBlocks.Y}x{oddBlocks.Z}"
);

// The default factory builds a single level, single layer, tightly packed texture.
var flat = GenericTexture.Defaults.RGBA8UNorm(new int2(Width, Height));
Check(flat.Format == rgba8, "default texture format");
Check(flat.Extent == new TexelCount3(Width, Height, 1), "default texture extent");
Check(flat.LevelCount == 1 && flat.LayerCount == 1 && flat.FaceCount == 1, "default texture counts");
Check(!flat.IsArray && !flat.IsCubemap, "default texture is a plain 2D texture");
Check(flat.DimensionCount == 2, "default texture dimension count");
Check(flat.RowPitch(0) == ByteSize.Of(Width * BytesPerTexel), "default texture row pitch");
Check(flat.Data.Length == Width * Height * BytesPerTexel, "default texture allocation");
Check(flat.Data.ToArray().All(b => b == 0), "default texture memory is zeroed");

Console.WriteLine(
    $"Default RGBA8 texture: {flat.Width}x{flat.Height} format={flat.Format} levels={flat.LevelCount}"
        + $" layers={flat.LayerCount} faces={flat.FaceCount} rowPitch={flat.RowPitch(0).Bytes} bytes={flat.Data.Length}"
        + $" image0={flat.ImageData(0, 0, 0).Length}"
);
flat.Destroy();

// A mip chain needs one CreateImageRange per level, layer and face.
// Every level is tightly packed, so each row pitch is level width * 4 bytes.
var levelBytes = new[] { 256, 64, 16, 4 };
var levelPitches = new[] { 32, 16, 8, 4 };
var levelOffsets = new[] { 0, 256, 320, 336 };
var ranges = new GenericTexture.CreateImageRange[LevelCount];
var offset = 0;
for (var level = 0; level < LevelCount; level++)
{
    ranges[level] = new GenericTexture.CreateImageRange
    {
        StartByteOffset = ByteSize.Of(offset),
        ByteLength = ByteSize.Of(levelBytes[level]),
        RowPitch = ByteSize.Of(levelPitches[level]),
    };
    offset += levelBytes[level];
}

Check(offset == 340, "mip chain size");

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
Check(mipped.LevelCount == LevelCount, "mip chain level count");
Check(mipped.Data.Length == 340, "mip chain allocation");
Check(mipped.RowPitch(0) == ByteSize.Of(32), "mip 0 row pitch");
Check(mipped.RowPitch(1) == ByteSize.Of(16), "mip 1 row pitch");
Check(mipped.RowPitch(2) == ByteSize.Of(8), "mip 2 row pitch");
Check(mipped.RowPitch(3) == ByteSize.Of(4), "mip 3 row pitch");
Check(mipped.ImageData(0, 0, 0).Length == 256, "mip 0 byte length");
Check(mipped.ImageData(1, 0, 0).Length == 64, "mip 1 byte length");
Check(mipped.ImageData(2, 0, 0).Length == 16, "mip 2 byte length");
Check(mipped.ImageData(3, 0, 0).Length == 4, "mip 3 byte length");

// A level outside the mip range is rejected.
Check(Throws<ArgumentOutOfRangeException>(() => _ = mipped.RowPitch(LevelCount)), "row pitch level range check");

// TextureMemoryLayout caches one TextureImageMemoryLayout per level.
var memoryLayout = new TextureMemoryLayout(mipped);
Check(memoryLayout.Descriptor == descriptor, "layout descriptor");
Check(ReferenceEquals(memoryLayout.ImageLayout(0), memoryLayout.ImageLayout(0)), "layout is cached per level");

for (var level = 0; level < LevelCount; level++)
{
    var layout = memoryLayout.ImageLayout(level);
    Check(layout.Extent.Level == level, $"layout level {level}");
    Check(layout.Extent.Blocks.X == Math.Max(1, Width >> level), $"layout blocks X at level {level}");
    Check(layout.RowPitch == ByteSize.Of(levelPitches[level]), $"layout row pitch at level {level}");
    Check(layout.RowPadBytes == ByteSize.Zero, $"layout has no padding at level {level}");
    Check(layout.RowExtentBytes == layout.RowPitch, $"layout row extent at level {level}");
    Check(!layout.IsRowPadded, $"layout is not padded at level {level}");
    Console.WriteLine(
        $"Level {level}: texels={layout.Extent.Texels.X}x{layout.Extent.Texels.Y}x{layout.Extent.Texels.Z}"
            + $" blocks={layout.Extent.Blocks.X}x{layout.Extent.Blocks.Y}x{layout.Extent.Blocks.Z}"
            + $" rowPitch={layout.RowPitch.Bytes} rowPad={layout.RowPadBytes.Bytes}"
            + $" rowExtent={layout.RowExtentBytes.Bytes} padded={layout.IsRowPadded} bytes={mipped.ImageData(level, 0, 0).Length}"
    );
}

// Level 1 of a 1-deep texture reports TEXEL depth 0 while the block depth is clamped to 1.
var level1 = memoryLayout.ImageLayout(1);
Check(level1.Extent.Texels.Z == 0, "level 1 texel depth is shifted");
Check(level1.Extent.Blocks.Z == 1, "level 1 block depth is clamped");

// The ImageExtent constructor does not reject a negative level. The shift is applied directly.
var negativeLevel = new ImageExtent(new TexelCount3(Width, Height, 1), -1, new TexelCount3(1, 1, 1));
Check(negativeLevel.Level == -1, "negative level is stored");
Check(negativeLevel.Texels == new TexelCount3(0, 0, 0), "negative level shifts texels to zero");
Check(negativeLevel.Blocks == new BlockCount3(1, 1, 1), "negative level clamps blocks to one");

// Defaults.Uncompressed computes the level pitch as the whole level byte length.
var auto = GenericTexture.Defaults.Uncompressed(rgba8, new int2(Width, Height));
Check(auto.LevelCount == 1, "default uncompressed level count");
Check(auto.LayerCount == 1, "default uncompressed layer count");
Check(auto.FaceCount == 1, "default uncompressed face count");
Check(auto.Data.Length == 256, "default uncompressed allocation");
Check(auto.RowPitch(0) == ByteSize.Of(256), "default uncompressed level 0 pitch");
var autoLayout = new TextureMemoryLayout(auto);
Check(autoLayout.ImageLayout(0).RowPadBytes == ByteSize.Of(224), "default uncompressed level 0 row padding");
Console.WriteLine(
    $"Defaults.Uncompressed: levels={auto.LevelCount} layers={auto.LayerCount} faces={auto.FaceCount}"
        + $" bytes={auto.Data.Length} pitch0={auto.RowPitch(0).Bytes} rowPad0={autoLayout.ImageLayout(0).RowPadBytes.Bytes}"
);
auto.Destroy();

// The levels argument builds more image ranges than the hard-coded LevelCount accepts.
Check(
    Throws<TextureException>(() => GenericTexture.Defaults.Uncompressed(rgba8, new int2(Width, Height), 2)),
    "default uncompressed rejects multiple levels"
);
Console.WriteLine("Defaults.Uncompressed(levels: 2) throws TextureException: True");

// Staging regions describe copies out of the texture.
var staged = UploadRegions.Build(mipped);
var totalStaged = staged.StageBufferRegions.Aggregate(ByteSize.Zero, (sum, r) => sum + r.SizeInBytes);

Console.WriteLine(
    $"Upload regions: staging={staged.StageBufferRegions.Count} upload={staged.CopyToImageRegions.Count}"
        + $" requiredBuffer={staged.RequiredBufferSizeBytes.Bytes} bytes staged={totalStaged.Bytes} bytes"
);
foreach (var region in staged.StageBufferRegions)
{
    Console.WriteLine(
        $"  staging: source={region.SourceStartOffset.Bytes} destination={region.DestinationOffset.Bytes}"
            + $" size={region.SizeInBytes.Bytes} rowBlocks={region.RowWidthInBlocks}"
            + $" block={region.BlockSizeBytes.Bytes} rowPitch={region.RowPitch.Bytes}"
    );
}
foreach (var region in staged.CopyToImageRegions)
{
    Console.WriteLine(
        $"  upload: baseLevel={region.BaseLevel} baseLayer={region.BaseLayer}"
            + $" layerCount={region.LayerCount} bufferOffset={region.BufferOffset.Bytes}"
    );
}

Check(staged.StageBufferRegions.Count == 1, "mip chain staging region count");
Check(staged.CopyToImageRegions.Count == LevelCount, "mip chain upload region count");
Check(staged.RequiredBufferSizeBytes == ByteSize.Of(340), "mip chain staging buffer size");
Check(totalStaged == ByteSize.Of(340), "mip chain staged byte count");

var level0Region = staged.StageBufferRegions[0];
Check(level0Region.SourceStartOffset == ByteSize.Zero, "staging source offset");
Check(level0Region.DestinationOffset == ByteSize.Zero, "staging destination offset");
Check(level0Region.RowWidthInBlocks == Width, "staging row width");
Check(level0Region.BlockSizeBytes == ByteSize.Of(4), "staging block size");
Check(level0Region.RowPitch == ByteSize.Of(32), "staging row pitch");

// The four tightly packed mips are contiguous in texture memory and in the staging buffer, so one
// staging copy covering every level would be valid. Staging does merge them, but image copies do
// not: BuildInternal starts a new UploadRegion whenever the output level changes, so each mip
// still gets its own copy command region.
for (var level = 0; level + 1 < LevelCount; level++)
{
    Check(levelOffsets[level] + levelBytes[level] == levelOffsets[level + 1], $"mip {level} source range is contiguous");
    Check(
        staged.CopyToImageRegions[level].BufferOffset + ByteSize.Of(levelBytes[level])
            == staged.CopyToImageRegions[level + 1].BufferOffset,
        $"mip {level} staging range is contiguous"
    );
}
Check(staged.StageBufferRegions[0].SizeInBytes == ByteSize.Of(340), "one staging copy spans every mip");
Check(
    staged.CopyToImageRegions.Select(r => r.BaseLevel).Distinct().Count() == LevelCount,
    "upload regions are not squashed across mip levels"
);
Check(staged.CopyToImageRegions.All(r => r.LayerCount == 1), "each upload region covers one layer");

for (var level = 0; level < LevelCount; level++)
{
    var region = staged.CopyToImageRegions[level];
    Check(region.BaseLevel == level, $"upload region level {level}");
    Check(region.BaseLayer == 0, $"upload region layer {level}");
    Check(region.LayerCount == 1, $"upload region layer count {level}");
    Check(region.BufferOffset == ByteSize.Of(levelOffsets[level]), $"upload region buffer offset {level}");
}

// The per-image mode splits upload regions per image but keeps contiguous staging copies.
var perImage = UploadRegions.Build(mipped, 0, LevelCount, UploadRegions.Mode.UploadRegionPerImage);
Check(perImage.CopyToImageRegions.Count == LevelCount, "per-image upload region count");
Check(perImage.StageBufferRegions.Count == 1, "per-image staging region count");
Check(perImage.RequiredBufferSizeBytes == staged.RequiredBufferSizeBytes, "per-image buffer size");

// A subset of mip levels is re-based so the requested first level becomes level 0.
var subset = UploadRegions.Build(mipped, 1, 2);
Check(subset.CopyToImageRegions.Count == 2, "subset upload region count");
Check(subset.CopyToImageRegions[0].BaseLevel == 0, "subset first level is re-based");
Check(subset.CopyToImageRegions[1].BaseLevel == 1, "subset second level is re-based");
Check(subset.RequiredBufferSizeBytes == ByteSize.Of(80), "subset buffer size");
Console.WriteLine(
    $"Subset levels 1-2: upload={subset.CopyToImageRegions.Count} baseLevels={string.Join(",", subset.CopyToImageRegions.Select(r => r.BaseLevel))}"
        + $" buffer={subset.RequiredBufferSizeBytes.Bytes} bytes"
);

// StagingRegion.RowPitch is a required field copied from the texture level's row pitch, so rows
// that KTX v1 padded past the packed width survive into the copy plan. 5x5 RGB8 packs to 15 bytes
// per row; KTX v1 pads uncompressed rows to a 4-byte multiple, so its rows are 16 bytes.
const int PaddedWidth = 5;
const int PaddedHeight = 5;
const int PaddedRowBytes = 16;
var packedRowBytes = PaddedWidth * 3;
var paddedTexelBytes = PaddedRowBytes * PaddedHeight;
var paddedInfo = new GenericTexture.CreateInfo
{
    Format = TextureFormat.R8G8B8_UNorm,
    Extent = new TexelCount3(PaddedWidth, PaddedHeight, 1),
    LayerCount = 1,
    LevelCount = 1,
    FaceCount = 1,
    IsCubemap = false,
    IsArray = false,
    DimensionCount = 2,
};
var padded = new GenericTexture(
    paddedInfo,
    ByteSize.Of(paddedTexelBytes),
    new[]
    {
        new GenericTexture.CreateImageRange
        {
            StartByteOffset = ByteSize.Zero,
            ByteLength = ByteSize.Of(paddedTexelBytes),
            RowPitch = ByteSize.Of(PaddedRowBytes),
        },
    }
);
Check(padded.RowPitch(0) == ByteSize.Of(PaddedRowBytes), "padded texture row pitch");
var paddedLayout = new TextureMemoryLayout(padded).ImageLayout(0);
Check(paddedLayout.RowExtentBytes == ByteSize.Of(packedRowBytes), "padded layout packed row extent");
Check(paddedLayout.RowPadBytes == ByteSize.Of(PaddedRowBytes - packedRowBytes), "padded layout row padding");
Check(paddedLayout.IsRowPadded, "padded layout reports padding");

var paddedStaged = UploadRegions.Build(padded);
Check(paddedStaged.StageBufferRegions.Count == 1, "padded staging region count");
var paddedRegion = paddedStaged.StageBufferRegions[0];
Check(paddedRegion.RowWidthInBlocks == PaddedWidth, "padded staging row width in blocks");
Check(paddedRegion.BlockSizeBytes == ByteSize.Of(3), "padded staging block size");
Check(
    paddedRegion.BlockSizeBytes.Bytes * (nuint)paddedRegion.RowWidthInBlocks == (nuint)packedRowBytes,
    "padded staging packed row width is 15 bytes"
);
Check(paddedRegion.RowPitch == ByteSize.Of(PaddedRowBytes), "staging pitch is the padded texture pitch");
Check(
    paddedRegion.RowPitch.Bytes > (nuint)paddedRegion.RowWidthInBlocks * paddedRegion.BlockSizeBytes.Bytes,
    "padded staging pitch exceeds packed row width"
);
Check(paddedRegion.SizeInBytes == ByteSize.Of(paddedTexelBytes), "padded staging size");
Check(paddedStaged.RequiredBufferSizeBytes == ByteSize.Of(paddedTexelBytes), "padded staging buffer size");
Check(
    typeof(StagingRegion).GetField(nameof(StagingRegion.RowPitch))!.IsDefined(typeof(RequiredMemberAttribute), false),
    "StagingRegion.RowPitch is a required member"
);
Console.WriteLine(
    $"Padded KTX v1-style rows: {PaddedWidth}x{PaddedHeight} RGB8 packedRow={packedRowBytes}"
        + $" pitch={paddedRegion.RowPitch.Bytes} pad={paddedLayout.RowPadBytes.Bytes}"
        + $" blocks={paddedRegion.RowWidthInBlocks} blockSize={paddedRegion.BlockSizeBytes.Bytes}"
        + $" staged={paddedRegion.SizeInBytes.Bytes} bytes"
);
padded.Destroy();

// Out of range requests are rejected before any region is built.
Check(Throws<ArgumentOutOfRangeException>(() => UploadRegions.Build(mipped, LevelCount, 1)), "first level range check");
Check(Throws<ArgumentOutOfRangeException>(() => UploadRegions.Build(mipped, 0, 0)), "level count range check");

// Too small an allocation is rejected by GenericTexture.
Check(
    Throws<TextureException>(() => new GenericTexture(info, ByteSize.Of(339), ranges)),
    "undersized allocation check"
);

// A single level texture accepts a size that is a multiple of its extent volume.
Check(
    Throws<TextureException>(() => new GenericTexture(info with { LevelCount = 1 }, ByteSize.Of(340))),
    "single level volume multiple check"
);

mipped.Destroy();
Console.WriteLine("All assertions passed.");

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");
    Console.WriteLine($"PASS {name}");
}

static bool Throws<T>(Action action)
    where T : Exception
{
    try
    {
        action();
        return false;
    }
    catch (T)
    {
        return true;
    }
}
