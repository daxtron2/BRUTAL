/*
 * DocsTexture
 *
 * Builds an 8x8 RGBA8 GenericTexture, writes it as PNG and KTX2, loads both files back through
 * TextureLoader and compares extent, format, level count and payload. Also covers the descriptor
 * writer, a KTX2 mip chain, load settings, Stb channel forcing, GLI conversions and DDS dispatch,
 * scoped unloads, load tracing (including tracing enabled after a load), KTX1 rejection on the
 * memory path, and the rejection paths of TextureLoader and TextureWriter. It also maps every
 * TextureFormat member to the VkFormat member of the same name and value from the pinned Vulkan
 * package.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Texture@2026.10.3
#:package Ahwoo.Brutal.Texture.Abstractions@2026.10.3
#:package Ahwoo.BRUTAL.Vulkan@2026.10.3
#:package Ahwoo.Brutal.Stb@2026.10.3
#:package Ahwoo.Brutal.Ktx@2026.10.2
#:package Ahwoo.Brutal.Gli@2026.10.2
#:package Ahwoo.Brutal.Interop@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Buffers.Binary;
using Brutal;
using Brutal.KtxApi;
using Brutal.KtxApi.Abstractions;
using Brutal.Numerics;
using Brutal.TextureApi;
using Brutal.TextureApi.Abstractions;
using VkFormat = Brutal.VulkanApi.VkFormat;

const int Width = 8;
const int Height = 8;
const int BytesPerTexel = 4;
var rgba8 = TextureFormat.R8G8B8A8_UNorm;

// Format values follow the Vulkan VkFormat numbering. VkFormat spells its members without the
// underscores TextureFormat uses, so the two enums are joined on the underscore-free name.
Check((int)TextureFormat.Undefined == 0, "Undefined is 0");
Check((int)rgba8 == 37, "R8G8B8A8_UNorm is 37");
Check((int)TextureFormat.ASTC12X12_SRGB_Block == 184, "ASTC12X12_SRGB_Block is 184");
Check((int)TextureFormat.G8B8G8R8422_UNorm == 1000156000, "G8B8G8R8422_UNorm keeps its Vulkan extension value");

var vkFormats = Enum.GetNames<VkFormat>()
    .Select(name => (Name: name, Value: (int)Enum.Parse<VkFormat>(name)))
    .ToArray();
var vkFormatByNormalizedName = vkFormats.ToDictionary(
    format => NormalizedVkName(format.Name),
    format => format,
    StringComparer.Ordinal
);
var vkNamesByValue = vkFormats
    .GroupBy(format => format.Value)
    .ToDictionary(group => group.Key, group => group.Select(format => format.Name).ToArray());
var textureFormats = Enum.GetValues<TextureFormat>();
Check(textureFormats.Length == 250, "TextureFormat has 250 members");
Check(vkFormats.Length == 356, "VkFormat has 356 members");
Check(vkNamesByValue.Count == 299, "VkFormat has 299 distinct values");
Check(vkFormats.Length - vkNamesByValue.Count == 57, "VkFormat declares 57 alias names");
Check(textureFormats.Select(format => (int)format).Distinct().Count() == 250, "TextureFormat values are unique");
Check(
    textureFormats.Select(format => NormalizedVkName(format.ToString())).Distinct().Count() == 250,
    "TextureFormat names stay distinct without underscores"
);

var matchedFormats = 0;
foreach (var format in textureFormats)
{
    var name = format.ToString();
    Check(vkFormatByNormalizedName.TryGetValue(NormalizedVkName(name), out var vkFormat), $"{name} has a VkFormat member");
    Check(vkFormat.Value == (int)format, $"{name} equals VkFormat.{vkFormat.Name} = {(int)format}");
    matchedFormats++;
}
Check(matchedFormats == textureFormats.Length, "every TextureFormat member matches a VkFormat member by name and value");
Check(
    textureFormats
        .Select(format => vkFormatByNormalizedName[NormalizedVkName(format.ToString())].Value)
        .Distinct()
        .Count() == 250,
    "the 250 matches land on 250 distinct VkFormat values"
);

// Three TextureFormat members use the Vulkan alias spelling of a value that VkFormat declares
// twice; both spellings carry the same number.
(string Texture, string Primary, string Alias, int Value)[] aliasSpellings =
[
    ("R16G16S105NV", "R16G16Sfixed5NV", "R16G16S105NV", 1000464000),
    ("A1B5G5R5_UNorm_Pack16KHR", "A1B5G5R5UNormPack16", "A1B5G5R5UNormPack16KHR", 1000470000),
    ("A8_UNormKHR", "A8UNorm", "A8UNormKHR", 1000470001),
];
foreach (var alias in aliasSpellings)
{
    Check(Enum.TryParse<TextureFormat>(alias.Texture, out var textureFormat), $"{alias.Texture} is a TextureFormat member");
    Check((int)textureFormat == alias.Value, $"{alias.Texture} is {alias.Value}");
    Check((int)Enum.Parse<VkFormat>(alias.Primary) == alias.Value, $"VkFormat.{alias.Primary} is {alias.Value}");
    Check((int)Enum.Parse<VkFormat>(alias.Alias) == alias.Value, $"VkFormat.{alias.Alias} is {alias.Value}");
    Check(vkNamesByValue[alias.Value].Length == 2, $"VkFormat declares both spellings of {alias.Value}");
}

var aliasNames = aliasSpellings.Select(alias => alias.Alias).ToHashSet(StringComparer.Ordinal);
var textureFormatsOnAliasSpelling = textureFormats
    .Where(format => aliasNames.Contains(vkFormatByNormalizedName[NormalizedVkName(format.ToString())].Name))
    .Select(format => format.ToString())
    .ToHashSet(StringComparer.Ordinal);
Check(textureFormatsOnAliasSpelling.Count == 3, "three TextureFormat members use a VkFormat alias spelling");
Check(
    textureFormatsOnAliasSpelling.SetEquals(aliasSpellings.Select(alias => alias.Texture)),
    "the alias spellings are R16G16S105NV, A1B5G5R5_UNorm_Pack16KHR and A8_UNormKHR"
);
Check(
    textureFormats.Count(format => vkNamesByValue[(int)format].Length > 1) == 57,
    "all 57 aliased VkFormat values have a TextureFormat member"
);

// The mapping is one to one from TextureFormat into VkFormat, not onto it: VkFormat also declares
// the MaxEnum sentinel and 48 formats that TextureFormat has no member for.
Check((int)VkFormat.MaxEnum == int.MaxValue, "VkFormat.MaxEnum is the sentinel");
var textureFormatValues = textureFormats.Select(format => (int)format).ToHashSet();
var vkFormatsWithoutTextureFormat = vkNamesByValue.Keys
    .Where(value => !textureFormatValues.Contains(value) && value != (int)VkFormat.MaxEnum)
    .ToArray();
Check(vkFormatsWithoutTextureFormat.Length == 48, "48 VkFormat formats have no TextureFormat member");
Console.WriteLine($"TextureFormat: Undefined={(int)TextureFormat.Undefined} RGBA8={(int)rgba8} ASTC12X12_SRGB={(int)TextureFormat.ASTC12X12_SRGB_Block}");
Console.WriteLine($"TextureFormat/VkFormat: {matchedFormats}/{textureFormats.Length} name and value pairs equal, alias spellings={textureFormatsOnAliasSpelling.Count}, vkAliases={vkFormats.Length - vkNamesByValue.Count}, vkOnly={vkFormatsWithoutTextureFormat.Length}");

var source = GenericTexture.Defaults.RGBA8UNorm(new int2(Width, Height));
Check(source.Format == rgba8, "source format");
Check(source.Extent == new TexelCount3(Width, Height, 1), "source extent");
Check(source.LevelCount == 1, "source level count");
Check(source.LayerCount == 1, "source layer count");
Check(source.FaceCount == 1, "source face count");
Check(!source.IsCubemap, "source is not a cubemap");
Check(!source.IsArray, "source is not an array");
Check(source.DimensionCount == 2, "source dimension count");
Check(source.Is2d, "Is2d");
Check(source.Width == Width && source.Height == Height && source.Depth == 1, "Width, Height and Depth");
Check(source.RowPitch(0) == ByteSize.Of(Width * BytesPerTexel), "source row pitch");
Check(source.Data.Length == Width * Height * BytesPerTexel, "source allocation");
Check(source.ImageData(0, 0, 0).Length == Width * Height * BytesPerTexel, "source image data length");
Check(source.Extent(1) == new TexelCount3(Width / 2, Height / 2, 1), "source Extent(1)");
Check(source.Extent(-1) == new TexelCount3(1, 1, 1), "negative level clamps to 1");

var original = new byte[Width * Height * BytesPerTexel];
for (var y = 0; y < Height; y++)
for (var x = 0; x < Width; x++)
{
    var i = (y * Width + x) * BytesPerTexel;
    original[i + 0] = (byte)(x * 32);
    original[i + 1] = (byte)(y * 32);
    original[i + 2] = 96;
    original[i + 3] = 255;
}
original.CopyTo(source.Data);
Check(source.Data.SequenceEqual(original), "source payload");
Console.WriteLine($"Source: {source.Width}x{source.Height} format={source.Format} levels={source.LevelCount} layers={source.LayerCount} faces={source.FaceCount} rowPitch={source.RowPitch(0).Bytes} bytes={source.Data.Length}");

var directory = Path.Combine(Path.GetTempPath(), "brutal-docs-texture");
if (Directory.Exists(directory))
    Directory.Delete(directory, true);
Directory.CreateDirectory(directory);

var pngPath = Path.Combine(directory, "texture.png");
var ktx2Path = Path.Combine(directory, "texture.ktx2");
var ktx1Path = Path.Combine(directory, "texture.ktx");
var ddsPath = Path.Combine(directory, "texture.dds");
var mipPath = Path.Combine(directory, "mipchain.ktx2");
var descriptorPath = Path.Combine(directory, "descriptor.ktx2");
var rgbPath = Path.Combine(directory, "rgb.png");

var loadedBefore = TextureLoader.CurrentLoadedCount;
var totalBefore = TextureLoader.TotalLoadedCount;

TextureWriter.SaveToFile(source, pngPath);
TextureWriter.SaveToFile(source, ktx2Path);
Check(File.Exists(pngPath), "png file written");
Check(File.Exists(ktx2Path), "ktx2 file written");

var pngBytes = File.ReadAllBytes(pngPath);
var ktxBytes = File.ReadAllBytes(ktx2Path);
Check(pngBytes.Length > 8 && pngBytes[0] == 0x89 && pngBytes[1] == (byte)'P' && pngBytes[2] == (byte)'N' && pngBytes[3] == (byte)'G', "png signature");
ReadOnlySpan<byte> ktx2Identifier = [0xAB, 0x4B, 0x54, 0x58, 0x20, 0x32, 0x30, 0xBB, 0x0D, 0x0A, 0x1A, 0x0A];
Check(ktxBytes.AsSpan(0, 12).SequenceEqual(ktx2Identifier), "ktx2 identifier");

var png = TextureLoader.LoadFromFile(pngPath);
Check(png is Brutal.TextureApi.Stb.StbTexture8, "png loads as StbTexture8");
Check(png.Extent == new TexelCount3(Width, Height, 1), "loaded png extent");
Check(png.Format == rgba8, "loaded png format");
Check(png.LevelCount == 1, "loaded png level count");
Check(png.LayerCount == 1 && png.FaceCount == 1, "loaded png layer and face count");
Check(!png.IsCubemap && !png.IsArray && png.DimensionCount == 2, "loaded png shape");
Check(png.RowPitch(0) == ByteSize.Of(Width * BytesPerTexel), "loaded png row pitch");
Check(png.Data.SequenceEqual(original), "loaded png payload");
Check(png.ImageData(0, 0, 0).SequenceEqual(original), "loaded png image data");
Console.WriteLine($"PNG: type={png.GetType().Name} {png.Width}x{png.Height} format={png.Format} levels={png.LevelCount} layers={png.LayerCount} faces={png.FaceCount} bytes={png.Data.Length} fileBytes={pngBytes.Length}");

var ktx = TextureLoader.LoadFromFile(ktx2Path);
Check(ktx is Brutal.TextureApi.Ktx.KtxTexture, "ktx2 loads as KtxTexture");
Check(ktx.Extent == new TexelCount3(Width, Height, 1), "loaded ktx2 extent");
Check(ktx.Format == rgba8, "loaded ktx2 format");
Check(ktx.LevelCount == 1, "loaded ktx2 level count");
Check(ktx.LayerCount == 1 && ktx.FaceCount == 1, "loaded ktx2 layer and face count");
Check(!ktx.IsCubemap && !ktx.IsArray && ktx.DimensionCount == 2, "loaded ktx2 shape");
Check(ktx.RowPitch(0) == ByteSize.Of(Width * BytesPerTexel), "loaded ktx2 row pitch");
Check(ktx.Data.SequenceEqual(original), "loaded ktx2 payload");
Check(ktx.ImageData(0, 0, 0).SequenceEqual(original), "loaded ktx2 image data");
Console.WriteLine($"KTX2: type={ktx.GetType().Name} {ktx.Width}x{ktx.Height} format={ktx.Format} levels={ktx.LevelCount} layers={ktx.LayerCount} faces={ktx.FaceCount} bytes={ktx.Data.Length} fileBytes={ktxBytes.Length}");

Check(TextureLoader.CurrentLoadedCount == loadedBefore + 2, "two loads counted as current");
Check(TextureLoader.TotalLoadedCount == totalBefore + 2, "two loads counted as total");

Check(Throws<ArgumentOutOfRangeException>(() => _ = png.RowPitch(1)), "png row pitch level range check");
Check(Throws<ArgumentOutOfRangeException>(() => _ = ktx.RowPitch(1)), "ktx2 row pitch level range check");
Check(Throws<TextureException>(() => png.ImageData(1, 0, 0)), "png image data level check");

var fromMemory = TextureLoader.LoadFromMemory(pngBytes, TextureLoader.FormatType.Png);
Check(fromMemory.Extent == new TexelCount3(Width, Height, 1), "memory png extent");
Check(fromMemory.Format == rgba8, "memory png format");
Check(fromMemory.LevelCount == 1, "memory png level count");
Check(fromMemory.Data.SequenceEqual(original), "memory png payload");
Console.WriteLine($"Memory PNG: format={fromMemory.Format} levels={fromMemory.LevelCount} bytes={fromMemory.Data.Length}");
TextureLoader.Unload(fromMemory);

// FormatType.Ktx routes to Ktx.Loader.LoadFromMemory, which always creates a KtxTexture2.
// The same bytes are a valid KTX1 container, so the rejection comes from the container version.
var ktx1Bytes = BuildKtx1();
var ktx1Result = KtxTexture1.CreateFromMemory(
    ktx1Bytes,
    KtxTextureCreateFlagBits.LoadImageDataBit,
    out var ktx1Handle
);
Check(ktx1Result == KtxErrorCode.Success, "the crafted bytes are a valid KTX1 container");
ktx1Handle.Destroy();
Check(
    Throws<Brutal.TextureApi.Ktx.KtxTextureException>(
        () => TextureLoader.LoadFromMemory(ktx1Bytes, TextureLoader.FormatType.Ktx)
    ),
    "KTX1 bytes are rejected by TextureLoader.LoadFromMemory(FormatType.Ktx)"
);

var lazy = TextureLoader.LoadFromFile(
    ktx2Path,
    new Brutal.TextureApi.Ktx.Loader.LoadSettings { LazyLoad = true }
);
Check(lazy is Brutal.TextureApi.Ktx.KtxTexture, "lazy ktx2 type");
Check(lazy.LevelCount == 1, "lazy ktx2 level count");
Check(lazy.Data.SequenceEqual(original), "lazy ktx2 payload loads on access");
Console.WriteLine($"Lazy KTX2: levels={lazy.LevelCount} bytes after access={lazy.Data.Length}");
TextureLoader.Unload(lazy);

var mipBytes = new[] { 256, 64, 16, 4 };
var mipPitches = new[] { 32, 16, 8, 4 };
var mipRanges = new GenericTexture.CreateImageRange[4];
var mipData = new byte[340];
var mipOffset = 0;
for (var level = 0; level < 4; level++)
{
    mipRanges[level] = new GenericTexture.CreateImageRange
    {
        StartByteOffset = ByteSize.Of(mipOffset),
        ByteLength = ByteSize.Of(mipBytes[level]),
        RowPitch = ByteSize.Of(mipPitches[level]),
    };
    for (var i = 0; i < mipBytes[level]; i++)
        mipData[mipOffset + i] = (byte)(level * 67 + i);
    mipOffset += mipBytes[level];
}

var mipSource = new GenericTexture(
    new GenericTexture.CreateInfo
    {
        Format = rgba8,
        Extent = new TexelCount3(Width, Height, 1),
        LayerCount = 1,
        LevelCount = 4,
        FaceCount = 1,
        IsCubemap = false,
        IsArray = false,
        DimensionCount = 2,
    },
    ByteSize.Of(mipData.Length),
    mipRanges
);
mipData.CopyTo(mipSource.Data);
Check(mipSource.Data.Length == 340, "mip source allocation");

TextureWriter.SaveToFile(mipSource, mipPath);
var mips = TextureLoader.LoadFromFile(mipPath);
Check(mips.LevelCount == 4, "mip chain level count survives ktx2");
Check(mips.Extent == new TexelCount3(Width, Height, 1), "mip chain extent");
Check(mips.Format == rgba8, "mip chain format");
Check(mips.Data.Length == 340, "mip chain payload size");
Check(mips.Data.SequenceEqual(mipData), "mip chain payload");
Check(mips.Extent(1) == new TexelCount3(4, 4, 1), "mip chain level 1 extent");
Check(mips.Extent(3) == new TexelCount3(1, 1, 1), "mip chain level 3 extent");
for (var level = 0; level < 4; level++)
{
    Check(mips.ImageData(level, 0, 0).Length == mipBytes[level], $"mip chain image {level} length");
    Check(mips.RowPitch(level) == ByteSize.Of(mipPitches[level]), $"mip chain row pitch {level}");
}
Console.WriteLine($"Mip KTX2: levels={mips.LevelCount} bytes={mips.Data.Length} pitches={mips.RowPitch(0).Bytes},{mips.RowPitch(1).Bytes},{mips.RowPitch(2).Bytes},{mips.RowPitch(3).Bytes}");
TextureLoader.Unload(mips);

// PNG has no mip levels: only the level 0 rows are encoded.
var mipPngPath = Path.Combine(directory, "mipchain.png");
TextureWriter.SaveToFile(mipSource, mipPngPath);
var mipPng = TextureLoader.LoadFromFile(mipPngPath);
Check(mipPng.LevelCount == 1, "png keeps one level of a mip chain");
Check(mipPng.Extent == new TexelCount3(Width, Height, 1), "mip chain png extent");
Check(mipPng.Data.SequenceEqual(mipData.AsSpan(0, 256)), "mip chain png stores the first level");
Console.WriteLine($"Mip PNG: levels={mipPng.LevelCount} bytes={mipPng.Data.Length}");
TextureLoader.Unload(mipPng);

var descriptor = new TextureDescriptor
{
    Data = original,
    Format = rgba8,
    Extent = new TexelCount3(Width, Height, 1),
    LayerCount = 1,
    MipmapCount = 1,
    FaceCount = 1,
    IsCubemap = false,
};
Brutal.TextureApi.Ktx.Writer.SaveToFile(descriptor, descriptorPath);
var fromDescriptor = TextureLoader.LoadFromFile(descriptorPath);
Check(fromDescriptor.Format == rgba8, "descriptor texture format");
Check(fromDescriptor.Extent == new TexelCount3(Width, Height, 1), "descriptor texture extent");
Check(fromDescriptor.LevelCount == 1, "descriptor texture level count");
Check(fromDescriptor.Data.SequenceEqual(original), "descriptor texture payload");
Console.WriteLine($"Descriptor KTX2: levels={fromDescriptor.LevelCount} bytes={fromDescriptor.Data.Length}");
TextureLoader.Unload(fromDescriptor);

// TextureLoader and TextureWriter test the KTX extension set before the GLI one, so .ktx is KTX2 output.
TextureWriter.SaveToFile(source, ktx1Path);
var dotKtx = TextureLoader.LoadFromFile(ktx1Path);
Check(dotKtx is Brutal.TextureApi.Ktx.KtxTexture, ".ktx dispatches to the ktx backend");
Check(dotKtx.Format == rgba8, ".ktx format");
Check(dotKtx.Data.SequenceEqual(original), ".ktx payload");
Console.WriteLine($".ktx: type={dotKtx.GetType().Name} format={dotKtx.Format} bytes={dotKtx.Data.Length}");
TextureLoader.Unload(dotKtx);

TextureWriter.SaveToFile(source, ddsPath);
var dds = TextureLoader.LoadFromFile(ddsPath);
Check(dds is Brutal.TextureApi.Gli.GliTexture, "dds loads as GliTexture");
Check(dds.Extent == new TexelCount3(Width, Height, 1), "loaded dds extent");
Check(dds.Format == rgba8, "loaded dds format");
Check(dds.LevelCount == 1, "loaded dds level count");
Check(dds.RowPitch(0) == ByteSize.Of(Width * BytesPerTexel), "loaded dds row pitch");
Check(dds.Data.SequenceEqual(original), "loaded dds payload");
Console.WriteLine($"DDS: type={dds.GetType().Name} format={dds.Format} levels={dds.LevelCount} bytes={dds.Data.Length}");
TextureLoader.Unload(dds);

// Dispatch uses the extension, not the file content.
var fakeDdsPath = Path.Combine(directory, "png-as.dds");
File.WriteAllBytes(fakeDdsPath, pngBytes);
Check(
    Throws<Brutal.TextureApi.Gli.GliTextureException>(() => TextureLoader.LoadFromFile(fakeDdsPath)),
    "a png renamed to dds fails in the GLI loader"
);
var renamedPngPath = Path.Combine(directory, "png-as.tga");
File.WriteAllBytes(renamedPngPath, pngBytes);
var renamedPng = TextureLoader.LoadFromFile(renamedPngPath);
Check(renamedPng.Format == rgba8, "a png renamed to tga decodes through stb");
Check(renamedPng.Data.SequenceEqual(original), "renamed png payload");
Console.WriteLine($"Renamed PNG: extension=.tga type={renamedPng.GetType().Name} format={renamedPng.Format} bytes={renamedPng.Data.Length}");
TextureLoader.Unload(renamedPng);

var gliFormat = Brutal.TextureApi.Gli.GliFormatExtensions.ToGliFormat(rgba8);
Check(gliFormat == Brutal.GliApi.Gli.Format.RGBA8_UNorm_Pack8, "RGBA8 maps to GLI RGBA8_UNorm_Pack8");
Check(Brutal.TextureApi.Gli.GliFormatExtensions.ToTextureFormat(gliFormat) == rgba8, "GLI RGBA8_UNorm_Pack8 maps back to RGBA8");
Check(
    Throws<NotImplementedException>(
        () => Brutal.TextureApi.Gli.GliFormatExtensions.ToTextureFormat(Brutal.GliApi.Gli.Format.BGR8_UNorm_Pack32)
    ),
    "unsupported GLI format throws NotImplementedException"
);
Check(
    Throws<ArgumentOutOfRangeException>(
        () => Brutal.TextureApi.Gli.GliFormatExtensions.ToGliFormat(TextureFormat.R10X6_UNorm_Pack16)
    ),
    "unmapped texture format throws ArgumentOutOfRangeException"
);
Console.WriteLine($"GLI format: {rgba8} -> {gliFormat} -> {Brutal.TextureApi.Gli.GliFormatExtensions.ToTextureFormat(gliFormat)}");

Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 8, 1), 1, false) == Brutal.GliApi.Gli.Target._2D, "2D target");
Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 8, 1), 2, false) == Brutal.GliApi.Gli.Target._2DArray, "2D array target");
Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 1, 1), 1, false) == Brutal.GliApi.Gli.Target._1D, "1D target");
Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 1, 1), 3, false) == Brutal.GliApi.Gli.Target._1DArray, "1D array target");
Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 8, 4), 1, false) == Brutal.GliApi.Gli.Target._3D, "3D target");
Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 8, 1), 1, true) == Brutal.GliApi.Gli.Target.Cube, "cube target");
Check(Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 8, 1), 6, true) == Brutal.GliApi.Gli.Target.CubeArray, "cube array target");
Check(
    Throws<NotImplementedException>(
        () => Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(new TexelCount3(8, 8, 4), 2, false)
    ),
    "3D array target is not implemented"
);
Check(
    Brutal.TextureApi.Gli.GliConversionUtils.GetTarget(source) == Brutal.GliApi.Gli.Target._2D,
    "GLI target for an ITexture"
);
Console.WriteLine("GLI targets: 2D, 2DArray, 1D, 1DArray, 3D, Cube, CubeArray resolved from extent and layer count");

var rgbSource = GenericTexture.Defaults.RGB8UNorm(new int2(Width, Height));
Check(rgbSource.Data.Length == 192, "rgb source allocation");
var rgb = new byte[192];
for (var i = 0; i < rgb.Length; i++)
    rgb[i] = (byte)(i * 3);
rgb.CopyTo(rgbSource.Data);
TextureWriter.SaveToFile(rgbSource, rgbPath);

var rgbLoaded = TextureLoader.LoadFromFile(rgbPath);
Check(rgbLoaded.Format == TextureFormat.R8G8B8_UNorm, "rgb png format");
Check(rgbLoaded.Data.SequenceEqual(rgb), "rgb png payload");
Check(((Brutal.TextureApi.Stb.StbTexture)rgbLoaded).Channels == 3, "rgb png channels");
Console.WriteLine($"RGB PNG: format={rgbLoaded.Format} channels={((Brutal.TextureApi.Stb.StbTexture)rgbLoaded).Channels} bytes={rgbLoaded.Data.Length}");
TextureLoader.Unload(rgbLoaded);

var forced = TextureLoader.LoadFromFile(
    rgbPath,
    new Brutal.TextureApi.Stb.Loader.LoadSettings { ForceChannels = 4 }
);
Check(forced.Format == rgba8, "forced rgba format");
Check(forced.Data.Length == 256, "forced rgba length");
Check(((Brutal.TextureApi.Stb.StbTexture)forced).Channels == 4, "forced rgba channels");
Check(forced.Data[..3].SequenceEqual(rgb.AsSpan(0, 3)), "forced rgba keeps the first texel rgb");
var forcedAlphaMax = true;
for (var i = 3; i < forced.Data.Length; i += 4)
    forcedAlphaMax &= forced.Data[i] == 255;
Check(forcedAlphaMax, "forced alpha channel is 255");
Console.WriteLine($"Forced RGBA: format={forced.Format} channels=4 alpha={forced.Data[3]} bytes={forced.Data.Length}");
TextureLoader.Unload(forced);

var upcast = TextureLoader.LoadFromFile(
    rgbPath,
    new Brutal.TextureApi.Stb.Loader.LoadSettings { ForceDataType = Brutal.StbApi.Stb.DataType._16Bit }
);
Check(upcast is Brutal.TextureApi.Stb.StbTexture16, "forced 16 bit type");
Check(upcast.Format == TextureFormat.R16G16B16_UNorm, "forced 16 bit format");
Check(upcast.Data.Length == 384, "forced 16 bit length");
Check(((Brutal.TextureApi.Stb.StbTexture)upcast).Channels == 3, "forced 16 bit channels");
Console.WriteLine($"Forced 16-bit: type={upcast.GetType().Name} format={upcast.Format} bytes={upcast.Data.Length}");
TextureLoader.Unload(upcast);

Check(
    Throws<ArgumentOutOfRangeException>(
        () => Brutal.TextureApi.Stb.StbDataTypeExtensions.ToStbDataType(TextureFormat.R8_SRGB)
    ),
    "stb data type rejects formats outside the twelve mapped ones"
);

var lastFormatType = TextureLoader.GetFormatType("a.ktx2");
Check(lastFormatType == TextureLoader.FormatType.Ktx2, "ktx2 format type");
Check(TextureLoader.GetFormatType("a.ktx") == TextureLoader.FormatType.Ktx, "ktx format type");
Check(TextureLoader.GetFormatType("texture.jpeg") == TextureLoader.FormatType.Jpg, "jpeg maps to Jpg");
Check(TextureLoader.TryGetFormatType("a.dds", out var ddsType) && ddsType == TextureLoader.FormatType.Dds, "dds format type");
Check(!TextureLoader.TryGetFormatType("", out _), "empty format type is false");
Check(TextureLoader.IsSupported(".png"), "png supported");
Check(TextureLoader.IsSupported(".PNG"), "extension matching is case insensitive");
Check(TextureLoader.IsSupported("texture.JPEG"), "path with jpeg extension is supported");
Check(!TextureLoader.IsSupported(".xyz"), "xyz unsupported");
Check(Throws<ArgumentException>(() => TextureLoader.GetFormatType("a.xyz")), "unknown extension throws");
Check(Throws<ArgumentException>(() => TextureLoader.GetFormatType("")), "empty extension throws");

Check(Throws<NotSupportedException>(() => TextureLoader.LoadFromFile(Path.Combine(directory, "a.xyz"))), "unsupported load extension");
Check(Throws<NotSupportedException>(() => TextureWriter.SaveToFile(source, Path.Combine(directory, "a.xyz"))), "unsupported save extension");
Check(Throws<NotSupportedException>(() => TextureWriter.SaveToFile(source, Path.Combine(directory, "a.gif"))), "gif is load-only");
Check(Throws<ArgumentException>(() => TextureLoader.Unload(source)), "unload rejects a texture not loaded by TextureLoader");

var hdrRejected = false;
try
{
    Brutal.TextureApi.Stb.Writer.SaveToFile(
        new TextureDescriptor
        {
            Data = original,
            Format = rgba8,
            Extent = new TexelCount3(Width, Height, 1),
            LayerCount = 1,
            MipmapCount = 1,
            FaceCount = 1,
            IsCubemap = false,
        },
        Path.Combine(directory, "texture.hdr")
    );
}
catch (Brutal.TextureApi.Stb.StbTextureWriteException)
{
    hdrRejected = true;
}
Check(hdrRejected, "8-bit data cannot be written as hdr");

var png16Rejected = false;
try
{
    Brutal.TextureApi.Stb.Writer.SaveToFile(
        new TextureDescriptor
        {
            Data = new byte[Width * Height * 8],
            Format = TextureFormat.R16G16B16A16_UNorm,
            Extent = new TexelCount3(Width, Height, 1),
            LayerCount = 1,
            MipmapCount = 1,
            FaceCount = 1,
            IsCubemap = false,
        },
        Path.Combine(directory, "sixteen.png")
    );
}
catch (Brutal.TextureApi.Stb.StbTextureWriteException)
{
    png16Rejected = true;
}
Check(png16Rejected, "16-bit data cannot be written as png");

TextureLoader.Unload(png);
TextureLoader.Unload(ktx);

// Tracing turned on after a load: the unload path calls Untrack while tracing is on, and the
// tracker rejects an instance it never saw, so Unload throws before destroying the texture.
var loadedBeforeTracing = TextureLoader.LoadFromFile(pngPath);
TextureLoader.Diagnostics.EnableLoadTracing(true);
var untrackedUnloadFailed = false;
try
{
    TextureLoader.Unload(loadedBeforeTracing);
}
catch (InvalidOperationException)
{
    untrackedUnloadFailed = true;
}
Check(untrackedUnloadFailed, "unloading a texture loaded before tracing throws InvalidOperationException");
TextureLoader.Diagnostics.EnableLoadTracing(false);
((Brutal.TextureApi.Stb.StbTexture)loadedBeforeTracing).Destroy();

Check(TextureLoader.CurrentLoadedCount == loadedBefore, "all tracked loads released");

TextureLoader.Diagnostics.EnableLoadTracing(true);
var traced = TextureLoader.LoadFromFile(pngPath);
var traces = TextureLoader.Diagnostics.GetCurrentTracedLoads();
Check(traces.Count == 1, "one traced load");
var trace = traces.First();
Check(ReferenceEquals(trace.Instance, traced), "trace instance is the loaded texture");
// Frames whose declaring type has no namespace are skipped, and a top-level statement loader
// compiles into the unnamed Program type, so this file produces no friendly frames.
Check(trace.FriendlyStackTrace.Count == 0, "top-level loader trace has no client frames");
Console.WriteLine($"Trace: loads={traces.Count} frames={trace.FriendlyStackTrace.Count}");
TextureLoader.Unload(traced);
Check(TextureLoader.Diagnostics.GetCurrentTracedLoads().Count == 0, "unload removes the trace");
TextureLoader.Diagnostics.EnableLoadTracing(false);

Check(typeof(ITextureExtensions.ScopedTexture).IsByRefLike, "ScopedTexture is a ref struct");
var scopedSource = TextureLoader.LoadFromFile(pngPath);
var beforeScope = TextureLoader.CurrentLoadedCount;
{
    using var scoped = scopedSource.Using();
    Check(ReferenceEquals(scoped.Texture, scopedSource), "scoped texture holds the instance");
}
Check(TextureLoader.CurrentLoadedCount == beforeScope - 1, "scoped dispose unloads the texture");
Console.WriteLine($"ScopedTexture: current count {beforeScope} -> {TextureLoader.CurrentLoadedCount}");

Check(TextureLoader.CurrentLoadedCount == loadedBefore, "current count returns to the starting value");

source.Destroy();
mipSource.Destroy();
rgbSource.Destroy();
Directory.Delete(directory, true);
Check(!Directory.Exists(directory), "temporary directory removed");

Console.WriteLine("All assertions passed.");

static string NormalizedVkName(string name) => name.Replace("_", "").ToLowerInvariant();

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException($"Assertion failed: {name}");
    Console.WriteLine($"PASS {name}");
}

// A minimal 2x2 RGBA8 KTX1 container: 12-byte identifier, 64-byte header, imageSize and one
// uncompressed level (KTX1 spec, glType GL_UNSIGNED_BYTE, glFormat GL_RGBA, glInternalFormat GL_RGBA8).
static byte[] BuildKtx1()
{
    ReadOnlySpan<byte> identifier = [0xAB, 0x4B, 0x54, 0x58, 0x20, 0x31, 0x31, 0xBB, 0x0D, 0x0A, 0x1A, 0x0A];
    var bytes = new byte[96];
    identifier.CopyTo(bytes);

    var header = bytes.AsSpan(12, 64);
    BinaryPrimitives.WriteUInt32LittleEndian(header[0..], 0x04030201); // endianness
    BinaryPrimitives.WriteUInt32LittleEndian(header[4..], 0x1401); // glType: GL_UNSIGNED_BYTE
    BinaryPrimitives.WriteUInt32LittleEndian(header[8..], 1); // glTypeSize
    BinaryPrimitives.WriteUInt32LittleEndian(header[12..], 0x1908); // glFormat: GL_RGBA
    BinaryPrimitives.WriteUInt32LittleEndian(header[16..], 0x8058); // glInternalFormat: GL_RGBA8
    BinaryPrimitives.WriteUInt32LittleEndian(header[20..], 0x1908); // glBaseInternalFormat: GL_RGBA
    BinaryPrimitives.WriteUInt32LittleEndian(header[24..], 2); // pixelWidth
    BinaryPrimitives.WriteUInt32LittleEndian(header[28..], 2); // pixelHeight
    BinaryPrimitives.WriteUInt32LittleEndian(header[40..], 1); // numberOfFaces
    BinaryPrimitives.WriteUInt32LittleEndian(header[44..], 1); // numberOfMipmapLevels
    BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(76, 4), 16); // imageSize
    return bytes;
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
