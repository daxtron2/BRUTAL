# Brutal.Localization API

**Namespace:** `Brutal.Localization`, `Brutal.Localization.FixedBuffers`, `Brutal.Localization.ResX`
**Library:** `Brutal.Localization`
**Package version:** `2026.10.3` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Localization@2026.10.3`: none found.

**Verification scope:** both (source and `Ahwoo.Brutal.Localization@2026.10.3`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Hand-written types

### Namespace `Brutal.Localization`

#### `DefaultOptions`
```csharp
public static partial class DefaultOptions
{
    public static partial Regex ReplacementPattern();
    public static readonly ElementCount FormatInitialSpanLength;
}
```
- **Parameters:** none.
- **Returns:** `ReplacementPattern()` returns the generated `Regex` for `([{]_*\p{Lu}[\p{Lu}\p{Ll}_\d]*[}])` with `RegexOptions.IgnoreCase` and the `en-US` culture. `FormatInitialSpanLength` is 256.
- **Behavior:** the pattern matches a `{` followed by optional underscores, a letter, letters, digits, or underscores, then `}`. `IgnoreCase` makes `{name}` match as well as `{Name}`. The field is the default read by `LStringGlobalOptions`.
- **Threading or ordering:** the field is `readonly`. `Regex` instances are safe for concurrent matching.
- **Verified** (`Brutal.Localization/DefaultOptions.cs`, `ReplacementPattern` and `FormatInitialSpanLength`, `samples/Docs/DocsLocalization.cs`, printed `pattern="([{]_*\p{Lu}[\p{Lu}\p{Ll}_\d]*[}])" options=IgnoreCase` and `PASS DefaultOptions.FormatInitialSpanLength is 256`)

#### `LocalizedStrings`
```csharp
public class LocalizedStrings
{
    public delegate bool GetLocalizedStringDelegate(
        LString lString,
        [NotNullWhen(true)] out string? localizedTemplateString
    );

    public LocalizedStrings(Regex? replacementPattern = null);

    public GetLocalizedStringDelegate? LocalizedStringProvider { get; }
    public IReadOnlyDictionary<LStringId, LString> LStringInstances { get; }

    public void SetLocalizedStringProvider(GetLocalizedStringDelegate stringProvider);
    public void RemoveLocalizedStringProvider();

    public LString Create(string id, string templateString);
    public LString Create(LStringId id, string templateString);
    public LString GetOrCreate(LStringId id, string templateString);
    public LString GetOrCreate(string id, string templateString);

    public bool Remove(LStringId id);
    public void RemoveAll();
    public bool TryGet(LStringId id, [NotNullWhen(true)] out LString? localizedString);
}
```
- **Parameters:** the constructor takes an optional replacement pattern. A null pattern selects `DefaultOptions.ReplacementPattern()`. `SetLocalizedStringProvider` takes a delegate that receives an `LString` and returns true with a translation in `localizedTemplateString`, or false.
- **Returns:** `Create` and `GetOrCreate` return the stored `LString`. `TryGet` returns whether the id exists and sets the instance. `Remove` returns whether an entry was removed.
- **Behavior:** each instance owns a separate `Dictionary<LStringId, LString>`. `Create` constructs the `LString`, stores it under its id, and calls the provider when one is set. A false provider result logs `Missing string with id {id}` through `DefaultCategory.Log.Debug` and leaves the template active. `SetLocalizedStringProvider` applies the new provider to every stored instance and calls `RemoveLocalization` on an instance the provider rejects. `RemoveLocalizedStringProvider` clears the provider and restores every stored template. `GetOrCreate` locks, calls `TryGet`, then `Create` when the id is absent.
- **Threading or ordering:** `SetLocalizedStringProvider`, `RemoveLocalizedStringProvider`, `Create`, `GetOrCreate`, `Remove`, `RemoveAll`, and `TryGet` lock on a private `System.Threading.Lock`. `LocalizedStringProvider` and `LStringInstances` read without the lock. `LStringInstances` returns a live `ReadOnlyDictionary` wrapper, not a copy, so enumeration during a modification is unsafe.
- **Exceptions:** `SetLocalizedStringProvider(null)` throws `ArgumentNullException`. `Create` throws `ArgumentNullException` for a null template and `ArgumentException` for a duplicate id. A provider exception is not caught.
- **Verified** (`Brutal.Localization/LocalizedStrings.cs`, the constructors, `SetLocalizedStringProvider`, `Create`, `GetOrCreate`, and `LStringInstances`, `samples/Docs/DocsLocalization.cs`, printed the provider, duplicate, removal, and instance-count checks)

#### `LString`
```csharp
public partial class LString
{
    public LString(LStringId id, string templateString, Regex? replacementPattern = null);
    public LString(string id, string templateString, Regex? replacementPattern = null);

    public LStringId Id { get; }
    public string Template { get; }
    public string Localized { get; }
    public Regex ReplacementPattern { get; }

    public void Localize(string localizedString);
    public void RemoveLocalization();

    public string Format();
    public string Format<T0>(in T0 replacement1);
    public string Format<T0, T1>(in T0 replacement1, in T1 replacement2);
    public string Format<T0, T1, T2>(in T0 replacement1, in T1 replacement2, in T2 replacement3);
    // Arity 4 through 9 repeat this form with T3 through T8 and replacement4 through replacement9.
    public string Format<T0, T1, T2, T3, T4, T5, T6, T7, T8, T9>(
        in T0 replacement1, in T1 replacement2, in T2 replacement3, in T3 replacement4,
        in T4 replacement5, in T5 replacement6, in T6 replacement7, in T7 replacement8,
        in T8 replacement9, in T9 replacement10
    );

    public Span<char> Format<TWriter>(TWriter spanWriter)
        where TWriter : IFixedBufferWriter<char>, allows ref struct;
    public Span<char> Format<TWriter, T0>(TWriter spanWriter, in T0 replacement1)
        where TWriter : IFixedBufferWriter<char>, allows ref struct;
    public Span<char> Format<TWriter, T0, T1>(TWriter spanWriter, in T0 replacement1, in T1 replacement2)
        where TWriter : IFixedBufferWriter<char>, allows ref struct;
    public Span<char> Format<TWriter, T0, T1, T2>(
        TWriter spanWriter, in T0 replacement1, in T1 replacement2, in T2 replacement3
    ) where TWriter : IFixedBufferWriter<char>, allows ref struct;
    // Arity 4 through 9 add T3 through T8 and replacement4 through replacement9.
    public Span<char> Format<TWriter, T0, T1, T2, T3, T4, T5, T6, T7, T8, T9>(
        TWriter spanWriter, in T0 replacement1, in T1 replacement2, in T2 replacement3,
        in T3 replacement4, in T4 replacement5, in T5 replacement6, in T6 replacement7,
        in T7 replacement8, in T8 replacement9, in T9 replacement10
    ) where TWriter : IFixedBufferWriter<char>, allows ref struct;
}
```
- **Parameters:** the id is stored as given. The template is the unlocalized text. A null replacement pattern selects `DefaultOptions.ReplacementPattern()`. `Localize` takes the translated text. `Format` takes one value per template placeholder, in template order, and the writer forms take an `IFixedBufferWriter<char>` first.
- **Returns:** `Format()` returns the active text. The string overloads that take at least one value return a new string. The writer overloads return the slice of the writer's span that contains the result. `Localized` returns the active text. It starts as the template and becomes the rejected text after a failed `Localize`.
- **Behavior:** the constructor stores the template, sets the active text to the template, and records each placeholder match with its template range and preceding literal. `Localize` sets the active text and re-records ranges against the translation, matching each localized placeholder to its template range by exact text. `RemoveLocalization` localizes back to the template. `Format` validates the value count, appends each preceding literal, appends the value selected by `TemplateReplacementIndex`, appends the trailing literal, and returns. The writer forms request `LStringGlobalOptions.FormatInitialSpanLength` characters. When the writer supplies the requested length and the format attempt fails, the next request doubles. When the writer supplies less than the request, the method throws. A handler that reports it cannot fit at all also throws.
- **Threading or ordering:** `LString` has no synchronization. A failed `Localize` leaves the rejected text in `Localized` and replacement ranges partly updated. A later valid `Localize` rebuilds them. Values follow template order even when the translation reorders placeholders. A translation may repeat one placeholder in place of another, and both positions then use the first value.
- **Exceptions:** `Localize(null)` throws `ArgumentNullException`. `Localize` throws `ArgumentException` when a localized placeholder name is absent from the template or when the placeholder count differs. `Format` throws `ArgumentException` when the value count differs or the writer runs out of space. The direct constructor does not reject a null template and reaches `_localizedString.Length`.
- **Verified** (`Brutal.Localization/LString.cs`, the constructors, `Localize`, `Update`, and `BuildReplacements`, `Brutal.Localization/LString.Format.cs`, `ValidateReplacementCount`, `Brutal.Localization/LString.Format.gen.cs`, the `Format` overloads and `ThrowOutOfBufferException`, `samples/Docs/DocsLocalization.cs`, printed the format, reorder, rejection, and recovery checks)

#### `LStringGlobalOptions`
```csharp
public static class LStringGlobalOptions
{
    public static ElementCount FormatInitialSpanLength { get; set; }
}
```
- **Parameters:** none.
- **Returns:** the initial span length as an `ElementCount`, initialized to `DefaultOptions.FormatInitialSpanLength`.
- **Behavior:** the writer `Format` overloads read the property on each call and use it as the first requested span length. The string overloads that take at least one value use it as their initial `stackalloc char[...]` length. The property has no validation.
- **Threading or ordering:** it is mutable global state with no synchronization.
- **Verified** (`Brutal.Localization/LStringGlobalOptions.cs`, `FormatInitialSpanLength`, `Brutal.Localization/LString.Format.gen.cs`, `stackalloc char[LStringGlobalOptions.FormatInitialSpanLength]` and `spanLengthToRequest`, `samples/Docs/DocsLocalization.cs`, printed `PASS LStringGlobalOptions.FormatInitialSpanLength starts at 256`)

#### `LStringId`
```csharp
public readonly record struct LStringId
{
    public LStringId(ReadOnlySpan<char> id);
    public LStringId(string id);
    public static LStringId From(string id);
    public override string ToString();
}
```
- **Parameters:** a string or `ReadOnlySpan<char>` id.
- **Returns:** `From` and the constructors return an id. `ToString` returns the stored string.
- **Behavior:** the id is stored as a string. The record provides value equality, `==`, `!=`, and `GetHashCode` over that string, so equality is case-sensitive. A default `LStringId` has a null backing field, and its `ToString` returns null.
- **Threading or ordering:** immutable, so safe to copy across threads.
- **Exceptions:** `From(null)` throws `ArgumentException`. The string constructor throws `ArgumentException` for a null or empty string. The span constructor throws `ArgumentException` for an empty span.
- **Verified** (`Brutal.Localization/LStringId.cs`, the constructors, `From`, and `ToString`, `samples/Docs/DocsLocalization.cs`, printed `PASS LStringId equality is case-sensitive`, `PASS default(LStringId).ToString() returns null`, and `PASS LStringId.From("") throws ArgumentException`)

#### `LStrings`
```csharp
public static class LStrings
{
    public static LocalizedStrings.GetLocalizedStringDelegate? LocalizedStringProvider { get; }
    public static IReadOnlyDictionary<LStringId, LString> LStringInstances { get; }

    public static void SetLocalizedStringProvider(
        LocalizedStrings.GetLocalizedStringDelegate stringProvider
    );
    public static void RemoveLocalizedStringProvider();

    public static LString Create(string id, string templateString);
    public static LString Create(LStringId id, string templateString);
    public static LString GetOrCreate(LStringId id, string templateString);
    public static LString GetOrCreate(string id, string templateString);

    public static bool Remove(LStringId id);
    public static void RemoveAll();
    public static bool TryGet(LStringId id, [NotNullWhen(true)] out LString? localizedString);
}
```
- **Parameters:** the same as the matching `LocalizedStrings` members. The string-id overloads convert with `LStringId.From`.
- **Returns:** the same as the matching `LocalizedStrings` members.
- **Behavior:** every member forwards to one private static `LocalizedStrings` instance named `Shared`. That instance is constructed with `LStringsOptions.ReplacementPattern` when the `LStrings` type initializer runs. The forwarding methods carry `MethodImplOptions.AggressiveInlining`.
- **Threading or ordering:** the shared instance supplies the locking described on `LocalizedStrings`. Changing `LStringsOptions.ReplacementPattern` after the `LStrings` type initializer runs does not change `Shared`.
- **Exceptions:** the same as `LocalizedStrings`.
- **Verified** (`Brutal.Localization/LStrings.cs`, `Shared` and every forwarding member, `samples/Docs/DocsLocalization.cs`, printed the wrapper create, provider, removal, and lookup checks)

#### `LStringsOptions`
```csharp
public static class LStringsOptions
{
    public static Regex ReplacementPattern;
}
```
- **Parameters:** none.
- **Returns:** the field holds the pattern used for the `LStrings` shared instance.
- **Behavior:** the field is initialized to `DefaultOptions.ReplacementPattern()`. `LStrings` copies the field into its shared instance at type initialization. Assign a different `Regex` before the first `LStrings` access to change the shared pattern.
- **Threading or ordering:** a mutable public field with no synchronization. Assignment during use is not coordinated.
- **Verified** (`Brutal.Localization/LStringsOptions.cs`, `ReplacementPattern`, `Brutal.Localization/LStrings.cs`, `new(LStringsOptions.ReplacementPattern)`)

### Namespace `Brutal.Localization.FixedBuffers`

#### `IFixedBufferWriter<T>`
```csharp
public interface IFixedBufferWriter<T>
{
    void Advance(ElementCount count);
    Span<T> GetSpan(ElementCount lengthHint);
    bool TryGetSpan(ElementCount lengthHint, out Span<T> spanOut);
}
```
- **Parameters:** `Advance` takes the number of elements written. The span methods take a length hint, which may be a specific count, `LengthHint.NonZeroLengthHint`, or `LengthHint.MaxLengthHint`.
- **Returns:** `GetSpan` and `TryGetSpan` return a span of at least the requested length when the request succeeds. `TryGetSpan` returns false when it cannot satisfy a specific request and sets `spanOut` to the largest span it can return.
- **Behavior:** the interface describes storage that is not movable by the garbage collector, such as a `stackalloc` span or a pinned array. `Advance` moves the writer's position past the elements already written. `GetSpan` must never return an empty span, so an implementation with no storage left throws instead of returning an empty span. `TryGetSpan` returns false with the largest span it can supply, which may be empty, when it cannot satisfy a specific request.
- **Threading or ordering:** the interface specifies no synchronization.
- **Exceptions:** the interface declares none. Implementations throw.
- **Verified** (`Brutal.Localization/Buffers/IFixedBufferWriter.cs`, `IFixedBufferWriter<T>` and the three method signatures, `Brutal.Localization/Buffers/RingBufferWriter.cs`, `TryGetSpan`, `samples/Docs/DocsLocalization.cs`, printed `PASS a custom IFixedBufferWriter over stackalloc storage returns the full storage`, `PASS GetSpan throws rather than returning an empty span when no storage remains`, and `PASS TryGetSpan reports an exhausted writer without returning a non-empty span`).
- **Scope:** the sample implements the interface with its own non-wrapping writer over `stackalloc` storage and exercises the boundary after advancing to the capacity, so the non-empty `GetSpan` rule and the `TryGetSpan` fallback are observed for both implementations. GC-non-movability is a precondition on the storage and cannot be forced deterministically.

#### `LengthHint`
```csharp
public static class LengthHint
{
    public static readonly ElementCount MaxLengthHint;
    public static readonly ElementCount NonZeroLengthHint;
}
```
- **Parameters:** none.
- **Returns:** `MaxLengthHint` is `int.MinValue + 1`. `NonZeroLengthHint` is `int.MinValue`.
- **Behavior:** pass either value to `GetSpan` or `TryGetSpan`. `MaxLengthHint` requests the largest span the writer can return. `NonZeroLengthHint` requests any span of at least one element. Both are `ElementCount` fields, not `const` values.
- **Threading or ordering:** immutable values.
- **Exceptions:** none.
- **Verified** (`Brutal.Localization/Buffers/FixedMemoryWriterLengthHint.cs`, both fields, `samples/Docs/DocsLocalization.cs`, printed both sentinel checks)

#### `RingBufferWriter<T>`
```csharp
public ref struct RingBufferWriter<T> : IFixedBufferWriter<T>
{
    public RingBufferWriter(Span<T> span);

    public void Advance(ElementCount count);
    public Span<T> GetSpan(ElementCount lengthHint);
    public bool TryGetSpan(ElementCount lengthHint, out Span<T> spanOut);
}
```
- **Parameters:** the constructor takes the backing span. `Advance` takes the number of elements written. The span methods take a length hint.
- **Returns:** `GetSpan` and `TryGetSpan` return the remaining storage, or the full capacity after a wrap. `TryGetSpan` returns true for either sentinel, and true for a specific request only when the returned span meets it.
- **Behavior:** the writer starts at position zero. A request for more than the remaining storage resets the position to zero first. `LengthHint.NonZeroLengthHint` returns the remaining storage when it is non-empty and the full capacity otherwise. `LengthHint.MaxLengthHint` and a specific hint larger than the capacity both return the full capacity. A specific hint at or below the capacity returns the remaining storage, after a reset if needed. A default-constructed writer has capacity zero and throws on the span methods.
- **Threading or ordering:** a `ref struct` over a caller-supplied span. It cannot be boxed or captured by a lambda.
- **Exceptions:** the constructor throws `ArgumentException` for an empty span. `Advance` throws `ArgumentOutOfRangeException` for a negative count or a count beyond the remaining storage. `GetSpan(0)` throws `ArgumentOutOfRangeException`. `GetSpan` throws `ArgumentException` when the buffer cannot supply the request. Both span methods throw `InvalidOperationException` on a default instance with zero capacity. `TryGetSpan` throws `ArgumentOutOfRangeException` for a negative hint other than the two sentinels.
- **Verified** (`Brutal.Localization/Buffers/RingBufferWriter.cs`, the constructor, `Advance`, `GetSpan`, `TryGetSpan`, and `ThrowIfNoCapacity`, `samples/Docs/DocsLocalization.cs`, printed the wrap, hint, advance, zero-hint, and empty-span checks)

#### `TryWriteInterpolatedStringHandlerExtensions`
```csharp
public static class TryWriteInterpolatedStringHandlerExtensions
{
    extension(MemoryExtensions.TryWriteInterpolatedStringHandler handler)
    {
        public int ElementsWritten();
    }
}
```
- **Parameters:** the extension receiver is a `MemoryExtensions.TryWriteInterpolatedStringHandler`.
- **Returns:** the number of elements the handler has written.
- **Behavior:** the method calls `MemoryExtensions.TryWrite([], ref handler, out elementsWritten)` with an empty destination and returns the reported count. It asserts that the call succeeds.
- **Threading or ordering:** the handler is a `ref struct`, so the extension is used on one stack frame.
- **Exceptions:** none from the method itself. The debug assertion can fail.
- **Verified** (`Brutal.Localization/Buffers/TryWriteInterpolatedStringHandlerExtensions.cs`, `ElementsWritten`, `samples/Docs/DocsLocalization.cs`, printed `elementsWritten=3`)

### Namespace `Brutal.Localization.ResX`

#### `ResXBadRootTagException`
```csharp
public class ResXBadRootTagException : Exception
{
    public ResXBadRootTagException();
    public ResXBadRootTagException(string message);
    public ResXBadRootTagException(string message, Exception innerException);
}
```
- **Parameters:** an optional message and inner exception.
- **Returns:** not applicable.
- **Behavior:** thrown by `ResXFile.Parse` when the document element is not named `root`. The three-constructor shape matches `Exception`.
- **Threading or ordering:** none.
- **Exceptions:** none.
- **Verified** (`Brutal.Localization/Resources/ResX.NET/ResXBadRootTagException.cs`, the type, `Brutal.Localization/Resources/ResX.NET/ResXFile.cs`, `Parse`, `samples/Docs/DocsLocalization.cs`, printed `PASS ResXFile.Parse rejects a non-root document element`)

#### `ResXConvert`
```csharp
public static class ResXConvert
{
    public static string ToJson(ResXFile resx, bool unsafeEncoder = true, bool prettify = false);
    public static Task<string> ToJsonAsync(ResXFile resx, bool unsafeEncoder = true, bool prettify = false);
    public static string ToMarkdown(ResXFile resx);
    public static string ToCSharp(ResXFile resx);
}
```
- **Parameters:** a `ResXFile`. `unsafeEncoder` selects `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` when true and `JavaScriptEncoder.Default` when false. `prettify` indents the JSON.
- **Returns:** the converted text. `ToJsonAsync` returns a task of the JSON text.
- **Behavior:** `ToJson` writes a JSON array with one object per data entry and the fields `name`, `value`, and `comment`. A null comment is written as JSON null. `prettify` reparses the JSON with `JsonDocument` and serializes it with indentation. `ToJsonAsync` repeats the same writes with `FlushAsync`. `ToMarkdown` emits a heading and one `### name` section per entry with value and comment. `ToCSharp` emits `internal class Class1` and one `public string Name = "value";` field per entry, with whitespace, punctuation, and control characters removed from the name except underscores.
- **Threading or ordering:** static methods with no shared mutable state. The static `JsonSerializerOptions` and `JsonWriterOptions` are initialized once.
- **Exceptions:** `ToJson` and `ToJsonAsync` throw `InvalidOperationException` when `prettify` is true and reflection-based JSON serialization is disabled. `ToCSharp` can throw from its name capitalization when a name is null or empty.
- **Verified** (`Brutal.Localization/Resources/ResX.NET/ResXConvert.cs`, all four methods, `samples/Docs/DocsLocalization.cs`, printed the compact JSON, Markdown, C# field, and reflection-disabled checks, plus `PASS ToJsonAsync returns the same JSON as ToJson`, `PASS ToJsonAsync writes a null comment as JSON null`, and `PASS ToJsonAsync(unsafeEncoder: false) escapes non-ASCII text`). `ToJsonAsync` is called by the sample and returns the same text as `ToJson`, including the null comment and the encoder choice; `prettify: true` throws there too.

#### `ResXData`
```csharp
public record ResXData(string Name, string Value, string? Comment);
```
- **Parameters:** the entry name, value, and optional comment.
- **Returns:** not applicable.
- **Behavior:** a positional record for one `<data>` element. Record equality compares all three members. `Comment` is null when the element has no `<comment>` child.
- **Threading or ordering:** immutable init-only properties.
- **Exceptions:** none.
- **Verified** (`Brutal.Localization/Resources/ResX.NET/ResXData.cs`, `ResXData`, `samples/Docs/DocsLocalization.cs`, printed `PASS ResXData equality compares all members`)

#### `ResXFile`
```csharp
public sealed partial class ResXFile
{
    public const string RootHeader;

    public Dictionary<string, ResXData> DataDictionary { get; private set; }

    public ResXFile(IEnumerable<ResXData> dataList);
    public ResXFile(Dictionary<string, ResXData> dataList);
    public ResXFile();

    public string Build();
    public static Dictionary<string, ResXData> Parse(string rawText);
}
```
- **Parameters:** the constructors take an optional sequence or dictionary of entries. `Parse` takes the full ResX text.
- **Returns:** `Build` returns the ResX document text. `Parse` returns a dictionary keyed by the `name` attribute.
- **Behavior:** `Build` writes an XML declaration, `<root>`, the `RootHeader` text prefixed with two spaces as one block, one `<data name="..." xml:space="preserve">` element per entry with `<value>` and optional `<comment>`, then `</root>`. `Build` splits `RootHeader` on `\r\n` before prefixing each piece. `RootHeader` is a verbatim literal that ends its lines with LF, so the split yields the whole header as one piece: only its first line is prefixed and the remaining header lines keep their original indentation. `Parse` loads the text with `XDocument.Parse`, requires a document element named `root` under `StringComparison.CurrentCultureIgnoreCase`, and reads only direct child elements named `data`. It requires a `name` attribute and the first descendant `value` element, and it copies the first descendant `comment` when present. Non-`data` children are skipped. Line endings in the parsed text do not affect the rebuilt document.
- **Threading or ordering:** `Build` writes entries in the order returned by `DataDictionary.Values`. The type provides no synchronization.
- **Exceptions:** `Parse` throws `XmlException` for malformed XML or a missing document element, `ResXBadRootTagException` for a different root name, `ResXNoAttributeException` for a missing `name` attribute, and `ResXNoValueException` for a missing `value` element. A duplicate name reaches `Dictionary.Add` and throws `ArgumentException`.
- **Verified** (`Brutal.Localization/Resources/ResX.NET/ResXFile.cs`, `Build` and `Parse`, `Brutal.Localization/Resources/ResX.NET/ResXFile.RootHeader.cs`, `RootHeader`, `samples/Docs/DocsLocalization.cs`, printed the parse and three rejection checks and the `RootHeader` line-ending checks, including `PASS Build after parsing CRLF input still writes the LF RootHeader lines`).
- **Scope:** the LF claim is observed against the constant compiled into `Ahwoo.Brutal.Localization@2026.10.3` and against this checkout. The source comment says `.gitattributes` enforces LF with `*.cs text eol=lf`, but this checkout's `.gitattributes` is `* -text`, so the ending is not enforced by git. Changing the checkout's line endings would change the compiled constant and the indentation of the written header.

#### `ResXNoAttributeException`
```csharp
public class ResXNoAttributeException : Exception
{
    public ResXNoAttributeException();
    public ResXNoAttributeException(string? message);
    public ResXNoAttributeException(string? message, Exception? innerException);
}
```
- **Parameters:** an optional message and inner exception.
- **Returns:** not applicable.
- **Behavior:** thrown by `ResXFile.Parse` when a `data` element has no `name` attribute.
- **Threading or ordering:** none.
- **Exceptions:** none.
- **Verified** (`Brutal.Localization/Resources/ResX.NET/ResXNoAttributeException.cs`, the type, `Brutal.Localization/Resources/ResX.NET/ResXFile.cs`, `Parse`, `samples/Docs/DocsLocalization.cs`, printed `PASS ResXFile.Parse rejects data without a name attribute`)

#### `ResXNoValueException`
```csharp
public class ResXNoValueException : Exception
{
    public ResXNoValueException();
    public ResXNoValueException(string? message);
    public ResXNoValueException(string? message, Exception? innerException);
}
```
- **Parameters:** an optional message and inner exception.
- **Returns:** not applicable.
- **Behavior:** thrown by `ResXFile.Parse` when a `data` element has no descendant `value` element.
- **Threading or ordering:** none.
- **Exceptions:** none.
- **Verified** (`Brutal.Localization/Resources/ResX.NET/ResXNoValueException.cs`, the type, `Brutal.Localization/Resources/ResX.NET/ResXFile.cs`, `Parse`, `samples/Docs/DocsLocalization.cs`, printed `PASS ResXFile.Parse rejects data without a value element`)

#### `ResXReader`
```csharp
public class ResXReader : IResourceReader
{
    public ResXReader(string filePath);
    public ResXReader(TextReader reader);

    public IReadOnlyDictionary<string, ResXData> Data { get; }

    public void Close();
    public IDictionaryEnumerator GetEnumerator();
    public void Dispose();
}
```
- **Parameters:** a file path or an open `TextReader`.
- **Returns:** `Data` returns the loaded dictionary. `GetEnumerator` returns a dictionary enumerator whose keys are names and whose values are `ResXData`.
- **Behavior:** the constructor stores a `StreamReader` or the supplied reader without parsing. `Data` and `GetEnumerator` call `EnsureLoaded`, which reads the remaining text and calls `ResXFile.Parse` once. `Close` closes the underlying reader and marks the instance closed. `Dispose` calls `Close` and suppresses finalization.
- **Threading or ordering:** no synchronization. The first `Data` or `GetEnumerator` call performs the parse, and later calls reuse the dictionary.
- **Exceptions:** `Data` and `GetEnumerator` throw `InvalidOperationException` after `Close`. The first load can surface the `ResXFile.Parse` exceptions. The path constructor can surface the `StreamReader` file exceptions.
- **Verified** (`Brutal.Localization/Resources/ResXReader.cs`, the constructors, `Data`, `EnsureLoaded`, `Close`, and `GetEnumerator`, `samples/Docs/DocsLocalization.cs`, printed the round-trip and closed-reader checks)

#### `ResXWriter`
```csharp
public class ResXWriter : IDisposable
{
    public ResXWriter(string filePath);
    public ResXWriter(TextWriter writer);

    public void AddString(string name, string value, string? comment = null);

    public void Close();
    public void Dispose();
}
```
- **Parameters:** a file path or a `TextWriter`. `AddString` takes a name, value, and optional comment.
- **Returns:** not applicable.
- **Behavior:** the path constructor creates a `StreamWriter` immediately, which creates or truncates the file. `AddString` adds a `ResXData` to an internal `ResXFile` dictionary. `Close` builds the full document, writes it, flushes, and closes the underlying writer. A second `Close` returns without writing. `Dispose` calls `Close` and then disposes the writer.
- **Threading or ordering:** no synchronization. Entries are written in dictionary order at `Close`, not when `AddString` is called.
- **Exceptions:** `AddString` throws `ArgumentException` for a duplicate name. The path constructor can surface `StreamWriter` file exceptions.
- **Verified** (`Brutal.Localization/Resources/ResXWriter.cs`, the constructors, `AddString`, `Close`, and `Dispose`, `samples/Docs/DocsLocalization.cs`, printed the duplicate-name and round-trip checks)

## Generated bindings

Generator: `T4 generator`. Native source: none.

`Brutal.Localization/LString.Format.gen.cs` starts with the header "This file is generated by the T4 generator. See LString.Format.gen.tt", so the file is documented as generated. **Verified** (`Brutal.Localization/LString.Format.gen.cs`, the file header). The header names the template `LString.Format.gen.tt`, which is absent from this checkout, so regenerating the file is **Unverified**.

The generated file contains the 11 string `Format` overloads for 0 through 10 replacement values, the 11 matching `IFixedBufferWriter<char>` overloads, the private `FormatReplacement1` through `FormatReplacement10` and `TryFormatReplacement1` through `TryFormatReplacement10` dispatch helpers, `ThrowOutOfBufferException`, and `MaxReplacementCount = 10`. The hand-written `LString.cs` and `LString.Format.cs` supply construction, replacement parsing and validation, the per-argument append helpers, and `ValidateReplacementCount`. **Verified** (`Brutal.Localization/LString.Format.gen.cs`, the `Format` methods, the dispatch helpers, and `MaxReplacementCount`, `Brutal.Localization/LString.cs`, `BuildReplacements`, `Brutal.Localization/LString.Format.cs`, `FormatReplacement`, `TryFormatReplacement`, and `ValidateReplacementCount`).

## Skipped public types

| Type | Reason |
| --- | --- |
| None | All 19 top-level public types in the three namespaces are documented above. The nested `LocalizedStrings.GetLocalizedStringDelegate` is documented with `LocalizedStrings`. **Verified** (the type index below, `Ahwoo.Brutal.Localization` 2026.10.3, `Brutal.Localization.dll`, public `TypeDefinitions`). |

## Full type index

| Type | Namespace | Kind | File | Status |
| --- | --- | --- | --- | --- |
| `DefaultOptions` | `Brutal.Localization` | static partial class | `Brutal.Localization/DefaultOptions.cs` | Documented |
| `LocalizedStrings` | `Brutal.Localization` | class | `Brutal.Localization/LocalizedStrings.cs` | Documented |
| `LocalizedStrings.GetLocalizedStringDelegate` | `Brutal.Localization` | nested delegate | `Brutal.Localization/LocalizedStrings.cs` | Documented |
| `LString` | `Brutal.Localization` | partial class | `Brutal.Localization/LString.cs`, `LString.Format.cs`, and generated `LString.Format.gen.cs` | Documented |
| `LStringGlobalOptions` | `Brutal.Localization` | static class | `Brutal.Localization/LStringGlobalOptions.cs` | Documented |
| `LStringId` | `Brutal.Localization` | readonly record struct | `Brutal.Localization/LStringId.cs` | Documented |
| `LStrings` | `Brutal.Localization` | static class | `Brutal.Localization/LStrings.cs` | Documented |
| `LStringsOptions` | `Brutal.Localization` | static class | `Brutal.Localization/LStringsOptions.cs` | Documented |
| `IFixedBufferWriter<T>` | `Brutal.Localization.FixedBuffers` | interface | `Brutal.Localization/Buffers/IFixedBufferWriter.cs` | Documented |
| `LengthHint` | `Brutal.Localization.FixedBuffers` | static class | `Brutal.Localization/Buffers/FixedMemoryWriterLengthHint.cs` | Documented |
| `RingBufferWriter<T>` | `Brutal.Localization.FixedBuffers` | ref struct | `Brutal.Localization/Buffers/RingBufferWriter.cs` | Documented |
| `TryWriteInterpolatedStringHandlerExtensions` | `Brutal.Localization.FixedBuffers` | static class | `Brutal.Localization/Buffers/TryWriteInterpolatedStringHandlerExtensions.cs` | Documented |
| `ResXBadRootTagException` | `Brutal.Localization.ResX` | class | `Brutal.Localization/Resources/ResX.NET/ResXBadRootTagException.cs` | Documented |
| `ResXConvert` | `Brutal.Localization.ResX` | static class | `Brutal.Localization/Resources/ResX.NET/ResXConvert.cs` | Documented |
| `ResXData` | `Brutal.Localization.ResX` | record | `Brutal.Localization/Resources/ResX.NET/ResXData.cs` | Documented |
| `ResXFile` | `Brutal.Localization.ResX` | sealed partial class | `Brutal.Localization/Resources/ResX.NET/ResXFile.cs` | Documented |
| `ResXNoAttributeException` | `Brutal.Localization.ResX` | class | `Brutal.Localization/Resources/ResX.NET/ResXNoAttributeException.cs` | Documented |
| `ResXNoValueException` | `Brutal.Localization.ResX` | class | `Brutal.Localization/Resources/ResX.NET/ResXNoValueException.cs` | Documented |
| `ResXReader` | `Brutal.Localization.ResX` | class | `Brutal.Localization/Resources/ResXReader.cs` | Documented |
| `ResXWriter` | `Brutal.Localization.ResX` | class | `Brutal.Localization/Resources/ResXWriter.cs` | Documented |

The package's `Brutal.Localization.dll` contains exactly these 19 top-level public types. **Verified** (`Ahwoo.Brutal.Localization` 2026.10.3, `Brutal.Localization.dll`, public `TypeDefinitions` read with `System.Reflection.Metadata`, the nested `LocalizedStrings.GetLocalizedStringDelegate` is a public nested type).

## Related pages

- [core](../concepts/core.md)

## Inferences

None.
