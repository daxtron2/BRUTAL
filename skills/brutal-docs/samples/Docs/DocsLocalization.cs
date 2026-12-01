/*
 * DocsLocalization
 *
 * Exercises Brutal.Localization: LStringId construction and case sensitivity,
 * LString creation, named replacements, formatting with and without a
 * RingBufferWriter<char>, localization through LocalizedStrings and the LStrings
 * wrapper, localization validation (unknown, missing, reordered, and repeated
 * placeholders), the fixed-buffer length hints, an IFixedBufferWriter implementation,
 * ElementsWritten, and a ResX round trip through ResXWriter and ResXReader, including
 * the RootHeader line endings and the synchronous and asynchronous JSON conversions.
 * Prints and asserts every result.
 */

#:package Ahwoo.Brutal.Localization@2026.10.3
#:package Ahwoo.Brutal.Core@2026.10.4
#:package Ahwoo.Brutal.Logging@2026.10.3

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Brutal;
using Brutal.Localization;
using Brutal.Localization.FixedBuffers;
using Brutal.Localization.ResX;

Console.WriteLine("== defaults ==");

var pattern = DefaultOptions.ReplacementPattern();
Console.WriteLine($"pattern=\"{pattern}\" options={pattern.Options}");
Check((int)DefaultOptions.FormatInitialSpanLength == 256, "DefaultOptions.FormatInitialSpanLength is 256");
Check((int)LStringGlobalOptions.FormatInitialSpanLength == 256, "LStringGlobalOptions.FormatInitialSpanLength starts at 256");
Check(pattern.IsMatch("{Name}") && pattern.IsMatch("{name}"), "the default pattern matches {Name} and {name}");
Check((int)LengthHint.NonZeroLengthHint == int.MinValue, "LengthHint.NonZeroLengthHint is int.MinValue");
Check((int)LengthHint.MaxLengthHint == int.MinValue + 1, "LengthHint.MaxLengthHint is int.MinValue + 1");

Console.WriteLine("== LStringId ==");

var greetingId = LStringId.From("Greeting");
Check(greetingId.ToString() == "Greeting", "LStringId.From stores the id");
Check(LStringId.From("Greeting") == greetingId, "record equality matches the same id");
Check(LStringId.From("greeting") != greetingId, "LStringId equality is case-sensitive");
Check(new LStringId("Greeting".AsSpan()) == greetingId, "the span constructor stores the same id");
string? defaultIdText = default(LStringId).ToString();
Check(defaultIdText is null, "default(LStringId).ToString() returns null");

var emptyIdThrew = false;
try
{
    _ = LStringId.From("");
}
catch (ArgumentException)
{
    emptyIdThrew = true;
}
Check(emptyIdThrew, "LStringId.From(\"\") throws ArgumentException");

Console.WriteLine("== LString formatting ==");

var greeting = new LString(greetingId, "Hello, {Name}! You have {Count} messages.");
Check(greeting.Template == "Hello, {Name}! You have {Count} messages.", "Template returns the template string");
Check(greeting.Localized == greeting.Template, "a new LString is not localized");
Check(greeting.Format("Ada", 3) == "Hello, Ada! You have 3 messages.", "Format fills named replacements in template order");
Check(greeting.ReplacementPattern.ToString() == pattern.ToString(), "LString.ReplacementPattern is the default pattern");

var plain = new LString("Plain", "No replacements.");
Check(plain.Format() == "No replacements.", "a zero-replacement LString formats to its text");

var wrongCountThrew = false;
try
{
    _ = greeting.Format("Ada");
}
catch (ArgumentException)
{
    wrongCountThrew = true;
}
Check(wrongCountThrew, "Format throws when the argument count does not match");

greeting.Localize("Hallo, {Name}! Je hebt {Count} berichten.");
Check(greeting.Localized == "Hallo, {Name}! Je hebt {Count} berichten.", "Localize replaces the active string");
Check(greeting.Format("Ada", 3) == "Hallo, Ada! Je hebt 3 berichten.", "Format uses the localized string");

var reordered = new LString("Reordered", "{A} then {B}");
reordered.Localize("{B} comes before {A}");
Check(reordered.Format("first", "second") == "second comes before first", "arguments follow template positions when the localization reorders placeholders");

greeting.RemoveLocalization();
Check(greeting.Localized == greeting.Template, "RemoveLocalization restores the template");
greeting.Localize("Hallo, {Name}! Je hebt {Count} berichten.");

Console.WriteLine("== localization validation ==");

var bad = new LString("Bad", "{Count} items for {Name}");
var unknownThrew = false;
try
{
    bad.Localize("{Count} artikelen voor {Naam}");
}
catch (ArgumentException ex)
{
    unknownThrew = ex.Message.Contains("Unknown replacement variable");
    Console.WriteLine($"unknown placeholder: {ex.Message}");
}
Check(unknownThrew, "Localize rejects an unknown placeholder");
Check(bad.Localized == "{Count} artikelen voor {Naam}", "a failed Localize leaves the rejected text in Localized");

var missingThrew = false;
try
{
    bad.Localize("{Count} artikelen");
}
catch (ArgumentException ex)
{
    missingThrew = ex.Message.Contains("Incorrect replacement count");
    Console.WriteLine($"missing placeholder: {ex.Message}");
}
Check(missingThrew, "Localize rejects a localization with fewer placeholders");

bad.Localize("{Name} heeft {Count} items");
Check(bad.Format(3, "Ada") == "Ada heeft 3 items", "Localize recovers after a failed validation and arguments keep template order");

var caseString = new LString("Case", "Hello {Name}");
var caseThrew = false;
try
{
    caseString.Localize("Hallo {name}");
}
catch (ArgumentException)
{
    caseThrew = true;
}
Check(caseThrew, "localized placeholder names are matched case-sensitively");
caseString.Localize("Hallo {Name}");
Check(caseString.Format("Ada") == "Hallo Ada", "a case-correct localization is accepted");

var duplicate = new LString("Duplicate", "{A} {B}");
duplicate.Localize("{A} {A}");
Check(duplicate.Format("one", "two") == "one one", "Localize accepts a repeated placeholder and Format reuses the first argument");

Console.WriteLine("== LocalizedStrings ==");

var env = new LocalizedStrings();
Check(env.LocalizedStringProvider is null, "a new LocalizedStrings has no provider");

var lookups = 0;
var envString = env.Create("Env.Greeting", "Hello {Name}");
env.SetLocalizedStringProvider(
    (LString lString, [NotNullWhen(true)] out string? localized) =>
    {
        lookups++;
        if (lString.Id.ToString() == "Env.Greeting")
        {
            localized = "Bonjour {Name}";
            return true;
        }

        localized = null;
        return false;
    }
);
Check(lookups == 1, "SetLocalizedStringProvider localizes the existing instances");
Check(envString.Localized == "Bonjour {Name}", "the existing LString is localized");
Check(envString.Format("Ada") == "Bonjour Ada", "the localized string formats with named replacements");

var envPlain = env.Create("Env.Missing", "Untranslated {X}");
Check(lookups == 2, "the provider is asked for every new LString");
Check(envPlain.Localized == "Untranslated {X}", "a missing translation keeps the template");

var nullProviderThrew = false;
try
{
    env.SetLocalizedStringProvider(null!);
}
catch (ArgumentNullException)
{
    nullProviderThrew = true;
}
Check(nullProviderThrew, "SetLocalizedStringProvider(null) throws ArgumentNullException");

env.RemoveLocalizedStringProvider();
Check(envString.Localized == envString.Template, "removing the provider restores templates");
Check(envPlain.Localized == envPlain.Template, "removing the provider restores every instance");

Check(env.TryGet(LStringId.From("Env.Greeting"), out var found) && ReferenceEquals(found, envString), "TryGet returns the stored instance");
Check(env.LStringInstances.Count == 2, "LStringInstances reports both strings");
Check(env.Remove(LStringId.From("Env.Greeting")), "Remove reports a successful removal");
Check(env.LStringInstances.Count == 1, "Remove drops the string");
env.RemoveAll();
Check(env.LStringInstances.Count == 0, "RemoveAll clears the set");

var duplicateEnv = new LocalizedStrings();
duplicateEnv.Create("Dup", "first");
var duplicateCreateThrew = false;
try
{
    duplicateEnv.Create("Dup", "second");
}
catch (ArgumentException)
{
    duplicateCreateThrew = true;
}
Check(duplicateCreateThrew, "Create rejects a duplicate id");

Console.WriteLine("== LStrings wrapper ==");

LStrings.RemoveAll();
var wrapped = LStrings.Create("Wrap", "Wrapped {Value}");
Check(LStrings.TryGet(LStringId.From("Wrap"), out var wrappedFound) && ReferenceEquals(wrappedFound, wrapped), "LStrings.TryGet returns the created instance");
Check(LStrings.LStringInstances.Count == 1, "LStrings.LStringInstances reports the instance");
LStrings.SetLocalizedStringProvider(
    (LString lString, [NotNullWhen(true)] out string? localized) =>
    {
        if (lString.Id.ToString() == "Wrap")
        {
            localized = "Enveloppé {Value}";
            return true;
        }

        localized = null;
        return false;
    }
);
Check(wrapped.Localized == "Enveloppé {Value}", "LStrings.SetLocalizedStringProvider localizes the instance");
LStrings.RemoveLocalizedStringProvider();
Check(wrapped.Localized == "Wrapped {Value}", "LStrings.RemoveLocalizedStringProvider restores the template");
Check(LStrings.Remove(LStringId.From("Wrap")), "LStrings.Remove removes the instance");
Check(!LStrings.TryGet(LStringId.From("Wrap"), out _), "the removed instance is gone");

Console.WriteLine("== fixed buffers ==");

Span<char> buffer = stackalloc char[64];
var ringWriter = new RingBufferWriter<char>(buffer);
var firstWrite = greeting.Format(ringWriter, "Ada", 3).ToString();
Check(firstWrite == "Hallo, Ada! Je hebt 3 berichten.", "Format writes the localized string into a RingBufferWriter");
var secondWrite = greeting.Format(ringWriter, "Bob", 1).ToString();
Check(secondWrite == "Hallo, Bob! Je hebt 1 berichten.", "a second Format call writes from the writer's unchanged position");
Check(ringWriter.GetSpan(LengthHint.NonZeroLengthHint).Length == 64, "Format does not advance the caller's RingBufferWriter");

Span<char> fullBuffer = stackalloc char[4];
var fullWriter = new RingBufferWriter<char>(fullBuffer);
fullWriter.Advance(4);
var advanceThrew = false;
try
{
    fullWriter.Advance(1);
}
catch (ArgumentOutOfRangeException)
{
    advanceThrew = true;
}
Check(advanceThrew, "Advance rejects advancing past the end");

var zeroHintThrew = false;
try
{
    _ = ringWriter.GetSpan(0);
}
catch (ArgumentOutOfRangeException)
{
    zeroHintThrew = true;
}
Check(zeroHintThrew, "GetSpan rejects a zero hint");

Span<char> small = stackalloc char[8];
var ring = new RingBufferWriter<char>(small);
Check(ring.GetSpan(LengthHint.MaxLengthHint).Length == 8, "MaxLengthHint returns the full capacity");
ring.Advance(2);
Check(ring.GetSpan(LengthHint.MaxLengthHint).Length == 8, "the ring resets when the remaining storage is too small");

var nonZeroRing = new RingBufferWriter<char>(small);
Check(nonZeroRing.GetSpan(LengthHint.NonZeroLengthHint).Length == 8, "NonZeroLengthHint returns the full empty buffer");
nonZeroRing.Advance(5);
Check(nonZeroRing.GetSpan(LengthHint.NonZeroLengthHint).Length == 3, "NonZeroLengthHint returns the remaining storage");

var emptySpanThrew = false;
try
{
    _ = new RingBufferWriter<char>(Span<char>.Empty);
}
catch (ArgumentException)
{
    emptySpanThrew = true;
}
Check(emptySpanThrew, "the RingBufferWriter constructor rejects an empty span");

Console.WriteLine("== IFixedBufferWriter contract ==");

Span<char> fixedStorage = stackalloc char[64];
var fixedWriter = new FixedMemoryWriter(fixedStorage);
var fixedSpan = fixedWriter.GetSpan(LengthHint.NonZeroLengthHint);
Check(!fixedSpan.IsEmpty && fixedSpan.Length == 64, "a custom IFixedBufferWriter over stackalloc storage returns the full storage");
fixedWriter.Advance(16);
Check(fixedWriter.GetSpan(LengthHint.MaxLengthHint).Length == 64, "MaxLengthHint returns the fixed capacity whatever the position is");
Check(fixedWriter.GetSpan(LengthHint.NonZeroLengthHint).Length == 48, "NonZeroLengthHint returns the remaining fixed storage");

var customWrite = greeting.Format(fixedWriter, "Ada", 3).ToString();
Check(customWrite == "Hallo, Ada! Je hebt 3 berichten.", "Format writes through a custom IFixedBufferWriter");

var exhausted = new FixedMemoryWriter(stackalloc char[4]);
exhausted.Advance(4);
var exhaustedThrew = false;
try
{
    _ = exhausted.GetSpan(LengthHint.NonZeroLengthHint);
}
catch (ArgumentException)
{
    exhaustedThrew = true;
}
Check(exhaustedThrew, "GetSpan throws rather than returning an empty span when no storage remains");
var exhaustedTry = exhausted.TryGetSpan(LengthHint.NonZeroLengthHint, out var exhaustedSpan);
Check(!exhaustedTry && exhaustedSpan.IsEmpty, "TryGetSpan reports an exhausted writer without returning a non-empty span");

Console.WriteLine("== ElementsWritten ==");

Span<char> handlerBuffer = stackalloc char[16];
var handler = new MemoryExtensions.TryWriteInterpolatedStringHandler(3, 0, handlerBuffer, out var shouldAppend);
Check(shouldAppend, "the handler accepts a 16-char destination");
handler.AppendLiteral("abc");
Check(handler.ElementsWritten() == 3, "ElementsWritten reports the written elements");
Console.WriteLine($"elementsWritten={handler.ElementsWritten()}");

Console.WriteLine("== ResX round trip ==");

var resxPath = Path.Combine(Path.GetTempPath(), $"brutal-docs-localization-{Guid.NewGuid():N}.resx");
try
{
    using (var resxWriter = new ResXWriter(resxPath))
    {
        resxWriter.AddString("Greeting", "Hello, {Name}!", "template string");
        resxWriter.AddString("Plain", "Hello");
    }

    var resxText = File.ReadAllText(resxPath);
    Console.WriteLine($"resx bytes={resxText.Length}");
    Check(resxText.Contains("<data name=\"Greeting\""), "ResXWriter writes a data element");
    Check(resxText.Contains("<comment>template string</comment>"), "ResXWriter writes the comment element");

    var reader = new ResXReader(resxPath);
    var data = reader.Data;
    Check(data.Count == 2, "ResXReader reads both entries");
    Check(data["Greeting"].Value == "Hello, {Name}!", "the greeting value round-trips");
    Check(data["Greeting"].Comment == "template string", "the greeting comment round-trips");
    Check(data["Plain"].Comment is null, "a missing comment stays null");
    Check(data["Greeting"] == new ResXData("Greeting", "Hello, {Name}!", "template string"), "ResXData equality compares all members");

    var keys = new List<string>();
    var enumerator = reader.GetEnumerator();
    while (enumerator.MoveNext())
        keys.Add((string)enumerator.Key);
    Check(keys.Count == 2 && keys.Contains("Greeting") && keys.Contains("Plain"), "GetEnumerator yields the data keys");

    reader.Close();
    var closedThrew = false;
    try
    {
        _ = reader.Data;
    }
    catch (InvalidOperationException)
    {
        closedThrew = true;
    }
    Check(closedThrew, "a closed ResXReader rejects Data access");
    reader.Dispose();

    var parsed = ResXFile.Parse(resxText);
    Check(parsed.Count == 2, "ResXFile.Parse reads both entries");
    var parsedFile = new ResXFile(parsed);
    Console.WriteLine($"jsonReflection={System.Text.Json.JsonSerializer.IsReflectionEnabledByDefault}");
    var json = ResXConvert.ToJson(parsedFile);
    Check(json.Contains("\"Greeting\""), "ResXConvert.ToJson emits the names");
    var prettifyThrew = false;
    try
    {
        _ = ResXConvert.ToJson(parsedFile, prettify: true);
    }
    catch (InvalidOperationException)
    {
        prettifyThrew = true;
    }
    Check(prettifyThrew, "ToJson(prettify: true) needs reflection-based JSON serialization");
    var jsonAsync = await ResXConvert.ToJsonAsync(parsedFile);
    Check(jsonAsync == json, "ToJsonAsync returns the same JSON as ToJson");
    Check(jsonAsync.Contains("\"comment\":null"), "ToJsonAsync writes a null comment as JSON null");
    var asyncPrettifyThrew = false;
    try
    {
        _ = await ResXConvert.ToJsonAsync(parsedFile, prettify: true);
    }
    catch (InvalidOperationException)
    {
        asyncPrettifyThrew = true;
    }
    Check(asyncPrettifyThrew, "ToJsonAsync(prettify: true) needs reflection-based JSON serialization");
    var accentFile = new ResXFile(new[] { new ResXData("Accent", "Café", null) });
    var escapedAsync = await ResXConvert.ToJsonAsync(accentFile, unsafeEncoder: false);
    var relaxedAsync = await ResXConvert.ToJsonAsync(accentFile);
    Check(escapedAsync.Contains("Caf\\u00E9") && !escapedAsync.Contains("Café"), "ToJsonAsync(unsafeEncoder: false) escapes non-ASCII text");
    Check(relaxedAsync.Contains("Café"), "ToJsonAsync keeps non-ASCII text with the default unsafe encoder");
    var markdown = ResXConvert.ToMarkdown(parsedFile);
    Check(markdown.Contains("### Greeting"), "ResXConvert.ToMarkdown emits the names");
    var csharp = ResXConvert.ToCSharp(parsedFile);
    Check(csharp.Contains("public string Greeting"), "ResXConvert.ToCSharp emits fields");
}
finally
{
    File.Delete(resxPath);
}

Console.WriteLine("== RootHeader line endings ==");

Check(!ResXFile.RootHeader.Contains('\r'), "ResXFile.RootHeader contains no CR characters");
Check(ResXFile.RootHeader.Contains('\n'), "ResXFile.RootHeader uses LF line endings");
Check(!ResXFile.RootHeader.Contains("\r\n"), "ResXFile.RootHeader has no CRLF pair");

var headerFile = new ResXFile(new[] { new ResXData("Header", "value", null) });
var headerBuilt = headerFile.Build();
Check(headerBuilt.Contains("  <!-- "), "Build prefixes the RootHeader text with two spaces");
Check(
    headerBuilt.Contains("\n<xsd:schema id=\"root\""),
    "Build leaves the RootHeader schema line unindented because the constant splits on CRLF and has none"
);

var crlfText = headerBuilt.Replace("\r\n", "\n").Replace("\n", "\r\n");
Check(crlfText.Contains("\r\n<xsd:schema id=\"root\""), "the CRLF input places a CRLF before the RootHeader schema line");
var crlfParsed = new ResXFile(ResXFile.Parse(crlfText));
Check(crlfParsed.DataDictionary.Count == 1, "ResXFile.Parse accepts the CRLF document");
var crlfBuilt = crlfParsed.Build();
Check(crlfBuilt.Contains("\n<xsd:schema id=\"root\""), "Build after parsing CRLF input still writes the LF RootHeader lines");
Check(!crlfBuilt.Contains("\r\n  <xsd:schema id=\"root\""), "Build does not copy CRLF indentation from parsed input");

var badRootThrew = false;
try
{
    _ = ResXFile.Parse("<notroot />");
}
catch (ResXBadRootTagException)
{
    badRootThrew = true;
}
Check(badRootThrew, "ResXFile.Parse rejects a non-root document element");

var noAttributeThrew = false;
try
{
    _ = ResXFile.Parse("<root><data><value>x</value></data></root>");
}
catch (ResXNoAttributeException)
{
    noAttributeThrew = true;
}
Check(noAttributeThrew, "ResXFile.Parse rejects data without a name attribute");

var noValueThrew = false;
try
{
    _ = ResXFile.Parse("<root><data name=\"x\" /></root>");
}
catch (ResXNoValueException)
{
    noValueThrew = true;
}
Check(noValueThrew, "ResXFile.Parse rejects data without a value element");

using (var duplicateWriter = new ResXWriter(new StringWriter()))
{
    duplicateWriter.AddString("Same", "a");
    var duplicateStringThrew = false;
    try
    {
        duplicateWriter.AddString("Same", "b");
    }
    catch (ArgumentException)
    {
        duplicateStringThrew = true;
    }
    Check(duplicateStringThrew, "AddString rejects a duplicate name");
}

Console.WriteLine("all localization checks passed");

static void Check(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException($"FAILED: {description}");

    Console.WriteLine($"PASS {description}");
}

// A non-wrapping IFixedBufferWriter over caller-supplied fixed storage. It shows the interface
// contract from the outside: GetSpan never returns an empty span, and it throws when the storage
// is exhausted instead of reporting an empty one.
internal ref struct FixedMemoryWriter : IFixedBufferWriter<char>
{
    private readonly Span<char> _span;
    private int _position;

    public FixedMemoryWriter(Span<char> span)
    {
        if (span.IsEmpty)
            throw new ArgumentException("Span must not be empty", nameof(span));

        _span = span;
        _position = 0;
    }

    public void Advance(ElementCount count)
    {
        if (count < 0 || count > _span.Length - _position)
            throw new ArgumentOutOfRangeException(nameof(count));

        _position += count;
    }

    public Span<char> GetSpan(ElementCount lengthHint)
    {
        if (!TryGetSpan(lengthHint, out var span) || span.IsEmpty)
            throw new ArgumentException("Out of buffer.", nameof(lengthHint));

        return span;
    }

    public bool TryGetSpan(ElementCount lengthHint, out Span<char> spanOut)
    {
        if (lengthHint == LengthHint.MaxLengthHint)
        {
            spanOut = _span;
            return true;
        }

        var remaining = _span[_position..];
        if (lengthHint == LengthHint.NonZeroLengthHint)
        {
            spanOut = remaining;
            return !spanOut.IsEmpty;
        }

        if (lengthHint <= 0)
            throw new ArgumentOutOfRangeException(nameof(lengthHint));

        spanOut = remaining;
        return remaining.Length >= lengthHint;
    }
}
