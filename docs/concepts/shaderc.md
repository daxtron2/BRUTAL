# Shader compilation

**Subsystem:** `shaderc`
**Libraries:** `Brutal.ShaderC` (`Brutal.ShaderCApi`)
**Sample:** [`samples/Docs/DocsShaderC.cs`](../../samples/Docs/DocsShaderC.cs) pinned to `Ahwoo.Brutal.ShaderC@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.ShaderC@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.ShaderC@2026.10.3`: the compiled assembly adds three nested `Handle` types (`Compiler.Handle`, `CompileOptions.Handle`, `CompilationResult.Handle`) from the `[InteropHandle]` generator. No public type is missing and no other type differs.

## Purpose

`Brutal.ShaderC` binds the native shaderc library and turns shader source into SPIR-V. The native entry points are declared with `[LibraryImport("shaderc")]`. **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `ShaderC.PInvoke`).

The compiler produces three output forms: a SPIR-V binary module, SPIR-V text assembly, or preprocessed source text. A fourth call assembles SPIR-V text into a binary module. **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler.CompileIntoSpv`, `Compiler.CompileIntoSpvAssembly`, `Compiler.CompileIntoPreprocessedText`, `Compiler.AssembleIntoSpv`).

Three value types wrap native objects. `Compiler` wraps a compiler handle, `CompileOptions` wraps a compile-options handle, and `CompilationResult` wraps the result of one compile. Each is a `readonly unsafe partial struct` that implements `IDisposable` and releases the native object in `Dispose`. **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler`, `CompileOptions`, `CompilationResult`).

A hand-written layer adds a throwing API, shader-stage inference from file extensions, a disk-backed `#include` resolver, and typed exceptions. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions`, `Brutal.ShaderC/ShaderKindInference.cs`, `ShaderC.TryInferShaderKind`, `Brutal.ShaderC/Utilities/Callbacks.cs`, `ShaderC.Callbacks`, `Brutal.ShaderC/Utilities/ShaderException.cs`).

The native library is loaded in the `ShaderC` type initializer with `NativeLibrary.Load(..., DllImportSearchPath.AssemblyDirectory)`. macOS loads `shaderc_shared.1`; other platforms load `shaderc_shared`. The type also installs a `DllImportResolver` that answers only the name `shaderc`. **Verified** (`Brutal.ShaderC/ShaderC.cs`, `ShaderC` static constructor).

The native binaries ship in the separate `Ahwoo.BRUTAL.ShaderC.Native@2026.10.3` package, which the managed package depends on. It carries `shaderc_shared.dll`, `libshaderc_shared.so`, `libshaderc_shared.dylib`, and the matching SPIRV-Tools shared libraries for win-x64, linux-x64, and osx-arm64. **Verified** (restored package layout `ahwoo.brutal.shaderc.native/2026.10.3/runtimes/<rid>/native/`).

The sample first pins the missing-native failure in a child process, then compiles a fragment shader, reads the SPIR-V bytes, compiles a file through the include resolver, assembles a text module, and catches one failed compile. It also pins the include-depth limit (200 accepted, 201 rejected), disposes an options handle before reading the result it configured, and re-reads SPIR-V bytes while the result stays alive. It ran with `dotnet run samples/Docs/DocsShaderC.cs`. **Verified** (exit code 0, printed `Missing native: PROBE PASS: TypeInitializationException wrapping DllNotFoundException: Unable to load DLL 'shaderc_shared' or one of its dependencies: The specified module could not be found. (0x8007007E)`, `Compile: status=Success bytes=452`, `SPIR-V magic: 0x07230203`, `Compile failure: ShaderCompilationException: broken.vert:5: error: 'this' : Reserved word.`, `Include depth 200: status=Success bytes=636`, `Include depth 201: ShaderCompilationException: ...: Include depth 201 exceeded the maximum of 200; possible #include cycle.`, `Options disposed after compile: status=Success bytes=336 magic=0x07230203`, `GetBytes valid until Dispose: status=Success bytes=452 samePointer=True sameBytes=True magic=0x07230203`). Results quoted from the run are verified against the pinned package, not against this checkout.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `ShaderC` | `Brutal.ShaderCApi` | Static entry point: creates handles, reports the SPIR-V version, parses version/profile strings, infers shader stages, hosts `PInvoke` and `Callbacks`. | **Verified** (`Brutal.ShaderC/ShaderC.cs`, `Brutal.ShaderC/ShaderKindInference.cs`, `Brutal.ShaderC/Generated/ShaderC.gen.cs`) |
| `ShaderC.PInvoke` | `Brutal.ShaderCApi` | Public nested class holding the 46 `[LibraryImport]` declarations. | **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `ShaderC.PInvoke`) |
| `ShaderC.Callbacks` | `Brutal.ShaderCApi` | Default `#include` resolver and result-release pair. | **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `ShaderC.Callbacks`) |
| `Compiler` | `Brutal.ShaderCApi` | Disposable compiler handle with the four compile and assemble methods. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler`) |
| `CompileOptions` | `Brutal.ShaderCApi` | Disposable options handle. Generated setters cover language, target, optimisation, limits, HLSL mapping, and include callbacks. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions`) |
| `CompilationResult` | `Brutal.ShaderCApi` | Disposable result handle: status, byte length, warning and error counts, byte pointer, error message. | **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult`) |
| `CompilerExtensions` | `Brutal.ShaderCApi` | Throwing helpers over `Compiler` and `CompilationResult`: `Compile`, `Preprocess`, `CompileFile`, `Assemble`, `ThrowIfFailed`. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions`) |
| `ShaderKind` | `Brutal.ShaderCApi` | Shader stage, including GLSL aliases and ray-tracing, mesh, and task stages. | **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `ShaderKind`) |
| `CompilationStatus` | `Brutal.ShaderCApi` | Native result status. It maps one-to-one onto the exception types. | **Verified** (`Brutal.ShaderC/Generated/Enumerations.gen.cs`, `CompilationStatus`, `Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`) |
| `ShaderException` and subclasses | `Brutal.ShaderCApi` | Base exception and eight status-specific subclasses. | **Verified** (`Brutal.ShaderC/Utilities/ShaderException.cs`) |
| `IncludeResolveFn`, `IncludeResultReleaseFn`, `IncludeResult` | `Brutal.ShaderCApi` | Include callback function-pointer wrappers and the native include result the resolver fills. | **Verified** (`Brutal.ShaderC/Types/Delegates.cs`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `IncludeResult`) |

## Lifecycle

1. Access any member of `ShaderC`. The type initializer loads the native library from the assembly directory and installs the resolver. **Verified** (`Brutal.ShaderC/ShaderC.cs`, `ShaderC` static constructor).
2. Call `ShaderC.CreateCompiler()` for a `Compiler` handle. **Verified** (`Brutal.ShaderC/ShaderC.cs`, `CreateCompiler`, `samples/Docs/DocsShaderC.cs` calls `IsNull()` and continues).
3. Call `ShaderC.CreateCompilerOptions()` when non-default behaviour is needed. The sample sets the target environment to Vulkan 1.2, sets `OptimizationLevel.Performance`, and installs the include resolver. **Verified** (`Brutal.ShaderC/ShaderC.cs`, `CreateCompilerOptions`, `samples/Docs/DocsShaderC.cs`).
4. Compile through a `CompilerExtensions` method. Source can be a UTF-8 span, a managed string, or a file path. The stage comes from a `ShaderKind` value or `ShaderC.InferShaderKind`. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile`, `CompilerExtensions.CompileFile`, `Brutal.ShaderC/ShaderKindInference.cs`, `ShaderC.InferShaderKind`).
5. Read the result: `GetCompilationStatus()`, `GetLength()`, `GetNumWarnings()`, `GetNumErrors()`, `GetBytes()`, `GetErrorMessage()`. On success the caller owns the result and must dispose it. **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult`, `Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile` remarks, `samples/Docs/DocsShaderC.cs` reads 452 bytes and status `Success`).
6. On failure the helper disposes the intermediate result and throws the exception for that status. No native handle survives the throw. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailedOrDispose`).
7. Dispose the result, the options handle, and the compiler. The sample disposes each options handle as soon as the compile that uses it returns, keeps each result alive until its bytes are read, and keeps one compiler alive for every compile. **Verified** (`Brutal.ShaderC/Generated/Structs.gen.cs`, `Dispose`, `samples/Docs/DocsShaderC.cs`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Core` | `ByteSize64` carries source lengths and result lengths. `Bool8` carries boolean option values. `INullable.IsNull()` reaches the handle structs through `[InteropHandle]`. | **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `shaderc_compile_into_spv`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions.SetAutoBindUniforms`, `Brutal.Interop/IInteropHandle.cs`, `IInteropHandle`, `Brutal.Core/Interfaces/INullable.cs`, `INullable`) |
| Uses `Brutal.Interop` | `[LibraryImport]` supplies every native declaration. `InteropStringMarshaller` decodes the result error message. `[InteropHandle]` marks the three handle structs. | **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `shaderc_result_get_error_message`, `Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler`, `CompileOptions`, `CompilationResult`, `Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`) |
| Uses `Brutal.Memory` | The default include resolver allocates the `IncludeResult` and both buffers with `Mem.AllocZeroed` and `Mem.Alloc`, and `Release` frees them with `Mem.Free`. | **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Resolve`, `Callbacks.Release`) |
| Uses `Brutal.Strings` | `RefString8` carries file and entry-point names. `Utf8.GetNullTerminatedSpan`, `Utf8.GetBytes`, and `Utf8.Path.Combine` implement the include resolver. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `Compile` span overload, `Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.ResolveInternal`) |
| Used by sample code | `samples/Demo/DemoVulkan.cs` creates one compiler and one options handle at startup, compiles its GLSL with `CompilerExtensions.Compile`, and passes the bytes to a Vulkan shader module. No library under `Brutal.*/` references `Brutal.ShaderCApi`. | **Verified** (`samples/Demo/DemoVulkan.cs`, `CompileShader`, `grep` over `Brutal.*/` for `ShaderCApi`) |

The [core](../concepts/core.md), [interop](../concepts/interop.md), [memory](../concepts/memory.md), and [strings](../concepts/strings.md) pages exist.

## Constraints and gotchas

- A missing native library makes the first `ShaderC` access throw `TypeInitializationException` wrapping `DllNotFoundException`. The sample copies `Brutal.ShaderC.dll` and `Brutal.Interop.dll` into a directory without `shaderc_shared.dll`, loads that copy in a fresh `AssemblyLoadContext` inside a child process, runs the type initializer, and catches the failure: `Missing native: PROBE PASS: TypeInitializationException wrapping DllNotFoundException: Unable to load DLL 'shaderc_shared' or one of its dependencies: The specified module could not be found. (0x8007007E)`. The child process is required because the loader also searches the host's native probe paths: the same fresh-context load inside the sample process resolved the sample's own `shaderc_shared.dll` and did not throw. **Verified** (`Brutal.ShaderC/ShaderC.cs`, `ShaderC` static constructor, `samples/Docs/DocsShaderC.cs`).
- `Compiler` and `CompileOptions` handles are not thread-safe. Create one compiler per thread for concurrent compiles and do not mutate one options instance from several threads. **Unverified** (`Brutal.ShaderC/ShaderC.cs`, `CreateCompiler`, `CreateCompilerOptions` remarks).
- Each handle must be disposed exactly once. A second dispose, or disposing two copies of one struct, passes an invalid handle to native code. **Unverified** (`Brutal.ShaderC/ShaderC.cs`, `ShaderC` remarks, `CreateCompiler` remarks).
- `Compile`, `Preprocess`, `CompileFile`, and `Assemble` throw the typed exception and dispose the failed result. `ThrowIfFailed` alone throws without disposing. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.ThrowIfFailed`, `CompilerExtensions.ThrowIfFailedOrDispose`).
- A successful result keeps ownership with the caller. The SPIR-V bytes are readable through `CompilationResult.GetBytes()` until that result is disposed, and the pointer and contents are unaffected by later compiles. The sample reads 452 bytes, runs another compile, and re-reads the same pointer with identical bytes (`GetBytes valid until Dispose: status=Success bytes=452 samePointer=True sameBytes=True magic=0x07230203`). Reading after `Dispose` is a native use-after-free and is not exercised. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile` remarks, `samples/Docs/DocsShaderC.cs`).
- Default `CompileOptions` installs no include resolver, so a source with `#include` fails to compile. **Verified** (`samples/Docs/DocsShaderC.cs` prints `CompileFile without include callbacks: ShaderCompilationException: ...:3: error: '#include' : #error unexpected include directive for header name: common.glsl`).
- `CompileOptions.SetDefaultIncludeCallbacks()` replaces any previously installed callbacks. The resolver reads each requested file relative to the directory of the requesting source, so the source name must be a real file path. **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `SetDefaultIncludeCallbacks`, `Brutal.ShaderC/Utilities/Callbacks.cs`, `ResolveInternal`, `samples/Docs/DocsShaderC.cs` compiles `shader.frag` with `#include "common.glsl"`).
- Include failures do not throw into managed code. The resolver converts an exception into an include result whose `Content` holds the message, and shaderc reports it as a compile error. **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `Callbacks.Resolve` catch block, `samples/Docs/DocsShaderC.cs` prints the `#include` error from `ShaderCompilationException`).
- The resolver accepts include depth up to 200 and rejects depth 201 as a cycle instead of recursing further. A root shader plus 200 nested includes compiles (`Include depth 200: status=Success bytes=636`); one more level fails through `ShaderCompilationException` with `Include depth 201 exceeded the maximum of 200; possible #include cycle.` **Verified** (`Brutal.ShaderC/Utilities/Callbacks.cs`, `MaxIncludeDepth`, `samples/Docs/DocsShaderC.cs`).
- `GetSpvVersion` returns a word with the major version in bits 23-16, the minor in bits 15-8, and zeros in bits 7-0. The source comment says the minor sits in the low 16 bits. The sample reads `0x00010600` and derives 1.6 from bits 15-8, so the comment is wrong about the minor position. **Verified** (`Brutal.ShaderC/ShaderC.cs`, `GetSpvVersion` comment, `samples/Docs/DocsShaderC.cs` prints `GetSpvVersion: major=1 minor=6 packed=0x00010600 revision=1`).
- `TryInferShaderKind` returns `false` for an unknown extension and writes `default`, which is `ShaderKind.VertexShader`. Branch on the return value, not on the out parameter. **Verified** (`Brutal.ShaderC/ShaderKindInference.cs`, `TryInferShaderKind`, `samples/Docs/DocsShaderC.cs` prints `TryInferShaderKind("shader.txt"): False kind=GlslVertexShader`).
- Inference recognises 14 extensions, case-insensitively. `InferShaderKind` throws `ArgumentException` for anything else. **Verified** (`Brutal.ShaderC/ShaderKindInference.cs`, the switch arms, `InferShaderKind`, `samples/Docs/DocsShaderC.cs`). The API page lists the extension-to-stage mapping.
- The span-based `Compile`, `Preprocess`, and `Assemble` overloads take `RefString8` for the input file and entry point. A `RefString8` describes a NUL-terminated byte sequence, so a raw UTF-8 literal needs an explicit terminator such as `"shader.frag\0"u8`. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.Compile`, `Brutal.Strings/String8/RefString8.cs`, `RefString8` constructor, `samples/Docs/DocsShaderC.cs`).
- `CompileFile` reads the whole file with `File.ReadAllBytes` and uses the path as the input file name, which is what anchors relative includes. **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions.CompileFile`).
- `CompileOptions` is a handle, not a value configuration object. The native options object is released only by `Dispose`, and shaderc holds a raw pointer to it for the duration of the compile call, so the handle must stay undisposed until the call returns. The sample disposes it immediately afterwards and still reads the result (`Options disposed after compile: status=Success bytes=336 magic=0x07230203`; the same source compiles to 452 bytes with default options, so the settings were consumed during the call). Disposing before the call returns would leave a dangling pointer; because the handle is a plain struct with no finalizer, letting it fall out of scope does not release it. **Verified** (`Brutal.ShaderC/Types/CompileOptions.cs`, `SetDefaultIncludeCallbacks` remarks, `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompileOptions.Dispose`, `samples/Docs/DocsShaderC.cs`).
- `ShaderC.PInvoke` is public even though it is the generated raw layer. Nothing prevents direct calls that skip the throwing helpers and the null checks. **Verified** (`Brutal.ShaderC/Generated/ShaderC.gen.cs`, `PInvoke`).

## Minimal example

```csharp
var fragmentSource = """
    #version 450
    layout(location = 0) out vec4 color;

    void main()
    {
        color = vec4(0.25, 0.5, 0.75, 1.0);
    }
    """u8;

using var compiler = ShaderC.CreateCompiler();
if (compiler.IsNull())
    throw new InvalidOperationException("CreateCompiler returned a null handle.");

using var result = compiler.Compile(
    fragmentSource,                    // ReadOnlySpan<byte> of UTF-8
    ShaderKind.FragmentShader,
    new RefString8("shader.frag\0"u8),
    new RefString8("main\0"u8),
    default
);

unsafe
{
    var length = (int)result.GetLength();
    var spirv = new ReadOnlySpan<byte>(result.GetBytes(), length);
    if (length == 0 || BinaryPrimitives.ReadUInt32LittleEndian(spirv) != 0x07230203)
        throw new InvalidOperationException("Not a SPIR-V module.");
}
```

The full sample also preprocesses a source with a macro, compiles a file through the disk include resolver, assembles a text module, asserts that a broken shader throws `ShaderCompilationException`, and checks the depth boundary, the options lifetime, and byte stability: [`samples/Docs/DocsShaderC.cs`](../../samples/Docs/DocsShaderC.cs). It ran with `dotnet run samples/Docs/DocsShaderC.cs`. **Verified** (exit code 0, against package `2026.10.3`).

## Related pages

- [core](../concepts/core.md)
- [interop](../concepts/interop.md)
- [memory](../concepts/memory.md)
- [strings](../concepts/strings.md)
- [shaderc API](../api/shaderc.md)
- [shaderc type index](../api/shaderc.index.md)
- [shaderc enum members](../api/shaderc.enums.md)

## Inferences

None.
