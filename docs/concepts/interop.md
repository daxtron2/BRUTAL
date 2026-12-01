# Interop handles and UTF-8 strings

**Subsystem:** `interop`
**Libraries:** `Brutal.Interop` (`Brutal.Interop`)
**Sample:** [`samples/Docs/DocsInterop.cs`](../../samples/Docs/DocsInterop.cs) pinned to `Ahwoo.BRUTAL.Interop@2026.10.2`

**Package differences:** Pinned `Ahwoo.BRUTAL.Interop@2026.10.2`: none found.

**Verification scope:** both (source and `Ahwoo.BRUTAL.Interop@2026.10.2`). Behavior confirmed by running the sample is verified against the pinned package, not against this checkout.

## Purpose

`Brutal.Interop` holds the types that generated bindings in this repository reference at run time: the `[InteropHandle]` attribute on generated handle structs and the `InteropStringMarshaller` type named in `[LibraryImport]` declarations. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `[InteropHandle]` on `SdlAudioStream`, `Brutal.NotCurses/Generated/NotCurses.gen.cs:20`, `StringMarshallingCustomType = typeof(InteropStringMarshaller)`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs:531`, `Brutal.ShaderC/Generated/ShaderC.gen.cs:254`, `Brutal.Slang/Generated/Slang.gen.cs:12`, same custom marshaller).

The library does two jobs.

- **Handle structs.** A partial struct marked `[InteropHandle]` gets a generated `IInteropHandle<THandle,TSelf>` implementation and a `[NativeMarshalling]` attribute pointing at `InteropHandleMarshaller<T,THandle>`. The struct then crosses `[LibraryImport]` boundaries by value as its native handle type. **Verified** (`samples/Docs/DocsInterop.cs`, `ProcessHandle`, the run printed ``ProcessHandle [NativeMarshalling]=Brutal.Interop.InteropHandleMarshaller`2[ProcessHandle,ProcessHandle+Handle]``, generated `ProbeHandle.g.cs` from a build with `EmitCompilerGeneratedFiles=true`).
- **UTF-8 strings.** `InteropStringMarshaller` converts a managed `string` to a null-terminated UTF-8 buffer on the way into native code and decodes a native byte pointer back to a `string` on the way out. `InteropNullableStringMarshaller` adds a null-preserving return path. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `InteropStringMarshaller`, `Brutal.Interop/InteropNullableStringMarshaller.cs`, `InteropNullableStringMarshaller`, `samples/Docs/DocsInterop.cs` run output).

Each native handle type is a distinct struct type rather than a raw `nint`. The generated handle keeps the pointer in a nested `Handle` value and reports nullness through `INullable`. **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs:13-14`, `SdlAudioStream`, `samples/Docs/DocsInterop.cs` prints `process.Pointer.Value` and `process.IsNull()`).

## Key types

| Type | Role | Evidence |
| --- | --- | --- |
| `IInteropHandle<THandle,TSelf>` | Interface for a handle struct: exposes `THandle Pointer { get, init, }` and inherits `bool IsNull()` from `Brutal.INullable`. `TSelf` is the implementing struct. | **Verified** (`Brutal.Interop/IInteropHandle.cs`, `IInteropHandle<THandle,TSelf>`) |
| `InteropHandleAttribute` | Marker attribute on a partial struct. The source generator uses it to emit the handle members. Declares no properties. | **Verified** (`Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`, `samples/Docs/DocsInterop.cs` run output) |
| `InteropHandleMarshaller<T,THandle>` | Custom marshaller for `MarshalMode.Default`. `ConvertToUnmanaged` returns `managed.Pointer`. `ConvertToManaged` reinterprets the handle bits as `T`. | **Verified** (`Brutal.Interop/InteropHandleMarshaller.cs`, `InteropHandleMarshaller<T,THandle>`) |
| `InteropStringMarshaller` | UTF-8 marshaller for managed-to-unmanaged input and managed-to-unmanaged output. | **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `InteropStringMarshaller`) |
| `InteropNullableStringMarshaller` | UTF-8 marshaller that reuses the input path of `InteropStringMarshaller` and keeps a null native pointer as `null` on output. | **Verified** (`Brutal.Interop/InteropNullableStringMarshaller.cs`, `InteropNullableStringMarshaller`) |

## Lifecycle

1. **Declare the handle struct.** Write a `partial struct` and put `[InteropHandle]` on it. The generator adds the nested `Handle` type, the `Pointer` property, `IsNull()`, an implicit conversion from `void*`, the `IInteropHandle<Handle,TSelf>` implementation, and `[NativeMarshalling(typeof(InteropHandleMarshaller<TSelf,Handle>))]`. **Verified** (`samples/Docs/DocsInterop.cs`, `ProcessHandle`, generated `ProbeHandle.g.cs` from a build with `EmitCompilerGeneratedFiles=true`).
2. **Pass the struct to a native function.** A `[LibraryImport]` method can declare the struct as a parameter or return type. The generated interop code calls `InteropHandleMarshaller<T,THandle>.ConvertToUnmanaged` or `ConvertToManaged` at the boundary. The sample calls `GetCurrentProcess()` for a return value and `GetProcessId(handle)` for a parameter. **Verified** (`samples/Docs/DocsInterop.cs`, `Native.GetCurrentProcess`, `Native.GetProcessId`, the run printed `pointer=-1` and `GetProcessId(handle)=<pid> Environment.ProcessId=<pid> equal=True`).
3. **Check for null before native use.** `IsNull()` returns true when the pointer value is zero. A defaulted handle reports true. A nonzero sentinel such as the `-1` current-process pseudo handle reports false. **Verified** (`samples/Docs/DocsInterop.cs`, the run printed `default(ProcessHandle).IsNull()=True` and `GetCurrentProcess(): pointer=-1 isNull=False`, generated `ProbeHandle.g.cs` shows `IsNull() => Pointer.Value == 0`).
4. **Marshal strings into native code.** `InteropStringMarshaller.ManagedToUnmanagedIn.FromManaged` encodes the managed string into the caller-supplied buffer as UTF-8 and appends a NUL byte. When the exact UTF-8 byte count plus one exceeds the buffer length, it allocates native memory and `Free` releases it. A null managed string becomes a null pointer. The sample sends `"Grüße|世界"` through `strcpy_s` and compares the resulting bytes. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedIn.FromManaged`, `Free`, `samples/Docs/DocsInterop.cs`, the run printed `native bytes  = 4772C3BCC39F657CE4B896E7958C00`, equal to the managed encoding, `null terminated=True`, `byte count=14`).
5. **Marshal strings out of native code.** `InteropStringMarshaller.ManagedToUnmanagedOut.ConvertToManaged` returns `string.Empty` when the native pointer is null and otherwise calls `Marshal.PtrToStringUTF8`. `InteropNullableStringMarshaller.ManagedToUnmanagedOut.ConvertToManaged` returns `null` for a null pointer. The sample calls `strchr` through both marshallers. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`, `Brutal.Interop/InteropNullableStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`, the run printed `InteropStringMarshaller NULL result: length=0 isNull=False` and `InteropNullableStringMarshaller NULL result: isNull=True`).

The handle marshaller does not allocate native memory or call a native release. A handle struct is a plain value. Ownership and disposal are the struct's own concern. **Verified** (`Brutal.Interop/InteropHandleMarshaller.cs`, `ConvertToUnmanaged`, `ConvertToManaged`, `Brutal.Interop/InteropHandleAttribute.cs`, which declares no disposal member).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Core` | `IInteropHandle<THandle,TSelf>` extends `Brutal.INullable`, so a handle struct must provide `bool IsNull()`. The generated implementation does. | **Verified** (`Brutal.Interop/IInteropHandle.cs`, `IInteropHandle<THandle,TSelf>`, `Brutal.Core/Interfaces/INullable.cs`, `INullable`) |
| Used by `Brutal.Sdl` | Generated handle partials carry `[InteropHandle]`. The generated P/Invoke surface passes `SdlAudioStream` by value and as `SdlAudioStream*`. | **Verified** (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs:13`, `SdlAudioStream`, `Brutal.Sdl/Generated/Sdl.PInvoke.gen.cs:3577`, `_BindAudioStream`) |
| Used by `Brutal.Fmod`, `Brutal.OpenAl`, `Brutal.NotCurses`, `Brutal.Jolt` | Generated handle files carry `[InteropHandle]` on their handle structs. | **Verified** (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, `[InteropHandle]`, `Brutal.OpenAl/Generated/Alc/Handles.gen.cs`, `[InteropHandle]`, `Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs`, `[InteropHandle]`, `Brutal.Jolt/Generated/Classes/Body.gen.cs`, `[InteropHandle]`) |
| Used by `Brutal.NotCurses`, `Brutal.RakNet`, `Brutal.ShaderC`, `Brutal.Slang` | `[LibraryImport]` declarations name `InteropStringMarshaller` as the custom string marshaller. | **Verified** (`Brutal.NotCurses/Generated/NotCurses.gen.cs:20`, `Brutal.RakNet/Generated/Libraries/RakPeerInterface.gen.cs:531`, `Brutal.ShaderC/Generated/ShaderC.gen.cs:254`, `Brutal.Slang/Generated/Slang.gen.cs:12`) |
| Not used by `Brutal.Sdl` strings | `Brutal.Sdl` ships its own `CustomStringMarshaller` with the same input and output modes. | **Verified** (`Brutal.Sdl/CustomStringMarshaller.cs`, `CustomStringMarshaller`) |

The [core](core.md) dependency page documents those types. The generated handle implementations in the bindings above are also not documented on their subsystem pages yet.

## Constraints and gotchas

- `InteropHandleAttribute` targets structs only. `AttributeUsage` names `AttributeTargets.Struct` and leaves the other flags at their defaults. **Verified** (`Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`).
- The annotated struct must be declared `partial`, because the generator adds a second declaration of the same type. The sample declares `public readonly unsafe partial struct ProcessHandle`. **Verified** (`samples/Docs/DocsInterop.cs`, `ProcessHandle`, `Brutal.Sdl/Generated/Sdl.Handles.gen.cs:14`, `public readonly unsafe partial struct SdlAudioStream`).
- `THandle` must satisfy `unmanaged`. Both the interface and the marshaller constrain it. **Verified** (`Brutal.Interop/IInteropHandle.cs`, type parameter constraints, `Brutal.Interop/InteropHandleMarshaller.cs`, type parameter constraints).
- `InteropHandleMarshaller.ConvertToManaged` calls `Unsafe.As<THandle,T>(ref unmanaged)`, so it reinterprets the bits instead of mapping fields. `T` must have the same layout as `THandle`. **Verified** (`Brutal.Interop/InteropHandleMarshaller.cs`, `ConvertToManaged`).
- A generated handle struct declares exactly one instance field, its nested `Handle` value. `T` and `THandle` therefore have the same size, and the `Unsafe.As` reinterpretation preserves the handle bits. The sample prints `ProcessHandle: instance fields=1 field type=Handle sizeof=8 sizeof(Handle)=8` and round-trips a `0x1234` handle as `pointer=0x1234 equal=True`. **Verified** (`samples/Docs/DocsInterop.cs`, run output, `Brutal.Interop/InteropHandleMarshaller.cs`, `ConvertToManaged`).
- The generated handle's `IsNull()` tests only `Pointer.Value == 0`. A native API that uses another sentinel, such as `-1`, is not treated as null. The sample prints `pointer=-1 isNull=False`. **Verified** (`samples/Docs/DocsInterop.cs` run output, generated `ProbeHandle.g.cs` shows `IsNull() => Pointer.Value == 0`).
- `InteropStringMarshaller` declares only `ManagedToUnmanagedIn` and `ManagedToUnmanagedOut`. The ref, unmanaged-to-managed, and other modes are commented out in the source. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, commented `CustomMarshaller` attributes and commented structs).
- `InteropStringMarshaller.ManagedToUnmanagedIn.BufferSize` is `0x100`, which the sample prints as `256`. The input path assumes at most three UTF-8 bytes per UTF-16 code unit when deciding whether the caller's buffer is large enough. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `BufferSize`, `MaxUtf8BytesPerChar`, `samples/Docs/DocsInterop.cs` run output).
- `3 * managed.Length` is an upper bound for the UTF-8 byte count, so the caller's buffer path never writes past the buffer. The sample marshals `"abc"`, `"Grüße|世界"`, two `U+FFFF` characters, and two surrogate-pair characters through a buffer of `3 * Length + 1` bytes. Each pointer stayed inside the buffer, each byte run matched `Encoding.UTF8.GetBytes`, and each string ended with a zero byte. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `FromManaged`, `samples/Docs/DocsInterop.cs`, run output `three-byte: units=2 utf8 bytes=6 bound=6 bound holds=True stack path in buffer=True terminated=True bytes equal=True`).
- A buffer one byte short of the encoded length takes the allocation path. The sample repeats each of those four strings with a buffer of exactly `GetByteCount` bytes, and each call returned a pointer outside the caller's buffer with the same bytes and a zero terminator. The sample then calls `Free`, which releases only the allocation. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `FromManaged`, `Free`, `samples/Docs/DocsInterop.cs`, run output `alloc path outside buffer=True terminated=True bytes equal=True`).
- A null managed string marshals to a null native pointer on input. A null native pointer marshals to `string.Empty` with `InteropStringMarshaller` and to `null` with `InteropNullableStringMarshaller`. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `FromManaged`, `ManagedToUnmanagedOut.ConvertToManaged`, `Brutal.Interop/InteropNullableStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`, sample run output).
- The output path calls `Marshal.PtrToStringUTF8`, so the native pointer must reference a NUL-terminated UTF-8 string. **Verified** (`Brutal.Interop/InteropStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`, `Brutal.Interop/InteropNullableStringMarshaller.cs`, `ManagedToUnmanagedOut.ConvertToManaged`).
- The sample targets `kernel32.dll` and `ucrtbase.dll`, so its run is Windows-only. **Verified** (`samples/Docs/DocsInterop.cs`, `Native` declarations).

## Minimal example

```csharp
// Return direction: the generated handle is converted from the native handle value.
var process = Native.GetCurrentProcess();
Console.WriteLine($"GetCurrentProcess(): pointer={process.Pointer.Value} isNull={process.IsNull()}");

// Parameter direction: the generated handle is converted to the native handle value.
var reportedPid = Native.GetProcessId(process);
Console.WriteLine($"GetProcessId(handle)={reportedPid} Environment.ProcessId={expectedPid} equal={reportedPid == expectedPid}");

// The marshaller itself is a pair of static conversions.
var unmanaged = InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToUnmanaged(process);
var roundTripped = InteropHandleMarshaller<ProcessHandle, ProcessHandle.Handle>.ConvertToManaged(unmanaged);

[InteropHandle]
public readonly unsafe partial struct ProcessHandle
{
}

internal static unsafe partial class Native
{
    [LibraryImport("kernel32.dll")]
    internal static partial ProcessHandle GetCurrentProcess();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    internal static partial uint GetProcessId(ProcessHandle process);
}
```

The full sample also sends `"Grüße|世界"` through `strcpy_s` with `InteropStringMarshaller`, checks the UTF-8 bytes and the NUL terminator, and compares the null-return behavior of both string marshallers. It checks the handle layout with `Unsafe.SizeOf` and reflection. It marshals four strings through an estimate-sized buffer and through a buffer one byte short of the encoded length. It built and ran with `dotnet build samples/Docs/DocsInterop.cs` and `dotnet run samples/Docs/DocsInterop.cs`. **Verified** (`samples/Docs/DocsInterop.cs`, run output, exit code 0, against package `2026.10.2`).

## Related pages

- [core](../concepts/core.md)
- [interop API](../api/interop.md)

## Inferences

None.
