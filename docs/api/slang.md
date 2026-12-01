# Brutal.Slang API

**Namespace:** `Brutal.SlangApi`
**Library:** `Brutal.Slang`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Slang@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Slang@2026.10.3`: 149 public types against 129 in the checkout index. The 20 extra are compiler-generated nested members of `[InteropHandle]` structs: 17 `*.Handle` structs and three fixed-buffer types (`GlobalSessionDesc.<Reserved>e__FixedBuffer`, `TerminatedChars.<Chars>e__FixedBuffer`, `Uuid.<Data4>e__FixedBuffer`). Every type in the 129-row index also exists in the package.

The checkout has no project files, so this page documents the source in `Brutal.Slang/`. **Verified** (`find` at the repository root: no `.sln`, `.csproj`, or `Directory.*` files). `samples/Docs/DocsSlang.cs` pins `Ahwoo.Brutal.Slang@2026.10.3` with `Ahwoo.Brutal.Core@2026.10.4`, `Ahwoo.Brutal.Interop@2026.10.2`, and `Ahwoo.Brutal.Strings@2026.10.2`. Behavior confirmed by running the sample is verified against those packages, not against this checkout.

`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Slang --version 2026.10.3 --assembly Brutal.Slang --library Brutal.Slang` reports 129 checkout types, 149 package types, no type missing from the package, and 20 types missing from the checkout index. **Verified** (`docs/tools/compare_types.py` run output).

## Hand-written types

### Namespace `Brutal.SlangApi`

#### `Slang`

```csharp
public static partial class Slang
```

The hand-written half is in `Brutal.Slang/Slang.cs`; the generated half in `Brutal.Slang/Generated/Slang.gen.cs` adds 115 reflection wrappers and 12 replay, record-layer, hash, and build-tag helpers. Together the pinned assembly exposes 139 public static methods on `Slang`. **Verified** (`Brutal.Slang/Slang.cs`, `Slang`; `Brutal.Slang/Generated/Slang.gen.cs`, 115 `Reflection*` wrappers and the 12 helpers `ComputeStringHash`, `GetBuildTagString`, `Shutdown`, `EnableRecordLayer`, `IsRecordLayerEnabled`, `SetReplayDirectory`, `GetReplayDirectory`, `GetCurrentReplayPath`, `LoadReplay`, `LoadLatestReplay`, `ReplayMarker`, `GetLastInternalErrorMessage`).

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `CreateGlobalSession` | `IGlobalSession CreateGlobalSession(Int apiVersion = Constants.ApiVersion)` | Calls `slang_createGlobalSession` and returns a proxy. Throws `SlangException` on a failing `Result` or a success paired with a null pointer. | **Verified** (`Brutal.Slang/Slang.cs`, `CreateGlobalSession`, `Unwrap`, `samples/Docs/DocsSlang.cs` printed `GetBuildTag: 2026.7` for the created session) |
| `TryCreateGlobalSession` | `Result TryCreateGlobalSession(Int apiVersion, out IGlobalSession? session)` | Returns the native `Result`. The out session is `null` when the call fails or returns a null pointer. | **Verified** (`Brutal.Slang/Slang.cs`, `TryCreateGlobalSession`, `WrapComInstance`) |
| `CreateGlobalSession` | `IGlobalSession CreateGlobalSession(in GlobalSessionDesc desc)` | Calls `slang_createGlobalSession2` and unwraps the result the same way. | **Verified** (`Brutal.Slang/Slang.cs`, `CreateGlobalSession(in GlobalSessionDesc)`; `Brutal.Slang/Generated/Slang.gen.cs`, `slang_createGlobalSession2`) |
| `TryCreateGlobalSession` | `Result TryCreateGlobalSession(in GlobalSessionDesc desc, out IGlobalSession? session)` | Result form of the description overload. | **Verified** (`Brutal.Slang/Slang.cs`, `TryCreateGlobalSession(in GlobalSessionDesc, out IGlobalSession?)`) |
| `CreateGlobalSessionWithoutCoreModule` | `IGlobalSession CreateGlobalSessionWithoutCoreModule(Int apiVersion = Constants.ApiVersion)` | Calls `slang_createGlobalSessionWithoutCoreModule` and unwraps the result. | **Verified** (`Brutal.Slang/Slang.cs`, `CreateGlobalSessionWithoutCoreModule`; `Brutal.Slang/Generated/Slang.gen.cs`, `slang_createGlobalSessionWithoutCoreModule`) |
| `TryCreateGlobalSessionWithoutCoreModule` | `Result TryCreateGlobalSessionWithoutCoreModule(Int apiVersion, out IGlobalSession? session)` | Result form of the core-module-free creator. | **Verified** (`Brutal.Slang/Slang.cs`, `TryCreateGlobalSessionWithoutCoreModule`) |
| `CreateBlob` | `ISlangBlob CreateBlob(ReadOnlySpan<byte> data)` | Copies the span into native storage with `slang_createBlob`. Throws `SlangException` with `Result(-1)` and the message `"slang_createBlob returned a null pointer."` when the native call returns null. | **Verified** (`Brutal.Slang/Slang.cs`, `CreateBlob`; `samples/Docs/DocsSlang.cs` printed `CreateBlob/AsSpan: "slang-blob"`) |
| `DisassembleByteCode` | `ISlangBlob DisassembleByteCode(ISlangBlob moduleBlob)` | Converts the input proxy to a raw pointer, calls `slang_disassembleByteCode`, releases the extra input reference, and returns the text blob. | **Verified** (`Brutal.Slang/Slang.cs`, `DisassembleByteCode`, `TryDisassembleByteCode`) |
| `TryDisassembleByteCode` | `Result TryDisassembleByteCode(ISlangBlob moduleBlob, out ISlangBlob? disassembly)` | Result form. The out blob is `null` on failure or a null native pointer. | **Verified** (`Brutal.Slang/Slang.cs`, `TryDisassembleByteCode`) |
| `Release` | `void Release(object? instance)` | Calls `FinalRelease()` on a Slang COM proxy. `null` is a no-op; repeated releases of the same proxy are harmless. Any other object throws `ArgumentException`. | **Verified** (`Brutal.Slang/Slang.cs`, `Release`; `samples/Docs/DocsSlang.cs`, `VerifyRepeatedRelease` holds an extra reference, releases the same proxy twice, and asserts the count reaches 0) |
| `GetComInstance` | `nint GetComInstance(object comObject)` | Returns an owned `IUnknown` pointer for a proxy. Throws `ArgumentNullException` for null. | **Verified** (`Brutal.Slang/Slang.cs`, `GetComInstance(object)`) |
| `GetComInstance<T>` | `nint GetComInstance<T>(T comObject) where T : class` | Returns the pointer for the requested interface, including its subobject address, and AddRefs it. The caller releases it. | **Verified** (`Brutal.Slang/Slang.cs`, `GetComInstance<T>`) |
| `ComWrappers` | `internal static readonly StrategyBasedComWrappers ComWrappers` | Shared wrapper instance used to turn COM pointers into managed proxies. Internal, not part of the public surface. | **Verified** (`Brutal.Slang/Slang.cs`, `ComWrappers`) |

- **Parameters:** `apiVersion` defaults to `Constants.ApiVersion`, which is `0`. The struct overloads take the description by `in` reference. `CreateBlob` copies, so the input span does not need to outlive the call.
- **Returns:** The `Create*` forms return proxies the caller must release. The `Try*` forms return `Result` and may also return a null out value.
- **Behavior:** `CreateGlobalSession` and both `Try` creators route the native output through `WrapComInstance`, which releases the reference transferred by native code after the managed proxy takes its own. `WrapBorrowedComInstance` suppresses the proxy finalizer, so only `Slang.Release` frees the object.
- **Threading or ordering:** No member synchronizes. Release children before their owner and sessions before their global session; the sample follows that order and then reuses the session and the global session. **Verified** (`samples/Docs/DocsSlang.cs`, `Run`).
- **Exceptions:** `SlangException` from the throwing creators, `CreateBlob`, and `DisassembleByteCode`. `Release` throws `ArgumentException` for a non-proxy. Accessing the type initializer can throw `TypeInitializationException` if the native library cannot be loaded.
- **Verified** (`Brutal.Slang/Slang.cs`, `Slang`; `Brutal.Slang/SlangException.cs`, `SlangException`; `samples/Docs/DocsSlang.cs`)

#### `Slang.PInvoke`

```csharp
public static unsafe partial class PInvoke
```

- **Behavior:** Holds 277 `[LibraryImport("slang")]` declarations. The names cover the deprecated `sp*` flat-C API, the `slang_*` C API, and the reflection getters. Twenty declarations use `StringMarshallingCustomType = typeof(Brutal.Interop.InteropStringMarshaller)` to return managed strings.
- **Static constructor:** Loads `slang` with `DllImportSearchPath.AssemblyDirectory`, preloads `slang-glslang` and `slang-glsl-module` on Windows with `NativeLibrary.TryLoad`, then installs a `DllImportResolver` that maps only the name `slang`.
- **Exceptions:** No method body exists to throw. Native failures come back as `Result` or as null pointers.
- **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `PInvoke`; `Brutal.Slang/Slang.cs`, `PInvoke` static constructor; `grep` counts 277 `[LibraryImport("slang")]` declarations)

#### `Result`

```csharp
[StructLayout(LayoutKind.Sequential)]
[NativeMarshalling(typeof(ResultMarshaller))]
public readonly struct Result : IEquatable<Result>
```

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `Value` | `int Value { get; }` | Raw native code. | **Verified** (`Brutal.Slang/Result.cs`, `Result.Value`) |
| Constructor | `Result(int value)` | Stores the raw value. | **Verified** (`Brutal.Slang/Result.cs`, `Result(int)`) |
| `IsSuccess` | `bool IsSuccess { get; }` | True when `Value >= 0`. | **Verified** (`Brutal.Slang/Result.cs`, `IsSuccess`) |
| `IsFailure` | `bool IsFailure { get; }` | True when `Value < 0`. | **Verified** (`Brutal.Slang/Result.cs`, `IsFailure`; `samples/Docs/DocsSlang.cs` printed `result=0x80004005 IsFailure=True`) |
| `ThrowIfFailure` | `void ThrowIfFailure()` | Throws `SlangException(this)` when `IsFailure`. | **Verified** (`Brutal.Slang/Result.cs`, `ThrowIfFailure`; `samples/Docs/DocsSlang.cs` caught `SlangException` with `result=0x80004005`) |
| Conversion to `int` | `static implicit operator int(Result r)` | Returns `Value`. | **Verified** (`Brutal.Slang/Result.cs`, `op_Implicit`) |
| Conversion from `int` | `static explicit operator Result(int v)` | Wraps the raw value. | **Verified** (`Brutal.Slang/Result.cs`, `op_Explicit`) |
| Equality | `==`, `!=`, `Equals(Result)`, `Equals(object?)`, `GetHashCode()` | Compare `Value`. | **Verified** (`Brutal.Slang/Result.cs`, the equality members) |
| `ToString` | `string ToString()` | Formats `Value` as `0x{Value:X8}`. | **Verified** (`Brutal.Slang/Result.cs`, `ToString`; `samples/Docs/DocsSlang.cs` printed `text=0xFFFFFFFF`) |

- **Behavior:** `ResultMarshaller`, which is internal, converts to and from a plain `int`. The source comment says the marshaller prevents the `[GeneratedComInterface]` source generator from passing a hidden return pointer on x64 Windows. **Unverified** (`Brutal.Slang/Result.cs`, `ResultMarshaller` comment).
- **Threading or ordering:** None. The struct is immutable.
- **Verified** (`Brutal.Slang/Result.cs`, `Result`; `samples/Docs/DocsSlang.cs` printed `Result: success=True/False failure=False/True text=0xFFFFFFFF`)

#### `SlangException`

```csharp
public sealed class SlangException : Exception
```

| Constructor | Message | Tag |
| --- | --- | --- |
| `SlangException(Result result)` | `"Slang call failed with result {result}."` | **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException(Result)`; `samples/Docs/DocsSlang.cs` printed `message="Slang call failed with result 0x80004005."`) |
| `SlangException(Result result, string message)` | The supplied message. | **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException(Result, string)`) |
| `SlangException(Result result, string message, Exception innerException)` | The supplied message and inner exception. | **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException(Result, string, Exception)`) |

- **Properties:** `Result Result { get; }` holds the failing code. **Verified** (`Brutal.Slang/SlangException.cs`, `Result`)
- **Behavior:** Every constructor stores the `Result` before calling the base constructor. The exception does not dispose or release anything. **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException`)
- **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException`; `samples/Docs/DocsSlang.cs`)

#### `IGlobalSessionExtensions`

```csharp
public static unsafe partial class IGlobalSessionExtensions
```

The generated half supplies 20 helpers over `IGlobalSession`, mostly as a throwing and a `Try*` pair. The hand-written partial adds one member.

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `GetBuildTag` | `string? GetBuildTag(this IGlobalSession self)` | Decodes `GetBuildTagString()` with `Marshal.PtrToStringUTF8`. Returns `null` for a null pointer. | **Verified** (`Brutal.Slang/IGlobalSessionExtensions.cs`, `GetBuildTag`; `samples/Docs/DocsSlang.cs` printed `GetBuildTag: 2026.7`) |

- **Parameters:** The session proxy. The call does not take ownership or release it.
- **Returns:** The native build tag, or `null`.
- **Exceptions:** None are thrown by this member.
- **Verified** (`Brutal.Slang/IGlobalSessionExtensions.cs`, `GetBuildTag`; `Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IGlobalSessionExtensions`)

#### `ISessionExtensions`

```csharp
public static unsafe partial class ISessionExtensions
```

The generated half supplies 14 helpers, most as a throwing and a `Try*` pair. The hand-written half adds the six members below. Each one hides raw COM-pointer or UTF-8 marshalling that the COM ABI requires.

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `CreateCompositeComponentType` | `IComponentType CreateCompositeComponentType(this ISession self, ReadOnlySpan<IComponentType> componentTypes, out ISlangBlob outDiagnostics)` | Converts each proxy to a raw pointer with `Slang.GetComInstance`, passes an `nint*` array, AddRefs for the call, then releases the extra references. Throws on a failing `Result`. | **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `CreateCompositeComponentType`; `samples/Docs/DocsSlang.cs` printed `CreateCompositeComponentType: True`) |
| `LoadModule` | `IModule? LoadModule(this ISession self, string moduleName, out ISlangBlob? outDiagnostics)` | Encodes `moduleName` as NUL-terminated UTF-8 in a 256-byte stack buffer with a heap fallback, pins it, and calls the native `LoadModule`. | **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `LoadModule`, `EncodeUtf8`) |
| `LoadModuleFromSource` | `IModule? LoadModuleFromSource(this ISession self, string moduleName, string path, ISlangBlob source, out ISlangBlob? outDiagnostics)` | Encodes both strings as UTF-8 and calls the blob-source overload. | **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `LoadModuleFromSource`) |
| `LoadModuleFromSourceString` | `IModule? LoadModuleFromSourceString(this ISession self, string moduleName, string path, string source, out ISlangBlob? outDiagnostics)` | Encodes all three strings as UTF-8. Uses a 256-byte buffer for the name and path and an 8192-byte buffer for the source, allocating when a value does not fit. | **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `LoadModuleFromSourceString`, `ShortStringStackBytes`, `LongStringStackBytes`; `samples/Docs/DocsSlang.cs` printed `LoadModuleFromSourceString: loaded=True diagnostics=<none>`) |
| `LoadModuleFromIRBlob` | `IModule? LoadModuleFromIRBlob(this ISession self, string moduleName, string path, ISlangBlob source, out ISlangBlob? outDiagnostics)` | Encodes both strings and calls the IR-blob overload. | **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `LoadModuleFromIRBlob`) |
| `GetDynamicObjectRTTIBytes` | `void GetDynamicObjectRTTIBytes(this ISession self, TypeReflection type, TypeReflection interfaceType, Span<byte> buffer)` | Pins `buffer`, passes it as `uint*` and its length as `uint`, and throws on a failing `Result`. A 16-byte buffer succeeds; 15 bytes or fewer makes the native call return `SLANG_E_BUFFER_TOO_SMALL` (`0x82000001`), which the helper throws, and writes nothing. | **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `GetDynamicObjectRTTIBytes`; `samples/Docs/DocsSlang.cs`, `VerifyRttiBuffer` asserts both the 16-byte and 15-byte cases) |

- **Parameters:** The session proxy. String overloads take managed strings. The blob overloads take a proxy that native code AddRefs.
- **Returns:** `IModule?` from the loaders. `null` means the native call failed or returned a null pointer. Diagnostics blobs may be non-null even on success.
- **Exceptions:** `SlangException` from `CreateCompositeComponentType` and `GetDynamicObjectRTTIBytes` when the native `Result` is a failure.
- **Threading or ordering:** No synchronization. Keep the session alive for the duration of each call.
- **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `ISessionExtensions`; `Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ISessionExtensions`)

#### `ICompileRequestExtensions`

```csharp
public static unsafe class ICompileRequestExtensions
```

Nine helpers over the deprecated `ICompileRequest` struct. They bridge the raw `nint` COM pointers that the `sp*` entry points carry.

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `GetSession` | `Result GetSession(this ICompileRequest self, out ISession? session)` | Calls `spCompileRequest_getSession` and wraps the pointer with `Slang.WrapComInstance`. The out value is `null` on failure. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `GetSession`) |
| `GetProgram` | `Result GetProgram(this ICompileRequest self, out IComponentType? program)` | Returns the linked program. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `GetProgram`) |
| `GetProgramWithEntryPoints` | `Result GetProgramWithEntryPoints(this ICompileRequest self, out IComponentType? program)` | Returns the linked program including its entry points. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `GetProgramWithEntryPoints`) |
| `GetEntryPoint` | `Result GetEntryPoint(this ICompileRequest self, Int entryPointIndex, out IComponentType? entryPoint)` | Returns one entry point as a component. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `GetEntryPoint`) |
| `GetModule` | `Result GetModule(this ICompileRequest self, Int translationUnitIndex, out IModule? module)` | Returns the module for a translation unit. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `GetModule`) |
| `SetFileSystem` | `void SetFileSystem(this ICompileRequest self, ISlangFileSystem? fileSystem)` | Passes `0` for `null`, otherwise AddRefs the proxy for the native call and releases the extra reference afterwards. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `SetFileSystem`) |
| `SetWriter` | `void SetWriter(this ICompileRequest self, WriterChannel channel, ISlangWriter? writer)` | Same null and reference handling as `SetFileSystem`. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `SetWriter`) |
| `GetWriter` | `ISlangWriter? GetWriter(this ICompileRequest self, WriterChannel channel)` | Wraps the borrowed writer pointer without an AddRef. Release the returned proxy. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `GetWriter`) |
| `AddTranslationUnitSourceBlob` | `void AddTranslationUnitSourceBlob(this ICompileRequest self, int translationUnitIndex, RefString8 path, ISlangBlob sourceBlob)` | Converts the blob proxy to a raw pointer, calls the native method, and releases the extra reference. | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `AddTranslationUnitSourceBlob`) |

- **Parameters:** `Int` is the generated alias for `long`. `RefString8` must reference NUL-terminated UTF-8.
- **Returns:** The `Result`-returning members pass the native code through unchanged. The wrapped proxies are `null` when the call fails or returns a null pointer.
- **Exceptions:** None are thrown by these members. The caller decides whether to call `ThrowIfFailure`.
- **Threading or ordering:** The `Get*` members must not race the request's disposal. The request is a struct with `Dispose`.
- **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `ICompileRequestExtensions`; `Brutal.Slang/Generated/Structs.gen.cs`, `ICompileRequest`)

#### `ISlangBlobExtensions`

```csharp
public static unsafe partial class ISlangBlobExtensions
```

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `AsSpan` | `ReadOnlySpan<byte> AsSpan(this ISlangBlob self)` | Returns a span over the whole blob. The length is `checked((int)GetBufferSize().Value)`. The span is valid until the blob is released. | **Verified** (`Brutal.Slang/ISlangBlobExtensions.cs`, `AsSpan`; `samples/Docs/DocsSlang.cs` read `168` SPIR-V bytes and the text `"slang-blob"`) |

- **Parameters:** The blob proxy.
- **Returns:** A span over the native buffer, empty when the size is zero.
- **Exceptions:** `OverflowException` from the checked cast when the native size exceeds `int.MaxValue`.
- **Verified** (`Brutal.Slang/ISlangBlobExtensions.cs`, `AsSpan`)

#### `EntryPointLayoutExtensions`

```csharp
public static unsafe class EntryPointLayoutExtensions
```

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `GetComputeThreadGroupSize` | `(ulong X, ulong Y, ulong Z) GetComputeThreadGroupSize(this EntryPointLayout entryPoint)` | Calls `spReflectionEntryPoint_getComputeThreadGroupSize` with a three-element `ulong` buffer and returns the `[numthreads]` values. `EntryPointLayout` here is the global alias for `Brutal.SlangApi.EntryPointReflection`. | **Verified** (`Brutal.Slang/EntryPointLayoutExtensions.cs`, `GetComputeThreadGroupSize`; `Brutal.Slang/Generated/GlobalUsings.gen.cs`, the `EntryPointLayout` alias; `samples/Docs/DocsSlang.cs` printed `numthreads=(4, 1, 1)`) |

- **Parameters:** An entry-point reflection handle that borrows from its program layout.
- **Returns:** The three thread-group dimensions.
- **Behavior:** The caller must keep the component that produced the layout alive. The source comment states this requirement, and the sample reads the handle only while the owning program is alive. Reading it after the owner is released faults natively, so the sample cannot exercise that direction.
- **Exceptions:** None.
- **Threading or ordering:** Read-only. No synchronization.
- **Verified** for the values (`samples/Docs/DocsSlang.cs`); the lifetime rule is **Unverified** (`Brutal.Slang/EntryPointLayoutExtensions.cs`, comment; the read-after-release case is a use-after-free fault).

#### Generated global aliases

`Brutal.Slang/Generated/GlobalUsings.gen.cs` declares global aliases. They are not types in the index, but they change how the public surface reads. **Verified** (`Brutal.Slang/Generated/GlobalUsings.gen.cs`).

| Alias | Target | Note |
| --- | --- | --- |
| `Session` | `Brutal.SlangApi.IGlobalSession` | Global session, not `ISession`. |
| `CompileRequest` | `Brutal.SlangApi.ICompileRequest` | Deprecated compile-request handle. |
| `IBlob` | `Brutal.SlangApi.ISlangBlob` | Used in many interface signatures. |
| `ProgramLayout` | `Brutal.SlangApi.ShaderReflection` | Layout handle. |
| `Reflection` | `Brutal.SlangApi.ProgramLayout` | Alias of the alias. |
| `EntryPointLayout` | `Brutal.SlangApi.EntryPointReflection` | Name swap with the next row. |
| `ReflectionEntryPoint` | `Brutal.SlangApi.EntryPointLayout` | Name swap with the previous row. |
| `ReflectionType`, `ReflectionTypeLayout`, `ReflectionVariable`, `ReflectionVariableLayout`, `ReflectionParameter` | `TypeReflection`, `TypeLayoutReflection`, `VariableReflection`, `VariableLayoutReflection`, `VariableLayoutReflection` | Reflection handle names. |
| `ReflectionDecl`, `ReflectionFunction`, `ReflectionGeneric`, `ReflectionModifier`, `ReflectionTypeParameter`, `ReflectionAttribute` | `DeclReflection`, `FunctionReflection`, `GenericReflection`, `Modifier`, `TypeParameterReflection`, `ReflectionUserAttribute` | Reflection handle names. |
| `GenericArgType` | `ReflectionGenericArgType` | Generic argument discriminator. |
| `Int`, `UInt`, `Int32`, `UInt32`, `Size`, `SSize` | `long`, `ulong`, `int`, `uint`, `ulong`, `long` | Native-width names. |
| `Bool` | `Brutal.Bool8` | Native boolean. |
| `DiagnosticCallback`, `FileSystemContentsCallBack`, `FuncPtr`, `VMExtFunction`, `VMPrintFunc` | `delegate* unmanaged[Cdecl]` signatures | Native callbacks. |
| `*Integral` | `int` or `uint` | Backing type for the generated enums, for example `CompileTargetIntegral`. |

## Generated bindings

Generator: unknown. Only `Brutal.Slang/Generated/InterfacesExt.gen.cs` begins with `// <auto-generated />`. The other seven files under `Generated/` carry no generator header. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs:1`, `Brutal.Slang/Generated/Slang.gen.cs:1`, `Brutal.Slang/Generated/Interfaces.gen.cs:1`, `Brutal.Slang/Generated/Structs.gen.cs:1`, `Brutal.Slang/Generated/Enumerations.gen.cs:1`, `Brutal.Slang/Generated/Constants.gen.cs:1`, `Brutal.Slang/Generated/Classes.gen.cs:1`, `Brutal.Slang/Generated/GlobalUsings.gen.cs:1`).

Native source: Slang. Every import names the library `slang` and calls either the deprecated `sp*` exports or the current `slang_*` exports. **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `PInvoke`, 277 `[LibraryImport("slang")]` declarations). The bundled notice names upstream commit `d1f52c8993a501bd52d4fbd044bfeb9ecdceb9f4`, 10 March 2026. **Unverified** (`Brutal.Slang/LICENSES/BRUTAL-SLANG-THIRD-PARTY-NOTICES.txt`, the Slang section). The running library reports build tag `2026.7`. **Verified** (`samples/Docs/DocsSlang.cs` printed `GetBuildTag: 2026.7`).

The 23 interfaces carry `[GeneratedComInterface]` and a Slang IID. Their methods use `[PreserveSig]` and explicit `[MarshalUsing]` marshallers, so native failure returns as `Result` instead of a managed exception. Most interfaces have a matching `*Extensions` class with throwing and `Try*` helpers. **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangBlob`, `ISession`; `Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentTypeExtensions`).

### Generated interfaces

| Interface | Base | Methods | Role | Evidence |
| --- | --- | --- | --- | --- |
| `ISlangUnknown` | none | 0 | COM `IUnknown` marker with IID `00000000-0000-0000-c000-000000000046`. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangUnknown`) |
| `ISlangCastable` | none | 1 | `CastAs(ref Uuid)` returns a raw interface pointer. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangCastable`) |
| `ISlangClonable` | `ISlangCastable` | 1 | `Clone(ref Uuid)` returns a raw interface pointer. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangClonable`) |
| `ISlangBlob` | none | 2 | Buffer pointer and `ByteSize` length. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangBlob`) |
| `ISlangFileSystem` | `ISlangCastable` | 1 | `LoadFile` returns a blob. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangFileSystem`) |
| `ISlangSharedLibrary_Dep1` | none | 1 | Deprecated symbol lookup by name. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangSharedLibrary_Dep1`) |
| `ISlangSharedLibrary` | `ISlangCastable` | 1 | Symbol lookup by name. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangSharedLibrary`) |
| `ISlangSharedLibraryLoader` | none | 1 | Loads a shared library by path. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangSharedLibraryLoader`) |
| `ISlangFileSystemExt` | `ISlangFileSystem` | 7 | File identity, combined paths, path type, canonical and display paths, cache clearing, directory enumeration, OS path kind. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangFileSystemExt`) |
| `ISlangMutableFileSystem` | `ISlangFileSystemExt` | 4 | Save, save blob, remove, create directory. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangMutableFileSystem`) |
| `ISlangWriter` | none | 6 | Append buffer, end append, write, flush, console query, mode. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangWriter`) |
| `ISlangProfiler` | none | 4 | Entry count, name, time, invocation counts. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangProfiler`) |
| `IGlobalSession` | none | 29 | Session and compile-request creation, downstream compiler selection, preludes, core and built-in module compilation, command-line parsing, session digest. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IGlobalSession`) |
| `ISession` | none | 21 | Module loading, composite creation, specialization, type layout, mangled names, compile requests, conformance, RTTI, module-info loading. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISession`) |
| `IComponentType` | none | 14 | Layout, entry-point and target code, hash, specialization, linking, host callable, metadata. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IComponentType`) |
| `IModule` | `IComponentType` | 13 | Entry points, serialization, write to file, name, path, identity, dependencies, module reflection, disassembly. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IModule`) |
| `ITypeConformance` | `IComponentType` | 0 | Marker for a type-conformance component. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ITypeConformance`) |
| `IMetadata` | `ISlangCastable` | 2 | Parameter-location query and debug build identifier. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IMetadata`) |
| `ICompileResult` | `ISlangCastable` | 3 | Item count, item data, metadata. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ICompileResult`) |
| `IEntryPoint` | `IComponentType` | 1 | Function reflection. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IEntryPoint`) |
| `IComponentType2` | none | 3 | Target and entry-point compile results, target host callable. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IComponentType2`) |
| `IModulePrecompileService_Experimental` | none | 4 | Precompile for a target, fetch precompiled code, module dependency count and dependency. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IModulePrecompileService_Experimental`) |
| `IByteCodeRunner` | none | 11 | Load module, select and find functions, function info, working set, execute, error string, return value, extension handlers, print callback. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IByteCodeRunner`) |

### Generated extension classes

For most native methods that return `Result` and produce an out value, these classes add a throwing form named after the method and a `Try*` form that returns `Result`. A few methods have only the `Try*` form, such as `IModuleExtensions.TryWriteToFile`. Throwing forms call `ThrowIfFailure()` but do not check the out value for null. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentTypeExtensions.GetEntryPointCode`, `IModuleExtensions.FindEntryPointByName`, `IModuleExtensions.TryWriteToFile`).

| Class | Target | Members | Evidence |
| --- | --- | --- | --- |
| `ISlangFileSystemExtensions` | `ISlangFileSystem` | 2 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ISlangFileSystemExtensions`) |
| `ISlangSharedLibraryLoaderExtensions` | `ISlangSharedLibraryLoader` | 2 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ISlangSharedLibraryLoaderExtensions`) |
| `ISlangFileSystemExtExtensions` | `ISlangFileSystemExt` | 9 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ISlangFileSystemExtExtensions`) |
| `ISlangMutableFileSystemExtensions` | `ISlangMutableFileSystem` | 4 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ISlangMutableFileSystemExtensions`) |
| `ISlangWriterExtensions` | `ISlangWriter` | 3 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ISlangWriterExtensions`) |
| `IGlobalSessionExtensions` | `IGlobalSession` | 21 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `Brutal.Slang/IGlobalSessionExtensions.cs`) |
| `ISessionExtensions` | `ISession` | 20 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `Brutal.Slang/ISessionExtensions.cs`) |
| `IComponentTypeExtensions` | `IComponentType` | 20 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentTypeExtensions`) |
| `IModuleExtensions` | `IModule` | 11 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IModuleExtensions`) |
| `ICompileResultExtensions` | `ICompileResult` | 4 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `ICompileResultExtensions`) |
| `IMetadataExtensions` | `IMetadata` | 1 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IMetadataExtensions`) |
| `IByteCodeRunnerExtensions` | `IByteCodeRunner` | 7 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IByteCodeRunnerExtensions`) |
| `IComponentType2Extensions` | `IComponentType2` | 6 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentType2Extensions`) |
| `IModulePrecompileService_ExperimentalExtensions` | `IModulePrecompileService_Experimental` | 6 | **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IModulePrecompileService_ExperimentalExtensions`) |
| `ISlangBlobExtensions` | `ISlangBlob` | 1 | **Verified** (`Brutal.Slang/ISlangBlobExtensions.cs`, `ISlangBlobExtensions`) |
| `ICompileRequestExtensions` | `ICompileRequest` | 9 | **Verified** (`Brutal.Slang/ICompileRequestExtensions.cs`, `ICompileRequestExtensions`) |
| `EntryPointLayoutExtensions` | `Brutal.SlangApi.EntryPointReflection` (`EntryPointLayout` alias) | 1 | **Verified** (`Brutal.Slang/EntryPointLayoutExtensions.cs`, `EntryPointLayoutExtensions`) |

### Generated value types

Seventeen structs carry `[InteropHandle]`, which makes the compiler generator add a nested `Handle` and the `Pointer` and `IsNull()` members in the package build. The remaining structs are native layouts, explicit unions, or the hand-written `Result`. **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, the `[InteropHandle]` attributes; `docs/tools/compare_types.py` package listing, the 17 `*.Handle` types).

| Type | Kind | Role | Evidence |
| --- | --- | --- | --- |
| `Result` | hand-written | Return code. Documented above. | **Verified** (`Brutal.Slang/Result.cs`, `Result`) |
| `BufferReflection` | handle | Reflection handle with no members. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `BufferReflection`) |
| `ByteCodeFuncInfo` | layout | `ParameterCount`, `ReturnValueSize`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ByteCodeFuncInfo`) |
| `ByteCodeRunnerDesc` | layout | `StructSize` for `slang_createByteCodeRunner`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ByteCodeRunnerDesc`) |
| `CompileCoreModuleFlag` | handle | Handle plus the nested `Enum`; `WriteDocumentation = 0x1`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `CompileCoreModuleFlag`) |
| `CompilerOptionEntry` | layout | `Name` and `Value` pair for compiler-option arrays. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `CompilerOptionEntry`) |
| `CompilerOptionValue` | layout | Kind plus two int slots and two string pointers. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `CompilerOptionValue`) |
| `DeclReflection` | handle | Declaration reflection: children, name, kind, casts, parent, modifiers. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `DeclReflection`) |
| `EntryPoint` | layout | Empty struct with no members. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `EntryPoint`) |
| `EntryPointLayout` | handle | Empty handle; the `ReflectionEntryPoint` alias targets this type. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `EntryPointLayout`; `Brutal.Slang/Generated/GlobalUsings.gen.cs`, `ReflectionEntryPoint`) |
| `EntryPointReflection` | handle | Empty handle; the `EntryPointLayout` alias targets this type. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `EntryPointReflection`; `Brutal.Slang/Generated/GlobalUsings.gen.cs`, `EntryPointLayout`) |
| `FunctionReflection` | handle | Function name, parameters, result type, generics, overloads, specialization. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `FunctionReflection`) |
| `GenericArgReflection` | union | `TypeVal`, `IntVal`, `BoolVal` at overlapping offsets. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `GenericArgReflection`) |
| `GenericReflection` | handle | Type and value parameters, constraints, inner declarations, specialization. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `GenericReflection`) |
| `GlobalSessionDesc` | layout | `StructureSize` (`uint`), `ApiVersion`, `MinLanguageVersion`, `EnableGlsl`, `Reserved[16]`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `GlobalSessionDesc`) |
| `ICompileRequest` | handle | Deprecated request struct with `Dispose` and the `sp*` setter and getter surface. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ICompileRequest`) |
| `Modifier` | handle | Handle plus nested `Id` enum of 11 modifier identifiers. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `Modifier`) |
| `PreprocessorMacroDesc` | layout | `Name` and `Value` string pointers. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `PreprocessorMacroDesc`) |
| `ProgramLayout` | handle | Empty handle. The `ProgramLayout` and `Reflection` aliases target `ShaderReflection`, not this type. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ProgramLayout`; `Brutal.Slang/Generated/GlobalUsings.gen.cs`, `ProgramLayout`, `Reflection`) |
| `ReflectionGenericArg` | union | `TypeVal`, `IntVal`, `BoolVal` at overlapping offsets. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ReflectionGenericArg`) |
| `ReflectionUserAttribute` | handle | Name, argument count, argument types, and argument values. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ReflectionUserAttribute`) |
| `SessionDesc` | layout | 15 fields: size, targets, flags, matrix layout, search paths, macros, file system, GLSL flags, compiler options, SPIR-V validation. A zero `StructureSize` is accepted by `CreateSession`, but code generation for target 0 fails with `0x80070057`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `SessionDesc`; `samples/Docs/DocsSlang.cs`, `VerifyOmittedStructureSize`) |
| `ShaderReflection` | handle | Empty handle; the `ProgramLayout` alias targets this type. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ShaderReflection`; `Brutal.Slang/Generated/GlobalUsings.gen.cs`, `ProgramLayout`) |
| `SourceLocation` | layout | `FilePath`, `Line`, `Column`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `SourceLocation`) |
| `SpecializationArg` | union | Nested `Kind` plus `Type` or `Expr` at offset 8. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `SpecializationArg`) |
| `TargetDesc` | layout | 9 fields: size, format, profile, flags, floating-point mode, line directives, scalar layout, compiler options. A zero `StructureSize` leaves the target unusable, and code generation fails with `0x80004005`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `TargetDesc`; `samples/Docs/DocsSlang.cs`, `VerifyOmittedStructureSize`) |
| `TerminatedChars` | layout | `fixed byte Chars[1]`, marking a null-terminated character buffer. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `TerminatedChars`) |
| `TypeLayoutReflection` | handle | Size, stride, alignment, fields, binding ranges, descriptor sets, sub-object ranges. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `TypeLayoutReflection`) |
| `TypeParameterReflection` | handle | Name, index, constraint count, constraints. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `TypeParameterReflection`) |
| `TypeReflection` | handle | Kind, fields, element counts, scalar type, resource shape and access, name, generics, specialization. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `TypeReflection`) |
| `Uuid` | layout | `Data1`, `Data2`, `Data3`, and `fixed byte Data4[8]`, a COM-compatible GUID. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `Uuid`) |
| `VariableLayoutReflection` | handle | Type layout, variable, offsets, binding and descriptor ranges. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `VariableLayoutReflection`) |
| `VariableReflection` | handle | Name, type, modifier, user attributes, default values, generics, specialization. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `VariableReflection`) |
| `VMExecInstHeader` | layout | Function pointer, opcode extension, operand count. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `VMExecInstHeader`) |
| `VMExecOperand` | layout | Section pointer, type, size, offset. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `VMExecOperand`) |

### Public classes

| Type | Role | Evidence |
| --- | --- | --- |
| `Slang` | Static entry point. Hand-written members and generated reflection and replay wrappers. | **Verified** (`Brutal.Slang/Slang.cs`, `Brutal.Slang/Generated/Slang.gen.cs`) |
| `Slang.PInvoke` | 277 `[LibraryImport("slang")]` declarations and the native loader. | **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `Slang.PInvoke`; `Brutal.Slang/Slang.cs`, `PInvoke` static constructor) |
| `Constants` | `ApiVersion`, facility constants, `Ok`. | **Verified** (`Brutal.Slang/Generated/Constants.gen.cs`, `Constants`) |
| `SlangException` | Exception carrying a failing `Result`. | **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException`) |

`Constants` values: `ApiVersion = 0`, `FacilityBase = 0x200`, `FacilityExternalBase = 0x210`, `FacilityWinApi = 7`, `FacilityWinGeneral = 0`, `FacilityWinInterface = 4`, `Ok = 0`. **Verified** (`Brutal.Slang/Generated/Constants.gen.cs`, `Constants`).

### Generated enums

Fifty enum declarations: 44 top-level in `Enumerations.gen.cs` and six nested in `Structs.gen.cs`. The appendix lists every member with its value, 592 member lines in total. **Verified** (`Brutal.Slang/Generated/Enumerations.gen.cs`, `Brutal.Slang/Generated/Structs.gen.cs`; `python docs/tools/gen_type_index.py` output `592 enum members`).

| Enum | Declaration | Role |
| --- | --- | --- |
| `CompilerOptionName` | `public enum CompilerOptionName` | Names accepted by `CompilerOptionEntry.Name`. The appendix carries the full list, including macro, include, target, and debug options. |
| `CompilerOptionValueKind` | `public enum CompilerOptionValueKind` | Discriminator for the int and string slots of `CompilerOptionValue`. |
| `BuiltinModuleName` | `public enum BuiltinModuleName` | `Core` and `Glsl`. |
| `ContainerType` | `public enum ContainerType` | `None`, `UnsizedArray`, `StructuredBuffer`, `ConstantBuffer`, `ParameterBlock`. |
| `OperandDataType` | `public enum OperandDataType` | Bytecode operand type: general, int32, int64, float32, float64, string. |
| `Severity` | `public enum Severity : SeverityIntegral` | Diagnostic severity from `Disabled` to `Internal`. |
| `BindableResourceType` | `public enum BindableResourceType : BindableResourceIntegral` | Texture, sampler, uniform buffer, and related binding kinds. |
| `CompileTarget` | `public enum CompileTarget : CompileTargetIntegral` | Output target from `TargetUnknown` and `Glsl` through `Spirv`, `Hlsl`, `Dxil`, `Metal`, `Wgsl`, `HostVm`, and `TargetCountOf`. |
| `ContainerFormat` | `public enum ContainerFormat : ContainerFormatIntegral` | `None` or `SlangModule`. |
| `PassThrough` | `public enum PassThrough : PassThroughIntegral` | Downstream compiler: FXC, DXC, glslang, SPIRV-Dis, Clang, Visual Studio, GCC, NVRTC, LLVM, SPIRV-Opt, Metal, Tint, and others. |
| `ArchiveType` | `public enum ArchiveType : ArchiveTypeIntegral` | `Undefined`, `Zip`, `Riff`, `RiffDeflate`, `RiffLz4`, `CountOf`. |
| `FloatingPointMode` | `public enum FloatingPointMode : FloatingPointModeIntegral` | `Default`, `Fast`, `Precise`. |
| `FpDenormalMode` | `public enum FpDenormalMode : FpDenormalModeIntegral` | `DenormModeAny`, `DenormModePreserve`, `DenormModeFtz`. |
| `LineDirectiveMode` | `public enum LineDirectiveMode : LineDirectiveModeIntegral` | `Default`, `None`, `Standard`, `Glsl`, `SourceMap`. |
| `SourceLanguage` | `public enum SourceLanguage : SourceLanguageIntegral` | `Unknown`, `Slang`, `Hlsl`, `Glsl`, `C`, `Cpp`, `Cuda`, `Spirv`, `Metal`, `Wgsl`, `Llvm`, `CountOf`. |
| `ProfileID` | `public enum ProfileID : ProfileIDIntegral` | Profile identifier. Declares only `Unknown`. |
| `CapabilityID` | `public enum CapabilityID : CapabilityIDIntegral` | Capability identifier. Declares only `Unknown`. |
| `MatrixLayoutMode` | `public enum MatrixLayoutMode : MatrixLayoutModeIntegral` | Row-major, column-major, and the default mode. |
| `Stage` | `public enum Stage : StageIntegral` | Pipeline stages from `None` through the raster, compute, ray-tracing, mesh, amplification, and dispatch stages, plus the `Pixel = Fragment` alias. |
| `CooperativeMatrixUse` | `public enum CooperativeMatrixUse : CooperativeMatrixUseIntegral` | `A`, `B`, `Accumulator`. |
| `CooperativeVectorMatrixLayout` | `public enum CooperativeVectorMatrixLayout : CooperativeVectorMatrixLayoutIntegral` | `RowMajor`, `ColumnMajor`, `InferencingOptimal`, `TrainingOptimal`. |
| `DebugInfoLevel` | `public enum DebugInfoLevel : DebugInfoLevelIntegral` | `None`, `Minimal`, `Standard`, `Maximal`. |
| `DebugInfoFormat` | `public enum DebugInfoFormat : DebugInfoFormatIntegral` | `Default`, `C7`, `Pdb`, `Stabs`, `Coff`, `Dwarf`, `CountOf`. |
| `OptimizationLevel` | `public enum OptimizationLevel : OptimizationLevelIntegral` | `None`, `Default`, `High`, `Maximal`. |
| `EmitSpirvMethod` | `public enum EmitSpirvMethod : uint` | `Default`, `ViaGlsl`, `Directly`. |
| `EmitCpuMethod` | `public enum EmitCpuMethod : uint` | `Default`, `ViaCpp`, `ViaLlvm`. |
| `DiagnosticColor` | `public enum DiagnosticColor : uint` | `Auto`, `Always`, `Never`. |
| `PathType` | `public enum PathType : PathTypeIntegral` | `Directory`, `File`. |
| `OSPathKind` | `public enum OSPathKind : byte` | `None`, `Direct`, `OperatingSystem`. |
| `PathKind` | `public enum PathKind` | `Simplified`, `Canonical`, `Display`, `OperatingSystem`, `CountOf`. |
| `WriterChannel` | `public enum WriterChannel : WriterChannelIntegral` | `Diagnostic`, `StdOutput`, `StdError`, `CountOf`. |
| `WriterMode` | `public enum WriterMode : WriterModeIntegral` | `Text`, `Binary`. |
| `ReflectionGenericArgType` | `public enum ReflectionGenericArgType : uint` | `GenericArgType`, `GenericArgInt`, `GenericArgBool`. |
| `TypeKind` | `public enum TypeKind : TypeKindIntegral` | Type classification from `None` and `Struct` through `Enum` and `Count`. |
| `ScalarType` | `public enum ScalarType : ScalarTypeIntegral` | Scalar classification including void, bool, integer and floating widths, and pointer kinds. |
| `DeclKind` | `public enum DeclKind : DeclKindIntegral` | `UnsupportedForReflection`, `Struct`, `Func`, `Module`, `Generic`, `Variable`, `Namespace`, `Enum`. |
| `ResourceShape` | `public enum ResourceShape : ResourceShapeIntegral` | Texture and buffer shapes with masks and flags, including cube-array and multisample combinations. |
| `ResourceAccess` | `public enum ResourceAccess : ResourceAccessIntegral` | `None`, `Read`, `ReadWrite`, `RasterOrdered`, `Append`, `Consume`, `Write`, `Feedback`, `Unknown`. |
| `ParameterCategory` | `public enum ParameterCategory : ParameterCategoryIntegral` | Layout parameter categories from `None` and `Mixed` through constant buffer, resource, varying, sampler, descriptor table, push constant, register space, ray payload, and shader record. |
| `BindingType` | `public enum BindingType : BindingTypeIntegral` | Binding kinds used by type-layout binding ranges and descriptor sets. |
| `LayoutRules` | `public enum LayoutRules : LayoutRulesIntegral` | `Default`, `MetalArgumentBufferTier2`, `DefaultStructuredBuffer`, `DefaultConstantBuffer`. |
| `ModifierID` | `public enum ModifierID : ModifierIDIntegral` | `Shared`, `NoDiff`, `Static`, `Const`, `Export`, `Extern`, `Differentiable`, `Mutating`, `In`, `Out`, `InOut`. |
| `ImageFormat` | `public enum ImageFormat : ImageFormatIntegral` | Texture and image pixel formats from `Unknown`, `RGBA32F`, and `RGBA16F` through normalized, signed-integer, unsigned-integer, and `BGRA8` variants. |
| `LanguageVersion` | `public enum LanguageVersion : uint` | `Unknown`, `Legacy = 2018`, `_2025`, `_2026`, `Default = Legacy`, `Latest = _2026`. |
| `CompileCoreModuleFlag.Enum` | `public enum Enum : CompileCoreModuleFlags` | `WriteDocumentation = 0X1`. |
| `DeclReflection.Kind` | `public enum Kind` | Declaration kinds exposed by `DeclReflection.GetKind`. |
| `Modifier.Id` | `public enum Id : ModifierIDIntegral` | Modifier identifiers mirroring `ModifierID`. |
| `SpecializationArg.Kind` | `public enum Kind` | `Unknown`, `Type`, `Expr`. |
| `TypeReflection.Kind` | `public enum Kind` | Type kinds exposed by `TypeReflection.GetKind`. |
| `TypeReflection.ScalarType` | `public enum ScalarType : ScalarTypeIntegral` | Scalar classification exposed by `TypeReflection.GetScalarType`. |

All rows are **Verified** (`Brutal.Slang/Generated/Enumerations.gen.cs`, the named enum; `Brutal.Slang/Generated/Structs.gen.cs`, the six nested enums).

## Skipped public types

None. Every public type in the index appears in this page.

## Full type index

[`slang.index.md`](slang.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Slang --output docs/api/slang.index.md --enums-output docs/api/slang.enums.md --command "python docs/tools/gen_type_index.py Brutal.Slang --output docs/api/slang.index.md --enums-output docs/api/slang.enums.md"`.

Full enum member list with values: [`slang.enums.md`](slang.enums.md).

## Inferences

None.
