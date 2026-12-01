# Brutal.ShaderC API

**Namespace:** `Brutal.ShaderCApi`
**Library:** `Brutal.ShaderC`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.ShaderC@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.ShaderC@2026.10.3`: the compiled assembly adds three nested `Handle` types (`Compiler.Handle`, `CompileOptions.Handle`, `CompilationResult.Handle`) from the `[InteropHandle]` generator. No public type is missing and no other type differs.

The checkout has no project files, so this page documents the source in `Brutal.ShaderC/`. **Verified** (`find` at the repository root: no `.sln`, `.csproj`, or `Directory.*` files). `samples/Docs/DocsShaderC.cs` pins `Ahwoo.Brutal.ShaderC@2026.10.3` with `Ahwoo.Brutal.Core@2026.10.4`, `Ahwoo.Brutal.Interop@2026.10.2`, `Ahwoo.Brutal.Memory@2026.10.2`, and `Ahwoo.Brutal.Strings@2026.10.2`. Behavior confirmed by running the sample is verified against those packages, not against this checkout.

`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.ShaderC --version 2026.10.3 --assembly Brutal.ShaderC --library Brutal.ShaderC` reports 30 checkout types, 33 package types, and no type missing from the package. The three extra package types are the nested `Handle` structs. **Verified** (`docs/tools/compare_types.py` run output).

## Hand-written types

### Namespace `Brutal.ShaderCApi`

#### `CompilerExtensions`

```csharp
public static class CompilerExtensions
```

Extension methods over the generated `Compiler` and `CompilationResult` types. Each compile helper throws the typed exception for the result status and disposes the failed intermediate result before the throw.

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `ThrowIfFailed` | `CompilationResult ThrowIfFailed(this in CompilationResult result)` | Returns `result` when the status is `Success`. Otherwise throws the exception mapped to the status. Does not dispose the result. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `Compile` (span) | `CompilationResult Compile(this in Compiler c, ReadOnlySpan<byte> source, ShaderKind kind, RefString8 inputFileName, RefString8 entryPoint, CompileOptions options)` | Calls `CompileIntoSpv`, then `ThrowIfFailedOrDispose`. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile`) |
| `Preprocess` | `CompilationResult Preprocess(this in Compiler c, ReadOnlySpan<byte> source, ShaderKind kind, RefString8 inputFileName, RefString8 entryPoint, CompileOptions options)` | Calls `CompileIntoPreprocessedText`, then `ThrowIfFailedOrDispose`. The bytes are preprocessed text, not SPIR-V. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Preprocess`, `samples/Docs/DocsShaderC.cs` prints `Preprocess: status=Success bytes=90 macro expanded=True`) |
| `Compile` (string) | `CompilationResult Compile(this in Compiler c, string source, ShaderKind kind, string inputFileName, string entryPoint = "main", CompileOptions options = default)` | UTF-8 encodes the three strings with the internal `BespokeUtf8Encoder`, adds a NUL after each, and delegates to the span overload. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile`, `Brutal.ShaderC/BespokeUtf8Encoder.cs`, `BespokeUtf8Encoder`) |
| `CompileFile` | `CompilationResult CompileFile(this in Compiler c, string path, ShaderKind kind, string entryPoint = "main", CompileOptions options = default)` | Reads the file with `File.ReadAllBytes`, uses `path` as the input file name, and delegates to the span overload. Relative `#include` paths anchor against that name. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.CompileFile`, `samples/Docs/DocsShaderC.cs` compiles `shader.frag` with a relative include) |
| `Assemble` | `CompilationResult Assemble(this in Compiler c, ReadOnlySpan<byte> sourceAssembly, CompileOptions options)` | Calls `AssembleIntoSpv`, then `ThrowIfFailedOrDispose`. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Assemble`, `samples/Docs/DocsShaderC.cs` prints `Assemble: status=Success bytes=128 magic=0x07230203`) |

- **Parameters:** Each compile or preprocess method requires a `ShaderKind`, an input file name, and an entry point. The span overloads take `RefString8` values that must reference NUL-terminated UTF-8 bytes.
- **Returns:** A `CompilationResult` with status `Success`. The caller owns it and must dispose it.
- **Behavior:** On a non-success status the intermediate result is disposed and a `ShaderException` subclass is thrown. `ThrowIfFailed` is the only public method that leaves disposal to the caller.
- **Threading or ordering:** No locking. The `Compiler` and `CompileOptions` handles are not thread-safe.
- **Exceptions:** `ShaderInvalidStageException`, `ShaderCompilationException`, `ShaderInternalException`, `ShaderNullResultObjectException`, `ShaderInvalidAssemblyException`, `ShaderValidationException`, `ShaderTransformationException`, `ShaderConfigurationException`, or the base `ShaderException` for an unrecognised status. `CompileFile` also propagates `FileNotFoundException` and `IOException` from `File.ReadAllBytes`.
- **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions`)

`ThrowIfFailedOrDispose` is private and is not part of the public surface. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailedOrDispose`).

#### `CompileOptions`

```csharp
public partial struct CompileOptions
```

- **Behavior:** Handle over a native `shaderc_compile_options_t`. The generated half supplies the setters, `Clone`, and `Dispose`. The hand-written half supplies `SetDefaultIncludeCallbacks()`, which installs `ShaderC.Callbacks.Resolve` and `ShaderC.Callbacks.Release` with a null user-data pointer. **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `SetDefaultIncludeCallbacks`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions`).
- **Parameters:** `SetDefaultIncludeCallbacks()` takes no arguments and returns `void`.
- **Behavior:** The call overwrites any include callbacks already installed on the instance. **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `SetDefaultIncludeCallbacks` remarks).
- **Threading or ordering:** The options instance must outlive the compile that uses it, because native code keeps a raw pointer to the callbacks for the duration of the call. The sample disposes the handle as soon as `Compile` returns and then reads the result: `Options disposed after compile: status=Success bytes=336 magic=0x07230203`. The same source compiles to 452 bytes with default options, so the target and optimisation settings were consumed during the call, while the result stays readable afterwards. Disposing the handle before the call returns is a native use-after-free and is not exercised. **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `SetDefaultIncludeCallbacks` remarks, `samples/Docs/DocsShaderC.cs`).
- **Exceptions:** None are thrown by the hand-written member. **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `SetDefaultIncludeCallbacks`).
- **Generated setters:** `AddMacroDefinition`, `SetSourceLanguage`, `SetGenerateDebugInfo`, `SetEmitNonsemanticShaderDebugInfo`, `SetOptimizationLevel`, `SetForcedVersionProfile`, `SetIncludeCallbacks`, `SetSuppressWarnings`, `SetTargetEnv`, `SetTargetSpirv`, `SetWarningsAsErrors`, `SetLimit`, `SetAutoBindUniforms`, `SetAutoCombinedImageSampler`, `SetHlslIoMapping`, `SetHlslOffsets`, `SetBindingBase`, `SetBindingBaseForStage`, `SetPreserveBindings`, `SetMaxIdBound`, `SetAutoMapLocations`, `SetHlslRegisterSetAndBindingForStage`, `SetHlslRegisterSetAndBinding`, `SetHlslFunctionality1`, `SetHlsl16BitTypes`, `SetVulkanRulesRelaxed`, `SetInvertY`, `SetNanClamp`. **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions`).
- **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions`)

#### `IncludeResolveFn`

```csharp
public readonly unsafe struct IncludeResolveFn(
    delegate* unmanaged[Cdecl]<void*, byte*, IncludeType, byte*, nuint, IncludeResult*> handle
)
```

- **Parameters:** The constructor takes the native `shaderc_include_resolve_fn` pointer. Its arguments are user data, requested source, `IncludeType`, requesting source, and include depth.
- **Returns:** The struct stores the pointer in the public `Invoke` field.
- **Behavior:** Function-pointer wrapper only. The resolver must allocate the returned `IncludeResult` and its buffers and keep them valid until `IncludeResultReleaseFn` runs.
- **Verified** (`Brutal.ShaderC/Types/Delegates.cs`, `IncludeResolveFn`)

#### `IncludeResultReleaseFn`

```csharp
public readonly unsafe struct IncludeResultReleaseFn(delegate* unmanaged[Cdecl]<void*, IncludeResult*, void> handle)
```

- **Parameters:** The constructor takes the native `shaderc_include_result_release_fn` pointer.
- **Returns:** The struct stores the pointer in the public `Invoke` field.
- **Behavior:** Matching deallocator for `IncludeResolveFn`. It must free the same allocations the resolver made.
- **Verified** (`Brutal.ShaderC/Types/Delegates.cs`, `IncludeResultReleaseFn`)

#### `ShaderC`

```csharp
public static partial class ShaderC
```

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| Static constructor | `static ShaderC()` | Requests `shaderc_shared` through `NativeLibrary.Load(..., DllImportSearchPath.AssemblyDirectory)`, or `shaderc_shared.1` on macOS, then installs a `DllImportResolver` for the name `shaderc` that asserts it is the requested name and returns the loaded handle. A missing library surfaces as `TypeInitializationException` wrapping `DllNotFoundException`. | **Verified** (`Brutal.ShaderC/ShaderC.cs`, `ShaderC` static constructor, `samples/Docs/DocsShaderC.cs` prints `Missing native: PROBE PASS: TypeInitializationException wrapping DllNotFoundException: Unable to load DLL 'shaderc_shared' ...`) |
| `CreateCompiler` | `public static Compiler CreateCompiler()` | Calls `shaderc_compiler_initialize`. Returns the handle as-is, including a null handle on native failure. | **Verified** (`Brutal.ShaderC/ShaderC.cs`, `CreateCompiler`) |
| `CreateCompilerOptions` | `public static CompileOptions CreateCompilerOptions()` | Calls `shaderc_compile_options_initialize`. Returns the handle as-is, including a null handle on native failure. | **Verified** (`Brutal.ShaderC/ShaderC.cs`, `CreateCompilerOptions`) |
| `GetSpvVersion` | `public static unsafe void GetSpvVersion(out uint version, out uint revision)` | Reads the SPIR-V version and revision shaderc was built against. The version word holds the major version in bits 23-16, the minor in bits 15-8, and zeros in bits 7-0. | **Verified** (`Brutal.ShaderC/ShaderC.cs`, `GetSpvVersion`, `samples/Docs/DocsShaderC.cs` prints `GetSpvVersion: major=1 minor=6 packed=0x00010600 revision=1`) |
| `TryParseVersionProfile` | `public static unsafe bool TryParseVersionProfile(ReadOnlySpan<byte> str, out int version, out Profile profile)` | Parses a GLSL version/profile string such as `450core`. Returns `true` on success and fills both out parameters. `str` must be NUL-terminated because the native call treats it as a C string. | **Verified** (`Brutal.ShaderC/ShaderC.cs`, `TryParseVersionProfile`, `samples/Docs/DocsShaderC.cs` prints `True version=450 profile=Core`) |
| `TryInferShaderKind` | `public static bool TryInferShaderKind(ReadOnlySpan<char> path, out ShaderKind kind)` | Maps the lowercased file extension to a `ShaderKind`. Returns `false` and writes `default` for an unknown extension. | **Verified** (`Brutal.ShaderC/ShaderKindInference.cs`, `TryInferShaderKind`) |
| `InferShaderKind` | `public static ShaderKind InferShaderKind(ReadOnlySpan<char> path)` | Returns the inferred kind or throws `ArgumentException`. | **Verified** (`Brutal.ShaderC/ShaderKindInference.cs`, `InferShaderKind`) |

- **Exceptions:** `InferShaderKind` throws `ArgumentException` for an unknown extension. Accessing the type initializer throws `TypeInitializationException` wrapping `DllNotFoundException` when the native library cannot be loaded. **Verified** (`Brutal.ShaderC/ShaderKindInference.cs`, `InferShaderKind`, `samples/Docs/DocsShaderC.cs` prints `InferShaderKind("shader.txt") threw ArgumentException: True`; the missing-native child process prints `Missing native: PROBE PASS: TypeInitializationException wrapping DllNotFoundException: Unable to load DLL 'shaderc_shared' or one of its dependencies: The specified module could not be found. (0x8007007E)`).
- **Threading or ordering:** The type initializer runs once per process. The handle factories return handles that the caller must dispose exactly once. **Unverified** for the exactly-once requirement (`Brutal.ShaderC/ShaderC.cs`, `ShaderC` remarks).
- **Verified** (`Brutal.ShaderC/ShaderC.cs`, `Brutal.ShaderC/ShaderKindInference.cs`)

`TryInferShaderKind` and `InferShaderKind` map extensions after lowercasing and dropping the leading dot. An extension longer than 16 characters or absent is not recognised.

| Extension | `ShaderKind` | Extension | `ShaderKind` |
| --- | --- | --- | --- |
| `vert` | `VertexShader` | `rgen` | `RayGenShader` |
| `frag` | `FragmentShader` | `rmiss` | `MissShader` |
| `comp` | `ComputeShader` | `rchit` | `ClosestHitShader` |
| `geom` | `GeometryShader` | `rahit` | `AnyHitShader` |
| `tesc` | `TessControlShader` | `rint` | `IntersectionShader` |
| `tese` | `TessEvaluationShader` | `rcall` | `CallableShader` |
| `mesh` | `MeshShader` | | |
| `task` | `TaskShader` | | |

**Verified** (`Brutal.ShaderC/ShaderKindInference.cs`, the switch arms, `samples/Docs/DocsShaderC.cs` prints `TryInferShaderKind("shader.rchit"): True kind=ClosestHitShader` and `TryInferShaderKind("shader.FRAG"): True kind=FragmentShader`).

#### `ShaderC.Callbacks`

```csharp
public static class Callbacks
```

| Member | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `Resolve` | `public static unsafe IncludeResult* Resolve(void* data, byte* source, IncludeType type, byte* requestingSource, nuint depth)` | Allocates an `IncludeResult` with `Mem.AllocZeroed`, then resolves the include with `ResolveInternal`. On any exception it clears both buffers and puts the exception message into `Content`. | **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Resolve`) |
| `Release` | `public static unsafe void Release(void* data, IncludeResult* result)` | Frees `SourceName`, `Content`, and the `IncludeResult` itself with `Mem.Free`. A null pointer is a no-op. | **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Release`) |

- **Behavior:** `ResolveInternal` joins the requesting source's directory with the requested path using `Utf8.Path.Combine`, opens the file with `File.OpenHandle`, reads the whole file with `RandomAccess.Read` in a loop, and writes a NUL-terminated `SourceName`. Depth above 200 throws `InvalidOperationException`, which `Resolve` converts into an include failure. The sample pins the boundary: a root shader plus 200 nested includes compiles (`Include depth 200: status=Success bytes=636`), while 201 levels fail as a compile error (`Include depth 201: ShaderCompilationException: ...: Include depth 201 exceeded the maximum of 200; possible #include cycle.`), so the resolver accepts depth 200 exactly and reports the cycle as a diagnostic instead of recursing further. **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.ResolveInternal`, `MaxIncludeDepth`, `samples/Docs/DocsShaderC.cs`).
- **Threading or ordering:** Both methods are `[UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]` and are called by native code. They must not throw. **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Resolve`, `Callbacks.Release`).

#### Exception types

All exceptions derive from `ShaderException`, whose constructor captures the compiler diagnostic text eagerly with `result.GetErrorMessage()`. The exception does not take ownership of the result. **Verified** (`Brutal.ShaderC/Utilities/ShaderException.cs`, `ShaderException`).

| Type | Status | Source |
| --- | --- | --- |
| `ShaderException` | any unrecognised status | **Verified** (`Brutal.ShaderC/Utilities/ShaderException.cs`, `ShaderException`) |
| `ShaderInvalidStageException` | `CompilationStatus.InvalidStage` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`, `Brutal.ShaderC/Utilities/ShaderException.cs`, `ShaderInvalidStageException`) |
| `ShaderCompilationException` | `CompilationStatus.CompilationError` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`, `samples/Docs/DocsShaderC.cs` prints `Compile failure: ShaderCompilationException: broken.vert:5: error: 'this' : Reserved word.`) |
| `ShaderInternalException` | `CompilationStatus.InternalError` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `ShaderNullResultObjectException` | `CompilationStatus.NullResultObject` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `ShaderInvalidAssemblyException` | `CompilationStatus.InvalidAssembly` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `ShaderValidationException` | `CompilationStatus.ValidationError` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `ShaderTransformationException` | `CompilationStatus.TransformationError` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `ShaderConfigurationException` | `CompilationStatus.ConfigurationError` | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |

## Generated bindings

Generator: unknown. The three files under `Brutal.ShaderC/Generated/` carry no `<auto-generated>` marker and no generator header. **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs:1`, `Brutal.ShaderC/Generated/Structs.gen.cs:1`, `Brutal.ShaderC/Generated/Enumerations.gen.cs:1`).

Native source: shaderc. Library name in every attribute is `"shaderc"` and every entry point starts with `shaderc_`. **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `ShaderC.PInvoke`). The bundled notice names shaderc `v2026.2-dev`, commit `422c78aa4809afae803fdda9220c30e8c24daccf`, built from a fork at `github.com/morrow-rw/shaderc`, and ships `shaderc_shared` plus `SPIRV-Tools-shared`. **Unverified** (`Brutal.ShaderC/LICENSES/BRUTAL-SHADERC-THIRD-PARTY-NOTICES.txt`, section 1). The native files arrive through `Ahwoo.BRUTAL.ShaderC.Native@2026.10.3`, a dependency of the managed package. **Verified** (restored package layout: `ahwoo.brutal.shaderc.native/2026.10.3/runtimes/<rid>/native/`).

`ShaderC.gen.cs` holds the 46-entry `PInvoke` class. `Structs.gen.cs` holds the four value types and their native wrappers. `Enumerations.gen.cs` holds the eleven enums. The hand-written partial declarations add the throwing layer, stage inference, callbacks, and `SetDefaultIncludeCallbacks`. **Verified** (`Brutal.ShaderC/Generated/`, `Brutal.ShaderC/HighLevel.cs`, `Brutal.ShaderC/ShaderKindInference.cs`, `Brutal.ShaderC/Types/CompileOptions.cs`, `Brutal.ShaderC/Utilities/Callbacks.cs`).

The compiled assembly also exposes nested `Handle` structs and `IInteropHandle` members generated from `[InteropHandle]`. Those members exist only in the package build, not in the checked-in source. **Verified** (`docs/tools/compare_types.py` output, `Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`).

### Generated P/Invoke class

#### `ShaderC.PInvoke`

```csharp
public static unsafe partial class PInvoke
```

- **Behavior:** Holds the 46 `[LibraryImport("shaderc")]` declarations: handle creation and release, compile-options setters, the four compile and assemble calls, result accessors, and the two version helpers. The class is public, so the raw calls are callable without the throwing helpers. A `Debug.Assert` in the installed resolver requires the requested library name to be `shaderc`.
- **Exceptions:** None are declared. Native failures are reported through return values, and a null handle is returned unchanged.
- **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `ShaderC.PInvoke`, `Brutal.ShaderC/ShaderC.cs`, `ShaderC` static constructor)

### Generated handle structs

#### `Compiler`

```csharp
[InteropHandle]
public readonly unsafe partial struct Compiler : IDisposable
```

| Method | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `Dispose` | `public void Dispose()` | Calls `shaderc_compiler_release`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler.Dispose`) |
| `CompileIntoSpv` | `CompilationResult CompileIntoSpv(ReadOnlySpan<byte> sourceText, ShaderKind shaderKind, RefString8 inputFileName, RefString8 entryPointName, CompileOptions additionalOptions)` | Fixes the span and both string references, then calls `shaderc_compile_into_spv`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler.CompileIntoSpv`) |
| `CompileIntoSpvAssembly` | `CompilationResult CompileIntoSpvAssembly(ReadOnlySpan<byte> sourceText, ShaderKind shaderKind, RefString8 inputFileName, RefString8 entryPointName, CompileOptions additionalOptions)` | Calls `shaderc_compile_into_spv_assembly`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler.CompileIntoSpvAssembly`) |
| `CompileIntoPreprocessedText` | `CompilationResult CompileIntoPreprocessedText(ReadOnlySpan<byte> sourceText, ShaderKind shaderKind, RefString8 inputFileName, RefString8 entryPointName, CompileOptions additionalOptions)` | Calls `shaderc_compile_into_preprocessed_text`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler.CompileIntoPreprocessedText`) |
| `AssembleIntoSpv` | `CompilationResult AssembleIntoSpv(ReadOnlySpan<byte> sourceAssembly, CompileOptions additionalOptions)` | Calls `shaderc_assemble_into_spv`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler.AssembleIntoSpv`) |

- **Exceptions:** No managed validation. Native status comes back in the result. No member checks the handle before the native call.
- **Threading or ordering:** No synchronization. The handle is not thread-safe. **Unverified** (`Brutal.ShaderC/ShaderC.cs`, `CreateCompiler` remarks).
- **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler`)

#### `CompilationResult`

```csharp
[InteropHandle]
public readonly unsafe partial struct CompilationResult : IDisposable
```

| Method | Signature | Behavior | Tag |
| --- | --- | --- | --- |
| `Dispose` | `public void Dispose()` | Calls `shaderc_result_release`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.Dispose`) |
| `GetLength` | `public ByteSize64 GetLength()` | Byte length of the produced payload. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.GetLength`, `samples/Docs/DocsShaderC.cs` prints `bytes=452`) |
| `GetNumWarnings` | `public ByteSize64 GetNumWarnings()` | Warning count. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.GetNumWarnings`, `samples/Docs/DocsShaderC.cs` prints `warnings=0`) |
| `GetNumErrors` | `public ByteSize64 GetNumErrors()` | Error count. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.GetNumErrors`) |
| `GetCompilationStatus` | `public CompilationStatus GetCompilationStatus()` | Status of the compile. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.GetCompilationStatus`) |
| `GetBytes` | `public byte* GetBytes()` | Start of the produced bytes: SPIR-V, assembly, or preprocessed text. Repeated calls on a live result return the same pointer. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.GetBytes`, `samples/Docs/DocsShaderC.cs` reads 452 bytes and the magic number, then re-reads the same pointer and bytes after a second compile) |
| `GetErrorMessage` | `public string GetErrorMessage()` | Native diagnostic text, decoded by `InteropStringMarshaller`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult.GetErrorMessage`) |

The bytes behind `GetBytes` stay valid until `Dispose`. The sample captures the pointer and length, runs another compile, and finds the same pointer with identical bytes (`GetBytes valid until Dispose: status=Success bytes=452 samePointer=True sameBytes=True magic=0x07230203`), so later native allocations do not invalidate them. Reading after `Dispose` is a native use-after-free and is not exercised. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile` remarks, `samples/Docs/DocsShaderC.cs`).

#### `IncludeResult`

```csharp
public unsafe partial struct IncludeResult
```

| Field | Type | Meaning | Tag |
| --- | --- | --- | --- |
| `SourceName` | `byte*` | Fully resolved unique name. Empty on failure. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `IncludeResult.SourceName`) |
| `SourceNameLength` | `ByteSize64` | Length of `SourceName`. The buffer is still NUL-terminated. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `IncludeResult.SourceNameLength`, `Brutal.ShaderC/Utilities/Callbacks.cs`, `ResolveInternal`) |
| `Content` | `byte*` | File text, or the error message on failure. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `IncludeResult.Content`, `Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Resolve`) |
| `ContentLength` | `ByteSize64` | Length of `Content`. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `IncludeResult.ContentLength`) |
| `UserData` | `void*` | User data passed with the request. The default resolver does not set or free it. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `IncludeResult.UserData`, `Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Release`) |

- **Behavior:** Every allocation is owned by the resolver and is freed by the matching release callback. The default pair uses `Mem.Alloc`, `Mem.AllocZeroed`, and `Mem.Free`.
- **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Resolve`, `Callbacks.Release`)

### Generated enums

Every enum is `: uint`. Full member lists with values are in the enum appendix linked at the bottom of this page.

#### `CompilationStatus`

```csharp
public enum CompilationStatus : uint
```

Nine members from `Success` = 0 to `ConfigurationError` = 8. The members map one-to-one onto the exception types. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `CompilationStatus`, `Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`).

#### `ShaderKind`

```csharp
public enum ShaderKind : uint
```

Forced stages for vertex, fragment, compute, geometry, tessellation control and evaluation, plus GLSL aliases, `GlslInferFromSource`, the `GlslDefault*` fallbacks, `SpirvAssembly`, the six ray-tracing stages, and task and mesh stages. Several members are aliases of the same value, for example `GlslVertexShader = VertexShader`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `ShaderKind`).

#### `TargetEnv`

```csharp
public enum TargetEnv : uint
```

`Vulkan`, `Opengl`, `OpenglCompat`, and the obsolete `Webgpu`. `Default` equals `Vulkan`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `TargetEnv`).

#### `EnvVersion`

```csharp
public enum EnvVersion : uint
```

Vulkan 1.0 to 1.4 encoded as `1 << 22 | minor << 12`, `Opengl_4_5` = 450, and an obsolete `Webgpu`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `EnvVersion`).

#### `SpirvVersion`

```csharp
public enum SpirvVersion : uint
```

SPIR-V 1.0 to 1.6 encoded as the header version word, for example `_1_6` = `0x010600`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `SpirvVersion`).

#### `SourceLanguage`

```csharp
public enum SourceLanguage : uint
```

`Glsl` and `Hlsl`, passed to `CompileOptions.SetSourceLanguage`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `SourceLanguage`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions.SetSourceLanguage`).

#### `Profile`

```csharp
public enum Profile : uint
```

`None`, `Core`, `Compatibility`, and `Es`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `Profile`).

#### `OptimizationLevel`

```csharp
public enum OptimizationLevel : uint
```

`Zero`, `Size`, and `Performance`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `OptimizationLevel`).

#### `Limit`

```csharp
public enum Limit : uint
```

Resource limits accepted by `CompileOptions.SetLimit`, from GL limit names through compute, geometry, tessellation, atomic-counter, transform-feedback, and mesh limits. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `Limit`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions.SetLimit`).

#### `UniformKind`

```csharp
public enum UniformKind : uint
```

`Image`, `Sampler`, `Texture`, `Buffer`, `StorageBuffer`, and `UnorderedAccessView`, used by `SetBindingBase` and `SetBindingBaseForStage`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `UniformKind`).

#### `IncludeType`

```csharp
public enum IncludeType : uint
```

`Relative` for `#include "file"` and `Standard` for `#include <file>`. **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `IncludeType`).

## Skipped public types

None. All 30 public types in the index appear above, either as a hand-written type, a generated class or struct, or a generated enum.

## Full type index

[`shaderc.index.md`](shaderc.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.ShaderC --output docs/api/shaderc.index.md --enums-output docs/api/shaderc.enums.md`.

Full enum member list with values: [`shaderc.enums.md`](shaderc.enums.md).

## Inferences

None.
