/*
 * DocsStb
 *
 * Builds an 8x4 RGBA8 pixel buffer, encodes it to a PNG with Stb.WritePng using a
 * padded row stride, loads the encoded bytes back into memory, decodes them with
 * Stb.LoadFromMemory, and asserts dimensions, channel count, and pixel values.
 * Stb has no in-memory encode entry point, so the PNG bytes travel through a
 * temporary file and are read back into a byte array before decoding.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Stb@2026.10.3
#:package Ahwoo.Brutal.Strings@2026.10.2
#:package Ahwoo.Brutal.Numerics@2026.10.2

using Brutal;
using Brutal.Numerics;
using Brutal.StbApi;

const int Width = 8;
const int Height = 4;
const int Channels = 4;
const int RowPadding = 4;

static byte Red(int x) => (byte)(x * 32);
static byte Green(int y) => (byte)(y * 64);
static byte Blue(int x, int y) => (byte)((x + y) * 8);
static byte Alpha(int x, int y) => (byte)(255 - y * 40 - x);
static byte Grey(int x, int y) => (byte)(x * 16 + y * 4);
static byte GreyAlpha(int x, int y) => (byte)(200 - x * 7 - y * 3);
static float GreyFloat(int x, int y) => (y * Width + x + 1) / 64f;

// Source pixels, generated deterministically: left-to-right, top-to-bottom, RGBA.
var pixels = new byte[Width * Height * Channels];
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        var i = (y * Width + x) * Channels;
        pixels[i + 0] = Red(x);
        pixels[i + 1] = Green(y);
        pixels[i + 2] = Blue(x, y);
        pixels[i + 3] = Alpha(x, y);
    }
}

// Same pixels, but with RowPadding bytes of slack between scanlines.
var rowStride = Width * Channels + RowPadding;
var padded = new byte[rowStride * Height];
for (var y = 0; y < Height; y++)
{
    Array.Copy(pixels, y * Width * Channels, padded, y * rowStride, Width * Channels);
    for (var p = 0; p < RowPadding; p++)
        padded[y * rowStride + Width * Channels + p] = 0xEE;
}

var tempDirectory = Path.Combine(Path.GetTempPath(), "DocsStb");
Directory.CreateDirectory(tempDirectory);
var pngPath = Path.Combine(tempDirectory, "rgba.png");
var bmpPath = Path.Combine(tempDirectory, "rgba.bmp");
var tgaPath = Path.Combine(tempDirectory, "rgba.tga");
var jpgPath = Path.Combine(tempDirectory, "rgba.jpg");
var missingPath = Path.Combine(tempDirectory, "does-not-exist.png");

var failures = 0;
void Check(string name, bool condition, string? detail = null)
{
    if (!condition)
        failures++;
    Console.WriteLine($"[{(condition ? "ok" : "FAIL")}] {name}{(detail is null ? "" : ": " + detail)}");
}

// --- Encode -----------------------------------------------------------------
var encoded = Stb.WritePng(pngPath, Width, Height, Channels, padded, rowStride);
Check("WritePng returns true", encoded);
Check("encoded file exists", File.Exists(pngPath), pngPath);
var pngBytes = File.ReadAllBytes(pngPath);
Check("encoded file is non-empty", pngBytes.Length > 0, $"{pngBytes.Length} bytes");
Check("PNG signature", pngBytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));

// --- Decode from memory ------------------------------------------------------
using var decoded = Stb.LoadFromMemory(pngBytes);
Check("LoadFromMemory is not null", decoded.IsNotNull());
Check("decoded width", decoded.Width == Width, decoded.Width.ToString());
Check("decoded height", decoded.Height == Height, decoded.Height.ToString());
Check("decoded channel count", decoded.Channels == Channels, decoded.Channels.ToString());
Check("AsSpan length is width*height*channels", decoded.AsSpan().Length == Width * Height * Channels, decoded.AsSpan().Length.ToString());

var decodedPixels = decoded.AsSpan();
var mismatches = 0;
for (var i = 0; i < pixels.Length; i++)
{
    if (decodedPixels[i] != pixels[i])
        mismatches++;
}
Check("every RGBA byte round-trips", mismatches == 0, $"{mismatches} mismatched bytes");

Check("first pixel is top-left", decodedPixels[0] == Red(0) && decodedPixels[1] == Green(0) && decodedPixels[2] == Blue(0, 0) && decodedPixels[3] == Alpha(0, 0));
var lastIndex = (Height - 1) * Width * Channels + (Width - 1) * Channels;
Check(
    "last pixel is bottom-right",
    decodedPixels[lastIndex] == Red(Width - 1)
    && decodedPixels[lastIndex + 1] == Green(Height - 1)
    && decodedPixels[lastIndex + 2] == Blue(Width - 1, Height - 1)
    && decodedPixels[lastIndex + 3] == Alpha(Width - 1, Height - 1)
);

// Scanlines are contiguous: the row after the first starts at Width*Channels.
var rowStart = Width * Channels;
Check("no padding between decoded scanlines", decodedPixels[rowStart] == Red(0) && decodedPixels[rowStart + 1] == Green(1));

// Typed view over the same payload.
var typed = decoded.AsSpan<byte4>();
Check("AsSpan<byte4> length is pixel count", typed.Length == Width * Height, typed.Length.ToString());
Check("AsSpan<byte4> exposes the first pixel", typed[0].X == Red(0) && typed[0].Y == Green(0) && typed[0].Z == Blue(0, 0) && typed[0].W == Alpha(0, 0));

// --- Requested channel counts ------------------------------------------------
using var rgb = Stb.LoadFromMemory(pngBytes, 3);
Check("desiredChannels=3 sets channel count", rgb.Channels == 3, rgb.Channels.ToString());
Check("desiredChannels=3 keeps RGB order", rgb.AsSpan()[0] == Red(0) && rgb.AsSpan()[1] == Green(0) && rgb.AsSpan()[2] == Blue(0, 0));
Check("AsSpan<byte4> rejects a 3-channel image", Throws<InvalidOperationException>(() => rgb.AsSpan<byte4>()));

using var rgba = Stb.LoadFromMemory(pngBytes, 4);
Check("desiredChannels=4 reports 4 channels", rgba.Channels == 4, rgba.Channels.ToString());

// requestedChannels 1 and 2 mean grey and grey plus alpha. A neutral source (R = G = B)
// pins the grey value without depending on the luma weights, and a separate alpha ramp
// shows which channel survives in the two-channel result.
var greyPngPath = Path.Combine(tempDirectory, "grey-alpha.png");
var greyPixels = new byte[Width * Height * 4];
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        var i = (y * Width + x) * 4;
        greyPixels[i + 0] = Grey(x, y);
        greyPixels[i + 1] = Grey(x, y);
        greyPixels[i + 2] = Grey(x, y);
        greyPixels[i + 3] = GreyAlpha(x, y);
    }
}
Check("WritePng of the neutral image returns true", Stb.WritePng(greyPngPath, Width, Height, 4, greyPixels));
var greyBytes = File.ReadAllBytes(greyPngPath);

using var one = Stb.LoadFromMemory(greyBytes, 1);
Check("desiredChannels=1 reports 1 channel", one.Channels == 1, one.Channels.ToString());
var oneSpan = one.AsSpan();
Check("desiredChannels=1 returns width*height samples", oneSpan.Length == Width * Height, oneSpan.Length.ToString());
var greyMismatches = 0;
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        if (oneSpan[y * Width + x] != Grey(x, y))
            greyMismatches++;
    }
}
Check("desiredChannels=1 gives the grey value of a neutral pixel", greyMismatches == 0, $"{greyMismatches} mismatched samples");

using var two = Stb.LoadFromMemory(greyBytes, 2);
Check("desiredChannels=2 reports 2 channels", two.Channels == 2, two.Channels.ToString());
var twoSpan = two.AsSpan();
var greyAlphaMismatches = 0;
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        var i = (y * Width + x) * 2;
        if (twoSpan[i] != Grey(x, y) || twoSpan[i + 1] != GreyAlpha(x, y))
            greyAlphaMismatches++;
    }
}
Check("desiredChannels=2 stores grey then alpha", greyAlphaMismatches == 0, $"{greyAlphaMismatches} mismatched pixels");

// Colour input: a grey conversion is a weighted mix, so every output lies between the
// smallest and largest source component of its pixel.
using var greyFromColor = Stb.LoadFromMemory(pngBytes, 1);
var greyFromColorSpan = greyFromColor.AsSpan();
var outsideRange = 0;
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        var r = (int)Red(x);
        var g = (int)Green(y);
        var b = (int)Blue(x, y);
        var greyValue = greyFromColorSpan[y * Width + x];
        if (greyValue < Math.Min(r, Math.Min(g, b)) || greyValue > Math.Max(r, Math.Max(g, b)))
            outsideRange++;
    }
}
Check("desiredChannels=1 grey stays between the source components", outsideRange == 0, $"{outsideRange} pixels outside the component range");

Check("desiredChannels=-1 throws", Throws<ArgumentOutOfRangeException>(() => Stb.LoadFromMemory(pngBytes, -1)));
Check("desiredChannels=5 throws", Throws<ArgumentOutOfRangeException>(() => Stb.LoadFromMemory(pngBytes, 5)));

// PNG output keeps the input component count, and a zero stride means width*channels.
var rgbPath = Path.Combine(tempDirectory, "rgb.png");
Check("WritePng with 3 channels returns true", Stb.WritePng(rgbPath, Width, Height, 3, rgb.AsSpan()));
using var rgbFile = Stb.Load(rgbPath);
Check("PNG keeps the 3 input components", rgbFile.Channels == 3, rgbFile.Channels.ToString());
Check("PNG keeps RGB values", rgbFile.AsSpan().SequenceEqual(rgb.AsSpan()));

var defaultStridePath = Path.Combine(tempDirectory, "default-stride.png");
Check("WritePng with the default stride returns true", Stb.WritePng(defaultStridePath, Width, Height, Channels, pixels));
using var defaultStride = Stb.Load(defaultStridePath);
Check("default stride assumes width*channels", defaultStride.AsSpan().SequenceEqual(pixels));

// --- 16-bit and float decode -------------------------------------------------
using var wide = Stb.Load16FromMemory(pngBytes);
Check("Load16FromMemory channel count", wide.Channels == Channels, wide.Channels.ToString());
Check("Load16FromMemory dimensions", wide.Width == Width && wide.Height == Height);
var widePixels = wide.AsSpan();
Check("Load16FromMemory scales 8-bit samples", widePixels[0] == 0 && widePixels[1] == 0 && widePixels[2] == 0 && widePixels[3] == 65535, $"{widePixels[0]},{widePixels[1]},{widePixels[2]},{widePixels[3]}");
var wideOne = widePixels[(1 * Channels) + 0];
Check("Load16FromMemory sample equals byte*257", wideOne == Red(1) * 257, wideOne.ToString());

// --- Failure paths -----------------------------------------------------------
var missing = Stb.Load(missingPath);
Check("missing file returns a null image", missing.IsNull());
Check("null image has zero dimensions", missing.Width == 0 && missing.Height == 0 && missing.Channels == 0);
Check("null image AsSpan is empty", missing.AsSpan().Length == 0, missing.AsSpan().Length.ToString());
missing.Dispose();
Console.WriteLine("[ok] Dispose on a null image does not throw");

var hasReason = Stb.TryGetFailureReason(out var reason);
Check("TryGetFailureReason reports the load failure", hasReason, reason ?? "<null>");

using var corrupt = Stb.LoadFromMemory(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
Check("corrupt buffer returns a null image", corrupt.IsNull());

var unwritable = Stb.WritePng(Path.Combine(tempDirectory, "no-such-directory", "x.png"), Width, Height, Channels, pixels);
Check("WritePng returns false for an unwritable path", !unwritable);

// --- Probes ------------------------------------------------------------------
Check("IsHdrFromMemory on PNG is false", !Stb.IsHdrFromMemory(pngBytes));
Check("Is16BitFromMemory on PNG is false", !Stb.Is16BitFromMemory(pngBytes));
Check("IsHdr on PNG file is false", !Stb.IsHdr(pngPath));
Check("Is16Bit on PNG file is false", !Stb.Is16Bit(pngPath));

// --- Other writers -----------------------------------------------------------
Check("WriteBmp(image) returns true", Stb.WriteBmp(bmpPath, decoded));
Check("WriteTga(image) returns true", Stb.WriteTga(tgaPath, decoded));
Check("WriteJpg(image, 90) returns true", Stb.WriteJpg(jpgPath, decoded, 90));

using var bmp = Stb.Load(bmpPath);
Check("BMP reload dimensions", bmp.Width == Width && bmp.Height == Height, $"{bmp.Width}x{bmp.Height}");
Check("BMP reload reports 4 channels", bmp.Channels == 4, bmp.Channels.ToString());
Check("BMP keeps alpha and restores top-down order", bmp.AsSpan().SequenceEqual(pixels));

// A one-channel BMP carries Y, which the file format expands to RGB.
var monoBmpPath = Path.Combine(tempDirectory, "mono.bmp");
var monoBytes = new byte[Width * Height];
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
        monoBytes[y * Width + x] = Grey(x, y);
}
Check("WriteBmp with 1 channel returns true", Stb.WriteBmp(monoBmpPath, Width, Height, 1, monoBytes));
using var monoBmp = Stb.Load(monoBmpPath);
Check("mono BMP reload reports 3 channels", monoBmp.Channels == 3, monoBmp.Channels.ToString());
var monoBmpPixels = monoBmp.AsSpan();
var monoBmpMismatches = 0;
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        var i = (y * Width + x) * 3;
        var expected = Grey(x, y);
        if (monoBmpPixels[i] != expected || monoBmpPixels[i + 1] != expected || monoBmpPixels[i + 2] != expected)
            monoBmpMismatches++;
    }
}
Check("mono BMP expands Y into R, G, and B", monoBmpMismatches == 0, $"{monoBmpMismatches} mismatched pixels");
using var tga = Stb.Load(tgaPath);
Check("TGA reload dimensions", tga.Width == Width && tga.Height == Height, $"{tga.Width}x{tga.Height}");
Check("TGA reload keeps alpha", tga.Channels == Channels, tga.Channels.ToString());
Check("TGA payload matches the source pixels", tga.AsSpan().SequenceEqual(pixels));
using var jpg = Stb.Load(jpgPath);
Check("JPEG reload dimensions", jpg.Width == Width && jpg.Height == Height, $"{jpg.Width}x{jpg.Height}");
Check("JPEG drops alpha and reports 3 channels", jpg.Channels == 3, jpg.Channels.ToString());

// JPEG must use a baseline frame, never progressive. Walk the marker segments up to
// the start of scan and remember the start-of-frame marker.
var jpegBytes = File.ReadAllBytes(jpgPath);
Check("JPEG signature", jpegBytes.AsSpan(0, 2).SequenceEqual(new byte[] { 0xFF, 0xD8 }), BitConverter.ToString(jpegBytes, 0, 2));
var frameMarker = 0;
for (var i = 2; i + 3 < jpegBytes.Length;)
{
    if (jpegBytes[i] != 0xFF)
    {
        frameMarker = -1;
        break;
    }
    var marker = jpegBytes[i + 1];
    if (marker == 0xDA)
        break;
    if (marker == 0xD8 || marker == 0xD9 || marker is >= 0xD0 and <= 0xD7)
    {
        i += 2;
        continue;
    }
    var length = (jpegBytes[i + 2] << 8) | jpegBytes[i + 3];
    if (marker is >= 0xC0 and <= 0xCF && marker is not 0xC4 and not 0xC8 and not 0xCC)
        frameMarker = marker;
    i += 2 + length;
}
Check("JPEG frame is baseline SOF0", frameMarker == 0xC0, frameMarker switch { 0 => "no frame header before scan", -1 => "malformed marker stream", _ => $"0xFF{frameMarker:X2}" });
Check("JPEG has no progressive SOF2 frame", frameMarker != 0xC2, $"0xFF{frameMarker:X2}");

var hdrPath = Path.Combine(tempDirectory, "rgba.hdr");
var floatPixels = new float[pixels.Length];
for (var i = 0; i < pixels.Length; i++)
    floatPixels[i] = pixels[i] / 255f;
Check("WriteHdr returns true", Stb.WriteHdr(hdrPath, Width, Height, Channels, floatPixels));
using var hdr = Stb.LoadF(hdrPath);
Check("HDR reload dimensions", hdr.Width == Width && hdr.Height == Height, $"{hdr.Width}x{hdr.Height}");
Check("HDR file reports 3 channels", hdr.Channels == 3, hdr.Channels.ToString());
Check("HDR is detected by IsHdr", Stb.IsHdr(hdrPath));
var hdrPixels = hdr.AsSpan();
Check("HDR sample is within RGBE precision", Math.Abs(hdrPixels[0] - floatPixels[0]) < 0.01f && Math.Abs(hdrPixels[1] - floatPixels[1]) < 0.01f);

// Monochrome HDR input is replicated across the three written channels.
var monoHdrPath = Path.Combine(tempDirectory, "mono.hdr");
var monoFloats = new float[Width * Height];
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
        monoFloats[y * Width + x] = GreyFloat(x, y);
}
Check("WriteHdr with 1 channel returns true", Stb.WriteHdr(monoHdrPath, Width, Height, 1, monoFloats));
using var monoHdr = Stb.LoadF(monoHdrPath);
Check("mono HDR reload reports 3 channels", monoHdr.Channels == 3, monoHdr.Channels.ToString());
var monoHdrPixels = monoHdr.AsSpan();
var monoHdrMismatches = 0;
const float hdrTolerance = 0.01f;
for (var y = 0; y < Height; y++)
{
    for (var x = 0; x < Width; x++)
    {
        var i = (y * Width + x) * 3;
        var expected = GreyFloat(x, y);
        if (monoHdrPixels[i] != monoHdrPixels[i + 1] || monoHdrPixels[i] != monoHdrPixels[i + 2])
            monoHdrMismatches++;
        else if (Math.Abs(monoHdrPixels[i] - expected) > hdrTolerance)
            monoHdrMismatches++;
    }
}
Check("mono HDR replicates Y into R, G, and B", monoHdrMismatches == 0, $"{monoHdrMismatches} mismatched pixels");

// Float loading converts 8-bit sRGB input to linear with pow(sample / 255, 2.2).
var expectedLinear = MathF.Pow(Green(1) / 255f, 2.2f);
using var floatDecoded = Stb.LoadFFromMemory(pngBytes);
var floatSpan = floatDecoded.AsSpan();
Check("LoadFFromMemory dimensions", floatDecoded.Width == Width && floatDecoded.Height == Height);
Check("LoadFFromMemory keeps alpha at 1.0", floatSpan[3] == 1.0f, floatSpan[3].ToString());
Check(
    "LoadFFromMemory converts sRGB to linear",
    Math.Abs(floatSpan[rowStart + 1] - expectedLinear) < 1e-4f,
    $"actual={floatSpan[rowStart + 1]} expected={expectedLinear}"
);

// --- Re-encode a decoded image ----------------------------------------------
var reencodedPath = Path.Combine(tempDirectory, "reencoded.png");
Check("WritePng(image) returns true", Stb.WritePng(reencodedPath, decoded));
using var reencoded = Stb.Load(reencodedPath);
Check("re-encoded image is identical", reencoded.AsSpan().SequenceEqual(pixels));

Console.WriteLine($"{failures} failure(s)");
return failures == 0 ? 0 : 1;

static bool Throws<TException>(Action action)
    where TException : Exception
{
    try
    {
        action();
        return false;
    }
    catch (TException)
    {
        return true;
    }
}
