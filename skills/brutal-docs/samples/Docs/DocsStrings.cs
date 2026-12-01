/*
 * DocsStrings
 *
 * Exercises the Brutal.Strings types: String8 construction, byte layout, slicing,
 * equality, ordinal comparison and search, IString/IString8, Utf8 conversion and
 * scratch buffers, Utf16 and Utf16Formatter, Utf<TChar> formatting and alignment,
 * Unicode rune and grapheme counts, StringBuilder<byte> and its pool,
 * ValueStringBuilder<byte> over a stack buffer, allocation-free building loops,
 * RefString8 and its marshaller, null-terminated conversion, RefString8Array,
 * and the nested Utf8.Path helpers. Prints every observed length, byte value and
 * decoded text, then asserts them.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Strings@2026.10.2
#:package Ahwoo.Brutal.Core@2026.10.4

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal;
using Brutal.Pointers;
using Brutal.Strings;
using Brutal.Strings.Extensions;
using StringBuilder8 = Brutal.Strings.StringBuilder<byte>;
using ValueStringBuilder8 = Brutal.Strings.ValueStringBuilder<byte>;

// ---------------------------------------------------------------------------
// String8: construction, byte layout, slicing
// ---------------------------------------------------------------------------
Console.WriteLine("== String8 ==");

var hello = new String8("héllo");
Console.WriteLine($"new String8(\"héllo\"): Length={hello.Length} Chars.Length={hello.Chars.Length} text={hello.ToString16()} hex={Convert.ToHexString(hello.AsSpan())}");
Check(hello.Length == 6, "String8(String16View) encodes UTF-16 to UTF-8 and counts bytes");
Check(Convert.ToHexString(hello.AsSpan()) == "68C3A96C6C6F", "the bytes are 68 C3 A9 6C 6C 6F");
Check(hello.ToString16() == "héllo", "ToString16 decodes back to the original text");
Check(hello.Chars.Length == hello.Length, "Chars excludes the trailing null byte");

unsafe
{
    fixed (byte* pinned = hello)
    {
        Console.WriteLine($"pinned bytes: p[0]=0x{pinned[0]:X2} p[Length]=0x{pinned[hello.Length]:X2}");
        Check(pinned[0] == 0x68, "GetPinnableReference points at the first byte");
        Check(pinned[hello.Length] == 0, "the backing array keeps a trailing null byte");
    }
}

var head = hello.Slice(0, 1);
var tail = hello[1..];
var mid = hello[1];
Console.WriteLine($"Slice(0,1)=\"{head.ToString16()}\" [1..]=\"{tail.ToString16()}\" [1]=0x{mid:X2}");
Check(head.ToString16() == "h", "Slice(start, count) copies the requested byte range");
Check(tail.ToString16() == "éllo", "the Range indexer returns the remaining bytes");
Check(mid == 0xC3, "the indexer addresses bytes, so index 1 is the first byte of the two-byte é");

var sourceBytes = new byte[] { (byte)'a', (byte)'b' };
var copied = new String8(sourceBytes);
sourceBytes[0] = (byte)'X';
Console.WriteLine($"String8(byte[]) survives a later source mutation: \"{copied.ToString16()}\"");
Check(copied.ToString16() == "ab", "String8(String8View) copies the source bytes");

var adopted = new byte[] { (byte)'h', (byte)'i', 0 };
var moved = String8.Move(adopted);
adopted[0] = (byte)'X';
Console.WriteLine($"Move(null-terminated) after mutating the source: \"{moved.ToString16()}\"");
Check(moved.ToString16() == "Xi", "Move adopts a null-terminated array without copying");

var unterminated = new byte[] { (byte)'h', (byte)'i' };
var movedCopy = String8.Move(unterminated);
unterminated[0] = (byte)'X';
Console.WriteLine($"Move(not null-terminated) after mutating the source: \"{movedCopy.ToString16()}\"");
Check(movedCopy.ToString16() == "hi", "Move copies an array that is not null-terminated");

var clone = (String8)hello.Clone();
Console.WriteLine($"Clone equals original: {clone.Equals(hello)}");
Check(clone.Equals(hello) && !ReferenceEquals(clone, hello), "Clone produces an equal copy");

// ---------------------------------------------------------------------------
// String8: equality, comparison, search
// ---------------------------------------------------------------------------
Console.WriteLine("== String8 comparison ==");

var same = new String8("héllo");
var other = new String8("hzllo");
Console.WriteLine($"Equals(same)={hello.Equals(same)} =={hello == same} !={hello != other} CompareTo(other)={hello.CompareTo(other)} hashEqual={hello.GetHashCode() == same.GetHashCode()}");
Check(hello.Equals(same) && hello == same && !(hello != same), "equal bytes compare equal");
Check(hello.CompareTo(other) > 0, "CompareTo orders by ordinal bytes, so the C3 of é sorts after z (0x7A)");
Check(hello.GetHashCode() == same.GetHashCode(), "equal strings share a hash code");

Console.WriteLine($"Compare: empty->hello={String8.Empty.Compare(hello.Chars)} empty->empty={String8.Empty.Compare(String8.Empty.Chars)} hello->hello={hello.Compare(hello.Chars)} hello[0..3]->same[0..3]={hello.Compare(0, same.Chars, 0, 3)}");
Check(String8.Empty.Compare(hello.Chars) == -1, "Compare returns -1 when the left side is empty");
Check(String8.Empty.Compare(String8.Empty.Chars) == -1, "Compare(empty, empty) is -1, not 0");
Check(hello.Compare(hello.Chars) == 0, "Compare of identical bytes returns 0");
Check(hello.Compare(0, same.Chars, 0, 3) == 0, "the indexed Compare returns 0 for equal byte ranges");

Console.WriteLine($"StartsWith(hé)={hello.StartsWith("hé"u8)} EndsWith(lo)={hello.EndsWith("lo"u8)} StartsWith(h)={hello.StartsWith((byte)'h')} Contains(llo)={hello.Contains("llo"u8)}");
Check(hello.StartsWith("hé"u8) && hello.EndsWith("lo"u8), "StartsWith and EndsWith match byte prefixes and suffixes");
Check(hello.StartsWith((byte)'h') && hello.EndsWith((byte)'o'), "the char overloads match single bytes");
Check(hello.Contains("llo"u8) && !hello.Contains("xyz"u8), "Contains reports substring presence");

var llo = hello.IndexOf("llo"u8);
var lastL = hello.LastIndexOf("l"u8);
var lastLBounded = hello.LastIndexOf((byte)'l', 2);
Console.WriteLine($"IndexOf(\"llo\")={llo} LastIndexOf(\"l\")={lastL} LastIndexOf('l', 2)={lastLBounded} BCL LastIndexOf('l', 2)={ "héllo".LastIndexOf('l', 2) } IndexOfAny(\"é\")={hello.IndexOfAny("é"u8)}");
Check(llo == 3, "IndexOf(String8View) returns the byte offset");
Check(lastL == 4, "LastIndexOf(String8View) with no start index searches the whole string");
Check(lastLBounded == 4, "LastIndexOf(char, startIndex) scans forward from startIndex over startIndex+1 bytes and returns 4, where the BCL returns 2");
Check(hello.IndexOfAny("é"u8) == 1, "IndexOfAny finds the first byte of é");

// ---------------------------------------------------------------------------
// IString / IString8
// ---------------------------------------------------------------------------
Console.WriteLine("== IString / IString8 ==");

IString8 asInterface = hello;
IString<byte> asGeneric = hello;
Console.WriteLine($"IString8: Length={asInterface.Length} IsEmpty={asInterface.IsEmpty} [0]=0x{asInterface[0]:X2} Chars={Convert.ToHexString(asInterface.Chars)}");
Check(asInterface.Length == 6 && !asInterface.IsEmpty && asInterface[0] == 0x68, "IString8 exposes the same bytes");
Check(asInterface.AsSpan().SequenceEqual(hello.Chars), "IString8.AsSpan returns the same bytes");
Check(asGeneric.Length == 6 && asGeneric[0] == 0x68, "IString<byte> is the base contract");

Span<byte> copyDestination = stackalloc byte[8];
hello.CopyTo(copyDestination);
Console.WriteLine($"CopyTo into 8 bytes: {Convert.ToHexString(copyDestination[..6])}");
Check(copyDestination[..6].SequenceEqual(hello.Chars), "IString8Extensions.CopyTo copies the characters");

Span<byte> shortDestination = stackalloc byte[2];
var copyThrew = false;
try
{
    hello.CopyTo(shortDestination);
}
catch (ArgumentException)
{
    copyThrew = true;
}
Check(copyThrew, "CopyTo into a shorter span throws ArgumentException");

var custom = new CustomString8("custom"u8.ToArray());
Console.WriteLine($"custom IString8: Length={custom.Length} StartsWith(cus)={custom.StartsWith("cus"u8)} EndsWith(tom)={custom.EndsWith("tom"u8)} IndexOf(t)={custom.IndexOf("t"u8)} Compare={custom.Compare("custom"u8)}");
Check(custom.StartsWith("cus"u8) && custom.EndsWith("tom"u8) && custom.IndexOf("t"u8) == 3, "String8Extensions searches a user-defined IString8");
Check(custom.Compare("custom"u8) == 0, "String8Extensions.Compare accepts a user-defined IString8");

// ---------------------------------------------------------------------------
// Utf8: conversion, validity, scratch buffers
// ---------------------------------------------------------------------------
Console.WriteLine("== Utf8 ==");

Span<byte> utf8 = stackalloc byte[16];
var encoded = Utf8.TryGetBytes("héllo", utf8, out var utf8Written);
Console.WriteLine($"TryGetBytes(\"héllo\")={encoded} written={utf8Written} hex={Convert.ToHexString(utf8[..utf8Written])}");
Check(encoded && utf8Written == 6, "TryGetBytes writes the six UTF-8 bytes");
Check(utf8[..6].SequenceEqual("héllo"u8), "the encoded bytes match the UTF-8 literal");
Check(Utf8.GetByteCount("héllo") == 6, "GetByteCount counts UTF-8 bytes");
Check(Utf8.IsValid(utf8[..6]), "IsValid accepts the encoded bytes");

Span<byte> tooSmall = stackalloc byte[2];
var rejected = Utf8.TryGetBytes("héllo", tooSmall, out var rejectedWritten);
Console.WriteLine($"TryGetBytes into 2 bytes: ok={rejected} written={rejectedWritten}");
Check(!rejected && rejectedWritten == 0, "TryGetBytes reports zero bytes written when the destination is too small");

Span<char> utf16 = stackalloc char[16];
var decoded = Utf8.TryGetChars(utf8[..6], utf16, out var charsWritten);
Console.WriteLine($"TryGetChars={decoded} written={charsWritten} text={new string(utf16[..charsWritten])}");
Check(decoded && charsWritten == 5, "TryGetChars writes five UTF-16 chars");
Check(utf16[..charsWritten].SequenceEqual("héllo"), "the decoded chars match the original text");

Check(Utf8.EvaluateLength([0x61, 0x62, 0x63, 0x00, 0x78]) == 3, "EvaluateLength stops at the first null byte");
Check(Utf8.GetString(utf8[..6]) == "héllo", "GetString decodes a byte span");
Check(Utf8.GetBytes("héllo").Length == 6, "GetBytes(string) allocates a six-byte array");

using (Utf8.GetChars(utf8[..6], stackalloc char[8], out var scratchChars))
{
    Console.WriteLine($"GetChars with an 8-char stack buffer: length={scratchChars.Length} text={new string(scratchChars)}");
    Check(scratchChars.Length == 5 && scratchChars.SequenceEqual("héllo"), "GetChars fills the stack buffer for a short string");
}

using (Utf8.GetBytes("héllo", stackalloc byte[2], out var scratchBytes))
{
    Console.WriteLine($"GetBytes with a 2-byte stack buffer: length={scratchBytes.Length} hex={Convert.ToHexString(scratchBytes)}");
    Check(scratchBytes.Length == 6 && scratchBytes.SequenceEqual(utf8[..6]), "GetBytes rents a buffer when the stack buffer is too small");
}

// ---------------------------------------------------------------------------
// Utf16, Utf16Formatter and the bool/char formatting extensions
// ---------------------------------------------------------------------------
Console.WriteLine("== Utf16 ==");

char[] terminatedChars = ['h', 'i', '\0'];
unsafe
{
    fixed (char* chars = terminatedChars)
    {
        Console.WriteLine($"Utf16.GetCharCount(Ptr<char>)={Utf16.GetCharCount((Ptr<char>)chars)} text={new string(Utf16.GetNullTerminatedSpan((Ptr<char>)chars))}");
        Check(Utf16.GetCharCount((Ptr<char>)chars) == 2, "Utf16.GetCharCount stops at the null terminator");
        Check(Utf16.GetNullTerminatedSpan((Ptr<char>)chars).SequenceEqual("hi"), "Utf16.GetNullTerminatedSpan returns the chars before the terminator");
    }
}

Span<char> formattedChars = stackalloc char[8];
Check(Utf16.TryFormat(1234, formattedChars, out var formattedWritten) && formattedChars[..formattedWritten].SequenceEqual("1234"), "Utf16.TryFormat writes digits");

var boolGeneral = Utf16Formatter.TryFormat(true, formattedChars, out var boolWritten);
Console.WriteLine($"Utf16Formatter.TryFormat(true)={boolGeneral} text={new string(formattedChars[..boolWritten])}");
Check(boolGeneral && formattedChars[..boolWritten].SequenceEqual("True"), "the default bool format writes True");

var boolLower = Utf16Formatter.TryFormat(false, formattedChars, out boolWritten, 'l');
Console.WriteLine($"Utf16Formatter.TryFormat(false, 'l')={boolLower} text={new string(formattedChars[..boolWritten])}");
Check(boolLower && formattedChars[..boolWritten].SequenceEqual("false"), "the 'l' format writes lowercase false");

Span<char> twoChars = stackalloc char[2];
Check(!Utf16Formatter.TryFormat(true, twoChars, out boolWritten) && boolWritten == 0, "a two-char destination is too small for True");

string? badFormatMessage = null;
try
{
    Utf16Formatter.TryFormat(true, formattedChars, out _, 'X');
}
catch (FormatException ex)
{
    badFormatMessage = ex.Message;
}
Console.WriteLine($"Utf16Formatter bad format message: {badFormatMessage}");
Check(badFormatMessage == "BadFormatSpecifier", "an unknown bool format throws FormatException with BadFormatSpecifier");

Check(true.TryFormat(formattedChars, out var extensionWritten, "l") && formattedChars[..extensionWritten].SequenceEqual("true"), "the Utf16 bool extension honours the 'l' format");
Check('é'.TryFormat(formattedChars, out var charWritten) && formattedChars[..charWritten].SequenceEqual("é"), "the Utf16 char extension writes one char");

Span<byte> boolBytes = stackalloc byte[8];
Check(true.TryFormat(boolBytes, out var boolBytesWritten) && boolBytes[..boolBytesWritten].SequenceEqual("True"u8), "the Utf8 bool extension writes True");
Check(false.TryFormat(boolBytes, out boolBytesWritten, "l") && boolBytes[..boolBytesWritten].SequenceEqual("false"u8), "the Utf8 bool extension honours the 'l' format");

// ---------------------------------------------------------------------------
// Utf<TChar>
// ---------------------------------------------------------------------------
Console.WriteLine("== Utf<TChar> ==");

Console.WriteLine($"Utf<byte>.GetElementCount(\"héllo\")={Utf<byte>.GetElementCount("héllo")} Utf<char>.GetElementCount(héllo bytes)={Utf<char>.GetElementCount("héllo"u8)}");
Check(Utf<byte>.GetElementCount("héllo") == 6, "Utf<byte> counts UTF-8 bytes");
Check(Utf<char>.GetElementCount("héllo"u8) == 5, "Utf<char> counts UTF-16 chars");

Span<byte> elementBytes = stackalloc byte[8];
Utf<byte>.GetElements("héllo", elementBytes);
Check(elementBytes[..6].SequenceEqual("héllo"u8), "Utf<byte>.GetElements encodes into the destination");

Span<char> elementChars = stackalloc char[8];
Utf<char>.GetElements(elementBytes[..6], elementChars);
Check(elementChars[..5].SequenceEqual("héllo"), "Utf<char>.GetElements decodes into the destination");

Span<byte> tinyElements = stackalloc byte[2];
Check(!Utf<byte>.TryGetElements("héllo", tinyElements, out var tinyWritten) && tinyWritten == 0, "Utf<byte>.TryGetElements reports failure on a short destination");

Check(Utf<byte>.TryFormat(1234, elementBytes, out var valueWritten) && elementBytes[..valueWritten].SequenceEqual("1234"u8), "Utf<byte>.TryFormat formats a value as UTF-8");

Span<byte> aligned = stackalloc byte[8];
Utf<byte>.GetElements("ab", aligned);
var alignedElements = 2;
var alignedOk = Utf<byte>.TryAlign(aligned, ref alignedElements, 5);
Console.WriteLine($"TryAlign(\"ab\", 5)={alignedOk} elements={alignedElements} text=\"{aligned[..alignedElements].ToString16()}\"");
Check(alignedOk && alignedElements == 5, "TryAlign pads to five elements");
Check(aligned[..5].SequenceEqual("   ab"u8), "positive alignment inserts leading spaces");

var unsupportedTChar = false;
try
{
    _ = Utf<int>.GetElementCount("x"u8);
}
catch (TypeInitializationException ex) when (ex.InnerException is NotSupportedException)
{
    unsupportedTChar = true;
    Console.WriteLine($"Utf<int> rejected on first use: {ex.InnerException.Message}");
}
Check(unsupportedTChar, "the Utf<TChar> static constructor throws NotSupportedException for any TChar other than byte or char");

// ---------------------------------------------------------------------------
// Unicode
// ---------------------------------------------------------------------------
Console.WriteLine("== Unicode ==");

Console.WriteLine($"runes(héllo)={Unicode.GetRuneCount("héllo")} runes(bytes)={Unicode.GetRuneCount("héllo"u8)} graphemes(e+combining)={Unicode.GetGraphemeCount("e\u0301")} graphemes(bytes)={Unicode.GetGraphemeCount("e\u0301"u8)}");
Check(Unicode.GetRuneCount("héllo") == 5, "héllo is five runes");
Check(Unicode.GetRuneCount("héllo"u8) == 5, "the byte-span rune count matches");
Check(Unicode.GetGraphemeCount("e\u0301") == 1, "a letter plus a combining mark is one grapheme");
Check(Unicode.GetGraphemeCount("e\u0301"u8) == 1, "the byte-span grapheme count matches");
Check(Unicode.GetRuneCount<char>("héllo") == 5, "the generic overload dispatches on TChar");

// ---------------------------------------------------------------------------
// StringBuilder<byte> and StringBuilderPool<byte>
// ---------------------------------------------------------------------------
Console.WriteLine("== StringBuilder<byte> ==");

var builder = new StringBuilder8();
Console.WriteLine($"default capacity={builder.Capacity} MaxCapacity={builder.MaxCapacity} NewLine.Length={builder.NewLine.Length}");
Check(builder.Capacity == 64, "the default capacity is 64");
Check(builder.MaxCapacity == 0x7FFFFFC7 - 1, "the default max capacity is Array.MaxLength - 1");

builder.Append("x=");
builder.Append(42);
builder.Append($" n={7}");
Console.WriteLine($"appends: \"{builder.WrittenSpan.ToString16()}\" Position={builder.Position} Length={builder.Length}");
Check(builder.WrittenSpan.ToString16() == "x=42 n=7", "Append writes strings, values and interpolated strings");
Check(builder.Position == 8 && builder.Length == 8, "Position and Length report the same cursor");

builder.Clear();
builder.Append("ab", 5);
builder.Append("cd", -5);
Console.WriteLine($"aligned: \"{builder.WrittenSpan.ToString16()}\"");
Check(builder.WrittenSpan.ToString16() == "   abcd   ", "positive alignment pads on the left and negative on the right");

builder.Clear();
builder.AppendLine("line");
Console.WriteLine($"AppendLine: length={builder.WrittenSpan.Length} text=\"{builder.WrittenSpan.ToString16().Replace(Environment.NewLine, "\\n")}\" NewLine.Length={builder.NewLine.Length}");
Check(builder.WrittenSpan.ToString16() == "line" + Environment.NewLine, "AppendLine adds NewLine after the value");

var grown = new StringBuilder8(4);
grown.Append("abcdefgh");
Console.WriteLine($"growth: capacity={grown.Capacity} position={grown.Position}");
Check(grown.Capacity == 8, "a full builder doubles its capacity once to fit eight elements");

var full = new StringBuilder8(3);
full.Append("abc");
var appendedMore = full.TryAppend(1);
Console.WriteLine($"TryAppend into a full builder={appendedMore} content=\"{(full.WrittenSpan.ToString16())}\"");
Check(!appendedMore, "TryAppend returns false when no capacity remains");
Check(full.WrittenSpan.ToString16() == "abc", "a failed TryAppend leaves the content unchanged");

var rewind = new StringBuilder8(8);
rewind.Append("abc");
rewind.Position = 1;
Check(rewind.WrittenSpan.ToString16() == "a", "the Position setter rewinds and drops the tail");

var extendThrew = false;
try
{
    rewind.Position = 5;
}
catch (ArgumentOutOfRangeException)
{
    extendThrew = true;
}
Check(extendThrew, "the Position setter rejects moving forward");

rewind.Advance(2);
Console.WriteLine($"after Position=1 then Advance(2): hex={Convert.ToHexString(rewind.WrittenSpan)}");
Check(rewind.WrittenSpan.SequenceEqual(new byte[] { 0x61, 0x00, 0x63 }), "rewinding writes a null over the old content, and Advance re-exposes it");

var cappedThrew = false;
try
{
    var capped = new StringBuilder8(2, 4);
    capped.Append("abcde");
}
catch (ArgumentOutOfRangeException)
{
    cappedThrew = true;
}
Check(cappedThrew, "Append throws when the content would exceed MaxCapacity");

var badCapacityThrew = false;
try
{
    _ = new StringBuilder8(0);
}
catch (ArgumentOutOfRangeException)
{
    badCapacityThrew = true;
}
Check(badCapacityThrew, "a non-positive capacity throws ArgumentOutOfRangeException");

var badMaxThrew = false;
try
{
    _ = new StringBuilder8(4, 2);
}
catch (ArgumentException)
{
    badMaxThrew = true;
}
Check(badMaxThrew, "a MaxCapacity below the initial capacity throws ArgumentException");

var pool = StringBuilderPool<byte>.Shared;
var pooled = pool.Get();
pooled.Append("pooled");
var pooledCapacity = pooled.Capacity;
pool.Return(pooled);
var reused = pool.Get();
Console.WriteLine($"pool: capacity={pooledCapacity} reusedSame={ReferenceEquals(reused, pooled)} reusedPosition={reused.Position} reusedCapacity={reused.Capacity}");
Check(ReferenceEquals(reused, pooled), "the shared pool hands back the instance that was returned");
Check(reused.Position == 0, "Return clears the builder");
Check(reused.Capacity == pooledCapacity, "reuse keeps the capacity");
pool.Return(reused);

var bloated = new StringBuilder8(4097);
pool.Return(bloated);
var afterBloated = pool.Get();
Console.WriteLine($"after returning a 4097-element builder: nextCapacity={afterBloated.Capacity} sameInstance={ReferenceEquals(afterBloated, bloated)}");
Check(!ReferenceEquals(afterBloated, bloated) && afterBloated.Capacity == 64, "the pool drops a builder whose capacity exceeds 4 KiB");
pool.Return(afterBloated);

var dropPool = new StringBuilderPool<byte>(1);
var droppedBuilder = new StringBuilder8(4097);
var dropAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
dropPool.Return(droppedBuilder);
var replacement = dropPool.Get();
var dropAllocated = GC.GetAllocatedBytesForCurrentThread() - dropAllocatedBefore;
Console.WriteLine($"empty pool after a dropped builder: allocated={dropAllocated} capacity={replacement.Capacity} sameInstance={ReferenceEquals(replacement, droppedBuilder)}");
Check(!ReferenceEquals(replacement, droppedBuilder) && replacement.Capacity == 64, "an empty pool builds a new default builder after a dropped one");
Check(dropAllocated > 0, "the replacement builder costs a fresh allocation");

// ---------------------------------------------------------------------------
// Allocation-free building
// ---------------------------------------------------------------------------
Console.WriteLine("== allocation-free building ==");

var loopBuilder = new StringBuilder8(64);
var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
var checksum = 0;
for (var i = 0; i < 1000; i++)
{
    loopBuilder.Clear();
    loopBuilder.Append($"v={i}");
    foreach (var b in loopBuilder.WrittenSpan)
        checksum += b;
}
var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();
Console.WriteLine($"StringBuilder<byte> loop: allocated={allocatedAfter - allocatedBefore} bytes checksum={checksum}");
Check(allocatedAfter == allocatedBefore, "1000 clears, interpolated appends and span reads allocate nothing");
Check(loopBuilder.WrittenSpan.ToString16() == "v=999", "the last iteration holds the expected text");

// ---------------------------------------------------------------------------
// ValueStringBuilder<byte>
// ---------------------------------------------------------------------------
Console.WriteLine("== ValueStringBuilder<byte> ==");

Span<byte> stackBuffer = stackalloc byte[64];
ValueStringBuilder8 vsb = stackBuffer.ToStringBuilder();
Console.WriteLine($"VSB capacity={vsb.Capacity} position={vsb.Position}");
Check(vsb.Capacity == 63, "ValueStringBuilder reserves the last element for the null terminator");

vsb.Append("x=");
vsb.Append(42);
vsb.Append($" n={7}");
Console.WriteLine($"VSB appends: \"{vsb.WrittenSpan.ToString16()}\" position={vsb.Position}");
Check(vsb.WrittenSpan.ToString16() == "x=42 n=7", "ValueStringBuilder appends the same content as StringBuilder");

var vsbAllocatedBefore = GC.GetAllocatedBytesForCurrentThread();
for (var i = 0; i < 1000; i++)
{
    vsb.Clear();
    vsb.Append($"v={i}");
    checksum += vsb.WrittenSpan.Length;
}
var vsbAllocatedAfter = GC.GetAllocatedBytesForCurrentThread();
Console.WriteLine($"VSB loop: allocated={vsbAllocatedAfter - vsbAllocatedBefore} bytes");
Check(vsbAllocatedAfter == vsbAllocatedBefore, "ValueStringBuilder over stackalloc allocates nothing");

Span<byte> fourBytes = stackalloc byte[4];
var tinyVsb = fourBytes.ToStringBuilder();
Check(tinyVsb.Capacity == 3, "a four-element buffer gives three writable elements");
Check(tinyVsb.TryAppend(123), "TryAppend fits three digits");
Check(!tinyVsb.TryAppend(4), "TryAppend returns false with no capacity left");
Console.WriteLine($"tiny VSB after the failed TryAppend: \"{tinyVsb.WrittenSpan.ToString16()}\"");
Check(tinyVsb.WrittenSpan.ToString16() == "123", "a failed TryAppend leaves the content unchanged");

string? growMessage = null;
try
{
    tinyVsb.Append(4);
}
catch (ArgumentOutOfRangeException ex)
{
    growMessage = ex.Message;
}
Console.WriteLine($"VSB overflow message: {growMessage}");
Check(growMessage != null && growMessage.Contains("Cannot grow."), "Append throws when the fixed buffer cannot hold the value and reports Cannot grow.");

Span<char> charBuffer = stackalloc char[16];
var vsb16 = charBuffer.ToStringBuilder();
vsb16.Append(1234);
Console.WriteLine($"char VSB: \"{new string(vsb16.WrittenSpan)}\"");
Check(vsb16.WrittenSpan.SequenceEqual("1234"), "ToStringBuilder on a char span builds UTF-16");

// ---------------------------------------------------------------------------
// RefString8, the marshaller and null-terminated conversion
// ---------------------------------------------------------------------------
Console.WriteLine("== RefString8 ==");

byte[] terminated = [(byte)'o', (byte)'k', 0];
unsafe
{
    fixed (byte* pointer = terminated)
    {
        RefString8 reference = (Ptr<byte>)pointer;
        Console.WriteLine($"RefString8: Length={reference.Length} text=\"{reference.ToString16()}\" [0]=0x{reference[0]:X2} FirstChar=0x{reference.FirstChar:X2}");
        Check(reference.Length == 2, "RefString8 measures up to the null terminator");
        Check(reference.ToString16() == "ok", "RefString8 decodes to the same text");
        Check(reference[0] == (byte)'o' && reference[1] == (byte)'k', "the indexer reads the referenced bytes");
        Check(reference[1..].SequenceEqual("k"u8), "the Range indexer returns a byte span");

        Check(Utf8.GetByteCount((Ptr<byte>)pointer) == 2, "Utf8.GetByteCount(Ptr) stops at the null terminator");
        Check(Utf8.GetNullTerminatedSpan((Ptr<byte>)pointer).SequenceEqual("ok"u8), "Utf8.GetNullTerminatedSpan returns the bytes before the terminator");

        var converted = RefString8Marshaller.ConvertToUnmanaged(reference);
        Check(converted == pointer, "ConvertToUnmanaged returns the address of the first byte");
        Check(RefString8Marshaller.ConvertToManaged(pointer).ToString16() == "ok", "ConvertToManaged wraps a native pointer");
        Check(Unsafe.AreSame(ref Unsafe.AsRef<byte>(converted), ref reference.FirstChar), "ConvertToUnmanaged keeps the same first byte");
    }
}

Check(RefString8.Empty.IsEmpty, "RefString8.Empty is empty");

var borrowedBytes = new byte[] { (byte)'o', (byte)'k', 0 };
var borrowed = new RefString8(borrowedBytes.AsSpan());
var ownedCopy = new String8(borrowedBytes.AsSpan(0, 2));
borrowedBytes[0] = (byte)'X';
Console.WriteLine($"after mutating the source: RefString8=\"{borrowed.ToString16()}\" String8 copy=\"{ownedCopy.ToString16()}\"");
Check(borrowed.ToString16() == "Xk", "RefString8 reads the live source bytes, so a mutation changes the value");
Check(ownedCopy.ToString16() == "ok", "String8 copies the bytes, so a mutation does not change the value");

RefString8 fromString8 = hello;
Console.WriteLine($"implicit String8 -> RefString8: Length={fromString8.Length} text=\"{fromString8.ToString16()}\"");
Check(fromString8.Length == 6 && fromString8.ToString16() == "héllo", "the implicit conversion keeps the bytes");
Check(hello.Compare(fromString8.Chars) == 0, "the reference and the String8 compare equal");

var spanExtension = fromString8.Chars.ToString16();
Span<byte> writableBytes = stackalloc byte[8];
hello.Chars.CopyTo(writableBytes);
var writableExtension = writableBytes[..6].ToString16();
Console.WriteLine($"SpanExtensions.ToString16: readonly=\"{spanExtension}\" writable=\"{writableExtension}\"");
Check(spanExtension == "héllo" && writableExtension == "héllo", "SpanExtensions.ToString16 decodes byte spans");

// ---------------------------------------------------------------------------
// RefString8Array
// ---------------------------------------------------------------------------
Console.WriteLine("== RefString8Array ==");

Console.WriteLine($"GetTotalByteCount(string[])={RefString8Array.GetTotalByteCount(new[] { "one", "two" }).Bytes} GetTotalByteCount(String8[])={RefString8Array.GetTotalByteCount(new[] { new String8("one"), new String8("two") }).Bytes}");
Check((int)RefString8Array.GetTotalByteCount(new[] { "one", "two" }).Bytes == 8, "GetTotalByteCount sums UTF-8 byte counts plus one terminator each");
Check((int)RefString8Array.GetTotalByteCount(new[] { new String8("one"), new String8("two") }).Bytes == 8, "the String8 overload reports the same total");

var strings = new[] { "one", "two", "three" };
using (var array = new RefString8Array(strings))
{
    Console.WriteLine($"RefString8Array: Count={array.Count} Length={array.Length} NumBytes={array.NumBytes.Bytes}");
    Check((int)array.NumBytes.Bytes == 14, "the byte count is the sum of the encoded strings plus terminators");
    Check((int)array.Length == 3, "Length is the number of strings");

    ref var firstByte = ref array.GetPinnableReference();
    unsafe
    {
        fixed (byte* basePointer = &firstByte)
        {
            var pointers = array.CommitFixedRegion(basePointer);
            var decoded0 = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(pointers[0]).ToString16();
            var decoded1 = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(pointers[1]).ToString16();
            var decoded2 = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(pointers[2]).ToString16();
            Console.WriteLine($"CommitFixedRegion: [{decoded0}] [{decoded1}] [{decoded2}]");
            Check(decoded0 == "one" && decoded1 == "two" && decoded2 == "three", "the committed pointers address each null-terminated string");
            Check((byte*)pointers[0] == basePointer, "the first pointer is the start of the buffer");
        }
    }
}

using (var spill = new RefString8Array(ElementCount.Of(1), ByteSize.Of(8)))
{
    spill.AppendString("ab"u8);
    Console.WriteLine($"AppendString: Count={spill.Count}");
    Check(spill.Count == 1, "AppendString increments Count");

    ref var spillFirst = ref spill.GetPinnableReference();
    unsafe
    {
        var raw = new Span<byte>(Unsafe.AsPointer(ref spillFirst), 8 + 4 + 8);
        Console.WriteLine($"bytes at NumBytes: [{raw[8]}, {(char)raw[9]}, {(char)raw[10]}]");
        Check(raw[8] == 2 && raw[9] == (byte)'a' && raw[10] == (byte)'b', "AppendString writes the length byte and chars at NumBytes, the start of the offsets region");
    }

    string? fullMessage = null;
    try
    {
        spill.AppendString("c"u8);
    }
    catch (InvalidOperationException ex)
    {
        fullMessage = ex.Message;
    }
    Console.WriteLine($"AppendString full message: {fullMessage}");
    Check(fullMessage == "Array is full", "AppendString throws Array is full when Count equals Length");
}

// ---------------------------------------------------------------------------
// Utf8.Path (nested class)
// ---------------------------------------------------------------------------
Console.WriteLine("== Utf8.Path ==");

var path = new String8("assets/art/hero.png");
var fileName = Utf8.Path.GetFileName(path.Chars);
var directoryName = Utf8.Path.GetDirectoryName(path.Chars);
var extension = Utf8.Path.GetExtension(path.Chars);
var stem = Utf8.Path.GetFileNameWithoutExtension(path.Chars);
Console.WriteLine($"path=\"{path.ToString16()}\" fileName=\"{fileName.ToString16()}\" directory=\"{directoryName.ToString16()}\" extension=\"{extension.ToString16()}\" stem=\"{stem.ToString16()}\"");
Check(fileName.ToString16() == "hero.png", "GetFileName returns the last segment");
Check(directoryName.ToString16() == "assets/art", "GetDirectoryName returns the parent segment");
Check(extension.ToString16() == ".png", "GetExtension includes the dot");
Check(stem.ToString16() == "hero", "GetFileNameWithoutExtension drops the extension");
Check(Utf8.Path.HasExtension(path.Chars), "HasExtension reports the dot");
Check(!Utf8.Path.HasExtension("assets/art"u8), "HasExtension is false without a dot");

var livePath = "assets/art/hero.png"u8.ToArray();
var liveName = Utf8.Path.GetFileName(livePath);
var liveNameBefore = liveName.ToString16();
livePath[^1] = (byte)'X';
Console.WriteLine($"GetFileName before=\"{liveNameBefore}\" after mutating the input=\"{liveName.ToString16()}\"");
Check(liveNameBefore == "hero.png" && liveName.ToString16() == "hero.pnX", "GetFileName returns a view into the input, so a mutation of the input shows in the result");

var changed = Utf8.Path.ChangeExtension(path.Chars, ".jpg"u8);
var changedNoDot = Utf8.Path.ChangeExtension(path.Chars, "jpg"u8);
Console.WriteLine($"ChangeExtension: \".jpg\" -> \"{changed.ToString16()}\" \"jpg\" -> \"{changedNoDot.ToString16()}\"");
Check(changed.ToString16() == "assets/art/hero.jpg", "ChangeExtension replaces the extension");
Check(changedNoDot.ToString16() == "assets/art/hero.jpg", "ChangeExtension inserts the dot when the argument has none");
Check(Utf8.Path.ChangeExtension(String8.Empty.Chars, ".png"u8).IsEmpty, "ChangeExtension of an empty path returns an empty String8");

var unicodePath = new String8("assets/héro.png");
var unicodeName = Utf8.Path.GetFileName(unicodePath.Chars);
var unicodeDirectory = Utf8.Path.GetDirectoryName(unicodePath.Chars);
Console.WriteLine($"non-ASCII path: fileName=\"{unicodeName.ToString16()}\" directory=\"{unicodeDirectory.ToString16()}\" bytes={unicodePath.Length}");
Check(unicodeName.ToString16() == "héro.png", "GetFileName converts to UTF-16, asks the BCL, then slices the UTF-8 bytes");
Check(unicodeDirectory.ToString16() == "assets", "GetDirectoryName trims the tail by UTF-8 byte count");

var joined = Utf8.Path.Join("assets/art"u8, "hero.png"u8);
Console.WriteLine($"Join(2)=\"{joined.ToString16()}\" BCL=\"{Path.Join("assets/art", "hero.png")}\"");
Check(joined.ToString16() == Path.Join("assets/art", "hero.png"), "Join matches System.IO.Path.Join");
Check(Utf8.Path.Join("a"u8, "b"u8, "c"u8).ToString16() == Path.Join("a", "b", "c"), "the three-path Join matches System.IO.Path.Join");
Check(Utf8.Path.Join("a"u8, "b"u8, "c"u8, "d"u8).ToString16() == Path.Join("a", "b", "c", "d"), "the four-path Join matches System.IO.Path.Join");
Check(Utf8.Path.Join("assets/"u8, "hero.png"u8).ToString16() == Path.Join("assets/", "hero.png"), "Join does not repeat a separator that the first path already ends with");

var combined = Utf8.Path.Combine("assets/art"u8, "hero.png"u8);
Console.WriteLine($"Combine=\"{combined.ToString16()}\"");
Check(combined.ToString16() == Path.Combine("assets/art", "hero.png"), "Combine matches System.IO.Path.Combine");

Span<byte> joinDestination = stackalloc byte[32];
var joinedOk = Utf8.Path.TryJoin("assets"u8, "hero.png"u8, joinDestination, out var joinWritten);
Console.WriteLine($"TryJoin: ok={joinedOk} written={joinWritten} text=\"{joinDestination[..joinWritten].ToString16()}\"");
Check(joinedOk && joinDestination[..joinWritten].SequenceEqual(Utf8.Path.Join("assets"u8, "hero.png"u8).Chars), "TryJoin writes the same bytes as Join");

var threeJoinOk = Utf8.Path.TryJoin("assets"u8, "art"u8, "hero.png"u8, joinDestination, out var threeJoinWritten);
Check(threeJoinOk && joinDestination[..threeJoinWritten].SequenceEqual(Utf8.Path.Join("assets"u8, "art"u8, "hero.png"u8).Chars), "the three-path TryJoin writes the same bytes as Join");

Span<byte> shortJoin = stackalloc byte[4];
Check(!Utf8.Path.TryJoin("assets"u8, "hero.png"u8, shortJoin, out var rejectedJoinWritten) && rejectedJoinWritten == 0, "TryJoin returns false and writes nothing when the destination is too short");

Console.WriteLine($"IsPathFullyQualified(\"/tmp\")={Utf8.Path.IsPathFullyQualified("/tmp"u8)} BCL={Path.IsPathFullyQualified("/tmp")}");
Check(Utf8.Path.IsPathFullyQualified("/tmp"u8) == Path.IsPathFullyQualified("/tmp"), "IsPathFullyQualified agrees with System.IO.Path");
Check(!Utf8.Path.Exists("definitely-not-a-real-file.xyz"u8), "Exists is false for a missing path");
Check(Utf8.Path.DirectorySeparatorChar == (byte)Path.DirectorySeparatorChar, "DirectorySeparatorChar matches System.IO.Path");

var relative = Utf8.Path.GetRelativePath("assets"u8, "assets/art/hero.png"u8);
Console.WriteLine($"GetRelativePath=\"{relative.ToString16()}\" BCL=\"{Path.GetRelativePath("assets", "assets/art/hero.png")}\"");
Check(relative.ToString16() == Path.GetRelativePath("assets", "assets/art/hero.png"), "GetRelativePath matches System.IO.Path.GetRelativePath");

Console.WriteLine("all strings checks passed");

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException($"check failed: {message}");
    Console.WriteLine($"  ok: {message}");
}

readonly struct CustomString8(byte[] bytes) : IString8
{
    public ReadOnlySpan<byte> Chars => bytes;
    public int Length => bytes.Length;
    public bool IsEmpty => bytes.Length == 0;
    public byte this[int index] => bytes[index];
    public ReadOnlySpan<byte> AsSpan() => bytes;
    public string ToString16() => Utf8.GetString(bytes);
}
