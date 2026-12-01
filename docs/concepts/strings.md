# Strings

**Subsystem:** `strings`
**Libraries:** `Brutal.Strings` (`Brutal.Strings`, `Brutal.Strings.Extensions`)
**Sample:** [`samples/Docs/DocsStrings.cs`](../../samples/Docs/DocsStrings.cs) pinned to `Ahwoo.Brutal.Strings@2026.10.2`

**Package differences:** Pinned `Ahwoo.Brutal.Strings@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Strings@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

> **Preview dependency:** `Brutal.Strings` requires `Microsoft.Extensions.ObjectPool >= 11.0.0-preview.5.26302.115`. Restore resolves to that preview. The dependency is used: `Brutal.Strings/StringBuilder/StringBuilderPool.cs`, `StringBuilderPool<TChar>` derives from `DefaultObjectPool<StringBuilder<TChar>>` and its policy implements `IPooledObjectPolicy<StringBuilder<TChar>>`. The dependents list covers only the 30 checked package entries and is updated each wave. Direct documented dependents: `Brutal.Logging`, `Brutal.NativeFileDialog`, `Brutal.NotCurses`, `Brutal.OpenAl`, `Brutal.RakNet`, `Brutal.RenderDoc`, `Brutal.ShaderC`, `Brutal.Slang`, `Brutal.Stb`. Transitive documented dependents: `Brutal.Glfw`, `Brutal.Gltf`, `Brutal.Localization`, `Brutal.Monitor.Host`, `Brutal.Texture`, `Brutal.Texture.Abstractions`. **Verified** (`docs/PACKAGES.md`, nuspec graph, 2026-10-27).

## Purpose

`Brutal.Strings` stores text as UTF-8 bytes and converts between UTF-8 and UTF-16, either into caller-provided spans or into a new `string`. **Verified** (`Brutal.Strings/String8/String8.cs`, `String8.Chars`, `Brutal.Strings/Unicode/Utf8.cs`, `Utf8.GetChars(String8View, Span<Char16>)`, `Utf8.GetBytes(String16View, Span<Char8>)`, `Utf8.GetString`).

Two immutable byte containers exist. `String8` owns a copied `byte[]` and hides a trailing null byte. `RefString8` is a `readonly ref struct` that refers to a null-terminated byte sequence owned by someone else. **Verified** (`String8.cs`, `String8(Char8[])` and `Length`, `Brutal.Strings/String8/RefString8.cs`, `RefString8` fields and constructors).

Two mutable builders share one append surface. `StringBuilder<TChar>` owns a growable array that always keeps one spare element for a null terminator. `ValueStringBuilder<TChar>` writes into a caller-provided `Span<TChar>` and never grows. Both accept `byte` for UTF-8 and `char` for UTF-16, and both expose a C# interpolated-string handler. **Verified** (`Brutal.Strings/StringBuilder/StringBuilder.cs`, `StringBuilder(int, int)` and `FreeSpan`, `Brutal.Strings/StringBuilder/ValueStringBuilder.cs`, `ValueStringBuilder(Span<TChar>)`, `StringBuilder.Interpolation.cs`, `StringBuilder<TChar>.Interpolator`).

The static helpers hold the conversion and inspection surface. `Utf8` forwards to `System.Text.Unicode.Utf8` and `System.Text.Encoding.UTF8` and adds `Ptr<T>` overloads, bool and char formatting, and a scratch-buffer decode. `Utf16` is the UTF-16 counterpart for null-terminated pointers, formatting and the bool and char extensions. `Utf<TChar>` dispatches to whichever of the two matches `TChar`. `Unicode` counts runes and graphemes. `Utf16Formatter` supplies `TryFormat` for `bool` into UTF-16 with the `G` and `l` formats. **Verified** (`Utf8.cs`, `Utf8.IsValid`, `Utf8.GetChars`, `Brutal.Strings/Unicode/Utf16.cs`, `Utf16.GetCharCount`, `Utf16.TryFormat.cs`, `Utf16.TryFormat`, `Brutal.Strings/Unicode/Utf.cs`, `Utf<TChar>.TryFormat`, `Brutal.Strings/Unicode/Unicode.cs`, `GetRuneCount`, `Brutal.Strings/Unicode/Utf16Formatter.cs`, `TryFormat`).

`Utf8.Path` is a nested static class that repeats part of `System.IO.Path` over UTF-8 bytes. Because it is nested, `Utf8.Path` does not collide with `System.IO.Path` in a file that imports both. **Verified** (`Brutal.Strings/Utf8Path.cs`, `Utf8.Path`, `samples/Docs/DocsStrings.cs` calls `Path.Join` and `Utf8.Path.Join` in the same file without qualification).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `String8` | `Brutal.Strings` | Immutable UTF-8 text in an owned, null-terminated `byte[]`. | **Verified** (`String8/String8.cs`, `String8`) |
| `RefString8` | `Brutal.Strings` | Borrowed null-terminated byte sequence, measured on demand. | **Verified** (`String8/RefString8.cs`, `RefString8`) |
| `RefString8Array` | `Brutal.Strings` | One allocation holding null-terminated strings, an offset table and space for a pointer table. | **Verified** (`RefString8Array.cs`, `RefString8Array`) |
| `RefString8Marshaller` | `Brutal.Strings` | Custom marshaller that converts `RefString8` to and from a raw pointer. | **Verified** (`String8/RefString8Marshaller.cs`, `RefString8Marshaller`) |
| `String8Extensions` | `Brutal.Strings` | Ordinal comparison, prefix and suffix tests, and search over any `IString8`. | **Verified** (`String8/String8Extensions.Comparison.cs`, `String8Extensions.Compare`, `String8Extensions.Searching.cs`, `IndexOf`) |
| `IString<TChar>` | `Brutal.Strings` | Read-only contract: `Chars`, `Length`, `IsEmpty`, indexer, `AsSpan`. | **Verified** (`IString.cs`, `IString<TChar>`) |
| `IString8` | `Brutal.Strings` | `IString<Char8>` plus `ToString16`. | **Verified** (`IString8.cs`, `IString8`) |
| `IString8Extensions` | `Brutal.Strings` | `CopyTo` over any `IString8`, including ref structs. | **Verified** (`IString8.cs`, `IString8Extensions.CopyTo`) |
| `StringBuilder<TChar>` | `Brutal.Strings` | Growable UTF-8 or UTF-16 builder with a null-terminated buffer and an interpolated-string handler. | **Verified** (`StringBuilder/StringBuilder.cs`, `StringBuilder<TChar>`) |
| `ValueStringBuilder<TChar>` | `Brutal.Strings` | Fixed-buffer builder over a borrowed span, with the same append surface. | **Verified** (`StringBuilder/ValueStringBuilder.cs`, `ValueStringBuilder<TChar>`) |
| `StringBuilderPool<TChar>` | `Brutal.Strings` | Pool of `StringBuilder<TChar>` that drops instances with more than 4 KiB of capacity. | **Verified** (`StringBuilder/StringBuilderPool.cs`, `StringBuilderPool<TChar>`, `StringBuilderPolicy.Return`) |
| `CharSpanExtensions` | `Brutal.Strings` | `ToStringBuilder` for a `Span<byte>` or `Span<char>`. | **Verified** (`ValueStringBuilder.cs`, `CharSpanExtensions`) |
| `Utf8` | `Brutal.Strings` | UTF-8 conversion, validation, formatting and null-terminated pointer helpers. | **Verified** (`Unicode/Utf8.cs`, `Utf8`, `Unicode/Utf8.TryFormat.cs`, `Utf8.TryFormat`) |
| `Utf8.Path` | `Brutal.Strings` (nested in `Utf8`) | Path inspection, joining and extension changes over UTF-8 bytes. | **Verified** (`Utf8Path.cs`, `Utf8.Path`) |
| `Utf16` | `Brutal.Strings` | UTF-16 counterpart: null-terminated pointers, `TryFormat`, bool and char extensions. | **Verified** (`Unicode/Utf16.cs`, `Utf16`, `Unicode/Utf16.TryFormat.cs`, `Utf16.TryFormat`) |
| `Utf<TChar>` | `Brutal.Strings` | Dispatches conversion, formatting and alignment to `Utf8` or `Utf16` for the current `TChar`. | **Verified** (`Unicode/Utf.cs`, `Utf<TChar>`) |
| `Unicode` | `Brutal.Strings` | Rune and grapheme counts for UTF-8, UTF-16 and generic spans. | **Verified** (`Unicode/Unicode.cs`, `Unicode`) |
| `Utf16Formatter` | `Brutal.Strings` | `TryFormat` for `bool` into UTF-16, with `G` and `l` formats. | **Verified** (`Unicode/Utf16Formatter.cs`, `Utf16Formatter.TryFormat`) |
| `SpanExtensions` | `Brutal.Strings.Extensions` | `ToString16` for `Span<byte>` and `ReadOnlySpan<byte>`. | **Verified** (`SpanExtensions.cs`, `SpanExtensions`) |

The source and the signatures in this page use the library's aliases: `Char8` is `byte`, `Char16` is `char`, `String8View` is `ReadOnlySpan<byte>`, `String16View` is `ReadOnlySpan<char>`, and `String16` is `string`. **Verified** (`Brutal.Strings/GlobalUsings.cs`, the alias list).

## Lifecycle

1. Choose storage. `new String8(...)` copies bytes. `String8.Move(byte[])` adopts a null-terminated array without copying and copies anything else. `RefString8` wraps memory you already hold. **Verified** (`String8.cs`, `String8(String8View)`, `Move(Char8[])`, `RefString8.cs`, `RefString8(String8View)`, `samples/Docs/DocsStrings.cs` printed `"Xi"` after mutating an adopted array and `"hi"` after mutating a copied one).
2. Build UTF-8 into a growable builder. `new StringBuilder<byte>()` starts at capacity 64, `Append` and the interpolated-string handler write through, and the buffer doubles when an append does not fit. **Verified** (`StringBuilder.cs`, constructor, `GrowBy`, `samples/Docs/DocsStrings.cs` printed `default capacity=64` and `growth: capacity=8` after appending eight bytes to a capacity-4 builder).
3. Or build into a borrowed buffer. `span.ToStringBuilder()` returns a `ValueStringBuilder<TChar>` over that span, with capacity `span.Length - 1`. A write that does not fit throws `ArgumentOutOfRangeException`. **Verified** (`ValueStringBuilder.cs`, constructor and `GetSpan`, `CharSpanExtensions.ToStringBuilder`, `samples/Docs/DocsStrings.cs` printed `VSB capacity=63` for a 64-byte buffer and caught the exception from `Append` on a four-byte buffer).
4. Read what was written. `WrittenSpan` returns the elements so far and is a borrow into the buffer. `Position` reports the cursor and can only be moved backwards. **Verified** (`StringBuilder.cs`, `WrittenSpan`, `Position`, `ValueStringBuilder.cs`, the same members, `samples/Docs/DocsStrings.cs` printed `appends: "x=42 n=7" Position=8` and caught the forward-move exception).
5. Convert or copy out. `ToString16()` decodes to a `string`, `Utf8.TryGetChars` and `Utf8.TryGetBytes` write into caller spans, and `Utf8.GetChars` and `Utf8.GetBytes` use a stack buffer and rent from `ArrayPool<T>` when it is too small. **Verified** (`SpanExtensions.cs`, `ToString16`, `Utf8.cs`, `TryGetChars`, `GetChars`, `Brutal.Collections/Span/ScratchSpan.cs`, the constructor that rents from `ArrayPool<T>`, `samples/Docs/DocsStrings.cs` printed `GetBytes with a 2-byte stack buffer: length=6`).
6. Release. `StringBuilder<TChar>` needs no release. `StringBuilderPool<TChar>.Return` clears the instance and keeps it, or drops it when its capacity exceeds 4 KiB. `RefString8Array.Dispose` returns its `SpanOwner<Char8>`, and a second call does nothing. **Verified** (`StringBuilderPool.cs`, `StringBuilderPolicy.Return`, `RefString8Array.cs`, `Dispose`, `samples/Docs/DocsStrings.cs` printed `reusedPosition=0 reusedCapacity=64` and `nextCapacity=64 sameInstance=False` for a dropped 4097-element builder).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| `core` | `Ptr<T>`, `ByteSize`, `ElementCount` and the `[Fixed]` attribute come from `Brutal.Core`. `Utf8` and `Utf16` take `Ptr<T>` for null-terminated buffers, `RefString8` takes `Ptr<Char8>`, `RefString8Array` sizes its allocation with `ByteSize` and `ElementCount`, and `Utf8.TryFormat` has fast paths for `Bool8` and `Bool32`. The [core](core.md) page documents those types; this page names them without restating them. | **Verified** (`Utf8.cs`, `GetByteCount(Ptr<Char8>)`, `RefString8.cs`, `RefString8([Fixed] Ptr<Char8>)`, `RefString8Array.cs`, primary constructor, `Utf8.TryFormat.cs`, `typeof(T) == typeof(Bool8)`) |
| [`collections`](collections.md) | `Utf8.GetChars` and `Utf8.GetBytes` return a `ScratchSpan<T>` that uses the caller's stack buffer or rents from `ArrayPool<T>`. `Unicode.GetGraphemeCount(String8View)` uses it for its 256-char stack buffer. See [`docs/concepts/collections.md`](collections.md) and [`docs/api/collections.md`](../api/collections.md). | **Verified** (`Utf8.cs`, `using Brutal.Collections.Experimental;` and `new ScratchSpan<Char16>(...)`) |
| `memory` | `GlobalUsings.cs` imports `Brutal.Memory`, but no hand-written file in the library uses a `Brutal.Memory` symbol. The dependency is a using directive only. | **Verified** (`Brutal.Strings/GlobalUsings.cs`, `global using Brutal.Memory;`, no `Mem.` or `PtrOwner` call in `Brutal.Strings/**`) |
| `CommunityToolkit.HighPerformance` | `RefString8Array` allocates through `SpanOwner<Char8>`, `String8.CompareTo` compares `Chars.AsBytes()`, and `RefString8Array` retypes its buffer with `Cast<Char8, int>`. | **Verified** (`RefString8Array.cs`, `_owner`, `Cast`, `String8.cs`, `CompareTo`) |
| `Microsoft.Extensions.ObjectPool` | `StringBuilderPool<TChar>` derives from `DefaultObjectPool<StringBuilder<TChar>>` and supplies an `IPooledObjectPolicy<StringBuilder<TChar>>`. `Get` and `Return` come from the base type, and `Return` returns `void`. | **Verified** (`StringBuilderPool.cs`, base type and `StringBuilderPolicy`) |
| `System.Text`, `System.Text.Unicode`, `System.Buffers.Text` | `Utf8` forwards to `System.Text.Encoding.UTF8` and `System.Text.Unicode.Utf8`, and `Utf16Formatter` mirrors `Utf8Formatter` for `bool`. | **Verified** (`Utf8.cs`, `SystemUtf8.` calls and `Encoding.UTF8.` calls, `Utf16Formatter.cs`, `Utf8Formatter.TryFormat` in the documentation comment and the `StandardFormat` parameter) |
| `interop` marshalling | `RefString8` carries `[NativeMarshalling(typeof(RefString8Marshaller))]`, and `RefString8Marshaller` registers itself for `ManagedToUnmanagedIn` and `UnmanagedToManagedIn`. | **Verified** (`RefString8.cs`, attribute, `RefString8Marshaller.cs`, both `[CustomMarshaller]` attributes) |

No other BRUTAL library is referenced. **Verified** (the `using` directives across `Brutal.Strings/` name only `Brutal.Attributes`, `Brutal.Collections.Experimental`, `Brutal.Enums`, `Brutal.Extensions`, `Brutal.Memory`, `Brutal.Pointers`, `Brutal.Pointers.Extensions` and `Brutal.Strings.Extensions`).

## Related pages

- [core](../concepts/core.md)
- [`docs/concepts/memory.md`](memory.md) — allocation, `PtrOwner<T>` and the pointer types this library consumes.
- [`docs/api/memory.md`](../api/memory.md) — `Mem` and `PtrOwner<T>` members.
- [`docs/concepts/collections.md`](collections.md) — `ScratchSpan<T>` and the span types the conversion methods return.
- [`docs/api/collections.md`](../api/collections.md) — `ScratchSpan<T>` members.

## Constraints and gotchas

- `String8.Length` counts bytes, and the range and index operators address bytes. Index 1 of `"héllo"` is `0xC3`, the first byte of `é`. **Verified** (`String8.cs`, `Chars` and `this[int]`, `samples/Docs/DocsStrings.cs` printed `[1]=0xC3` and `Length=6`).
- `String8.Length` is `_bytes.Length - 1`, so the backing array always ends in a null byte. `fixed (byte* p = string8)` exposes it at `p[Length]`. **Verified** (`String8.cs`, `Length`, `GetPinnableReference`, `samples/Docs/DocsStrings.cs` printed `p[Length]=0x00`).
- `String8.Slice`, the range indexer and `Clone` allocate a new `String8`, and `String8` is a class, so every slice is a heap object. **Verified** (`String8.cs`, `Slice` calls `new String8(Chars[...])` and `Clone` calls `new String8(AsSpan())`).
- `String8.CompareTo` compares raw bytes, so `"héllo"` sorts after `"hzllo"` because `0xC3` is greater than `0x7A`. **Verified** (`String8.cs`, `CompareTo` calls `SequenceCompareTo`, `samples/Docs/DocsStrings.cs` printed `CompareTo(other)=73`).
- `String8Extensions.Compare` returns `-1` whenever the left string is empty, including empty against empty. **Verified** (`String8Extensions.Comparison.cs`, `Compare` returns `-1` for `strA.IsEmpty`, `samples/Docs/DocsStrings.cs` printed `empty->empty=-1`).
- `String8Extensions.LastIndexOf(Char8, int)` does not search backwards. It slices `[startIndex, startIndex + 1)` and adds `startIndex` to the result, so `"héllo".LastIndexOf('l', 2)` returns 4 where the BCL returns 2. **Verified** (`String8Extensions.Searching.cs`, `LastIndexOf(Char8, int)` passes `startIndex + 1` as the count into `LastIndexOf(Char8, int, int)`, which slices at `startIndex`, `samples/Docs/DocsStrings.cs` printed `LastIndexOf('l', 2)=4 BCL LastIndexOf('l', 2)=2`).
- `String8Extensions.LastIndexOf(Char8, int, int)` and the `String8View` overload with a count slice at `startIndex` with `count` forward elements. The `String8View` overload with a start index rewrites it to `0` and `startIndex + 1`, so it searches a prefix. **Verified** (`String8Extensions.Searching.cs`, both overloads).
- `RefString8` keeps only a reference to the first byte, so the referenced memory must outlive the value, and `Chars` walks forward until it finds a null byte. A span that is not null-terminated makes `Chars`, `Length` and the indexers read past its end. **Verified** (`RefString8.cs`, constructor stores `MemoryMarshal.GetReference(cString)` and `Chars` calls `Utf8.GetNullTerminatedSpan`).
- `RefString8` reads the source bytes live. A mutation of the source buffer after construction changes `Chars` and `ToString16`, while the same bytes copied into a `String8` stay fixed. **Verified** (`RefString8.cs`, the stored `ref Char8`, `samples/Docs/DocsStrings.cs` printed `after mutating the source: RefString8="Xk" String8 copy="ok"`).
- `RefString8.IsEmpty` is true when the stored reference is null or the first byte is zero. `RefString8.Empty` is a null reference rather than a pointer to a zero byte. **Verified** (`RefString8.cs`, `Empty` and `IsEmpty`, `samples/Docs/DocsStrings.cs` printed `RefString8.Empty is empty`).
- `RefString8Marshaller.ConvertToUnmanaged` returns the address of the first byte and transfers no ownership. The marshaller has no `Free` method. **Verified** (`RefString8Marshaller.cs`, `ConvertToUnmanaged`, `ConvertToManaged`, `GetPinnableReference`, `samples/Docs/DocsStrings.cs` printed `ConvertToUnmanaged returns the address of the first byte`).
- `RefString8Array.AppendString` writes at `NumBytes + sizeof(nint) * Count`, which is the start of the offset table that the constructors fill. A later `CommitFixedRegion` overwrites the appended bytes with offsets. **Verified** (`RefString8Array.cs`, `AppendString` and `CommitFixedRegion` write the same region, `samples/Docs/DocsStrings.cs` printed `bytes at NumBytes: [2, a, b]` for the appended `"ab"`).
- `RefString8Array.AppendString` throws `InvalidOperationException` when `Count` equals `Length`, and the message is `Array is full`. **Verified** (`RefString8Array.cs`, `AppendString`, `samples/Docs/DocsStrings.cs` printed `AppendString full message: Array is full`).
- `RefString8Array.CommitFixedRegion` checks its pointer argument with `Debug.Assert` only, so a release build does not verify that the pointer is the buffer start. It writes `Length` pointers and returns the address of the pointer table. **Verified** (`RefString8Array.cs`, `CommitFixedRegion`, `samples/Docs/DocsStrings.cs` decoded `[one] [two] [three]` from the returned table).
- `StringBuilder<TChar>` stores `capacity + 1` elements and reports `Capacity` as one less, so the null terminator is invisible to callers. The default capacity is 64 and the default `MaxCapacity` is `0x7FFFFFC7 - 1` (2147483590). **Verified** (`StringBuilder.cs`, constructor, `Capacity`, `ArrayMaxUsableLength`, `samples/Docs/DocsStrings.cs` printed `default capacity=64 MaxCapacity=2147483590`).
- `StringBuilder<TChar>.WrittenSpan` and `ValueStringBuilder<TChar>.WrittenSpan` are borrows. Any append, `Clear`, `Advance` or `Position` write invalidates them, and neither builder has a way to signal that. **Verified** (`StringBuilder.cs`, the `WrittenSpan` remark and `MoveTo`, `ValueStringBuilder.cs`, same members).
- Rewinding `Position` writes a null over the old content at the new cursor, and `Advance` then exposes that null plus any stale bytes. `rewind` with `"abc"`, `Position = 1`, `Advance(2)` yields bytes `61 00 63`. **Verified** (`StringBuilder.cs`, `MoveTo` and `Advance`, `samples/Docs/DocsStrings.cs` printed `hex=610063`).
- `Position` and `Length` reject a forward move with `ArgumentOutOfRangeException`. `Advance` throws the same type for a count below zero or beyond `FreeSpan.Length`. **Verified** (`StringBuilder.cs`, `Position` setter, `Advance`, `samples/Docs/DocsStrings.cs` caught the throw).
- `Append` grows until the content fits and throws `ArgumentOutOfRangeException` when the required capacity would exceed `MaxCapacity`. `TryAppend` never grows, so it returns `false` as soon as the free space is too small and leaves the content unchanged. **Verified** (`StringBuilder.cs`, `GrowBy`, `Append<T>`, `TryAppend<T>`, `StringBuilder.Append.cs`, the same members, `samples/Docs/DocsStrings.cs` printed `TryAppend into a full builder=False content="abc"`).
- `StringBuilder<TChar>(int capacity, int maxCapacity)` throws `ArgumentOutOfRangeException` for a capacity of zero or less, and `ArgumentException` when `maxCapacity` is below `capacity` or above `Array.MaxLength - 1`. **Verified** (`StringBuilder.cs`, constructor, `samples/Docs/DocsStrings.cs` caught both).
- `ValueStringBuilder<TChar>(Span<TChar>)` throws `ArgumentException` for an empty buffer. Its `Append` throws `ArgumentOutOfRangeException` instead of growing, and its `TryAppend` returns `false`. **Verified** (`ValueStringBuilder.cs`, constructor and `GetSpan`, `samples/Docs/DocsStrings.cs` caught the throw).
- `Utf<TChar>` rejects any `TChar` other than `byte` and `char` from its static constructor, so the failure surfaces as `TypeInitializationException` with a `NotSupportedException` inside. **Verified** (`Utf.cs`, static constructor, `samples/Docs/DocsStrings.cs` caught `TypeInitializationException` for `Utf<int>`).
- `Utf<TChar>` accepts the `IBinaryInteger<TChar>` constraint and the two builders copy that constraint, so `StringBuilder<int>` constructs and then fails on the first append that reaches `Utf<int>`. **Verified** (`StringBuilder.cs`, type constraint, `StringBuilder.Append.cs`, `Append<T>` calls `Utf<TChar>.TryFormat`, `Utf.cs`, static constructor).
- `Utf<TChar>.TryAlign` aligns by graphemes but returns element counts, so a non-ASCII value can need more elements than the alignment value. A caller that pre-sized the buffer must grow and retry when it returns `false`. **Verified** (`Utf.cs`, `TryAlign` remarks and body, which adds `elementsWritten - GetGraphemeCount`).
- `Utf8.TryGetBytes` and `Utf8.TryGetChars` return `false` and set the written count to 0 on failure, so no partial length is available. **Verified** (`Utf8.cs`, `TryGetBytes`, `TryGetChars`, `samples/Docs/DocsStrings.cs` printed `TryGetBytes into 2 bytes: ok=False written=0`).
- `Utf16Formatter.TryFormat(bool, ...)` accepts the default format and `G` for `True` and `False`, `l` for `true` and `false`, throws `FormatException` for any other symbol, and returns `false` with a count of 0 when the destination is too small. **Verified** (`Utf16Formatter.cs`, `TryFormat`, `samples/Docs/DocsStrings.cs` printed `text=False`, `text=false` and `Utf16Formatter bad format message: BadFormatSpecifier`).
- `Boolean` has a public `TryFormat(Span<char>, out int)`, so the two-argument UTF-16 call binds to the BCL member and the `Utf16` bool extension applies only when the call supplies a format argument. `bool` has no `Span<byte>` counterpart and `char` has no public `TryFormat`, so the `Utf8` bool extension and both char extensions apply at either arity. **Verified** (`Utf8.TryFormat.cs` and `Utf16.TryFormat.cs`, the `this bool` and `this char` signatures, `System.Boolean.TryFormat(Span<Char16>, out int)` in the runtime, `samples/Docs/DocsStrings.cs` calls `true.TryFormat(chars, out written, "l")` for UTF-16 and `'é'.TryFormat(chars, out written)` for the char extension).
- `Unicode.GetGraphemeCount(String8View)` decodes into a 256-char stack buffer through `Utf8.GetChars`, so a longer string rents instead of overflowing the stack. **Verified** (`Unicode.cs`, `GetGraphemeCount` passes `stackalloc Char16[256]`).
- `Utf8.Path.GetDirectoryName`, `GetFileName` and `IsPathFullyQualified` decode the whole path into a `stackalloc char[GetCharCount(path)]` buffer with no length cap, so a path long enough to exhaust the stack will overflow it. **Verified** (`Utf8Path.cs`, the three members).
- `Utf8.Path.GetFileName`, `GetDirectoryName`, `GetExtension` and `GetFileNameWithoutExtension` return `String8View` slices of the input, while `ChangeExtension`, `Combine`, `Join` and `GetRelativePath` return a new `String8`. **Verified** (`Utf8Path.cs`, those signatures).
- A `Utf8.Path` inspection result aliases the input, so a mutation of the input bytes after the call shows in the returned view. Copy the view before the input buffer changes or goes away. **Verified** (`Utf8Path.cs`, the `String8View` return type, `samples/Docs/DocsStrings.cs` printed `GetFileName before="hero.png" after mutating the input="hero.pnX"`).
- `Utf8.Path.Combine` and `Utf8.Path.Join` encode the UTF-16 result of `System.IO.Path`, and `Combine` passes that array through `String8.Move`, which copies because `GetBytes` does not append a terminator. Each call therefore converts, allocates and copies. **Verified** (`Utf8Path.cs`, `Combine`, `Utf8.cs`, `GetBytes(string)`, `String8.cs`, `Move` null-terminator test).
- `Utf8.Path` results follow the host rules of `System.IO.Path`: `Join("assets/art", "hero.png")` produced `assets/art\hero.png` on Windows. **Verified** (`Utf8Path.cs`, `Path16.Join`, `samples/Docs/DocsStrings.cs` printed the BCL value next to the UTF-8 value and compared them).
- `String8Extensions` and `IString8Extensions` are generic over `IString8`, so an implementation defined outside the library calls them. **Verified** (`String8Extensions.Comparison.cs` and `String8Extensions.Searching.cs`, the `TString8 : IString8, allows ref struct` constraints, `samples/Docs/DocsStrings.cs` called `StartsWith`, `EndsWith`, `IndexOf` and `Compare` on a custom `IString8` struct and printed `custom IString8: ... IndexOf(t)=3 Compare=0`).
- The sample exercises the `ObjectPool` base directly through `StringBuilderPool<byte>.Shared.Get` and `.Return`. It observed `reusedSame=True`, `reusedPosition=0`, and a dropped 4097-element builder replaced by a 64-element builder. **Verified** (`samples/Docs/DocsStrings.cs`, `dotnet run`, `pool:` and `after returning a 4097-element builder:` lines).
- `StringBuilderPool<TChar>.Return` drops a builder whose capacity exceeds 4 KiB, so the next `Get` from an empty pool builds a new default builder and allocates instead of reusing memory. **Verified** (`StringBuilderPool.cs`, `StringBuilderPolicy.Return`, `samples/Docs/DocsStrings.cs` printed `empty pool after a dropped builder: allocated=136 capacity=64 sameInstance=False`).
- `StringBuilder<TChar>.ToString()` is marked `[Obsolete]` with the message "Allocates. Use WrittenSpan for zero-alloc, or WrittenSpan.ToString16() if you truly want a string." **Verified** (`StringBuilder.cs`, `ToString`).
- Neither builder synchronizes its members. Concurrent use of one instance is not safe, and `StringBuilderPool<TChar>` adds no lock of its own. **Verified** (`StringBuilder.cs`, `ValueStringBuilder.cs` and `StringBuilderPool.cs` contain no lock or interlocked call).

## Minimal example

```csharp
var loopBuilder = new StringBuilder<byte>(64);
var checksum = 0;
var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
for (var i = 0; i < 1000; i++)
{
    loopBuilder.Clear();
    loopBuilder.Append($"v={i}");
    checksum += loopBuilder.WrittenSpan.Length;
}
var allocatedAfter = GC.GetAllocatedBytesForCurrentThread();
```

The full sample also decodes with `Utf8.TryGetChars`, builds UTF-16 with `charSpan.ToStringBuilder()`, measures a `ValueStringBuilder<byte>` loop, wraps a null-terminated buffer in `RefString8`, commits `RefString8Array` pointers, and compares each `Utf8.Path` result against `System.IO.Path`: [`samples/Docs/DocsStrings.cs`](../../samples/Docs/DocsStrings.cs). **Verified** (run printed `StringBuilder<byte> loop: allocated=0 bytes`, `VSB loop: allocated=0 bytes` and `all strings checks passed`, built with `dotnet build samples/Docs/DocsStrings.cs`, ran with `dotnet run samples/Docs/DocsStrings.cs`, exit code 0).

## Inferences

None.
