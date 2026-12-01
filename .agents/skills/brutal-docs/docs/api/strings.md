# Brutal.Strings API

**Namespace:** `Brutal.Strings`, `Brutal.Strings.Extensions`
**Library:** `Brutal.Strings`
**Package version:** `2026.10.2` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Strings@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Strings@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

Signatures below use the library's own aliases: `Char8` is `byte`, `Char16` is `char`, `String8View` is `ReadOnlySpan<byte>`, `String16View` is `ReadOnlySpan<char>`, and `String16` is `string`. **Verified** (`Brutal.Strings/GlobalUsings.cs`, the alias list).

## Hand-written types

### Namespace `Brutal.Strings`

#### `CharSpanExtensions`
```csharp
public static class CharSpanExtensions
{
    public static ValueStringBuilder8 ToStringBuilder(this Span<Char8> value);
    public static ValueStringBuilder16 ToStringBuilder(this Span<Char16> value);
}
```
- **Parameters:** `value` is the buffer to write into. The builder uses all but its last element and requires at least one element.
- **Returns:** a `ValueStringBuilder<byte>` or `ValueStringBuilder<char>` over the same memory.
- **Behavior:** constructs the builder with the span. The builder's constructor writes a null into the first element and throws `ArgumentException` for an empty buffer.
- **Verified** (`Brutal.Strings/StringBuilder/ValueStringBuilder.cs`, `CharSpanExtensions.ToStringBuilder`, `samples/Docs/DocsStrings.cs` printed `VSB capacity=63` for a 64-byte buffer and `char VSB: "1234"` for a char buffer).

#### `IString<TChar>`
```csharp
public interface IString<TChar>
    where TChar : unmanaged
{
    public ReadOnlySpan<TChar> Chars { get; }
    public int Length { get; }
    public bool IsEmpty { get; }
    public TChar this[int index] { get; }
    public ReadOnlySpan<TChar> AsSpan();
}
```
- **Behavior:** read-only view contract. `String8` and `RefString8` implement it through `IString8`.
- **Verified** (`Brutal.Strings/IString.cs`, `IString<TChar>`, `samples/Docs/DocsStrings.cs` read `Length`, `IsEmpty` and index 0 through `IString<byte>`).

#### `IString8`
```csharp
public interface IString8 : IString<Char8>
{
    public String16 ToString16();
}
```
- **Returns:** `ToString16` decodes the bytes through `Utf8.GetString`, which forwards to `Encoding.UTF8.GetString`.
- **Behavior:** the interface has no `Chars` setter and no length setter. Implementations decide whether the bytes are borrowed or owned.
- **Verified** (`Brutal.Strings/IString8.cs`, `IString8`, `String8.cs`, `ToString16`).

#### `IString8Extensions`
```csharp
public static class IString8Extensions
{
    public static void CopyTo<T>(this T source, Span<Char8> destination)
        where T : IString8, allows ref struct
}
```
- **Parameters:** `source` is any `IString8`, including a `ref struct` such as `RefString8`. `destination` must hold at least `source.Length` bytes.
- **Behavior:** calls `source.Chars.CopyTo(destination)`. The copy therefore stops at the null terminator and does not include it.
- **Exceptions:** `ArgumentException` when `destination` is shorter than the characters.
- **Verified** (`Brutal.Strings/IString8.cs`, `IString8Extensions.CopyTo`, `samples/Docs/DocsStrings.cs` printed `CopyTo into 8 bytes: 68C3A96C6C6F` and caught `ArgumentException` for a two-byte destination).

#### `RefString8`
```csharp
[DebuggerDisplay("{ToString16()}")]
[NativeMarshalling(typeof(RefString8Marshaller))]
public readonly ref struct RefString8 : IString8
{
    public static RefString8 Empty { get; }
    public RefString8(String8View cString);
    public unsafe RefString8([Fixed] Ptr<Char8> pointer);
    public ref Char8 FirstChar { get; }
    public unsafe String8View Chars { get; }
    public int Length { get; }
    public bool IsEmpty { get; }
    public Char8 this[int index] { get; }
    public String8View this[Range range] { get; }
    public String8View AsSpan();
    public String16 ToString16();
    public ref Char8 GetPinnableReference();
}
```
- **Parameters:** the `String8View` constructor takes a reference to the first element and discards the span length. The `Ptr<Char8>` constructor takes the address of a null-terminated sequence.
- **Returns:** `Chars` and `AsSpan` return the bytes before the first null byte. `Length` is that span's length. `ToString16` decodes them.
- **Behavior:** the type stores one `ref Char8` and nothing else, so it owns no memory and copies nothing. `IsEmpty` is true when the stored reference is null or the first byte is zero, and `RefString8.Empty` is the null-reference case. Implicit conversions exist from `Ptr<Char8>`, `String8View`, `Span<Char8>`, `Char8[]`, `String8` and to `String8View`.
- **Threading or ordering:** the referenced memory must stay valid and unchanged for the lifetime of the value. A span without a null terminator makes `Chars` read past its end.
- **Verified** (`Brutal.Strings/String8/RefString8.cs`, the members above, `samples/Docs/DocsStrings.cs` printed `RefString8: Length=2 text="ok"`, `[1..]` as `k`, and `RefString8.Empty is empty`).

#### `RefString8Array`
```csharp
public ref struct RefString8Array(ElementCount length, ByteSize numBytes) : IDisposable
{
    public ElementCount Count;
    public ElementCount Length = length;
    public ByteSize NumBytes = numBytes;
    public RefString8Array(ReadOnlySpan<String16> strings);
    public RefString8Array(ReadOnlySpan<String8> strings);
    public unsafe Char8** CommitFixedRegion(Char8* fixedPointer);
    public void AppendString(ReadOnlySpan<Char8> str);
    public static ByteSize GetTotalByteCount(ReadOnlySpan<String8> strings);
    public static ByteSize GetTotalByteCount(ReadOnlySpan<String16> strings);
    public ref Char8 GetPinnableReference();
    public void Dispose();
}
```
- **Parameters:** the primary constructor takes the number of strings and the total byte count of the encoded strings. The span constructors compute both and fill the byte region with null-terminated strings plus an `int` offset per string.
- **Returns:** `CommitFixedRegion` returns a pointer to an `nint` table that addresses each string. `GetTotalByteCount` returns the sum of `Length + 1` per string, or of `Utf8.GetByteCount(string) + 1` per UTF-16 string.
- **Behavior:** one `SpanOwner<Char8>` holds `numBytes + 4 * length + sizeof(nint) * length` bytes. `Count` starts at zero and `AppendString` increments it. `CommitFixedRegion` writes the pointer table into the same allocation, after the offset table. `AppendString` writes the length byte and the characters at `NumBytes + sizeof(nint) * Count`, which is where the offset table starts, so appended content is later overwritten by `CommitFixedRegion`.
- **Threading or ordering:** `CommitFixedRegion` asserts in debug builds that `fixedPointer` is the first byte of the allocation, so a release build does not check it. `Dispose` is idempotent.
- **Exceptions:** `AppendString` throws `InvalidOperationException` when `Count` equals `Length` and `ObjectDisposedException` after `Dispose`. `GetPinnableReference` and `CommitFixedRegion` throw `ObjectDisposedException` after `Dispose`.
- **Verified** (`Brutal.Strings/RefString8Array.cs`, the members above, `samples/Docs/DocsStrings.cs` printed `NumBytes=14`, `CommitFixedRegion: [one] [two] [three]`, `bytes at NumBytes: [2, a, b]` and caught the full-array exception).

#### `RefString8Marshaller`
```csharp
public static class RefString8Marshaller
{
    public static unsafe Char8* ConvertToUnmanaged(RefString8 managed);
    public static unsafe RefString8 ConvertToManaged([Fixed] Char8* unmanaged);
    public static ref Char8 GetPinnableReference(RefString8 managed);
}
```
- **Parameters:** `managed` is the value to pass out, `unmanaged` is a native pointer owned by the other side.
- **Returns:** `ConvertToUnmanaged` returns the address of the first byte and transfers no ownership. `ConvertToManaged` wraps the pointer without copying.
- **Behavior:** the class carries two `[CustomMarshaller]` attributes for `RefString8`, one for `MarshalMode.ManagedToUnmanagedIn` and one for `MarshalMode.UnmanagedToManagedIn`. It has no free method, so the native side keeps ownership.
- **Verified** (`Brutal.Strings/String8/RefString8Marshaller.cs`, the attributes and members, `samples/Docs/DocsStrings.cs` compared the returned address with the original pointer and printed `ConvertToManaged wraps a native pointer`).

#### `String8`
```csharp
[DebuggerDisplay("{ToString16()}")]
public class String8 : IString8, IEquatable<String8?>, IComparable, IComparable<String8?>, ICloneable
{
    public static readonly String8 Empty;
    public String8View Chars { get; }
    public int Length { get; }
    public bool IsEmpty { get; }
    public String8();
    public String8(String16View characters);
    public String8(String8View bytes);
    public String8 Slice(int startIndex);
    public String8 Slice(int startIndex, int count);
    public Char8 this[int index] { get; }
    public String8 this[Range range] { get; }
    public String8View AsSpan();
    public string ToString16();
    public object Clone();
    public static String8 Move(Char8[] bytes);
    public ref Char8 GetPinnableReference();
}
```
- **Parameters:** `String16View` is UTF-16 and is encoded. `String8View` is copied as bytes. `Move` takes ownership only when the last element is already a null byte.
- **Returns:** `Chars`, `AsSpan` and the indexers work on the bytes without the trailing null. `Length` counts bytes and is `_bytes.Length - 1`.
- **Behavior:** every constructor except the parameterless one allocates a new null-terminated array, and every slice does too. `Move` adopts a null-terminated array as-is and copies any other array. Equality compares bytes, `GetHashCode` uses a DJB2 hash over the bytes, and `CompareTo` compares byte sequences ordinally. `Empty` shares one static one-element array.
- **Threading or ordering:** `String8` is immutable from the public surface, so one instance can be shared. `Move` breaks that when the caller mutates an adopted array.
- **Exceptions:** `CompareTo(object)` throws `ArgumentException` for a non-`String8` argument. Range and index operators throw `ArgumentOutOfRangeException` or `IndexOutOfRangeException` through the span they use.
- **Verified** (`Brutal.Strings/String8/String8.cs`, the members above, `samples/Docs/DocsStrings.cs` printed `Length=6 hex=68C3A96C6C6F`, `p[Length]=0x00`, and `Move(null-terminated) after mutating the source: "Xi"`).

#### `String8Extensions`
```csharp
public static partial class String8Extensions
{
    public static int Compare<TString8>(this TString8 strA, String8View strB)
        where TString8 : IString8, allows ref struct;
    public static int Compare<TString8>(this TString8 strA, int indexA, String8View strB, int indexB, int length)
        where TString8 : IString8, allows ref struct;
    public static bool EndsWith<TString8>(this TString8 str, String8View value) where TString8 : IString8, allows ref struct;
    public static bool EndsWith<TString8>(this TString8 str, Char8 value) where TString8 : IString8, allows ref struct;
    public static bool StartsWith<TString8>(this TString8 str, String8View value) where TString8 : IString8, allows ref struct;
    public static bool StartsWith<TString8>(this TString8 str, Char8 value) where TString8 : IString8, allows ref struct;
    public static bool Contains<TString8>(this TString8 str, String8View value) where TString8 : IString8, allows ref struct;
    public static bool Contains<TString8>(this TString8 str, Char8 value) where TString8 : IString8, allows ref struct;
    public static int IndexOf<TString8>(this TString8 str, Char8 value) where TString8 : IString8, allows ref struct;
    public static int IndexOf<TString8>(this TString8 str, Char8 value, int startIndex) where TString8 : IString8, allows ref struct;
    public static int IndexOf<TString8>(this TString8 str, Char8 value, int startIndex, int count) where TString8 : IString8, allows ref struct;
    public static int IndexOf<TString8>(this TString8 str, String8View value) where TString8 : IString8, allows ref struct;
    public static int IndexOf<TString8>(this TString8 str, String8View value, int startIndex) where TString8 : IString8, allows ref struct;
    public static int IndexOf<TString8>(this TString8 str, String8View value, int startIndex, int count) where TString8 : IString8, allows ref struct;
    public static int IndexOfAny<TString8>(this TString8 str, String8View anyOf) where TString8 : IString8, allows ref struct;
    public static int IndexOfAny<TString8>(this TString8 str, String8View anyOf, int startIndex) where TString8 : IString8, allows ref struct;
    public static int IndexOfAny<TString8>(this TString8 str, String8View anyOf, int startIndex, int count) where TString8 : IString8, allows ref struct;
    public static int LastIndexOf<TString8>(this TString8 str, Char8 value) where TString8 : IString8, allows ref struct;
    public static int LastIndexOf<TString8>(this TString8 str, Char8 value, int startIndex) where TString8 : IString8, allows ref struct;
    public static int LastIndexOf<TString8>(this TString8 str, Char8 value, int startIndex, int count) where TString8 : IString8, allows ref struct;
    public static int LastIndexOf<TString8>(this TString8 str, String8View value) where TString8 : IString8, allows ref struct;
    public static int LastIndexOf<TString8>(this TString8 str, String8View value, int startIndex) where TString8 : IString8, allows ref struct;
    public static int LastIndexOf<TString8>(this TString8 str, String8View value, int startIndex, int count) where TString8 : IString8, allows ref struct;
    public static int LastIndexOfAny<TString8>(this TString8 str, String8View anyOf) where TString8 : IString8, allows ref struct;
    public static int LastIndexOfAny<TString8>(this TString8 str, String8View anyOf, int startIndex) where TString8 : IString8, allows ref struct;
    public static int LastIndexOfAny<TString8>(this TString8 str, String8View anyOf, int startIndex, int count) where TString8 : IString8, allows ref struct;
}
```
- **Parameters:** every member takes the string as `TString8` so `String8` and `RefString8` callers share one implementation. Indices are byte indices.
- **Returns:** `Compare` returns a negative value, zero or a positive value. `IndexOf` and `LastIndexOf` return a byte index, or `-1` when the value is absent.
- **Behavior:** `Compare` returns `-1` as soon as the left string is empty, including empty against empty. `EndsWith` and `StartsWith` compare byte spans. `IndexOf` and `LastIndexOf` with a `count` slice at `startIndex` and add `startIndex` back to the result. `LastIndexOf(Char8, int)` and the `String8View` overload with a start index pass `startIndex + 1` as the count, so the char overload slices at `startIndex` and the view overload rewrites the start to zero. The `IString8` constraint accepts any implementation, so a type defined outside the library calls the same members.
- **Exceptions:** `Compare` with indices throws `ArgumentOutOfRangeException` for a negative length, a negative index, or an index and length outside the string. Slicing members throw `ArgumentOutOfRangeException` for a range outside the string.
- **Verified** (`Brutal.Strings/String8/String8Extensions.Comparison.cs`, `Compare`, `StartsWith`, `EndsWith`, `Brutal.Strings/String8/String8Extensions.Searching.cs`, the `IndexOf` and `LastIndexOf` families, `samples/Docs/DocsStrings.cs` printed `CompareTo(other)=73`, `empty->empty=-1`, `IndexOf("llo")=3`, `LastIndexOf('l', 2)=4 BCL LastIndexOf('l', 2)=2`, and called `StartsWith`, `EndsWith`, `IndexOf` and `Compare` on a custom `IString8` struct and printed `custom IString8: Length=6 StartsWith(cus)=True EndsWith(tom)=True IndexOf(t)=3 Compare=0`).

#### `StringBuilder<TChar>`
```csharp
public partial class StringBuilder<TChar> : IUtf8SpanFormattable, ISpanFormattable
    where TChar : unmanaged, IBinaryInteger<TChar>
{
    public StringBuilder(int capacity = 64, int maxCapacity = ArrayMaxUsableLength);
    public int Capacity { get; }
    public readonly int MaxCapacity;
    public ReadOnlySpan<TChar> WrittenSpan { get; }
    public int Position { get; set; }
    public int Length { get; set; }
    public string NewLine;
    public void Advance(int count);
    public void Clear();
    public void Append<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public bool TryAppend<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public void Append(String8View value, int alignment = 0);
    public void Append(String16View value, int alignment = 0);
    public bool TryAppend(String8View value, int alignment = 0);
    public bool TryAppend(String16View value, int alignment = 0);
    public void AppendLine();
    public void AppendLine<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public void AppendLine(String8View value, int alignment = 0);
    public void AppendLine(String16View value, int alignment = 0);
    public bool TryAppendLine();
    public bool TryAppendLine<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public bool TryAppendLine(String8View value, int alignment = 0);
    public bool TryAppendLine(String16View value, int alignment = 0);
    public void AlignFrom(int start, int alignment);
    public void Append([InterpolatedStringHandlerArgument("")] ref Interpolator handler);
    public void AppendLine([InterpolatedStringHandlerArgument("")] ref Interpolator handler);
    [Obsolete] public override string ToString();
}
```
- **Parameters:** `capacity` is the writable element count and excludes the hidden null terminator. `maxCapacity` caps growth. `alignment` pads by graphemes, positive on the left and negative on the right.
- **Returns:** `TryAppend` and `TryAppendLine` return `false` when the current free space is too small. `WrittenSpan` returns the elements written so far.
- **Behavior:** storage is `TChar[capacity + 1]` and `Capacity` reports one less, so the null terminator is always present at `Position`. `ISpanFormattable.TryFormat` and `IUtf8SpanFormattable.TryFormat` are implemented explicitly and transcode `WrittenSpan` through `Utf<char>.TryGetElements` or `Utf<byte>.TryGetElements`. `Append` grows by doubling until the content fits, pads to the requested alignment, then advances. `TryAppend` never grows. `Position` and its `Length` alias accept any value from 0 to the current position and reject a forward move. `NewLine` defaults to `Environment.NewLine` and feeds `AppendLine`.
- **Threading or ordering:** there is no synchronization. `WrittenSpan` is borrowed and is invalidated by any later `Append`, `Clear`, `Advance` or `Position` write. Nested interpolation writes through the same builder.
- **Exceptions:** the constructor throws `ArgumentOutOfRangeException` for a non-positive `capacity` and `ArgumentException` when `maxCapacity` is below `capacity` or above `Array.MaxLength - 1`. `Append` throws `ArgumentOutOfRangeException` when the content would exceed `MaxCapacity`. `Position` and `Advance` throw `ArgumentOutOfRangeException` for an invalid move.
- **Verified** (`Brutal.Strings/StringBuilder/StringBuilder.cs`, the members above, `Brutal.Strings/StringBuilder/StringBuilder.Append.cs`, `Append`, `TryAppend`, `AlignFrom`, `StringBuilder.Interpolation.cs`, `Interpolator`, `samples/Docs/DocsStrings.cs` printed `default capacity=64 MaxCapacity=2147483590`, `aligned: "   abcd   "`, `hex=610063` and `TryAppend into a full builder=False content="abc"`).

#### `StringBuilderPool<TChar>`
```csharp
public class StringBuilderPool<TChar> : DefaultObjectPool<StringBuilder<TChar>>
    where TChar : unmanaged, IBinaryInteger<TChar>
{
    public static readonly StringBuilderPool<TChar> Shared;
    public StringBuilderPool();
    public StringBuilderPool(int maximumRetained);
    public StringBuilderPool(IPooledObjectPolicy<StringBuilder<TChar>> policy);
    public StringBuilderPool(IPooledObjectPolicy<StringBuilder<TChar>> policy, int maximumRetained);
}
```
- **Parameters:** `maximumRetained` and `policy` are forwarded to `DefaultObjectPool<T>`. The concrete `StringBuilderPolicy` type is internal; use one of the public constructors.
- **Returns:** `Get` and `Return` come from the base type. `Return` returns `void`. `Get()` inherits a nullable annotation from the preview `ObjectPool<T>` base; the pool returns a builder, so callers use `Get()!`. **Verified** by the acceptance sample compiling and running against `Microsoft.Extensions.ObjectPool` 11.0.0-preview.5.26302.115.
- **Behavior:** the policy creates `new StringBuilder<TChar>()` and, on return, drops any instance whose capacity in bytes exceeds 4 KiB. A kept instance is cleared and keeps its capacity, `NewLine` is reset to `Environment.NewLine`, and `MaxCapacity` keeps whatever the instance was constructed with. Exactly 4,096 bytes is kept; 4,097 is dropped. **Verified** by the acceptance sample.
- **Threading or ordering:** the derived class adds no lock of its own and relies on the base pool.
- **Verified** (`Brutal.Strings/StringBuilder/StringBuilderPool.cs`, `StringBuilderPolicy`, `Shared`, `samples/Docs/DocsStrings.cs` printed `pool: capacity=64 reusedSame=True reusedPosition=0` and `after returning a 4097-element builder: nextCapacity=64 sameInstance=False`).

#### `Unicode`
```csharp
public static class Unicode
{
    public static int GetRuneCount(String16View value);
    public static int GetRuneCount(String8View value);
    public static int GetRuneCount<TChar>(ReadOnlySpan<TChar> value)
        where TChar : unmanaged, IBinaryInteger<TChar>;
    public static int GetGraphemeCount(String16View value);
    public static int GetGraphemeCount(String8View value);
    public static int GetGraphemeCount<TChar>(ReadOnlySpan<TChar> value)
        where TChar : unmanaged, IBinaryInteger<TChar>;
}
```
- **Parameters:** a UTF-16 string, a UTF-8 byte span, or a generic span where `TChar` decides the encoding.
- **Returns:** the number of runes, or the number of grapheme clusters.
- **Behavior:** the UTF-16 rune count uses `EnumerateRunes`. The UTF-8 rune count uses `Rune.DecodeFromUtf8` and treats a trailing partial sequence as one replacement when bytes were consumed. The UTF-8 grapheme count decodes through `Utf8.GetChars` with a 256-char stack buffer and then segments the UTF-16 text with `StringInfo.GetNextTextElementLength`.
- **Verified** (`Brutal.Strings/Unicode/Unicode.cs`, the members above, `samples/Docs/DocsStrings.cs` printed `runes(héllo)=5` and `graphemes(e+combining)=1`).

#### `Utf<TChar>`
```csharp
public static class Utf<TChar>
    where TChar : unmanaged, IBinaryInteger<TChar>
{
    static Utf();
    public static int GetElementCount(String8View value);
    public static int GetElementCount(String16View value);
    public static void GetElements(String8View value, Span<TChar> destination);
    public static void GetElements(String16View value, Span<TChar> destination);
    public static bool TryGetElements(String8View value, Span<TChar> destination, out int elementsWritten);
    public static bool TryGetElements(String16View value, Span<TChar> destination, out int elementsWritten);
    public static bool TryGetElements<TSource>(ReadOnlySpan<TSource> value, Span<TChar> destination, out int elementsWritten)
        where TSource : unmanaged, IBinaryInteger<TSource>;
    public static ReadOnlySpan<TChar> GetNullTerminatedSpan(Ptr<TChar> first);
    public static TChar[] ToElementArray(string text);
    public static bool TryFormat<T>(T value, Span<TChar> destination, out int elementsWritten, string? format = null, IFormatProvider? provider = null);
    public static bool TryAlign(Span<TChar> destination, ref int elementsWritten, int alignment);
    public static bool TryAppendOrInsertAlignmentIfNeeded(Span<TChar> destination, ref int position, int startingPos, int alignment);
}
```
- **Parameters:** `TChar` selects the encoding. `GetElementCount` and `GetElements` take either source encoding and produce `TChar`. `alignment` counts graphemes, and its sign selects right or left alignment.
- **Returns:** `GetElementCount` returns the destination element count for the value. `TryFormat` and `TryAlign` return `false` when the destination cannot hold the result, and `TryAlign` updates `elementsWritten` only on success.
- **Behavior:** the static constructor throws `NotSupportedException` unless `TChar` is `byte` or `char`, so any other instantiation fails on first use with `TypeInitializationException`. `TryAlign` converts the grapheme alignment to an element target by adding `elementsWritten - GetGraphemeCount`, then pads with spaces. `ToElementArray` allocates.
- **Behavior of the remaining members:** `GetNullTerminatedSpan` reads a `Ptr<TChar>` to the first zero element. `ToElementArray` allocates a new array, through `Encoding.UTF8.GetBytes` for `byte` and `string.ToCharArray` for `char`. `TryFormat` forwards to `Utf8.TryFormat` or `Utf16.TryFormat`. `TryAppendOrInsertAlignmentIfNeeded` pads an already written range in place.
- **Verified** (`Brutal.Strings/Unicode/Utf.cs`, the members above, `samples/Docs/DocsStrings.cs` printed `TryAlign("ab", 5)=True elements=5 text="   ab"` and the `Utf<int>` rejection message).

#### `Utf16`
```csharp
public static partial class Utf16
{
    public static unsafe int GetCharCount(Ptr<Char16> chars);
    public static unsafe String16View GetNullTerminatedSpan(Ptr<Char16> chars);
    public static bool TryFormat<T>(T value, Span<Char16> destination, out int elementsWritten, String16? format = null, IFormatProvider? provider = null);
    public static bool TryFormat(this bool value, Span<Char16> destination, out int elementsWritten, String16View format = default, IFormatProvider? provider = null);
    public static bool TryFormat(this char value, Span<Char16> destination, out int elementsWritten, String16View format = default, IFormatProvider? provider = null);
}
```
- **Parameters:** `chars` points at a null-terminated UTF-16 sequence. The extension methods take the destination span and an optional format.
- **Returns:** `GetCharCount` returns the length before the terminator, `GetNullTerminatedSpan` returns that span, and the `TryFormat` members return `false` when the destination is too small.
- **Behavior:** both pointer members forward to `MemoryMarshal.CreateReadOnlySpanFromNullTerminated`. `TryFormat<T>` follows the dispatch order documented on the method, with fast paths for primitives. The `bool` extension routes through `Utf16Formatter` and accepts the `G` and `l` formats. The `char` extension writes the single element directly.
- **Exceptions:** `TryFormat(this bool, ...)` can throw `FormatException` through `Utf16Formatter` for an unknown symbol. The other members throw nothing of their own.
- **Verified** (`Brutal.Strings/Unicode/Utf16.cs`, the pointer members, `Brutal.Strings/Unicode/Utf16.TryFormat.cs`, the three `TryFormat` members, `samples/Docs/DocsStrings.cs` printed `Utf16.GetCharCount(Ptr<char>)=2 text=hi` and `true` from the `'l'` extension).

#### `Utf16Formatter`
```csharp
public static class Utf16Formatter
{
    public static bool TryFormat(bool value, Span<Char16> destination, out int charsWritten, StandardFormat format = default);
}
```
- **Parameters:** `value` is the bool, `format` selects the symbol. The default format and `G` write `True` or `False`, and `l` writes `true` or `false`.
- **Returns:** `true` with a count of 4 or 5 on success, `false` with a count of 0 when the destination is too small.
- **Behavior:** the write is a direct copy of a constant literal, and the symbol is read through a helper that substitutes `G` for a default format.
- **Exceptions:** `FormatException` with the message `BadFormatSpecifier` for any other symbol.
- **Verified** (`Brutal.Strings/Unicode/Utf16Formatter.cs`, `TryFormat`, `GetSymbolOrDefault`, `samples/Docs/DocsStrings.cs` printed `text=True`, `text=false` and caught `FormatException` for `X`).

#### `Utf8`
```csharp
public static partial class Utf8
{
    public static unsafe int GetByteCount(Ptr<Char8> bytes);
    public static unsafe String8View GetNullTerminatedSpan(Ptr<Char8> bytes);
    public static int EvaluateLength(String8View utf8Buffer);
    public static ScratchSpan<Char16> GetChars(String8View value, Span<Char16> stackBuffer, out Span<Char16> chars);
    public static ScratchSpan<Char8> GetBytes(String16View value, Span<Char8> stackBuffer, out Span<Char8> bytes);
    public static OperationStatus FromUtf16(String16View source, Span<Char8> destination, out int charsRead, out int bytesWritten, bool replaceInvalidSequences = true, bool isFinalBlock = true);
    public static OperationStatus ToUtf16(String8View source, Span<Char16> destination, out int bytesRead, out int charsWritten, bool replaceInvalidSequences = true, bool isFinalBlock = true);
    public static bool TryWrite(Span<Char8> destination, ref System.Text.Unicode.Utf8.TryWriteInterpolatedStringHandler handler, out int bytesWritten);
    public static bool TryWrite(Span<Char8> destination, IFormatProvider? provider, ref System.Text.Unicode.Utf8.TryWriteInterpolatedStringHandler handler, out int bytesWritten);
    public static bool IsValid(String8View value);
    public static bool TryGetBytes(String16View chars, Span<Char8> bytes, out int bytesWritten);
    public static bool TryGetChars(String8View bytes, Span<Char16> chars, out int charsWritten);
    public static bool TryFormat<T>(T value, Span<Char8> destination, out int elementsWritten, String16? format = null, IFormatProvider? provider = null);
    public static bool TryFormat(this bool value, Span<Char8> destination, out int elementsWritten, String16View format = default, IFormatProvider? provider = null);
    public static bool TryFormat(this char value, Span<Char8> destination, out int elementsWritten, String16View format = default, IFormatProvider? provider = null);
    // Encoding.UTF8 forwards: GetByteCount, GetBytes, GetCharCount, GetChars, GetString, GetMaxByteCount, GetMaxCharCount
}
```
- **Parameters:** `Ptr<Char8>` overloads read null-terminated native buffers. `stackBuffer` is a temporary buffer, typically stack-allocated. `chars` or `bytes` receives the result.
- **Returns:** the pointer helpers return lengths or spans up to the first null byte. `GetChars` and `GetBytes` return a `ScratchSpan<T>` handle that the caller disposes to return a rented array. The `Try*` members return `false` on a short destination.
- **Behavior:** `EvaluateLength` returns the index of the first null byte, or the span length when there is none. `GetChars` and `GetBytes` size a `ScratchSpan<T>` from `GetCharCount` or `GetByteCount`, using the stack buffer when it fits. `TryGetBytes` and `TryGetChars` route through `FromUtf16` and `ToUtf16`, which are single pass, and report a count of 0 on failure. The rest of the class forwards the `Encoding.UTF8` surface: `GetByteCount`, `GetBytes`, `GetCharCount`, `GetChars`, `GetString`, `GetMaxByteCount` and `GetMaxCharCount` overloads for arrays, strings, spans and pointers, each calling the same-named `Encoding.UTF8` member. `TryFormat<T>` dispatches through `ICustomFormatter`, typed fast paths, `IUtf8SpanFormattable`, `ISpanFormattable` and `IFormattable`. The `bool` extension parses `G` and `l` through `Utf8Formatter`. The `char` extension writes one element through `TryGetBytes`.
- **Threading or ordering:** the scratch handle must be disposed after the last read of `chars` or `bytes`. Disposing it invalidates a rented buffer.
- **Exceptions:** the forwarding members contain no throw of their own and inherit the documented exceptions of the BCL method they call.
- **Verified** (`Brutal.Strings/Unicode/Utf8.cs`, the pointer, length, scratch and forward members, `Brutal.Strings/Unicode/Utf8.TryFormat.cs`, `TryFormat<T>`, the bool and char extensions, `samples/Docs/DocsStrings.cs` printed `TryGetBytes into 2 bytes: ok=False written=0`, `GetBytes with a 2-byte stack buffer: length=6` and `EvaluateLength stops at the first null byte`).

##### `Utf8.Path` (nested)
```csharp
public static class Path
{
    public static readonly Char8 DirectorySeparatorChar;
    public static readonly Char8 AltDirectorySeparatorChar;
    public static readonly Char8 VolumeSeparatorChar;
    public static readonly Char8 PathSeparator;
    public static String8 ChangeExtension(String8View path, String8View extension);
    public static bool Exists(String8View path);
    public static String8View GetDirectoryName(String8View path);
    public static String8View GetFileName(String8View path);
    public static String8View GetFileNameWithoutExtension(String8View path);
    public static String8View GetExtension(String8View path);
    public static bool HasExtension(String8View path);
    public static bool TryJoin(String8View path1, String8View path2, Span<Char8> destination, out int charsWritten);
    public static bool TryJoin(String8View path1, String8View path2, String8View path3, Span<Char8> destination, out int charsWritten);
    public static bool IsPathFullyQualified(String8View path);
    public static String8 Combine(String8View a, String8View b);
    public static String8 Combine(String8View a, String8View b, String8View c);
    public static String8 Combine(String8View a, String8View b, String8View c, String8View d);
    public static String8 Join(String8View a, String8View b);
    public static String8 Join(String8View a, String8View b, String8View c);
    public static String8 Join(String8View a, String8View b, String8View c, String8View d);
    public static String8 GetRelativePath(String8View relativeTo, String8View path);
}
```
- **Parameters:** every path parameter is UTF-8 bytes. `destination` must hold the joined result.
- **Returns:** `GetDirectoryName`, `GetFileName`, `GetFileNameWithoutExtension` and `GetExtension` return slices of the input, so they borrow. `ChangeExtension`, `Combine`, `Join` and `GetRelativePath` return a new owning `String8`. `TryJoin` returns `false` and a count of 0 when the destination is too short.
- **Behavior:** `GetExtension` and `HasExtension` scan bytes backwards and stop at a directory separator. `GetExtension` includes the dot and returns an empty span when the dot is the last byte. `ChangeExtension` adds the dot when the extension argument has none, and returns `String8.Empty` for an empty path. `GetFileNameWithoutExtension` drops everything from the last dot. `Exists` decodes the path to a string and calls `System.IO.Path.Exists`. `GetDirectoryName`, `GetFileName` and `IsPathFullyQualified` decode to UTF-16 with a `stackalloc char[GetCharCount(path)]` buffer, call `System.IO.Path`, then map the answer back to a byte count. `Combine`, `Join` and `GetRelativePath` convert both arguments to `string`, call `System.IO.Path`, and encode the result.
- **Threading or ordering:** results follow the host `System.IO.Path` rules, so separators differ by platform. A borrowed result must be copied before the input buffer changes or goes away.
- **Exceptions:** `GetDirectoryName`, `GetFileName` and `IsPathFullyQualified` throw `ArgumentException` with the message `Invalid UTF-8 path` when decoding fails. `TryJoin` throws nothing for a short destination. A path long enough to exhaust the stack overflows it, because the UTF-16 buffer is a `stackalloc` of the decoded length.
- **Verified** (`Brutal.Strings/Utf8Path.cs`, `Utf8.Path`, `samples/Docs/DocsStrings.cs` printed `fileName="hero.png" directory="assets/art" extension=".png" stem="hero"`, `TryJoin: ok=True written=15 text="assets\hero.png"`, `non-ASCII path: fileName="héro.png" directory="assets" bytes=16` and compared each builder result with `System.IO.Path`).

#### `ValueStringBuilder<TChar>`
```csharp
public ref partial struct ValueStringBuilder<TChar>
    where TChar : unmanaged, IBinaryInteger<TChar>
{
    public ValueStringBuilder(Span<TChar> buffer);
    public int Capacity { get; }
    public ReadOnlySpan<TChar> WrittenSpan { get; }
    public int Position { get; set; }
    public int Length { get; set; }
    public string NewLine;
    public void Advance(int count);
    public void Clear();
    public void Append<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public bool TryAppend<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public void Append(String8View value, int alignment = 0);
    public void Append(String16View value, int alignment = 0);
    public bool TryAppend(String8View value, int alignment = 0);
    public bool TryAppend(String16View value, int alignment = 0);
    public void AppendLine();
    public void AppendLine<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public void AppendLine(String8View value, int alignment = 0);
    public void AppendLine(String16View value, int alignment = 0);
    public bool TryAppendLine();
    public bool TryAppendLine<T>(T value, int alignment = 0, string? format = null, IFormatProvider? provider = null);
    public void AlignFrom(int start, int alignment);
    public void Append([InterpolatedStringHandlerArgument("")] ref Interpolator handler);
    public void AppendLine([InterpolatedStringHandlerArgument("")] ref Interpolator handler);
}
```
- **Parameters:** `buffer` is the storage and must hold at least one element for the null terminator. `Capacity` is `buffer.Length - 1`.
- **Returns:** `TryAppend` and `TryAppendLine` return `false` when the remaining space is too small. `WrittenSpan` returns the elements written.
- **Behavior:** the builder writes a null at the first element, moves the null with every write, and never allocates. Its interpolated-string handler holds a copy of the builder and copies the cursor back after the handler runs, because a handler cannot hold a `ref struct` by reference. `AlignFrom` pads a range that was already written.
- **Threading or ordering:** the struct and the buffer it borrows must stay on the same stack frame. `WrittenSpan` is borrowed and invalidated by the next mutation.
- **Exceptions:** the constructor throws `ArgumentException` for an empty buffer. A write that does not fit throws `ArgumentOutOfRangeException` whose message text is `Cannot grow.` and whose parameter name is `Capacity`. `Position` and `Advance` throw `ArgumentOutOfRangeException` for an invalid move.
- **Verified** (`Brutal.Strings/StringBuilder/ValueStringBuilder.cs`, the storage, position and append members, `Brutal.Strings/StringBuilder/ValueStringBuilder.Append.gen.cs`, the generated copy of the append members, `ValueStringBuilder.Interpolation.cs`, `Interpolator`, `samples/Docs/DocsStrings.cs` printed `VSB capacity=63`, `VSB appends: "x=42 n=7" position=8` and `VSB overflow message: Cannot grow. (Parameter 'Capacity')`).

### Namespace `Brutal.Strings.Extensions`

#### `SpanExtensions`
```csharp
public static class SpanExtensions
{
    public static String16 ToString16(this Span<Char8> span);
    public static String16 ToString16(this String8View span);
}
```
- **Parameters:** a writable or read-only byte span.
- **Returns:** the decoded `string`, produced by `Utf8.GetString`.
- **Behavior:** both overloads allocate. The `String8View` overload wins when the call site has a `ReadOnlySpan<byte>`, and the `Span<byte>` overload wins for a `Span<byte>`.
- **Verified** (`Brutal.Strings/SpanExtensions.cs`, `SpanExtensions`, `samples/Docs/DocsStrings.cs` printed `readonly="héllo" writable="héllo"`).

## Generated bindings

Generator: unknown. The file header reads "Stamped from StringBuilder.Append.cs - do not edit, edit the source and rebuild." **Verified** (`Brutal.Strings/StringBuilder/ValueStringBuilder.Append.gen.cs`, first line).

`ValueStringBuilder.Append.gen.cs` is the `ValueStringBuilder<TChar>` copy of the append and alignment members that `StringBuilder.Append.cs` defines behind `#define IMPLEMENT_STRING_BUILDER`. Both files repeat `Append`, `TryAppend`, the span overloads, `AlignFrom`, `AppendLine`, `TryAppendLine`, `GetSpan` and `Align`, so the class and the struct expose the same surface. The class version is compiled from the hand-written file because that file defines the symbol, and the struct version is compiled from the generated file because the generated file comments the symbol out. **Verified** (`Brutal.Strings/StringBuilder/StringBuilder.Append.cs`, `#define IMPLEMENT_STRING_BUILDER` and the `#if` block, `ValueStringBuilder.Append.gen.cs`, `//#define IMPLEMENT_STRING_BUILDER` and the mirrored members).

`ByteSpanDebugView.cs` is hand-written and internal. It registers debugger proxies and display strings for `ReadOnlySpan<byte>`, `Span<byte>` and `Ptr<byte>`, guesses whether the bytes look like ASCII, ANSI, Unicode or binary, decodes spans up to 128 bytes, and delegates `Ptr<byte>` to `Utf8.GetNullTerminatedSpan`. It is not part of the public surface. **Verified** (`Brutal.Strings/ByteSpanDebugView.cs`, `internal sealed class ByteSpanDebugView`, the `[assembly: DebuggerTypeProxy]` attributes and `GetInfo`).

## Skipped public types

None. All seventeen top-level public types and the three nested public types are documented above. **Verified** (every `public` type declaration in `Brutal.Strings/**`: `CharSpanExtensions`, `IString<TChar>`, `IString8`, `IString8Extensions`, `RefString8`, `RefString8Array`, `RefString8Marshaller`, `String8`, `String8Extensions`, `StringBuilder<TChar>` with `Interpolator`, `StringBuilderPool<TChar>`, `Unicode`, `Utf<TChar>`, `Utf16`, `Utf16Formatter`, `Utf8` with `Path`, `ValueStringBuilder<TChar>` with `Interpolator`, `SpanExtensions`).

## Full type index

| Type | Kind | Namespace | Source |
| --- | --- | --- | --- |
| [`CharSpanExtensions`](#charspanextensions) | static class | `Brutal.Strings` | `Brutal.Strings/StringBuilder/ValueStringBuilder.cs` |
| [`IString<TChar>`](#istringtchar) | interface | `Brutal.Strings` | `Brutal.Strings/IString.cs` |
| [`IString8`](#istring8) | interface | `Brutal.Strings` | `Brutal.Strings/IString8.cs` |
| [`IString8Extensions`](#istring8extensions) | static class | `Brutal.Strings` | `Brutal.Strings/IString8.cs` |
| [`RefString8`](#refstring8) | readonly ref struct | `Brutal.Strings` | `Brutal.Strings/String8/RefString8.cs` |
| [`RefString8Array`](#refstring8array) | ref struct | `Brutal.Strings` | `Brutal.Strings/RefString8Array.cs` |
| [`RefString8Marshaller`](#refstring8marshaller) | static class | `Brutal.Strings` | `Brutal.Strings/String8/RefString8Marshaller.cs` |
| [`String8`](#string8) | class | `Brutal.Strings` | `Brutal.Strings/String8/String8.cs` |
| [`String8Extensions`](#string8extensions) | static class | `Brutal.Strings` | `Brutal.Strings/String8/String8Extensions.Comparison.cs`, `String8Extensions.Searching.cs` |
| [`StringBuilder<TChar>`](#stringbuildertchar) | class | `Brutal.Strings` | `Brutal.Strings/StringBuilder/StringBuilder.cs` |
| `StringBuilder<TChar>.Interpolator` | readonly ref struct | `Brutal.Strings` | `Brutal.Strings/StringBuilder/StringBuilder.Interpolation.cs` |
| [`StringBuilderPool<TChar>`](#stringbuilderpooltchar) | class | `Brutal.Strings` | `Brutal.Strings/StringBuilder/StringBuilderPool.cs` |
| [`Unicode`](#unicode) | static class | `Brutal.Strings` | `Brutal.Strings/Unicode/Unicode.cs` |
| [`Utf<TChar>`](#utftchar) | static class | `Brutal.Strings` | `Brutal.Strings/Unicode/Utf.cs` |
| [`Utf16`](#utf16) | static class | `Brutal.Strings` | `Brutal.Strings/Unicode/Utf16.cs`, `Utf16.TryFormat.cs` |
| [`Utf16Formatter`](#utf16formatter) | static class | `Brutal.Strings` | `Brutal.Strings/Unicode/Utf16Formatter.cs` |
| [`Utf8`](#utf8) | static class | `Brutal.Strings` | `Brutal.Strings/Unicode/Utf8.cs`, `Utf8.TryFormat.cs` |
| [`Utf8.Path`](#utf8path-nested) | static class, nested in `Utf8` | `Brutal.Strings` | `Brutal.Strings/Utf8Path.cs` |
| [`ValueStringBuilder<TChar>`](#valuestringbuildertchar) | ref struct | `Brutal.Strings` | `Brutal.Strings/StringBuilder/ValueStringBuilder.cs` |
| `ValueStringBuilder<TChar>.Interpolator` | ref struct | `Brutal.Strings` | `Brutal.Strings/StringBuilder/ValueStringBuilder.Interpolation.cs` |
| [`SpanExtensions`](#spanextensions) | static class | `Brutal.Strings.Extensions` | `Brutal.Strings/SpanExtensions.cs` |

This is the complete public surface of `Brutal.Strings`. The library is hand-written, so it has no generated type index file and no enum appendix, and it declares no public enum. **Verified** (`Brutal.Strings/` contains no `Generated/` folder, no `*.gen.cs` file other than the stamped `ValueStringBuilder.Append.gen.cs`, and no `enum` declaration).

`GlobalUsings.cs` also aliases `StringBuilder8`, `StringBuilder16`, `ValueStringBuilder8` and `ValueStringBuilder16` to the two builder instantiations. These are `global using` aliases, not public types, and they do not reach a referencing assembly. **Verified** (`Brutal.Strings/GlobalUsings.cs`, the alias list).

## Related pages

- [core](../concepts/core.md)
- [collections](collections.md)

## Inferences

None.
