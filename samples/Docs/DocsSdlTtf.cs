/*
 * DocsSdlTtf
 *
 * Loads SDL_ttf, opens a system TrueType font, and asserts font metrics, style and
 * sizing, glyph lookup, glyph kerning and indexed glyph images, string measurement,
 * language reset, every solid, shaded, blended, and LCD text and glyph render variant,
 * wrapped rendering, fallback-font wiring, OpenFontWithProperties property handling,
 * custom SDL_IOStream close ownership for OpenFontIO, tag round-tripping, and the
 * TTF_Text substring and surface text-engine paths.
 *
 * An optional second argument names a second font whose coverage differs from the
 * first; when omitted, common symbol fonts are probed. Fallback coverage checks run
 * only when such a font is found.
 *
 * Prints SKIPPED and exits 0 when the native SDL3/SDL3_ttf libraries or a system
 * font are unavailable.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Sdl.Ttf@2026.10.3

using System.Runtime.InteropServices;
using System.Text;
using Brutal.SdlApi;
using Brutal.SdlApi.Ttf;

static void Check(string name, bool condition)
{
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}");
    if (!condition)
        Environment.ExitCode = 1;
}

// A static constructor that fails wraps its exception, so walk the chain.
static bool IsNativeLoadFailure(Exception ex)
{
    for (Exception? current = ex; current is not null; current = current.InnerException)
    {
        if (current is DllNotFoundException or BadImageFormatException)
            return true;
    }
    return false;
}

// --- Native load and version ---------------------------------------------

int version;
try
{
    version = SdlTtf.Version();
}
catch (Exception ex) when (IsNativeLoadFailure(ex))
{
    Console.WriteLine($"SKIPPED: the SDL3_ttf native library is not loadable: {ex.GetBaseException().Message}");
    return;
}

Check($"Version reports SDL_ttf 3 or later: {version}", version >= 3_000_000);

// --- A font file is required ---------------------------------------------

string[] systemFonts =
[
    @"C:\Windows\Fonts\arial.ttf", // Windows
    "/System/Library/Fonts/Supplemental/Arial.ttf", // macOS
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", // Debian, Ubuntu
    "/usr/share/fonts/TTF/DejaVuSans.ttf", // Arch
    "/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf", // Fedora
];

var fontPath = args.Length > 0 ? args[0] : systemFonts.FirstOrDefault(File.Exists);
if (fontPath is null)
{
    Console.WriteLine("SKIPPED: no system TrueType font found; pass a font path as the first argument");
    return;
}

// A second font is needed only to prove that fallbacks supply glyphs the first font lacks.
string[] symbolFonts =
[
    @"C:\Windows\Fonts\seguisym.ttf", // Windows
    @"C:\Windows\Fonts\seguiemj.ttf", // Windows
    "/System/Library/Fonts/Apple Symbols.ttf", // macOS
    "/usr/share/fonts/truetype/noto/NotoSansSymbols-Regular.ttf", // Debian, Ubuntu
    "/usr/share/fonts/noto/NotoSansSymbols-Regular.ttf", // Arch
];

var secondaryFontPath = args.Length > 1
    ? args[1]
    : symbolFonts.FirstOrDefault(path => path != fontPath && File.Exists(path));

// --- Init and font assertions --------------------------------------------

try
{
    SdlTtf.Init();
}
catch (Exception ex) when (IsNativeLoadFailure(ex))
{
    Console.WriteLine($"SKIPPED: the SDL3_ttf native library is not loadable: {ex.GetBaseException().Message}");
    return;
}
catch (SdlException ex)
{
    Console.WriteLine($"SKIPPED: TTF_Init failed: {ex.Message}");
    return;
}

try
{
    Run(fontPath!, secondaryFontPath);
}
finally
{
    SdlTtf.Quit();
}

Check("WasInit reports zero after Quit", SdlTtf.WasInit() == 0);

Console.WriteLine($"{(Environment.ExitCode == 0 ? "ALL CHECKS PASSED" : "CHECKS FAILED")}");

return;

// -------------------------------------------------------------------------

static unsafe void Run(string fontPath, string? secondaryFontPath)
{
    Check("WasInit is non-zero after Init", SdlTtf.WasInit() != 0);

    SdlTtf.GetFreeTypeVersion(out var ftMajor, out var ftMinor, out var ftPatch);
    Check($"FreeType version is non-zero: {ftMajor}.{ftMinor}.{ftPatch}", ftMajor > 0);

    SdlTtf.GetHarfBuzzVersion(out var hbMajor, out var hbMinor, out var hbPatch);
    Console.WriteLine($"HarfBuzz version: {hbMajor}.{hbMinor}.{hbPatch}");

    using var font = SdlTtf.OpenFont(fontPath, 32f);
    Check("font.IsNull is false for an opened font", !font.IsNull());
    Check("font.Pointer.Value is non-zero", font.Pointer.Value != 0);
    Check("default(TtfFont).IsNull is true", default(TtfFont).IsNull());

    var family = SdlTtf.GetFontFamilyName(font);
    var styleName = SdlTtf.GetFontStyleName(font);
    Check($"GetFontFamilyName is non-empty: {family}", !string.IsNullOrEmpty(family));
    Console.WriteLine($"Font style name: {styleName}");

    Check($"GetFontSize is 32: {SdlTtf.GetFontSize(font)}", SdlTtf.GetFontSize(font) == 32f);
    Check($"GetFontHeight is positive: {SdlTtf.GetFontHeight(font)}", SdlTtf.GetFontHeight(font) > 0);
    Check($"GetFontAscent is non-negative: {SdlTtf.GetFontAscent(font)}", SdlTtf.GetFontAscent(font) >= 0);
    Check($"GetFontDescent is negative or zero: {SdlTtf.GetFontDescent(font)}", SdlTtf.GetFontDescent(font) <= 0);
    Check($"GetNumFontFaces is at least one: {SdlTtf.GetNumFontFaces(font)}", SdlTtf.GetNumFontFaces(font) >= 1);
    Check("FontIsScalable is true", SdlTtf.FontIsScalable(font));

    // --- Glyphs ----------------------------------------------------------

    Check("HasGlyph('A') is true", SdlTtf.FontHasGlyph(font, 'A'));
    Check(
        "GetGlyphMetrics('A') reports a positive advance",
        SdlTtf.GetGlyphMetrics(font, 'A', out var minx, out var maxx, out var miny, out var maxy, out var advance)
            && advance > 0
            && maxx >= minx
            && maxy >= miny
    );

    var glyphSurface = SdlTtf.GetGlyphImage(font, 'A', out var imageType);
    Check($"GetGlyphImage('A') returns a surface of type {imageType}", glyphSurface is not null && glyphSurface->w > 0);
    if (glyphSurface is not null)
        Sdl.PInvoke.DestroySurface(glyphSurface);

    var indexedGlyph = SdlTtf.GetGlyphImageForIndex(font, 0, out var indexedType);
    Check(
        $"GetGlyphImageForIndex(0) returns a non-empty missing-glyph surface of type {indexedType}",
        indexedGlyph is not null && indexedGlyph->w > 0 && indexedGlyph->h > 0
    );
    if (indexedGlyph is not null)
        Sdl.PInvoke.DestroySurface(indexedGlyph);

    var invalidGlyph = SdlTtf.GetGlyphImageForIndex(font, 0xFFFFFF, out _);
    Check("GetGlyphImageForIndex on an out-of-range index returns null", invalidGlyph is null);
    if (invalidGlyph is not null)
        Sdl.PInvoke.DestroySurface(invalidGlyph);

    Check("GetGlyphKerning('A', 'V') succeeds", SdlTtf.GetGlyphKerning(font, 'A', 'V', out var avKerning));
    Check("GetGlyphKerning('A', 'A') succeeds", SdlTtf.GetGlyphKerning(font, 'A', 'A', out var aaKerning));
    Check($"the A/V pair kerns no looser than A/A: {avKerning} <= {aaKerning}", avKerning <= aaKerning);
    Check("GetGlyphKerning on a null font reports failure", !SdlTtf.GetGlyphKerning(default, 'A', 'V', out _));

    var kernedWidth = 0;
    var kernedHeight = 0;
    var unkernedWidth = 0;
    SdlTtf.GetStringSize(font, "AV", 0, &kernedWidth, &kernedHeight);
    SdlTtf.SetFontKerning(font, false);
    SdlTtf.GetStringSize(font, "AV", 0, &unkernedWidth, &kernedHeight);
    SdlTtf.SetFontKerning(font, true);
    Check($"kerning never widens AV: {kernedWidth} <= {unkernedWidth}", kernedWidth <= unkernedWidth);

    // --- Sizing and style ------------------------------------------------

    var generation = SdlTtf.GetFontGeneration(font);
    Check("SetFontSize(24) succeeds", SdlTtf.SetFontSize(font, 24f));
    Check($"GetFontSize is 24 after SetFontSize: {SdlTtf.GetFontSize(font)}", SdlTtf.GetFontSize(font) == 24f);
    Check("the font generation changes after SetFontSize", SdlTtf.GetFontGeneration(font) != generation);

    Check("SetFontSizeDPI(20, 96, 96) succeeds", SdlTtf.SetFontSizeDPI(font, 20f, 96, 96));
    Check(
        "GetFontDPI reports 96x96 and the new point size",
        SdlTtf.GetFontDPI(font, out var hdpi, out var vdpi) && hdpi == 96 && vdpi == 96 && SdlTtf.GetFontSize(font) == 20f
    );

    SdlTtf.SetFontStyle(font, TtfFontStyleFlags.Bold);
    Check("GetFontStyle reports Bold", SdlTtf.GetFontStyle(font) == TtfFontStyleFlags.Bold);
    SdlTtf.SetFontStyle(font, TtfFontStyleFlags.Normal);
    Check("GetFontStyle reports Normal", SdlTtf.GetFontStyle(font) == TtfFontStyleFlags.Normal);

    Check("SetFontOutline(2) succeeds", SdlTtf.SetFontOutline(font, 2));
    Check($"GetFontOutline is 2: {SdlTtf.GetFontOutline(font)}", SdlTtf.GetFontOutline(font) == 2);
    SdlTtf.SetFontOutline(font, 0);

    SdlTtf.SetFontHinting(font, TtfHintingFlags.Light);
    Check("GetFontHinting reports Light", SdlTtf.GetFontHinting(font) == TtfHintingFlags.Light);
    SdlTtf.SetFontHinting(font, TtfHintingFlags.Normal);

    SdlTtf.SetFontKerning(font, false);
    Check("GetFontKerning is false after disabling", !SdlTtf.GetFontKerning(font));
    SdlTtf.SetFontKerning(font, true);
    Check("GetFontKerning is true after enabling", SdlTtf.GetFontKerning(font));

    SdlTtf.SetFontWrapAlignment(font, TtfHorizontalAlignment.Center);
    Check("GetFontWrapAlignment reports Center", SdlTtf.GetFontWrapAlignment(font) == TtfHorizontalAlignment.Center);
    SdlTtf.SetFontWrapAlignment(font, TtfHorizontalAlignment.Left);

    SdlTtf.SetFontLineSkip(font, 40);
    Check($"GetFontLineSkip is 40: {SdlTtf.GetFontLineSkip(font)}", SdlTtf.GetFontLineSkip(font) == 40);

    Check("SetFontSDF(true) succeeds", SdlTtf.SetFontSDF(font, true));
    Check("GetFontSDF is true after enabling", SdlTtf.GetFontSDF(font));
    SdlTtf.SetFontSDF(font, false);

    // --- Tags and scripts -------------------------------------------------

    var latn = SdlTtf.StringToTag("latn");
    var tagBytes = new byte[4];
    fixed (byte* tagPtr = tagBytes)
        SdlTtf.TagToString(latn, tagPtr, 4);
    Check($"StringToTag and TagToString round-trip: {Encoding.ASCII.GetString(tagBytes)}", Encoding.ASCII.GetString(tagBytes) == "latn");
    var glyphScript = SdlTtf.GetGlyphScript('A');
    var scriptBytes = new byte[4];
    fixed (byte* scriptPtr = scriptBytes)
        SdlTtf.TagToString(glyphScript, scriptPtr, 4);
    var scriptName = Encoding.ASCII.GetString(scriptBytes);
    Console.WriteLine($"GetGlyphScript('A'): {scriptName}");
    Check("GetGlyphScript('A') returns the Latn tag", scriptName == "Latn");
    Check("SetFontScript(latn) succeeds", SdlTtf.SetFontScript(font, latn));
    Check("GetFontScript reports latn", SdlTtf.GetFontScript(font) == latn);

    // --- Language reset ---------------------------------------------------

    // TTF_SetFontLanguage reports failure without HarfBuzz, so the reset only exists in HarfBuzz builds.
    if (hbMajor > 0)
    {
        var defaultLanguageHash = RenderSolidHash(font, "office ffi");
        Check("SetFontLanguage(\"tr\") succeeds", SdlTtf.SetFontLanguage(font, "tr"));
        var turkishHash = RenderSolidHash(font, "office ffi");
        Console.WriteLine($"the Turkish language tag changed the default render: {turkishHash != defaultLanguageHash}");
        Check("SetFontLanguage(null!) succeeds", SdlTtf.SetFontLanguage(font, null!));
        Check(
            "rendering after the language reset matches the default-language baseline",
            RenderSolidHash(font, "office ffi") == defaultLanguageHash
        );
        var resetWidth = 0;
        var resetHeight = 0;
        Check(
            "the font still measures text after the language reset",
            SdlTtf.GetStringSize(font, "office", 0, &resetWidth, &resetHeight) && resetWidth > 0
        );
    }
    else
    {
        Console.WriteLine("NOTE: HarfBuzz is absent; the SetFontLanguage reset is untested in this build");
    }

    // --- String measurement ----------------------------------------------

    var helloWidth = 0;
    var helloHeight = 0;
    Check(
        "GetStringSize measures Hello",
        SdlTtf.GetStringSize(font, "Hello", 0, &helloWidth, &helloHeight) && helloWidth > 0 && helloHeight > 0
    );
    Console.WriteLine($"Hello size: {helloWidth}x{helloHeight}");

    var wrappedWidth = 0;
    var wrappedHeight = 0;
    Check(
        "GetStringSizeWrapped wraps Hello Hello to more than one line",
        SdlTtf
            .GetStringSizeWrapped(font, "Hello Hello", 0, helloWidth, &wrappedWidth, &wrappedHeight)
            && wrappedHeight > helloHeight
    );

    var measuredWidth = 0;
    nuint measuredLength = 0;
    Check(
        "MeasureString stops at the maximum width",
        SdlTtf.MeasureString(font, "Hello", 0, helloWidth / 2, &measuredWidth, &measuredLength)
            && measuredWidth <= helloWidth / 2
            && measuredLength < 5
    );

    Check("GetFontWeight reports a non-negative weight", SdlTtf.GetFontWeight(font) >= 0);

    // --- Rendering --------------------------------------------------------

    var white = new SdlColor { r = 255, g = 255, b = 255, a = 255 };
    var black = new SdlColor { r = 0, g = 0, b = 0, a = 255 };

    var solid = SdlTtf.RenderTextSolid(font, "Hello", 0, white);
    Check($"RenderTextSolid returns a surface: {solid->w}x{solid->h}", solid->w > 0 && solid->h > 0);
    Check("RenderTextSolid width matches GetStringSize", solid->w == helloWidth);
    var solidHeight = solid->h;
    Sdl.PInvoke.DestroySurface(solid);

    var blended = SdlTtf.RenderTextBlended(font, "Hello", 0, white);
    Check($"RenderTextBlended returns a surface: {blended->w}x{blended->h}", blended->w > 0 && blended->h > 0);
    Sdl.PInvoke.DestroySurface(blended);

    var shaded = SdlTtf.RenderTextShaded(font, "Hello", 0, white, black);
    Check($"RenderTextShaded returns a surface: {shaded->w}x{shaded->h}", shaded->w > 0 && shaded->h > 0);
    Sdl.PInvoke.DestroySurface(shaded);

    // --- Wrapped, LCD, and glyph render variants --------------------------

    var wrappedSolid = CheckSurface("RenderTextSolidWrapped", SdlTtf.RenderTextSolidWrapped(font, "Hello Hello", 0, white, helloWidth));
    Check($"wrapped solid is taller than one line: {wrappedSolid.Height} > {solidHeight}", wrappedSolid.Height > solidHeight);
    Check($"wrapped solid stays within the wrap width: {wrappedSolid.Width} <= {helloWidth}", wrappedSolid.Width <= helloWidth);

    var wrappedShaded = CheckSurface(
        "RenderTextShadedWrapped",
        SdlTtf.RenderTextShadedWrapped(font, "Hello Hello", 0, white, black, helloWidth)
    );
    Check($"wrapped shaded is taller than one line: {wrappedShaded.Height}", wrappedShaded.Height > solidHeight);

    var wrappedBlended = CheckSurface(
        "RenderTextBlendedWrapped",
        SdlTtf.RenderTextBlendedWrapped(font, "Hello Hello", 0, white, helloWidth)
    );
    Check($"wrapped blended is taller than one line: {wrappedBlended.Height}", wrappedBlended.Height > solidHeight);

    var lcd = CheckSurface("RenderTextLCD", SdlTtf.RenderTextLCD(font, "Hello", 0, white, black));
    Check($"RenderTextLCD matches GetStringSize: {lcd.Width}x{lcd.Height}", lcd.Width == helloWidth && lcd.Height == solidHeight);

    var wrappedLcd = CheckSurface(
        "RenderTextLCDWrapped",
        SdlTtf.RenderTextLCDWrapped(font, "Hello Hello", 0, white, black, helloWidth)
    );
    Check($"wrapped LCD is taller than one line: {wrappedLcd.Height}", wrappedLcd.Height > lcd.Height);

    var glyphSolid = CheckSurface("RenderGlyphSolid", SdlTtf.RenderGlyphSolid(font, 'A', white));
    Check($"RenderGlyphSolid is no wider than the text line: {glyphSolid.Width} <= {helloWidth}", glyphSolid.Width <= helloWidth);
    CheckSurface("RenderGlyphShaded", SdlTtf.RenderGlyphShaded(font, 'A', white, black));
    CheckSurface("RenderGlyphBlended", SdlTtf.RenderGlyphBlended(font, 'A', white));
    CheckSurface("RenderGlyphLCD", SdlTtf.RenderGlyphLCD(font, 'A', white, black));

    // --- Text objects on a surface text engine ---------------------------

    var engine = SdlTtf.CreateSurfaceTextEngine();
    Check("CreateSurfaceTextEngine returns a non-null engine", engine is not null);

    var text = SdlTtf.CreateText(engine, font, "Hello, world!", 0);
    try
    {
        Check("CreateText returns a non-null text object", text is not null);
        Check("GetTextProperties is non-zero", SdlTtf.GetTextProperties(text) != 0);
        Check("GetTextFont returns the source font", SdlTtf.GetTextFont(text).Pointer.Value == font.Pointer.Value);
        Check(
            "GetTextSize reports a positive size",
            SdlTtf.GetTextSize(text, out var textWidth, out var textHeight) && textWidth > 0 && textHeight > 0
        );

        Check("SetTextWrapWidth(80) succeeds", SdlTtf.SetTextWrapWidth(text, 80));
        Check(
            "GetTextWrapWidth reports 80",
            SdlTtf.GetTextWrapWidth(text, out var wrapWidth) && wrapWidth == 80
        );
        SdlTtf.SetTextWrapWidth(text, 0);

        Check("SetTextColor succeeds", SdlTtf.SetTextColor(text, 255, 128, 0, 255));
        Check(
            "GetTextColor returns the same bytes",
            SdlTtf.GetTextColor(text, out var r, out var g, out var b, out var a) && r == 255 && g == 128 && b == 0 && a == 255
        );

        Check("SetTextPosition(10, 20) succeeds", SdlTtf.SetTextPosition(text, 10, 20));
        Check(
            "GetTextPosition reports 10, 20",
            SdlTtf.GetTextPosition(text, out var px, out var py) && px == 10 && py == 20
        );

        Check("SetTextDirection(Ltr) succeeds", SdlTtf.SetTextDirection(text, TtfDirection.Ltr));
        Check("GetTextDirection reports Ltr", SdlTtf.GetTextDirection(text) == TtfDirection.Ltr);

        Check("SetTextScript(latn) succeeds", SdlTtf.SetTextScript(text, latn));
        Check("GetTextScript reports latn", SdlTtf.GetTextScript(text) == latn);

        TtfSubString substring;
        Check(
            "GetTextSubString(0) returns the text start",
            SdlTtf.GetTextSubString(text, 0, &substring)
                && (substring.flags & TtfSubStringFlags.TextStart) != 0
        );

        TtfSubString firstLine;
        Check(
            "GetTextSubStringForLine(0) returns a positive length",
            SdlTtf.GetTextSubStringForLine(text, 0, &firstLine) && firstLine.length > 0
        );

        var range = SdlTtf.GetTextSubStringsForRange(text, 0, -1);
        Check($"GetTextSubStringsForRange returns at least one entry: {range.Length}", range.Length > 0);

        Check("SetTextString replaces the content", SdlTtf.SetTextString(text, "Hi", 0));
        Check("AppendTextString adds text", SdlTtf.AppendTextString(text, " there", 0));
        Check("InsertTextString inserts at offset 2", SdlTtf.InsertTextString(text, 2, "!", 0));
        Check("DeleteTextString removes one byte", SdlTtf.DeleteTextString(text, 2, 1));
        Check("UpdateText succeeds", SdlTtf.UpdateText(text));
        Check("GetTextSize still reports a positive size", SdlTtf.GetTextSize(text, out var afterWidth, out _) && afterWidth > 0);
    }
    finally
    {
        SdlTtf.DestroyText(text);
        SdlTtf.DestroySurfaceTextEngine(engine);
    }

    // --- Substring navigation on a wrapped text object --------------------

    var wrapEngine = SdlTtf.CreateSurfaceTextEngine();
    var wrapText = SdlTtf.CreateText(wrapEngine, font, "Hello World", 0);
    try
    {
        Check("SetTextWrapWidth(helloWidth) succeeds", SdlTtf.SetTextWrapWidth(wrapText, helloWidth));

        TtfSubString line0;
        Check(
            "GetTextSubStringForLine(0) returns the first line",
            SdlTtf.GetTextSubStringForLine(wrapText, 0, &line0) && line0.line_index == 0 && line0.offset == 0 && line0.length > 0
        );
        Check(
            "the first line carries the text-start and line-start flags",
            (line0.flags & TtfSubStringFlags.TextStart) != 0 && (line0.flags & TtfSubStringFlags.LineStart) != 0
        );

        TtfSubString line1;
        Check(
            "GetTextSubStringForLine(1) returns the wrapped second line",
            SdlTtf.GetTextSubStringForLine(wrapText, 1, &line1)
                && line1.line_index == 1
                && line1.offset > line0.offset
                && line1.length > 0
        );

        TtfSubString pastEnd;
        var pastEndFound = SdlTtf.GetTextSubStringForLine(wrapText, 99, &pastEnd);
        Check(
            "GetTextSubStringForLine past the last line returns a zero-length end substring",
            pastEndFound && pastEnd.line_index == 2 && pastEnd.length == 0
                && (pastEnd.flags & TtfSubStringFlags.TextEnd) != 0
        );

        var centerX = line1.rect.x + (line1.rect.w / 2);
        var centerY = line1.rect.y + (line1.rect.h / 2);
        TtfSubString forPoint;
        Check(
            $"GetTextSubStringForPoint at the center of line 1 selects line 1: ({centerX}, {centerY})",
            SdlTtf.GetTextSubStringForPoint(wrapText, centerX, centerY, &forPoint)
                && forPoint.line_index == 1
                && forPoint.offset >= line1.offset
        );

        TtfSubString forFarPoint;
        Check(
            "GetTextSubStringForPoint outside the text clamps to the first cluster",
            SdlTtf.GetTextSubStringForPoint(wrapText, -1000, -1000, &forFarPoint)
                && forFarPoint.offset == 0
                && forFarPoint.line_index == 0
        );

        TtfSubString previous;
        Check(
            "GetPreviousTextSubString from line 1 walks back to line 0",
            SdlTtf.GetPreviousTextSubString(wrapText, &line1, &previous)
                && previous.line_index == 0
                && previous.offset < line1.offset
        );

        TtfSubString beforeStart;
        Check(
            "GetPreviousTextSubString from the first cluster returns an empty start",
            SdlTtf.GetPreviousTextSubString(wrapText, &line0, &beforeStart)
                && beforeStart.offset == 0
                && beforeStart.length == 0
        );

        var walker = line0;
        var reachedSecondLine = false;
        for (var i = 0; i < 32 && !reachedSecondLine; i++)
        {
            TtfSubString next;
            if (!SdlTtf.GetNextTextSubString(wrapText, &walker, &next))
                break;
            reachedSecondLine = next.offset == line1.offset;
            walker = next;
        }
        Check("GetNextTextSubString walks from the first line to the second", reachedSecondLine);

        var allSubstrings = SdlTtf.GetTextSubStringsForRange(wrapText, 0, -1);
        Check($"GetTextSubStringsForRange returns more than one entry: {allSubstrings.Length}", allSubstrings.Length > 1);

        var helloSpan = SdlTtf.GetTextSubStringsForRange(wrapText, 0, 5);
        Check(
            $"GetTextSubStringsForRange(0, 5) returns a shorter span: {helloSpan.Length} of {allSubstrings.Length}",
            helloSpan.Length >= 1 && helloSpan[0].offset == 0 && helloSpan.Length <= allSubstrings.Length
        );

        TtfSubString endCluster;
        Check(
            "GetTextSubString at the text length returns the text-end cluster",
            SdlTtf.GetTextSubString(wrapText, 11, &endCluster)
                && (endCluster.flags & TtfSubStringFlags.TextEnd) != 0
                && endCluster.offset == 11
        );

        TtfSubString afterEnd;
        Check(
            "GetNextTextSubString at the end returns the last cluster",
            SdlTtf.GetNextTextSubString(wrapText, &endCluster, &afterEnd)
                && afterEnd.cluster_index == endCluster.cluster_index
                && afterEnd.offset == endCluster.offset
        );

        var stale = line1;
        stale.offset += 1;
        TtfSubString staleNext;
        Check("GetNextTextSubString rejects a stale substring", !SdlTtf.GetNextTextSubString(wrapText, &stale, &staleNext));

        TtfSubString stalePrevious;
        Check("GetPreviousTextSubString rejects a stale substring", !SdlTtf.GetPreviousTextSubString(wrapText, &stale, &stalePrevious));
    }
    finally
    {
        SdlTtf.DestroyText(wrapText);
        SdlTtf.DestroySurfaceTextEngine(wrapEngine);
    }

    // --- OpenFontWithProperties ------------------------------------------

    var createProps = Sdl.PInvoke.CreateProperties();
    Check("CreateProperties returns a non-zero property set", createProps != 0);
    try
    {
        Check(
            "SetStringProperty stores the font filename",
            Sdl.PInvoke.SetStringProperty(createProps, SdlTtf.Constants.PropFontCreateFilenameString, fontPath) != 0
        );
        Check(
            "SetFloatProperty stores the font size",
            Sdl.PInvoke.SetFloatProperty(createProps, SdlTtf.Constants.PropFontCreateSizeFloat, 18f) != 0
        );
        using (var fromProps = SdlTtf.OpenFontWithProperties(createProps))
        {
            Check($"OpenFontWithProperties opens the requested size: {SdlTtf.GetFontSize(fromProps)}", SdlTtf.GetFontSize(fromProps) == 18f);
            Check("OpenFontWithProperties opens the requested family", SdlTtf.GetFontFamilyName(fromProps) == family);
            Check(
                "GetFontProperties returns the font's own, distinct property set",
                SdlTtf.GetFontProperties(fromProps) != 0 && SdlTtf.GetFontProperties(fromProps) != createProps
            );
            Check(
                $"the property-opened font keeps the face count: {SdlTtf.GetNumFontFaces(fromProps)}",
                SdlTtf.GetNumFontFaces(fromProps) == SdlTtf.GetNumFontFaces(font)
            );
        }
    }
    finally
    {
        Sdl.PInvoke.DestroyProperties(createProps);
    }

    var dpiProps = Sdl.PInvoke.CreateProperties();
    try
    {
        Sdl.PInvoke.SetStringProperty(dpiProps, SdlTtf.Constants.PropFontCreateFilenameString, fontPath);
        Sdl.PInvoke.SetFloatProperty(dpiProps, SdlTtf.Constants.PropFontCreateSizeFloat, 12f);
        Sdl.PInvoke.SetNumberProperty(dpiProps, SdlTtf.Constants.PropFontCreateHorizontalDpiNumber, 144);
        Sdl.PInvoke.SetNumberProperty(dpiProps, SdlTtf.Constants.PropFontCreateVerticalDpiNumber, 144);
        using var dpiFont = SdlTtf.OpenFontWithProperties(dpiProps);
        Check(
            "the horizontal-DPI and vertical-DPI properties reach GetFontDPI",
            SdlTtf.GetFontDPI(dpiFont, out var propsHdpi, out var propsVdpi)
                && propsHdpi == 144
                && propsVdpi == 144
                && SdlTtf.GetFontSize(dpiFont) == 12f
        );
    }
    finally
    {
        Sdl.PInvoke.DestroyProperties(dpiProps);
    }

    var faceCount = SdlTtf.GetNumFontFaces(font);
    var faceProps = Sdl.PInvoke.CreateProperties();
    try
    {
        Sdl.PInvoke.SetStringProperty(faceProps, SdlTtf.Constants.PropFontCreateFilenameString, fontPath);
        Sdl.PInvoke.SetFloatProperty(faceProps, SdlTtf.Constants.PropFontCreateSizeFloat, 16f);
        Sdl.PInvoke.SetNumberProperty(faceProps, SdlTtf.Constants.PropFontCreateFaceNumber, 0);
        using (var faceFont = SdlTtf.OpenFontWithProperties(faceProps))
        {
            Check("the face property opens face zero", SdlTtf.GetFontFamilyName(faceFont) == family);
        }

        Sdl.PInvoke.SetNumberProperty(faceProps, SdlTtf.Constants.PropFontCreateFaceNumber, faceCount);
        try
        {
            using var invalidFace = SdlTtf.OpenFontWithProperties(faceProps);
            Check("OpenFontWithProperties with an out-of-range face throws", false);
        }
        catch (SdlException)
        {
            Check("OpenFontWithProperties with an out-of-range face throws SdlException", true);
        }
    }
    finally
    {
        Sdl.PInvoke.DestroyProperties(faceProps);
    }

    var existingProps = Sdl.PInvoke.CreateProperties();
    try
    {
        Sdl.PInvoke.SetPointerProperty(existingProps, SdlTtf.Constants.PropFontCreateExistingFont, (void*)font.Pointer.Value);
        Sdl.PInvoke.SetFloatProperty(existingProps, SdlTtf.Constants.PropFontCreateSizeFloat, 28f);
        using var existingCopy = SdlTtf.OpenFontWithProperties(existingProps);
        Check(
            $"the existing-font property opens a distinct font at the new size: {SdlTtf.GetFontSize(existingCopy)}",
            existingCopy.Pointer.Value != font.Pointer.Value && SdlTtf.GetFontSize(existingCopy) == 28f
        );
        Check("the existing-font property keeps the family", SdlTtf.GetFontFamilyName(existingCopy) == family);
    }
    finally
    {
        Sdl.PInvoke.DestroyProperties(existingProps);
    }

    var ioStream = Sdl.PInvoke.IOFromFile(fontPath, "rb");
    Check("IOFromFile opens the font file", ioStream != 0);
    if (ioStream != 0)
    {
        var ioProps = Sdl.PInvoke.CreateProperties();
        try
        {
            Sdl.PInvoke.SetPointerProperty(ioProps, SdlTtf.Constants.PropFontCreateIostreamPointer, (void*)ioStream);
            Check(
                "SetFloatProperty stores the font size for the stream",
                Sdl.PInvoke.SetFloatProperty(ioProps, SdlTtf.Constants.PropFontCreateSizeFloat, 16f) != 0
            );
            using (var streamFont = SdlTtf.OpenFontWithProperties(ioProps))
            {
                Check($"the iostream property opens a font: {SdlTtf.GetFontSize(streamFont)}", SdlTtf.GetFontSize(streamFont) == 16f);
            }
            Check("the stream stays open when the autoclose property is unset", Sdl.PInvoke.CloseIO(ioStream) != 0);
        }
        finally
        {
            Sdl.PInvoke.DestroyProperties(ioProps);
        }
    }

    // The iostream offset property makes the loader start at a byte offset in the stream.
    var prefixedFontPath = Path.Combine(Path.GetTempPath(), "BRUTAL-prefixed-font.bin");
    try
    {
        var fontBytes = File.ReadAllBytes(fontPath);
        var prefixedBytes = new byte[32 + fontBytes.Length];
        fontBytes.CopyTo(prefixedBytes, 32);
        File.WriteAllBytes(prefixedFontPath, prefixedBytes);

        var prefixedStream = Sdl.PInvoke.IOFromFile(prefixedFontPath, "rb");
        Check("IOFromFile opens the prefixed font file", prefixedStream != 0);
        if (prefixedStream != 0)
        {
            var offsetProps = Sdl.PInvoke.CreateProperties();
            try
            {
                Sdl.PInvoke.SetPointerProperty(
                    offsetProps,
                    SdlTtf.Constants.PropFontCreateIostreamPointer,
                    (void*)prefixedStream
                );
                Sdl.PInvoke.SetFloatProperty(offsetProps, SdlTtf.Constants.PropFontCreateSizeFloat, 16f);
                Sdl.PInvoke.SetNumberProperty(offsetProps, SdlTtf.Constants.PropFontCreateIostreamOffsetNumber, 32);
                using (var offsetFont = SdlTtf.OpenFontWithProperties(offsetProps))
                {
                    Check(
                        "the iostream offset property starts the loader at the offset",
                        SdlTtf.GetFontFamilyName(offsetFont) == family
                    );
                }
            }
            finally
            {
                Sdl.PInvoke.DestroyProperties(offsetProps);
                Sdl.PInvoke.CloseIO(prefixedStream);
            }
        }
    }
    finally
    {
        File.Delete(prefixedFontPath);
    }

    var noSourceProps = Sdl.PInvoke.CreateProperties();
    try
    {
        Sdl.PInvoke.SetFloatProperty(noSourceProps, SdlTtf.Constants.PropFontCreateSizeFloat, 16f);
        try
        {
            using var noSource = SdlTtf.OpenFontWithProperties(noSourceProps);
            Check("OpenFontWithProperties without a filename or stream throws", false);
        }
        catch (SdlException)
        {
            Check("OpenFontWithProperties without a filename or stream throws SdlException", true);
        }
    }
    finally
    {
        Sdl.PInvoke.DestroyProperties(noSourceProps);
    }

    var noSizeProps = Sdl.PInvoke.CreateProperties();
    try
    {
        Sdl.PInvoke.SetStringProperty(noSizeProps, SdlTtf.Constants.PropFontCreateFilenameString, fontPath);
        try
        {
            using var noSize = SdlTtf.OpenFontWithProperties(noSizeProps);
            Check("OpenFontWithProperties without a size throws", false);
        }
        catch (SdlException)
        {
            Check("OpenFontWithProperties without a size throws SdlException", true);
        }
    }
    finally
    {
        Sdl.PInvoke.DestroyProperties(noSizeProps);
    }

    // --- IOStream close ownership -----------------------------------------

    // A custom stream with an instrumented close callback shows which side owns the
    // stream: the font when closeio is set, the caller when it is not.
    var ioBytes = File.ReadAllBytes(fontPath);

    var autoCloseState = new CountingIoStreamState(ioBytes);
    var autoCloseHandle = GCHandle.Alloc(autoCloseState);
    var autoCloseStream = OpenCountingIoStream(autoCloseHandle);
    try
    {
        Check("OpenIO accepts a custom SDL_IOStream", autoCloseStream != 0);
        if (autoCloseStream != 0)
        {
            var autoCloseFont = SdlTtf.OpenFontIO(autoCloseStream, true, 16f);
            Check(
                $"OpenFontIO(closeio: true) opens the font: {SdlTtf.GetFontSize(autoCloseFont)}",
                SdlTtf.GetFontSize(autoCloseFont) == 16f && SdlTtf.GetFontFamilyName(autoCloseFont) == family
            );
            Check(
                $"OpenFontIO(closeio: true) leaves the stream open until the font is disposed: {autoCloseState.CloseCount}",
                autoCloseState.CloseCount == 0
            );
            autoCloseFont.Dispose();
            Check(
                $"disposing a font opened with closeio: true closed the custom stream once: {autoCloseState.CloseCount}",
                autoCloseState.CloseCount == 1
            );
        }
    }
    finally
    {
        autoCloseHandle.Free();
    }

    var manualCloseState = new CountingIoStreamState(ioBytes);
    var manualCloseHandle = GCHandle.Alloc(manualCloseState);
    var manualCloseStream = OpenCountingIoStream(manualCloseHandle);
    try
    {
        Check("OpenIO accepts a second custom SDL_IOStream", manualCloseStream != 0);
        if (manualCloseStream != 0)
        {
            var manualCloseFont = SdlTtf.OpenFontIO(manualCloseStream, false, 16f);
            Check(
                $"OpenFontIO(closeio: false) opens the font: {SdlTtf.GetFontSize(manualCloseFont)}",
                SdlTtf.GetFontSize(manualCloseFont) == 16f && SdlTtf.GetFontFamilyName(manualCloseFont) == family
            );
            manualCloseFont.Dispose();
            Check(
                $"disposing a font opened with closeio: false leaves its stream open: {manualCloseState.CloseCount}",
                manualCloseState.CloseCount == 0
            );
            Check("CloseIO on the still-open custom stream succeeds", Sdl.PInvoke.CloseIO(manualCloseStream) != 0);
            Check(
                $"CloseIO called the custom stream's close callback once: {manualCloseState.CloseCount}",
                manualCloseState.CloseCount == 1
            );
        }
    }
    finally
    {
        manualCloseHandle.Free();
    }

    // --- Fallback fonts ---------------------------------------------------

    var differentSize = SdlTtf.OpenFont(fontPath, 40f);
    try
    {
        Check(
            $"AddFallbackFont accepts a fallback of a different size: {SdlTtf.GetFontSize(differentSize)} vs {SdlTtf.GetFontSize(font)}",
            SdlTtf.GetFontSize(differentSize) != SdlTtf.GetFontSize(font) && SdlTtf.AddFallbackFont(font, differentSize)
        );
    }
    finally
    {
        SdlTtf.ClearFallbackFonts(font);
        differentSize.Dispose();
    }

    var differentStyle = SdlTtf.OpenFont(fontPath, SdlTtf.GetFontSize(font));
    try
    {
        SdlTtf.SetFontStyle(differentStyle, TtfFontStyleFlags.Bold);
        Check(
            "AddFallbackFont accepts a fallback of a different style",
            SdlTtf.GetFontStyle(differentStyle) != SdlTtf.GetFontStyle(font) && SdlTtf.AddFallbackFont(font, differentStyle)
        );
    }
    finally
    {
        SdlTtf.ClearFallbackFonts(font);
        differentStyle.Dispose();
    }

    // Codepoints that mainstream text fonts omit but symbol fonts often provide.
    uint[] fallbackProbeCodePoints =
    [
        0x2600, // black sun
        0x2708, // airplane
        0x1D400, // mathematical bold capital A
        0x1F600, // grinning face
        0x1F300, // cyclone
        0x10FFFD, // private-use plane 16
        0x4E00, // CJK unified ideograph
        0x3042, // hiragana A
        0x0E01, // Thai ko kai
        0x0905, // Devanagari A
        0x0B80, // Tamil sign
    ];

    if (secondaryFontPath is null)
    {
        Console.WriteLine("NOTE: no secondary font with different coverage was found; fallback glyph coverage is untested");
    }
    else
    {
        var secondary = SdlTtf.OpenFont(secondaryFontPath, SdlTtf.GetFontSize(font));
        SdlTtf.SetFontSizeDPI(secondary, SdlTtf.GetFontSize(font), 96, 96);
        var bigFallback = SdlTtf.OpenFont(secondaryFontPath, 40f);
        SdlTtf.SetFontSizeDPI(bigFallback, 40f, 96, 96);
        try
        {
            // Pick a scalable glyph the primary font lacks: the fallback must render it,
            // and its height must change with the fallback's point size.
            uint fallbackCodePoint = 0;
            var sameSizeHeight = 0;
            var bigHeight = 0;
            foreach (var codePoint in fallbackProbeCodePoints)
            {
                if (SdlTtf.FontHasGlyph(font, codePoint) || !SdlTtf.FontHasGlyph(secondary, codePoint))
                    continue;

                var smallHeight = GlyphHeightOrZero(secondary, codePoint);
                var scaledHeight = GlyphHeightOrZero(bigFallback, codePoint);
                if (smallHeight > 0 && scaledHeight > smallHeight)
                {
                    sameSizeHeight = smallHeight;
                    bigHeight = scaledHeight;
                    fallbackCodePoint = codePoint;
                    break;
                }
            }

            Check($"the primary font lacks U+{fallbackCodePoint:X4} and the fallback provides it", fallbackCodePoint != 0);
            if (fallbackCodePoint != 0)
            {
                Check("AddFallbackFont satisfies a glyph from the fallback", SdlTtf.AddFallbackFont(font, secondary));
                Check("FontHasGlyph consults the fallback", SdlTtf.FontHasGlyph(font, fallbackCodePoint));

                var fallbackImage = SdlTtf.GetGlyphImage(font, fallbackCodePoint, out var fallbackImageType);
                Check(
                    $"GetGlyphImage renders the fallback glyph as {fallbackImageType} at the fallback's height {sameSizeHeight}",
                    fallbackImage is not null && fallbackImage->w > 0 && fallbackImage->h == sameSizeHeight
                );
                if (fallbackImage is not null)
                    Sdl.PInvoke.DestroySurface(fallbackImage);

                SdlTtf.RemoveFallbackFont(font, secondary);
                Check("RemoveFallbackFont removes the fallback coverage", !SdlTtf.FontHasGlyph(font, fallbackCodePoint));

                Check("AddFallbackFont accepts a differently sized fallback for the same glyph", SdlTtf.AddFallbackFont(font, bigFallback));
                var bigImage = SdlTtf.GetGlyphImage(font, fallbackCodePoint, out _);
                Check(
                    $"a differently sized fallback renders at its own height {bigHeight}, not {sameSizeHeight}",
                    bigImage is not null && bigImage->h == bigHeight && bigHeight > sameSizeHeight
                );
                if (bigImage is not null)
                    Sdl.PInvoke.DestroySurface(bigImage);
            }
        }
        finally
        {
            SdlTtf.ClearFallbackFonts(font);
            secondary.Dispose();
            bigFallback.Dispose();
        }
    }

    // --- Copies and error paths ------------------------------------------

    using (var copy = SdlTtf.CopyFont(font))
    {
        Check("CopyFont returns a distinct non-null font", !copy.IsNull() && copy.Pointer.Value != font.Pointer.Value);
    }

    try
    {
        using var missing = SdlTtf.OpenFont(Path.Combine(Path.GetTempPath(), "BRUTAL-does-not-exist.ttf"), 16f);
        Check("OpenFont on a missing file throws", false);
    }
    catch (SdlException)
    {
        Check("OpenFont on a missing file throws SdlException", true);
    }

    // Dispose on a default handle is a no-op.
    default(TtfFont).Dispose();
    Check("Dispose on a default handle is a no-op", true);

}

// Renders solid white text, hashes the surface pixels, and frees the surface.
static unsafe ulong RenderSolidHash(TtfFont font, string text)
{
    var surface = SdlTtf.RenderTextSolid(font, text, 0, new SdlColor { r = 255, g = 255, b = 255, a = 255 });
    var hash = HashSurface(surface);
    Sdl.PInvoke.DestroySurface(surface);
    return hash;
}

// FNV-1a over every byte of the surface, including row padding.
static unsafe ulong HashSurface(SdlSurface* surface)
{
    var pixels = new ReadOnlySpan<byte>(surface->pixels, surface->pitch * surface->h);
    ulong hash = 14695981039346656037UL;
    foreach (var value in pixels)
    {
        hash ^= value;
        hash *= 1099511628211UL;
    }
    return hash;
}

// Returns the glyph image height, or 0 when GetGlyphImage returns a null pointer.
static unsafe int GlyphHeightOrZero(TtfFont font, uint codePoint)
{
    var surface = SdlTtf.GetGlyphImage(font, codePoint, out _);
    if (surface is null)
        return 0;
    var height = surface->h;
    Sdl.PInvoke.DestroySurface(surface);
    return height;
}

// Asserts a rendered surface has positive dimensions, frees it, and returns its size.
static unsafe (int Width, int Height) CheckSurface(string name, SdlSurface* surface)
{
    var width = surface->w;
    var height = surface->h;
    Check($"{name} returns a surface: {width}x{height}", width > 0 && height > 0);
    Sdl.PInvoke.DestroySurface(surface);
    return (width, height);
}

// Builds an SDL_IOStream over bytes held by CountingIoStreamState.
static unsafe nint OpenCountingIoStream(GCHandle state)
{
    var iface = new SdlIOStreamInterface
    {
        version = (uint)sizeof(SdlIOStreamInterface),
        size = CountingIoStreamCallbacks.SizePointer,
        seek = CountingIoStreamCallbacks.SeekPointer,
        read = CountingIoStreamCallbacks.ReadPointer,
        write = CountingIoStreamCallbacks.WritePointer,
        flush = CountingIoStreamCallbacks.FlushPointer,
        close = CountingIoStreamCallbacks.ClosePointer,
    };
    return Sdl.PInvoke.OpenIO(&iface, (void*)GCHandle.ToIntPtr(state));
}

// Backing state for the custom SDL_IOStream; the close callback records how often it ran.
sealed class CountingIoStreamState(byte[] bytes)
{
    public byte[] Bytes { get; } = bytes;
    public long Position { get; set; }
    public int CloseCount { get; set; }
}

// Cdecl callbacks for the custom SDL_IOStream. The static delegates keep the native
// function pointers alive for as long as any stream can call them.
static unsafe class CountingIoStreamCallbacks
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SizeCallback(void* userdata);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate long SeekCallback(void* userdata, long offset, SdlIOWhence whence);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nuint ReadCallback(void* userdata, void* ptr, nuint size, SdlIOStatus* status);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nuint WriteCallback(void* userdata, void* ptr, nuint size, SdlIOStatus* status);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte FlushCallback(void* userdata, SdlIOStatus* status);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate byte CloseCallback(void* userdata);

    private static readonly SizeCallback s_size = Size;
    private static readonly SeekCallback s_seek = Seek;
    private static readonly ReadCallback s_read = Read;
    private static readonly WriteCallback s_write = Write;
    private static readonly FlushCallback s_flush = Flush;
    private static readonly CloseCallback s_close = Close;

    public static readonly delegate* unmanaged[Cdecl]<void*, long> SizePointer =
        (delegate* unmanaged[Cdecl]<void*, long>)Marshal.GetFunctionPointerForDelegate(s_size);

    public static readonly delegate* unmanaged[Cdecl]<void*, long, SdlIOWhence, long> SeekPointer =
        (delegate* unmanaged[Cdecl]<void*, long, SdlIOWhence, long>)Marshal.GetFunctionPointerForDelegate(s_seek);

    public static readonly delegate* unmanaged[Cdecl]<void*, void*, nuint, SdlIOStatus*, nuint> ReadPointer =
        (delegate* unmanaged[Cdecl]<void*, void*, nuint, SdlIOStatus*, nuint>)Marshal.GetFunctionPointerForDelegate(s_read);

    public static readonly delegate* unmanaged[Cdecl]<void*, void*, nuint, SdlIOStatus*, nuint> WritePointer =
        (delegate* unmanaged[Cdecl]<void*, void*, nuint, SdlIOStatus*, nuint>)Marshal.GetFunctionPointerForDelegate(s_write);

    public static readonly delegate* unmanaged[Cdecl]<void*, SdlIOStatus*, byte> FlushPointer =
        (delegate* unmanaged[Cdecl]<void*, SdlIOStatus*, byte>)Marshal.GetFunctionPointerForDelegate(s_flush);

    public static readonly delegate* unmanaged[Cdecl]<void*, byte> ClosePointer =
        (delegate* unmanaged[Cdecl]<void*, byte>)Marshal.GetFunctionPointerForDelegate(s_close);

    private static CountingIoStreamState State(void* userdata) =>
        (CountingIoStreamState)GCHandle.FromIntPtr((nint)userdata).Target!;

    private static long Size(void* userdata) => State(userdata).Bytes.LongLength;

    private static long Seek(void* userdata, long offset, SdlIOWhence whence)
    {
        var state = State(userdata);
        var origin = whence switch
        {
            SdlIOWhence.Set => 0L,
            SdlIOWhence.Cur => state.Position,
            SdlIOWhence.End => state.Bytes.LongLength,
            _ => -1L,
        };
        var target = origin + offset;
        if (origin < 0 || target < 0 || target > state.Bytes.LongLength)
            return -1;
        state.Position = target;
        return target;
    }

    private static nuint Read(void* userdata, void* ptr, nuint size, SdlIOStatus* status)
    {
        var state = State(userdata);
        var count = Math.Min((long)size, state.Bytes.LongLength - state.Position);
        if (count <= 0)
        {
            *status = SdlIOStatus.Eof;
            return 0;
        }

        Marshal.Copy(state.Bytes, (int)state.Position, (nint)ptr, (int)count);
        state.Position += count;
        if (count < (long)size)
            *status = SdlIOStatus.Eof;
        return (nuint)count;
    }

    private static nuint Write(void* userdata, void* ptr, nuint size, SdlIOStatus* status)
    {
        *status = SdlIOStatus.Writeonly;
        return 0;
    }

    private static byte Flush(void* userdata, SdlIOStatus* status) => 1;

    private static byte Close(void* userdata)
    {
        State(userdata).CloseCount++;
        return 1;
    }
}
