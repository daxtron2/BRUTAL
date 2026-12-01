# Brutal.ImGui API

**Namespace:** `Brutal`, `Brutal.ImGuiApi`, `Brutal.ImGuiApi.Abstractions`, `Brutal.ImGuiApi.Backends`, `Brutal.ImGuiApi.Extensions`, `Brutal.ImGuiApi.FreeType`, `Brutal.ImPlotApi`
**Library:** `Brutal.ImGui` and the five add-on packages
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.BRUTAL.ImGui@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.ImGui@2026.10.3`: raw package 444 types; comparison 428 package types and 428 checkout types, 0 checkout-only, 0 kind mismatches. The 16 package-only types are compiler-generated fixed buffers, listed in [`imgui.generated-types.md`](imgui.generated-types.md) and excluded from the comparison. Pinned `Ahwoo.BRUTAL.ImGui.Abstractions@2026.10.3`: 20/20, 0 checkout-only, 0 kind mismatches. Pinned `Ahwoo.BRUTAL.ImGui.Backends@2026.10.3`: 7/7. Pinned `Ahwoo.BRUTAL.ImGui.Extensions@2026.10.3`: 2/2. Pinned `Ahwoo.BRUTAL.ImGui.FreeType@2026.10.3`: 3/3. Pinned `Ahwoo.BRUTAL.ImPlot@2026.10.3`: 115/115. All comparisons were run with `docs/tools/compare_types.py` at version `2026.10.3`.

The checkout has no project files, so this page documents the six source trees. **Verified** (no `.sln` or `.csproj` in the repository root). `samples/Docs/DocsImGui.cs` pins `Ahwoo.BRUTAL.ImGui@2026.10.3`, `Ahwoo.BRUTAL.ImGui.Abstractions@2026.10.3`, and `Ahwoo.BRUTAL.ImPlot@2026.10.3`. Results quoted from running it are verified against those packages, not against this checkout.

## Hand-written types

### Namespace `Brutal`

#### `VariadicArgument`

```csharp
public readonly struct VariadicArgument
{
    public readonly TypeCode Type;
    public readonly long Value64;
    public readonly string? ValueString;

    public VariadicArgument(string? value);
    public static implicit operator VariadicArgument(Char16 value);   // Char16 is the global alias of char
    public static implicit operator VariadicArgument(int value);
    public static implicit operator VariadicArgument(uint value);
    public static implicit operator VariadicArgument(long value);
    public static implicit operator VariadicArgument(ulong value);
    public static implicit operator VariadicArgument(float value);
    public static implicit operator VariadicArgument(double value);
    public static implicit operator VariadicArgument(string? arg);
    public static VariadicArgument Convert(object o);

    public Char16 AsChar16 { get; }
    public int AsInt { get; }
    public uint AsUint { get; }
    public long AsLong { get; }
    public ulong AsUlong { get; }
    public float AsFloat { get; }
    public double AsDouble { get; }
    public string? AsString { get; }
    public int Size { get; }
    public string ValueToString { get; }
    public void CopyTo(ref long vaList, ref Span<byte> stringBuffer);
}
```

- **Parameters:** Each implicit conversion stores the value and a `TypeCode`. The `string` constructor stores the text separately.
- **Behavior:** `Size` is one 64-bit slot plus the UTF-8 byte count and terminator for a string. `CopyTo` writes the value or the string pointer into the slot and copies string bytes after it. `Convert` maps `Char16`, `int`, `uint`, `long`, `ulong`, `float`, `double`, and `string` and throws `ArgumentException` for any other type.
- **Exceptions:** `Convert` throws `ArgumentException`. `CopyTo` throws `ArgumentOutOfRangeException` for an unknown `TypeCode`.
- **Verified** (`Brutal.ImGui/Core/VaList.cs`, `VariadicArgument`, `CopyTo`, `Convert`, `Size`)

#### `VaList`

```csharp
public static class VaList
{
    public static int GetSize(ReadOnlySpan<VariadicArgument> args);
    public static Span<byte> Pack(Span<byte> buffer, ReadOnlySpan<VariadicArgument> args);
}
```

- **Parameters:** `args` is the argument list. `buffer` is a byte buffer sized by `GetSize`.
- **Returns:** `GetSize` returns the byte count. `Pack` returns the same buffer with an ABI-shaped `va_list` written into it.
- **Behavior:** The layout is an optional Amd64 System V header on Linux, then one 64-bit slot per argument, then null-terminated string bytes. On Linux the header sets `gp_offset` to 48, `fp_offset` to 304, a null `reg_save_area`, and the slot array as the overflow area.
- **Threading or ordering:** No state is shared; each call works on its own buffer.
- **Verified** (`Brutal.ImGui/Core/VaList.cs`, `GetSize`, `Pack`, `VaListHeader`, `Platform.IsLinux`; the sample measures 8 bytes for one `int` on Windows)

### Namespace `Brutal.ImGuiApi`

#### `ImGui`

Hand-written members of the abstract root class. Every other `ImGui` member is generated.

```csharp
public abstract partial class ImGui
{
    public static void Assert(bool condition, string? message = null);
    public static void Text(ImString text);
    public static void LoadIniSettingsFromMemory(ImString iniData);
    public static ImString SaveIniSettingsToMemory();

    public static bool Combo(ImString label, ref int currentItem, ReadOnlySpan<Ptr<byte>> items, int popupMaxHeightInItems = -1);
    public static bool Combo(ImString label, ref int currentItem, scoped RefString8Array items, int popupMaxHeightInItems = -1);
    public static bool Combo(ImString label, ref int currentItem, ComboGetter getter, nint userData, int itemsCount, int popupMaxHeightInItems = -1);

    public static bool ListBox(ImString label, ref int currentItem, ReadOnlySpan<Ptr<byte>> items, int heightInItems = -1);
    public static bool ListBox(ImString label, ref int currentItem, scoped RefString8Array items, int heightInItems = -1);
    public static bool ListBox(ImString label, ref int currentItem, ListBoxGetter getter, nint userData, int itemsCount, int heightInItems = -1);

    public static bool InputText(ImString label, ImInputString buffer, ImGuiInputTextFlags flags = default, ImGuiInputTextCallback? callback = null, nint userData = 0);
    public static bool InputTextMultiline(ImString label, ImInputString buffer, in float2 size = default, ImGuiInputTextFlags flags = default, ImGuiInputTextCallback? callback = null, nint userData = 0);
    public static bool InputTextWithHint(ImString label, ImString hint, ImInputString buffer, ImGuiInputTextFlags flags = default, ImGuiInputTextCallback? callback = null, nint userData = 0);

    public static void GetAllocatorFunctions(out ImGuiMemAllocFunc? pAllocFunc, out ImGuiMemFreeFunc? pFreeFunc, out nint pUserData);

    public static void PlotLines(ImString label, PlotLinesValuesGetter valuesGetter, nint data, int valuesCount, int valuesOffset = 0, ImString overlayText = default, float scaleMin = float.MaxValue, float scaleMax = float.MaxValue, float2? graphSize = default);
    public static void PlotHistogram(ImString label, PlotHistogramValuesGetter valuesGetter, nint data, int valuesCount, int valuesOffset = 0, ImString overlayText = default, float scaleMin = float.MaxValue, float scaleMax = float.MaxValue, float2? graphSize = default);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public unsafe delegate byte* ComboGetter(nint userData, int idx);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public unsafe delegate byte* ListBoxGetter(nint userData, int idx);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate float PlotLinesValuesGetter(nint data, int idx);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate float PlotHistogramValuesGetter(nint data, int idx);
}
```

- **Parameters:** `label` and text arguments are UTF-8 `ImString` values. The `Combo` and `ListBox` overloads take either a pointer array, a `RefString8Array`, or a getter with `userData` and an item count. The `InputText` family writes into an `ImInputString` buffer whose capacity is passed as the native buffer size.
- **Returns:** `Combo`, `ListBox`, and the `InputText` family return the native `bool` for a change or activation. The others return `void`, except `SaveIniSettingsToMemory`, which returns an `ImString` over the native buffer.
- **Behavior:** `Text` calls `PInvoke.TextUnformatted` with a single null-terminated pointer and no explicit end. The `InputText` family calls `buffer.EvaluateLength()` after a successful native call so `Length` matches the text ImGui wrote. The getter overloads call `Marshal.GetFunctionPointerForDelegate`, so the delegate must stay alive for the call. `GetAllocatorFunctions` converts non-zero pointers back into delegates.
- **Threading or ordering:** All widget members must run between `NewFrame` and `Render`, inside a matching `Begin`/`End` or window stack. `Assert` is the only member that is safe outside a frame.
- **Exceptions:** `ImGui.Assert` throws `ImException`. A null `buffer` throws `NullReferenceException` from the `buffer.Buffer` access. Native failures do not throw.
- **Verified** (`Brutal.ImGui/Manual/Functions/ImGui.cs`, all members; `Manual/Functions/ImGui.Text.cs`, `Text`; `Manual/ImAssert.cs`, `Assert`; the sample calls `Assert` and catches `ImException`)

`ImGui` is abstract, not static, so add-on packages can derive from it. `ImGuiCompatibilityEx : ImGui` does so. **Verified** (`Manual/Functions/ImGui.cs`, the class comment; `Brutal.ImGui.Extensions/Compatibility/ImGui.Compatibility.cs`).

#### `ImGui.Internal`

```csharp
public abstract partial class ImGui
{
    public abstract partial class Internal : Brutal.ImGuiApi.ImGui
    {
        public new abstract class PInvoke : Brutal.ImGuiApi.Internal.PInvoke;

        public static unsafe void TextFormatted(ImString fmt, params ReadOnlySpan<VariadicArgument> args);
    }
}
```

- **Parameters:** `fmt` is a printf-style format string; `args` are packed by `VaList`.
- **Returns:** `void`.
- **Behavior:** The nested class chain lets `ImGui.Internal.Foo()` resolve both the `imgui_internal.h` wrappers from `Brutal.ImGuiApi.Internal` and the nested `PInvoke` class. `TextFormatted` packs the arguments on the stack and calls `PInvoke.TextV`. It must run inside a frame.
- **Exceptions:** `VaList` packing throws for an unsupported argument type. A format mismatch is a native failure, not a managed exception.
- **Verified** (`Brutal.ImGui/Manual/ImGui.Internal.cs`, both declarations; `Manual/Functions/ImGui.Text.cs`, `TextFormatted`; the sample calls `TextFormatted` inside a frame)

#### `ImString`

```csharp
[InterpolatedStringHandler]
public ref partial struct ImString : IUtf8SpanFormattable, ISpanFormattable, INullable
{
    public class Storage(int capacity) : ArenaStringBuilder
    {
        public void Reset();
    }

    public static readonly Storage SharedStorage;

    public ImString(ReadOnlySpan<byte> value);
    public ImString(ReadOnlySpan<byte> value, bool copy);
    public ImString(ReadOnlySpan<char> value);
    public ImString(int literalLength, int formattedCount);
    public ImString(int literalLength, int formattedCount, ImString parent);

    public static implicit operator ImString(ReadOnlySpan<byte> value);
    public static implicit operator ImString(Span<byte> value);
    public static implicit operator ImString(ReadOnlySpan<char> value);
    public static implicit operator ImString(Span<char> value);
    public static implicit operator ImString(string value);
    public static implicit operator ImString(String8 value);
    public static implicit operator ImString(RefString8 value);
    public static implicit operator ImString(LString value);
    public static implicit operator ImString(Ptr<byte> value);
    public static implicit operator ReadOnlySpan<byte>(in ImString s);
    public static implicit operator string(in ImString s);

    public readonly ReadOnlySpan<byte> AsSpan();
    public ref readonly byte GetPinnableReference();
    public readonly Span<char> GetChars(Span<char> chars);

    public static ImString Null { get; }
    public static ImString Empty { get; }
    public readonly bool IsSet { get; }
    public readonly bool IsUnset { get; }
    public readonly bool IsNull();
    public readonly bool IsEmpty { get; }
    public readonly int Length { get; }

    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
    public bool TryFormat(Span<char> utf16Destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider);
    public override string ToString();

    public void AppendLiteral(scoped ReadOnlySpan<char> value);
    public void AppendFormatted<T>(T value, int alignment = 0, string? format = null);
    // plus AppendFormatted overloads for String8, String16, ReadOnlySpan<char>, ReadOnlySpan<byte>, and nested ImString

    public static bool CacheToString;
}
```

- **Parameters:** The span constructors either borrow the bytes or copy them into `SharedStorage` when `copy` is true or the source is a UTF-16 span. `String8` is copied because it is not fixed; `RefString8` is borrowed. A null `Ptr<byte>` produces an unset value.
- **Returns:** `AsSpan` returns the UTF-8 bytes. `GetChars` returns the UTF-16 prefix that fits the destination. `GetPinnableReference` supports `fixed` and P/Invoke.
- **Behavior:** `SharedStorage` is one 8 MiB arena for the whole process, and each interpolation chunk is appended there. `Null` is a zero-length span over a forced null byte and represents an explicitly null value, which keeps it distinct from an unset default argument. `Empty` is `""u8`, a null-terminated empty string. `IsNull()` is true for an unset span or `Null`; `IsUnset` is true only for the unset form, while `IsSet` is true for `Null` and for any set value.
- **Threading or ordering:** The arena is not synchronized, so `ImString` values must be created and reset on one thread. Reset once per frame with `ImString.SharedStorage.Reset()`.
- **Exceptions:** `TryFormat` returns a flag instead of throwing. A full arena throws `ArgumentOutOfRangeException` during `Append`. **Verified against the package** (`ArenaStringBuilder.cs`, `Append`; `StringBuilder<TChar>.GrowBy`; the sample asserts the exception type when an 8-byte arena is exhausted; see the concept page).
- **Verified** (`Brutal.ImGui/ImString/ImString.cs`, all members; `ImString.Interpolation.cs`; `ImString.ToString.cs`; the sample checks construction, null/empty/unset, UTF-16 conversion, and interpolation)

Two behaviors are easy to misuse. `TryFormat(Span<char>, ...)` returns `Utf8.ToUtf16(...) != OperationStatus.Done`, so it returns `false` when conversion succeeds. `ToString()` caches conversions in a static `Dictionary<int, string>` keyed by a 32-bit hash of the bytes, so a hash collision returns the first cached string. **Verified** (`ImString.cs`, the UTF-16 `TryFormat`; `ImString.ToString.cs`, `StringPool`; the sample asserts the inverted `false` result).

`ImString.Storage` is the arena type. It derives from `ArenaStringBuilder`, exposes `Reset`, which calls `Clear`, and is constructed with a byte capacity. **Verified** (`ImString.cs`, `Storage`).

#### `ImInputString`

```csharp
public class ImInputString : IUtf8SpanFormattable, ISpanFormattable
{
    public readonly byte[] Buffer;
    public int Capacity { get; }
    public int Length;

    public ImInputString(int capacity, ReadOnlySpan<byte> initialContent = default);
    public ImInputString(int capacity, ImString initialContent);

    public void SetValue(ReadOnlySpan<byte> content);
    public void SetValue(ReadOnlySpan<char> content);
    public void Clear();
    public void EvaluateLength();

    public bool IsEmpty { get; }
    public ref readonly byte GetPinnableReference();
    public ReadOnlySpan<byte> ValueSpan { get; }
    public ImString Value { get; }
    public ReadOnlySpan<byte> Value8 { set; }
    public ReadOnlySpan<char> Value16 { set; }
    public static implicit operator ImString(ImInputString input);
    public bool TryFormat(Span<byte> utf8Destination, out int bytesWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
    public bool TryFormat(Span<char> utf16Destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider);
    public override string ToString();
}

public static class ImInputStringExtensions
{
    public static bool IsNullOrEmpty(this ImInputString? @this);
}
```

- **Parameters:** `capacity` is the byte size of `Buffer`, including the null terminator. `initialContent` is copied and null-terminated.
- **Returns:** `ValueSpan` and `Value` expose the text without the terminator. `ToString` decodes it.
- **Behavior:** `SetValue` evaluates the UTF-8 length, validates it, copies, and writes the terminator. `SetValue(ReadOnlySpan<char>)` converts UTF-16 into `Buffer` first and then validates the byte length. `EvaluateLength` recomputes `Length` from the buffer, for use after ImGui writes into it. `GetPinnableReference` pins the array start for P/Invoke.
- **Threading or ordering:** No synchronization. One instance per widget is the intended use.
- **Exceptions:** `capacity < 1` throws `ArgumentOutOfRangeException`. Content whose length is not less than the capacity throws `Exception` with the message `Length must be less than Capacity to accommodate null-terminator.`.
- **Verified** (`Brutal.ImGui/ImString/ImInputString.cs`, all members; `ImString.Interpolation.cs` is not involved; the sample asserts the capacity and length rejections)

`Value8` and `Value16` are set-only properties that call `SetValue`; there are no getters for them. **Verified** (`ImInputString.cs`, those properties).

#### `ImVector<T>` and `ImVectorEnumerator<T>`

```csharp
[StructLayout(LayoutKind.Sequential)]
public struct ImVector<T> : IList<T> where T : unmanaged
{
    public int Count { get; set; }
    public int Capacity { get; }
    public void EnsureCapacity(int capacity);
    public Ptr<T> Data { get; }
    public unsafe T* DataRaw { get; }
    public Span<T> Span { get; }
    public T this[int i] { get; set; }
    public int IndexOf(T item);
    public void Insert(int index, T item);
    public void RemoveAt(int index);
    public unsafe ImVectorEnumerator<T> GetEnumerator();
    public void Add(T item);
    public unsafe void Clear();
    public void Reset();
    public bool Contains(T item);
    public void CopyTo(T[] array, int arrayIndex);
    public bool Remove(T item);
    public bool IsReadOnly { get; }
}

public struct ImVectorEnumerator<T> : IEnumerator<T> where T : unmanaged
{
    public unsafe ImVectorEnumerator(T* start, int length);
}
```

- **Parameters:** `Count` sets the logical length. `EnsureCapacity` grows the native buffer. `Insert`, `RemoveAt`, and the indexer take a logical index.
- **Returns:** `Data` wraps the native pointer, `DataRaw` is the raw pointer, `Span` is the live elements.
- **Behavior:** The buffer starts at 8 elements and grows to `capacity + capacity / 2` or the requested capacity, whichever is larger. Growth copies through `Mem.Copy` and frees the old pointer with `ImGui.MemFree`. Setting `Count` above the current value clears the new slots. `Reset` keeps the buffer and sets the count to zero; `Clear` frees it. `GetEnumerator` is a pattern-based method returning `ImVectorEnumerator<T>`, so `foreach` does not box.
- **Threading or ordering:** Not synchronized. Allocation uses `ImGui.MemAlloc` and `ImGui.MemFree`, which are global functions documented as not reliant on the current ImGui context, so a vector may be created before `CreateContext` and outlives context switches.
- **Exceptions:** The indexer, `Insert`, `RemoveAt`, and `Count` throw `ArgumentOutOfRangeException` for invalid indices or a negative count.
- **Verified** (`Brutal.ImGui/Manual/ImVector.cs`, all members; `Generated/PInvoke/MemAlloc.gen.cs`, the remark "Those functions are not reliant on the current context"; the sample allocates, writes, and frees an `ImVector<int>` before `CreateContext`, then exercises add, index, enumerate, insert, remove, reset, and clear)

#### `ImColor8`

```csharp
public struct ImColor8
{
    public ImColor8(byte r, byte g, byte b, byte a = 255);

    public static implicit operator ImColor8(in uint value);
    public static implicit operator ImColor8(in byte4 value);
    public static explicit operator ImColor8(in float4 value);
    public static implicit operator ImColor8(in Color.Preset value);
    public static implicit operator ImColor8(in ImGuiCol value);
    public static implicit operator uint(in ImColor8 value);

    public readonly uint AsUint();
    public readonly byte4 AsByte4();
    public readonly float4 AsFloat4();
    public ImColor8 RGBA { get; set; }
    public ImColor8 ARGB { get; set; }

    public static readonly ImColor8 Black;
    public static readonly ImColor8 White;
    public static readonly ImColor8 Red;
    public static readonly ImColor8 Green;
    public static readonly ImColor8 Blue;
}
```

- **Parameters:** Channels are 8-bit. The `float4` conversion is explicit because it normalizes and packs.
- **Returns:** `AsUint` returns the packed `0xAABBGGRR` value, `AsByte4` the channels, and `AsFloat4` the channels divided by 255.
- **Behavior:** Conversion from `ImGuiCol` calls `ImGui.GetColorU32`, so it reads the current style and requires a current context. `RGBA` and `ARGB` swap channel order in place.
- **Verified** (`Brutal.ImGui/Manual/ImColor8.cs`, all members; the sample checks packing, channel order, float normalization, and the `ImGuiCol` conversion against `ImGui.GetColorU32`)

#### `ImGuiID`, `ImGuiKeyChord`, `ImTextureID`, `ImFontAtlasRectId`

```csharp
public record struct ImGuiID(uint Value)
{
    public static implicit operator ImGuiID(uint value);
    public static implicit operator ImGuiID(int value);
    public static implicit operator uint(ImGuiID value);
    public static implicit operator int(ImGuiID value);
}

public record struct ImGuiKeyChord(ImGuiKey Flags)
{
    public static implicit operator ImGuiKeyChord(ImGuiKey key);
}

public record struct ImTextureID(nint Value)
{
    public static readonly ImTextureID Invalid;
    public static implicit operator nint(ImTextureID value);
    public static explicit operator ImTextureID(nint value);
}

public record struct ImFontAtlasRectId(int Value)
{
    public static readonly ImFontAtlasRectId Invalid;
}
```

- **Behavior:** These are value-record wrappers for the native aliases. `ImTextureID.Invalid` is `0`; `ImFontAtlasRectId.Invalid` is `-1`. `ImGuiID` converts freely in both directions; `ImTextureID` converts to `nint` implicitly and from `nint` explicitly. `ImGuiKeyChord` stores both the key and any modifier bits in `Flags`.
- **Verified** (`Brutal.ImGui/Manual/Typedefs/ImGuiID.cs`, `ImGuiKeyChord.cs`, `ImTextureID.cs`, `ImFontAtlasRectId.cs`; the sample checks the conversions and both `Invalid` values)

#### `ImException`

```csharp
public class ImException(string message) : Exception(message);
```

- **Behavior:** Thrown only by `ImGui.Assert`.
- **Verified** (`Brutal.ImGui/Manual/ImAssert.cs`, `ImException`; the sample catches it with the message it passed)

#### `ImDrawDataBuilder`, `ImDrawDataBuilderLayers`, `ImDrawDataBuilderPtr`

```csharp
[InlineArray(2)]
public struct ImDrawDataBuilderLayers
{
    public Ptr<ImVector<ImDrawListPtr>> Value;
}

[StructLayout(LayoutKind.Explicit, Size = 32)]
public partial struct ImDrawDataBuilder()
{
    [FieldOffset(0)]  public ImDrawDataBuilderLayers Layers;
    [FieldOffset(16)] public ImVector<ImDrawListPtr> LayerData1;
}

public unsafe partial struct ImDrawDataBuilderPtr(ImDrawDataBuilder* ptr) : INullable
{
    public ImDrawDataBuilder* Ptr { get; }
    public bool IsNull();
    public ref ImDrawDataBuilderLayers Layers { get; }
    public ref ImVector<ImDrawListPtr> LayerData1 { get; }
    public static implicit operator ImDrawDataBuilderPtr(ImDrawDataBuilder* ptr);
    public static implicit operator ImDrawDataBuilder*(ImDrawDataBuilderPtr wrapper);
}
```

- **Behavior:** `Layers` holds two layer pointers: regular and tooltip. The pointer wrapper exposes ref properties into the native struct. `IsNull` is a pointer test.
- **Verified** (`Brutal.ImGui/Manual/Structs/ImDrawDataBuilder.cs`, all members)

#### `ImDrawListSharedData` and `ImDrawListSharedDataPtr`

```csharp
public record struct ImDrawListSharedData;

public readonly unsafe struct ImDrawListSharedDataPtr(ImDrawListSharedData* value) : INullable
{
    public bool IsNull();
    public static implicit operator ImDrawListSharedDataPtr(ImDrawListSharedData* value);
    public static implicit operator ImDrawListSharedData*(ImDrawListSharedDataPtr wrapper);
}
```

- **Behavior:** An opaque handle. The managed type has no members because the native struct is defined in `imgui.cpp`, so only the pointer identity is exposed.
- **Verified** (`Brutal.ImGui/Manual/Handles/ImDrawListSharedData.cs`, both declarations)

#### `ImDrawListExtensions`

Hand-written members added to the generated extension class.

```csharp
public static partial class ImDrawListExtensions
{
    public static void AddImage(this ImDrawListPtr target, ImTextureRef texRef, in float2 pMin, in float2 pMax,
        in float2? uvMin = default, in float2? uvMax = default, ImColor8? col = default);
    public static void AddImageQuad(this ImDrawListPtr target, ImTextureRef texRef,
        in float2 p1, in float2 p2, in float2 p3, in float2 p4,
        in float2? uv1 = default, in float2? uv2 = default, in float2? uv3 = default, in float2? uv4 = default,
        ImColor8? col = default);
    public static unsafe void AddCallback<T>(this ImDrawListPtr target, ImDrawCallback callback, in T userData)
        where T : unmanaged;
}
```

- **Parameters:** `pMin`/`pMax` are screen corners; `uv*` are normalized texture coordinates. `AddCallback` takes a native callback and a payload of any unmanaged type.
- **Returns:** `void`.
- **Behavior:** `AddImage` defaults the UVs to `(0,0)` and `(1,1)` and the color to opaque white, then calls `ImDrawList_AddImage`. `AddImageQuad` defaults the UVs to `(0,0)`, `(1,0)`, `(1,1)`, `(0,1)`. `AddCallback` passes `Marshal.GetFunctionPointerForDelegate(callback)`, a pointer to `userData`, and `sizeof(T)`. ImGui copies the payload into a buffer owned by the draw list, and the submitted `ImDrawCmd.UserCallbackData` points at that copy. **Verified against the package** (`Manual/Functions/ImDrawList.cs`, `AddCallback`; `Generated/Functions/ImDrawList.gen.cs`, the native `userdata_size` remark; the sample mutates the payload after the call, then reads a different `UserCallbackData` pointer holding the original bytes).
- **Threading or ordering:** Draw-list calls must run inside a frame. The callback must stay alive until the draw list is consumed.
- **Exceptions:** `AddCallback` throws for an unsupported delegate. `AddImage` returns no failure signal.
- **Verified** (`Brutal.ImGui/Manual/Functions/ImDrawList.cs`, all three members)

#### `ImDrawCmd`

Hand-written member of the generated struct.

```csharp
public partial struct ImDrawCmd
{
    public unsafe ImTextureID GetTexID();
}
```

- **Behavior:** Returns `TexRef._TexData.TexID` when a texture-data pointer is present, after asserting that the id is not `Invalid`. Otherwise returns `TexRef._TexID`. The assertion fails when a backend has not uploaded a texture it was asked to create.
- **Exceptions:** Throws `ImException` through `ImGui.Assert` for an un-uploaded texture.
- **Verified** (`Brutal.ImGui/Manual/StructExtensions/ImDrawCmd.cs`, `GetTexID`)

#### `ImGuiListClipper`

Hand-written member of the generated struct.

```csharp
public partial struct ImGuiListClipper : IDisposable
{
    public void Dispose();
}
```

- **Behavior:** `Dispose` calls the generated `End` extension once. It does not check whether `Begin` ran.
- **Verified** (`Brutal.ImGui/Manual/Structs/ImGuiListClipper.cs`, `Dispose`; `Generated/Functions/ImGuiListClipper.gen.cs`, `Begin`, `Step`, `End`)

#### `ImGuiOnceUponAFrame`

```csharp
public class ImGuiOnceUponAFrame
{
    public static implicit operator bool(ImGuiOnceUponAFrame value);
}
```

- **Behavior:** The conversion compares the stored frame number with `ImGui.GetFrameCount()`. It returns `false` when they match and otherwise stores the current frame and returns `true`. It is a class so the operator can advance a shared instance.
- **Threading or ordering:** Requires a current context and a frame.
- **Verified** (`Brutal.ImGui/Manual/Structs/ImGuiOnceUponAFrame.cs`, `_refFrame`, the operator; the sample sees `true` then `false` in one frame)

#### `ImGuiPlatformIO`

Hand-written nested delegate types.

```csharp
public partial struct ImGuiPlatformIO
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public unsafe delegate byte* GetClipboardTextFnDelegate(ImGuiContextPtr ctx);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public unsafe delegate void SetClipboardTextFnDelegate(ImGuiContextPtr ctx, byte* text);
}
```

- **Behavior:** These signatures match the two native clipboard hooks that `GlfwBackend` installs. `GetClipboardTextFnDelegate` returns a pointer that must stay valid after the callback returns; `GlfwBackend` keeps a `NativeList<byte>` cache for that reason.
- **Verified** (`Brutal.ImGui/Manual/StructExtensions/ImGuiPlatformIO.cs`; `Brutal.ImGui.Backends/PlatformBackends/GlfwBackend.cs`, `_cachedClipboardText`)

#### `ImGuiTextFilter` and `ImGuiTextFilter.ImGuiTextRange`

```csharp
public partial struct ImGuiTextFilter
{
    public unsafe ImGuiTextFilter(ImString defaultFilter = default);

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    public unsafe struct ImGuiTextRange
    {
        [FieldOffset(0)] public byte* B;
        [FieldOffset(8)] public byte* E;
        public ImGuiTextRange(ReadOnlySpan<byte> range);
    }
}
```

- **Parameters:** `defaultFilter` seeds `InputBuf`; an unset value leaves the filter empty and inactive.
- **Behavior:** The constructor copies at most 256 bytes into `InputBuf` and calls `Build`. `ImGuiTextRange` is a begin/end pointer pair over the original bytes, without copying.
- **Exceptions:** None.
- **Verified** (`Brutal.ImGui/Manual/StructExtensions/ImGuiTextFilter.cs`, `InputBufSize`, the constructor; `Manual/Structs/ImGuiTextRange.cs`; the sample checks filtering and clearing)

#### `Interop`

```csharp
public static class Interop
{
    public static unsafe nint CreateTrampoline(
        delegate* unmanaged[Cdecl]<ImGuiViewportPtr, float2> managedFunction,
        string functionName);
}
```

- **Parameters:** `managedFunction` is the managed callback. `functionName` is the native suffix, for example `"GetWindowPos"`.
- **Returns:** The native shim pointer to hand to ImGui.
- **Behavior:** Loads the `imgui` library for the executing assembly, writes `managedFunction` into the export `Platform_<functionName>_ManagedFunctionPointer`, then returns `Get_<functionName>_InteropPointer()`. The shim converts the POD `float2` result into the `ImVec2` ABI that the C++ side expects.
- **Threading or ordering:** Must run before the callback is registered. Writing the global pointer is not synchronized.
- **Exceptions:** `DllNotFoundException` when the library cannot load; `EntryPointNotFoundException` when either export is missing.
- **Verified** (`Brutal.ImGui/Manual/Interop.cs`, `CreateTrampoline`, `LibraryName`)

#### Layout placeholders

```csharp
public struct ImSpan<T> { }
public struct ImStableVector<T> { }
public struct ImPool<T> { }
public struct ImStbTexteditState { }
public struct ImBitArrayForNamedKeys { }
public struct ImChunkStream<T> { }
public struct ImFileHandle { }
public unsafe struct stbrp_node { private int x, y; private nint next; }

global using ImBitArrayPtr = Brutal.Pointers.Ptr<uint>;
```

- **Behavior:** These are empty declarations, except `stbrp_node` whose three fields are private. They exist so generated `imgui_internal.h` structs compile without a managed implementation of the C++ template types. They carry no behavior or public members.
- **Verified** (`Brutal.ImGui/Manual/Typedefs/TODO.cs`, all declarations)

### Namespace `Brutal.Strings`

#### `ArenaStringBuilder`

```csharp
public class ArenaStringBuilder(int capacity)
{
    public void Clear();
    public ReadOnlySpan<byte> Begin();
    public void Extend(scoped ref ReadOnlySpan<byte> origin);
    public void Append<T>(ref ReadOnlySpan<byte> origin, T value, int alignment = 0, String16? format = null);
    public void Append(ref ReadOnlySpan<byte> origin, ReadOnlySpan<byte> value, int alignment = 0);
    public void Append(ref ReadOnlySpan<byte> origin, ReadOnlySpan<char> value, int alignment = 0);
    public ReadOnlySpan<byte> Append(String8View value);
    public ReadOnlySpan<byte> Append(ReadOnlySpan<char> value);
    public void Absorb(ref ReadOnlySpan<byte> origin, ReadOnlySpan<byte> value, int alignment = 0);
    public void AlignFrom(ref ReadOnlySpan<byte> origin, ReadOnlySpan<byte> nested, int alignment);
}
```

- **Parameters:** `capacity` is the fixed byte capacity. `origin` is a chunk start returned by `Begin`.
- **Returns:** `Begin` and the standalone `Append` overloads return spans into the arena.
- **Behavior:** The underlying `StringBuilder8` is created with `maxCapacity` equal to `capacity`, so the buffer never reallocates and every handed-out span stays valid until `Clear`. Each chunk owns a trailing null terminator, and `Begin` skips one byte past the previous chunk. `Absorb` recognizes whether the value was written through the chunk, converted inline at the tail, or copied from outside the arena, and re-lays it contiguously.
- **Threading or ordering:** Not synchronized; owned by `ImString.SharedStorage`.
- **Exceptions:** Beginning or growing a chunk past the fixed capacity throws `ArgumentOutOfRangeException` through `StringBuilder<TChar>.GrowBy`. **Verified against the package** (`ArenaStringBuilder.cs`, `Append`; `Brutal.Strings/StringBuilder/StringBuilder.cs`, `GrowBy`; the sample writes five digits into an 8-byte arena, then asserts the exception type for nine more).
- **Verified** (`Brutal.ImGui/ImString/ArenaStringBuilder.cs`, all members; `StringBuilder8` construction with `maxCapacity: capacity`)

`ArenaStringBuilder` is declared in the `Brutal.Strings` namespace but compiles into the `Brutal.ImGui` assembly. **Verified** (`Brutal.ImGui/ImString/ArenaStringBuilder.cs`, file namespace; `docs/api/imgui.index.md` lists it under `Brutal.Strings` with that path).

## Hand-written API split

The hand-written surface is split for context size:

- **ImGui core API (this page, above)** — `Brutal`, `Brutal.ImGuiApi`, and `Brutal.Strings` hand-written types.
- [ImGui add-on API](imgui-addons-api.md) — console/terminal abstractions, backends, extensions, FreeType, and ImPlot.

## Generated bindings

Generator: `Brutal.ImGui.Generator`, recorded in every generated file header as `// Generated by Brutal.ImGui.Generator; do not edit by hand.` **Verified** (`Brutal.ImGui/Generated/PInvoke/Begin.gen.cs`; `Brutal.ImPlot/Generated/Macros.gen.cs`; `Brutal.ImGui.FreeType/Generated/Functions/ImGuiFreeType.gen.cs`).

Native source: Dear ImGui 1.92.2, `RocketWerkz/imgui` branch `v1.92.2-docking-brutal`, plus the internal header for the `Brutal.ImGuiApi.Internal` namespace. **Verified** (`Brutal.ImGui/Generated/Macros.gen.cs`, `IMGUI_VERSION`, `IMGUI_VERSION_NUM`; generated `<see href>` comments point at `imgui.h` and `imgui_internal.h` in that fork).

Generated code covers the mechanical surface and hand-written code covers the ergonomic surface. No per-member prose is written for generated declarations. The index and enum appendix carry the complete lists.

| Package | Generated groups | Hand-written surface |
| --- | --- | --- |
| `Brutal.ImGui` | 1,108 `.gen.cs` files: `Constants`, 84 enum files, 115 struct files, 7 delegate files, 42 function-extension files, 2 inline-array files, and 383 public plus 474 internal `PInvoke` files with 590 and 556 imports | `ImString`, `ImInputString`, `ImVector<T>`, `ImColor8`, typed handles, `ImDrawList` overloads, `ImGuiTextFilter` ctor, clipper `Dispose`, dock structs, `Interop`, `VaList`, `ArenaStringBuilder`, `ImGui` and `ImGui.Internal` partials |
| `Brutal.ImGui.Abstractions` | None | 20 types, all hand-written |
| `Brutal.ImGui.Backends` | None | 7 types, all hand-written |
| `Brutal.ImGui.Extensions` | None | 2 types, all hand-written |
| `Brutal.ImGui.FreeType` | 5 `.gen.cs` files: 3 `PInvoke` files, 1 function file, 1 enum file | None |
| `Brutal.ImPlot` | 310 `.gen.cs` files: `Constants`, enums, structs, delegates, function extensions, and internal `PInvoke` files | `Constants.IMPLOT_AUTO_COL`, span `PlotLine`/`PlotShaded`, `ImPlot.Internal`, `ImPlot.Internal.PInvoke` |

Generated struct fields and enum members keep their native names. The naming validator leaves six inline-array struct names such as `float2_5` and `Ptr_byte__13`; the full list is in [`imgui.exceptions.md`](imgui.exceptions.md). **Verified** (`python docs/tools/check_names.py Brutal.ImGui`; the generated `InlineArrays.gen.cs` files declare those names).

Generated `PInvoke` wrappers are public and callable. They take and return raw pointers and native bools (`Bool8`, a `byte`), while the wrapper classes take `ImString` and return `bool`. **Verified** (`Brutal.ImGui/Generated/PInvoke/Begin.gen.cs`, `[LibraryImport("imgui")]`; `Generated/Functions/ImGui.gen.cs`, `Begin`).

## Skipped public types

Rows give the reason a type has no entry of its own. The complete machine-generated list of every public type is in `imgui.index.md`.

| Type | Reason |
| --- | --- |
| `Constants` | Generated constant container for `IMGUI_VERSION`, `IMGUI_VERSION_NUM`, and the `IMGUI_*` macros. |
| `ImGui.PInvoke` | Generated import class with 590 public `[LibraryImport("imgui")]` declarations. The `ImGui` wrapper methods call it. Covered as a group above. |
| Generated function-extension classes: `ImDrawCmdExtensions`, `ImDrawDataExtensions`, `ImDrawListExtensions`, `ImDrawListSplitterExtensions`, `ImFontAtlasExtensions`, `ImFontBakedExtensions`, `ImFontExtensions`, `ImFontGlyphRangesBuilderExtensions`, `ImGuiInputTextCallbackDataExtensions`, `ImGuiIOExtensions`, `ImGuiListClipperExtensions`, `ImGuiPayloadExtensions`, `ImGuiSelectionBasicStorageExtensions`, `ImGuiSelectionExternalStorageExtensions`, `ImGuiStorageExtensions`, `ImGuiStyleExtensions`, `ImGuiTextFilterExtensions`, `ImGuiViewportExtensions`, `ImTextureDataExtensions`, `ImTextureRefExtensions`, `ImBitVectorExtensions`, `ImDrawListSharedDataExtensions`, `ImGuiDockNodeExtensions`, `ImGuiInputTextDeactivatedStateExtensions`, `ImGuiInputTextStateExtensions`, `ImGuiKeyRoutingTableExtensions`, `ImGuiListClipperDataExtensions`, `ImGuiListClipperRangeExtensions`, `ImGuiMenuColumnsExtensions`, `ImGuiMultiSelectTempDataExtensions`, `ImGuiNavItemDataExtensions`, `ImGuiNextItemDataExtensions`, `ImGuiNextWindowDataExtensions`, `ImGuiStyleVarInfoExtensions`, `ImGuiTableSettingsExtensions`, `ImGuiTextIndexExtensions`, `ImGuiTypingSelectStateExtensions`, `ImGuiViewportPExtensions`, `ImGuiWindowExtensions`, `ImGuiWindowSettingsExtensions`, `PInvoke` (internal) | Generated static extension classes that carry one wrapper method per native function of the matching struct. Member lists are in the index. |
| Generated enums: `ImDrawFlags`, `ImDrawListFlags`, `ImFontAtlasFlags`, `ImFontFlags`, `ImGuiBackendFlags`, `ImGuiButtonFlags`, `ImGuiChildFlags`, `ImGuiCol`, `ImGuiColorEditFlags`, `ImGuiComboFlags`, `ImGuiCond`, `ImGuiConfigFlags`, `ImGuiDataType`, `ImGuiDir`, `ImGuiDockNodeFlags`, `ImGuiDragDropFlags`, `ImGuiFocusedFlags`, `ImGuiHoveredFlags`, `ImGuiInputFlags`, `ImGuiInputTextFlags`, `ImGuiItemFlags`, `ImGuiKey`, `ImGuiMouseButton`, `ImGuiMouseCursor`, `ImGuiMouseSource`, `ImGuiMultiSelectFlags`, `ImGuiPopupFlags`, `ImGuiSelectableFlags`, `ImGuiSelectionRequestType`, `ImGuiSliderFlags`, `ImGuiSortDirection`, `ImGuiStyleVar`, `ImGuiTabBarFlags`, `ImGuiTabItemFlags`, `ImGuiTableBgTarget`, `ImGuiTableColumnFlags`, `ImGuiTableFlags`, `ImGuiTableRowFlags`, `ImGuiTreeNodeFlags`, `ImGuiViewportFlags`, `ImGuiWindowFlags`, `ImTextureFormat`, `ImTextureStatus`, `ImGuiActivateFlags`, `ImGuiAxis`, `ImGuiButtonFlagsPrivate`, `ImGuiComboFlagsPrivate`, `ImGuiContextHookType`, `ImGuiDataAuthority`, `ImGuiDataTypePrivate`, `ImGuiDebugLogFlags`, `ImGuiDockNodeFlagsPrivate`, `ImGuiDockNodeState`, `ImGuiFocusRequestFlags`, `ImGuiHoveredFlagsPrivate`, `ImGuiInputEventType`, `ImGuiInputFlagsPrivate`, `ImGuiInputSource`, `ImGuiInputTextFlagsPrivate`, `ImGuiItemFlagsPrivate`, `ImGuiItemStatusFlags`, `ImGuiLayoutType`, `ImGuiLocKey`, `ImGuiLogFlags`, `ImGuiNavLayer`, `ImGuiNavMoveFlags`, `ImGuiNavRenderCursorFlags`, `ImGuiNextItemDataFlags`, `ImGuiNextWindowDataFlags`, `ImGuiOldColumnFlags`, `ImGuiPlotType`, `ImGuiPopupPositionPolicy`, `ImGuiScrollFlags`, `ImGuiSelectableFlagsPrivate`, `ImGuiSeparatorFlags`, `ImGuiSliderFlagsPrivate`, `ImGuiTabBarFlagsPrivate`, `ImGuiTabItemFlagsPrivate`, `ImGuiTextFlags`, `ImGuiTooltipFlags`, `ImGuiTreeNodeFlagsPrivate`, `ImGuiTypingSelectFlags`, `ImGuiWindowDockStyleCol`, `ImGuiWindowRefreshFlags` | Generated value enums. Members and exact values are in `imgui.enums.md`. `ImGuiDockRequestType` is the one hand-written enum and has an entry above. |
| Generated structs: `ImDrawChannel`, `ImDrawCmdHeader`, `ImDrawData`, `ImDrawList`, `ImDrawListSplitter`, `ImDrawVert`, `ImFont`, `ImFontAtlas`, `ImFontAtlasBuilder`, `ImFontAtlasRect`, `ImFontBaked`, `ImFontConfig`, `ImFontGlyph`, `ImFontGlyphRangesBuilder`, `ImFontLoader`, `ImGuiContext`, `ImGuiInputTextCallbackData`, `ImGuiIO`, `ImGuiKeyData`, `ImGuiMultiSelectIO`, `ImGuiPayload`, `ImGuiPlatformImeData`, `ImGuiPlatformMonitor`, `ImGuiSelectionBasicStorage`, `ImGuiSelectionExternalStorage`, `ImGuiSelectionRequest`, `ImGuiSizeCallbackData`, `ImGuiStorage`, `ImGuiStoragePair`, `ImGuiStyle`, `ImGuiTableColumnSortSpecs`, `ImGuiTableSortSpecs`, `ImGuiTextBuffer`, `ImGuiViewport`, `ImGuiWindowClass`, `ImTextureData`, `ImTextureRect`, `ImTextureRef` | Generated layout mirrors of the public headers. Fields keep native names, and layouts use explicit offsets with declared sizes. The index lists the declarations; [`imgui.generated-types.md`](imgui.generated-types.md) lists the 16 fixed-buffer nested types those layouts introduce. |
| Generated pointer wrappers: 116 `*Ptr` structs, such as `ImGuiIOPtr`, `ImDrawListPtr`, `ImGuiWindowPtr`, `ImGuiViewportPtr`, `ImGuiStylePtr`, `ImFontPtr`, `ImTextureDataPtr` | Generated `INullable` pointer wrappers with a `Ptr` field, `IsNull()`, implicit conversions to and from the raw pointer, and ref properties for the members of the wrapped struct. Hand-written wrappers among them (`ImDrawDataBuilderPtr`, `ImDrawListSharedDataPtr`) have entries above. |
| Generated delegates: `ImDrawCallback`, `ImGuiInputTextCallback`, `ImGuiMemAllocFunc`, `ImGuiMemFreeFunc`, `ImGuiSizeCallback`, `ImGuiContextHookCallback`, `ImGuiErrorCallback` | Generated `[UnmanagedFunctionPointer(CallingConvention.Cdecl)]` callback types for native function-pointer parameters. |
| Inline-array structs: `Bool8_5`, `byte_17`, `float2_5`, `float4_33`, `float4_60`, `ImGuiKeyData_155`, `ImGuiKeyOwnerData_155`, `Ptr_byte__13`, `ushort_5` | Generated `[InlineArray]` element containers used as fixed-size array fields. These names are the six naming exceptions plus three that conform. |
| `Brutal.ImGuiApi.Internal` types: `ImBitVector`, `ImFontAtlasPostProcessData`, `ImFontAtlasRectEntry`, `ImFontStackData`, `ImGuiBoxSelectState`, `ImGuiColorMod`, `ImGuiComboPreviewData`, `ImGuiContextHook`, `ImGuiDataTypeInfo`, `ImGuiDataTypeStorage`, `ImGuiDeactivatedItemData`, `ImGuiDebugAllocEntry`, `ImGuiDebugAllocInfo`, `ImGuiDockContext`, `ImGuiDockNode`, `ImGuiErrorRecoveryState`, `ImGuiFocusScopeData`, `ImGuiGroupData`, `ImGuiIDStackTool`, `ImGuiInputEvent` and its event structs, `ImGuiInputTextDeactivatedState`, `ImGuiInputTextState`, `ImGuiKeyOwnerData`, `ImGuiKeyRoutingData`, `ImGuiKeyRoutingTable`, `ImGuiLastItemData`, `ImGuiListClipperData`, `ImGuiListClipperRange`, `ImGuiLocEntry`, `ImGuiMenuColumns`, `ImGuiMetricsConfig`, `ImGuiMultiSelectState`, `ImGuiMultiSelectTempData`, `ImGuiNavItemData`, `ImGuiNextItemData`, `ImGuiNextWindowData`, `ImGuiOldColumnData`, `ImGuiOldColumns`, `ImGuiPopupData`, `ImGuiPtrOrIndex`, `ImGuiSettingsHandler`, `ImGuiShrinkWidthItem`, `ImGuiStackLevelInfo`, `ImGuiStyleMod`, `ImGuiStyleVarInfo`, `ImGuiTabBar`, `ImGuiTabItem`, `ImGuiTableCellData`, `ImGuiTableColumn`, `ImGuiTableColumnSettings`, `ImGuiTable`, `ImGuiTableHeaderData`, `ImGuiTableInstanceData`, `ImGuiTableSettings`, `ImGuiTableTempData`, `ImGuiTextIndex`, `ImGuiTreeNodeStackData`, `ImGuiTypingSelectRequest`, `ImGuiTypingSelectState`, `ImGuiViewportP`, `ImGuiWindowDockStyle`, `ImGuiWindow`, `ImGuiWindowSettings`, `ImGuiWindowStackData`, `ImGuiWindowTempData`, `stbrp_context_opaque`, and 41 internal enums | Generated mirrors of `imgui_internal.h` and their pointer wrappers, exposed as `ImGui.Internal.*`. They exist for ported code and context-hook work; the index lists every declaration. |
| `Brutal.ImGuiApi.Abstractions` | All 20 types have entries in [`imgui-addons-api.md`](imgui-addons-api.md). |
| `Brutal.ImGuiApi.Backends` | All 7 types have entries in [`imgui-addons-api.md`](imgui-addons-api.md). |
| `Brutal.ImGuiApi.Extensions` | Both types have entries in [`imgui-addons-api.md`](imgui-addons-api.md). |
| `Brutal.ImPlotApi` generated types | 36 enums, 55 structs plus pointer wrappers, 4 delegates, 15 generated extension classes, the generated `PInvoke` class, and 6 inline-array structs. Hand-written members are in [`imgui-addons-api.md`](imgui-addons-api.md); the rest are generated mirrors of `implot.h` and `implot_internal.h`. |

## Full type index

- [`imgui.index.md`](imgui.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ImGui --output docs/api/imgui.index.md --enums-output docs/api/imgui.enums.md --command "python docs/tools/gen_type_index.py Brutal.ImGui --output docs/api/imgui.index.md --enums-output docs/api/imgui.enums.md"`. Full enum member list with values: [`imgui.enums.md`](imgui.enums.md).
- [`imgui-abstractions.index.md`](imgui-abstractions.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ImGui.Abstractions --output docs/api/imgui-abstractions.index.md --enums-output docs/api/imgui-abstractions.enums.md`. Enum members: [`imgui-abstractions.enums.md`](imgui-abstractions.enums.md).
- [`imgui-backends.index.md`](imgui-backends.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ImGui.Backends --output docs/api/imgui-backends.index.md --enums-output docs/api/imgui-backends.enums.md`. Enum members: [`imgui-backends.enums.md`](imgui-backends.enums.md).
- [`imgui-extensions.index.md`](imgui-extensions.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ImGui.Extensions --output docs/api/imgui-extensions.index.md --enums-output docs/api/imgui-extensions.enums.md`. Enum members: [`imgui-extensions.enums.md`](imgui-extensions.enums.md).
- [`imgui-freetype.index.md`](imgui-freetype.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ImGui.FreeType --output docs/api/imgui-freetype.index.md --enums-output docs/api/imgui-freetype.enums.md`. Enum members: [`imgui-freetype.enums.md`](imgui-freetype.enums.md).
- [`implot.index.md`](implot.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ImPlot --output docs/api/implot.index.md --enums-output docs/api/implot.enums.md`. Enum members: [`implot.enums.md`](implot.enums.md).

Package-only generated types: [`imgui.generated-types.md`](imgui.generated-types.md) and [`implot.generated-types.md`](implot.generated-types.md). Naming exceptions: [`imgui.exceptions.md`](imgui.exceptions.md).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| The hand-written managed layer behaves the same on macOS and Linux as on the observed Windows run. Only `GlfwBackend` and `Interop` branch on the operating system, and `VaList` branches on Linux for the ABI header. | `GlfwBackend.cs` checks `OperatingSystem.IsWindows()` and `IsMacOS()`; `VaList.cs` checks `Platform.IsLinux`. Only Windows was run. | medium |
| The `VulkanBackend` and `OpenGlBackend` paths work as written with the matching `Brutal.Vulkan` and `Brutal.OpenGl` handles, because every call goes through those packages' generated entry points. | Both classes are thin ports of the upstream C++ backends and contain no hand-written native declarations. Neither was run. | medium |
| The FreeType loader adds glyph rasterization that the default stb_truetype loader does not, without changing the managed API surface. | `GetFontLoader` returns the native loader and the rest of the type only installs allocators and edits flags. Not run. | low |
