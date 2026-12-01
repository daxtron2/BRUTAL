/*
 * DocsGli
 *
 * Creates an 8x8 2D RGBA8 texture, fills the top mip level through the raw image
 * pointer, saves it to a .dds file, loads that file back from disk and from memory,
 * and compares the three payloads.
 *
 * It also asserts the container chosen by the file extension, the false return for a
 * failed save, storage sharing through the view constructors, cube face counts, and
 * the block size and extent of uncompressed and compressed formats.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Gli@2026.10.2
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.InteropServices;
using Brutal.GliApi;
using Brutal.Numerics;

const int Width = 8;
const int Height = 8;
const int BytesPerTexel = 4; // RGBA8_UNorm_Pack8

var extent = new int3(Width, Height, 1);

// default(Swizzles) bypasses the field initialisers; Swizzles.Identity runs them.
var zeroed = default(Gli.Swizzles);
var identity = Gli.Swizzles.Identity;
unsafe
{
    Console.WriteLine($"default(Swizzles): R={zeroed.R} G={zeroed.G} B={zeroed.B} A={zeroed.A}");
    Console.WriteLine($"Swizzles.Identity: R={identity.R} G={identity.G} B={identity.B} A={identity.A}");
    Console.WriteLine($"sizeof(Swizzles)={sizeof(Gli.Swizzles)}");
}

// The managed layout that is passed by value to create: four sequential 32-bit enum fields.
var swizzleSize = Marshal.SizeOf<Gli.Swizzles>();
var offsetR = Marshal.OffsetOf<Gli.Swizzles>(nameof(Gli.Swizzles.R)).ToInt32();
var offsetG = Marshal.OffsetOf<Gli.Swizzles>(nameof(Gli.Swizzles.G)).ToInt32();
var offsetB = Marshal.OffsetOf<Gli.Swizzles>(nameof(Gli.Swizzles.B)).ToInt32();
var offsetA = Marshal.OffsetOf<Gli.Swizzles>(nameof(Gli.Swizzles.A)).ToInt32();
Console.WriteLine($"Swizzles layout: size={swizzleSize} R={offsetR} G={offsetG} B={offsetB} A={offsetA}");
if (swizzleSize != 16 || offsetR != 0 || offsetG != 4 || offsetB != 8 || offsetA != 12)
    throw new InvalidOperationException("Unexpected Swizzles layout.");

Console.WriteLine($"DimensionCount: _1D={Gli.Target._1D.DimensionCount()} _2DArray={Gli.Target._2DArray.DimensionCount()} _3D={Gli.Target._3D.DimensionCount()} Cube={Gli.Target.Cube.DimensionCount()}");

var interfaces = string.Join(", ", typeof(Gli.Texture).GetInterfaces().Select(i => i.FullName));
Console.WriteLine($"Texture interfaces: {interfaces}");

// One layer, one face, one mip level, identity channel swizzle.
using var texture = new Gli.Texture(
    Gli.Target._2D,
    Gli.Format.RGBA8_UNorm_Pack8,
    extent,
    1,
    1,
    1,
    Gli.Swizzles.Identity
);

if (texture.IsNull())
    throw new InvalidOperationException("Texture creation returned a null handle.");

// Passing Swizzles.Identity by value returns the requested description.
if (texture.Target != Gli.Target._2D ||
    texture.Format != Gli.Format.RGBA8_UNorm_Pack8 ||
    texture.Extent.X != Width || texture.Extent.Y != Height || texture.Extent.Z != 1 ||
    texture.Layers != 1 || texture.Faces != 1 || texture.Levels != 1)
    throw new InvalidOperationException("Create did not return the requested texture description.");
Console.WriteLine("Create metadata matches request: True");

unsafe
{
    // Row pitch is not necessarily width * texel size, so stride by the reported value.
    var rowPitch = checked((int)texture.ImageRowPitch(0));
    var pixels = texture.ImageData(0);
    for (var y = 0; y < Height; y++)
    {
        var row = pixels + y * rowPitch;
        for (var x = 0; x < Width; x++)
        {
            row[x * BytesPerTexel + 0] = (byte)(x * 32);
            row[x * BytesPerTexel + 1] = (byte)(y * 32);
            row[x * BytesPerTexel + 2] = 128;
            row[x * BytesPerTexel + 3] = 255;
        }
    }
}

Console.WriteLine($"Created: target={texture.Target} format={texture.Format} extent={texture.Extent.X}x{texture.Extent.Y}x{texture.Extent.Z}");
Console.WriteLine($"  layers={texture.Layers} faces={texture.Faces} levels={texture.Levels} size={texture.Size} bytes");
Console.WriteLine($"  level 0: extent={texture.ImageExtent(0).X}x{texture.ImageExtent(0).Y} size={texture.ImageSize(0)} bytes");
Console.WriteLine($"  block: {texture.BlockExtent.X}x{texture.BlockExtent.Y} texels, {texture.BlockSize} bytes, compressed={texture.IsCompressed}");

var path = Path.Combine(Path.GetTempPath(), "DocsGli.dds");
if (!texture.Save(path))
    throw new InvalidOperationException($"Save failed: {path}");

Console.WriteLine($"Saved {path} ({new FileInfo(path).Length} bytes on disk)");

// Load the same container through the file-path constructor and the memory constructor.
using var fromFile = new Gli.Texture(path);
using var fromMemory = new Gli.Texture(File.ReadAllBytes(path));

if (fromFile.IsNull() || fromMemory.IsNull())
    throw new InvalidOperationException("Loading the saved file returned a null handle.");

Console.WriteLine($"Reloaded: target={fromFile.Target} format={fromFile.Format} extent={fromFile.Extent.X}x{fromFile.Extent.Y}x{fromFile.Extent.Z} size={fromFile.Size} bytes");

var original = CopyPayload(texture);
var filePayload = CopyPayload(fromFile);
var memoryPayload = CopyPayload(fromMemory);

Console.WriteLine($"Payloads match: file={original.SequenceEqual(filePayload)} memory={original.SequenceEqual(memoryPayload)}");
Console.WriteLine($"Payload first texel: {original[0]},{original[1]},{original[2]},{original[3]}");

// Save picks the container from the file extension: the same storage written as .dds
// and .ktx starts with a different magic number, and each file loads back with the
// same payload.
var ktxPath = Path.ChangeExtension(path, ".ktx");
if (!texture.Save(ktxPath))
    throw new InvalidOperationException($"Save failed: {ktxPath}");

var ddsMagic = ReadMagic(path);
var ktxMagic = ReadMagic(ktxPath);
Console.WriteLine($"Container magic: .dds=0x{ddsMagic:X8} .ktx=0x{ktxMagic:X8}");
if (ddsMagic != 0x20534444u)
    throw new InvalidOperationException($"Expected a DDS header, got 0x{ddsMagic:X8}.");
if (ktxMagic != 0x58544BABu)
    throw new InvalidOperationException($"Expected a KTX header, got 0x{ktxMagic:X8}.");

using (var fromKtx = new Gli.Texture(ktxPath))
{
    if (fromKtx.IsNull() || !original.SequenceEqual(CopyPayload(fromKtx)))
        throw new InvalidOperationException("The .ktx file did not round-trip the payload.");
}

Console.WriteLine("Extension selects the container: True");

// A save that cannot open its target, or whose extension has no writer, returns false
// instead of throwing and leaves no file behind.
var unsupportedPath = Path.ChangeExtension(path, ".xyz");
File.Delete(unsupportedPath);
var missingDirectoryPath = Path.Combine(Path.GetTempPath(), $"DocsGli-{Guid.NewGuid():N}", "nope.dds");
if (texture.Save(missingDirectoryPath))
    throw new InvalidOperationException("Save reported success for a missing directory.");
if (texture.Save(unsupportedPath) || File.Exists(unsupportedPath))
    throw new InvalidOperationException("Save accepted an unsupported extension.");
Console.WriteLine("Save failure returns false: True");

// Both view constructors share the source storage: the data pointers are identical and
// a write through either handle is visible through the other.
using var view = new Gli.Texture(
    texture,
    Gli.Target._2D,
    Gli.Format.RGBA8_UNorm_Pack8,
    Gli.Swizzles.Identity
);
using var subsetView = new Gli.Texture(
    texture,
    Gli.Target._2D,
    Gli.Format.RGBA8_UNorm_Pack8,
    0, 0, // layer range
    0, 0, // face range
    0, 0, // level range
    Gli.Swizzles.Identity
);

if (view.IsNull() || subsetView.IsNull())
    throw new InvalidOperationException("A view constructor returned a null handle.");

unsafe
{
    if (view.Data != texture.Data || subsetView.Data != texture.Data)
        throw new InvalidOperationException("A view does not point at the source storage.");
    if (view.Size != texture.Size || subsetView.Size != texture.Size)
        throw new InvalidOperationException("A view reports a different size than the source.");

    view.Data[0] = 0x5A;
    if (texture.Data[0] != 0x5A)
        throw new InvalidOperationException("A write through the view is not visible through the source.");
    texture.Data[1] = 0xA5;
    if (subsetView.Data[1] != 0xA5)
        throw new InvalidOperationException("A write through the source is not visible through the subset view.");
}

Console.WriteLine("Views share the source storage: True");

// A cube map takes six faces, and each face addresses its own storage.
using var cube = new Gli.Texture(
    Gli.Target.Cube,
    Gli.Format.RGBA8_UNorm_Pack8,
    extent,
    1,
    6,
    1,
    Gli.Swizzles.Identity
);
if (cube.IsNull())
    throw new InvalidOperationException("Cube creation returned a null handle.");

var expectedCubeSize = (long)Width * Height * BytesPerTexel * 6;
if (cube.Faces != 6 || cube.Size != expectedCubeSize)
    throw new InvalidOperationException($"Cube reports faces={cube.Faces} size={cube.Size}, expected faces=6 size={expectedCubeSize}.");

unsafe
{
    for (var face = 0; face < 6; face++)
        cube.ImageData(0, 0, face)[0] = (byte)(0x40 + face);
    for (var face = 0; face < 6; face++)
    {
        if (cube.ImageData(0, 0, face)[0] != 0x40 + face)
            throw new InvalidOperationException($"Cube face {face} did not retain its byte.");
    }
}

Console.WriteLine($"Cube: faces={cube.Faces} size={cube.Size} bytes, each face has distinct storage");

// The cube target does not imply six faces: Faces reports the constructor argument.
using var singleFaceCube = new Gli.Texture(
    Gli.Target.Cube,
    Gli.Format.RGBA8_UNorm_Pack8,
    extent,
    1,
    1,
    1,
    Gli.Swizzles.Identity
);
if (singleFaceCube.IsNull() || singleFaceCube.Faces != 1)
    throw new InvalidOperationException($"Cube created with one face reports faces={singleFaceCube.Faces}.");
Console.WriteLine($"Cube created with faces=1 reports faces={singleFaceCube.Faces}: True");

// BlockSize and BlockExtent describe one texel for an uncompressed format and one
// compressed block otherwise.
if (texture.BlockSize != BytesPerTexel || texture.BlockExtent.X != 1 || texture.BlockExtent.Y != 1 || texture.BlockExtent.Z != 1 || texture.IsCompressed)
    throw new InvalidOperationException($"Unexpected uncompressed block: {texture.BlockExtent.X}x{texture.BlockExtent.Y}x{texture.BlockExtent.Z} texels, {texture.BlockSize} bytes.");
Console.WriteLine($"Uncompressed block: {texture.BlockExtent.X}x{texture.BlockExtent.Y}x{texture.BlockExtent.Z} texel, {texture.BlockSize} bytes");

using var dxt1 = new Gli.Texture(
    Gli.Target._2D,
    Gli.Format.RGB_DXT1_UNorm_Block8,
    extent,
    1,
    1,
    1,
    Gli.Swizzles.Identity
);
using var dxt5 = new Gli.Texture(
    Gli.Target._2D,
    Gli.Format.RGBA_DXT5_UNorm_Block16,
    extent,
    1,
    1,
    1,
    Gli.Swizzles.Identity
);

// An 8x8 DXT texture is a 2x2 grid of 4x4 blocks.
AssertCompressedBlock(dxt1, "DXT1", 8, expectedSize: 32);
AssertCompressedBlock(dxt5, "DXT5", 16, expectedSize: 64);

// A missing path is reported as a null handle rather than an exception.
var missingPath = Path.Combine(Path.GetTempPath(), "DocsGli-missing.dds");
using var missing = new Gli.Texture(missingPath);
Console.WriteLine($"Missing file handle is null: {missing.IsNull()}");

static byte[] CopyPayload(Gli.Texture texture)
{
    unsafe
    {
        return new ReadOnlySpan<byte>(texture.Data, checked((int)texture.Size)).ToArray();
    }
}

static uint ReadMagic(string filePath)
{
    var bytes = File.ReadAllBytes(filePath);
    if (bytes.Length < 4)
        throw new InvalidOperationException($"{filePath} is too short to hold a container header.");
    return (uint)(bytes[0] | bytes[1] << 8 | bytes[2] << 16 | bytes[3] << 24);
}

static void AssertCompressedBlock(Gli.Texture texture, string name, long blockBytes, long expectedSize)
{
    if (texture.IsNull())
        throw new InvalidOperationException($"{name} creation returned a null handle.");

    var block = texture.BlockExtent;
    if (!texture.IsCompressed || block.X != 4 || block.Y != 4 || block.Z != 1 || texture.BlockSize != blockBytes)
        throw new InvalidOperationException($"{name}: compressed={texture.IsCompressed} block={block.X}x{block.Y}x{block.Z} texels, {texture.BlockSize} bytes, expected 4x4x1 texels, {blockBytes} bytes.");
    if (texture.Size != expectedSize)
        throw new InvalidOperationException($"{name}: size={texture.Size} bytes, expected {expectedSize}.");

    Console.WriteLine($"{name}: compressed={texture.IsCompressed} block={block.X}x{block.Y} texels, {texture.BlockSize} bytes, size={texture.Size} bytes");
}
