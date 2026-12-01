/*
 * DocsKtx
 *
 * Creates a 4x4 RGBA8 KTX2 texture with two mip levels, writes it to a file and to a native
 * buffer, loads it back, and compares dimensions, format, mip count and payloads. Also checks
 * the hand-written buffer ownership and struct-size helpers, the level iterator delegate, and
 * the GPU row-padding helper with a KTX1 RGB8 texture. Both create calls set a conflicting
 * value in the field the other container uses, and assert that the container-specific field
 * wins: GlInternalformat is ignored for KTX2 and VkFormat is ignored for KTX1.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Ktx@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.InteropServices;
using System.Text;
using Brutal;
using Brutal.KtxApi;
using Brutal.KtxApi.Abstractions;
using Brutal.Numerics;

const uint Width = 4;
const uint Height = 4;
const uint MipLevels = 2;
const uint BytesPerTexel = 4;
const uint GlRgb8 = 0x8051;

var level0 = new byte[Width * Height * BytesPerTexel];
for (uint y = 0; y < Height; y++)
for (uint x = 0; x < Width; x++)
{
    var i = (int)((y * Width + x) * BytesPerTexel);
    level0[i + 0] = (byte)(x * 64);
    level0[i + 1] = (byte)(y * 64);
    level0[i + 2] = 128;
    level0[i + 3] = 255;
}

var level1 = new byte[(Width / 2) * (Height / 2) * BytesPerTexel];
for (var i = 0; i < level1.Length; i += (int)BytesPerTexel)
{
    level1[i + 0] = 16;
    level1[i + 1] = 32;
    level1[i + 2] = 48;
    level1[i + 3] = 64;
}

// GlInternalformat names a 3-byte-per-texel format (GL_RGB8) while VkFormat names RGBA8.
// The KTX2 creator must ignore GlInternalformat.
var createInfo = new KtxTextureCreateInfo
{
    GlInternalformat = GlRgb8,
    VkFormat = (uint)VkFormat.R8G8B8A8Unorm,
    BaseWidth = Width,
    BaseHeight = Height,
    BaseDepth = 1,
    NumDimensions = 2,
    NumLevels = MipLevels,
    NumLayers = 1,
    NumFaces = 1,
};

var create = KtxTexture2.Create(ref createInfo, KtxTextureCreateStorageEnum.TextureCreateAllocStorage, out var texture);
Check(create == KtxErrorCode.Success, $"KtxTexture2.Create returned {create}");

using (texture)
{
    Check(!texture.IsNull(), "created handle is not null");
    Check(texture.ClassId == ClassId.Texture2C, $"created ClassId is {texture.ClassId}");
    Check(texture.BaseWidth == Width && texture.BaseHeight == Height && texture.BaseDepth == 1, $"created extent is {texture.BaseWidth}x{texture.BaseHeight}x{texture.BaseDepth}");
    Check(texture.NumDimensions == 2, $"NumDimensions is {texture.NumDimensions}");
    Check(texture.NumLevels == MipLevels, $"NumLevels is {texture.NumLevels}");
    Check(texture.NumLayers == 1 && texture.NumFaces == 1, $"NumLayers={texture.NumLayers} NumFaces={texture.NumFaces}");
    Check(texture.GetVkFormat() == VkFormat.R8G8B8A8Unorm, $"GetVkFormat is {texture.GetVkFormat()}");
    Check(texture.GetElementSize() == BytesPerTexel, $"GetElementSize is {texture.GetElementSize()}");
    Check(texture.GetVkFormat() == VkFormat.R8G8B8A8Unorm && texture.GetElementSize() == BytesPerTexel,
        $"KTX2 ignores conflicting GlInternalformat 0x{GlRgb8:X}: GetVkFormat is {texture.GetVkFormat()}, GetElementSize is {texture.GetElementSize()}");
    Check(texture.GetImageSize(0) == (ulong)level0.Length,
        $"KTX2 image size is {texture.GetImageSize(0)} despite conflicting GlInternalformat 0x{GlRgb8:X}");
    Check(texture.GetRowPitch(0) == Width * BytesPerTexel, $"level 0 row pitch is {texture.GetRowPitch(0)}");
    Check(texture.GetImageSize(0) == (ulong)level0.Length, $"level 0 image size is {texture.GetImageSize(0)}");
    Check(texture.GetImageSize(1) == (ulong)level1.Length, $"level 1 image size is {texture.GetImageSize(1)}");
    Check(texture.GetLevelSize(0) == (ulong)level0.Length, $"level 0 level size is {texture.GetLevelSize(0)}");
    Check(texture.GetDataSize() == (ulong)(level0.Length + level1.Length), $"data size is {texture.GetDataSize()}");
    Check(!GpuUploadUtils.IsRowSize4BytePadded(texture, 0), "RGBA8 KTX2 rows are not 4-byte padded beyond the element size");

    var blockExtent = ((KtxTextureHandle)texture).GetBlockExtent();
    Check(blockExtent.X == 1 && blockExtent.Y == 1 && blockExtent.Z == 1, $"block extent is {blockExtent.X}x{blockExtent.Y}x{blockExtent.Z}");
    Check(!texture.IsCompressed, $"IsCompressed is {texture.IsCompressed}");
    Check(!texture.IsArray && !texture.IsCubemap, $"IsArray={texture.IsArray} IsCubemap={texture.IsCubemap}");

    var set0 = texture.SetImageFromMemory(0, 0, 0, level0);
    var set1 = texture.SetImageFromMemory(1, 0, 0, level1);
    Check(set0 == KtxErrorCode.Success && set1 == KtxErrorCode.Success, $"SetImageFromMemory returned {set0} and {set1}");

    var copied0 = ReadLevel(texture, 0, level0.Length);
    var copied1 = ReadLevel(texture, 1, level1.Length);
    Check(copied0.SequenceEqual(level0) && copied1.SequenceEqual(level1), "SetImageFromMemory payloads read back unchanged");

    var iterateResult = Iterate(texture, out var iteratedLevels);
    Check(iterateResult == KtxErrorCode.Success, $"IterateLevels returned {iterateResult}");
    Check(iteratedLevels.Count == 2, $"IterateLevels visited {iteratedLevels.Count} levels");
    var byLevel = iteratedLevels.ToDictionary(entry => entry.Level);
    Check(byLevel[0] == (0u, Width, Height, 1u, (ulong)level0.Length), $"level 0 callback reported {byLevel[0]}");
    Check(byLevel[1] == (1u, Width / 2, Height / 2, 1u, (ulong)level1.Length), $"level 1 callback reported {byLevel[1]}");
    Console.WriteLine($"IterateLevels visit order: {string.Join(", ", iteratedLevels.Select(entry => entry.Level))}");

    var path = Path.Combine(Path.GetTempPath(), "DocsKtx.ktx2");
    var writeFile = texture.WriteToNamedFile(path);
    Check(writeFile == KtxErrorCode.Success && File.Exists(path), $"WriteToNamedFile returned {writeFile}");
    var fileBytes = File.ReadAllBytes(path);
    Console.WriteLine($"wrote {path} ({fileBytes.Length} bytes)");

    var identifier = $"{fileBytes[0]:X2} {fileBytes[1]:X2} {fileBytes[2]:X2} {fileBytes[3]:X2}";
    Check(fileBytes[0] == 0xAB && fileBytes[1] == (byte)'K' && fileBytes[2] == (byte)'T' && fileBytes[3] == (byte)'X', $"file identifier is {identifier}");

    var loadFile = KtxTexture2.CreateFromNamedFile(Encoding.UTF8.GetBytes(path + "\0"), KtxTextureCreateFlagBits.LoadImageDataBit, out var loadedFromFile);
    Check(loadFile == KtxErrorCode.Success, $"CreateFromNamedFile returned {loadFile}");
    using (loadedFromFile)
    {
        Check(loadedFromFile.BaseWidth == Width && loadedFromFile.BaseHeight == Height, $"file-loaded extent is {loadedFromFile.BaseWidth}x{loadedFromFile.BaseHeight}");
        Check(loadedFromFile.NumLevels == MipLevels, $"file-loaded NumLevels is {loadedFromFile.NumLevels}");
        Check(loadedFromFile.GetVkFormat() == VkFormat.R8G8B8A8Unorm, $"file-loaded GetVkFormat is {loadedFromFile.GetVkFormat()}");
        Check(ReadLevel(loadedFromFile, 0, level0.Length).SequenceEqual(level0), "file-loaded level 0 payload equals the source");
        Check(ReadLevel(loadedFromFile, 1, level1.Length).SequenceEqual(level1), "file-loaded level 1 payload equals the source");
    }

    var writeMemory = texture.WriteToMemory(out var buffer);
    Check(writeMemory == KtxErrorCode.Success, $"WriteToMemory returned {writeMemory}");
    unsafe
    {
        Check(buffer.Pointer != null, "KtxNativeBuffer.Pointer is not null");
    }
    Check(buffer.Length == (ulong)fileBytes.Length, $"KtxNativeBuffer.Length is {buffer.Length}");
    Check(buffer.Span.Length == (int)buffer.Length, $"KtxNativeBuffer.Span.Length is {buffer.Span.Length}");
    Check(buffer.Span.SequenceEqual(fileBytes), "WriteToMemory bytes equal the written file");

    var load = KtxTexture2.CreateFromMemory(buffer.Span, KtxTextureCreateFlagBits.LoadImageDataBit, out var loaded);
    Check(load == KtxErrorCode.Success, $"CreateFromMemory returned {load}");

    using (loaded)
    {
        Check(loaded.ClassId == ClassId.Texture2C, $"loaded ClassId is {loaded.ClassId}");
        Check(loaded.BaseWidth == Width && loaded.BaseHeight == Height && loaded.BaseDepth == 1, $"loaded extent is {loaded.BaseWidth}x{loaded.BaseHeight}x{loaded.BaseDepth}");
        Check(loaded.NumDimensions == 2, $"loaded NumDimensions is {loaded.NumDimensions}");
        Check(loaded.NumLevels == MipLevels, $"loaded NumLevels is {loaded.NumLevels}");
        Check(loaded.NumLayers == 1 && loaded.NumFaces == 1, $"loaded NumLayers={loaded.NumLayers} NumFaces={loaded.NumFaces}");
        Check(loaded.GetVkFormat() == VkFormat.R8G8B8A8Unorm, $"loaded GetVkFormat is {loaded.GetVkFormat()}");
        Check(loaded.GetDataSize() == (ulong)(level0.Length + level1.Length), $"loaded data size is {loaded.GetDataSize()}");

        var loaded0 = ReadLevel(loaded, 0, level0.Length);
        var loaded1 = ReadLevel(loaded, 1, level1.Length);
        Check(loaded0.SequenceEqual(level0), "loaded level 0 payload equals the source");
        Check(loaded1.SequenceEqual(level1), "loaded level 1 payload equals the source");

        KtxTextureHandle generic = loaded;
        Check(generic.ClassId == ClassId.Texture2C, $"generic handle ClassId is {generic.ClassId}");
        Check(generic.AsKtxTexture2Handle().BaseWidth == Width, $"AsKtxTexture2Handle reports width {generic.AsKtxTexture2Handle().BaseWidth}");
        var v1CastRejected = false;
        try
        {
            _ = generic.AsKtxTexture1Handle();
        }
        catch (InvalidCastException)
        {
            v1CastRejected = true;
        }
        Check(v1CastRejected, "AsKtxTexture1Handle rejects a v2 texture with InvalidCastException");
    }

    buffer.Dispose();
    unsafe
    {
        Check(buffer.Pointer == null, "KtxNativeBuffer.Dispose clears Pointer");
    }
    Check(buffer.Length == (ulong)fileBytes.Length, "KtxNativeBuffer.Length survives Dispose");
}

// A KTX1 texture with 3 RGB8 texels per row: element size 3, so padding is observably different.
// VkFormat names a 16-byte-per-texel format while GlInternalformat names GL_RGB8. The KTX1
// creator must ignore VkFormat.
var createInfo1 = new KtxTextureCreateInfo
{
    GlInternalformat = GlRgb8,
    VkFormat = (uint)VkFormat.R32G32B32A32Sfloat,
    BaseWidth = 3,
    BaseHeight = 3,
    BaseDepth = 1,
    NumDimensions = 2,
    NumLevels = 1,
    NumLayers = 1,
    NumFaces = 1,
};

var create1 = KtxTexture1.Create(ref createInfo1, KtxTextureCreateStorageEnum.TextureCreateAllocStorage, out var texture1);
Check(create1 == KtxErrorCode.Success, $"KtxTexture1.Create returned {create1}");
using (texture1)
{
    Check(texture1.ClassId == ClassId.Texture1C, $"KTX1 ClassId is {texture1.ClassId}");
    Check(texture1.GetElementSize() == 3, $"KTX1 GetElementSize is {texture1.GetElementSize()}");
    Check(texture1.GlInternalformat == GlRgb8,
        $"KTX1 GlInternalformat is 0x{texture1.GlInternalformat:X} despite conflicting VkFormat {(uint)VkFormat.R32G32B32A32Sfloat}");
    Check(texture1.GetElementSize() == 3 && texture1.GetVkFormat() != VkFormat.R32G32B32A32Sfloat,
        $"KTX1 ignores conflicting VkFormat {(uint)VkFormat.R32G32B32A32Sfloat}: GetElementSize is {texture1.GetElementSize()}, GetVkFormat is {texture1.GetVkFormat()}");
    Console.WriteLine($"KTX1 conflicting VkFormat: GlInternalformat=0x{texture1.GlInternalformat:X} elementSize={texture1.GetElementSize()} GetVkFormat={texture1.GetVkFormat()}");
    var pixels = new byte[3 * 3 * 3];
    for (var i = 0; i < pixels.Length; i++)
        pixels[i] = (byte)(i * 7);
    Check(texture1.SetImageFromMemory(0, 0, 0, pixels) == KtxErrorCode.Success, "KTX1 SetImageFromMemory returned Success");

    var rowPitch = texture1.GetRowPitch(0);
    var padded = GpuUploadUtils.IsRowSize4BytePadded(texture1, 0);
    Console.WriteLine($"KTX1 RGB8 3x3: rowPitch={rowPitch} elementSize={texture1.GetElementSize()} width=3 padded={padded}");
    Check(padded == (rowPitch != 9u), $"IsRowSize4BytePadded reports padding from row pitch {rowPitch} versus 9 bytes of elements");

    var v1Generic = (KtxTextureHandle)texture1;
    Check(v1Generic.AsKtxTexture1Handle().BaseWidth == 3, "AsKtxTexture1Handle accepts a v1 texture");
    var v2CastRejected = false;
    try
    {
        _ = v1Generic.AsKtxTexture2Handle();
    }
    catch (InvalidCastException)
    {
        v2CastRejected = true;
    }
    Check(v2CastRejected, "AsKtxTexture2Handle rejects a v1 texture with InvalidCastException");
}

unsafe
{
    var basisDefault = default(KtxBasisParams);
    var basis = KtxBasisParams.Create();
    var basisSize = (uint)sizeof(KtxBasisParams);
    Check(basisDefault.StructSize == 0, "default(KtxBasisParams).StructSize is 0");
    Check(basis.StructSize == basisSize, $"KtxBasisParams.Create().StructSize is {basis.StructSize}");

    var astcDefault = default(KtxAstcParams);
    var astc = KtxAstcParams.Create();
    var astcSize = (uint)sizeof(KtxAstcParams);
    Check(astcDefault.StructSize == 0, "default(KtxAstcParams).StructSize is 0");
    Check(astc.StructSize == astcSize, $"KtxAstcParams.Create().StructSize is {astc.StructSize}");
    Console.WriteLine($"StructSize: KtxBasisParams={basisSize} KtxAstcParams={astcSize}");

    var successText = Marshal.PtrToStringUTF8((nint)Strings.KtxErrorString(KtxErrorCode.Success));
    Console.WriteLine($"KtxErrorString(Success) = {successText}");
    Check(successText == "Operation succeeded.", $"KtxErrorString(Success) returned {successText}");
}

Console.WriteLine("all ktx checks passed");

static byte[] ReadLevel(KtxTexture2Handle handle, uint level, int expectedLength)
{
    var result = handle.GetImageData(level, 0, 0, out var span);
    Check(result == KtxErrorCode.Success, $"GetImageData({level}) returned {result}");
    Check(span.Length == expectedLength, $"level {level} span is {span.Length} bytes");
    return span.ToArray();
}

static KtxErrorCode Iterate(KtxTexture2Handle handle, out List<(uint Level, uint Width, uint Height, uint Depth, ulong Size)> levels)
{
    var collected = new List<(uint Level, uint Width, uint Height, uint Depth, ulong Size)>();
    IterateCallbackDelegate callback = (miplevel, face, width, height, depth, faceLodSize, pixels, userdata) =>
    {
        Check(face == 0, $"callback face is {face}");
        Check(pixels != IntPtr.Zero, "callback pixels is not null");
        collected.Add(((uint)miplevel, (uint)width, (uint)height, (uint)depth, faceLodSize));
        return KtxErrorCode.Success;
    };
    var result = handle.IterateLevels(callback, IntPtr.Zero);
    levels = collected;
    return result;
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException($"check failed: {message}");
    Console.WriteLine($"  ok: {message}");
}
