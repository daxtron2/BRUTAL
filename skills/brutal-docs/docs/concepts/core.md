# Core

**Subsystem:** `core`
**Libraries:** `Brutal.Core` (`Brutal`, `Brutal.Attributes`, `Brutal.Enums`, `Brutal.Enums.AdditionOperators`, `Brutal.Extensions`, `Brutal.Numerics`, `Brutal.Pointers`, `Brutal.Pointers.Extensions`, `System.Numerics`, `System.Text.Unicode`)
**Sample:** [`samples/Docs/DocsCore.cs`](../../samples/Docs/DocsCore.cs) pinned to `Ahwoo.Brutal.Core@2026.10.4`

**Package differences:** Pinned `Ahwoo.Brutal.Core@2026.10.4`: none found. The type list and both attribute usage targets match.

**Verification scope:** both (source and `Ahwoo.Brutal.Core@2026.10.4`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Core` defines the value types the other libraries pass across their own boundaries: byte sizes, element counts, unmanaged pointers, bit masks, ABI booleans and a platform check. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `Brutal.Core/Types/ElementCount.cs`, `ElementCount`, `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<TValueType>`, `Brutal.Core/Enums/BitMask.cs`, `BitMask<T>`, `Brutal.Core/Types/Bool8.cs`, `Bool8`, `Brutal.Core/Platform.cs`, `Platform`).

Byte counts and element counts are separate types with separate arithmetic. `Ptr.Offset` takes a `ByteSize` and `Ptr<T>.Offset` takes an `ElementCount`, so a call site names the unit it means. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Offset`, `Brutal.Core/Pointers/PtrOfT.cs`, `Offset`, `samples/Docs/DocsCore.cs` printed `bytesPerElement=4` for an `int` pointer).

The library declares `[Fixed]` and `[FixedWhen]` in `Brutal.Attributes`. `[Fixed]` is placed on the `AsSpan` return values of `Ptr` and `Ptr<T>`, on both span parameters of the `Ptr<T>` span conversions, and on the `ReadOnlySpan<T>` parameter of `PointerExtensions.AsPtr`. **Verified** (`Brutal.Core/Attributes.cs`, both attribute declarations, `Brutal.Core/Pointers/Ptr.cs`, `AsSpan`, `Brutal.Core/Pointers/PtrOfT.cs`, `AsSpan` and both conversions, `Brutal.Core/Pointers/PointerExtensions.cs`, `AsPtr`, `samples/Docs/DocsCore.cs` printed the three placements).

The source comments describe the attributes as markers for an analyzer that checks fixed-address usage. No analyzer source is in this repository. **Unverified** (`Brutal.Core/Attributes.cs`, both attribute doc comments). The restored package still ships `Brutal.Core.Analyzers.dll` and `Brutal.Core.CodeFixes.dll` under `analyzers/dotnet/cs`. **Verified** (restored package layout for `Ahwoo.Brutal.Core@2026.10.4`).

The arithmetic interfaces in `Brutal.Numerics` let generic code multiply or add a size without naming its concrete type. `ByteSize` implements them for `nuint` and for `int`. **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `IAssociativeArithmeticOperators`, `Brutal.Core/Types/ByteSize.cs`, the `ByteSize` declaration, `samples/Docs/DocsCore.cs` printed `4+4=8` through a generic method).

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Platform` | `Brutal` | One-shot platform family check with `Windows`, `Linux` and `MacOS`. | **Verified** (`Brutal.Core/Platform.cs`, `Platform`, `samples/Docs/DocsCore.cs` printed `Platform.CurrentFamily=Windows`) |
| `ByteSize` | `Brutal` | Platform-sized byte count with binary unit constants, alignment and type-size helpers. | **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize`, `samples/Docs/DocsCore.cs` printed `1024xint=4096`) |
| `ByteSize32`, `ByteSize64` | `Brutal` | Fixed 32-bit and 64-bit byte counts for ABI boundaries. | **Verified** (`Brutal.Core/Types/ByteSize.cs`, `ByteSize32`, `ByteSize64`, `samples/Docs/DocsCore.cs` printed `value=4096` for both) |
| `ElementCount` | `Brutal` | `int` element count, the companion type for strides. | **Verified** (`Brutal.Core/Types/ElementCount.cs`, `ElementCount`, `samples/Docs/DocsCore.cs` printed `count=1024`) |
| `Bool8`, `Bool32` | `Brutal` | Booleans stored as one byte or four bytes. | **Verified** (`Brutal.Core/Types/Bool8.cs`, `Bool8`, `Brutal.Core/Types/Bool32.cs`, `Bool32`, `samples/Docs/DocsCore.cs` printed `size=1` and `size=4`) |
| `Ptr`, `Ptr<TValueType>` | `Brutal.Pointers` | Untyped and typed non-owning pointer wrappers. | **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Ptr`, `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<TValueType>`, `samples/Docs/DocsCore.cs` printed `Ptr: value=10 [2]=30`) |
| `PtrPtr`, `PtrPtr<TValueType>` | `Brutal.Pointers` | Pointer-to-pointer wrappers for output parameters and pointer arrays. | **Verified** (`Brutal.Core/Pointers/PtrPtr.cs`, `Brutal.Core/Pointers/PtrPtrOfT.cs`, `samples/Docs/DocsCore.cs` printed `PtrPtr<int>` checks) |
| `BitMask<T>`, `EnumMask<T>` | `Brutal.Enums` | Bit sets over an unsigned integer and over a non-`[Flags]` enum. | **Verified** (`Brutal.Core/Enums/BitMask.cs`, `Brutal.Core/Enums/EnumMask.cs`, `samples/Docs/DocsCore.cs` printed `range=6` and `greenBlue=Green, Blue`) |
| `Enum<T>`, `EnumExtensions`, `EnumOperators` | `Brutal.Enums` | Cached enum metadata, mutation helpers and the generated generic operators. | **Verified** (`Brutal.Core/Enums/Enum.Info.cs`, `Enum<T>`, `Brutal.Core/Enums/EnumExtensions.cs`, `Brutal.Core/Enums/EnumArithmetic.gen.cs`, `EnumOperators`, `samples/Docs/DocsCore.cs` printed `bitValues=3`) |
| `FixedAttribute`, `FixedWhenAttribute` | `Brutal.Attributes` | Attribute declarations, with `[Fixed]` placed on pointer and span members. | **Verified** (`Brutal.Core/Attributes.cs`, both attributes, `samples/Docs/DocsCore.cs` printed `[Fixed] placements: Ptr.AsSpan return=True Ptr<T>.AsSpan return=True PointerExtensions.AsPtr(ReadOnlySpan<T>)=True`) |
| `IArithmeticOperators`, `IAssociativeArithmeticOperators` | `Brutal.Numerics` | Static-abstract arithmetic contracts for sizes. | **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `samples/Docs/DocsCore.cs` printed `4+4=8`) |
| `INullable`, `ISpanLike` | `Brutal` | Null and span contracts shared by pointer and view types. | **Verified** (`Brutal.Core/Interfaces/INullable.cs`, `Brutal.Core/Interfaces/ISpanLike.cs`, `samples/Docs/DocsCore.cs` printed `ISpanLike: length=4 stride=4 bytes=16`) |

## Lifecycle

1. Read the platform. `Platform.CurrentFamily` is filled once by the static constructor, and the three `Is*` properties and `PlatformFamilyExtensions.IsUnix` read it. **Verified** (`Brutal.Core/Platform.cs`, `Platform`, `samples/Docs/DocsCore.cs` matched all predicates against `OperatingSystem`).
2. Size the work. `ByteSize.Of<T>()` returns the size of one element, `ByteSize.Of<T>(ElementCount)` multiplies it, and `ElementCount` carries the count separately. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `Of<T>()`, `Of<T>(ElementCount)`, `samples/Docs/DocsCore.cs` printed `int=4 1024xint=4096 count=1024`).
3. Wrap the address. A raw `T*` converts implicitly to `Ptr<T>`, and `Ptr<T>` converts implicitly to `Ptr`. Both wrappers answer `IsNull()`. **Verified** (`Brutal.Core/Pointers/PtrOfT.cs`, implicit conversions, `AsPtr`, `samples/Docs/DocsCore.cs` printed `Ptr<int>.AsPtr keeps the address`).
4. Move through the block. `Ptr.Offset(ByteSize)` advances by bytes and `Ptr<T>.Offset(ElementCount)` advances by elements. `Cast<T>` reinterprets the address without touching memory. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Offset`, `Cast`, `Brutal.Core/Pointers/PtrOfT.cs`, `Offset`, `Cast`, `samples/Docs/DocsCore.cs` printed `offset1=20 bytesPerElement=4`).
5. View as a span. `AsSpan` on `Ptr` and `Ptr<T>` returns a `Span<T>` over the address, and both are marked `[Fixed]` on the return value. `PointerExtensions.AsPtr` and `AsPointer` go the other way, from a span to an address. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `AsSpan`, `Brutal.Core/Pointers/PtrOfT.cs`, `AsSpan`, `Brutal.Core/Pointers/PointerExtensions.cs`, `samples/Docs/DocsCore.cs` printed `span=4` and the `[Fixed]` placements).
6. Represent flags. `BitMask<T>` sets bits by index over an unsigned integer. `EnumMask<T>` sets one bit per enum value. The generated `EnumOperators` supplies `|`, `&`, `^`, `~`, comparison and `ShiftLeft` for generic enum code. **Verified** (`Brutal.Core/Enums/BitMask.cs`, `Brutal.Core/Enums/EnumMask.cs`, `Brutal.Core/Enums/EnumArithmetic.gen.cs`, `EnumOperators`, `samples/Docs/DocsCore.cs` printed `inversed=249` and `green=Green`).
7. Discard. All of these are value types, and the pointer and size types hold no ownership. They never free memory and they do not implement `IDisposable`. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Brutal.Core/Pointers/PtrOfT.cs`, `Brutal.Core/Types/ByteSize.cs`, `readonly struct` declarations with no `IDisposable` and no finalizer).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Consumed by | `Brutal.Memory` stores `Ptr<T>` and implements `INullable` on its owner type. | **Verified** (`Brutal.Memory/PtrOwner.cs`, `PtrOwner<TValueType> : IDisposable, INullable`) |
| Consumed by | `Brutal.Collections` sizes native lists with `ByteSize` and stores their blocks as `Ptr`. | **Verified** (`Brutal.Collections/NativeList/NativeList.cs`, `using Brutal.Pointers`, `Brutal.Collections/NativeList/NativeListOfT.cs`) |
| Consumed by | `Brutal.Strings` sizes a `ref struct` buffer with `ByteSize` and `ElementCount`. | **Verified** (`Brutal.Strings/RefString8Array.cs`, `RefString8Array(ElementCount length, ByteSize numBytes)`) |
| Consumed by | `Brutal.Interop` builds its handle interface on `INullable`. | **Verified** (`Brutal.Interop/IInteropHandle.cs`, `IInteropHandle<THandle, out TSelf> : INullable`) |
| Consumed by | `Brutal.Texture.Abstractions` imports `Brutal.Pointers`, and the generated `Brutal.Ktx` bindings import `Brutal.Pointers.Extensions`. | **Verified** (`Brutal.Texture.Abstractions/ITextureImplementations/GenericTexture.cs`, `using Brutal.Pointers`, `Brutal.Ktx/Generated/KtxTexture.gen.cs`, `using Brutal.Pointers.Extensions`) |
| Consumes | Nothing. No file in `Brutal.Core/` imports a `Brutal.*` namespace outside this library. | **Verified** (`grep "using Brutal"` over `Brutal.Core/**`: only `Brutal.Attributes`, `Brutal.Enums`, `Brutal.Extensions`, `Brutal.Numerics` and `Brutal.Pointers`, all declared inside this library) |

The pages for the consuming subsystems exist: [memory](../concepts/memory.md), [collections](../concepts/collections.md), [strings](../concepts/strings.md), [interop](../concepts/interop.md).

## Constraints and gotchas

- `Ptr.Offset` takes a `ByteSize` and `Ptr<T>.Offset` takes an `ElementCount`. Passing the wrong unit compiles only after a conversion, and the two moves differ by the element size. **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Offset(ByteSize)`, `Brutal.Core/Pointers/PtrOfT.cs`, `Offset(ElementCount)`, `samples/Docs/DocsCore.cs` printed `bytesPerElement=4`).
- `PtrPtr` converts implicitly only from `void**`. An `int**` needs a cast to `void**` first, while `PtrPtr<int>` accepts the typed pointer directly. **Verified** (`Brutal.Core/Pointers/PtrPtr.cs`, `operator PtrPtr(void**)`, `Brutal.Core/Pointers/PtrPtrOfT.cs`, `operator PtrPtr<TValueType>(TValueType**)`, `samples/Docs/DocsCore.cs` builds `PtrPtr` from a `void**`).
- `Ptr<TValueType>` declares no equality members, so `==` does not compile for two typed pointers. `Ptr` does declare them. Compare through `(nint)` or use `AsPtr()`. **Verified** (`Brutal.Core/Pointers/PtrOfT.cs` has no equality region, `Brutal.Core/Pointers/Ptr.cs` declares `Equals` and `==`).
- `PointerExtensions.AsPointer` and `AsPtr` do not pin the span. A span over a managed array can move during a collection. The source comment states the risk. **Unverified** (`Brutal.Core/Pointers/PointerExtensions.cs`, the doc comments, the code calls `Unsafe.AsPointer` with no `fixed`).
- `EnumMask<T>` refuses a `[Flags]` enum, a negative minimum value and a maximum value at or above the bit width. The check runs in the static constructor, so the failure arrives as `TypeInitializationException` and every later use throws again. **Verified** (`Brutal.Core/Enums/EnumMask.cs`, the static constructor, `samples/Docs/DocsCore.cs` caught the first throw and the later use).
- `EnumMask<T>` exposes no `Value` property. `BitMask<T>` does. Read an `EnumMask<T>` through `Contains`, the indexers and `ToString`. **Verified** (`Brutal.Core/Enums/EnumMask.cs`, private `_value` with no accessor, `Brutal.Core/Enums/BitMask.cs`, `Value`).
- `BitMask<T>` and `EnumMask<T>` mutate `this` and also return it, so a call on a variable changes the variable, and a call on a copy leaves the original alone. **Verified** (`Brutal.Core/Enums/BitMask.cs`, `Add`, `Remove`, `Set`, `Brutal.Core/Enums/EnumMask.cs`, the same names, `samples/Docs/DocsCore.cs` printed `BitMask.Add mutates a local variable receiver in place`).
- `ByteSizeExtensions.AlignTo` masks bits instead of dividing, so it assumes a power-of-two alignment. A zero alignment returns zero bytes. **Verified** (`Brutal.Core/Types/ByteSize.cs`, `AlignTo`, `samples/Docs/DocsCore.cs` printed `AlignTo with a zero alignment returns zero bytes`).
- `Enum<T>.CompoundValues` also contains the zero value, because zero is not a power of two. A `[Flags]` enum with a `None = 0` member therefore reports one more compound value than its named compound members. **Verified** (`Brutal.Core/Enums/Enum.Info.cs`, `ComputeBitValues`, `samples/Docs/DocsCore.cs` printed `compoundValues=2` for `None` and `All`).
- `Enum<T>.MinValue` and `MaxValue` are read from the sorted `Values` array, so they follow value order and not declaration order. An enum with no members leaves both at `default`. **Verified** (`Brutal.Core/Enums/Enum.Info.cs`, the static constructor, `samples/Docs/DocsCore.cs` printed `min=A max=C` for members declared `C`, `A`, `B`).
- The `checked` operators on `IAssociativeArithmeticOperators` have default bodies that call the unchecked operators, so a `checked` context adds no overflow detection unless the implementer overrides them. **Verified** (`Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, the four `static virtual` bodies).
- `BoolExtensions` declares two `Span<char>` overloads that differ only in the optional format parameter, so a three-argument call is ambiguous between them. Pass the format argument. **Verified** (`Brutal.Core/Types/BoolExtensions.cs`, `TryFormat(bool, Span<char>, out int, StandardFormat)` and `TryFormat(bool, Span<char>, out int, ReadOnlySpan<char>)`).
- `bool` declares a two-argument `TryFormat(Span<char>, out int)` on this runtime but implements neither `ISpanFormattable` nor `IUtf8SpanFormattable`, so the library extension is reached only when a format argument is supplied. **Verified** (`samples/Docs/DocsCore.cs` printed `bool declares a two-argument TryFormat(Span<char>, out int)` and `bool implements neither ISpanFormattable nor IUtf8SpanFormattable on this runtime`).
- `Platform` has one enum member per supported family and throws `PlatformNotSupportedException` from its static constructor elsewhere. There is no fallback family. **Verified** (`Brutal.Core/Platform.cs`, `Family`, the static constructor).
- `Ahwoo.Brutal.Core@2026.10.4` contains `FixedWhenAttribute`, and `FixedAttribute` reports the same seven targets as the checkout. **Verified** (reflection over the restored pinned assembly, `Brutal.Core/Attributes.cs`).
- `EnumUtf8Ex` adds an `Enum.TryFormat` for `Span<byte>` next to the framework's `Span<char>` form, so overload resolution picks by destination type and no ambiguity appears. **Verified** (`Brutal.Core/Enums/EnumFormatting.cs`, both `TryFormat` declarations, `samples/Docs/DocsCore.cs` printed `enum utf8: Blue`).
- The generated enum operators are split across two namespaces. `EnumOperators` is in `Brutal.Enums`, and `EnumAdditionOperators` is in `Brutal.Enums.AdditionOperators`, so generic `+` and `-` need that second namespace imported. **Verified** (`Brutal.Core/Enums/EnumArithmetic.gen.cs`, both `namespace` declarations, `samples/Docs/DocsCore.cs` printed `generated operator + adds two enum values in generic code`).

## Minimal example

```csharp
var intSize = ByteSize.Of<int>();
var bufferSize = ByteSize.Of<int>(1024);
var count = new ElementCount(1024);

Check(bufferSize == intSize * count, "ByteSize * ElementCount multiplies the byte count");
Check(bufferSize.ToElementCount(intSize) == count, "ByteSize.ToElementCount(ByteSize) divides the byte count");

var raw = stackalloc int[4] { 10, 20, 30, 40 };

Ptr<int> typed = raw;
Check(typed.Offset(1).Value == 20, "Ptr<int>.Offset(ElementCount) moves one element");
Check((nint)typed.Offset(1) - (nint)raw == 4, "Ptr<int>.Offset(1) moves four bytes for int");
```

This is an excerpt from the compiled sample, which also covers the pointer-to-pointer wrappers, both masks, the enum helpers and generated operators, the attributes, the arithmetic interfaces and the platform predicates: [`samples/Docs/DocsCore.cs`](../../samples/Docs/DocsCore.cs). It built with `dotnet build samples/Docs/DocsCore.cs` and ran with `dotnet run samples/Docs/DocsCore.cs`. **Verified** (run printed `all core checks passed` after 148 `ok:` lines, exit code 0).

## Related pages

- [core API](../api/core.md)
- [Memory](../concepts/memory.md)
- [Collections](../concepts/collections.md)
- [Strings](../concepts/strings.md)
- [Interop](../concepts/interop.md)

## Inferences

None.
