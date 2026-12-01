# Slang shader compilation

**Subsystem:** `slang`
**Libraries:** `Brutal.Slang` (`Brutal.SlangApi`)
**Sample:** [`samples/Docs/DocsSlang.cs`](../../samples/Docs/DocsSlang.cs) pinned to `Ahwoo.Brutal.Slang@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Slang@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Slang@2026.10.3`: 149 public types against 129 in the checkout index. The 20 extra are compiler-generated nested members of `[InteropHandle]` structs: 17 `*.Handle` structs and three fixed-buffer types (`GlobalSessionDesc.<Reserved>e__FixedBuffer`, `TerminatedChars.<Chars>e__FixedBuffer`, `Uuid.<Data4>e__FixedBuffer`). Every type in the 129-row index also exists in the package.

The checkout has no project files, so this page documents the source in `Brutal.Slang/`. **Verified** (`find` at the repository root: no `.sln`, `.csproj`, or `Directory.*` files). `samples/Docs/DocsSlang.cs` pins `Ahwoo.Brutal.Slang@2026.10.3` with `Ahwoo.Brutal.Core@2026.10.4`, `Ahwoo.Brutal.Interop@2026.10.2`, and `Ahwoo.Brutal.Strings@2026.10.2`. Behavior confirmed by running the sample is verified against those packages, not against this checkout.

`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Slang --version 2026.10.3 --assembly Brutal.Slang --library Brutal.Slang` reports 129 checkout types, 149 package types, no type missing from the package, and 20 types missing from the checkout index. **Verified** (`docs/tools/compare_types.py` run output).

## Purpose

`Brutal.Slang` binds the native Slang shader compiler. The generated layer declares 277 native entry points with `[LibraryImport("slang")]` and wraps the COM-facing subset as `[GeneratedComInterface]` proxies. **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `Slang.PInvoke`, 277 `[LibraryImport]` declarations; `Brutal.Slang/Generated/Interfaces.gen.cs`, the 23 interfaces).

Two call styles share the same native library:

- The COM interface style: `IGlobalSession`, `ISession`, `IComponentType`, `IModule`, `ISlangBlob`, and related interfaces, with extension-method helpers that throw `SlangException` or return `Result`. **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `Brutal.Slang/Generated/InterfacesExt.gen.cs`).
- The deprecated flat-C style: `sp*` functions such as `spCreateSession`, `spCompile`, and the reflection getters, reachable through `Slang.PInvoke` and through the static `Slang` wrappers. **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `Slang.PInvoke`, `Slang`; `Brutal.Slang/Generated/Structs.gen.cs`, `ICompileRequest`, 57 public methods).

A hand-written layer adds session and blob creation, proxy lifetime management, UTF-8 overloads, COM-pointer bridging for the `sp*` flow, `Result`, and `SlangException`. **Verified** (`Brutal.Slang/Slang.cs`, `Slang.CreateGlobalSession`, `Slang.CreateBlob`, `Slang.Release`, `Slang.GetComInstance`; `Brutal.Slang/Result.cs`, `Result`; `Brutal.Slang/SlangException.cs`, `SlangException`; `Brutal.Slang/ISessionExtensions.cs`, `Brutal.Slang/ICompileRequestExtensions.cs`).

The native binaries ship in `Ahwoo.BRUTAL.Slang.Native@2026.10.3`, a dependency of the managed package. The restored layout carries `slang`, `slang-compiler`, `slang-glslang`, and `slang-glsl-module` for win-x64, linux-x64, and osx-arm64. **Verified** (restored package layout `ahwoo.brutal.slang.native/2026.10.3/runtimes/<rid>/native/`; `~/.nuget/packages/ahwoo.brutal.slang/2026.10.3/ahwoo.brutal.slang.nuspec`, dependency entry). The bundled notice describes eight distinct native libraries across 26 files. **Unverified** (`Brutal.Slang/LICENSES/BRUTAL-SLANG-THIRD-PARTY-NOTICES.txt`, opening section).

The sample creates a global session, creates a session with a SPIR-V target, loads a compute shader from a string, finds `main`, composes and links it, reads its SPIR-V, asks the reflection layout for its thread-group size, round-trips a blob, and compiles a broken shader through the deprecated compile-request API to observe a failure. It also releases the same proxy twice, omits each `StructureSize` field in turn, and probes the `GetDynamicObjectRTTIBytes` buffer boundary. The original compile path built and ran with `dotnet build samples/Docs/DocsSlang.cs` and `dotnet run samples/Docs/DocsSlang.cs`. **Verified** (exit code 0, printed `GetBuildTag: 2026.7`, `GetEntryPointCode: bytes=168 magic=0x07230203 diagnostics=<none>`, `GetLayout/GetComputeThreadGroupSize: entryPoints=1 numthreads=(4, 1, 1)`, `Compile failure: result=0x80004005 IsFailure=True diagnostics=error[E20002]: syntax error`). Results quoted from the run are verified against the pinned package, not against this checkout. The added checks are deterministic assertions in [`samples/Docs/DocsSlang.cs`](../../samples/Docs/DocsSlang.cs): `VerifyRepeatedRelease`, `VerifyOmittedStructureSize`, and `VerifyRttiBuffer`.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Slang` | `Brutal.SlangApi` | Static entry point: global session creation, blob creation, disassembly, proxy release, COM pointer access, 115 reflection wrappers, and replay helpers. Hosts `PInvoke`. | **Verified** (`Brutal.Slang/Slang.cs`, `Slang`; `Brutal.Slang/Generated/Slang.gen.cs`, `Slang`) |
| `Slang.PInvoke` | `Brutal.SlangApi` | Public nested class holding the 277 `[LibraryImport("slang")]` declarations. Its static constructor loads the native library and the Windows companions. | **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `Slang.PInvoke`; `Brutal.Slang/Slang.cs`, `PInvoke` static constructor) |
| `IGlobalSession` | `Brutal.SlangApi` | Global state: creates sessions and compile requests, selects downstream compilers, loads and saves core and built-in modules, parses command lines. 29 methods. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IGlobalSession`) |
| `ISession` | `Brutal.SlangApi` | Per-configuration compiler session: loads modules, creates composite components, builds type layouts, creates compile requests, exposes type-conformance helpers. 21 methods. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISession`) |
| `IComponentType` | `Brutal.SlangApi` | Linked or unlinked component: layout, target and entry-point code, specialization, linking, metadata. 14 methods. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IComponentType`) |
| `IModule` | `Brutal.SlangApi` | `IComponentType` that also owns translation-unit state: entry points, serialization, names, dependencies, disassembly. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IModule`) |
| `IEntryPoint` | `Brutal.SlangApi` | `IComponentType` that exposes function reflection. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IEntryPoint`) |
| `ICompileRequest` | `Brutal.SlangApi` | Deprecated `sp*` compile flow as a `readonly struct` with `Dispose`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ICompileRequest`) |
| `ISlangBlob` | `Brutal.SlangApi` | Raw buffer pair: `GetBufferPointer` and `GetBufferSize`. `AsSpan` is hand-written. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangBlob`; `Brutal.Slang/ISlangBlobExtensions.cs`, `AsSpan`) |
| `Result` | `Brutal.SlangApi` | Typed `int` return code. Negative is failure. Marshals as a plain `int`. | **Verified** (`Brutal.Slang/Result.cs`, `Result`, `ResultMarshaller`) |
| `SlangException` | `Brutal.SlangApi` | Exception carrying the failing `Result`. Three constructors. | **Verified** (`Brutal.Slang/SlangException.cs`, `SlangException`) |
| `SessionDesc`, `TargetDesc`, `GlobalSessionDesc` | `Brutal.SlangApi` | Native description structs. Each starts with a size field that the caller initializes. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `SessionDesc`, `TargetDesc`, `GlobalSessionDesc`; `samples/Docs/DocsSlang.cs` sets `sizeof` sizes) |
| `SlangComWrappers` | `Brutal.SlangApi` | Internal `StrategyBasedComWrappers` that retries selected `QueryInterface` calls against derived interface IIDs. | **Verified** (`Brutal.Slang/SlangComWrappers.cs`, `SlangComWrappers`) |

## Lifecycle

1. Call a member of `Slang`. The `PInvoke` type initializer loads `slang` with `DllImportSearchPath.AssemblyDirectory`, preloads `slang-glslang` and `slang-glsl-module` on Windows, and installs a `DllImportResolver` for the name `slang`. **Verified** (`Brutal.Slang/Slang.cs`, `PInvoke` static constructor; `samples/Docs/DocsSlang.cs` printed `GetBuildTag: 2026.7`).
2. Create the global session with `Slang.CreateGlobalSession()`. The default `apiVersion` is `Constants.ApiVersion`, which is 0. The overload taking `GlobalSessionDesc` calls `slang_createGlobalSession2`, and `CreateGlobalSessionWithoutCoreModule` calls the matching export. **Verified** (`Brutal.Slang/Slang.cs`, `CreateGlobalSession`; `Brutal.Slang/Generated/Constants.gen.cs`, `Constants.ApiVersion`; `Brutal.Slang/Generated/Slang.gen.cs`, `slang_createGlobalSession2`, `slang_createGlobalSessionWithoutCoreModule`; `samples/Docs/DocsSlang.cs`).
3. Fill `TargetDesc` and `SessionDesc`, including `StructureSize`, then call `globalSession.CreateSession(ref desc)`. The throwing helper returns the session or throws `SlangException`. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IGlobalSessionExtensions.CreateSession`; `Brutal.Slang/Generated/Structs.gen.cs`, `SessionDesc`, `TargetDesc`; `samples/Docs/DocsSlang.cs` printed `CreateSession: True`).
4. Load a module with `session.LoadModuleFromSourceString(name, path, source, out diagnostics)`. The hand-written overload encodes all three strings as NUL-terminated UTF-8 and returns `null` on failure. **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `LoadModuleFromSourceString`; `samples/Docs/DocsSlang.cs` printed `LoadModuleFromSourceString: loaded=True diagnostics=<none>`).
5. Find an entry point with `module.FindEntryPointByName(namePtr)`. The argument is a raw `byte*` to NUL-terminated UTF-8. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IModuleExtensions.FindEntryPointByName`; `samples/Docs/DocsSlang.cs` fixes `"main\0"u8` and prints `FindEntryPointByName("main"): True`).
6. Compose the module and entry point with `session.CreateCompositeComponentType(components, out diagnostics)`, then `composite.Link(out diagnostics)`. The hand-written composite helper AddRefs each input for the call and releases the extra references afterwards. **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `CreateCompositeComponentType`; `Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentTypeExtensions.Link`; `samples/Docs/DocsSlang.cs`).
7. Fetch the produced code with `program.GetEntryPointCode(entryPointIndex, targetIndex, out diagnostics)`. The result is an `ISlangBlob`; `AsSpan()` exposes its bytes. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentTypeExtensions.GetEntryPointCode`; `Brutal.Slang/ISlangBlobExtensions.cs`, `AsSpan`; `samples/Docs/DocsSlang.cs` printed `GetEntryPointCode: bytes=168 magic=0x07230203 diagnostics=<none>`).
8. Read reflection data from `program.GetLayout(targetIndex, out diagnostics)` and the `Slang.PInvoke` reflection getters, or with the hand-written entry-point helper. **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `IComponentType.GetLayout`; `Brutal.Slang/EntryPointLayoutExtensions.cs`, `GetComputeThreadGroupSize`; `samples/Docs/DocsSlang.cs` printed `entryPoints=1 numthreads=(4, 1, 1)`).
9. Release every proxy with `Slang.Release`, children before parents. The sample releases the code blob and diagnostics, the program, the composite, the entry point, the module and its diagnostics, the session, then the global session. **Verified** (`Brutal.Slang/Slang.cs`, `Slang.Release`; `samples/Docs/DocsSlang.cs`; exit code 0 after the full release chain).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Core` | `ByteSize` carries sizes in `ISlangBlob`, `SessionDesc`, `TargetDesc`, and type-layout reflection. `Bool8` carries native booleans such as `SessionDesc.AllowGlslSyntax`, `GlobalSessionDesc.EnableGlsl`, and `TargetDesc.ForceGlslScalarBufferLayout`. `[InteropHandle]` marks the handle structs, and `IInteropHandle` requires `Pointer` and `IsNull()` through `INullable`. | **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ISlangBlob` marshalling, `SessionDesc`, `TargetDesc`, `GlobalSessionDesc`, `TypeLayoutReflection.GetSize`; `Brutal.Interop/IInteropHandle.cs`, `IInteropHandle`; `Brutal.Core/Interfaces/INullable.cs`, `INullable`) |
| Uses `Brutal.Interop` | `[GeneratedComInterface]` and `[Guid]` define every COM proxy. `[InteropHandle]` marks the handle structs. `[LibraryImport]` supplies every native declaration. `InteropStringMarshaller` decodes the `string`-returning `sp*` imports. | **Verified** (`Brutal.Slang/Generated/Interfaces.gen.cs`, `ISlangBlob`; `Brutal.Slang/Generated/Structs.gen.cs`, handle structs; `Brutal.Slang/Generated/Slang.gen.cs`, `spGetBuildTagString`; `Brutal.Interop/InteropHandleAttribute.cs`) |
| Uses `Brutal.Strings` | `RefString8` carries NUL-terminated UTF-8 paths, entry-point names, and source text in `[LibraryImport]` signatures and the compile-request methods. | **Verified** (`Brutal.Slang/Generated/Slang.gen.cs`, `slang_loadModuleFromSource`; `Brutal.Slang/Generated/Structs.gen.cs`, `ICompileRequest.AddTranslationUnitSourceString`; `Brutal.Strings/String8/RefString8.cs`, `RefString8`) |
| Native package | `Ahwoo.Brutal.Slang@2026.10.3` depends on `Ahwoo.BRUTAL.Slang.Native@2026.10.3`, which ships the native libraries for win-x64, linux-x64, and osx-arm64. | **Verified** (`~/.nuget/packages/ahwoo.brutal.slang/2026.10.3/ahwoo.brutal.slang.nuspec`; restored native package layout) |
| Related compiler binding | `Brutal.ShaderC` compiles GLSL and HLSL with shaderc and has the same `Result`-style layering. It shares no types with `Brutal.Slang`. | **Verified** (`Brutal.ShaderC/HighLevel.cs`, `CompilerExtensions`; `Brutal.Slang/Result.cs`, `Result`; `grep` for `Brutal.SlangApi` under `Brutal.ShaderC/` finds no match) |

The [core](../concepts/core.md), [interop](../concepts/interop.md), [strings](../concepts/strings.md), and [shaderc](../concepts/shaderc.md) pages exist.

## Constraints and gotchas

- A proxy returned by this binding is never finalized. `WrapBorrowedComInstance` calls `GC.SuppressFinalize`, so only `Slang.Release` frees the native object. **Verified** (`Brutal.Slang/Slang.cs`, `WrapBorrowedComInstance`).
- Release children before their owner and sessions before their global session. The sample releases the code blob and diagnostics, the program, the composite, the entry point, the module and its diagnostics, then the session, then the global session; it also uses the session for a compile request after the module chain is gone and creates a second session from the global session after the first session is released. **Verified** (`Brutal.Slang/Slang.cs`, `Slang` remarks; `samples/Docs/DocsSlang.cs`, `Run`, `TriggerCompileFailure`).
- `Slang.Release(null)` is a no-op. Any other non-`ComObject` argument throws `ArgumentException`. **Verified** (`Brutal.Slang/Slang.cs`, `Release`; `samples/Docs/DocsSlang.cs` printed `Slang.Release(null) is a no-op; Release(non-proxy) threw ArgumentException: True`).
- A repeated release is harmless, but the proxy must not be used afterwards. The sample takes an extra COM reference, calls `Slang.Release` twice on the same blob proxy, and then asserts that `Marshal.Release` on the extra reference returns `0`, so the second call did not decrement the native count again. **Verified** (`Brutal.Slang/Slang.cs`, `Release`; `samples/Docs/DocsSlang.cs`, `VerifyRepeatedRelease`).
- Do not race `Release` against a call that uses the same proxy. No member synchronizes. **Unverified** (`Brutal.Slang/Slang.cs`, `Slang` remarks).
- `GetBuildTag()` returned `2026.7` in the run. The source comment gives `"slang-2026.7"` as an example, which does not match. **Verified** (`samples/Docs/DocsSlang.cs` printed `GetBuildTag: 2026.7`; `Brutal.Slang/IGlobalSessionExtensions.cs`, `GetBuildTag` comment).
- The three description structs begin with a size field. `SessionDesc.StructureSize` and `TargetDesc.StructureSize` are `ByteSize`. `GlobalSessionDesc.StructureSize` is a `uint`. The sample sets the first two to `sizeof` before `CreateSession`. **Verified** for the declarations and the sample values (`Brutal.Slang/Generated/Structs.gen.cs`, the three struct declarations; `samples/Docs/DocsSlang.cs`). Leaving `SessionDesc.StructureSize` or `TargetDesc.StructureSize` at `0` is accepted by `CreateSession`, but the omitted fields are not applied: with `SessionDesc.StructureSize` omitted, module loading and linking succeed and `TryGetEntryPointCode` returns `0x80070057` (`E_INVALIDARG`); with only `TargetDesc.StructureSize` omitted, code generation returns `0x80004005` (`E_FAIL`). The sample asserts both results. **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `SessionDesc`, `TargetDesc`; `samples/Docs/DocsSlang.cs`, `VerifyOmittedStructureSize`).
- `SessionDesc` and `TargetDesc` carry raw pointers to native arrays (`Targets`, `SearchPaths`, `PreprocessorMacros`, `CompilerOptionEntries`). The sample keeps `target` alive across the `CreateSession` call. **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, the field types; `samples/Docs/DocsSlang.cs`).
- The generated throwing extension methods call `ThrowIfFailure()` and then return the out value. They do not check that value for null, so a native success with a null out pointer yields `null` despite a non-nullable return type. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `IComponentTypeExtensions.GetEntryPointCode`, `IModuleExtensions.FindEntryPointByName`).
- The hand-written `Slang.Unwrap` does both checks: it throws `SlangException` on a failing `Result` and on a success paired with a null session. **Verified** (`Brutal.Slang/Slang.cs`, `Unwrap`).
- The global aliases swap two reflection names. `EntryPointLayout` is `Brutal.SlangApi.EntryPointReflection`, while `ReflectionEntryPoint` is `Brutal.SlangApi.EntryPointLayout`. `Session` is `IGlobalSession`, not `ISession`. Read `Brutal.Slang/Generated/GlobalUsings.gen.cs` before using an alias. **Verified** (`Brutal.Slang/Generated/GlobalUsings.gen.cs`, the alias lines).
- Reflection name resolution is alias-based: `ProgramLayout` maps to `ShaderReflection`, `EntryPointLayout` maps to `EntryPointReflection`, and `Reflection` maps to `ProgramLayout`. The handle structs expose only the generated handle members, so reflection calls go through `Slang` or `Slang.PInvoke`. **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ShaderReflection`, `EntryPointReflection`, `EntryPointLayout`; `Brutal.Slang/Generated/GlobalUsings.gen.cs`).
- `EntryPointLayoutExtensions.GetComputeThreadGroupSize` reads three `ulong` values from the entry-point handle. The handle borrows from its program layout, so call it while the component that produced the layout is alive. **Verified** for the values (`samples/Docs/DocsSlang.cs` printed `numthreads=(4, 1, 1)`); the lifetime rule is **Unverified** (`Brutal.Slang/EntryPointLayoutExtensions.cs`, comment). The sample never reads the handle after its owner is released: that read faults natively, so a deterministic sample cannot exercise it. **Unverified** (the same comment).
- `ISlangBlobExtensions.AsSpan` casts the native size to `int` with `checked`. The span is valid until the blob is passed to `Slang.Release`. **Verified** (`Brutal.Slang/ISlangBlobExtensions.cs`, `AsSpan`; `samples/Docs/DocsSlang.cs`).
- `Slang.CreateBlob` copies the input into native storage and throws `SlangException` with `Result(-1)` if slang returns a null pointer. **Verified** (`Brutal.Slang/Slang.cs`, `CreateBlob`; `samples/Docs/DocsSlang.cs` printed `CreateBlob/AsSpan: "slang-blob"`).
- `ISessionExtensions.GetDynamicObjectRTTIBytes` writes Slang's RTTI header into the caller's buffer. A 16-byte buffer succeeds; a 15-byte buffer throws `SlangException` with `Result` `0x82000001` (`SLANG_E_BUFFER_TOO_SMALL`) and leaves the buffer untouched. The bundled native header says `bufferSizeInBytes` must be greater than 16, but the implementation accepts exactly 16. The sample checks both boundary cases and verifies that the bytes past 16 are not written. **Verified** (`Brutal.Slang/ISessionExtensions.cs`, `GetDynamicObjectRTTIBytes`; `samples/Docs/DocsSlang.cs`, `VerifyRttiBuffer`; the bundled `slang-compiler.dll` header comment on `getDynamicObjectRTTIBytes` for the greater-than-16 text).
- A failing `Result` is negative, so a native HRESULT such as `0x80004005` prints through `ToString` as an eight-digit hex value. `ThrowIfFailure` throws `SlangException` with that same `Result`. **Verified** (`Brutal.Slang/Result.cs`, `Result.IsFailure`, `Result.ToString`, `ThrowIfFailure`; `samples/Docs/DocsSlang.cs` printed `result=0x80004005`, `ThrowIfFailure: SlangException result=0x80004005 message="Slang call failed with result 0x80004005."`).
- Use `IGlobalSession.CheckCompileTargetSupport` to probe a target before compiling for it. `ISession.CreateCompileRequest` starts the deprecated compile-request flow. **Verified** (`Brutal.Slang/Generated/InterfacesExt.gen.cs`, `TryCheckCompileTargetSupport`, `CreateCompileRequest`).
- The deprecated compile request is a struct with `Dispose`, and `using` calls `spDestroyCompileRequest`. `Compile` returns `Result`; diagnostics come from `GetDiagnosticOutput`. **Verified** (`Brutal.Slang/Generated/Structs.gen.cs`, `ICompileRequest.Dispose`, `Compile`, `GetDiagnosticOutput`; `samples/Docs/DocsSlang.cs` printed `diagnostics=error[E20002]: syntax error`).
- `ProfileID` and `CapabilityID` each declare only `Unknown` in the generated enum. `FindProfile` and `FindCapability` still return these types. **Verified** (`Brutal.Slang/Generated/Enumerations.gen.cs`, `ProfileID`, `CapabilityID`).
- DXIL, DXBC, Metal library, and CUDA/PTX output need the matching toolchain. Host-callable, CPU, LLVM IR, and WGSL-to-SPIR-V targets are documented as unsupported by the package. **Unverified** (`~/.nuget/packages/ahwoo.brutal.slang/2026.10.3/README.md`).
- On Windows the type initializer preloads `slang-glslang` and `slang-glsl-module` from the assembly directory with `NativeLibrary.TryLoad`, and it ignores a failed load. **Verified** (`Brutal.Slang/Slang.cs`, `PInvoke` static constructor).
- `SlangComWrappers` retries `QueryInterface` for `IMetadata` and `ICompileResult` against derived interface IIDs when the public IID returns `E_NOINTERFACE`. The comment ties this to Slang 2026.7 objects. **Verified** for the retry code (`Brutal.Slang/SlangComWrappers.cs`, `DerivedInterfaceQueryStrategy.QueryInterface`); the upstream cause is **Unverified** (the same comment).

## Minimal example

```csharp
var target = new TargetDesc
{
    StructureSize = (ByteSize)sizeof(TargetDesc),
    Format = CompileTarget.Spirv,
};
var sessionDesc = new SessionDesc
{
    StructureSize = (ByteSize)sizeof(SessionDesc),
    Targets = &target,
    TargetCount = 1,
};

var session = globalSession.CreateSession(ref sessionDesc);
if (session is null)
    throw new InvalidOperationException("CreateSession returned null.");

var module = session.LoadModuleFromSourceString(
    "docsSlang",
    "docsSlang.slang",
    shaderSource,
    out var loadDiagnostics
);
if (module is null)
    throw new InvalidOperationException($"Slang did not load the module: {ReadDiagnostics(loadDiagnostics)}");

IEntryPoint? entryPoint;
fixed (byte* name = "main\0"u8)
    entryPoint = module.FindEntryPointByName(name);
if (entryPoint is null)
    throw new InvalidOperationException("FindEntryPointByName returned null.");

var composite = session.CreateCompositeComponentType(
    new IComponentType[] { module, entryPoint },
    out var compositeDiagnostics
);
if (composite is null)
    throw new InvalidOperationException("CreateCompositeComponentType returned null.");

var program = composite.Link(out var linkDiagnostics);
if (program is null)
    throw new InvalidOperationException("Link returned null.");

var code = program.GetEntryPointCode(0, 0, out var codeDiagnostics);
var bytes = code.AsSpan();
var magic = bytes.Length >= 4
    ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[..4])
    : 0u;
if (bytes.Length < 4 || magic != 0x07230203)
    throw new InvalidOperationException($"Expected SPIR-V magic 0x07230203, got 0x{magic:x8}.");
```

The full sample also releases every intermediate proxy and diagnostics blob, reads the compute thread-group size, round-trips a blob, and asserts the failed compile: [`samples/Docs/DocsSlang.cs`](../../samples/Docs/DocsSlang.cs). It built and ran with `dotnet build samples/Docs/DocsSlang.cs` and `dotnet run samples/Docs/DocsSlang.cs`. **Verified** (exit code 0, against package `2026.10.3`).

## Related pages

- [core](../concepts/core.md)
- [interop](../concepts/interop.md)
- [strings](../concepts/strings.md)
- [shaderc](../concepts/shaderc.md)
- [Slang API](../api/slang.md)
- [Slang type index](../api/slang.index.md)
- [Slang enum members](../api/slang.enums.md)

## Inferences

None.
