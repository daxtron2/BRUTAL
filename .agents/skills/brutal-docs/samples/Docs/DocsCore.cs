/*
 * DocsCore
 *
 * Exercises Brutal.Core: Platform detection, ByteSize/ByteSize32/ByteSize64/
 * ElementCount arithmetic, Bool8/Bool32 conversions and formatting, BitMask<T>
 * and EnumMask<T>, the enum helpers and generated enum operators, UTF-8 formatting
 * for enums, the bool and span extensions, Ptr<T>/PtrPtr<T> pointer arithmetic,
 * INullable/ISpanLike and the [Fixed] attribute placements.
 * Prints every observed value, then asserts it.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.Brutal.Core@2026.10.4

using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;
using Brutal;
using Brutal.Attributes;
using Brutal.Enums;
using Brutal.Enums.AdditionOperators;
using Brutal.Extensions;
using Brutal.Numerics;
using Brutal.Pointers;
using Brutal.Pointers.Extensions;

// --- Platform --------------------------------------------------------------
Console.WriteLine($"Platform.CurrentFamily={Platform.CurrentFamily} IsWindows={Platform.IsWindows} IsLinux={Platform.IsLinux} IsMacOS={Platform.IsMacOS} IsUnix={Platform.IsUnix}");

Check(Platform.IsWindows == OperatingSystem.IsWindows(), "Platform.IsWindows matches OperatingSystem.IsWindows()");
Check(Platform.IsLinux == OperatingSystem.IsLinux(), "Platform.IsLinux matches OperatingSystem.IsLinux()");
Check(Platform.IsMacOS == OperatingSystem.IsMacOS(), "Platform.IsMacOS matches OperatingSystem.IsMacOS()");
Check(Platform.IsUnix == (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()), "Platform.IsUnix is true on Linux and macOS only");
Check(Platform.Family.Linux.IsUnix() && Platform.Family.MacOS.IsUnix(), "PlatformFamilyExtensions.IsUnix covers Linux and macOS");
Check(!Platform.Family.Windows.IsUnix(), "PlatformFamilyExtensions.IsUnix is false for Windows");

// --- ByteSize / ElementCount ----------------------------------------------
var intSize = ByteSize.Of<int>();
var bufferSize = ByteSize.Of<int>(1024);
var count = new ElementCount(1024);

Check(intSize.Bytes == 4, "ByteSize.Of<int>() is four bytes");
Check(bufferSize.Bytes == 4096, "ByteSize.Of<int>(1024) is 4096 bytes");
Check(bufferSize == intSize * count, "ByteSize * ElementCount multiplies the byte count");
Check(bufferSize.ToElementCount(intSize) == count, "ByteSize.ToElementCount(ByteSize) divides the byte count");
Check(bufferSize.ToElementCount<int>() == count, "ByteSize.ToElementCount<int>() divides by the size of T");
Check(ByteSize.FromKilobytes(1).Bytes == 1024, "ByteSize.FromKilobytes(1) is 1024 bytes");
Check(ByteSize.FromMegabytes(1).Bytes == 1024 * 1024, "ByteSize.FromMegabytes(1) is 1048576 bytes");
Check(ByteSize.FromGigabytes(1).Bytes == 1024 * 1024 * 1024, "ByteSize.FromGigabytes(1) is 1073741824 bytes");
Check(ByteSize.One + ByteSize.One == (ByteSize)2, "ByteSize addition adds byte counts");
Check(ByteSize.Max(intSize, bufferSize) == bufferSize && ByteSize.Min(intSize, bufferSize) == intSize, "ByteSize.Max/Min pick the larger and smaller byte count");
Check(ByteSize.Of(1536).ToString() == "1.5 KB", "ByteSize.ToString uses binary units with up to two decimals");
Check(ByteSize.Zero.ToString() == "0 B", "ByteSize.ToString prints 0 B for an empty size");
Check(ByteSize.AlignmentOf<int>() == (ByteSize)4 && ByteSize.AlignmentOf<byte>() == (ByteSize)1, "ByteSize.AlignmentOf<T>() measures the runtime alignment");
Check(ByteSize.Of<Padded>().Bytes == 8, "ByteSize.Of<T>() includes struct padding");
Check(ByteSize.OffsetOf<Padded>("B") == (ByteSize)4, "ByteSize.OffsetOf<T>(field) returns the marshalled field offset");

var aligned13 = ByteSize.Of(13).AlignTo(ByteSize.Of(16));
var aligned17 = ByteSize.Of(17).AlignTo(ByteSize.Of(16));
Check(aligned13.Bytes == 16 && aligned17.Bytes == 32, "ByteSizeExtensions.AlignTo rounds up to the alignment");
Check(ByteSize.Of(16).AlignTo(ByteSize.Of(16)).Bytes == 16, "ByteSizeExtensions.AlignTo leaves an aligned size unchanged");
Check(ByteSize.Of(16).AlignTo(ByteSize.Zero).Bytes == 0, "ByteSizeExtensions.AlignTo with a zero alignment returns zero bytes");

ElementCount implicitCount = 3;
Check(implicitCount.Value == 3, "ElementCount converts implicitly from int");
Check((int)(implicitCount * 2) == 6, "ElementCount multiplication multiplies the count");
Check(ElementCount.Of(5).Value == 5 && ElementCount.Zero.Value == 0 && ElementCount.One.Value == 1, "ElementCount.Of, Zero and One return the expected counts");

Console.WriteLine($"ByteSize: int={intSize.Bytes} 1024xint={bufferSize.Bytes} count={count.Value} aligned(13,16)={aligned13.Bytes} aligned(17,16)={aligned17.Bytes} 1536={ByteSize.Of(1536)} megabytes1={ByteSize.FromMegabytes(1).Bytes} alignOf<int>={ByteSize.AlignmentOf<int>().Bytes} offsetOf<Padded.B>={ByteSize.OffsetOf<Padded>("B").Bytes}");

// --- ByteSize32 / ByteSize64 ----------------------------------------------
var size32 = (ByteSize32)4096;
var size64 = (ByteSize64)4096UL;

Check(size32.Value == 4096 && size32.Bytes == 4096, "ByteSize32 holds the given byte count");
Check(size32.Kilobytes == 4 && size32.Megabytes == 0 && size32.Gigabytes == 0, "ByteSize32 derives kilobytes, megabytes and gigabytes");
Check(size32.ToString() == "4 KB", "ByteSize32.ToString delegates to ByteSize.ToString");
Check((ByteSize)size32 == (ByteSize)4096, "ByteSize32 converts implicitly to ByteSize");
Check((ByteSize32)(ByteSize)4096 == size32, "ByteSize converts implicitly to ByteSize32");
Check(size32 + 1024 == (ByteSize32)5120, "ByteSize32 + int adds bytes");
Check(size32 * new ElementCount(2) == (ByteSize32)8192, "ByteSize32 * ElementCount multiplies the byte count");
Check(size64.Value == 4096 && (ByteSize)size64 == (ByteSize)4096, "ByteSize64 holds the byte count and converts to ByteSize");
Check(size64 * new ElementCount(2) == (ByteSize64)8192, "ByteSize64 * ElementCount multiplies the byte count");

IByteSize view = size64;
Check(view.Kilobytes == 4, "IByteSize exposes the byte count through the interface");

Console.WriteLine($"ByteSize32: value={size32.Value} KB={size32.Kilobytes} text={size32} +1024={(size32 + 1024).Value} x2={(size32 * new ElementCount(2)).Value}");
Console.WriteLine($"ByteSize64: value={size64.Value} KB={size64.Kilobytes} x2={(size64 * new ElementCount(2)).Value} viaIByteSize={(view.Bytes)}");

// --- Bool8 / Bool32 --------------------------------------------------------
Bool8 bool8True = true;
Bool8 bool8False = false;
Bool32 bool32True = true;

Check((bool)bool8True && !(bool)bool8False, "Bool8 round-trips through the implicit bool conversions");
Check((bool)bool32True && !(bool)new Bool32(false), "Bool32 round-trips through the implicit bool conversions");
Check(bool8True.ToString() == "True" && bool8False.ToString() == "False", "Bool8.ToString prints the bool text");
Check(bool32True.ToString() == "True", "Bool32.ToString prints the bool text");
Check(Unsafe.SizeOf<Bool8>() == 1 && Unsafe.SizeOf<Bool32>() == 4, "Bool8 is one byte and Bool32 is four bytes");

Span<char> chars = stackalloc char[8];
Check(bool8False.TryFormat(chars, out var charsFalse, "l") && chars[..charsFalse].ToString() == "false", "Bool8.TryFormat honours the l (lowercase) format");
var bool8LowerText = chars[..charsFalse].ToString();
Span<byte> boolUtf8 = stackalloc byte[8];
Check(bool8True.TryFormat(boolUtf8, out var boolBytes) && Encoding.UTF8.GetString(boolUtf8[..boolBytes]) == "True", "Bool8.TryFormat writes UTF-8 text");
var bool8Utf8Text = Encoding.UTF8.GetString(boolUtf8[..boolBytes]);
Check(bool32True.TryFormat(chars, out var chars32, "l") && chars[..chars32].ToString() == "true", "Bool32.TryFormat honours the l (lowercase) format");
var bool32LowerText = chars[..chars32].ToString();
Check(BoolExtensions.TryFormat(true, chars, out var extChars, "l") && chars[..extChars].ToString() == "true", "BoolExtensions.TryFormat formats a bool as UTF-16");
Check(BoolExtensions.TryFormat(false, boolUtf8, out var extBytes) && Encoding.UTF8.GetString(boolUtf8[..extBytes]) == "False", "BoolExtensions.TryFormat formats a bool as UTF-8");
Check(!BoolExtensions.TryFormat(true, new char[2], out var shortChars, "G") && shortChars == 0, "BoolExtensions.TryFormat returns false when the destination is too small");
var invalidSymbolRejected = false;
try
{
    BoolExtensions.TryFormat(true, chars, out _, "X");
}
catch (FormatException)
{
    invalidSymbolRejected = true;
}

Check(invalidSymbolRejected, "BoolExtensions.TryFormat throws FormatException for an unsupported format symbol");
Check(!typeof(ISpanFormattable).IsAssignableFrom(typeof(bool)) && !typeof(IUtf8SpanFormattable).IsAssignableFrom(typeof(bool)), "bool implements neither ISpanFormattable nor IUtf8SpanFormattable on this runtime");
Check(typeof(bool).GetMethod(nameof(bool.TryFormat), [typeof(Span<char>), typeof(int).MakeByRefType()]) != null, "bool declares a two-argument TryFormat(Span<char>, out int)");

Console.WriteLine($"Bool8: true={bool8True} false={bool8False} size={Unsafe.SizeOf<Bool8>()} lower={bool8LowerText} utf8={bool8Utf8Text}");
Console.WriteLine($"Bool32: true={bool32True} size={Unsafe.SizeOf<Bool32>()} lower={bool32LowerText}");

// --- BitMask<T> ------------------------------------------------------------
var rangeMask = new BitMask<byte>(new Range(1, 3));
Check(rangeMask.Value == 0b0000_0110, "BitMask(byteRange) sets bits 1 and 2");
Check(rangeMask[1] && rangeMask[2] && !rangeMask[0], "BitMask indexer reads individual bits");
Check(rangeMask.ContainsAll(BitMask<byte>.FromMask(0b0100)) && !rangeMask.ContainsAny(BitMask<byte>.FromMask(0b1000)), "BitMask contains checks work on masks");
Check((rangeMask | BitMask<byte>.FromBit(0)).Value == 0b0000_0111, "BitMask union sets the bit");
Check((rangeMask & BitMask<byte>.FromMask(0b0010)).Value == 0b0000_0010, "BitMask intersection keeps shared bits");
Check((rangeMask ^ BitMask<byte>.FromMask(0b0010)).Value == 0b0000_0100, "BitMask xor clears the shared bit");
Check(rangeMask.Inversed.Value == 0b1111_1001, "BitMask.Inversed flips every bit of the underlying width");
Check(BitMask<byte>.BitCount == 8, "BitMask<byte>.BitCount is eight");
Check(BitMask<byte>.Empty.IsEmpty && BitMask<byte>.Full.IsFull, "BitMask Empty and Full report their state");
Check(BitMask<byte>.FromBit(3).TryGetBitIndex(out var bitIndex) && bitIndex == 3, "BitMask.TryGetBitIndex returns the single set bit");
Check(!BitMask<byte>.FromMask(0b11).IsPow2, "BitMask.IsPow2 is false for two set bits");
Check(rangeMask.ToString() == "(1, 2)", "BitMask.ToString lists the set bit indices");
Check(BitMask<byte>.Empty.ToString() == "(empty)" && BitMask<byte>.Full.ToString() == "(full)", "BitMask.ToString names the empty and full masks");

var mutableMask = BitMask<byte>.Empty;
mutableMask.Add(4);
Check(!mutableMask.IsEmpty, "BitMask.Add mutates a local variable receiver in place");
var addedMask = BitMask<byte>.Empty.Add(4);
Check(addedMask.Value == 0b0001_0000 && addedMask.Remove(4).IsEmpty, "BitMask.Add and Remove return updated copies");
var copiedMask = BitMask<byte>.FromMask(0b0001_0000);
var copySource = copiedMask;
copiedMask.Remove(4);
Check(!copySource.IsEmpty && copiedMask.IsEmpty, "BitMask mutation on one copy leaves the other copy unchanged");

Console.WriteLine($"BitMask<byte>: range={rangeMask.Value} text={rangeMask} inversed={rangeMask.Inversed.Value} full={BitMask<byte>.Full.IsFull} singleIndex={bitIndex} added={new BitMask<byte>(4).Value}");

// --- EnumMask<T> and the enum helpers -------------------------------------
var greenMask = EnumMask<Color>.Empty.Add(Color.Green);
Check(greenMask.Contains(Color.Green) && !greenMask.Contains(Color.Blue), "EnumMask.Add sets one flag bit");
Check(EnumMask<Color>.FromFlag(Color.Green) == greenMask && Color.Green.ShiftLeft().ToIntTruncating() == 2, "EnumMask stores one bit per flag value and compares by bits");
Check(greenMask.IsPow2 && greenMask.TryGetSingleFlag(out var singleFlag) && singleFlag == Color.Green, "EnumMask.TryGetSingleFlag returns the only flag");

var greenBlue = EnumMask<Color>.FromFlag(Color.Green) | EnumMask<Color>.FromFlag(Color.Blue);
Check(greenBlue.ContainsAll(EnumMask<Color>.FromFlag(Color.Blue)), "EnumMask.ContainsAll tests a full submask");
Check(greenBlue.ToString() == "Green, Blue", "EnumMask.ToString names the set flags");
Check(greenBlue.IsFull == false && EnumMask<Color>.Full.IsFull, "EnumMask.Full sets every bit of the underlying width");
Check((greenBlue & EnumMask<Color>.FromFlag(Color.Blue)).ToString() == "Blue", "EnumMask intersection keeps one flag");
Check(greenBlue.Inversed.ContainsAll(EnumMask<Color>.FromFlag(Color.Red)), "EnumMask.Inversed flips every bit");
Check(Color.Blue.ToMask().ToString() == "Blue", "EnumExtensions.ToMask wraps a non-flags enum value");

var flagsEnum = Perm.Read;
flagsEnum = flagsEnum.Add(Perm.Write);
Check(flagsEnum.ContainsAll(Perm.Read | Perm.Write), "EnumExtensions.Add sets a flag on a [Flags] enum");
Check(!flagsEnum.ContainsAny(Perm.Execute) && flagsEnum.Remove(Perm.Write).ContainsAll(Perm.Read), "EnumExtensions.Remove clears a flag");
var settable = Perm.Read;
settable = settable.Set(Perm.Execute, true);
Check(settable.ContainsAny(Perm.Execute), "EnumExtensions.Set adds or removes a flag");

Check(Enum<Perm>.IsBitMask && !Enum<Color>.IsBitMask, "Enum<T>.IsBitMask reports the [Flags] attribute");
Check(Enum<Perm>.KnownFlagsMask == (Perm.Read | Perm.Write | Perm.Execute), "Enum<Perm>.KnownFlagsMask unions every declared value");
Check(Enum<Perm>.BitValues.Length == 3 && Enum<Perm>.CompoundValues.Length == 2, "Enum<Perm> separates single-bit and compound values, and counts the zero value as compound");
Check(Enum<Shuffled>.MinValue == Shuffled.A && Enum<Shuffled>.MaxValue == Shuffled.C, "Enum<T>.MinValue and MaxValue follow value order, not declaration order");
Check(Enum<Color>.Count == 3 && Enum<Color>.Names.Length == 3 && Enum<Color>.Pairs[2].name == "Blue", "Enum<T> counts and names every member");
Check(Enum<Color>.CreateTruncating(1) == Color.Green, "Enum<T>.CreateTruncating converts an int to the enum");
Check(Enum<Color>.UnderlyingType == typeof(int), "Enum<Color>.UnderlyingType reports the underlying type");

Check(Union(Perm.Read, Perm.Write).ToIntTruncating() == 3, "generated operator | combines two enum values in generic code");
Check(EqualTo(Color.Blue, Color.Blue), "generated operator == compares two enum values in generic code");
Check(LessThan(Perm.Read, Perm.Execute), "generated operator < orders two enum values in generic code");
Check(Invert(Color.Red).ToIntTruncating() == -1, "generated operator ~ flips every bit of the underlying width");
Check(((Color)4).IsPow2, "generated IsPow2 property reports a single-bit value");
Check(((Color)4).TryGetBitIndex(out var enumBitIndex) && enumBitIndex == 2, "generated TryGetBitIndex returns the bit index of a single-bit value");
Check(((Color)2).ShiftLeft().ToIntTruncating() == 4, "generated ShiftLeft shifts 1 left by the value");
Check(AddEnums(Color.Green, Color.Green).ToIntTruncating() == 2, "generated operator + adds two enum values in generic code");
Check(SubtractEnums(Color.Blue, Color.Green).ToIntTruncating() == 1, "generated operator - subtracts two enum values in generic code");
Check(BitOperations.TryGetBitIndex(0b1000u, out var systemBitIndex) && systemBitIndex == 3, "BitOperationsEx.TryGetBitIndex returns the single set bit");

Console.WriteLine($"EnumMask<Color>: green={greenMask} greenBlue={greenBlue} full={EnumMask<Color>.Full.IsFull} inversed={greenBlue.Inversed}");
Console.WriteLine($"Enum<Perm>: bitMask={Enum<Perm>.IsBitMask} knownFlags={Enum<Perm>.KnownFlagsMask} bitValues={Enum<Perm>.BitValues.Length} compoundValues={Enum<Perm>.CompoundValues.Length}");
Console.WriteLine($"Enum<Shuffled>: min={Enum<Shuffled>.MinValue} max={Enum<Shuffled>.MaxValue} enumBitIndex={enumBitIndex} systemBitIndex={systemBitIndex}");

// --- Enum UTF-8 formatting -------------------------------------------------
Span<byte> enumUtf8 = stackalloc byte[32];
Check(Color.Blue.TryFormat(enumUtf8, out var enumBytes) && Encoding.UTF8.GetString(enumUtf8[..enumBytes]) == "Blue", "EnumUtf8Extensions.TryFormat writes UTF-8 enum text");
var enumUtf8Text = Encoding.UTF8.GetString(enumUtf8[..enumBytes]);
Check(Enum.TryFormatUnconstrained(Color.Green, enumUtf8, out var unconstrainedBytes) && Encoding.UTF8.GetString(enumUtf8[..unconstrainedBytes]) == "Green", "EnumUtf8Ex.TryFormatUnconstrained writes UTF-8 enum text");
Check(Enum.TryFormat(Color.Green, enumUtf8, out var staticBytes) && Encoding.UTF8.GetString(enumUtf8[..staticBytes]) == "Green", "EnumUtf8Ex.TryFormat writes UTF-8 enum text");
Console.WriteLine($"enum utf8: {enumUtf8Text}");

Check(ThrowsTypeInitialization(() => _ = Perm.Read.ToMask(), out var flagsMaskRejection), "EnumMask<T> rejects a [Flags] enum from its static constructor");
Check(ThrowsTypeInitialization(() => _ = EnumMask<Perm>.Empty, out _), "every later use of a rejected EnumMask<T> throws TypeInitializationException");
Console.WriteLine($"EnumMask<Perm> rejected: {flagsMaskRejection}");

// --- Span extensions -------------------------------------------------------
var colors = new[] { Color.Green, Color.Blue };
Check(colors.AsSpan().Contains(Color.Green), "SpanExtensions.Contains finds an enum value in a Span<T>");
Check(((ReadOnlySpan<Color>)colors).Contains(Color.Blue), "SpanExtensions.Contains finds an enum value in a ReadOnlySpan<T>");
var colorDestination = new Color[2];
Check(((ReadOnlySpan<Color>)colors).TryCopyTo(colorDestination, out var elementsWritten) && elementsWritten == 2 && colorDestination[1] == Color.Blue, "SpanExtensions.TryCopyTo reports the elements written");
Check(!((ReadOnlySpan<Color>)colors).TryCopyTo(new Color[1], out var shortWritten) && shortWritten == 0, "SpanExtensions.TryCopyTo reports zero elements for a short destination");

var formatted = new byte[16];
Check(Utf8.TryFormat(123, formatted, out var formattedCount) && Encoding.UTF8.GetString(formatted[..formattedCount]) == "123", "Utf8Ex.TryFormat writes UTF-8 text for an int");
var utf8IntText = Encoding.UTF8.GetString(formatted[..formattedCount]);
Check(Utf8.TryFormat(1.5, formatted, out var formatCount, "0.00") && Encoding.UTF8.GetString(formatted[..formatCount]) == "1.50", "Utf8Ex.TryFormat applies a format string");

Console.WriteLine($"SpanExtensions: contains={colors.AsSpan().Contains(Color.Green)} copied={elementsWritten} utf8=123->{utf8IntText} formatted=1.5->{Encoding.UTF8.GetString(formatted[..formatCount])}");

// --- Pointers --------------------------------------------------------------
unsafe
{
    var raw = stackalloc int[4] { 10, 20, 30, 40 };
    Ptr<int> typed = raw;

    Check(typed.Value == 10, "Ptr<int>.Value reads the first element");
    Check(typed[2] == 30, "Ptr<int> indexer reads an element");
    Check(typed.Offset(1).Value == 20, "Ptr<int>.Offset(ElementCount) moves one element");
    Check((nint)typed.Offset(1) - (nint)raw == 4, "Ptr<int>.Offset(1) moves four bytes for int");
    Check(typed.AsSpan(4).Length == 4 && typed.AsSpan(4)[3] == 40, "Ptr<int>.AsSpan wraps the block");
    Check(typed.Cast<byte>().Value == 10, "Ptr<int>.Cast<byte>() reinterprets the address");
    Check(!typed.IsNull(), "Ptr<int>.IsNull is false for a real address");

    var untyped = typed.AsPtr();
    Check((nint)untyped == (nint)raw, "Ptr<int>.AsPtr keeps the address");
    Check((nint)untyped.Offset(ByteSize.Of<int>()) == (nint)raw + 4, "Ptr.Offset(ByteSize) moves a byte count");
    Check(untyped.Offset(ByteSize.Of<int>()).Cast<int>().Value == 20, "Ptr.Offset(ByteSize) then Cast<int> reads the second element");
    Check(untyped.AsSpan<int>(4)[2] == 30, "Ptr.AsSpan<T>(ElementCount) wraps the block");

    Span<int> span = typed.AsSpan(4);
    Check(span.AsPointer() == raw, "PointerExtensions.AsPointer returns the span address");
    Check((nint)span.AsPtr() == (nint)typed, "PointerExtensions.AsPtr returns a Ptr<T> over the span");
    Check((nint)((ReadOnlySpan<int>)span).AsPtr() == (nint)typed, "PointerExtensions.AsPtr works on a ReadOnlySpan<T>");
    Check((nint)span.AsPtr() == (nint)raw, "PointerExtensions.AsPtr keeps the address");

    int* intPointer = raw;
    int** pointerPointer = &intPointer;
    void* voidPointer = intPointer;
    void** voidPointerPointer = &voidPointer;
    PtrPtr intPtrPtr = voidPointerPointer;
    Check(!intPtrPtr.IsNull() && (nint)intPtrPtr[0] == (nint)typed, "PtrPtr indexer reads a Ptr");
    Check((nint)intPtrPtr.AsSpan(1)[0] == (nint)typed, "PtrPtr.AsSpan returns a span of Ptr");
    Check((nint)intPtrPtr == (nint)voidPointerPointer, "PtrPtr round-trips through the void** conversion");
    Check((nint)(void**)intPtrPtr == (nint)voidPointerPointer, "PtrPtr converts back to void**");

    PtrPtr<int> typedPtrPtr = pointerPointer;
    Check((nint)typedPtrPtr[0] == (nint)typed && typedPtrPtr.Value == intPointer, "PtrPtr<int> indexer and Value read the pointer");
    Check((nint)typedPtrPtr.AsSpan(1)[0] == (nint)typed, "PtrPtr<int>.AsSpan returns a span of Ptr<int>");
    Check((nint)(int**)typedPtrPtr == (nint)pointerPointer, "PtrPtr<int> converts back to T**");

    Ptr nullPtr = default;
    Check(nullPtr.IsNull(), "Ptr.IsNull is true for a default pointer");
    Check(!nullPtr.IsNotNull(), "NullableExtensions.IsNotNull is false for a null Ptr");
    Check(default(PtrPtr).IsNull() && default(PtrPtr<int>).IsNull(), "PtrPtr.IsNull is true for a default pointer");

    Console.WriteLine($"Ptr: value={typed.Value} [2]={typed[2]} offset1={typed.Offset(1).Value} bytesPerElement={(nint)typed.Offset(1) - (nint)raw} span={span.Length} untypedOffset={untyped.Offset(ByteSize.Of<int>()).Cast<int>().Value} ptrptr=[{intPtrPtr[0].Pointer != null}]");

    // --- ISpanLike ---------------------------------------------------------
    var block = new IntBlock(raw, 4);
    Check(!block.IsNull(), "a live ISpanLike block is not null");
    Check(block.Length == (ElementCount)4, "ISpanLike.Length reports the element count");
    Check(block.Stride == ByteSize.Of<int>(), "ISpanLike.Stride reports the element stride");
    Check(!block.IsEmpty && block.AsSpan()[3] == 40, "ISpanLike<T>.AsSpan exposes the elements");
    Check(block.AsSpan<byte>().Length == 16, "ISpanLike.AsSpan<T> reinterprets the block");
    Check(ByteSize.Of(block).Bytes == 16, "ByteSize.Of(ISpanLike) is length times stride");
    Check(ByteSize.Of<IntBlock, int>(block).Bytes == 16, "ByteSize.Of<TBlock, TElement>(ISpanLike<T>) is length times the element size");
    ISpanLike untypedBlock = block;
    Check((nint)untypedBlock.Ptr == (nint)raw, "ISpanLike.Ptr returns the untyped address");
    Console.WriteLine($"ISpanLike: length={block.Length.Value} stride={block.Stride.Bytes} bytes={ByteSize.Of(block).Bytes} isEmpty={block.IsEmpty}");
}

// --- Attributes ------------------------------------------------------------
var usage = typeof(FixedAttribute).GetCustomAttribute<AttributeUsageAttribute>()!;
Check(usage.ValidOn.HasFlag(AttributeTargets.ReturnValue) && usage.ValidOn.HasFlag(AttributeTargets.Parameter) && usage.ValidOn.HasFlag(AttributeTargets.Field) && usage.ValidOn.HasFlag(AttributeTargets.Property), "FixedAttribute targets return values, parameters, fields and properties");
Check(typeof(FixedAttribute).IsSealed, "FixedAttribute is sealed");
Console.WriteLine($"FixedAttribute targets={usage.ValidOn}");

Check(typeof(Ptr).GetMethod(nameof(Ptr.AsSpan))!.ReturnParameter.GetCustomAttribute<FixedAttribute>() != null, "[Fixed] marks the Ptr.AsSpan return value");
Check(typeof(Ptr<int>).GetMethod(nameof(Ptr<int>.AsSpan))!.ReturnParameter.GetCustomAttribute<FixedAttribute>() != null, "[Fixed] marks the Ptr<T>.AsSpan return value");
var fixedSpanParameter = typeof(PointerExtensions)
    .GetMethods()
    .Where(method => method.Name == nameof(PointerExtensions.AsPtr))
    .Select(method => method.GetParameters()[0])
    .Any(parameter => parameter.ParameterType.IsGenericType
        && parameter.ParameterType.GetGenericTypeDefinition() == typeof(ReadOnlySpan<>)
        && parameter.GetCustomAttribute<FixedAttribute>() != null);
Check(fixedSpanParameter, "[Fixed] marks the PointerExtensions.AsPtr ReadOnlySpan<T> parameter");
Console.WriteLine($"[Fixed] placements: Ptr.AsSpan return=True Ptr<T>.AsSpan return=True PointerExtensions.AsPtr(ReadOnlySpan<T>)={fixedSpanParameter}");

// --- Arithmetic interfaces -------------------------------------------------
Check(Grow(ByteSize.Of(4), 4) == (ByteSize)8, "IAssociativeArithmeticOperators<ByteSize,int,ByteSize> supports size + int");
Check(GrowLeft(ByteSize.Of(4), 4) == (ByteSize)8, "IAssociativeArithmeticOperators<ByteSize,int,ByteSize> supports int + size");
Check(Grow(ByteSize.Of(8), -4) == (ByteSize)4, "the reverse-direction operator handles a negative int");
Console.WriteLine($"arithmetic interfaces: 4+4={Grow(ByteSize.Of(4), 4).Bytes} 4-4={Grow(ByteSize.Of(8), -4).Bytes}");

Console.WriteLine("all core checks passed");

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException($"check failed: {message}");
    Console.WriteLine($"  ok: {message}");
}

static bool ThrowsTypeInitialization(Action action, out string message)
{
    try
    {
        action();
        message = "";
        return false;
    }
    catch (TypeInitializationException exception)
    {
        message = exception.InnerException?.Message ?? exception.Message;
        return true;
    }
}

static T Union<T>(T left, T right) where T : unmanaged, Enum => left | right;

static T Invert<T>(T value) where T : unmanaged, Enum => ~value;

static bool LessThan<T>(T left, T right) where T : unmanaged, Enum => left < right;

static bool EqualTo<T>(T left, T right) where T : unmanaged, Enum => left == right;

static T AddEnums<T>(T left, T right) where T : unmanaged, Enum => left + right;

static T SubtractEnums<T>(T left, T right) where T : unmanaged, Enum => left - right;

static TSize Grow<TSize>(TSize size, int delta)
    where TSize : IAssociativeArithmeticOperators<TSize, int, TSize>
    => size + delta;

static TSize GrowLeft<TSize>(TSize size, int delta)
    where TSize : IAssociativeArithmeticOperators<TSize, int, TSize>
    => delta + size;

enum Color
{
    Red = 0,
    Green = 1,
    Blue = 2,
}

[Flags]
enum Perm
{
    None = 0,
    Read = 1,
    Write = 2,
    Execute = 4,
    All = Read | Write | Execute,
}

enum Shuffled
{
    C = 30,
    A = 1,
    B = 15,
}

[StructLayout(LayoutKind.Sequential)]
struct Padded
{
    public byte A;
    public int B;
}

readonly unsafe struct IntBlock(int* pointer, int length) : ISpanLike<int>
{
    public Ptr<int> Ptr => pointer;

    Ptr ISpanLike.Ptr => new(pointer);

    public ElementCount Length => length;

    public ByteSize Stride => ByteSize.Of<int>();

    public bool IsEmpty => length == 0;

    public bool IsNull() => pointer == null;

    public Span<int> AsSpan() => new(pointer, length);

    public Span<T> AsSpan<T>() where T : unmanaged => MemoryMarshal.Cast<int, T>(AsSpan());
}
