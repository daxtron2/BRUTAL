# BRUTAL documentation outline (Phase 0)

Status: Phase 2b core tier complete, awaiting review. Phase 3 has not started.

## Phase 1 amendments

| Change | Decision |
| --- | --- |
| Core/non-core split | Approved. "Non-core" means "not foundational", not low priority. |
| API page structure | Approved, with a separate generated index file per library. |
| `docs/LICENSE.md` | Approved. |
| Samples | `samples/Docs/` with `Docs<Subsystem>.cs`. Every sample pins an exact package version. |
| Pilots | Two. Pilot 1: `concurrency`. Pilot 2: `gli`. Gli is smaller and more self-contained than Stb: two top-level public types, one dependency (`Brutal.Numerics` for `int3`), and no string marshalling. Stb depends on `Brutal.Strings` for `Utf8` and exposes more entry points. |
| Type index | Generated libraries get `docs/api/<library>.index.md`, produced by `docs/tools/gen_type_index.py`. The API page links it once at the bottom. Skipped reasons live in the API page. Hand-written libraries may keep a short index inside the API page. |
| Sample version match | Record Verified, Unverified, or Unknown in `STATUS.md`. The repository has no version fields or changelog, so Unknown is expected. |

### Re-tags from Phase 0 review

| Claim | Old tag | New tag and evidence |
| --- | --- | --- |
| Each top-level `Brutal.*` folder is one library and one NuGet package. | Verified, README | Split. Folder is one library: **Verified** (`Brutal.*/` directory layout). Published as one NuGet package: **Unverified** (`README.md`, "What is in the box"). |
| Samples are .NET 10 file-based apps. | Verified, `samples/README.md` | **Verified** (`samples/Hello/HelloConcurrency.cs`, `#:package` directive, `dotnet run samples/Hello/HelloConcurrency.cs` completed). |
| Samples use published NuGet packages. | Verified, sample directive | **Verified** (`samples/Hello/HelloCore.cs`, `#:package Ahwoo.Brutal.Core@2026.10.4`, `dotnet run` restored and ran `HelloConcurrency`). |
| New sample folder and prefix follow the existing convention. | Verified, `samples/README.md` | **Verified** (directory listing of `samples/Hello/` and `samples/Demo/`). |
| Hand-written library code. | Verified, inspection | **Verified** (`Brutal.Core/Platform.cs`, `Platform`). |
| The `core` library's namespaces and types. | Verified, source tree | **Verified** (`Brutal.Core/Platform.cs`, `Platform`, `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<T>`, `Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`, `IAssociativeArithmeticOperators<,>`). |

Tags used below: **Verified** means confirmed by reading the cited source. **Unverified** means stated by a comment or README but not confirmed. **Inferred** means a conclusion from usage or composition, inferred claims appear only in section 9.

## 1. Repository model

Each top-level `Brutal.*` folder is one library in this checkout. **Verified** (`Brutal.*/` directory layout). Each folder is published as one NuGet package. **Unverified** (`README.md`, "What is in the box"). The repository has 48 such folders. **Verified** (`ls -d Brutal.*/`: 48 entries).

There are no `.sln`, `.csproj`, `Directory.Build.props`, or `Directory.Packages.props` files. **Verified** (`find` at repository root: no matches). `README.md` says "Project files, a solution and build scripts are coming." **Verified** (`README.md`, "Building from source"). The libraries cannot be built from this checkout. Samples reference NuGet packages, as existing samples do. **Verified** (`samples/Hello/HelloCore.cs`, `#:package Ahwoo.Brutal.Core@2026.10.4`, `dotnet run samples/Hello/HelloConcurrency.cs` restored and ran).

Samples reference NuGet packages and set file properties through `#:` directives. **Verified** (`samples/Hello/HelloCore.cs`, `#:package` and `#:property`, `dotnet run samples/Hello/HelloConcurrency.cs` restored and ran). `samples/Hello/HelloConcurrency.cs` is a .NET 10 file-based app. **Verified** (run with SDK `10.0.303`).

Source conventions:

| Convention | Meaning | Evidence |
| --- | --- | --- |
| `Generated/`, `Generated-Internal/`, `*.gen.cs` | Generated bindings. Repository ground truth, but generated from external definitions. Do not assume behavior from the folder name alone. | **Verified** (`Brutal.Vulkan/Generated/`, `Brutal.ImGui/Generated/`, `Brutal.Numerics/Vector/float3/float3.gen.cs`) |
| `Manual/` | Hand-written additions beside generated bindings. | **Verified** (`Brutal.Glfw/Manual/`, `Brutal.Vulkan/Manual/`) |
| Other `.cs` files | Hand-written library code. | **Verified** (`Brutal.Core/Platform.cs`, `Platform`) |

Namespaces do not always match folders. `Brutal.Core` defines types in `Brutal`, `Brutal.Attributes`, `Brutal.Enums`, `Brutal.Extensions`, `Brutal.Pointers`, `Brutal.Pointers.Extensions`, and `Brutal.Numerics`. **Verified** (`Brutal.Core/Attributes.cs`, `Brutal.Core/Platform.cs`, `Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs`). API pages will mirror namespaces and name the owning library.

## 2. License

`LICENSE.txt` is titled "BRUTAL License v1.0". **Verified** (`LICENSE.txt`). `README.md` describes it as "based on MIT with an added attribution requirement". **Verified** (`README.md`, "Licence"). `LICENSE.txt` itself does not name MIT. **Verified** (`LICENSE.txt`).

The distribution conditions are:

| Section | Requirement | Tag |
| --- | --- | --- |
| 2.1 | Include the copyright notice in the Credits screen or equivalent. | **Verified** (`LICENSE.txt`) |
| 2.2 | Display the Brutal logo before gameplay or the primary function, unless Ahwoo grants written permission or the product cannot display graphics. Show it unaltered except for scaling, legibly, and no less prominent than other parties' logos. | **Verified** (`LICENSE.txt`) |
| 2.3 | Distribute `NOTICE.txt` with the product. | **Verified** (`LICENSE.txt`) |
| 4.0 | Third-party components keep their own licenses in the package's `LICENSES/` directory. | **Verified** (`LICENSE.txt`, `Brutal.Vulkan/LICENSES/`) |

`NOTICE.txt` contains the copyright line, a statement that the product is built with BRUTAL under the BRUTAL License v1.0, and `www.ahwoo.com/brutal`. **Verified** (`NOTICE.txt`).

The docs will quote these terms and link `LICENSE.txt` and `NOTICE.txt`. They will not use the labels "open source" or "source-available".

## 3. Inventory

A subsystem is one concept page plus one or more API pages. "Public surface" below names namespace-level types that a reader needs to start. It is not an exhaustive list. Each API page will publish an exhaustive type index generated from source, including generated types, before that subsystem is marked done (section 5).

### 3.1 Core subsystems

| # | Subsystem | Libraries and namespaces | Public surface | Depends on |
| --- | --- | --- | --- | --- |
| 1 | `core` | `Brutal.Core`: `Brutal`, `Brutal.Attributes`, `Brutal.Enums`, `Brutal.Extensions`, `Brutal.Pointers`, `Brutal.Pointers.Extensions`, `Brutal.Numerics` (arithmetic interfaces only). **Verified** (`Brutal.Core/Platform.cs`, `Platform`, `Brutal.Core/Pointers/PtrOfT.cs`, `Ptr<T>`) | `Platform`, `Bool8`, `Bool32`, `ByteSize`, `ByteSize32`, `ByteSize64`, `ElementCount`, `Ptr<T>`, `PtrPtr<T>`, `BitMask<T>`, `EnumMask<T>`, enum operators and extensions, `INullable`, `ISpanLike`, `[Fixed]`, `[FixedWhen]`, arithmetic interfaces. **Verified** (`Brutal.Core/**`). | None. **Verified**: no `using Brutal.*`, and `ByteSize` uses `Brutal.Numerics.IAssociativeArithmeticOperators`, which `Brutal.Core/Numerics/IAssociativeArithmeticOperators.cs` defines inside this library. |
| 2 | `interop` | `Brutal.Interop`: `Brutal.Interop`. **Verified**. | `IInteropHandle<THandle,TSelf>`, `InteropHandleAttribute`, `InteropHandleMarshaller<T,THandle>`, `InteropStringMarshaller`, `InteropNullableStringMarshaller`. **Verified** (`Brutal.Interop/*.cs`). | `core`. **Verified**: `IInteropHandle<THandle,out TSelf> : INullable` (`Brutal.Interop/IInteropHandle.cs`, `Brutal.Core/Interfaces/INullable.cs`). |
| 3 | `numerics` | `Brutal.Numerics`, `Brutal.Maths`: `Brutal.Numerics`, `Brutal.Maths`. **Verified**. | Vector structs `bool2` through `ulong4`, matrices `float2x2` through `double4x4` plus `float3x2` and `double3x2`, `floatQuat`, `doubleQuat`, `floatPlane`, `doublePlane`, `floatRect`, `doubleRect`, `Color`, `Pack`/`Unpack`, `MatrixPack`/`VectorPack`/`QuaternionPack`, vector and matrix interfaces. `RandomExtensions`. **Verified** (`Brutal.Numerics/**`, `Brutal.Maths/RandomExtensions.cs`). | `Brutal.Numerics`: none. `Brutal.Maths`: `numerics`. **Verified**: `Brutal.Numerics/**` has no `using Brutal.*`, `Brutal.Maths` uses `Brutal.Numerics` (`Brutal.Maths/RandomExtensions.cs`). |
| 4 | `memory` | `Brutal.Memory`: `Brutal.Memory`. **Verified**. | `Mem`, `PtrOwner<T>`, `ISize`, `ISize2D`. **Verified** (`Brutal.Memory/Mem.cs`, `PtrOwner.cs`, `Partition/IPartitioner.cs`). | `core`. **Verified**: `PtrOwner<T> : IDisposable, INullable` and `using Brutal.Pointers` (`Brutal.Memory/PtrOwner.cs`). |
| 5 | `collections` | `Brutal.Collections`: `Brutal.Collections`, `Brutal.Collections.Experimental`. **Verified**. | `NativeList`, `NativeList<T>`, `NativeListEnumerator<T>`, `NativeStrideList`, `NativeStrideSpan`, `ScratchSpan<T>`, `FreeListIndexPool`, `IFreeListIndexPool`, `Name<T>`, `Namespace<T>`, `INativeList`. **Verified** (`Brutal.Collections/**`). | `core`, `memory`. **Verified**: `NativeList` uses `ByteSize`, `Ptr`, and `Mem` (`Brutal.Collections/NativeList/NativeList.cs`). |
| 6 | `strings` | `Brutal.Strings`: `Brutal.Strings`, `Brutal.Strings.Extensions`. **Verified**. | `String8`, `RefString8`, `RefString8Array`, `StringBuilder<TChar>`, `ValueStringBuilder<TChar>`, `StringBuilderPool<TChar>`, `Utf8` (including nested `Utf8.Path`), `Utf16`, `Utf<TChar>`, `Unicode`, `Utf16Formatter`, `CharSpanExtensions`, `SpanExtensions`, `IString`, `IString8`, `RefString8Marshaller`. **Verified** (`Brutal.Strings/**`). | `core`, `collections`. **Verified**: `RefString8Array` uses `ByteSize`/`ElementCount` (`Brutal.Strings/RefString8Array.cs`), `Utf8` uses `ScratchSpan<T>` (`Brutal.Strings/Unicode/Utf8.cs`). `Brutal.Strings/GlobalUsings.cs` imports `Brutal.Memory`, but no hand-written code references a `Brutal.Memory` symbol. **Verified** (grep for `Mem`, `PtrOwner`, `ISize` in `Brutal.Strings`). |
| 7 | `concurrency` | `Brutal.Concurrency`: `Brutal.Concurrency.Jobs`, `Brutal.Concurrency.Statistics`. **Verified**. | `IJob`, `JobScheduler`, `JobRunner`, `JobState`, `JobRunnerMetrics`, `ExecutionResult`, `MovingAverage<T>`, `Sampler<T>`. **Verified** (`Brutal.Concurrency/**`). | None. **Verified**: no `Brutal.*` references in the library (grep). |
| 8 | `logging` | `Brutal.Logging`: `Brutal.Logging`, `Brutal.Logging.Internal`. **Verified**. | `LogSystem`, `LogCategory`, `LogString<TLevel>`, `DefaultCategory`, `ILogLevel`, `Trace`, `Debug`, `Information`, `Warning`, `Error`, `Critical`, `Dynamic`, `LogException`, `LogNotInitializedException`. **Verified** (`Brutal.Logging/**`). | `strings`. **Verified**: `LogString` uses `StringBuilder<char>` and `StringBuilderPool<char>` (`Brutal.Logging/LogString.cs`). |
| 9 | `localization` | `Brutal.Localization`: `Brutal.Localization`, `Brutal.Localization.FixedBuffers`, `Brutal.Localization.ResX`. **Verified**. | `LString`, `LStringId`, `LStrings`, `LocalizedStrings`, `LStringsOptions`, `LStringGlobalOptions`, `DefaultOptions`, `ResXReader`, `ResXWriter`, `ResXData`, `IFixedBufferWriter<T>`, `RingBufferWriter<T>`, `LengthHint`. **Verified** (`Brutal.Localization/**`). | `core`, `logging`. **Verified**: `[Fixed]` (`Brutal.Localization/Buffers/RingBufferWriter.cs`), `DefaultCategory.Log.Debug` (`Brutal.Localization/LocalizedStrings.cs`). |

### 3.2 Non-core subsystems

| # | Subsystem | Libraries and namespaces | Public surface | Depends on |
| --- | --- | --- | --- | --- |
| 10 | `stb` | `Brutal.Stb`: `Brutal.StbApi`. **Verified**. | `Stb`, `StbImage8`, `StbImage16`, `StbImageF`. **Verified** (`Brutal.Stb/*.cs`). | `strings`. **Verified**: `Utf8.GetString` (`Brutal.Stb/Stb.cs:319`). |
| 11 | `gli` | `Brutal.Gli`: `Brutal.GliApi`. **Verified**. | `Gli`, `GliTargetExtensions`, nested `Format`, `Swizzle`, `Target`. **Verified** (`Brutal.Gli/**`). | `numerics`. **Verified**: `int3` (`Brutal.Gli/Gli.cs:68`). |
| 12 | `ktx` | `Brutal.Ktx`: `Brutal.KtxApi`, `Brutal.KtxApi.Abstractions`. **Verified**. | `KtxNativeBuffer`, `KtxTextureExtensions`, `GpuUploadUtils`, `KtxAstcParams`, `KtxBasisParams`, plus generated types under `Brutal.Ktx/Generated/`. **Verified** (`Brutal.Ktx/**`). | `core` (pointer extensions). **Verified**: `using Brutal.Pointers.Extensions` in `Brutal.Ktx/Abstractions/`, that namespace is defined in `Brutal.Core/Pointers/PointerExtensions.cs`. Numerics references are **Unverified**: only a namespace import was found, with no concrete `Brutal.Numerics` type in the files checked. |
| 13 | `texture-abstractions` | `Brutal.Texture.Abstractions`: `Brutal.TextureApi.Abstractions`. **Verified**. | `GenericTexture`, `FormatDescriptor`, `TextureFormatExtensions`, `TextureMemoryLayout`, `TextureImageMemoryLayout`, `ImageExtent`, `BlockCount3`, `StageUploadRegions`, `StagingRegion`, `UploadRegion`, `UploadRegions`. **Verified** (`Brutal.Texture.Abstractions/**`). | `core`, `memory`, `numerics`. **Verified**: `ByteSize` (`Format/FormatDescriptor.cs:55`), `Mem.AllocZeroed` (`ITextureImplementations/GenericTexture.cs:66`), `int2` (`ITextureImplementations/GenericTexture.cs:190`). |
| 14 | `texture` | `Brutal.Texture`: `Brutal.TextureApi`, `Brutal.TextureApi.Gli`, `Brutal.TextureApi.Ktx`, `Brutal.TextureApi.Stb`. **Verified**. | `TextureFormat`, `TextureDescriptor`, `TextureLoader`, `TextureWriter`, `TextureLoadSettings`, `ITexture`, `ITextureExtensions`, `ScopedTexture`, `TextureException`, `TexelCount3`, `DerivedTexturePropertiesExtensions`, plus `StbTexture*`, `GliTexture*`, and `KtxTexture*` types. **Verified** (`Brutal.Texture/**`). | `stb`, `gli`, `ktx`, `texture-abstractions`. **Verified**: `using Brutal.GliApi`, `using Brutal.KtxApi`, `using Brutal.StbApi`, and `ITexture` in `Brutal.Texture/**`, `Brutal.Texture/Gli/GliTexture.cs`, `Ktx/KtxTexture.cs`, `Stb/StbTexture.cs`. |
| 15 | `shaderc` | `Brutal.ShaderC`: `Brutal.ShaderCApi`. **Verified**. | `ShaderC`, `CompilerExtensions`, `CompileOptions`, `IncludeResolveFn`, `IncludeResultReleaseFn`, shader exception types. **Verified** (`Brutal.ShaderC/**`). | `core`, `strings` verified, `interop`, `memory` unverified. **Verified**: `ByteSize.Of<int>` (`Brutal.ShaderC/BespokeUtf8Encoder.cs:43`), `RefString8` (`Brutal.ShaderC/HighLevel.cs:108`). **Unverified**: `using Brutal.Interop` and `using Brutal.Memory` appear, but no concrete symbol was confirmed. |
| 16 | `slang` | `Brutal.Slang`: `Brutal.SlangApi`. **Verified**. | `Slang`, `ICompileRequestExtensions`, `IGlobalSessionExtensions`, `ISessionExtensions`, `ISlangBlobExtensions`, `EntryPointLayoutExtensions`, `Result`, `SlangException`, plus generated interfaces. **Verified** (`Brutal.Slang/**`). | `core`, `strings`. **Verified**: `Bool8` and `ByteSize` (`Brutal.Slang/Generated/GlobalUsings.gen.cs:53`, `Generated/Interfaces.gen.cs:37`), `using Brutal.Strings` in hand-written files. `interop` is **Unverified**: `using Brutal.Interop.` appears without a confirmed symbol. |
| 17 | `glfw` | `Brutal.Glfw`: `Brutal.GlfwApi` plus platform sub-namespaces. **Verified**. | `Glfw`, `GlfwWindow`, `GlfwCursor`, `GlfwMonitor`, `GlfwGammaRampView`, callback delegates, `ExceptionAggregator`, `CustomStringMarshaller`, plus generated enums and handles. **Verified** (`Brutal.Glfw/**`). | `numerics`, `logging`. **Verified**: `int2` and `double2` in callback signatures (`Brutal.Glfw/Manual/Libraries/Glfw.Input.cs`), `Log.Trace()` (`Brutal.Glfw/Generated/Glfw.PInvoke.gen.cs:17`). |
| 18 | `sdl` | `Brutal.Sdl`, `Brutal.Sdl.Image`, `Brutal.Sdl.Ttf`, `Brutal.Sdl.Mixer`: `Brutal.SdlApi`, `Brutal.SdlApi.Image`, `Brutal.SdlApi.Ttf`, `Brutal.SdlApi.Mixer`. **Verified**. | `Sdl`, `SdlException`, `SdlCallbackException`, `SdlGamepadBinding`, `SdlImage`, `SdlTtf`, `SdlMixer`, plus generated handles and functions. **Verified** (`Brutal.Sdl*/**`). | `interop`, `logging`. **Verified**: `[InteropHandle]` (`Brutal.Sdl/Generated/Sdl.Handles.gen.cs:13`), `Log` in generated P/Invoke. The add-on libraries reference `Brutal.SdlApi` (`Brutal.Sdl.Image/GlobalUsings.cs`, `Brutal.Sdl.Ttf/GlobalUsings.cs`, `Brutal.Sdl.Mixer/GlobalUsings.cs`). |
| 19 | `opengl` | `Brutal.OpenGl`: `Brutal.OpenGlApi`. **Verified**. | `OpenGl`, `Glad`, GL handle types, GL enums, plus generated functions and constants. **Verified** (`Brutal.OpenGl/**`). | `numerics`. **Verified**: `float4` and `float2` (`Brutal.OpenGl/OpenGl.cs:12,69`). |
| 20 | `vulkan` | `Brutal.Vulkan`, `Brutal.Vulkan.Abstractions`, `Brutal.Vulkan.Vma`: `Brutal.VulkanApi` plus platform sub-namespaces, `Brutal.VulkanApi.Abstractions`, `Brutal.VulkanApi.Vma`. **Verified**. | `Vulkan`, `Instance`, `PhysicalDevice`, `Device`, `Queue`, `CommandBuffer`, `VkAllocator`, `VkResultError`, `VulkanHandleWrapper`, handle wrappers and `VK` constants, `DeviceEx`, `BufferEx`, `ImageEx`, `ImageViewEx`, `DescriptorPoolEx`, `DescriptorSetLayoutEx`, `FrameResources`, allocators, partitioners, `MappedMemory`, `Presets`, `VertexInput`, `BlendState`, `DepthStencil`, `SyncObjects`, `StagingPool`, `IVmaAllocator`, `VmaAllocator`, `VmaAllocatorHandle`, `VmaDeviceExtensions`, plus generated types. **Verified** (`Brutal.Vulkan*/**`). | `core`, `logging`, `memory`, `numerics`, `strings`. **Verified**: `ByteSize64` (`Brutal.Vulkan/Generated/Extensions/VkDeviceExtensions.gen.cs:396`), `Log` (`Brutal.Vulkan/GlobalUsings.cs` and `Brutal.Vulkan/Manual/*`), `Mem`/`Ptr` (`Brutal.Vulkan.Abstractions/GlobalUsings.cs`), `String8` in generated signatures. `vulkan-abstractions` depends on `vulkan` **Verified**: `DeviceEx : Device` (`Brutal.Vulkan.Abstractions/Classes/DeviceEx.cs:6`). `vulkan-vma` depends on `vulkan` and `vulkan-abstractions` **Verified**: `using Brutal.VulkanApi.Abstractions` and `VkObjectType` (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`). |
| 21 | `imgui` | `Brutal.ImGui`, `Brutal.ImGui.Extensions`, `Brutal.ImGui.Backends`, `Brutal.ImGui.Abstractions`, `Brutal.ImGui.FreeType`, `Brutal.ImPlot`: `Brutal.ImGuiApi` and sub-namespaces, `Brutal.ImPlotApi`. **Verified**. | `ImGui` generated API, `ImString`, `ImInputString`, `ImVector<T>`, `ImDrawListExtensions`, `ImColor8`, `ImGuiTextFilter`, `ImGuiListClipper`, dock types, typedefs, `ImGuiEx`, `IPlatformBackend`, `IRendererBackend`, `GlfwBackend`, `OpenGlBackend`, `VulkanBackend`, `ConsoleWindow`, `TerminalInterface`, `TerminalActionAttribute`, `ImGuiUtils`, `ImPlot`, FreeType loader flag enums and functions. **Verified** (`Brutal.ImGui*/**`, `Brutal.ImPlot/**`). | `core`, `memory`, `numerics`, `strings`, `localization`, `imgui-backends` adds `glfw`, `opengl`, `vulkan`, `vulkan-abstractions`. **Verified**: `Ptr`/`Mem` (`Brutal.ImGui/GlobalUsings.cs`), `LString` conversion (`Brutal.ImGui/ImString/ImString.cs:49`), `using Brutal.GlfwApi`, `Brutal.OpenGlApi`, `Brutal.VulkanApi`, `Brutal.VulkanApi.Abstractions` (`Brutal.ImGui.Backends/**`). |
| 22 | `meshes` | `Brutal.Render.Mesh`, `Brutal.MeshOptimizer`, `Brutal.Gltf`: `Brutal.Render.Mesh`, `Brutal.MeshOptimizer`, `Brutal.GltfApi`. **Verified**. | `Mesh<TKey>`, `ProcGenMesh`, `ProcGenMeshLibrary`, `MeshExtensions`, mesh storage interfaces, MeshOptimizer generated functions and stats structs, `Accessor`, `GltfLoader`, `IGltfLoader`, `IGltfCachedLoader`, `GltfUtility`, `GltfExtensions`, and generated glTF schema types. **Verified** (`Brutal.Render.Mesh/**`, `Brutal.MeshOptimizer/**`, `Brutal.Gltf/**`). | `render-mesh`: `core`, `memory`, `collections`, `numerics`. `meshoptimizer`: `core`, `interop`, `numerics`. `gltf`: `numerics`, `texture`. **Verified**: `using Brutal.Collections`, `Brutal.Memory`, `Brutal.Numerics` (`Brutal.Render.Mesh/**`), `using Brutal.Pointers` and `ByteSize64` (`Brutal.MeshOptimizer/Generated/MeshOptimizer.cs`), generated files also import `Brutal.Interop` and `Brutal.Numerics`, `ITexture` (`Brutal.Gltf/GltfApi/GltfLoader.cs:41`). |
| 23 | `audio` | `Brutal.OpenAl`, `Brutal.Fmod`: `Brutal.OpenAlApi`, `Brutal.FmodApi`, `Brutal.FmodApi.Studio`. **Verified**. | `Al`, `Alc`, `AlSource`, `AlBuffer`, `AlAuxiliaryEffectSlot`, `Device`, `Context`, `CaptureDevice`, `LoopbackDevice`, `Efx`, `AlDebug`, exceptions, `Fmod`, `FmodStudio`, `FmodResultException`, `ResultExtensions`, manual FMOD structs, plus generated types. **Verified** (`Brutal.OpenAl/**`, `Brutal.Fmod/**`). | `openal`: `core`, `interop`, `strings`, `numerics`. `fmod`: `interop`, `numerics`, `strings`. **Verified**: `Bool8` (`Brutal.OpenAl/Generated/Al/Al.Ext.gen.cs:10`), `[InteropHandle]` (`Brutal.Fmod/FmodCoreApi/Generated/Handles.gen.cs:12`), `Utf8`/`String8` in both. The two audio libraries are independent alternatives. |
| 24 | `networking` | `Brutal.RakNet`: `Brutal.RakNetApi`, `Brutal.RakNetApi.Utility`. **Verified**. | Generated RakNet interfaces and classes, `AddressOrGUID`, `RakNetGUID`, `SocketDescriptor`, `SystemAddress`, `Stream`, `Time`. **Verified** (`Brutal.RakNet/**`). | `strings`. **Verified**: `Utf8.TryGetBytes` (`Brutal.RakNet/Manual/APIPartials/SocketDescriptor.cs:58`). |
| 25 | `physics` | `Brutal.Jolt`, `Brutal.Box2D`: `Brutal.JoltApi`, `Brutal.Box2DApi`. **Verified**. | `Jolt`, `BodyInterface`, `BodyAddBatch`, `ContactEvent*`, `ContactManifold`, `Factory`, `MotionProperties`, `NativeArray*`, `ConvexObject`, `JoltException`, `Box2D`, `B2World`, `B2Body`, `B2Shape`, `B2Joint`, definition structs, `IBox2DObject`, plus generated types. **Verified** (`Brutal.Jolt/**`, `Brutal.Box2D/**`). | `jolt`: `core`, `interop`, `memory`, `numerics`, `strings`. `box2d`: `numerics`. **Verified**: `Bool8` (`Brutal.Jolt/Generated/Classes/BodyManager.gen.cs:304`), `float2` (`Brutal.Box2D/Box2D.gen.cs:66`), `[InteropHandle]` and `Ptr` in Jolt generated/manual files. Jolt and Box2D are independent alternatives. |
| 26 | `diagnostics` | `Brutal.RenderDoc`, `Brutal.RenderDoc.ImGui`, `Brutal.Monitor.Common`, `Brutal.Monitor.Host`: `Brutal.RenderDocApi`, `Brutal.Monitor.Common`, `Brutal.Monitor`, `Brutal.Monitor.Logging`. **Verified**. | `RenderDoc`, `Logger`, `ApiVersionAttribute`, `RenderDocWindow`, `CrashTailSnapshot`, `CollectorOptions`, `DumpType`, `LoggerOptions`, `Monitor`, `MonitorLoggerProvider`, `MonitorLoggingStats`. **Verified** (`Brutal.RenderDoc*/**`, `Brutal.Monitor.*/**`). | `renderdoc`: `logging`, `strings`. **Verified**: `LogCategory.Make("RenderDoc")` (`Brutal.RenderDoc/Manual/Logger.cs:8`), `String8In`/`Utf8` (`Brutal.RenderDoc/Generated/RenderDoc.gen.cs:57`). `renderdoc-imgui`: `imgui`, `renderdoc`. `monitor-host`: `monitor-common`, `logging`. **Verified**: `LogCategory.Make("Monitor")` (`Brutal.Monitor.Host/Monitor.cs:63`). `monitor-common`: none. **Verified** (no `Brutal.*` usings). |
| 27 | `platform-extras` | `Brutal.NativeFileDialog`, `Brutal.NotCurses`, `Brutal.ZLib`, `Brutal.FreeType`: `Brutal.NativeFileDialogApi`, `Brutal.NotCursesApi`. **Verified**. | `NativeFileDialog`, dialog info/result/filter types, `NotCurses`, `NotCursesHandle`, `NcDirectHandle`, `NcVisualHandle`, `NcResultException`, `TimeSpec`, no C# source in ZLib or FreeType. **Verified** (`Brutal.NativeFileDialog/**`, `Brutal.NotCurses/**`, `Brutal.ZLib/`, `Brutal.FreeType/`). | `native-file-dialog`: `core`, `strings`. **Verified**: `Utf8.GetBytes` (`Brutal.NativeFileDialog/NativeFileDialog.cs:74`), `using Brutal.Pointers.Extensions`. `notcurses`: `core`, `interop`, `numerics`, `strings`. **Verified**: `Bool8` and `Ptr` (`Brutal.NotCurses/Generated/Handles/NcDirectHandle.gen.cs:42,44`), `[InteropHandle]`. ZLib and FreeType have no source. |

`Brutal.ZLib` and `Brutal.FreeType` contain only `LICENSES/` and no `.cs` files. **Verified** (directory listing). FreeType bindings are generated into `Brutal.ImGui.FreeType/Generated/` under `Brutal.ImGuiApi.FreeType`. **Verified** (`Brutal.ImGui.FreeType/Generated/Functions/ImGuiFreeType.gen.cs`).

## 4. Dependency order

Only edges with a concrete type or a namespace defined in another library are listed. Alternatives stay parallel. There is no `stb -> gli -> ktx` chain, no `glfw -> sdl` edge, no `openal -> fmod` edge, and no texture-to-networking edge.

Core order:

```
core
  -> interop
  -> memory -> collections
                 -> strings -> logging -> localization
  numerics
  concurrency
```

Non-core order (parallel branches on the same line):

```
strings -> stb
gli, ktx, texture-abstractions        (independent of each other)
stb + gli + ktx + texture-abstractions -> texture
core + strings -> shaderc ; core + strings -> slang
glfw ; sdl ; opengl                    (independent windowing and graphics branches)
vulkan -> vulkan-abstractions -> vulkan-vma
core + strings + localization + glfw + opengl + vulkan -> imgui
core + interop + numerics -> meshoptimizer ; core + memory + collections + numerics -> render-mesh
texture + numerics -> gltf
core + interop + strings -> openal ; interop + strings -> fmod
strings -> raknet
interop + memory + numerics + strings -> jolt ; numerics -> box2d
logging + strings -> renderdoc ; imgui + renderdoc -> renderdoc-imgui
monitor-common -> monitor-host
core + strings -> native-file-dialog ; core + interop + numerics + strings -> notcurses
```

Documentation order follows the graph, not the numbering above:

1. `core`, `interop`, `numerics`, `memory`, `collections`, `strings`, `concurrency`, `logging`, `localization`.
2. `stb`, `gli`, `ktx`, `texture-abstractions`, then `texture`.
3. `shaderc`, `slang`.
4. `glfw`, `sdl`, `opengl`.
5. `vulkan` (covers the three Vulkan packages).
6. `imgui`.
7. `render-mesh`, `meshoptimizer`, `gltf`.
8. `openal`, `fmod`, `raknet`.
9. `jolt`, `box2d`.
10. `monitor-common`, `renderdoc`, `monitor-host`, `renderdoc-imgui`.
11. `native-file-dialog`, `notcurses`.
12. `platform-extras` records ZLib and FreeType as having no source, then closes.

## 5. Proposed pages

| Page | Contents |
| --- | --- |
| `docs/INDEX.md` | One row per page: what it covers and when to read it. Entry point for agents. |
| `docs/GLOSSARY.md` | Canonical names used across pages. |
| `docs/STATUS.md` | Created in Phase 1. Subsystem states, unverified items, stubs, skipped items, build blockers, next subsystem. |
| `docs/OUTLINE.md` | This file. |
| `docs/LICENSE.md` | Proposed addition. Quoted distribution and attribution terms from `LICENSE.txt` and `NOTICE.txt`, with links. |
| `docs/concepts/<subsystem>.md` | Purpose, key types, lifecycle, interactions, constraints, minimal example, Inferences. One per subsystem. |
| `docs/api/<library>.md` | Reference organized by namespace. One page per library: `core`, `interop`, `numerics`, `maths`, `memory`, `collections`, `strings`, `concurrency`, `logging`, `localization`, `stb`, `gli`, `ktx`, `texture-abstractions`, `texture`, `shaderc`, `slang`, `glfw`, `sdl`, `opengl`, `vulkan`, `vulkan-abstractions`, `vulkan-vma`, `imgui`, `imgui-extensions`, `imgui-backends`, `imgui-abstractions`, `imgui-freetype`, `implot`, `render-mesh`, `meshoptimizer`, `gltf`, `openal`, `fmod`, `raknet`, `jolt`, `box2d`, `renderdoc`, `renderdoc-imgui`, `monitor-common`, `monitor-host`, `native-file-dialog`, `notcurses`. |

Each API page has this structure:

1. Namespace and owning library.
2. Hand-written types in alphabetical order. Each entry has the signature copied from source, parameters, return value, behavior, threading or ordering constraints, exceptions the code throws, and a status tag.
3. Generated bindings. Document the generated entry point and the type groups. Cite the generated source and the external definition it was generated from when the file states it.
4. Complete public type index for the library. Every public type appears by name, including generated types. If an entry is not documented individually, the index marks it `skipped` and gives a source-backed reason. Generated code is ground truth and is not assumed to be a 1:1 wrapper without evidence.
5. Inferences.

## 6. Sample plan

New samples go in `samples/Docs/`, one file per subsystem: `DocsCore.cs`, `DocsConcurrency.cs`, and so on. Each file carries its own `#:package` directives and is a buildable file-based app. The folder and prefix follow the existing `Hello` and `Demo` convention. **Verified** (directory listing of `samples/Hello/` and `samples/Demo/`).

Samples use published NuGet packages because the checkout has no project files. A sample build verifies the sample against that package, not against this checkout. Each sample page will state the package version used, and `STATUS.md` will carry the version-skew risk.

Pilot sample: `samples/Docs/DocsConcurrency.cs`.

## 7. Draft glossary

Definitions are placeholders until Phase 1, when each entry gets a tag and citation.

| Term | Meaning |
| --- | --- |
| BRUTAL Framework | The set of libraries in this repository. |
| library | One top-level `Brutal.*` folder and its NuGet package. |
| subsystem | A documentation unit made of one concept page and one or more API pages. |
| native binding | C# wrappers over a native library, generated or hand-written. |
| interop layer | `Brutal.Interop` marshalling types and attributes. |
| unmanaged memory | Memory outside the .NET garbage collector, allocated and freed with `Mem`. |
| `Ptr<T>` | Typed unmanaged pointer wrapper. |
| `PtrOwner<T>` | Owning unmanaged pointer that frees on dispose or finalization. |
| `ByteSize` | Platform-sized byte count type. |
| `ElementCount` | Count of elements, used with `ByteSize` to compute strides. |
| `NativeList<T>` | Growable list backed by unmanaged memory. |
| `String8` | String stored as bytes. The type itself does not provide UTF-8 behavior. |
| `String16`, `StringBuilder8`, `StringBuilder16`, `ValueStringBuilder8`, `ValueStringBuilder16` | Global aliases defined in `Brutal.Strings/GlobalUsings.cs` for `string`, `StringBuilder<byte>`, `StringBuilder<char>`, `ValueStringBuilder<byte>`, and `ValueStringBuilder<char>`. |
| `Utf8.Path` | Nested static class in `Utf8` for path operations over UTF-8 bytes. It is not a top-level type. |
| job | A unit of work implementing `IJob`. |
| `JobScheduler` | Distributes queued jobs across `JobRunner` instances and runs them on the thread pool. |
| `JobRunner` | One scheduler-owned worker with a queue and completion tracking. |
| `LogCategory` | Named logging channel with level methods. |
| `LogSystem` | Static logging setup and global enable switch. |
| `LString` | Localizable string with an id, a template, and named replacement variables. |
| `LStringId` | Immutable identifier for an `LString`. |
| `LocalizedStrings` | Container that maps ids to `LString` instances and localizes them. |
| sample | A buildable file-based app under `samples/`. |

## 8. Phase 0 findings to carry into `STATUS.md`

| Finding | Evidence | Tag |
| --- | --- | --- |
| `NativeList.this[int].set` throws `NotImplementedException`. | `Brutal.Collections/NativeList/NativeList.cs:259` | **Verified** |
| `ImSpan<T>`, `ImStableVector<T>`, `ImPool<T>`, `ImStbTexteditState`, `ImBitArrayForNamedKeys`, `ImChunkStream<T>`, `ImFileHandle`, and `stbrp_node` are empty placeholder structs. | `Brutal.ImGui/Manual/Typedefs/TODO.cs` | **Verified** |
| `tm` is a global alias to `System.DateTime`, marked with a TODO to wrap C++ `tm`. No type is implemented. | `Brutal.ImPlot/Manual/TODO.cs` | **Verified** |
| `Brutal.ZLib` and `Brutal.FreeType` contain no C# source. | Directory listing | **Verified** |
| `README.md` says `Brutal.Core` includes Roslyn analyzers. No analyzer source exists in the repository. | `README.md`, no `DiagnosticAnalyzer` in the source | **Unverified** |
| The libraries cannot build from this checkout because no project files exist. | Root `find`, `README.md` | **Verified** |
| Samples built from NuGet may not match this checkout. | No project files, existing `#:package` directives | **Verified** risk, **Inferred** impact |

No generated-type claim is made beyond what the generated source states. The type index in each API page will list every public type by name and mark undocumented entries with a reason.

## 9. Inferences

| ID | Claim | Evidence | Confidence |
| --- | --- | --- | --- |
| I-1 | The core/non-core split follows the README's own separation: interop, numerics, memory, strings, collections, job scheduling, logging, and localization are core, the native bindings are non-core. | `README.md` sentence quoted in section 1, `samples/Demo/*.cs` package directives | high |
| I-2 | Windowing and UI bindings are non-core even though most graphical demos use them, because headless tools do not need them. | `DemoSdl` uses only SDL packages, other demos vary, `README.md` calls these "bindings" | medium |
| I-3 | Edges marked Unverified in section 3.2 (ShaderC to Interop and Memory, Slang to Interop, Ktx to Numerics) are real at compile time because the `using` directives require those namespaces. They are not confirmed at symbol level. | `using` directives in the named files | medium |
| I-4 | The subsystem grouping (for example, `meshes` containing Render.Mesh, MeshOptimizer, and Gltf) is a documentation convenience, not a repository boundary. | Repository has one folder per library, grouping is this outline's choice | medium |

## 10. Approved decisions

| # | Decision | Outcome |
| --- | --- | --- |
| 1 | Core/non-core split | Approved. "Non-core" means "not foundational", not low priority. |
| 2 | API page structure | Approved. Hand-written types at member level. Generated libraries get a separate `docs/api/<library>.index.md`. |
| 3 | `docs/LICENSE.md` | Approved and written. |
| 4 | `samples/Docs/Docs<Subsystem>.cs` | Approved. Every sample pins an exact package version. |
| 5 | Phase 1 pilot | Two pilots: `concurrency` and `gli`. |

## 11. Phase 1 outputs

| Page | State |
| --- | --- |
| `docs/concepts/concurrency.md` | Written. |
| `docs/api/concurrency.md` | Written, with an in-page type index. |
| `samples/Docs/DocsConcurrency.cs` | Built and run. |
| `docs/concepts/gli.md` | Written. |
| `docs/api/gli.md` | Written. |
| `docs/api/gli.index.md` | Generated by `docs/tools/gen_type_index.py`. |
| `samples/Docs/DocsGli.cs` | Built and run. |
| `docs/INDEX.md`, `docs/GLOSSARY.md`, `docs/STATUS.md`, `docs/LICENSE.md` | Written. |

## 12. Phase 1.5 and Phase 2a outputs

| Subsystem | Pages | Sample | State |
| --- | --- | --- | --- |
| `meshoptimizer` | `concepts/meshoptimizer.md`, `api/meshoptimizer.md`, `api/meshoptimizer.index.md`, `api/meshoptimizer.enums.md` | `samples/Docs/DocsMeshOptimizer.cs` | done |
| `interop` | `concepts/interop.md`, `api/interop.md` | `samples/Docs/DocsInterop.cs` | done |
| `memory` | `concepts/memory.md`, `api/memory.md` | `samples/Docs/DocsMemory.cs` | done |
| `collections` | `concepts/collections.md`, `api/collections.md` | `samples/Docs/DocsCollections.cs` | done |
| `strings` | `concepts/strings.md`, `api/strings.md` | `samples/Docs/DocsStrings.cs` | done |
| `logging` | `concepts/logging.md`, `api/logging.md` | `samples/Docs/DocsLogging.cs` | done |
| `localization` | `concepts/localization.md`, `api/localization.md` | `samples/Docs/DocsLocalization.cs` | done |

`core` and `numerics` were completed in Phase 2b. `docs/TEMPLATES.md` holds the page, index, enum, tag, and sample rules.

## 13. Phase 2b outputs

| Item | State |
| --- | --- |
| `core` | concept, API, sample written. 23 hand-written files, 1 generated file, 1 `GlobalUsings.cs`, 37 public source-level types. |
| `numerics` | concept, API, index, enum appendix, sample written by family. 106 declarations, 15 enum members. |
| `docs/SIZES.md` | 48-library size table, package comparison, split strategy for Vulkan, Jolt, ImGui, Fmod, and Sdl. |
| `docs/INFERENCES.md` | 7 kept claims after triage. 19 converted, 22 dropped. |
| `docs/STATUS.md` | Unverified and known-discrepancy lists split, every unverified item marked testable or not. |

Phase 3 remains unstarted.
