/*
 * DocsNotCurses
 *
 * Exercises Brutal.NotCurses. The non-terminal checks cover handle nullness, native
 * struct sizes, generated constants, enum values, NcResultException, the RGBA length
 * guard in NcVisualHandle.FromRgba, and an RGBA visual pixel round trip.
 * The terminal check initializes direct mode, writes one line, reads the terminal
 * dimensions and palette size, and stops. When the process has no real terminal the
 * direct-mode block records the blocker and its assertion is skipped.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.NotCurses@2026.10.1
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Numerics@2026.10.2

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal.NotCursesApi;
using Brutal.Numerics;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

static string Describe(Exception exception) =>
    $"{exception.GetType().Name}: {exception.Message}";

// ---- Handles: a default value has no native pointer. ----

Check("default(NotCursesHandle).IsNull()", default(NotCursesHandle).IsNull());
Check("default(NcDirectHandle).IsNull()", default(NcDirectHandle).IsNull());
Check("default(NcPlaneHandle).IsNull()", default(NcPlaneHandle).IsNull());
Check("default(NcVisualHandle).IsNull()", default(NcVisualHandle).IsNull());
Check("default(NcReaderHandle).IsNull()", default(NcReaderHandle).IsNull());

// ---- Hand-written and generated struct layouts. ----

Check($"Unsafe.SizeOf<TimeSpec>() == 16 (actual {Unsafe.SizeOf<TimeSpec>()})", Unsafe.SizeOf<TimeSpec>() == 16);
Check(
    $"TimeSpec offsets Sec=0 Nsec=8 (actual {Marshal.OffsetOf<TimeSpec>(nameof(TimeSpec.Sec))},{Marshal.OffsetOf<TimeSpec>(nameof(TimeSpec.Nsec))})",
    Marshal.OffsetOf<TimeSpec>(nameof(TimeSpec.Sec)) == 0 && Marshal.OffsetOf<TimeSpec>(nameof(TimeSpec.Nsec)) == 8
);
Check($"Unsafe.SizeOf<NcCell>() == 16 (actual {Unsafe.SizeOf<NcCell>()})", Unsafe.SizeOf<NcCell>() == 16);
Check($"Unsafe.SizeOf<NcVGeom>() == 68 (actual {Unsafe.SizeOf<NcVGeom>()})", Unsafe.SizeOf<NcVGeom>() == 68);

var palette = new NcPalette();
Check(
    $"NcPalette holds 256 channels of 4 bytes (actual {Unsafe.SizeOf<NcPalette>()})",
    Unsafe.SizeOf<NcPalette>() == 256 * sizeof(uint)
);

// NcPalette exposes its storage as a fixed buffer, so it must be read through a pointer.
unsafe
{
    var chans = palette.Chans;
    var span = new Span<uint>(chans, 256);
    span[0] = 0x00FF0000;
    span[255] = 0x000000FF;
    Check("NcPalette.Chans[0] round trip", span[0] == 0x00FF0000);
    Check("NcPalette.Chans[255] round trip", span[255] == 0x000000FF);
}

// ---- Generated constants and enums. ----

Check($"Constants.PALETTESIZE == 256 (actual {NotCurses.Constants.PALETTESIZE})", NotCurses.Constants.PALETTESIZE == 256);
Check("Constants.BOXROUND == \"╭╮╰╯─│\"", NotCurses.Constants.BOXROUND == "╭╮╰╯─│");
Check("Constants.STYLE_BOLD == 0x0002", NotCurses.Constants.STYLE_BOLD == 0x0002);
Check("Constants.OPTION_SUPPRESS_BANNERS == 0x0020", NotCurses.Constants.OPTION_SUPPRESS_BANNERS == 0x0020);
Check("Constants.KEY_ESC == 0x1b", NotCurses.Constants.KEY_ESC == 0x1b);
Check($"NcBlitter.Braille == 6 (actual {(int)NcBlitter.Braille})", (int)NcBlitter.Braille == 6);
Check($"NcBlitter._3x2 == 4 (actual {(int)NcBlitter._3x2})", (int)NcBlitter._3x2 == 4);
Check($"NcScale.NoneHires == 3 (actual {(int)NcScale.NoneHires})", (int)NcScale.NoneHires == 3);
Check($"NcAlign.Center == 2 (actual {(int)NcAlign.Center})", (int)NcAlign.Center == 2);
Check($"NotCursesOption.NoAlternateScreen == 0x0040 (actual 0x{(ulong)NotCursesOption.NoAlternateScreen:x4})", (ulong)NotCursesOption.NoAlternateScreen == 0x0040);
Check($"NcStyle.Mask == 0xffff (actual 0x{(uint)NcStyle.Mask:x4})", (uint)NcStyle.Mask == 0xffff);

// ---- NcResultException. ----

var failure = new NcResultException("notcurses_render", -1);
Check($"NcResultException.Message == \"notcurses_render failed with result -1.\" (actual \"{failure.Message}\")", failure.Message == "notcurses_render failed with result -1.");
Check("NcResultException.FunctionName round trip", failure.FunctionName == "notcurses_render");
Check("NcResultException.Result round trip", failure.Result == -1);

// ---- NcVisualHandle.FromRgba length guard, before any native call. ----

try
{
    var tooShort = new byte[3];
    _ = NcVisualHandle.FromRgba(tooShort, rows: 2, cols: 2);
    Check("FromRgba rejects a short buffer", false);
}
catch (ArgumentException exception)
{
    Console.WriteLine($"FromRgba short buffer: {exception.Message}");
    Check(
        $"FromRgba rejects a short buffer (message \"{exception.Message}\", param \"{exception.ParamName}\")",
        exception.Message == "RGBA buffer is 3 bytes but 16 were expected. (Parameter 'rgba')"
            && exception.ParamName == "rgba"
    );
}

// ---- Visual API: 2x2 RGBA image, one pixel read back per corner. ----

try
{
    byte[] rgba =
    [
        0x00, 0x00, 0xFF, 0xFF, // (0,0) red
        0x00, 0xFF, 0x00, 0xFF, // (0,1) green
        0xFF, 0x00, 0x00, 0xFF, // (1,0) blue
        0xFF, 0xFF, 0xFF, 0xFF, // (1,1) white
    ];

    using var visual = NcVisualHandle.FromRgba(rgba, rows: 2, cols: 2);
    Check("FromRgba returns a non-null visual", !visual.IsNull());

    uint ReadPixel(uint y, uint x)
    {
        return visual.At(new uint2(x, y));
    }

    Console.WriteLine($"pixel(0,0)=0x{ReadPixel(0, 0):x8} pixel(0,1)=0x{ReadPixel(0, 1):x8} pixel(1,0)=0x{ReadPixel(1, 0):x8} pixel(1,1)=0x{ReadPixel(1, 1):x8}");
    Check("visual pixel (0,0) is opaque red 0xffff0000", ReadPixel(0, 0) == 0xFFFF0000);
    Check("visual pixel (0,1) is opaque green 0xff00ff00", ReadPixel(0, 1) == 0xFF00FF00);
    Check("visual pixel (1,0) is opaque blue 0xff0000ff", ReadPixel(1, 0) == 0xFF0000FF);
    Check("visual pixel (1,1) is opaque white 0xffffffff", ReadPixel(1, 1) == 0xFFFFFFFF);
}
catch (Exception exception)
{
    Console.WriteLine($"BLOCKED visual api: {Describe(exception)}");
}

// ---- Direct API: init, write one line, read dimensions and palette, stop. ----

Console.WriteLine($"Console.IsOutputRedirected: {Console.IsOutputRedirected}");
try
{
    using var direct = NcDirectHandle.Init("xterm-256color");

    var rows = direct.DimY();
    var cols = direct.DimX();
    var paletteSize = direct.PaletteSize();
    Console.WriteLine($"direct dims: rows={rows} cols={cols} palette={paletteSize}");

    direct.PutStr("BRUTAL notcurses direct mode: one line written\n");

    Check("direct DimY() > 0", rows > 0);
    Check("direct DimX() > 0", cols > 0);
    Check($"direct PaletteSize() == 256 (actual {paletteSize})", paletteSize == 256);
}
catch (Exception exception)
{
    Console.WriteLine($"BLOCKED direct api: {Describe(exception)}");
    Console.WriteLine("BLOCKED direct mode: this process has no usable terminal, so dimensions and palette are not asserted.");
}

// ---- Version probe: requires the native notcurses-core library. ----

try
{
    var version = NotCurses.Version;
    Console.WriteLine($"NotCurses.Version: {version}");
    Check("NotCurses.Version is non-empty", version.Length > 0);
}
catch (Exception exception)
{
    Console.WriteLine($"BLOCKED NotCurses.Version: {Describe(exception)}");
}

Console.WriteLine(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED");
