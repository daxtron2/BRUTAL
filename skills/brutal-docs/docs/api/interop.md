# Brutal.Interop API

**Namespace:** `Brutal.Interop`
**Library:** `Brutal.Interop`
**Package version:** `2026.10.2` (sample only)

**Package differences:** Pinned `Ahwoo.BRUTAL.Interop@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.BRUTAL.Interop@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

This page documents the five public types in `Brutal.Interop/`, and the folder contains no project file. **Verified** (`Brutal.Interop/` contains `IInteropHandle.cs`, `InteropHandleAttribute.cs`, `InteropHandleMarshaller.cs`, `InteropStringMarshaller.cs`, and `InteropNullableStringMarshaller.cs`, and no `.csproj`, `.sln`, or `Directory.*` file).

## Hand-written types

### Namespace `Brutal.Interop`

#### `IInteropHandle<THandle,TSelf>`

```csharp
public interface IInteropHandle<THandle, out TSelf> : INullable
    where THandle : unmanaged
    where TSelf : struct, IInteropHandle<THandle, TSelf>
{
    THandle Pointer { get; init; }
}
```

- **Parameters:** `THandle` is the unmanaged type that stores the native handle value. `TSelf` is the implementing struct, constrained to `struct` and to the same interface. `TSelf` is covariant (`out`).
- **Returns:** Not applicable. The interface declares one property.
- **Behavior:** Exposes `Pointer` with a getter and an init-only setter. Inherits `bool IsNull()` from `Brutal.INullable`. The interface adds no other member. **Verified** (`Brutal.Interop/IInteropHandle.cs`, `IInteropHandle<THandle,TSelf>`, `Brutal.Core/Interfaces/INullable.cs`, `INullable`).
- **Exceptions:** None declared. **Verified** (`Brutal.Interop/IInteropHandle.cs`, `IInteropHandle<THandle,TSelf>`).

The [core](../concepts/core.md) page documents `INullable`.

#### `InteropHandleAttribute`

```csharp
[AttributeUsage(AttributeTargets.Struct)]
public sealed class InteropHandleAttribute : Attribute { }
```

- **Parameters:** None. The attribute declares no property, field, or constructor beyond the implicit parameterless one.
- **Returns:** Not applicable. This is a marker attribute.
- **Behavior:** Marks a struct for the `InteropHandleGenerator` source generator. The generator ships in the package at `analyzers/dotnet/cs/Brutal.Interop.SourceGenerators.dll`. On a `partial struct`, it adds:
  - a nested `Handle` value type with an `nint Value` field.
  - a `Handle Pointer { get; init; }` property.
  - `bool IsNull() => Pointer.Value == 0`.
  - an implicit conversion from `void*` to the struct.
  - an `IInteropHandle<Handle,TSelf>` implementation.
  - `[NativeMarshalling(typeof(InteropHandleMarshaller<TSelf,Handle>))]`.

  The sample's reflection check printed ``ProcessHandle [NativeMarshalling]=Brutal.Interop.InteropHandleMarshaller`2[ProcessHandle,ProcessHandle+Handle]``. The generator's source is not in this checkout. **Verified** (`Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`, generated `ProbeHandle.g.cs` from `dotnet build <file> -p:EmitCompilerGeneratedFiles=true -p:CompilerGeneratedFilesOutputPath=gen` against the package, `samples/Docs/DocsInterop.cs` run output, the package's `analyzers/dotnet/cs/Brutal.Interop.SourceGenerators.dll`).
- **Threading or ordering:** None. The attribute holds no state. **Verified** (`Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`).
- **Exceptions:** None. **Verified** (`Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`).

`AttributeUsage` names only `AttributeTargets.Struct`. The declaration leaves `AllowMultiple` at its default of `false`, so one struct cannot carry the attribute twice. **Verified** (`Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`).

For example, `Brutal.Sdl` declares `[InteropHandle] public readonly unsafe partial struct SdlAudioStream : IDisposable`. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs:13-14`, `SdlAudioStream`).

#### `InteropHandleMarshaller<T,THandle>`

```csharp
[CustomMarshaller(
    typeof(CustomMarshallerAttribute.GenericPlaceholder),
    MarshalMode.Default,
    typeof(InteropHandleMarshaller<,>)
)]
public static class InteropHandleMarshaller<T, THandle>
    where THandle : unmanaged
    where T : struct, IInteropHandle<THandle, T>
{
    public static THandle ConvertToUnmanaged(T managed) => managed.Pointer;

    public static T ConvertToManaged(THandle unmanaged) => Unsafe.As<THandle, T>(ref unmanaged);
}
```

- **Parameters:** `T` is the managed handle struct. `THandle` is its unmanaged handle type. Both type parameters are constrained as shown.
- **Returns:** `ConvertToUnmanaged` returns `THandle`, the value of `managed.Pointer`. `ConvertToManaged` returns `T`, a reinterpretation of the `THandle` bits.
- **Behavior:** Declared as the marshaller for `MarshalMode.Default` with a generic managed type placeholder, so the same marshaller type serves every `IInteropHandle` struct. `ConvertToUnmanaged` reads the `Pointer` property and returns it. `ConvertToManaged` uses `Unsafe.As<THandle,T>(ref unmanaged)`, so it reinterprets the argument's bits instead of copying fields. **Verified** (`Brutal.Interop/InteropHandleMarshaller.cs`, `InteropHandleMarshaller<T,THandle>`, `ConvertToUnmanaged`, `ConvertToManaged`).
- **Threading or ordering:** The class is static and stateless. Both methods are pure conversions with no shared mutable state. **Verified** (`Brutal.Interop/InteropHandleMarshaller.cs`, `InteropHandleMarshaller<T,THandle>`).
- **Exceptions:** Neither conversion throws for a valid struct value. `Unsafe.As` does not validate the types at run time. **Verified** (`Brutal.Interop/InteropHandleMarshaller.cs`, `ConvertToUnmanaged`, `ConvertToManaged`).

The marshaller is normally selected by the generated `[NativeMarshalling]` attribute on the handle struct. Callers can also call the two static methods directly. The sample does both: it passes `ProcessHandle` through `[LibraryImport]` methods and calls `InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToUnmanaged` and `ConvertToManaged` explicitly. **Verified** (`samples/Docs/DocsInterop.cs`, `Native.GetCurrentProcess`, `Native.GetProcessId`, and the explicit marshaller calls, run output `marshaller round trip: pointer=-1 equal=True`).

A generated handle struct declares exactly one instance field, its nested `Handle` value. `Unsafe.SizeOf<T>()` therefore equals `Unsafe.SizeOf<THandle>()`, and `ConvertToManaged` returns the same bits it received. The sample prints `ProcessHandle: instance fields=1 field type=Handle sizeof=8 sizeof(Handle)=8` and round-trips the handle `0x1234` as `pointer=0x1234 equal=True`. **Verified** (`samples/Docs/DocsInterop.cs`, run output, `Brutal.Interop/InteropHandleMarshaller.cs`, `ConvertToManaged`).

#### `InteropStringMarshaller`

```csharp
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedIn, typeof(ManagedToUnmanagedIn))]
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedOut, typeof(ManagedToUnmanagedOut))]
public static unsafe class InteropStringMarshaller
{
    public ref struct ManagedToUnmanagedIn
    {
        public static int BufferSize => 0x100;
        public void FromManaged(string? managed, Span<byte> buffer);
        public byte* ToUnmanaged();
        public void Free();
    }

    public static class ManagedToUnmanagedOut
    {
        public static string ConvertToManaged(byte* unmanaged);
    }
}
```

- **Parameters:** `FromManaged` takes the managed `string?` and a `Span<byte>` buffer. `ConvertToManaged` takes a `byte*` to a NUL-terminated UTF-8 string. The marshaller itself takes no constructor argument.
- **Returns:** `ToUnmanaged` returns `byte*`. `ConvertToManaged` returns `string`.
- **Behavior:** The attribute declarations register only `ManagedToUnmanagedIn` and `ManagedToUnmanagedOut`. Every other mode is commented out in the source. `ManagedToUnmanagedIn.FromManaged` writes a null pointer when `managed` is null. Otherwise it treats `buffer` as the destination when the buffer is large enough. When the exact UTF-8 byte count plus one exceeds the buffer length, it allocates native memory with `NativeMemory.Alloc`, encodes the string, and writes a NUL byte. `Free` releases only that allocation. `ManagedToUnmanagedOut.ConvertToManaged` returns `string.Empty` for a null pointer and calls `Marshal.PtrToStringUTF8` otherwise. If `PtrToStringUTF8` returns null, it returns `string.Empty`. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `InteropStringMarshaller`, `ManagedToUnmanagedIn.FromManaged`, `ToUnmanaged`, `Free`, `ManagedToUnmanagedOut.ConvertToManaged`).
- **Threading or ordering:** `ManagedToUnmanagedIn` is a `ref struct`, so each marshalling call owns its own instance. The class has no shared mutable state. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedIn`, `InteropStringMarshaller`).
- **Exceptions:** `FromManaged` uses `checked(Encoding.UTF8.GetByteCount(managed) + 1)`, so a byte count that exceeds `Int32.MaxValue` throws `OverflowException`. `NativeMemory.Alloc` throws `OutOfMemoryException` when the allocation fails. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `FromManaged`, .NET `NativeMemory.Alloc` contract).

`BufferSize` is `0x100`, or 256 bytes. The sample prints `InteropStringMarshaller.ManagedToUnmanagedIn.BufferSize=256`. The fast path tests `(long)3 * managed.Length >= buffer.Length`, so it uses three bytes per UTF-16 code unit as its first estimate. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `BufferSize`, `MaxUtf8BytesPerChar`, `samples/Docs/DocsInterop.cs` run output).

`3 * managed.Length` is an upper bound for the UTF-8 byte count of a managed string, so a buffer that passes the estimate test holds the whole encoding plus the terminator. The sample marshals four strings through a buffer of `3 * Length + 1` bytes: `"abc"`, `"Grüße|世界"`, two `U+FFFF` characters, and two surrogate pairs. Each pointer stayed inside the buffer, each byte run matched `Encoding.UTF8.GetBytes`, and each string ended with a zero byte. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `FromManaged`, `samples/Docs/DocsInterop.cs`, run output `three-byte: units=2 utf8 bytes=6 bound=6 bound holds=True stack path in buffer=True terminated=True bytes equal=True`).

A buffer one byte short of `GetByteCount` takes the allocation path. The sample repeats the four strings with a buffer of exactly `GetByteCount` bytes, and each call returned a pointer outside the caller's buffer with the same bytes and a zero terminator before `Free`. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `FromManaged`, `Free`, `samples/Docs/DocsInterop.cs`, run output `alloc path outside buffer=True terminated=True bytes equal=True`).

The sample sends `"Grüße|世界"` to `strcpy_s` through this marshaller. The native bytes are `4772C3BCC39F657CE4B896E7958C00`, which matches the managed UTF-8 encoding plus a trailing `00`, and the sample asserts both the byte match and the NUL terminator. **Verified** (`samples/Docs/DocsInterop.cs`, `Native.CopyUtf8`, run output `native bytes  = 4772C3BCC39F657CE4B896E7958C00`, `bytes equal=True null terminated=True byte count=14`).

#### `InteropNullableStringMarshaller`

```csharp
[CustomMarshaller(
    typeof(string),
    MarshalMode.ManagedToUnmanagedIn,
    typeof(InteropStringMarshaller.ManagedToUnmanagedIn)
)]
[CustomMarshaller(typeof(string), MarshalMode.ManagedToUnmanagedOut, typeof(ManagedToUnmanagedOut))]
public static unsafe class InteropNullableStringMarshaller
{
    public static class ManagedToUnmanagedOut
    {
        public static string? ConvertToManaged(byte* unmanaged);
    }
}
```

- **Parameters:** `ConvertToManaged` takes a `byte*` to a NUL-terminated UTF-8 string. The input direction takes no type of its own.
- **Returns:** `ConvertToManaged` returns `string?`.
- **Behavior:** Reuses `InteropStringMarshaller.ManagedToUnmanagedIn` for the managed-to-unmanaged input direction. Its own `ManagedToUnmanagedOut.ConvertToManaged` returns `null` when the pointer is null. Otherwise it returns `Marshal.PtrToStringUTF8((IntPtr)unmanaged)`. **Verified** (`Brutal.Interop/InteropNullableStringMarshaller.cs`, `InteropNullableStringMarshaller`, `ManagedToUnmanagedOut.ConvertToManaged`).
- **Threading or ordering:** The class is static and stateless. The shared input marshaller is a `ref struct` created per call. **Verified** (`Brutal.Interop/InteropNullableStringMarshaller.cs`, `InteropNullableStringMarshaller`, `Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedIn`).
- **Exceptions:** No managed exception for a valid NUL-terminated pointer. A null pointer returns `null`. **Verified** (`Brutal.Interop/InteropNullableStringMarshaller.cs`, `ConvertToManaged`).

The difference between the two string marshallers is only the output direction's null handling.

| Native pointer | `InteropStringMarshaller` | `InteropNullableStringMarshaller` |
| --- | --- | --- |
| NULL | `string.Empty` | `null` |
| NUL-terminated UTF-8 | Decoded string | Decoded string |

**Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`, `Brutal.Interop/InteropNullableStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`, `samples/Docs/DocsInterop.cs` run output: `InteropStringMarshaller NULL result: length=0 isNull=False` and `InteropNullableStringMarshaller NULL result: isNull=True`).

## Generated bindings

None in `Brutal.Interop/`. The library's own source is hand-written. The package also ships `analyzers/dotnet/cs/Brutal.Interop.SourceGenerators.dll`, which contains `InteropHandleGenerator`. That generator produces code in consumer projects when a partial struct carries `[InteropHandle]`, and its source is not in this checkout. **Verified** (`Brutal.Interop/` source listing, `Ahwoo.BRUTAL.Interop@2026.10.2` package contents, `samples/Docs/DocsInterop.cs` run output).

## Skipped public types

| Type | Reason |
| --- | --- |
| None in the `Brutal.Interop` assembly | All five public types in `Brutal.Interop/` are documented above. |
| Types in `Brutal.Interop.SourceGenerators` | Compile-time analyzer shipped in the same package under `analyzers/dotnet/cs/`. The generator type is named `InteropHandleGenerator`. Its source is not in this checkout and it is not part of the runtime API surface. |

## Full type index

The library is hand-written. This table lists every public type in the `Brutal.Interop` namespace. No generated index or enum appendix page exists for this library. **Verified** (`Brutal.Interop/*.cs`, `docs/api/` contains no `interop.index.md` or `interop.enums.md`).

| Type | Kind | Namespace | Source file |
| --- | --- | --- | --- |
| `IInteropHandle<THandle,TSelf>` | Interface | `Brutal.Interop` | `Brutal.Interop/IInteropHandle.cs` |
| `InteropHandleAttribute` | Sealed class (attribute) | `Brutal.Interop` | `Brutal.Interop/InteropHandleAttribute.cs` |
| `InteropHandleMarshaller<T,THandle>` | Static class | `Brutal.Interop` | `Brutal.Interop/InteropHandleMarshaller.cs` |
| `InteropStringMarshaller` | Static unsafe class | `Brutal.Interop` | `Brutal.Interop/InteropStringMarshaller.cs` |
| `InteropNullableStringMarshaller` | Static unsafe class | `Brutal.Interop` | `Brutal.Interop/InteropNullableStringMarshaller.cs` |

## Related pages

- [core](../concepts/core.md)

## Inferences

None.
