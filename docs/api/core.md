# Brutal.Core API

**Namespace:** `Brutal`, `Brutal.Attributes`, `Brutal.Enums`, `Brutal.Enums.AdditionOperators`, `Brutal.Extensions`, `Brutal.Numerics`, `Brutal.Pointers`, `Brutal.Pointers.Extensions`, `System.Numerics`, `System.Text.Unicode`
**Library:** `Brutal.Core`
**Package version:** `2026.10.4` (sample only)

**Package differences:** Pinned `Ahwoo.Brutal.Core@2026.10.4`: none found. The type list and both attribute usage targets match.

**Verification scope:** both (source and `Ahwoo.Brutal.Core@2026.10.4`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Source layout

`Brutal.Core/` holds 25 `.cs` files. 23 are hand-written, `GlobalUsings.cs` holds two global usings, and `Brutal.Core/Enums/EnumArithmetic.gen.cs` is generated. **Verified** (`Brutal.Core/` directory listing: `Attributes.cs`, `Enums/BitMask.cs`, `Enums/EnumArithmetic.gen.cs`, `Enums/Enum.Info.cs`, `Enums/EnumExtensions.cs`, `Enums/EnumFormatting.cs`, `Enums/EnumMask.cs`, `Extensions/BitOperationsEx.cs`, `Extensions/SpanExtensions.cs`, `Extensions/Utf8Ex.cs`, `GlobalUsings.cs`, `Interfaces/INullable.cs`, `Interfaces/ISpanLike.cs`, `Numerics/IAssociativeArithmeticOperators.cs`, `Platform.cs`, `Pointers/PointerExtensions.cs`, `Pointers/Ptr.cs`, `Pointers/PtrOfT.cs`, `Pointers/PtrPtr.cs`, `Pointers/PtrPtrOfT.cs`, `Types/Bool32.cs`, `Types/Bool8.cs`, `Types/BoolExtensions.cs`, `Types/ByteSize.cs`, `Types/ElementCount.cs`).

Two types sit outside the `Brutal.*` namespaces. `BitOperationsEx` is declared in `System.Numerics` and `Utf8Ex` in `System.Text.Unicode`, so both extension surfaces appear on BCL types. **Verified** (`Brutal.Core/Extensions/BitOperationsEx.cs`, `namespace System.Numerics`, `Brutal.Core/Extensions/Utf8Ex.cs`, `namespace System.Text.Unicode`).

Version match with this checkout is Unknown. The root has no version file, changelog or project file. **Verified** (root listing). The pinned `2026.10.4` package contains `FixedWhenAttribute`, and its `FixedAttribute` reports the same seven targets as the checkout. **Verified** (reflection over the restored `Brutal.Core.dll`, `Brutal.Core/Attributes.cs`, both attribute declarations).

The package ships `analyzers/dotnet/cs/Brutal.Core.Analyzers.dll` and `Brutal.Core.CodeFixes.dll`. Their source is not in this checkout. **Verified** (restored package layout, `Brutal.Core/` listing).

The library has one generated file and no `Generated/` folder. The generated file is treated separately under [Generated bindings](#generated-bindings).

## Hand-written types

### Namespace `Brutal`

#### `Bool8`

```csharp
public struct Bool8(bool value) : IUtf8SpanFormattable, ISpanFormattable
{
    public static implicit operator bool(Bool8 b);
    public static implicit operator Bool8(bool b);

    public override string ToString();
    public string ToString(string? format, IFormatProvider? formatProvider);
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null);
    public bool TryFormat(Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null);
}
```

- **Parameters:** the primary constructor takes a `bool` and stores `1` or `0` in a private `byte` field.
- **Returns:** the implicit `bool` conversion returns `_value != 0`, so any non-zero byte reads as `true`.
- **Behavior:** one byte of storage. Both `TryFormat` overloads forward to `bool.TryFormat` through `Brutal.Extensions.BoolExtensions`, and both ignore `provider`. `ToString()` returns `True` or `False`. **Verified** (`Brutal.Core/Types/Bool8.cs`, `Bool8`, `samples/Docs/DocsCore.cs` printed `size=1`, `true=True`, `false=False`, `lower=false`, `utf8=True`).
- **Verified** (`Brutal.Core/Types/Bool8.cs`, `Bool8`, `samples/Docs/DocsCore.cs` `Unsafe.SizeOf<Bool8>() == 1`).

#### `Bool32`

```csharp
public struct Bool32(bool value) : IUtf8SpanFormattable, ISpanFormattable
{
    public static implicit operator bool(Bool32 b);
    public static implicit operator Bool32(bool b);

    public override string ToString();
    public string ToString(string? format, IFormatProvider? formatProvider);
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null);
    public bool TryFormat(Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null);
}
```

- **Behavior:** the `int` form of `Bool8`. The private field holds `1` or `0` and the conversion to `bool` tests non-zero. Formatting matches `Bool8`. **Verified** (`Brutal.Core/Types/Bool32.cs`, `Bool32`, `samples/Docs/DocsCore.cs` printed `size=4`, `true=True`, `lower=true`).
- **Verified** (`Brutal.Core/Types/Bool32.cs`, `Bool32._value`).

#### `ByteSize`

```csharp
public readonly record struct ByteSize(nuint Value)
    : IByteSize,
        IAssociativeArithmeticOperators<ByteSize, nuint, ByteSize>,
        IAssociativeArithmeticOperators<ByteSize, int, ByteSize>
{
    public const nuint KILOBYTES_TO_BYTES = 1024;
    public const nuint MEGABYTES_TO_BYTES = 1024 * KILOBYTES_TO_BYTES;
    public const nuint GIGABYTES_TO_BYTES = 1024 * MEGABYTES_TO_BYTES;

    public static ByteSize Zero { get; }
    public static ByteSize One { get; }
}
```

- **Parameters:** `Value` is the byte count, stored as `nuint`, so the width follows the process pointer size.
- **Returns:** `Bytes` returns `Value`. `Kilobytes`, `Megabytes` and `Gigabytes` divide `Bytes` by the three constants with integer division. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `Bytes`, `Kilobytes`, `Megabytes`, `Gigabytes`, `samples/Docs/DocsCore.cs` printed `1536=1.5 KB` and `megabytes1=1048576`).
- **Behavior:** the byte count is stored in `nuint`, so its range follows the process pointer size. `ToString` prints binary units. **Verified** (`Brutal.Core/Types/ByteSize.cs`, the primary constructor and `ToString`, `samples/Docs/DocsCore.cs` printed `0 B` and `1.5 KB`).

| Member group | Members | Behavior | Evidence |
| --- | --- | --- | --- |
| Constants | `KILOBYTES_TO_BYTES`, `MEGABYTES_TO_BYTES`, `GIGABYTES_TO_BYTES` | Binary multipliers, 1024, 1048576 and 1073741824. | **Verified** (`ByteSize.cs`, constants, `samples/Docs/DocsCore.cs` `FromMegabytes(1)` printed `1048576`) |
| Factories | `Zero`, `One` | `new(0)` and `new(1)`. | **Verified** (`ByteSize.cs`, `Zero`, `One`) |
| Constructors | `ByteSize(nuint Value)` | Primary constructor, positional record. | **Verified** (`ByteSize.cs`, declaration) |
| Convert in | `explicit` from `int`, `uint`, `ulong`, `long`, `nuint`, `nint`, `double`, `float` | Each casts to `nuint` in an unchecked context. | **Verified** (`ByteSize.cs`, conversion operators, `samples/Docs/DocsCore.cs` `(ByteSize)2` and `(ByteSize)4096`) |
| Convert out | `explicit` to `int`, `uint`, `long`, `nint`, `nuint`, `float`, `double`, `implicit` to `ulong` | All return `Bytes` cast to the target type. `ulong` is the only implicit conversion out. | **Verified** (`ByteSize.cs`, conversion operators) |
| Arithmetic with `ByteSize` | `+`, `-`, `*`, `/` | Operates on the byte count. | **Verified** (`ByteSize.cs`, operators, `samples/Docs/DocsCore.cs` `One + One == (ByteSize)2`) |
| Arithmetic with `nuint` | `+`, `-`, `*`, `/`, both operand orders | Operates on the byte count. | **Verified** (`ByteSize.cs`, `operator +(ByteSize, nuint)` to `operator /(nuint, ByteSize)`) |
| Arithmetic with `int` | `+`, `-`, `*`, `/`, both operand orders | Operates on the byte count. The `int` is widened to `nuint`, so a negative operand wraps. | **Verified** (`ByteSize.cs`, `operator +(ByteSize, int)` to `operator /(int, ByteSize)`) |
| Arithmetic with `ElementCount` | `*`, both operand orders | Multiplies the byte count by the element count. | **Verified** (`ByteSize.cs`, `operator *(ByteSize, ElementCount)`, `samples/Docs/DocsCore.cs` `4096` for 1024 `int`) |
| Raw pointer | `+` with `byte*` on the left | Advances the pointer by `Bytes`. | **Verified** (`ByteSize.cs`, `operator +(byte*, ByteSize)`) |
| Sizes | `Of(byte)`, `Of(int)`, `Of(uint)`, `Of(long)`, `Of(ulong)` | Wrap the value. | **Verified** (`ByteSize.cs`, `Of` overloads) |
| Sizes | `Of<T>()`, `Of<T>(ElementCount)` | `Unsafe.SizeOf<T>()` times the count, `1` when no count is given. | **Verified** (`ByteSize.cs`, `Of<T>()`, `Of<T>(ElementCount)`, `samples/Docs/DocsCore.cs` `Of<int>() == 4` and `Of<int>(1024) == 4096`) |
| Sizes | `Of<T>(T[])`, `Of<T>(List<T>)`, `Of<T>(ReadOnlySpan<T>)`, `Of<T>(Span<T>)` | Uses the collection length as the count. `T` is `unmanaged`. | **Verified** (`ByteSize.cs`, the four collection overloads) |
| Sizes | `Of<T>(T span)` where `T : ISpanLike, allows ref struct` | Returns `span.Length * span.Stride`. | **Verified** (`ByteSize.cs`, the `ISpanLike` overload, `samples/Docs/DocsCore.cs` printed `bytes=16` for four `int`s) |
| Sizes | `Of<T1, T2>(T1 span)` where `T1 : ISpanLike<T2>` | Returns `Of<T2>(span.Length)`, so the stride is ignored. | **Verified** (`ByteSize.cs`, `Of<T1, T2>`, `samples/Docs/DocsCore.cs` `ByteSize.Of<IntBlock, int>(block) == 16`) |
| Layout | `OffsetOf<T>(string fieldName)` | `Marshal.OffsetOf<T>` with a default `StructLayout`, so the marshalled layout decides the offset. | **Verified** (`ByteSize.cs`, `OffsetOf`, `samples/Docs/DocsCore.cs` printed `offsetOf<Padded.B>=4`) |
| Layout | `AlignmentOf<T>()` | Measures where the CLR places `T` after a single `byte` field and returns that offset. | **Verified** (`ByteSize.cs`, `AlignmentOf`, `samples/Docs/DocsCore.cs` printed `alignOf<int>=4`) |
| Unit factories | `FromKilobytes`, `FromMegabytes`, `FromGigabytes` | Five overloads each, `byte`, `int`, `uint`, `long`, `ulong`, multiplying by the matching constant. | **Verified** (`ByteSize.cs`, the fifteen methods, `samples/Docs/DocsCore.cs` printed `1048576` and `1073741824`) |
| Element count | `ToElementCount(ByteSize stride)`, `ToElementCount<T>()` | Integer division of `Bytes` by the stride, cast to `int`. `ToElementCount<T>()` uses `Of(Unsafe.SizeOf<T>())` as the stride. | **Verified** (`ByteSize.cs`, both methods, `samples/Docs/DocsCore.cs` printed `count=1024`) |
| Comparison | `Max(ByteSize, ByteSize)`, `Min(ByteSize, ByteSize)` | `nuint.Max` and `nuint.Min` of the byte counts. | **Verified** (`ByteSize.cs`, `Max`, `Min`) |
| Text | `ToString()` | `0` prints `0 B`. Otherwise the largest binary unit up to `EB` with the format `0.##`. | **Verified** (`ByteSize.cs`, `ToString`, `samples/Docs/DocsCore.cs` printed `0 B` and `1.5 KB`) |

- **Threading or ordering:** a readonly value type with no shared state. All operations are pure. **Verified** (`ByteSize.cs`, convert to `readonly record struct` with expression-bodied members only).
- **Exceptions:** the explicit narrowing conversions can throw `OverflowException` only when the caller wraps them in `checked`. Otherwise they truncate. **Verified** (`ByteSize.cs`, `explicit operator int(ByteSize)` calls `(int)byteSize.Bytes` with no `checked`).
- **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `samples/Docs/DocsCore.cs` exercises the factories, every unit constant, alignment, offset, element count and text forms).

#### `ByteSize32`

```csharp
public readonly record struct ByteSize32(uint Value)
    : IByteSize<ByteSize32, uint>,
        IAssociativeArithmeticOperators<ByteSize32, uint, ByteSize32>,
        IAssociativeArithmeticOperators<ByteSize32, int, ByteSize32>
{
    public nuint Bytes { get; }
    public nuint Kilobytes { get; }
    public nuint Megabytes { get; }
    public nuint Gigabytes { get; }
}
```

- **Parameters:** `Value` is a `uint` byte count.
- **Returns:** the derived unit properties divide `Bytes` by the `ByteSize` constants.
- **Behavior:** a fixed 32-bit byte count for APIs that require one. Conversions with `ByteSize` are implicit in both directions, and the narrowing direction is wrapped in `checked`. The source comment says `ByteSize` should be preferred in client code. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize32`, `operator ByteSize32(ByteSize)` is `new(checked((uint)value.Value))`).

| Member group | Members | Behavior | Evidence |
| --- | --- | --- | --- |
| Constructors | `ByteSize32(uint Value)` | Primary constructor. | **Verified** (`ByteSize.cs`, declaration) |
| Convert | `implicit` to `ByteSize`, `implicit` from `ByteSize`, `implicit` to `int`, `explicit` from `int` (checked), `explicit` from `uint` | The `int` conversion truncates. The `ByteSize` conversion is checked, so a value above `uint.MaxValue` throws `OverflowException`. | **Verified** (`ByteSize.cs`, conversions, `samples/Docs/DocsCore.cs` printed `(ByteSize)size32 == 4096`) |
| Arithmetic | `+`, `-`, `*`, `/` for `(ByteSize32, ByteSize32)`, `(ByteSize32, uint)`, `(uint, ByteSize32)`, `(ByteSize32, int)`, `(int, ByteSize32)` and `*` with `ElementCount` in both orders | Operates on `Value` as `uint`. | **Verified** (`ByteSize.cs`, the operator block, `samples/Docs/DocsCore.cs` printed `+1024=5120` and `x2=8192`) |
| Raw pointer | `+` with `byte*` on the left | Advances by `Value` bytes. | **Verified** (`ByteSize.cs`, `operator +(byte*, ByteSize32)`) |
| Text | `ToString()` | Casts to `ByteSize` and formats there. The member is `[EditorBrowsable(EditorBrowsableState.Never)]`. | **Verified** (`ByteSize.cs`, `ToString`, `samples/Docs/DocsCore.cs` printed `text=4 KB`) |

- **Exceptions:** `implicit operator ByteSize32(ByteSize)` throws `OverflowException` above `uint.MaxValue`. `explicit operator ByteSize32(int)` throws `OverflowException` for a negative value. **Verified** (`ByteSize.cs`, `checked((uint)...)`).
- **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize32`, `samples/Docs/DocsCore.cs`).

#### `ByteSize64`

```csharp
public readonly record struct ByteSize64(ulong Value)
    : IByteSize<ByteSize64, ulong>,
        IAssociativeArithmeticOperators<ByteSize64, ulong, ByteSize64>,
        IAssociativeArithmeticOperators<ByteSize64, int, ByteSize64>
{
    public nuint Bytes { get; }
    public nuint Kilobytes { get; }
    public nuint Megabytes { get; }
    public nuint Gigabytes { get; }
}
```

- **Behavior:** the fixed 64-bit counterpart of `ByteSize32`. `Bytes` casts `Value` to `nuint`, so a value above the platform `nuint` width truncates on a 32-bit process. Conversions with `ByteSize` are implicit in both directions. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize64`, `Bytes => (nuint)Value`).
- **Member groups:** the same shape as `ByteSize32` with `ulong` in place of `uint`, including `+` with `byte*`, `*` with `ElementCount`, `ToString`, and `explicit` from `int` and `ulong`. **Verified** (`ByteSize.cs`, the `ByteSize64` operator block, `samples/Docs/DocsCore.cs` printed `x2=8192` and `viaIByteSize=4096`).

#### `ByteSizeExtensions`

```csharp
public static class ByteSizeExtensions
{
    public static ByteSize AlignTo<T1, T2>(this T1 value, T2 alignment)
        where T1 : IByteSize
        where T2 : IByteSize;
}
```

- **Parameters:** a byte size and an alignment, both only constrained to `IByteSize`, so the two may be different types.
- **Returns:** `(value.Bytes + alignment.Bytes - 1) & ~(alignment.Bytes - 1)`, a `ByteSize`.
- **Behavior:** rounds up to the next multiple of the alignment. An already aligned size is unchanged. A zero alignment returns zero bytes, because `~(0 - 1)` is zero. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `AlignTo`, `samples/Docs/DocsCore.cs` printed `aligned(13,16)=16`, `aligned(17,16)=32` and accepted a zero alignment).
- **Exceptions:** none. A non-power-of-two alignment produces a value that is not a multiple of the alignment, because the expression masks bits instead of dividing. **Verified** (`ByteSize.cs`, `AlignTo` body contains only the mask expression).

#### `ElementCount`

```csharp
[DebuggerDisplay("{Value}")]
public readonly record struct ElementCount
{
    public ElementCount(int value);
    public int Value { get; init; }

    public void Deconstruct(out int value);

    public static ElementCount Zero { get; }
    public static ElementCount One { get; }
}
```

- **Parameters:** `Value` is an `int` element count.
- **Returns:** `Value`, and the explicit `Deconstruct` that yields it.
- **Behavior:** the count companion to `ByteSize`. It converts implicitly from `int` and to `int`, `long`, `nint`, `float` and `double`. Every other numeric conversion is explicit and truncates through `int`. **Verified** (`Brutal.Core/Types/ElementCount.cs`, `ElementCount`, the conversion operators, `samples/Docs/DocsCore.cs` printed `count=1024` and `implicitCount.Value == 3`).

| Member group | Members | Behavior | Evidence |
| --- | --- | --- | --- |
| Convert in | `implicit` from `int`, `explicit` from `uint`, `ulong`, `long`, `nuint`, `nint`, `double`, `float` | Each casts to `int` in an unchecked context. | **Verified** (`ElementCount.cs`, conversions, `samples/Docs/DocsCore.cs` `ElementCount implicitCount = 3`) |
| Convert out | `implicit` to `int`, `long`, `nint`, `float`, `double`, `explicit` to `uint`, `nuint`, `ulong` | The `ulong` conversion routes through `nuint`, so a negative count becomes a large value. | **Verified** (`ElementCount.cs`, `operator ulong(ElementCount)` casts `(nuint)elementCount.Value`) |
| Arithmetic | `+`, `-`, `*`, `/` on two `ElementCount` values | Operates on `Value` as `int`. | **Verified** (`ElementCount.cs`, operators, `samples/Docs/DocsCore.cs` printed `(int)(implicitCount * 2) == 6`) |
| Factories | `Of(ElementCount)`, `Of(byte)`, `Of(int)`, `Of(uint)`, `Of(long)`, `Of(ulong)` | Wrap or cast the argument. The `uint` and `ulong` overloads cast to `int`. | **Verified** (`ElementCount.cs`, `Of` overloads, `samples/Docs/DocsCore.cs` `Of(5).Value == 5`) |
| Record members | `==`, `!=`, `Equals`, `GetHashCode`, `ToString` | Synthesized by the record declaration. | **Verified** (`ElementCount.cs`, `readonly record struct` with no manual equality members) |

- **Exceptions:** none of the conversions check their input. **Verified** (`ElementCount.cs`, every conversion is an unchecked cast).

#### `IByteSize`

```csharp
public interface IByteSize
{
    public nuint Bytes { get; }
    public nuint Kilobytes { get; }
    public nuint Megabytes { get; }
    public nuint Gigabytes { get; }
}
```

- **Returns:** the byte count and its derived binary units, all as `nuint`.
- **Behavior:** a read-only contract implemented by `ByteSize`, `ByteSize32` and `ByteSize64`. `ByteSizeExtensions.AlignTo` is constrained to it. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `IByteSize`, all three implementations, `samples/Docs/DocsCore.cs` read `view.Kilobytes == 4` through the interface).

#### `IByteSize<TSelf, TBackend>`

```csharp
public interface IByteSize<TSelf, TBackend> : IByteSize, IArithmeticOperators<TSelf, TSelf, TSelf>
    where TSelf : IByteSize<TSelf, TBackend>
    where TBackend : unmanaged, IUnsignedNumber<TBackend>
{
    public TBackend Value { get; }

    static abstract implicit operator TSelf(ByteSize value);
    static abstract explicit operator TSelf(TBackend value);
    static abstract explicit operator TSelf(int value);

    static abstract TSelf operator *(TSelf left, ElementCount right);
    static abstract TSelf operator *(ElementCount right, TSelf left);

    static abstract TSelf operator +(TSelf left, TBackend right);
    static abstract TSelf operator -(TSelf left, TBackend right);
    static abstract TSelf operator *(TSelf left, TBackend right);
    static abstract TSelf operator /(TSelf left, TBackend right);
    static abstract TSelf operator +(TBackend left, TSelf right);
    static abstract TSelf operator -(TBackend left, TSelf right);
    static abstract TSelf operator *(TBackend left, TSelf right);
    static abstract TSelf operator /(TBackend left, TSelf right);

    static abstract TSelf operator +(TSelf left, int right);
    static abstract TSelf operator -(TSelf left, int right);
    static abstract TSelf operator *(TSelf left, int right);
    static abstract TSelf operator /(TSelf left, int right);
    static abstract TSelf operator +(int left, TSelf right);
    static abstract TSelf operator -(int left, TSelf right);
    static abstract TSelf operator *(int left, TSelf right);
    static abstract TSelf operator /(int left, TSelf right);
}
```

- **Parameters:** `TBackend` is the fixed-width storage type, `uint` for `ByteSize32` and `ulong` for `ByteSize64`.
- **Returns:** every arithmetic member returns `TSelf`. The conversion from `ByteSize` is implicit, which lets a platform-sized size flow into a fixed-width one.
- **Behavior:** a static-abstract contract, not a runtime interface for boxing. The `IArithmeticOperators<TSelf, TSelf, TSelf>` base supplies the same-type operators, so `ByteSize32 + ByteSize32` is available through the interface. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `IByteSize<TSelf, TBackend>` and both implementations, `Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `IArithmeticOperators`).
- **Verified** (`Brutal.Core/Types/ByteSize.cs`, `IByteSize<TSelf, TBackend>`, `samples/Docs/DocsCore.cs` read the `MetaData.IByteSize` view of a `ByteSize64`).

#### `INullable`

```csharp
public interface INullable
{
    public bool IsNull();
}
```

- **Returns:** `true` when the instance holds no address or value.
- **Behavior:** a one-member contract for unmanaged wrappers. `Ptr`, `Ptr<T>`, `PtrPtr`, `PtrPtr<T>` and `ISpanLike` implement it. **Verified** (`Brutal.Core/Interfaces/INullable.cs`, `INullable`, `Brutal.Core/Pointers/Ptr.cs`, `Brutal.Core/Pointers/PtrOfT.cs`, `Brutal.Core/Pointers/PtrPtr.cs`, `Brutal.Core/Pointers/PtrPtrOfT.cs`).
- **Verified** (`Brutal.Core/Interfaces/INullable.cs`, `INullable`, `samples/Docs/DocsCore.cs` `nullPtr.IsNull()`).

#### `ISpanLike`

```csharp
public interface ISpanLike : INullable
{
    public Ptr Ptr { get; }
    public ElementCount Length { get; }
    public ByteSize Stride { get; }
    public bool IsEmpty { get; }

    public Span<T> AsSpan<T>()
        where T : unmanaged;
}
```

- **Returns:** an untyped pointer, an element count, a stride and an emptiness flag. `AsSpan<T>` returns a span of the requested element type.
- **Behavior:** the shared shape for a native block that can be viewed as a span. `ByteSize.Of<T>(T span) where T : ISpanLike, allows ref struct` accepts any implementation, including a `ref struct`. **Verified** (`Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike`, `Brutal.Core/Types/ByteSize.cs`, `Of<T>(T span)`, `samples/Docs/DocsCore.cs` printed `length=4 stride=4 bytes=16`).
- **Verified** (`Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike`, `samples/Docs/DocsCore.cs` `ByteSize.Of(block).Bytes == 16`).

#### `ISpanLike<T>`

```csharp
public interface ISpanLike<T> : ISpanLike
    where T : unmanaged
{
    public new Ptr<T> Ptr { get; }

    public Span<T> AsSpan();
}
```

- **Returns:** a typed `Ptr<T>` and a typed span.
- **Behavior:** narrows `ISpanLike` for a known element type. A type that implements both must implement `ISpanLike.Ptr` explicitly, because the two `Ptr` properties differ only by return type. **Verified** (`Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike<T>`, `samples/Docs/DocsCore.cs` `IntBlock` declares `public Ptr<int> Ptr` and `Ptr ISpanLike.Ptr`).
- **Verified** (`Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike<T>`, `samples/Docs/DocsCore.cs` `ByteSize.Of<IntBlock, int>(block) == 16`).

#### `NullableExtensions`

```csharp
public static class NullableExtensions
{
    public static bool IsNotNull<T>(this T nullable)
        where T : INullable;
}
```

- **Parameters:** any `INullable`, by value, so a struct receiver is copied.
- **Returns:** `!nullable.IsNull()`.
- **Behavior:** the negation of `INullable.IsNull()`. The receiver is not null-checked before the call. **Verified** (`Brutal.Core/Interfaces/INullable.cs`, `IsNotNull`, `samples/Docs/DocsCore.cs` `!nullPtr.IsNotNull()`).
- **Exceptions:** the call dereferences the receiver, so a `null` class implementation throws `NullReferenceException`. **Verified** (`INullable.cs`, `IsNotNull` calls `nullable.IsNull()` without a null test).

#### `Platform`

```csharp
public static class Platform
{
    public enum Family
    {
        Windows,
        Linux,
        MacOS,
    }

    public static readonly Family CurrentFamily;

    public static bool IsWindows { get; }
    public static bool IsLinux { get; }
    public static bool IsMacOS { get; }
    public static bool IsUnix { get; }

    static Platform();
}
```

- **Returns:** `IsWindows`, `IsLinux` and `IsMacOS` compare `CurrentFamily` to one member. `IsUnix` forwards to `PlatformFamilyExtensions.IsUnix`.
- **Behavior:** a static constructor reads `OperatingSystem.IsWindows()`, then `IsLinux()`, then `IsMacOS()`, and stores the first match. The enum has three members, so no other platform can be represented. **Verified** (`Brutal.Core/Platform.cs`, `Platform`, `Family`, the static constructor, `samples/Docs/DocsCore.cs` printed `Platform.CurrentFamily=Windows` and matched all three `OperatingSystem` predicates).
- **Exceptions:** the static constructor throws `PlatformNotSupportedException("Unsupported platform")` on a system where all three predicates are false. The exception surfaces as `TypeInitializationException` on first use. **Verified** (`Brutal.Core/Platform.cs`, the `else` branch throws before any member is assigned).
- **Verified** (`Brutal.Core/Platform.cs`, `Platform`, `samples/Docs/DocsCore.cs`).

#### `Platform.Family`

```csharp
public enum Family
{
    Windows,
    Linux,
    MacOS,
}
```

- **Behavior:** a nested, non-`[Flags]` enum with the implicit values 0, 1 and 2. It is the only member type of `Platform.CurrentFamily`. **Verified** (`Brutal.Core/Platform.cs`, `Family`).
- **Verified** (`Brutal.Core/Platform.cs`, `Platform.Family`, `samples/Docs/DocsCore.cs` printed `IsWindows=True`).

#### `PlatformFamilyExtensions`

```csharp
public static class PlatformFamilyExtensions
{
    public static bool IsUnix(this Platform.Family family);
}
```

- **Returns:** `true` for `Linux` and `MacOS`, `false` for `Windows`.
- **Behavior:** a single expression, `family is Platform.Family.Linux or Platform.Family.MacOS`. It is the implementation behind `Platform.IsUnix`. **Verified** (`Brutal.Core/Platform.cs`, `IsUnix`, `samples/Docs/DocsCore.cs` checked all three members).
- **Verified** (`Brutal.Core/Platform.cs`, `PlatformFamilyExtensions.IsUnix`).

### Namespace `Brutal.Attributes`

#### `FixedAttribute`

```csharp
[AttributeUsage(
    AttributeTargets.ReturnValue
        | AttributeTargets.Parameter
        | AttributeTargets.Field
        | AttributeTargets.Property
        | AttributeTargets.Interface
        | AttributeTargets.Class
        | AttributeTargets.Struct
)]
public sealed class FixedAttribute : Attribute { }
```

- **Behavior:** a marker with no members. The source comment says an analyzer uses it to check that a value is only used where its address is guaranteed fixed. **Unverified** (`Brutal.Core/Attributes.cs`, the `FixedAttribute` doc comment, no analyzer source in this checkout).
- **Targets:** the checkout and the pinned package declare seven attribute targets. **Verified** (`Brutal.Core/Attributes.cs`, `AttributeUsage` arguments, `samples/Docs/DocsCore.cs` printed `FixedAttribute targets=Class, Struct, Property, Field, Interface, Parameter, ReturnValue`).
- **Placement:** the attribute is applied in this library to the return value of `Ptr.AsSpan`, the return value of `Ptr<T>.AsSpan`, both `Span<T>` parameters of the `Ptr<T>` span conversions, and the `ReadOnlySpan<T>` parameter of `PointerExtensions.AsPtr`. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `AsSpan` return attribute, `Brutal.Core/Pointers/PtrOfT.cs`, `AsSpan` and the two span conversion parameters, `Brutal.Core/Pointers/PointerExtensions.cs`, `AsPtr`, `samples/Docs/DocsCore.cs` printed `[Fixed] placements: Ptr.AsSpan return=True Ptr<T>.AsSpan return=True PointerExtensions.AsPtr(ReadOnlySpan<T>)=True`).

#### `FixedWhenAttribute`

```csharp
[AttributeUsage(AttributeTargets.ReturnValue | AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class FixedWhenAttribute : Attribute
{
    public FixedWhenAttribute(string typeName);
    public FixedWhenAttribute(Type type);

    public string? TypeName { get; }
    public Type? Type { get; }
}
```

- **Parameters:** either the `nameof` a generic type parameter, or the `typeof` a concrete type or interface.
- **Returns:** `TypeName` holds the string form and `Type` holds the `Type` form. Exactly one is set per instance, because each constructor sets one and leaves the other `null`. **Verified** (`Brutal.Core/Attributes.cs`, both constructors and both properties).
- **Behavior:** the source comment says it behaves like `[Fixed]` only when the referenced type is itself fixed. The consuming analyzer is not in this checkout. **Unverified** (`Brutal.Core/Attributes.cs`, the `FixedWhenAttribute` doc comment).
- **Availability:** the type is present in the pinned `Ahwoo.Brutal.Core@2026.10.4` package. **Verified** (`Brutal.Core/Attributes.cs`, `FixedWhenAttribute`, restored package assembly).
- **Verified** (`Brutal.Core/Attributes.cs`, `FixedWhenAttribute`).

### Namespace `Brutal.Enums`

#### `BitMask<T>`

```csharp
[SuppressMessage("ReSharper", "StaticMemberInGenericType")]
public struct BitMask<T> : IEquatable<BitMask<T>>, IBitwiseOperators<BitMask<T>, BitMask<T>, BitMask<T>>
    where T : unmanaged, IBinaryInteger<T>, IUnsignedNumber<T>
{
    public static readonly int BitCount;
    public static readonly BitMask<T> Empty;
    public static readonly BitMask<T> Full;
    public static readonly string[] BitNames;

    public T Value { get; }

    public BitMask(byte bitIndex);
    public BitMask(Range bitRange);
    public BitMask(params ReadOnlySpan<byte> bitIndices);

    public static BitMask<T> FromMask(T mask);
    public static BitMask<T> FromBit(byte bitIndex);
}
```

- **Parameters:** `T` is the unsigned storage integer, so `BitCount` is `Unsafe.SizeOf<T>() * 8`. A `byte` constructor argument is a bit index and is shifted. A `T` argument to `FromMask` is already a mask and is not shifted.
- **Returns:** `Value` is the raw mask, which `Empty` sets to zero and `Full` sets to `T.AllBitsSet`.
- **Behavior:** a fixed-size bit set over an unsigned integer. `FromBit(n)` is `T.One << n`, while `new BitMask<T>(range)` sets every index in the range. **Verified** (`Brutal.Core/Enums/BitMask.cs`, `BitMask<T>`, `BitCount`, `Empty`, `Full`, `FromMask`, `FromBit`, the three constructors, `samples/Docs/DocsCore.cs` printed `range=6`, `(1, 2)`, `inversed=249` and `full=True`).

| Member group | Members | Behavior | Evidence |
| --- | --- | --- | --- |
| Indexers | `this[byte]`, `this[Index]`, `this[Range]` | Read through `Contains`. Write through `Set`. `Index` is offset from `BitCount`, so `^1` is the last bit. | **Verified** (`BitMask.cs`, indexers, `samples/Docs/DocsCore.cs` `rangeMask[1] && !rangeMask[0]`) |
| Operators | `\|`, `&`, `^`, `~` | Bitwise combination of the stored masks. | **Verified** (`BitMask.cs`, operators, `samples/Docs/DocsCore.cs` checked all four) |
| Test | `Contains(byte)`, `ContainsAll(BitMask<T>)`, `ContainsAny(BitMask<T>)` | `ContainsAll` is `(value & other) == other`, so it returns `true` for an empty `other`. `ContainsAny` is `(value & other) != 0`. | **Verified** (`BitMask.cs`, the three methods, `samples/Docs/DocsCore.cs` checked both mask forms) |
| Mutate | `Add(byte)`, `Remove(byte)`, `Set(byte, bool)`, and the `BitMask<T>` forms of the same names | Set or clear bits on the receiver and return `this`. The receiver is mutated only when it is a variable. A call on a readonly field or a temporary mutates the copy. | **Verified** (`BitMask.cs`, `Add`, `Remove`, `Set`, `samples/Docs/DocsCore.cs` printed `BitMask.Add mutates a local variable receiver in place` and `BitMask mutation on one copy leaves the other copy unchanged`) |
| State | `IsEmpty`, `IsFull`, `IsPow2`, `Inversed` | `IsPow2` is `T.IsPow2(value)`, so an empty mask is not a power of two. `Inversed` is `~value`. | **Verified** (`BitMask.cs`, properties, `samples/Docs/DocsCore.cs` `IsPow2` is false for two bits) |
| Single bit | `TryGetBitIndex(out byte)` | Returns `false` and writes `0` when the mask is not a power of two. Otherwise writes the trailing-zero count. | **Verified** (`BitMask.cs`, `TryGetBitIndex`, `Brutal.Core/Extensions/BitOperationsEx.cs`, `TryGetBitIndex`, `samples/Docs/DocsCore.cs` printed `singleIndex=3`) |
| Text | `ToString()` | `(empty)`, `(full)`, or the set bit indices in parentheses, comma separated. Results are cached in a `ConcurrentDictionary<T, string>`. | **Verified** (`BitMask.cs`, `ToString`, `ToStringCache`, `samples/Docs/DocsCore.cs` printed `(1, 2)`, `(empty)` and `(full)`) |
| Equality | `Equals`, `GetHashCode`, `==`, `!=` | Compares the stored mask. | **Verified** (`BitMask.cs`, equality region) |

- **Threading or ordering:** a value type with no mutable static state except the `ToString` cache, which is a `ConcurrentDictionary`. Two threads mutating the same variable race. **Verified** (`BitMask.cs`, `ToStringCache` is the only static mutable field).
- **Exceptions:** none of the members validate the bit index. An index of `BitCount` or more makes `T.One << index` wrap or produce zero in C# shift semantics. **Verified** (`BitMask.cs`, `BitMask(byte)` and `Set` have no range check).
- **Verified** (`Brutal.Core/Enums/BitMask.cs`, `BitMask<T>`, `samples/Docs/DocsCore.cs`).

#### `Enum<T>`

```csharp
[SuppressMessage("ReSharper", "StaticMemberInGenericType")]
public static class Enum<T>
    where T : unmanaged, Enum
{
    public static readonly int BitCount;
    public static readonly Type UnderlyingType;
    public static readonly T[] Values;
    public static readonly string[] Names;
    public static readonly int Count;
    public static readonly T MinValue, MaxValue;
    public static readonly (T value, string name)[] Pairs;

    public static T CreateTruncating(int value);

    public static readonly bool IsBitMask;
    public static readonly T KnownFlagsMask;
    public static readonly T[] BitValues;
    public static readonly T[] CompoundValues;
}
```

- **Parameters:** `T` is the enum type. `CreateTruncating` takes an `int`.
- **Returns:** the cached reflection data for `T`, and single-bit or compound value lists when `T` carries `[Flags]`.
- **Behavior:** `Values`, `Names` and `Pairs` come from `System.Enum.GetValues` and `GetNames`, which order members by value. `MinValue` and `MaxValue` read `Values[0]` and `Values[^1]`, and stay `default` when the enum has no members. `IsBitMask` tests for `FlagsAttribute`. `KnownFlagsMask` is the union of every declared value, and `default` for a non-flags enum. `BitValues` keeps the declared values that are powers of two. `CompoundValues` keeps the rest, which includes the zero value. **Verified** (`Brutal.Core/Enums/Enum.Info.cs`, `Enum<T>` and its static constructor, `samples/Docs/DocsCore.cs` printed `min=A max=C`, `knownFlags=All`, `bitValues=3`, `compoundValues=2`).
- **Behavior:** the generic form coexists with the non-generic `System.Enum`, because the arities differ. **Verified** (`Brutal.Core/Enums/Enum.Info.cs`, `public static class Enum<T>`, `samples/Docs/DocsCore.cs` calls both `Enum<Color>` and `Enum.TryFormat`).
- **Threading or ordering:** every member is a `static readonly` field filled in the static constructor, so the first access publishes all of them. **Verified** (`Enum.Info.cs`, field initializers and `static Enum()`).
- **Verified** (`Brutal.Core/Enums/Enum.Info.cs`, `Enum<T>`, `samples/Docs/DocsCore.cs`).

#### `EnumExtensions`

```csharp
public static class EnumExtensions
{
    extension<T>(ref T @this)
        where T : unmanaged, Enum
    {
        public T Add(T other);
        public T Remove(T other);
        public T Set(T other, bool enabled);
    }

    extension<T>(T @this)
        where T : unmanaged, Enum
    {
        public bool ContainsAll(T other);
        public bool ContainsAny(T other);
        public EnumMask<T> ToMask();
    }
}
```

- **Parameters:** a `[Flags]` enum value for the bit operations, and any enum value for `ToMask`.
- **Returns:** `Add`, `Remove` and `Set` return the updated value, `ContainsAll` and `ContainsAny` return `bool`, and `ToMask` returns an `EnumMask<T>`.
- **Behavior:** the `ref` receiver means `Add`, `Remove` and `Set` require an assignable receiver and also mutate it. `ContainsAll` is `(this & other) == other`, so an `other` of zero returns `true`. `ToMask` builds `new EnumMask<T>(this)`. **Verified** (`Brutal.Core/Enums/EnumExtensions.cs`, all six extension members, `samples/Docs/DocsCore.cs` printed `EnumExtensions.Add sets a flag on a [Flags] enum` and `EnumExtensions.ToMask wraps a non-flags enum value`).
- **Exceptions:** `ToMask` throws `TypeInitializationException` around `NotSupportedException` when `T` carries `[Flags]`, because the `EnumMask<T>` static constructor rejects flags enums. **Verified** (`EnumExtensions.cs`, `ToMask`, `Brutal.Core/Enums/EnumMask.cs`, static constructor, `samples/Docs/DocsCore.cs` printed `Perm is already a [Flags] enum!`).
- **Verified** (`Brutal.Core/Enums/EnumExtensions.cs`, `EnumExtensions`, `samples/Docs/DocsCore.cs`).

#### `EnumMask<T>`

```csharp
[SuppressMessage("ReSharper", "StaticMemberInGenericType")]
public struct EnumMask<T> : IEquatable<EnumMask<T>>, IBitwiseOperators<EnumMask<T>, EnumMask<T>, EnumMask<T>>
    where T : unmanaged, Enum
{
    public static readonly int BitCount;
    public static readonly EnumMask<T> Empty;
    public static readonly EnumMask<T> Full;
    public static readonly EnumMask<T> KnownFlags;
    public static readonly string[] BitNames;

    public EnumMask(T flag);
    public EnumMask(params ReadOnlySpan<T> flags);

    public static EnumMask<T> FromMask(T mask);
    public static EnumMask<T> FromFlag(T flag);

    public static implicit operator EnumMask<T>(T flag);
}
```

- **Parameters:** each enum value is a flag index. The mask bit is `1 << flag`, computed by the generated `ShiftLeft`. `FromMask` takes an already shifted mask and does not shift it again.
- **Returns:** there is no public `Value` property. Read the bits through the indexers and the predicates. **Verified** (`Brutal.Core/Enums/EnumMask.cs`, the private `_value` field and no public accessor, `samples/Docs/DocsCore.cs` builds masks through `FromFlag`, `Empty.Add` and `ToMask`).
- **Behavior:** turns a non-`[Flags]` enum into a bit set with one bit per declared flag value. `BitCount` is the underlying width in bits and `Full` is `~default(T)`. `KnownFlags` is built from `Enum<T>.Values`. **Verified** (`Brutal.Core/Enums/EnumMask.cs`, `EnumMask<T>`, `BitCount`, `Empty`, `Full`, `KnownFlags`, `samples/Docs/DocsCore.cs` printed `green=Green`, `greenBlue=Green, Blue`, `full=True`).

| Member group | Members | Behavior | Evidence |
| --- | --- | --- | --- |
| Indexers | `this[T flag]`, `this[EnumMask<T> mask]` | The flag form tests one bit. The mask form tests `ContainsAll`. | **Verified** (`EnumMask.cs`, indexers) |
| Operators | `\|`, `&`, `^`, `~` | Bitwise combination of the stored masks. | **Verified** (`EnumMask.cs`, operators, `samples/Docs/DocsCore.cs` checked intersection and inversion) |
| Test | `Contains(T)`, `ContainsAll`, `ContainsAny` | `Contains` is `ContainsAny(1 << flag)`. `ContainsAll` on an empty mask returns `true`. | **Verified** (`EnumMask.cs`, the three methods) |
| Mutate | `Add(T)`, `Remove(T)`, `Set(T, bool)` and the `EnumMask<T>` forms | Mutate the receiver and return `this`, as in `BitMask<T>`. | **Verified** (`EnumMask.cs`, `Add`, `Remove`, `Set`) |
| State | `IsEmpty`, `IsFull`, `IsPow2`, `Inversed` | `IsFull` compares against `~default(T)`. `IsPow2` counts the underlying raw mask. | **Verified** (`EnumMask.cs`, properties, `samples/Docs/DocsCore.cs` `TryGetSingleFlag` returned `Green`) |
| Single flag | `TryGetSingleFlag(out T flag)` | Returns the flag whose bit is the only one set. Writes `CreateTruncating(0)` when it returns `false`. | **Verified** (`EnumMask.cs`, `TryGetSingleFlag`) |
| Text | `ToString()` | `(empty)`, `(full)`, or the flag names separated by `, `. Unknown bits print their index. Results are cached per raw mask. | **Verified** (`EnumMask.cs`, `ToString`, `BitNames`, `samples/Docs/DocsCore.cs` printed `Green, Blue` and the `inversed` mask listing index `3` upward) |
| Equality | `Equals`, `GetHashCode`, `==`, `!=` | Compares the raw mask with `==` on `T`, which avoids boxing. | **Verified** (`EnumMask.cs`, equality region) |

- **Exceptions:** the static constructor throws `NotSupportedException` when `T` carries `[Flags]`, when `Enum<T>.MinValue` is negative, or when `Enum<T>.MaxValue` is greater than or equal to `BitCount`. The throw surfaces as `TypeInitializationException`, and every later use throws again. **Verified** (`EnumMask.cs`, the static constructor, `samples/Docs/DocsCore.cs` caught both the first and the later use).
- **Threading or ordering:** a value type with a `ConcurrentDictionary` text cache and no other shared state. **Verified** (`EnumMask.cs`, `ToStringCache`).
- **Verified** (`Brutal.Core/Enums/EnumMask.cs`, `EnumMask<T>`, `samples/Docs/DocsCore.cs`).

#### `EnumUtf8Ex`

```csharp
public static class EnumUtf8Ex
{
    extension(Enum)
    {
        public static bool TryFormat<T>(T value, Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format = default)
            where T : unmanaged, Enum;

        public static bool TryFormatUnconstrained<TEnum>(TEnum value, Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format = default);

        public static bool TryFormatUnconstrained<TEnum>(TEnum value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default);
    }
}
```

- **Parameters:** the enum value, a UTF-8 or UTF-16 destination, and a standard enum format string.
- **Returns:** `true` when the whole value fit, with the written length in the out parameter. `false` and a written length of zero when the destination is too small.
- **Behavior:** exposes `System.Enum.TryFormat` as `Enum.TryFormat` for a `Span<byte>` destination, and as the two `TryFormatUnconstrained` forms. The UTF-8 path formats into a 256-character stack buffer, and retries with a pooled array when the destination is larger. The UTF-16 unconstrained form calls the runtime method through `[UnsafeAccessor]`. **Verified** (`Brutal.Core/Enums/EnumFormatting.cs`, `EnumUtf8Ex`, both extension blocks, the `UnsafeAccessor` declaration, `samples/Docs/DocsCore.cs` printed `enum utf8: Blue` and accepted `Enum.TryFormat` and `Enum.TryFormatUnconstrained`).
- **Exceptions:** `TryFormatUnconstrained` throws `ArgumentException` when `typeof(TEnum).IsEnum` is false, which a caller can reach by passing a non-enum type argument explicitly. **Verified** (`EnumFormatting.cs`, both `TryFormatUnconstrained` bodies).
- **Verified** (`Brutal.Core/Enums/EnumFormatting.cs`, `EnumUtf8Ex`, `samples/Docs/DocsCore.cs`).

#### `EnumUtf8Extensions`

```csharp
public static class EnumUtf8Extensions
{
    public static bool TryFormat<T>(this T value, Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
        where T : unmanaged, Enum;
}
```

- **Parameters:** an enum value and a UTF-8 destination. `provider` is accepted and ignored.
- **Returns:** the result of `Enum.TryFormat(value, destination, out bytesWritten, format)`.
- **Behavior:** an instance-style wrapper over `Enum.TryFormat` for a `Span<byte>` destination, so generic code uses one call shape for enums. **Verified** (`Brutal.Core/Enums/EnumFormatting.cs`, `EnumUtf8Extensions.TryFormat`, `samples/Docs/DocsCore.cs` `Color.Blue.TryFormat(enumUtf8, out var enumBytes)`).
- **Verified** (`Brutal.Core/Enums/EnumFormatting.cs`, `EnumUtf8Extensions`).

### Namespace `Brutal.Enums.AdditionOperators`

#### `EnumAdditionOperators` (generated)

Documented under [Generated bindings](#generated-bindings).

### Namespace `Brutal.Extensions`

#### `BoolExtensions`

```csharp
public static class BoolExtensions
{
    public static bool TryFormat(this bool value, Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format = default);
    public static bool TryFormat(this bool value, Span<char> destination, out int charsWritten, StandardFormat format = default);
    public static bool TryFormat(this bool value, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default);
}
```

- **Parameters:** a `bool`, a destination, and a format symbol. `G` prints `True` and `False`. `l` prints `true` and `false`.
- **Returns:** `true` when the value fit, with the written length. `false` and zero when the destination is too small.
- **Behavior:** supplies the span formatting that `bool` does not implement through `ISpanFormattable` or `IUtf8SpanFormattable`. `bool` does declare a two-argument `TryFormat(Span<char>, out int)`, so a two-argument call binds to that instance method and only the three-argument call reaches this extension. The `Span<byte>` overload calls `Utf8Formatter.TryFormat` with `StandardFormat.Parse(format)`. The `Span<char>` overload with `ReadOnlySpan<char>` writes the text itself. **Verified** (`Brutal.Core/Types/BoolExtensions.cs`, `BoolExtensions`, `samples/Docs/DocsCore.cs` printed `formats a bool as UTF-16`, `formats a bool as UTF-8` and `bool implements neither ISpanFormattable nor IUtf8SpanFormattable on this runtime`).
- **Exceptions:** the `Span<char>` overload with `ReadOnlySpan<char>` throws `FormatException("Format specifier was invalid.")` for any symbol other than `G` or `l`. **Verified** (`BoolExtensions.cs`, `BadFormat` branch, `samples/Docs/DocsCore.cs` caught it for `X`).
- **Verified** (`Brutal.Core/Types/BoolExtensions.cs`, `BoolExtensions`, `samples/Docs/DocsCore.cs`).

#### `SpanExtensions`

```csharp
public static class SpanExtensions
{
    public static bool Contains<T>(this Span<T> span, T value) where T : unmanaged, Enum;
    public static unsafe bool Contains<T>(this ReadOnlySpan<T> span, T value) where T : unmanaged, Enum;
    public static bool TryCopyTo<T>(this ReadOnlySpan<T> value, Span<T> destination, out int elementsWritten);
}
```

- **Parameters:** an enum span and a value, or a source and destination span.
- **Returns:** `Contains` returns whether the value is present. `TryCopyTo` returns whether the copy succeeded and reports the element count written.
- **Behavior:** the `ReadOnlySpan<T>` overload dispatches on `sizeof(T)` and compares through a `Cast` to `byte`, `short`, `int` or `long`, which avoids the boxing `EqualityComparer` path. `TryCopyTo` reports the full source length on success and zero on failure. **Verified** (`Brutal.Core/Extensions/SpanExtensions.cs`, all three methods, `samples/Docs/DocsCore.cs` printed `contains=True copied=2` and took the zero path for a short destination).
- **Exceptions:** `Contains` on an enum whose size is not 1, 2, 4 or 8 bytes throws `NotSupportedException`. **Verified** (`SpanExtensions.cs`, the `_ =>` switch arm).
- **Verified** (`Brutal.Core/Extensions/SpanExtensions.cs`, `SpanExtensions`, `samples/Docs/DocsCore.cs`).

### Namespace `Brutal.Numerics`

#### `IArithmeticOperators<TSelf, TOther, TResult>`

```csharp
public interface IArithmeticOperators<TSelf, TOther, TResult>
    : IAdditionOperators<TSelf, TOther, TResult>,
        ISubtractionOperators<TSelf, TOther, TResult>,
        IMultiplyOperators<TSelf, TOther, TResult>,
        IDivisionOperators<TSelf, TOther, TResult>
    where TSelf : IArithmeticOperators<TSelf, TOther, TResult>?;
```

- **Behavior:** a composite of the four BCL arithmetic operator interfaces, all with the same signature `(TSelf, TOther) -> TResult`. It adds nothing beyond the four base interfaces. **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `IArithmeticOperators`).
- **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `IArithmeticOperators`).

#### `IAssociativeArithmeticOperators<TSelf, TOther, TResult>`

```csharp
public interface IAssociativeArithmeticOperators<TSelf, TOther, TResult> : IArithmeticOperators<TSelf, TOther, TResult>
    where TSelf : IAssociativeArithmeticOperators<TSelf, TOther, TResult>?
{
    static abstract TResult operator +(TOther left, TSelf right);
    static abstract TResult operator -(TOther left, TSelf right);
    static abstract TResult operator *(TOther left, TSelf right);
    static abstract TResult operator /(TOther left, TSelf right);

    static virtual TResult operator checked +(TOther left, TSelf right) => unchecked(left + right);
    static virtual TResult operator checked -(TOther left, TSelf right) => unchecked(left - right);
    static virtual TResult operator checked *(TOther left, TSelf right) => unchecked(left * right);
    static virtual TResult operator checked /(TOther left, TSelf right) => unchecked(left / right);
}
```

- **Parameters:** `TOther` is the scalar on either side, `TResult` the result type, which may equal `TSelf`.
- **Returns:** every member returns `TResult`.
- **Behavior:** adds the reversed operand order, so a generic `TOther + TSelf` compiles. `ByteSize` implements it for `nuint` and for `int`. The `checked` forms have default implementations that call the unchecked forms, so `checked` context does not add overflow detection unless an implementer overrides them. **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, the interface, `Brutal.Core/Types/ByteSize.cs`, the `ByteSize` declaration, `samples/Docs/DocsCore.cs` printed `4+4=8`, `4-4=4` for the reversed operand order).
- **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `IAssociativeArithmeticOperators`, `samples/Docs/DocsCore.cs`).

### Namespace `Brutal.Pointers`

#### `Ptr`

```csharp
public readonly unsafe struct Ptr(void* pointer) : INullable, IEquatable<Ptr>
{
    public void* Pointer { get; }

    public Ptr Offset(ByteSize byteOffset);
    [return: Fixed]
    public Span<TValueType> AsSpan<TValueType>(ElementCount length);
    public Ptr<TCastType> Cast<TCastType>() where TCastType : unmanaged;

    public bool IsNull();

    public static implicit operator Ptr(void* pointer);
    public static implicit operator void*(Ptr ptr);
    public static explicit operator Ptr(nint ptr);
    public static explicit operator nint(Ptr ptr);

    public bool Equals(Ptr other);
    public override bool Equals(object? obj);
    public override int GetHashCode();
    public static bool operator ==(Ptr left, Ptr right);
    public static bool operator !=(Ptr left, Ptr right);
}
```

- **Parameters:** an untyped address from a `void*`. `Offset` takes a byte count, not an element count.
- **Returns:** `AsSpan` returns a `Span<TValueType>` of the requested element type. `Cast` returns a typed pointer.
- **Behavior:** the untyped pointer wrapper. `Offset` advances a `byte*` by `byteOffset.Bytes`. `AsSpan` constructs the span directly from the raw address, so no bounds or lifetime check exists. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Ptr`, all members, `samples/Docs/DocsCore.cs` printed `Ptr.Offset(ByteSize) moves a byte count` and `Ptr.Offset(ByteSize) then Cast<int> reads the second element`).
- **Threading or ordering:** a readonly value type around one address. It carries no ownership and no lifetime tracking. **Verified** (`Ptr.cs`, single `void*` primary constructor parameter, no finalizer or dispose).
- **Exceptions:** none of the members validate the address. Dereferencing a null `Ptr` through `AsSpan` or `Cast` yields an address that faults on access. **Verified** (`Ptr.cs`, `IsNull`, `AsSpan`, `Cast`).
- **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Ptr`, `samples/Docs/DocsCore.cs`).

#### `Ptr<TValueType>`

```csharp
public readonly unsafe struct Ptr<TValueType>(TValueType* pointer) : INullable
    where TValueType : unmanaged
{
    public TValueType* Pointer { get; }
    public ref TValueType Value { get; }

    public Ptr<TValueType> Offset(ElementCount count);
    [return: Fixed]
    public Span<TValueType> AsSpan(ElementCount length);
    public Ptr AsPtr();
    public Ptr<TCastType> Cast<TCastType>() where TCastType : unmanaged;
    public bool IsNull();

    public ref TValueType this[int index] { get; }

    public static implicit operator Ptr(Ptr<TValueType> ptr);
    public static implicit operator Ptr<TValueType>(TValueType* pointer);
    public static implicit operator TValueType*(Ptr<TValueType> ptr);
    public static implicit operator void*(Ptr<TValueType> ptr);
    public static implicit operator Ptr<TValueType>([Fixed] ReadOnlySpan<TValueType> span);
    public static implicit operator Ptr<TValueType>([Fixed] Span<TValueType> span);
    public static explicit operator Ptr<TValueType>(nint ptr);
    public static explicit operator nint(Ptr<TValueType> ptr);
}
```

- **Parameters:** a typed address. `Offset` takes an element count, in contrast to `Ptr.Offset`, which takes a byte count.
- **Returns:** `Value` and the indexer return `ref TValueType`, so writes go straight to the block.
- **Behavior:** the typed pointer wrapper. The `Span<T>` conversions require the span to reference memory whose address does not move, which is what the `[Fixed]` parameter annotation records. The type defines no equality members, so two `Ptr<T>` values cannot be compared with `==`. **Verified** (`Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<TValueType>`, the `[Fixed]` parameters, `samples/Docs/DocsCore.cs` printed `offset1=20`, `bytesPerElement=4` and `span=4`).
- **Exceptions:** none of the members validate the address or the length. **Verified** (`PtrOfT.cs`, `AsSpan` constructs `new Span<TValueType>(Pointer, length)` with no check).
- **Verified** (`Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<TValueType>`, `samples/Docs/DocsCore.cs`).

#### `PtrPtr`

```csharp
public readonly unsafe struct PtrPtr(void** pointerPointer) : INullable
{
    public void** Pointer { get; }

    [return: Fixed]
    public Span<Ptr> AsSpan(ElementCount length);
    public Span<Ptr<T>> AsSpan<T>(ElementCount length) where T : unmanaged;
    public bool IsNull();

    public ref void* Value { get; }
    public Ptr this[int index] { get; set; }

    public static implicit operator PtrPtr(void** address);
    public static implicit operator void**(PtrPtr ptr);
    public static explicit operator PtrPtr(nint ptr);
    public static explicit operator nint(PtrPtr ptr);
}
```

- **Parameters:** a `void**`. The indexer takes a pointer index, not a byte index.
- **Returns:** the indexer returns `Ptr`. `AsSpan` returns `Span<Ptr>` or `Span<Ptr<T>>`.
- **Behavior:** a pointer to a pointer, used for output parameters and arrays of pointers. Both `AsSpan` overloads reinterpret the `void**` as an array of pointer wrappers. The implicit conversion is declared only for `void**`, so an `int**` needs an explicit cast to `void**` first. **Verified** (`Brutal.Core/Pointers/PtrPtr.cs`, `PtrPtr`, `samples/Docs/DocsCore.cs` printed `PtrPtr round-trips through the void** conversion` and `PtrPtr converts back to void**`).
- **Exceptions:** none of the members validate the address. **Verified** (`PtrPtr.cs`, every member dereferences or casts without a check).
- **Verified** (`Brutal.Core/Pointers/PtrPtr.cs`, `PtrPtr`, `samples/Docs/DocsCore.cs`).

#### `PtrPtr<TValueType>`

```csharp
public readonly unsafe struct PtrPtr<TValueType>(TValueType** address) : INullable
    where TValueType : unmanaged
{
    public TValueType** Pointer { get; }

    public Span<Ptr<TValueType>> AsSpan(ElementCount length);
    public bool IsNull();

    public ref TValueType* Value { get; }
    public Ptr<TValueType> this[int index] { get; set; }

    public static implicit operator PtrPtr<TValueType>(TValueType** address);
    public static implicit operator void**(PtrPtr<TValueType> ptr);
    public static implicit operator TValueType**(PtrPtr<TValueType> ptr);
    public static explicit operator PtrPtr<TValueType>(nint ptr);
    public static explicit operator nint(PtrPtr<TValueType> ptr);
}
```

- **Parameters:** a `TValueType**`.
- **Returns:** the indexer returns `Ptr<TValueType>`. `Value` returns `ref TValueType*`.
- **Behavior:** the typed form of `PtrPtr`. Unlike `PtrPtr`, the conversion from `TValueType**` is implicit. **Verified** (`Brutal.Core/Pointers/PtrPtrOfT.cs`, `PtrPtr<TValueType>`, `samples/Docs/DocsCore.cs` printed `PtrPtr<int> indexer and Value read the pointer`).
- **Verified** (`Brutal.Core/Pointers/PtrPtrOfT.cs`, `PtrPtr<TValueType>`, `samples/Docs/DocsCore.cs`).

### Namespace `Brutal.Pointers.Extensions`

#### `PointerExtensions`

```csharp
public static class PointerExtensions
{
    public static unsafe T* AsPointer<T>(this Span<T> span) where T : unmanaged;
    public static unsafe T* AsPointer<T>(this ReadOnlySpan<T> span) where T : unmanaged;
    public static unsafe Ptr<T> AsPtr<T>(this Span<T> span) where T : unmanaged;
    public static unsafe Ptr<T> AsPtr<T>([Fixed] this ReadOnlySpan<T> span) where T : unmanaged;
}
```

- **Parameters:** a span. The `ReadOnlySpan<T>` form of `AsPtr` carries `[Fixed]` on the parameter, the `Span<T>` forms do not.
- **Returns:** the address of the span's first element, as `T*` or `Ptr<T>`.
- **Behavior:** calls `Unsafe.AsPointer(ref MemoryMarshal.GetReference(span))`. The returned address is valid only while the underlying memory stays put. The source comment warns that a managed array can move during a garbage collection. **Unverified** (`Brutal.Core/Pointers/PointerExtensions.cs`, the `AsPointer` doc comment, the code performs no pinning).
- **Behavior:** an empty span returns the address produced by `GetReference`, which is not a dereferenceable address. **Verified** (`PointerExtensions.cs`, all four members call `MemoryMarshal.GetReference` with no length test).
- **Verified** (`Brutal.Core/Pointers/PointerExtensions.cs`, `PointerExtensions`, `samples/Docs/DocsCore.cs` printed `PointerExtensions.AsPointer returns the span address` and `PointerExtensions.AsPtr keeps the address`).

### Namespace `System.Numerics`

#### `BitOperationsEx`

```csharp
public static class BitOperationsEx
{
    extension(BitOperations)
    {
        public static bool TryGetBitIndex<T>(T mask, out byte index)
            where T : unmanaged, IBinaryInteger<T>;
    }
}
```

- **Parameters:** any binary integer mask.
- **Returns:** `true` and the bit index when the mask has one bit set. `false` and `0` otherwise.
- **Behavior:** tests `T.IsPow2(mask)` first, then writes `TrailingZeroCount` truncated to `byte`. An empty mask returns `false`, because zero is not a power of two. **Verified** (`Brutal.Core/Extensions/BitOperationsEx.cs`, `TryGetBitIndex`, `samples/Docs/DocsCore.cs` printed `systemBitIndex=3`).
- **Verified** (`Brutal.Core/Extensions/BitOperationsEx.cs`, `BitOperationsEx`, `samples/Docs/DocsCore.cs`).

### Namespace `System.Text.Unicode`

#### `Utf8Ex`

```csharp
public static class Utf8Ex
{
    extension(Utf8)
    {
        public static bool TryFormat<T>(T value, Span<byte> destination, out int bytesWritten, string? format = null, IFormatProvider? provider = null);
    }
}
```

- **Parameters:** any value, a UTF-8 destination, an optional format string and provider.
- **Returns:** `true` when the value fit, with the byte count. `false` and zero when it did not.
- **Behavior:** builds a `Utf8.TryWriteInterpolatedStringHandler`, appends the value with the format when one is given, then calls `Utf8.TryWrite` to obtain `bytesWritten`. A custom formatter, such as an enum, therefore takes the same path as an interpolated string. **Verified** (`Brutal.Core/Extensions/Utf8Ex.cs`, `TryFormat`, `samples/Docs/DocsCore.cs` printed `utf8=123->123 formatted=1.5->1.50` through `Utf8.TryFormat`).
- **Verified** (`Brutal.Core/Extensions/Utf8Ex.cs`, `Utf8Ex`, `samples/Docs/DocsCore.cs`).

## Generated bindings

Generator: `EnumArithmetic.tt`. The generated file header reads `// <auto-generated /> - edit EnumArithmetic.tt to modify`. The template itself is not present in this checkout. **Verified** (`Brutal.Core/Enums/EnumArithmetic.gen.cs` first line, `Brutal.Core/Enums/` listing has no `.tt` file).

Native source: none. The generated file is C# over `System.Runtime.CompilerServices.Unsafe` and `System.Numerics.BitOperations`, not a binding to a native library. **Verified** (`EnumArithmetic.gen.cs`, `using` directives and `BitCast` calls).

The file declares two static classes, `EnumOperators` in `Brutal.Enums` and `EnumAdditionOperators` in `Brutal.Enums.AdditionOperators`. Every operator is an extension operator on `T where T : unmanaged, Enum`, so it applies in generic code where the built-in enum operators are unavailable. Each operator dispatches on `sizeof(T)` or `GetEnumUnderlyingType()` and throws `NotSupportedException` for a width outside 1, 2, 4 and 8 bytes. **Verified** (`EnumArithmetic.gen.cs`, both classes and their `sizeof` dispatch).

#### `EnumOperators`

| Member | Signature | Behavior | Evidence |
| --- | --- | --- | --- |
| Equality | `operator ==(T a, T b)`, `operator !=(T a, T b)` | Compares the bit pattern through `BitCast` rather than `Equals`, which boxes. Signed and unsigned values of the same width compare identically. | **Verified** (`EnumArithmetic.gen.cs`, both operators, `samples/Docs/DocsCore.cs` `EqualTo(Color.Blue, Color.Blue)`) |
| Ordering | `operator <`, `>`, `<=`, `>=` | Casts through the declared underlying type, so a signed enum compares as signed and an unsigned one as unsigned. | **Verified** (`EnumArithmetic.gen.cs`, the four operators, `samples/Docs/DocsCore.cs` `LessThan(Perm.Read, Perm.Execute)`) |
| Bitwise | `operator \|`, `&`, `^`, `~` | Operates on the raw bit pattern of the width. `~` flips every bit of the width, so `~Color.Red` reads as `-1`. | **Verified** (`EnumArithmetic.gen.cs`, the four operators, `samples/Docs/DocsCore.cs` printed `-1` for `Invert(Color.Red)`) |
| Step | `operator ++`, `--` | Adds or subtracts one in the raw width. | **Verified** (`EnumArithmetic.gen.cs`, both operators) |
| Convert | `static T CreateTruncating(int value)`, `int ToIntTruncating()` | Wraps and truncates through `BitCast` with no range check. | **Verified** (`EnumArithmetic.gen.cs`, both members, `samples/Docs/DocsCore.cs` `Union(Perm.Read, Perm.Write).ToIntTruncating() == 3`) |
| Mask | `T ShiftLeft()` | Returns `1 << value` in the enum's own type, so a flag value becomes its mask bit. | **Verified** (`EnumArithmetic.gen.cs`, `ShiftLeft`, `samples/Docs/DocsCore.cs` printed `((Color)2).ShiftLeft().ToIntTruncating() == 4`) |
| Single bit | `bool IsPow2 { get; }`, `bool TryGetBitIndex(out byte index)` | Delegates to `BitOperations.IsPow2` and `BitOperations.TryGetBitIndex` on the raw width. | **Verified** (`EnumArithmetic.gen.cs`, both members, `samples/Docs/DocsCore.cs` printed `enumBitIndex=2`) |

- **Exceptions:** every operator ends in `throw new NotSupportedException(...)` for a width outside 1, 2, 4 and 8 bytes. **Verified** (`EnumArithmetic.gen.cs`, the final `throw` in each member).
- **Verified** (`Brutal.Core/Enums/EnumArithmetic.gen.cs`, `EnumOperators`, `samples/Docs/DocsCore.cs`).

#### `EnumAdditionOperators`

```csharp
namespace Brutal.Enums.AdditionOperators
{
    public static class EnumAdditionOperators
    {
        extension<T>(T) where T : unmanaged, Enum
        {
            public static T operator +(T a, T b);
            public static T operator -(T a, T b);
        }
    }
}
```

- **Behavior:** binary addition and subtraction on two values of the same enum type, for generic code. The source comment says the pair is not meant for non-generic code, where an enum only operates with its underlying type. **Verified** (`EnumArithmetic.gen.cs`, `EnumAdditionOperators`, the operator doc comments, `samples/Docs/DocsCore.cs` printed `generated operator + adds two enum values in generic code`).
- **Behavior:** the operators live in `Brutal.Enums.AdditionOperators`, a different namespace from `EnumOperators`. Generic code that wants `+` or `-` must import it, because extension operators are found through the namespaces in scope. **Verified** (`EnumArithmetic.gen.cs`, the two `namespace` declarations, `samples/Docs/DocsCore.cs` imports `Brutal.Enums.AdditionOperators` for its two addition assertions).
- **Verified** (`Brutal.Core/Enums/EnumArithmetic.gen.cs`, `EnumAdditionOperators`).

## Skipped public types

| Type | Reason |
| --- | --- |
| Compiler-generated extension containers, named `<G>$…` and `<M>$…` under `Brutal.Enums`, `Brutal.Enums.AdditionOperators`, `System.Numerics` and `System.Text.Unicode` | Emitted by the compiler for the `extension` blocks in `EnumExtensions`, `EnumOperators`, `EnumAdditionOperators`, `EnumUtf8Ex`, `BitOperationsEx` and `Utf8Ex`. They declare no source-level API and are not callable directly. **Verified** (`Brutal.Core/Enums/EnumExtensions.cs` uses `extension<T>(...)` blocks, reflection over the restored `Brutal.Core.dll` lists the generated names) |

## Full type index

37 public source-level types. The nested `Platform.Family` is listed with its declaring type.

| Type | Namespace | Kind | Source |
| --- | --- | --- | --- |
| [`Bool32`](#bool32) | `Brutal` | struct | `Brutal.Core/Types/Bool32.cs` |
| [`Bool8`](#bool8) | `Brutal` | struct | `Brutal.Core/Types/Bool8.cs` |
| [`ByteSize`](#bytesize) | `Brutal` | readonly record struct | `Brutal.Core/Types/ByteSize.cs` |
| [`ByteSize32`](#bytesize32) | `Brutal` | readonly record struct | `Brutal.Core/Types/ByteSize.cs` |
| [`ByteSize64`](#bytesize64) | `Brutal` | readonly record struct | `Brutal.Core/Types/ByteSize.cs` |
| [`ByteSizeExtensions`](#bytesizeextensions) | `Brutal` | static class | `Brutal.Core/Types/ByteSize.cs` |
| [`ElementCount`](#elementcount) | `Brutal` | readonly record struct | `Brutal.Core/Types/ElementCount.cs` |
| [`IByteSize`](#ibytesize) | `Brutal` | interface | `Brutal.Core/Types/ByteSize.cs` |
| [`IByteSize<TSelf, TBackend>`](#ibytesizetself-tbackend) | `Brutal` | interface | `Brutal.Core/Types/ByteSize.cs` |
| [`INullable`](#inullable) | `Brutal` | interface | `Brutal.Core/Interfaces/INullable.cs` |
| [`ISpanLike`](#ispanlike) | `Brutal` | interface | `Brutal.Core/Interfaces/ISpanLike.cs` |
| [`ISpanLike<T>`](#ispanliket) | `Brutal` | interface | `Brutal.Core/Interfaces/ISpanLike.cs` |
| [`NullableExtensions`](#nullableextensions) | `Brutal` | static class | `Brutal.Core/Interfaces/INullable.cs` |
| [`Platform`](#platform) | `Brutal` | static class | `Brutal.Core/Platform.cs` |
| [`Platform.Family`](#platformfamily) | `Brutal` | enum | `Brutal.Core/Platform.cs` |
| [`PlatformFamilyExtensions`](#platformfamilyextensions) | `Brutal` | static class | `Brutal.Core/Platform.cs` |
| [`FixedAttribute`](#fixedattribute) | `Brutal.Attributes` | sealed class | `Brutal.Core/Attributes.cs` |
| [`FixedWhenAttribute`](#fixedwhenattribute) | `Brutal.Attributes` | sealed class | `Brutal.Core/Attributes.cs` |
| [`BitMask<T>`](#bitmaskt) | `Brutal.Enums` | struct | `Brutal.Core/Enums/BitMask.cs` |
| [`Enum<T>`](#enumt) | `Brutal.Enums` | static class | `Brutal.Core/Enums/Enum.Info.cs` |
| [`EnumExtensions`](#enumextensions) | `Brutal.Enums` | static class | `Brutal.Core/Enums/EnumExtensions.cs` |
| [`EnumMask<T>`](#enummaskt) | `Brutal.Enums` | struct | `Brutal.Core/Enums/EnumMask.cs` |
| [`EnumOperators`](#enumoperators) | `Brutal.Enums` | static class, generated | `Brutal.Core/Enums/EnumArithmetic.gen.cs` |
| [`EnumUtf8Ex`](#enumutf8ex) | `Brutal.Enums` | static class | `Brutal.Core/Enums/EnumFormatting.cs` |
| [`EnumUtf8Extensions`](#enumutf8extensions) | `Brutal.Enums` | static class | `Brutal.Core/Enums/EnumFormatting.cs` |
| [`EnumAdditionOperators`](#enumadditionoperators) | `Brutal.Enums.AdditionOperators` | static class, generated | `Brutal.Core/Enums/EnumArithmetic.gen.cs` |
| [`BoolExtensions`](#boolextensions) | `Brutal.Extensions` | static class | `Brutal.Core/Types/BoolExtensions.cs` |
| [`SpanExtensions`](#spanextensions) | `Brutal.Extensions` | static class | `Brutal.Core/Extensions/SpanExtensions.cs` |
| [`IArithmeticOperators<TSelf, TOther, TResult>`](#iarithmeticoperatorstself-tother-tresult) | `Brutal.Numerics` | interface | `Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs` |
| [`IAssociativeArithmeticOperators<TSelf, TOther, TResult>`](#iassociativearithmeticoperatorstself-tother-tresult) | `Brutal.Numerics` | interface | `Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs` |
| [`Ptr`](#ptr) | `Brutal.Pointers` | readonly struct | `Brutal.Core/Pointers/Ptr.cs` |
| [`Ptr<TValueType>`](#ptrtvaluetype) | `Brutal.Pointers` | readonly struct | `Brutal.Core/Pointers/PtrOfT.cs` |
| [`PtrPtr`](#ptrptr) | `Brutal.Pointers` | readonly struct | `Brutal.Core/Pointers/PtrPtr.cs` |
| [`PtrPtr<TValueType>`](#ptrptrtvaluetype) | `Brutal.Pointers` | readonly struct | `Brutal.Core/Pointers/PtrPtrOfT.cs` |
| [`PointerExtensions`](#pointerextensions) | `Brutal.Pointers.Extensions` | static class | `Brutal.Core/Pointers/PointerExtensions.cs` |
| [`BitOperationsEx`](#bitoperationsex) | `System.Numerics` | static class | `Brutal.Core/Extensions/BitOperationsEx.cs` |
| [`Utf8Ex`](#utf8ex) | `System.Text.Unicode` | static class | `Brutal.Core/Extensions/Utf8Ex.cs` |

The library is hand-written apart from `EnumArithmetic.gen.cs`, so it has no generated type index and no enum appendix. The only source-declared enum is `Platform.Family` with the members `Windows`, `Linux` and `MacOS`, in the order declared. **Verified** (`Brutal.Core/Platform.cs`, `Family`, `Brutal.Core/` listing).

## Inferences

None.
