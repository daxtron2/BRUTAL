# BRUTAL glossary

Canonical names used across these pages. Each entry cites the source that defines it.

| Term | Definition | Tag | Citation |
| --- | --- | --- | --- |
| BRUTAL Framework | The software in this repository, arranged as 48 top-level `Brutal.*` library folders. | **Verified** | `ls -d Brutal.*/` returns 48 entries |
| library | One top-level `Brutal.*` folder in this checkout. | **Verified** | `Brutal.*/` directory layout |
| job | A class that implements `IJob` and does its work in `Run()`. | **Verified** | `Brutal.Concurrency/Jobs/IJob.cs`, `IJob` |
| `JobRunner` | One job queue plus one thread-pool work item. Runs its queue serially and holds state and metrics. | **Verified** | `Brutal.Concurrency/Jobs/JobRunner.cs`, `JobRunner` |
| `JobScheduler` | Owns a fixed set of `JobRunner` instances and places each job on the runner with the lowest accumulated cost estimate. | **Verified** | `Brutal.Concurrency/Jobs/JobScheduler.cs`, `JobScheduler.Queue`, `LeastBurdenedRunner` |
| tick time | Milliseconds a runner spends on one execution, from the start of `ExecuteJobs` to the stop of its timer. | **Verified** | `Brutal.Concurrency/Jobs/JobRunner.cs`, `SafeStartTimer`, `StopTimerAndUpdateMetrics` |
| abort | A request that a runner stop starting new jobs. A job already inside `Run()` is not interrupted. | **Verified** | `Brutal.Concurrency/Jobs/JobRunner.cs`, `RequestAbort`, `DoWork` |
| moving average window | Number of samples a `MovingAverage<TNumber>` averages over. `Sampler<TNumber>` uses 50. | **Verified** | `Brutal.Concurrency/Statistics/Sampler.cs`, `_movingAverage` |
| metrics cache | Scheduler-held copy of each runner's metrics. Updated only when that runner finishes with `Success`. | **Verified** | `Brutal.Concurrency/Jobs/JobScheduler.cs`, `OnRunnerFinished` |
| GLI | Native library named `gli`, bound through `LibraryImport`. | **Verified** | `Brutal.Gli/Gli.cs`, `Gli.PInvoke` |
| `Gli.Texture` | Disposable handle for one native GLI texture instance. Reports shape and metadata, hands out data pointers, and saves containers. | **Verified** | `Brutal.Gli/Gli.cs`, `Gli.Texture` |
| texture target | `Gli.Target` value selecting 1D, 2D, 3D, rect, cube, or an array form. | **Verified** | `Brutal.Gli/Types/Target.cs`, `Gli.Target` |
| texel format | `Gli.Format` value selecting an uncompressed, depth/stencil, or compressed block format. | **Verified** | `Brutal.Gli/Types/Format.cs`, `Gli.Format` |
| swizzle | Per-channel source selection for texture creation, expressed as `Gli.Swizzle` inside `Gli.Swizzles`. | **Verified** | `Brutal.Gli/Types/Swizzle.cs`, `Gli.Swizzle`, `Gli.Swizzles` |
| identity swizzle | `Gli.Swizzles.Identity`, which selects Red, Green, Blue, and Alpha. `default(Gli.Swizzles)` selects Red for all four channels. | **Verified** | `Brutal.Gli/Types/Swizzle.cs`, `Swizzles.Identity`, `samples/Docs/DocsGli.cs` run output |
| block | Unit reported by `Gli.Texture.BlockSize` in bytes and `BlockExtent` in texels. For RGBA8 the sample reports 4 bytes and 1x1 texels. | **Verified** | `Brutal.Gli/Gli.cs`, `Texture.BlockSize`, `Texture.BlockExtent`, `samples/Docs/DocsGli.cs` run output |
| null handle | A `Gli.Texture` whose native handle is zero, reported by `IsNull()`. A failed file or memory load produces one. | **Verified** | `Brutal.Gli/Gli.cs`, `Texture.IsNull`, `samples/Docs/DocsGli.cs` run output |
| `INullable` | Interface with `bool IsNull()`, implemented by types that can represent a missing value. | **Verified** | `Brutal.Core/Interfaces/INullable.cs`, `INullable` |
| `Mem` | Static class that forwards allocation, zeroed allocation, copy, fill, clear, realloc and free to `NativeMemory`, with typed `ByteSize`, `ElementCount` and `Ptr<T>` overloads. | **Verified** | `Brutal.Memory/Mem.cs`, `Mem` |
| `PtrOwner<T>` | Class holding one `Ptr<T>` that frees the block in `Dispose()` and in its finalizer. `Swap`, `Release` and `Reset` move ownership. | **Verified** | `Brutal.Memory/PtrOwner.cs`, `PtrOwner<TValueType>`, `Dispose`, `~PtrOwner` |
| `ISize` | Read-only `int Size` contract for a sized object. | **Verified** | `Brutal.Memory/Partition/IPartitioner.cs`, `ISize` |
| `ISize2D` | Read-only `int Width` and `int Height` contract. It does not inherit `ISize`. | **Verified** | `Brutal.Memory/Partition/IPartitioner.cs`, `ISize2D` |
| `NativeList` | Untyped list in unmanaged memory whose `Size` and `Capacity` are byte counts. | **Verified** | `Brutal.Collections/NativeList/NativeList.cs`, `NativeList.Size`, `NativeList.Capacity` |
| `NativeStrideList` | List with a fixed element stride. `Count` and `Capacity` are stride counts. | **Verified** | `Brutal.Collections/NativeList/NativeStrideList.cs`, `NativeStrideList.Count` |
| `NativeList<T>` | Typed list in unmanaged memory whose `Count` and `Capacity` are element counts. | **Verified** | `Brutal.Collections/NativeList/NativeListOfT.cs`, `NativeList<TValueType>` |
| stride | Element size in bytes, `ByteSize.Of<T>()` for a typed list. | **Verified** | `Brutal.Collections/NativeList/NativeListOfT.cs`, `NativeList<TValueType>.Stride` |
| `NativeStrideSpan` | `ref struct` view over a pointer, an element count and a stride. `AsSpan<T>` requires `sizeof(T)` to equal the stride, or `T` to be `byte`. | **Verified** | `Brutal.Collections/Span/NativeStrideSpan.cs`, `NativeStrideSpan.AsSpan<T>` |
| `ScratchSpan<T>` | Buffer of an exact requested length, backed by the caller's stack buffer when it fits and by `ArrayPool<T>.Shared` otherwise. | **Verified** | `Brutal.Collections/Span/ScratchSpan.cs`, `ScratchSpan<T>` constructor |
| free-list index pool | Allocator that hands out integer indices and recycles freed ones last-in first-out. | **Verified** | `Brutal.Collections/FreeList.cs`, `FreeListIndexPool.TryAdd`, `Remove` |
| `Name<T>` | Identifier held as a pooled `string`. Equality is reference equality on that string. | **Verified** | `Brutal.Collections/Name/Name.cs`, `Name<T>.Equals` |
| `Namespace<T>` | Pool of identifiers for one type parameter, with a `Shared` instance and lock-protected lookup. | **Verified** | `Brutal.Collections/Name/Namespace.cs`, `Namespace<T>`, `Shared`, `_lock` |
| `String8` | Owned string stored as a null-terminated byte array. `ToString16` decodes it, and `String8(String16View)` creates one from UTF-16 text. | **Verified** | `Brutal.Strings/String8/String8.cs`, `String8`, `Chars`, `ToString16` |
| `RefString8` | Borrowed null-terminated byte sequence stored as one `ref Char8`. The marshaller target for native strings. | **Verified** | `Brutal.Strings/String8/RefString8.cs`, `RefString8`, `RefString8Marshaller.cs` |
| `RefString8Array` | One allocation holding null-terminated strings, an `int` offset table, and space for a `Char8**` pointer table. | **Verified** | `Brutal.Strings/RefString8Array.cs`, primary constructor, `CommitFixedRegion` |
| `StringBuilder<TChar>` | Growable builder whose buffer keeps one spare element for a null terminator. | **Verified** | `Brutal.Strings/StringBuilder/StringBuilder.cs`, constructor, `FreeSpan` |
| `ValueStringBuilder<TChar>` | Fixed-buffer builder over a borrowed span that never grows. | **Verified** | `Brutal.Strings/StringBuilder/ValueStringBuilder.cs`, constructor, `GetSpan` |
| scratch handle | `ScratchSpan<T>` returned by `Utf8.GetChars` and `Utf8.GetBytes`. Dispose it to return a rented array. | **Verified** | `Brutal.Strings/Unicode/Utf8.cs`, `GetChars`, `GetBytes`, `Brutal.Collections/Span/ScratchSpan.cs` |
| `Utf8.Path` | Nested static class in `Utf8` for path operations over UTF-8 bytes. Not a top-level type. | **Verified** | `Brutal.Strings/Utf8Path.cs`, `Utf8.Path` |
| `LogSystem` | Static entry point that builds an `ILoggerFactory` from an `ILoggingBuilder` and holds the global enable switch. | **Verified** | `Brutal.Logging/LogSystem.cs`, `LogSystem.Initialize`, `LogSystem.IsEnabled` |
| `LogCategory` | Named logging channel that owns one `ILogger` and exposes `Trace`, `Debug`, `Info`, `Warning`, `Error`, `Critical`, and `Log`. | **Verified** | `Brutal.Logging/LogCategory.cs`, `LogCategory` |
| `DefaultCategory.Log` | The category named `Default`. | **Verified** | `Brutal.Logging/DefaultCategory.cs`, `DefaultCategory.Log` |
| `LogString<TLevel>` | Compiler-generated interpolated-string handler that skips interpolation when the level is not enabled. | **Verified** | `Brutal.Logging/LogString.cs`, `LogString<TLevel>`, `samples/Docs/DocsLogging.cs` suppressed-interpolation checks |
| log level struct | One of `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical`, or `Dynamic`, each implementing `ILogLevel`. | **Verified** | `Brutal.Logging/LogString.cs`, the seven structs |
| `LogNotInitializedException` | Thrown when a log call passes the global and category switches while the category has no logger. | **Verified** | `Brutal.Logging/LogSystem.cs`, `LogNotInitializedException`, `Brutal.Logging/LogCategory.cs`, `Log` |
| `LString` | Localizable string with an id, a template, an active localized copy, and named replacement variables. | **Verified** | `Brutal.Localization/LString.cs`, `LString` |
| `LStringId` | Immutable, case-sensitive string key for an `LString`. | **Verified** | `Brutal.Localization/LStringId.cs`, `LStringId`, `samples/Docs/DocsLocalization.cs` run output |
| `LocalizedStrings` | Per-instance registry mapping `LStringId` to `LString`, with an optional translation provider. | **Verified** | `Brutal.Localization/LocalizedStrings.cs`, `LocalizedStrings` |
| `LStrings` | Static wrapper over one private shared `LocalizedStrings` instance. | **Verified** | `Brutal.Localization/LStrings.cs`, `Shared` |
| replacement variable | Named placeholder in an `LString` template, matched by the configured `Regex` and validated by name and count when localized. | **Verified** | `Brutal.Localization/LString.cs`, `BuildReplacements`, `GetTemplateStringReplacementIndex` |
| fixed buffer writer | `IFixedBufferWriter<T>` implementation, such as `RingBufferWriter<T>`, that supplies spans and advances a write position. | **Verified** | `Brutal.Localization/Buffers/IFixedBufferWriter.cs`, `IFixedBufferWriter<T>` |
| ResX | Text resource XML handled by `Brutal.Localization.ResX`, for strings only. | **Verified** | `Brutal.Localization/Resources/ResXReader.cs`, `ResXWriter.cs`, `ResXFile.cs` |
| meshoptimizer | Native C library named `meshoptimizer`, bound through `[LibraryImport]`. | **Verified** | `Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `MeshOptimizer` |
| vertex remap | Table mapping each old vertex index to its new index. | **Verified** | `Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`, `GenerateVertexRemap`, `samples/Docs/DocsMeshOptimizer.cs` prints `table [0, 1, 2, 0]` |
| meshlet | Cluster with a header containing vertex and triangle offsets and counts, and micro index buffers into the source mesh. | **Unverified** | `Brutal.MeshOptimizer/Generated/Structs/MeshOptMeshlet.cs`, field comments, `BuildMeshlets` summary |
| ACMR | Average cache miss ratio: transformed vertices per triangle. | **Unverified** | `Brutal.MeshOptimizer/Generated/Structs/MeshOptVertexCacheStatistics.cs`, `Acmr` comment |
| ATVR | Transformed vertices per vertex, best case 1.0. | **Unverified** | `Brutal.MeshOptimizer/Generated/Structs/MeshOptVertexCacheStatistics.cs`, `Atvr` comment |
| interop handle | A partial struct marked `[InteropHandle]` that wraps a native handle value and implements `IInteropHandle<THandle,TSelf>`. | **Verified** | `Brutal.Interop/IInteropHandle.cs`, `IInteropHandle<THandle,TSelf>`, `samples/Docs/DocsInterop.cs`, `ProcessHandle` |
| `[InteropHandle]` | Attribute that marks a partial struct for the `InteropHandleGenerator` source generator. | **Verified** | `Brutal.Interop/InteropHandleAttribute.cs`, `InteropHandleAttribute`, `samples/Docs/DocsInterop.cs` |
| handle marshaller | `InteropHandleMarshaller<T,THandle>`, which converts a handle struct to and from its native handle value. | **Verified** | `Brutal.Interop/InteropHandleMarshaller.cs`, `InteropHandleMarshaller<T,THandle>` |
| `InteropStringMarshaller` | UTF-8 marshaller for managed-to-unmanaged input and output strings. A null native pointer becomes `string.Empty`. | **Verified** | `Brutal.Interop/InteropStringMarshaller.cs`, `InteropStringMarshaller`, `samples/Docs/DocsInterop.cs` run output |
| `InteropNullableStringMarshaller` | UTF-8 marshaller that reuses the input path of `InteropStringMarshaller` and preserves a null native pointer as `null`. | **Verified** | `Brutal.Interop/InteropNullableStringMarshaller.cs`, `InteropNullableStringMarshaller`, `samples/Docs/DocsInterop.cs` run output |
| `ByteSize` | Platform-sized byte count stored in `nuint`, with binary unit constants and type-size helpers. | **Verified** | `Brutal.Core/Types/ByteSize.cs`, `ByteSize` |
| `ElementCount` | `int` element count, the companion to `ByteSize` for strides. | **Verified** | `Brutal.Core/Types/ElementCount.cs`, `ElementCount` |
| `Ptr<T>` | Typed non-owning pointer wrapper whose `Offset` takes an element count. It has no equality operators. | **Verified** | `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<TValueType>`, `Offset` |
| `Ptr` | Untyped pointer wrapper whose `Offset` takes a byte count. | **Verified** | `Brutal.Core/Pointers/Ptr.cs`, `Ptr.Offset(ByteSize)` |
| `PtrPtr<T>` | Pointer-to-pointer wrapper, used for output parameters and pointer arrays. | **Verified** | `Brutal.Core/Pointers/PtrPtrOfT.cs`, `PtrPtr<TValueType>` |
| `Bool8`, `Bool32` | Booleans stored as one byte or four bytes for C ABI parity, converting implicitly to and from `bool`. | **Verified** | `Brutal.Core/Types/Bool8.cs`, `Brutal.Core/Types/Bool32.cs` |
| `BitMask<T>` | Bit set over an unsigned integer, addressed by bit index. | **Verified** | `Brutal.Core/Enums/BitMask.cs`, `BitMask<T>` |
| `EnumMask<T>` | Bit set over a non-`[Flags]` enum with one bit per enum value. It rejects `[Flags]` enums. | **Verified** | `Brutal.Core/Enums/EnumMask.cs`, `EnumMask<T>`, static constructor |
| `[Fixed]` | Attribute marking a member whose address is guaranteed not to move. | **Verified** | `Brutal.Core/Attributes.cs`, `FixedAttribute` |
| `[FixedWhen]` | Attribute that behaves like `[Fixed]` when the referenced type is itself fixed. | **Unverified** | `Brutal.Core/Attributes.cs`, `FixedWhenAttribute` doc comment |
| enum mask | A `[Flags]`-style value where each flag is one bit. `EnumExtensions` and `EnumOperators` operate on these. | **Verified** | `Brutal.Core/Enums/EnumExtensions.cs`, `Brutal.Core/Enums/EnumArithmetic.gen.cs` |
| `ISpanLike` | Contract for a block that exposes `Ptr`, `Length`, `Stride`, `IsEmpty` and `AsSpan<T>()`. | **Verified** | `Brutal.Core/Interfaces/ISpanLike.cs`, `ISpanLike` |
| vector family | One element type across widths 2, 3, and 4, for example the `float` family. The documentation unit for the repeated generated vector surface. | **Verified** | `Brutal.Numerics/Vector/float3/float3.gen.cs`, `float3`, `Brutal.Numerics/Vector/float2/`, `float3/`, and `float4/` listings |
| component tuple | A fixed-width run of identically typed components, described by `IComponentTuple`. A matrix and a rect are tuples too. | **Verified** | `Brutal.Numerics/Vector/IVector.cs`, `IComponentTuple` |
| mask | The boolean vector a relational operator returns. `float3 < float3` returns `bool3`, reduced with `All` and `Any`. | **Verified** | `Brutal.Numerics/Vector/float3/float3.numerics.gen.cs`, `operator <`, `Brutal.Numerics/Vector/bool3/bool3.math.gen.cs`, `All`, `Any` |
| pack mode | The policy argument that selects a conversion, for example `Pack.Float.Normalize`. The default is `Truncate`. | **Verified** | `Brutal.Numerics/Packing/PackUtils.cs`, `Pack.Float`, `Unpack.Float`, `Brutal.Numerics/Vector/byte3/byte3.pack.gen.cs`, the default argument |
| row-vector product | `vector * matrix`, the form that applies the W-row translation. `float3.Transform` uses it. | **Verified** | `Brutal.Numerics/Matrix/IMatrix.cs`, the `operator *(TSelf, TVector4)` remark, `samples/Docs/DocsNumerics.cs` printed both products |
| stub matrix | One of the fourteen dimension pairs that only store rows, from `float2x2` to `double4x3` minus the four complete matrices. | **Verified** | `Brutal.Numerics/Matrix/Unsupported.float.cs`, `Brutal.Numerics/Matrix/Unsupported.double.cs` |
| `System.Numerics.BitOperationsEx` | Extension helpers for bit operations, declared outside the `Brutal.*` namespaces. | **Verified** | `Brutal.Core/Extensions/BitOperationsEx.cs`, `BitOperationsEx` |
| `System.Text.Unicode.Utf8Ex` | UTF-8 formatting extensions for primitive values, declared outside the `Brutal.*` namespaces. | **Verified** | `Brutal.Core/Extensions/Utf8Ex.cs`, `Utf8Ex` |
| GLFW | Native window, context, input, and monitor library bound by `Brutal.Glfw`. | **Verified** | `Brutal.Glfw/LICENSES/BRUTAL-GLFW-THIRD-PARTY-NOTICES.txt`, version 3.5.1 |
| window hint | Value set before window creation by `Glfw.WindowHint` and retained until changed or termination. | **Verified** | `Brutal.Glfw/Generated/Libraries/Glfw.Window.gen.cs`, `WindowHint` remark |
| callback bridge | Managed delegate held in a `GCHandle` that converts a native GLFW callback into a C# event. | **Verified** | `Brutal.Glfw/Manual/Libraries/Glfw.Window.cs`, `_callbackHandles` |
| `ExceptionAggregator` | Collector for exceptions thrown by GLFW callback handlers, rethrown by `Glfw.PollEvents`. | **Verified** | `Brutal.Glfw/Glfw.cs`, `ExceptionAggregator` |
| GLAD | Native OpenGL loader used by `Brutal.OpenGl` to fill the function table. | **Verified** | `Brutal.OpenGl/Glad.cs`, `Glad.Initialize` |
| handle record | `readonly record struct` over a GL `uint` name, such as `GlBuffer`, `GlTexture`, or `GlShader`. | **Verified** | `Brutal.OpenGl/Types/GlBuffer.cs`, `GlBuffer` |
| program uniform | `glProgramUniform*` call that names its target program and needs no `Use` first. | **Verified** | `Brutal.OpenGl/Types/GlProgram.cs`, `GlProgram.Uniform` |
| image struct | One of `StbImage8`, `StbImage16`, or `StbImageF`: a value type holding a native pixel pointer, width, height, and channel count, freed by `Dispose`. | **Verified** | `Brutal.Stb/StbImage8.cs`, `StbImage8` |
| `desiredChannels` | Decode argument from 0 to 4. Zero keeps the source count, a non-zero value fixes the output count. | **Verified** | `Brutal.Stb/Stb.cs`, `Load`, `ValidateDesiredChannels`, `samples/Docs/DocsStb.cs` |
| KTX2 texture | Texture whose header is reported by `KtxTexture2Handle` and whose creation and compression entry points live on `KtxTexture2`. | **Verified** | `Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `KtxTexture2Handle` |
| `KtxNativeBuffer` | Owner of a native buffer returned by `WriteToMemory` or `WriteKtx2ToMemory`; `Dispose` frees it with the matching native function. | **Verified** | `Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Dispose` |
| shaderc | Native shader compiler library bound by `Brutal.ShaderC` through `[LibraryImport("shaderc")]`. | **Verified** | `Brutal.ShaderC/Generated/ShaderC.gen.cs`, `ShaderC.PInvoke` |
| `Compiler` | Disposable shaderc handle with compile and assemble calls. | **Verified** | `Brutal.ShaderC/Generated/Structs.gen.cs`, `Compiler` |
| `CompilationResult` | Disposable shaderc result handle carrying status, warnings, errors, bytes, and message. | **Verified** | `Brutal.ShaderC/Generated/Structs.gen.cs`, `CompilationResult` |
| format descriptor | Bit size, byte size, block extent, and flags of a texture format. | **Verified** | `Brutal.Texture.Abstractions/Format/FormatDescriptor.cs`, `FormatDescriptor` |
| staging region | One copy from texture data into a staging buffer, with source offset, destination offset, size, and row pitch. | **Verified** | `Brutal.Texture.Abstractions/Upload/StagingRegion.cs`, `StagingRegion` |
| upload region | One staging-buffer copy into a mip level and layer range of a destination image. | **Verified** | `Brutal.Texture.Abstractions/Upload/UploadRegion.cs`, `UploadRegion` |
| `GenericTexture` | Owned-memory `ITexture` created from `CreateInfo`; memory is zeroed and freed by `Destroy`. | **Verified** | `Brutal.Texture.Abstractions/ITextureImplementations/GenericTexture.cs`, `GenericTexture` |
| `ITexture` | Texture contract: payload span, per-image span, extent, format, layer/level/face counts, dimension count, row pitch. | **Verified** | `Brutal.Texture/ITexture.cs`, `ITexture` |
| `TextureFormat` | 250-value enum numbered as Vulkan `VkFormat` and cast directly to the KTX `VkFormat`. | **Verified** | `Brutal.Texture/TextureFormat.cs`, `TextureFormat` |
| texture dispatch | Extension-first backend choice in `TextureLoader` and `TextureWriter`: KTX, then Stb, then GLI. | **Verified** | `Brutal.Texture/TextureLoader.cs`, `LoadFromFile` |
| `ScopedTexture` | `ref struct` wrapper whose `Dispose` unloads through `TextureLoader.Unload`. | **Verified** | `Brutal.Texture/ScopedTexture.cs`, `Dispose` |
| Slang | Native shader language and compiler bound by `Brutal.Slang` through `[LibraryImport("slang")]`. | **Verified** | `Brutal.Slang/Generated/Slang.gen.cs`, `Slang.PInvoke` |
| global session | `IGlobalSession`, the process-wide entry point that creates sessions and compile requests. | **Verified** | `Brutal.Slang/Generated/Interfaces.gen.cs`, `IGlobalSession` |
| Slang `Result` | Typed return code: negative values fail, non-negative values succeed. | **Verified** | `Brutal.Slang/Result.cs`, `Result` |
| `ProcGenMesh` | Readonly struct grouping four output lists (positions, indices, normals, UVs). It owns no memory. | **Verified** | `Brutal.Render.Mesh/ProcGenMesh.cs`, `ProcGenMesh` |
| `ProcGenMeshLibrary` | Static generator surface for primitives, index writers, tangents, and world-coordinate edits. | **Verified** | `Brutal.Render.Mesh/ProcGenMesh.Primitives.cs`, `ProcGenMeshLibrary` |
| `Mesh<TKey>` | Dictionary of vertex channels plus one optional index buffer, disposable as a unit. | **Verified** | `Brutal.Render.Mesh/Mesh.cs`, `Mesh<TKey>` |
| ALC | The device and context half of OpenAL, bound on `Alc`. | **Verified** | `Brutal.OpenAl/Manual/Alc.cs`, `Alc` |
| EFX | OpenAL effects extension, adding effects, filters, and auxiliary effect slots. | **Verified** | `Brutal.OpenAl/Manual/Efx.cs`, `Efx` |
| `RakPeerInstance` | Disposable handle to one native RakNet peer. | **Verified** | `Brutal.RakNet/Generated/Handles/RakPeerInstance.gen.cs`, `RakPeerInstance` |
| `SocketDescriptor` | Startup socket definition: port, 32-byte UTF-8 host buffer, address family, blocking flag. | **Verified** | `Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs`, `SocketDescriptor` |
| `SystemAddress` | IPv4 address, network-order port, and system index. | **Verified** | `Brutal.RakNet/Manual/APIPartials/SystemAddress.cs`, `SystemAddress` |
| `B2World` | Record struct handle for one Box2D world. Creates bodies and joints, steps, and owns its bodies. | **Verified** | `Brutal.Box2D/Structs.gen.cs`, `B2World` |
| `B2Body` | Record struct handle for one rigid body. | **Verified** | `Brutal.Box2D/Structs.gen.cs`, `B2Body` |
| `B2Joint` | Class handle for one joint, base of the eight concrete joint classes. | **Verified** | `Brutal.Box2D/B2Joint.cs`, `B2Joint` |
| `Result` | FMOD result code enum in `Brutal.FmodApi`. `Ok` is zero and the enum has 82 members. | **Verified** | `Brutal.Fmod/FmodCoreApi/Generated/Enums/Result.gen.cs`, `Result` |
| result assertion pair | `TryX` returns `Result`; `X` calls `TryX(...).Check()` and returns the output or `void`. | **Verified** | `Brutal.Fmod/FmodCoreApi/Generated/Libraries/Fmod.FmodSystem.gen.cs`, `TryInit`, `Init` |
| `FmodResultException` | Exception thrown by `ResultExtensions.Check()` for any non-`Ok` code. The message is `"{Result}: {description}"`. | **Verified** | `Brutal.Fmod/FmodCoreApi/Manual/ResultExtensions.cs`, `FmodResultException` |
| `FmodSystem` | Handle to the FMOD Core system. Owns initialization, output format, sound creation, playback, and update. | **Verified** | `Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs`, `FmodSystem` |
| `FmodStudioSystem` | Handle to the FMOD Studio system. Owns Studio initialization, banks, events, and update. | **Verified** | `Brutal.Fmod/FmodStudioApi/Generated/Handles.gen.cs`, `FmodStudioSystem` |
| `Sdl.Init` | Partial class holding hand-written `Initialize` and `Quit`, plus generated subsystem initialization members. | **Verified** | `Brutal.Sdl/Manual/Libraries/Sdl.Init.cs`, `Initialize`, `Quit` |
| `SdlInitFlags` | `[Flags]` `uint` enum of eight subsystem bits, with no timer member and no zero member. | **Verified** | `Brutal.Sdl/Generated/Enums/SdlInitFlags.gen.cs` |
| SDL handle struct | One of nine `readonly [InteropHandle]` structs whose `Dispose` calls one native destructor. A copy still holds the destroyed value. | **Verified** | `Brutal.Sdl/Generated/Sdl.Handles.gen.cs`, `SdlWindow.Dispose` |
| `SdlEvent` | 128-byte explicit-layout union of every SDL event struct, selected by `type`. | **Verified** | `Brutal.Sdl/Generated/Sdl.Structs.gen.cs`, `SdlEvent` |
| `SdlCallbackException` | Wrapper for an exception thrown inside an SDL callback, rethrown by the next event pump. | **Verified** | `Brutal.Sdl/Sdl.cs`, `SdlCallbackException` |
| definition struct | `B2*Def` struct initialized from native defaults through `Default` or a parameterless constructor. | **Verified** | `Brutal.Box2D/Structs.cs`, `Default` fields |
| RenderDoc in-app API | Native `RENDERDOC_GetAPI` export returning a struct of 27 C function pointers used to trigger captures and set options. | **Verified** | `Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `TryLoadApi` |
| controller state | `RenderDoc.State`, derived from `ApiLoaded` and `IsAvailable`: `NotLoaded`, `LoadFail`, or `LoadSuccess`. | **Verified** | `Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `RenderDoc.State` |
| load attempt | First call to `LoadApi`. It sets `ApiLoaded` permanently, so a failed attempt cannot be retried in the process. | **Verified** | `Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `LoadApi` |
| command-line load gate | `new RenderDoc.InitOptions(args)` loads only when an argument equals `--RenderDoc` ignoring case. | **Verified** | `Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `InitOptions(string[])` |
| capture path template | UTF-8 path pattern RenderDoc uses to name capture files, read and written through `CaptureFilePathTemplate`. | **Verified** | `Brutal.RenderDoc/Generated/RenderDoc.gen.cs`, `CaptureFilePathTemplate` |
| packed API version | `ApiVersion` comparison key `Major * 10000 + Minor * 100 + Patch`; it collides across minor and patch while `==` stays field-based. | **Verified** | `Brutal.RenderDoc/Manual/RenderDoc.manual.cs`, `ApiVersion._packed` |
| fullscreen context | A `NotCursesHandle`: a terminal-wide context that owns planes, input, and rendering. | **Verified** | `Brutal.NotCurses/NotCursesHandle.cs`, `Init` |
| direct context | An `NcDirectHandle`: inline output that does not take over the terminal. | **Unverified** | `Brutal.NotCurses/NcDirectHandle.cs`, class remark |
| plane | An `NcPlaneHandle`: a rectangular cell grid with its own cursor, colors, and z-order. | **Verified** | `Brutal.NotCurses/Generated/Handles/NcPlaneHandle.gen.cs` |
| visual | An `NcVisualHandle`: a pixel buffer that can be blitted or rendered as cells or pixels. | **Verified** | `Brutal.NotCurses/NcVisualHandle.cs`, `FromRgba` |
| channel | A packed `ulong` cell attribute holding a background and foreground 32-bit color channel. | **Verified** | `Brutal.NotCurses/Generated/Structs/NcCell.gen.cs`, `Channels` |
| native file dialog | An operating-system dialog that returns a path, shown by `NativeFileDialog.OpenDialog`. | **Verified** | `Brutal.NativeFileDialog/NativeFileDialog.cs`, `OpenDialog` |
| filter item | A display name plus an nfd filter spec, `FilterItem.Name` and `FilterItem.Spec`. | **Verified** | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs`, `FilterItem` |
| dialog info | Argument struct for one dialog kind: filters, default path, default name, parent window. | **Verified** | `Brutal.NativeFileDialog/NativeFileDialogTypes.cs` |
| Result | Tri-state dialog outcome: `Error` 0, `Okay` 1, `Cancel` 2. | **Verified** | `Brutal.NativeFileDialog/NativeFileDialog.cs`, `Result` |
| nfd interface version | The `nuint` version 1 passed as the first argument of every dialog entry point. | **Verified** | `Brutal.NativeFileDialog/NativeFileDialog.cs`, `Native.INTERFACE_VERSION` |
| crash tail | Ring of the most recent log lines held in a memory-mapped file, so the text survives a crash that kills the host before flush. | **Verified** | `Brutal.Monitor.Common/CrashTail.cs`, `CrashTailRing.Write` |
| run stem | File-name identity of one run, `<name>.<yyMMdd-HHmmss>.<pid>`, shared by its log, ring, dump and archive names. | **Verified** | `Brutal.Monitor.Common/MonitorFileNames.cs`, `Stem` |
| CrashTailSnapshot | Static reader that converts a crash-tail ring into text and returns the recovered line count, `NoTail` or `SnapshotFailed`. | **Verified** | `Brutal.Monitor.Common/CrashTail.cs`, `TryWrite` |
| archive name | `<name>.<yyMMdd>.<index>`, parsed by `MonitorFileNames.TryParseArchive` and used for rotated logs. | **Verified** | `Brutal.Monitor.Common/MonitorFileNames.cs`, `TryParseArchive` |
| glTF | JSON asset format for 3D scenes, version 2.0 in this library. | **Verified** | `Brutal.Gltf/GltfApi/GltfUtility.cs`, `GLTFVERSION2` |
| GLB | Binary container holding a JSON chunk and an optional BIN chunk. | **Verified** | `Brutal.Gltf/GltfApi/GltfUtility.cs`, `GLBHEADER` |
| BIN chunk | GLB chunk holding the buffer whose URI is null. | **Verified** | `Brutal.Gltf/GltfApi/GltfUtility.cs`, `CHUNKBIN` |
| accessor | Typed view over a buffer view: component type, element type, count and byte offset. | **Verified** | `Brutal.Gltf/GeneratedSchema/Accessor.gen.cs` |
| element size | One accessor element in bytes: component size times component count. | **Verified** | `Brutal.Gltf/GltfApi/Accessor.cs`, `ElementSize` |
| buffer view | Window into a buffer with byte offset, byte length, optional stride and target. | **Verified** | `Brutal.Gltf/GeneratedSchema/BufferView.gen.cs` |
| GltfLoader | Caching, file-backed glTF loader that owns decoded `ITexture` instances. | **Verified** | `Brutal.Gltf/GltfApi/GltfLoader.cs` |
| coordinate rewrite | In-place flip, swap, or scale of node transforms, mesh data, skin matrices and animation tracks. | **Verified** | `Brutal.Gltf/GltfApi/GltfLoader.Transform.cs` |
| `SdlImage` | Static root of the SDL_image binding. Holds the import name, log category, native resolver, and generated P/Invoke surface. | **Verified** | `Brutal.Sdl.Image/SdlImage.cs`, `SdlImage` |
| SDL_image animation handle | `readonly [InteropHandle]` struct over an opaque `IMG_AnimationDecoder` or `IMG_AnimationEncoder` pointer. | **Verified** | `Brutal.Sdl.Image/Generated/SdlImage.Handles.gen.cs`, `ImgAnimationDecoder` |
| `ImgAnimation` | Decoded animation: width, height, frame count, frame surfaces, and delays. | **Verified** | `Brutal.Sdl.Image/Generated/SdlImage.Structs.gen.cs`, `ImgAnimation` |
| image format probe | One of the `Is*` functions that tests whether an `SDL_IOStream` holds a format. | **Verified** | `Brutal.Sdl.Image/Generated/SdlImage.PInvoke.gen.cs`, `IsBMP` |
| `SdlTtf` | Static root for SDL_ttf. Holds the import name, trace category, native resolver, and generated surface. | **Verified** | `Brutal.Sdl.Ttf/SdlTtf.cs`, `SdlTtf` |
| `TtfFont` | `[InteropHandle]` wrapper over one `TTF_Font` pointer with instance helpers and `Dispose`. | **Verified** | `Brutal.Sdl.Ttf/Generated/SdlTtf.Handles.gen.cs`, `TtfFont` |
| `TtfText` | Native text object holding UTF-8 bytes, line count, reference count, and layout data. | **Verified** | `Brutal.Sdl.Ttf/Generated/SdlTtf.Structs.gen.cs`, `TtfText` |
| text engine | Surface, renderer, or GPU object that creates and draws `TtfText`. | **Verified** | `Brutal.Sdl.Ttf/Generated/Libraries/SdlTtf.Ergonomic.gen.cs`, `CreateSurfaceTextEngine` |
| mixer | `MixMixer` handle that owns tracks and groups and produces output. | **Verified** | `Brutal.Sdl.Mixer/Generated/Libraries/SdlMixer.Ergonomic.gen.cs`, `CreateMixer`, `Generate` |
| track | `MixTrack` handle carrying audio or a stream plus gain, loops, position, group, and tags. | **Verified** | `Brutal.Sdl.Mixer/Generated/SdlMixer.HandleMethods.gen.cs`, `MixTrack` |
| offline generation | Pulling mixer output with `Generate` from a mixer without an audio device. | **Verified** | `samples/Docs/DocsSdlMixer.cs`; `SdlMixer.cs`, `Generate` |
| `RenderDocWindow` | The single public type of `Brutal.RenderDoc.ImGui`; draws RenderDoc state and controls in an ImGui frame. | **Verified** | `Brutal.RenderDoc.ImGui/RenderDocWindow.cs`, `RenderDocWindow` |
| Vulkan loader | Native library that exports `vkGetInstanceProcAddr` and is loaded once by `Vulkan`'s static constructor. Windows uses `vulkan-1`; macOS and Linux use candidate lists. | **Verified** | `Brutal.Vulkan/ImportResolver.cs`, `LoadVulkanLibrary` |
| import resolver | `NativeLibrary.SetDllImportResolver` delegate that answers only the import name `vulkan` and returns the cached loader handle. | **Verified** | `Brutal.Vulkan/ImportResolver.cs`, `PInvokeDllName`, `NativeLibrary.SetDllImportResolver` |
| Vulkan function table | Per-handle struct of function pointers filled through `vkGetInstanceProcAddr` or `vkGetDeviceProcAddr` and stored beside the handle. | **Verified** | `Brutal.Vulkan/Generated/Handles/VkInstance.gen.cs`, `FunctionTable`; `Brutal.Vulkan/Generated/Handles/VkDevice.gen.cs`, `FunctionTable` |
| `VulkanHandleWrapper<THandleType, TFunctionTable>` | Public interface exposing a handle and a `ref` function table. Generated extension methods target it. | **Verified** | `Brutal.Vulkan/Manual/Classes/VulkanHandleWrapper.cs` |
| Vulkan instance | `Instance`, owning one `VkInstance`, its function table, and an eagerly enumerated `PhysicalDevices` array. | **Verified** | `Brutal.Vulkan/Manual/Classes/Instance.cs` |
| physical device | `PhysicalDevice`, reporting properties, extensions, queue families, and memory types for one GPU. | **Verified** | `Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs` |
| logical device | `Device`, owning one `VkDevice`, its function table, and its queue cache. | **Verified** | `Brutal.Vulkan/Manual/Classes/Device.cs` |
| Vulkan queue | `Queue`, one per family and index pair, serializing hand-written submissions behind a lock. | **Verified** | `Brutal.Vulkan/Manual/Classes/Queue.cs` |
| `VkAllocator` | Owner of a heap copy of `VkAllocationCallbacks`, convertible to a raw pointer. | **Verified** | `Brutal.Vulkan/Manual/Classes/VkAllocator.cs` |
| `VkResultError` | Exception carrying the failing `VkResult`; thrown by generated internal wrappers. | **Verified** | `Brutal.Vulkan/Manual/Classes/VkResultError.cs` |
| staging pool | `StagingPool`, a command pool plus size-bucketed host-visible staging buffers and fence recycling. | **Verified** | `Brutal.Vulkan.Abstractions/StagingPool.cs`, `StagingPool` |
| VMA allocator | `VmaAllocator`, a VMA-backed `IBufferAllocator` and `IImageAllocator`, destroyed through `DestroyVmaAllocator`. | **Verified** | `Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `VmaAllocator` |
| extension block | C# `extension<T>(T receiver)` member block. Exactly one exists in the large-library source: `VmaAllocatorEx`, with 71 public methods. | **Verified** | `Brutal.Vulkan.Vma/Generated/VmaAllocatorEx.gen.cs`; `docs/COMPARISON.md` |
| `Jolt` | Static root of the Jolt binding. Owns raw imports, allocator/type registration, error text, hashing, and collision helpers. | **Verified** | `Brutal.Jolt/Generated/Jolt.gen.cs`, `RegisterDefaultAllocator`, `RegisterTypes`, `GetLastError` |
| `PhysicsSystem` | Handle for one native Jolt simulation: initialize with filters, step, query, and destroy. | **Verified** | `Brutal.Jolt/Generated/Classes/PhysicsSystem.gen.cs`, `Create`, `Init`, `Update`, `Dispose` |
| `BodyInterface` | Handle for body operations by ID: create, add, remove, destroy, transforms, velocities, and constraint creation. | **Verified** | `Brutal.Jolt/Generated/Classes/BodyInterface.gen.cs`, `CreateBody`, `AddBody`, `RemoveBody`, `CreateConstraint` |
| `BodyAddBatch` | Owned batch of prepared body IDs. `Commit` adds them under one lock; `Dispose` frees the batch. | **Verified** | `Brutal.Jolt/Manual/BodyAddBatch.cs`, `Commit`, `Dispose` |
| `BodyState` | 64-byte snapshot of one body: position, rotation, velocities, user data, and validity/active flags. | **Verified** | `Brutal.Jolt/Manual/BodyState.cs`; `samples/Docs/DocsJolt.cs` printed `BodyState is 64 bytes` |
| `NativeArray<T>` | Owned contiguous native buffer copied for a call. Disposal frees it and leaves handed-out spans dangling. | **Verified** | `Brutal.Jolt/Manual/NativeArray.cs`, `AsSpan`, `Dispose` |
| `ImString` | UTF-8 `ref struct` for ImGui text, backed by one process-wide arena that is reset once per frame. | **Verified** | `Brutal.ImGui/ImString/ImString.cs`, `SharedStorage`; `samples/Docs/DocsImGui.cs` |
| `ImInputString` | Heap-allocated mutable UTF-8 buffer with a reserved null terminator, used as an `InputText` buffer. | **Verified** | `Brutal.ImGui/ImString/ImInputString.cs`, `Buffer`, `ValidateLength` |
| `ImVector<T>` | `IList<T>` over memory allocated through `ImGui.MemAlloc` and freed through `ImGui.MemFree`. | **Verified** | `Brutal.ImGui/Manual/ImVector.cs`, `EnsureCapacity`, `Clear` |
| headless frame | `NewFrame`/`Render` with no window or renderer, after setting `DisplaySize`, `DeltaTime`, and `ImGuiBackendFlags.RendererHasTextures`. | **Verified** | `samples/Docs/DocsImGui.cs` run output |
| dock type | Explicit-layout mirror of an ImGui internal structure that `imgui_internal.h` only forward declares. | **Verified** | `Brutal.ImGui/Manual/ImGuiCpp.cs`, `ImGuiDockRequest`, `ImGuiDockPreviewData`, `ImGuiDockNodeSettings` |
| `IPlatformBackend`, `IRendererBackend` | One-method `IDisposable` contracts, `NewFrame`, implemented by the GLFW and OpenGL/Vulkan backends. | **Verified** | `Brutal.ImGui.Backends/Interfaces/IPlatformBackend.cs`; `IRendererBackend.cs` |
| `TerminalActionAttribute` | Attribute that marks a method as a console command with a lowercased name and optional argument parser mode. | **Verified** | `Brutal.ImGui.Abstractions/ConsoleWindow/Terminal/TerminalCallbackAttribute.cs` |
| monitor host | The host-side `Monitor` that owns the logging provider, starts the dump subprocess, and forwards logger and collector options. | **Verified** | `Brutal.Monitor.Host/Monitor.cs`, `Monitor` |
| monitor log | The run's log file, `<name>.<yyMMdd-HHmmss>.<pid>.log`, written by the background writer. | **Verified** | `Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `Open` |
| log archive | A rotated log, `<name>.<yyMMdd>.<index>.log`, stored under `Archives`. | **Verified** | `Brutal.Monitor.Host/Logging/BackgroundLogWriter.cs`, `LogArchiver.Rotate` |
| crash log | The `<stem>.<timestamp>.crash.log` snapshot the subprocess writes beside a dump. | **Verified (package)** | `samples/Docs/DocsMonitorHost.cs` run output, packaged subprocess |
| dump subprocess | The package's `Brutal.Monitor.Subprocess` executable, controlled over redirected stdin and stdout. It ships for `win-x64`, `linux-x64`, and `osx-arm64`. | **Verified (package)** | package `runtimes/<rid>/native`, `Brutal.Monitor.Host/Monitor.cs`, `Start` |
