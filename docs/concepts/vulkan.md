# Vulkan instance, device, and memory management

**Subsystem:** `vulkan`
**Libraries:** `Brutal.Vulkan` (`Brutal.VulkanApi`), `Brutal.Vulkan.Abstractions` (`Brutal.VulkanApi.Abstractions`), `Brutal.Vulkan.Vma` (`Brutal.VulkanApi.Vma`)
**Sample:** [`samples/Docs/DocsVulkan.cs`](../../samples/Docs/DocsVulkan.cs) pinned to `Ahwoo.BRUTAL.Vulkan@2026.10.3`, `Ahwoo.BRUTAL.Vulkan.Abstractions@2026.10.3`, and `Ahwoo.BRUTAL.Vulkan.Vma@2026.10.3`

**Verification scope:** both (source and `Ahwoo.BRUTAL.Vulkan@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Vulkan@2026.10.3`: 2,903 exported types against 2,782 source types. The 121 extra types are compiler-generated fixed buffers. No source type is missing and no kind differs. `Brutal.Vulkan.Abstractions` matches 103 to 103. `Brutal.Vulkan.Vma` matches all 44 declared types, and its generated extension block adds two compiler-generated nested types.

## Purpose

`Brutal.Vulkan` binds the Vulkan 1.4 registry. The generated tree holds the spec surface: 371 enum files, 1,486 struct files, 56 handle structs, 1,050 `VK` constants, and function-pointer tables per handle. The generated `HEADER_VERSION_COMPLETE` constant encodes 1.4.357. The hand-written layer holds the loader, the instance, physical-device, device, queue, and command-buffer wrappers, the allocator callback container, and the error type. **Verified** (`Brutal.Vulkan/Generated/` and `Brutal.Vulkan/Manual/` file sets; counts from those directories; `Brutal.Vulkan/Generated/Constants/VK.gen.cs`, `HEADER_VERSION_COMPLETE`).

No Vulkan entry point is imported directly except the four instance-level queries. Every other call goes through a per-handle function table filled by `vkGetInstanceProcAddr` or `vkGetDeviceProcAddr`. **Verified** (`Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs`, four `[LibraryImport("vulkan")]` declarations; `Brutal.Vulkan/Generated/Handles/VkInstance.gen.cs`, `FunctionTable(VkInstance, VkGetInstanceProcAddr)`; `Brutal.Vulkan/Generated/Handles/VkDevice.gen.cs`, `FunctionTable(VkDevice, VkGetDeviceProcAddr)`).

`Brutal.Vulkan.Abstractions` adds the usage layer: allocator interfaces, buffer and image wrappers, staging, descriptors, pipelines presets, vertex-input reflection, and partitioners. `Brutal.Vulkan.Vma` wraps the Vulkan Memory Allocator as one more `IBufferAllocator` and `IImageAllocator`. **Verified** (`Brutal.Vulkan.Abstractions/`, `Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`).

The sample builds and runs against the pinned packages. It created an instance, enumerated two physical devices, selected `NVIDIA GeForce RTX 5080` with graphics queue family 0 of 6, and printed PASS on 25 checks. That run predates the extended sample, which adds deterministic assertions for the `DeviceEx` buffer and image paths, map ref-counting, alignment-sized memory, descriptor accounting and its typed exceptions, descriptor `PInvoke` stubs, staging recording and recycling, VMA image allocation, and a custom `VkAllocator`. **Verified against the package** for the original run (`dotnet run samples/Docs/DocsVulkan.cs`, exit 0, `STATUS: PASS`, Windows 10.0.26200); the added assertions are **Verified** against the pinned package by `samples/Docs/DocsVulkan.cs`. That run verifies package behavior, not checkout behavior: the checkout has no project files. **Verified** (no `.sln` or `.csproj` in the repository root).

## Key types

Every type below is in `Brutal.VulkanApi` unless the namespace column says otherwise.

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `Vulkan` | `Brutal.VulkanApi` | Static root. Owns the native load, the import resolver, `GetInstanceProcAddr`, and `CreateInstance`. Generated partials add `PInvoke` and the version macros. | **Verified** (`Brutal.Vulkan/ImportResolver.cs`; `Brutal.Vulkan/Manual/Partials/Vulkan.cs`, `CreateInstance`, `Log`) |
| `Instance` | `Brutal.VulkanApi` | Wraps `VkInstance`, owns the instance function table, and eagerly enumerates `PhysicalDevices`. | **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, `Instance`, `PhysicalDevices`) |
| `PhysicalDevice` | `Brutal.VulkanApi` | Queries properties, extensions, queue families, and memory types, and creates a `Device`. | **Verified** (`Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs`, `GetFirstQueueFamilyWithFlag`, `FindMemoryType`, `CreateDevice`) |
| `Device` | `Brutal.VulkanApi` | Wraps `VkDevice`, owns the device function table, and caches one `Queue` per family and index pair. | **Verified** (`Brutal.Vulkan/Manual/Classes/Device.cs`, `GetQueue`, `_queues`) |
| `Queue` | `Brutal.VulkanApi` | Wraps `VkQueue`. Serializes submit, present, bind-sparse, and debug-label calls behind a private `Lock`. | **Verified** (`Brutal.Vulkan/Manual/Classes/Queue.cs`, `_lock`, `Submit`) |
| `CommandBuffer` | `Brutal.VulkanApi` | Read-only handle struct that borrows the device function table. It does not own or free the native command buffer. | **Verified** (`Brutal.Vulkan/Manual/Classes/CommandBuffer.cs`; `Brutal.Vulkan.Abstractions/Extensions/DeviceExtensions.cs`, `FreeCommandBuffers`) |
| `IVulkanHandle` | `Brutal.VulkanApi` | Contract for a handle: `VkObjectType` and `VkHandle`. | **Verified** (`Brutal.Vulkan/Manual/Interfaces/IVulkanHandle.cs`) |
| `VulkanHandleWrapper<THandleType, TFunctionTable>` | `Brutal.VulkanApi` | Interface, not a class. Exposes the handle and a `ref` accessor to the function table, which the generated extension methods target. | **Verified** (`Brutal.Vulkan/Manual/Classes/VulkanHandleWrapper.cs`) |
| `VkAllocator` | `Brutal.VulkanApi` | Owns a heap copy of `VkAllocationCallbacks` and converts implicitly to `VkAllocationCallbacks*`, or null. | **Verified** (`Brutal.Vulkan/Manual/Classes/VkAllocator.cs`) |
| `VkResultError` | `Brutal.VulkanApi` | Exception carrying the failing `VkResult`. Thrown by generated internal helpers on error codes. | **Verified** (`Brutal.Vulkan/Manual/Classes/VkResultError.cs`; `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApiEx.gen.cs`, `CreateInstanceInternal`) |
| `DeviceEx` | `.Abstractions` | `Device` subclass that allocates buffers and images directly through `vkAllocateMemory`, with map ref-counting. | **Verified** (`Brutal.Vulkan.Abstractions/Classes/DeviceEx.cs`) |
| `IAllocator`, `IBufferAllocator`, `IImageAllocator`, `IGlobalAllocator` | `.Abstractions` | Allocator contracts. `IGlobalAllocator` is the combined buffer-plus-image interface. | **Verified** (`Brutal.Vulkan.Abstractions/Allocator/`) |
| `BufferEx`, `ImageEx`, `ImageViewEx` | `.Abstractions` | Owning wrappers over an allocation and a view. `Dispose` returns the allocation to its allocator. | **Verified** (`Brutal.Vulkan.Abstractions/BufferEx.cs`; `ImageEx.cs`; `ImageViewEx.cs`) |
| `MappedMemory` | `.Abstractions` | Mapped-region value type with `AsSpan`, `Offset`, `Flush`, `Invalidate`, and `Unmap`. | **Verified** (`Brutal.Vulkan.Abstractions/MappedMemory.cs`) |
| `StagingPool` | `.Abstractions` | Command pool, command buffers, fences, and size-bucketed staging buffers for upload batches. | **Verified** (`Brutal.Vulkan.Abstractions/StagingPool.cs`) |
| `DescriptorPoolEx`, `DescriptorSetLayoutEx` | `.Abstractions` | Descriptor tracking with per-type counts and typed out-of-memory errors. | **Verified** (`Brutal.Vulkan.Abstractions/DescriptorPoolEx.cs`; `DescriptorSetLayoutEx.cs`) |
| `Presets`, `VertexInput` | `.Abstractions` | Pipeline-state presets and reflection-based vertex-input builders. | **Verified** (`Brutal.Vulkan.Abstractions/Presets.cs`; `VertexInput.cs`) |
| `VmaAllocator`, `VmaAllocatorHandle`, `IVmaAllocator` | `.Vma` | VMA allocator wrapper, raw handle, and shared interface. | **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`) |

## Lifecycle

1. The first access to any `Vulkan` member runs the static constructor in `ImportResolver.cs`. It loads the native loader, installs a `NativeLibrary.SetDllImportResolver` delegate for the import name `vulkan` on the `Brutal.Vulkan` assembly, and resolves `vkGetInstanceProcAddr`. **Verified** (`Brutal.Vulkan/ImportResolver.cs`, static constructor, `PInvokeDllName`, `GetInstanceProcAddr`).
2. The loader search is platform specific. Windows loads `vulkan-1` from `System32`. macOS tries `libvulkan.1.dylib`, two Homebrew paths, and `VulkanEx`. Linux tries `libvulkan.so.1` and `vulkan`. Any other platform gets an empty candidate list and therefore a `DllNotFoundException` naming the empty list. **Verified** (`Brutal.Vulkan/ImportResolver.cs`, `LoadVulkanLibrary`).
3. Call `Vulkan.CreateInstance(new Instance.CreateInfo { ... })`. The constructor of `Instance` assembles `VkInstanceCreateInfo`, encodes every enabled extension and layer name into one stack buffer with NUL terminators, and calls the generated `CreateInstanceInternal`, which throws `VkResultError` for the error codes it maps. **Verified** (`Brutal.Vulkan/Manual/Partials/Vulkan.cs`, `CreateInstance`; `Brutal.Vulkan/Manual/Classes/Instance.cs`, `Instance(CreateInfo)`; `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApiEx.gen.cs`, `CreateInstanceInternal`).
4. The instance constructor builds `VkInstance.FunctionTable` from the new handle and `Vulkan.GetInstanceProcAddr`, then calls `EnumeratePhysicalDevicesInternal_Count` and `_Write` to fill `PhysicalDevices`. Each entry is a `PhysicalDevice` that points back at the instance. The sample observed two devices. **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, `PhysicalDevices`, `_pInvoke`; `Brutal.Vulkan/Generated/Extensions/VkInstanceExtensions.gen.cs`, those two helpers; the run output).
5. Read device data through `PhysicalDevice`. `GetProperties` returns `VkPhysicalDeviceProperties`, `GetFirstQueueFamilyWithFlag(VkQueueFlags.GraphicsBit)` returns a family index or `-1`, `FindMemoryType` returns a memory-type index or throws, and `SupportsExtension` answers from a cached byte array. **Verified** (`Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs`, those members; `Brutal.Vulkan/Generated/Extensions/VkInstanceExtensions.gen.cs`, `GetProperties`, `GetQueueFamilyProperties_Count`, `GetQueueFamilyProperties_Write`).
6. Create a device with `physicalDevice.CreateDevice(new Device.CreateInfo { ... })`. The `Device` constructor encodes extension names, calls `CreateDeviceInternal`, then resolves `vkGetDeviceProcAddr` through `Instance.GetProcAddr` and builds `VkDevice.FunctionTable`. **Verified** (`Brutal.Vulkan/Manual/Classes/Device.cs`, `Device(PhysicalDevice, CreateInfo)`; `Brutal.Vulkan/Generated/Extensions/VkInstanceExtensions.gen.cs`, `CreateDeviceInternal`, `GetProcAddr`).
7. Take queues with `device.GetQueue(family, index)`. The pair is cached, so repeated calls return the same `Queue` object. Calls on it are serialized by a per-queue `Lock`. **Verified** (`Brutal.Vulkan/Manual/Classes/Device.cs`, `_queues`, `GetQueue`; `Brutal.Vulkan/Manual/Classes/Queue.cs`, `_lock`).
8. Allocate resources. `VmaAllocator` sub-allocates through VMA and returned `BufferAllocationInfo` for the sample buffer. `DeviceEx` allocates one `VkDeviceMemory` block per buffer or image. Both return allocation info that `BufferEx` and `ImageEx` take ownership of. The sample allocates and frees a VMA buffer, a VMA image, `DeviceEx` buffers, and a `DeviceEx` image. **Verified against the package** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `AllocateBuffer`, `AllocateImage`, `FreeAllocation`; `Brutal.Vulkan.Abstractions/Classes/DeviceEx.cs`, `AllocateBuffer`, `AllocateImage`; `samples/Docs/DocsVulkan.cs`, "VMA allocation size", "VMA AllocateImage", "DeviceEx.AllocateBuffer", "DeviceEx.AllocateImage").
9. Stage uploads with `allocator.CreateStagingPool(queue, count)`, record into `pool.NextCommandBuffer()`, add data with `AddStagingBuffer`, then `Submit()` and `Wait()`. `Wait` recycles fences and staging buffers for reuse. The sample records a buffer copy through a staging buffer, waits, and asserts that the same staging buffer and command buffer handle come back on the next use. **Verified against the package** (`Brutal.Vulkan.Abstractions/StagingPool.cs`, `NextCommandBuffer`, `AddStagingBuffer`, `Submit`, `Wait`, `ReclaimSignalled`; `samples/Docs/DocsVulkan.cs`, "a signalled staging buffer is recycled", "the command pool rewound").
10. Dispose in reverse creation order: command buffers and pools, descriptors, views, images, buffers, device, then instance. `Instance.Dispose` calls `vkDestroyInstance` and frees the function-table block. `Device.Dispose` calls `vkDestroyDevice` and frees its function-table block. The sample disposes its instance and exits 0. **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, `Dispose(bool)`; `Brutal.Vulkan/Manual/Classes/Device.cs`, `Dispose`; `Brutal.Vulkan.Abstractions/BufferEx.cs`, `Dispose`; the run output).

The sample follows steps 1, 3, 4, 5, 6, 7, 8, 9, and 10. It creates a logical device, queue, command pool, command buffer, VMA allocator, and one VMA buffer allocation, then frees them. It also creates a second `DeviceEx` logical device and exercises `DeviceEx` buffer and image allocation, map ref-counting and free-while-mapped rejection, alignment-sized memory, descriptor layouts and pools including their typed exceptions and `PInvoke` stubs, staging-pool recording and recycling, staging-pool disposal, a VMA image allocation, and a custom `VkAllocator` used for a third instance and device. **Verified against the package** (`samples/Docs/DocsVulkan.cs`; 97 PASS lines cover the extended sections).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses core pointers and [memory](memory.md) | `Ptr` and `Ptr<T>` come from `Brutal.Core/Pointers`. `Mem.AllocAndCopy`, `Mem.Free`, and `PtrOwner<T>` come from the memory library. Instance and device function tables are heap blocks owned by `Ptr`. | **Verified** (`Brutal.Core/Pointers/Ptr.cs`, `Ptr`; `Brutal.Memory/PtrOwner.cs`, `PtrOwner<T>`; `Brutal.Vulkan/Manual/Classes/Instance.cs`, `Mem.AllocAndCopy`) |
| Uses [logging](logging.md) | `Vulkan.Log` is `LogCategory.Make("Vulkan")`. The instance finalizer warns through it, and `VulkanHelpers` debug callbacks log errors, warnings, info, and verbose messages at matching levels. | **Verified** (`Brutal.Vulkan/Manual/Partials/Vulkan.cs`, `Log`; `Brutal.Vulkan/Manual/Classes/Instance.cs`, finalizer; `Brutal.Vulkan.Abstractions/VulkanHelpers.cs`, `DebugUtilsMessengerCallbacks`) |
| Uses [interop](interop.md) | Handles are `readonly struct`s implementing `INullable` through `IVulkanHandle`, and `[InteropHandle]` is not used here. `VkFlags`, `VkFlags64`, `VkSampleMask`, `VkDeviceAddress`, and `VkRemoteAddressNV` are hand-written record structs. | **Verified** (`Brutal.Vulkan/Manual/Structs/`; `Brutal.Vulkan/Generated/Handles/VkInstance.gen.cs`, `IVulkanHandle`) |
| Complement of [sdl](sdl.md) | `Sdl.Vulkan.GetInstanceExtensions` and `Sdl.Vulkan.CreateSurface` produce the extension names and the surface handle this library consumes. The surface is a raw `nint`. | **Verified** (`Brutal.Sdl/Manual/Libraries/Sdl.Vulkan.cs`) |
| Consumes the [generated types](generated-types.md) rule | No source-generator attributes are used. Package-only types are compiler fixed buffers. | **Verified** (`Brutal.Vulkan/Generated/`, nested `<…>e__FixedBuffer` declarations) |
| Used by `Brutal.ImGui.Backends` | Its Vulkan backend imports both `Brutal.VulkanApi` and `Brutal.VulkanApi.Abstractions`. The ImGui section is documented separately. | **Verified** (`Brutal.ImGui.Backends/RendererBackends/VulkanBackend.cs`, `VulkanBackend.Helpers.cs`, `using` directives) |

## Constraints and gotchas

- Naming-rule coverage over the generated tree is 21,161 of 21,206 symbols (99.79%), with 45 exceptions: 41 generated inline-array and infrastructure names, and 4 raw `vk` P/Invoke declarations. **Verified** (`docs/api/vulkan.exceptions.md`, header and exception table; re-ran `python docs/tools/check_names.py Brutal.Vulkan`, which printed `45 exceptions; coverage 21161/21206 (99.79%)`).
- The naming scanner parses with `LanguageVersion.Preview` and no platform symbols, so inactive `#if` branches are omitted from its counts. **Verified** (`docs/tools/symbol_index.cs`, `new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: defines)`).
- One C# extension block exists across the three packages: `VmaAllocatorEx` in `Brutal.Vulkan.Vma`, with 71 public methods on `IVmaAllocator`. `Brutal.Vulkan` and `Brutal.Vulkan.Abstractions` contain none. **Verified** (`Brutal.Vulkan.Vma/Generated/VmaAllocatorEx.gen.cs`, `extension<T>(T allocator)`; grep for `extension<` over the other two folders returns nothing).
- The Windows loader path is fixed to `System32`. The package ships `VulkanEx.dll` under `runtimes/win-x64/native/`, and the resolver never tries it on Windows. **Verified** (`Brutal.Vulkan/ImportResolver.cs`, Windows branch; restored `ahwoo.brutal.vulkan.native/2026.10.3/runtimes/win-x64/native/VulkanEx.dll`).
- A missing loader surfaces as `DllNotFoundException`, usually wrapped in `TypeInitializationException` because the load happens in a static constructor. The sample catches both. **Verified** (`Brutal.Vulkan/ImportResolver.cs`, static constructor; `samples/Docs/DocsVulkan.cs`, `CreateInstance`).
- `Instance.CreateInfo.EnabledExtensions` and `EnabledLayers` are dereferenced unconditionally. A null set throws `NullReferenceException` before the native call. **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, `createInfo.EnabledExtensions.Count`, `createInfo.EnabledLayers.Count`).
- `Instance.Dispose` has no idempotence guard and does not clear `Handle`. A second dispose calls `vkDestroyInstance` on a dead handle. **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, `Dispose(bool)`, `public VkInstance Handle { get; init; }`; sample prints `instance disposed` once).
- The `Instance` finalizer frees the native instance when no custom allocator is set. With a `VkAllocator` it skips the native destroy and only frees the function table, because the callbacks may already be gone. **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, finalizer and `Dispose(bool)` guard).
- The `Device` finalizer only logs `Device was not disposed. Native resources leaked; call Dispose().` It never calls `vkDestroyDevice`. **Verified** (`Brutal.Vulkan/Manual/Classes/Device.cs`, `~Device`).
- `CommandBuffer` is a struct holding a shared `Ptr` to the device table. Copying it copies the pointer and the native handle. It implements no `IDisposable`, so freeing is the caller's job through `FreeCommandBuffers`. **Verified** (`Brutal.Vulkan/Manual/Classes/CommandBuffer.cs`; `Brutal.Vulkan.Abstractions/Extensions/DeviceExtensions.cs`, `FreeCommandBuffers`).
- `Queue.PresentKHR` returns `VkResult` instead of throwing. Every other queue method returns `void`. **Verified** (`Brutal.Vulkan/Manual/Classes/Queue.cs`, `PresentKHR`).
- The queue lock is per `Queue` instance and only covers the hand-written methods. Calls made directly on `queue.PInvoke` bypass it. **Verified** (`Brutal.Vulkan/Manual/Classes/Queue.cs`, `_lock`; `PInvoke` property).
- `Device.GetQueue` never checks that the family and index are valid. It forwards both values to `GetQueueInternal` and caches the result, so an invalid pair yields a `Queue` built on whatever handle the driver returned. **Verified** (`Brutal.Vulkan/Manual/Classes/Device.cs`, `GetQueue`; `Brutal.Vulkan/Generated/Extensions/VkDeviceExtensions.gen.cs`, `GetQueueInternal`).
- Generated internal helpers throw `VkResultError` only for the error codes listed in each switch. Any other non-success result is returned, and the caller decides. **Verified** (`Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApiEx.gen.cs`, `CreateInstanceInternal` switch; `Brutal.Vulkan/Manual/Classes/VkResultError.cs`).
- `PhysicalDevice.FindMemoryType` throws a plain `Exception` with the text `failed to find suitable memory type!` when no type matches. It is not a `VkResultError`. **Verified** (`Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs`, both `FindMemoryType` overloads).
- `SupportsExtension(ReadOnlySpan<byte>)` checks the cached UTF-8 names and allocates nothing. `SupportsExtension(string)` answers from the mutable `ExtensionNames` set, which is materialized on first use. Mutating that set changes only the string overload. **Verified** (`Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs`, `ExtensionNamesUtf8`, `ExtensionNames`, both overloads).
- `VkAllocator` copies the callbacks into a `PtrOwner` and converts to a raw pointer for every call. Dispose frees that copy, so the allocator must outlive every instance and device created with it. **Verified against the package** (`samples/Docs/DocsVulkan.cs`: mutating the source `VkAllocationCallbacks` after construction leaves the stored `UserData` unchanged; a second instance and a `DeviceEx` created with the allocator run the custom allocation callback; the instance and device are destroyed before `VkAllocator.Dispose`, which the sample calls last; the implicit conversion yields null afterwards. Source: `Brutal.Vulkan/Manual/Classes/VkAllocator.cs`, `ptr`, implicit operator, `Dispose`).
- `DescriptorSetLayoutEx.PInvoke` and `DescriptorPoolEx.PInvoke` throw `NotImplementedException` because their table type is `VkEmptyTable`. The generated `VkDescriptorSetLayout` and `VkDescriptorPool` handle structs declare no `FunctionTable`. **Verified against the package** (`samples/Docs/DocsVulkan.cs` touches `PInvoke` on a real layout and a real pool and asserts `NotImplementedException`; `Brutal.Vulkan.Abstractions/DescriptorSetLayoutEx.cs`, `PInvoke`; `DescriptorPoolEx.cs`, `PInvoke`; `Brutal.Vulkan/Generated/Handles/VkDescriptorSetLayout.gen.cs`, `VkDescriptorSetLayout`).
- `DescriptorPoolEx` tracks descriptor counts in managed state before calling Vulkan and throws `DescriptorPoolOutOfMemoryException` or `DescriptorPoolInvalidOperationException` from that state. **Verified against the package** (`samples/Docs/DocsVulkan.cs`: allocating past `MaxSets` throws `DescriptorPoolOutOfMemoryException`; a descriptor type absent from the pool and a free from a pool without `FreeDescriptorSetBit` throw `DescriptorPoolInvalidOperationException`; a rejected allocation leaves `RemainingSets` unchanged; freeing a set credits both counts and removes it from `MappedDescriptorSets`; freeing an already-freed set throws. Source: `Brutal.Vulkan.Abstractions/DescriptorPoolEx.cs`, `TryAllocateFromLayouts`, `FreeDescriptorSets`).
- `DeviceEx` tracks buffer maps with a ref-counted heap handle and throws `InvalidOperationException` when a second map covers a different region or when a buffer is freed while mapped. **Verified against the package** (`samples/Docs/DocsVulkan.cs`: a subset map of a live mapping returns the parent pointer plus the requested offset; a second map over a wider region throws `InvalidOperationException`; `BufferEx.Dispose` while mapped throws `InvalidOperationException`; the buffer frees after the last unmap. Source: `Brutal.Vulkan.Abstractions/Classes/DeviceEx.cs`, `BufferAllocationHandle`, `MapMemory`, `FreeAllocation(BufferAllocationInfo)`).
- `DeviceEx.AllocateBuffer` stores `bufferCreateInfo.Size` as `BufferSize` but allocates `bufferMemoryRequirements.Size` of memory. The two can differ because of alignment. **Verified against the package** (`samples/Docs/DocsVulkan.cs` allocates a 256-byte buffer, asserts `BufferSize == 256`, queries `vkGetBufferMemoryRequirements` on the returned buffer, and asserts `AllocationInfo.AllocSize == memoryRequirements.Size`; source: `Brutal.Vulkan.Abstractions/Classes/DeviceEx.cs`, `AllocateBuffer`).
- `StagingPool.WaitFor` recycles fences and submitted staging buffers as soon as the fences signal, and rewinds the command pool only when every recorded buffer was submitted. **Verified against the package** (`samples/Docs/DocsVulkan.cs` submits and waits, then asserts the same staging-buffer handle and command-buffer handle come back; a second submit and wait rewinds again; then it records a buffer without submitting it, asserts `WaitFor` still succeeds and the next command buffer is a fresh allocation rather than a rewind. Submitting after a wait reuses the recycled fence without a native error, though fence identity is not exposed. Source: `Brutal.Vulkan.Abstractions/StagingPool.cs`, `WaitFor`, `ReclaimSignalled`, `RewindCommandBuffers`).
- `StagingPool.Dispose` submits, waits, destroys the pool, then disposes every live and recycled staging buffer and fence. **Verified against the package** for its observable effects (`samples/Docs/DocsVulkan.cs` runs a counting `IGlobalAllocator`: a disposed pool holding one recycled and one live staging buffer frees exactly both, while a live pool frees none; disposal after a pending submission completes without a native error). **Unverified** for the internal call order and for fence destruction, because `vkDestroyCommandPool` and `vkDestroyFence` are not observable through the public API (`Brutal.Vulkan.Abstractions/StagingPool.cs`, `Dispose`; source-read).
- `SyncObjects.Dispose` frees the command buffer only when `CommandPool` is set, and always destroys the fence and both semaphores. **Verified** (`Brutal.Vulkan.Abstractions/SyncObjects.cs`, `Dispose`).
- `VmaAllocator` implements `IAllocator`, `IBufferAllocator`, and `IImageAllocator` but not `IDisposable`. Destroy it with `device.DestroyVmaAllocator(allocator)`, which calls `vmaDestroyAllocator`. **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, class declaration; `Brutal.Vulkan.Vma/Manual/VmaDeviceExtensions.cs`, `DestroyVmaAllocator`).
- `VmaAllocator.VkAllocator` is an auto-property with no assignment, so it is always null. `CreateVmaAllocatorHandle` forwards the caller's `VmaAllocatorCreateInfo` unchanged and only fills `Instance` and the two proc-address fields when they are unset. **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `VkAllocator`; `VmaDeviceExtensions.cs`, `CreateVmaAllocatorHandle`).
- Both `VmaAllocator.FreeAllocation` overloads throw `InvalidOperationException` when the allocation came from another allocator, and return silently when the memory handle is null. **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `FreeAllocation`).
- `Vma` imports native functions with `[LibraryImport("vma")]` and installs no resolver. The VMA native package supplies `vma.dll` under `runtimes/win-x64/native/` and its Linux and macOS equivalents. **Verified** (`Brutal.Vulkan.Vma/Generated/Vma.gen.cs`, 73 `[LibraryImport("vma")]` declarations; no `SetDllImportResolver` in `Brutal.Vulkan.Vma/`; restored `ahwoo.brutal.vulkan.vma.native/2026.10.3/runtimes/win-x64/native/vma.dll`).
- `DebugNameExtensions.SetDebugName` is `[Conditional("DEBUG")]` and returns without a call when `VK_EXT_debug_utils` was not enabled on the instance. **Verified** (`Brutal.Vulkan.Abstractions/DebugNameExtensions.cs`, both overloads).
- Debug names are capped at 255 UTF-8 bytes plus a terminator, and truncation backs off to a character boundary. **Verified** (`Brutal.Vulkan.Abstractions/DebugNameExtensions.cs`, `MAX_DEBUG_NAME_LENGTH`, `SetDebugName(..., ReadOnlySpan<byte>)`).
- `VulkanHelpers.Validation.IsSupported` performs a native layer query in its static constructor, so touching it loads the loader. **Verified** (`Brutal.Vulkan.Abstractions/VulkanHelpers.cs`, `Validation.IsSupported`, `CheckSupport`).

## Verification map

| Claim group | Evidence |
| --- | --- |
| Loader resolution, instance creation, physical-device enumeration, graphics-family lookup, property formatting, version helpers, extension queries, and handle identity. | **Sample-verified against the package** (`samples/Docs/DocsVulkan.cs`). |
| Logical device creation, queue lookup, command-pool creation, command-buffer allocation, command-buffer object type, VMA allocator creation, `VmaAllocator.VkAllocator` null, one VMA buffer allocation, and its free. | **Sample-verified against the package** (`samples/Docs/DocsVulkan.cs`; 97 PASS lines cover this group). |
| `DeviceEx` buffer and image allocation, map ref-counting, free-while-mapped rejection, and alignment sizing; VMA image allocation; descriptor layout and pool accounting with its typed exceptions and `PInvoke` stubs; staging-pool recording, buffer and command-buffer recycling, and staging-buffer disposal; custom `VkAllocator` copying, callback use, and disposal order. | **Sample-verified against the package** (`samples/Docs/DocsVulkan.cs`). |
| Finalizer ordering, double-dispose behavior, staging-pool internal dispose order and fence destruction, and partitioners. | **Source-read only.** These claims are tagged **Unverified** above or are not exercised by the sample. |
| Native entry-point names and VMA imports. | **Source-read.** P/Invoke naming is compared in `docs/PINVOKE_NAMES.md`; no export table was inspected. |

## Naming coverage

| Bucket | Count | Basis |
| --- | ---: | --- |
| Validated against a native name | 4 | Four Vulkan `[LibraryImport]` declarations whose C# names match the registry entry named in the generated summary. |
| Matched by a rule only | 21,161 | Generated symbols accepted by `check_names.py` without an independent native-name value. |
| Exempt, other | 41 | Generated infrastructure and inline-array names. The other four exceptions are the native-validated `vk*` methods. |
| **Denominator** | **21,206** | Generated source symbols. |

The four native-validated declarations are the raw `vk*` methods. None of the 21,161 rule-matched symbols has independent native-name validation; their status is rule conformance only.

The 41 **exempt, other** symbols break down as:

- 1 infrastructure class: `PInvoke`.
- 2 `FunctionTable` structs: `VkInstance.FunctionTable`, `VkDevice.FunctionTable`.
- 10 `Pfn*` function-pointer wrappers, such as `PfnVkAllocationFunction` and `PfnVkVoidFunction`.
- 4 `VxDestroy*` callback structs: `VxDestroyBuffers`, `VxDestroyBufferViews`, `VxDestroyImages`, `VxDestroyImageViews`.
- 24 inline-array or layout helpers: `ByteSize64_16`; seven `Vk*`/`StdVideo*` arrays such as `VkMemoryType_32`; and sixteen primitive arrays such as `byte_16`, `int_6`, `short_4`, and `ushort_128`.

The three buckets sum to 21,206: **4 + 21,161 + 41**. The exception ledger still reports all 45 exceptions because it includes the four native-validated raw methods. **Verified** (`docs/NAMING_TESTS.md`, `docs/PINVOKE_NAMES.md`, `docs/api/vulkan.exceptions.md`).

## Minimal example

Both blocks are copied from [`samples/Docs/DocsVulkan.cs`](../../samples/Docs/DocsVulkan.cs), dedented and with the surrounding `try` and `catch` clauses removed. The first is the body of its `CreateInstance` helper.

```csharp
var createInfo = new Instance.CreateInfo
{
    AppInfo = new VkApplicationInfo { ApiVersion = Vulkan.MakeVersion(1, 0, 0) },
    EnabledExtensions = [],
    EnabledLayers = [],
    Allocator = allocator,
};

return Vulkan.CreateInstance(createInfo);
```

The second runs after a graphics queue family was found on one of the enumerated `PhysicalDevices`.

```csharp
var properties = selected.GetProperties();
var deviceName = VulkanDeviceInfo.GetDeviceName(in properties);
if (string.IsNullOrEmpty(deviceName))
    deviceName = "<unnamed>";

Console.WriteLine($"GPU: {deviceName}");
Console.WriteLine($"device type: {properties.DeviceType}");
Console.WriteLine($"device API version: {VulkanDeviceInfo.FormatApiVersion(properties.ApiVersion)}");
Console.WriteLine($"driver version: {VulkanDeviceInfo.FormatDriverVersion(in properties)}");
```

The full sample also checks the queue family flags and count, the version macros, the extension queries, and the handle identity, plus the `DeviceEx` allocation and mapping paths, descriptor accounting, staging recycling, and the custom `VkAllocator` path described in the Verification map. It catches a missing loader, a failed instance, zero physical devices, and no graphics queue, and prints `SKIPPED: <reason>` with exit 0 in each case. **Verified against the package** (`dotnet build` and `dotnet run`, exit 0).

## Related pages

- [generated types](generated-types.md)
- [interop](interop.md)
- [logging](logging.md)
- [memory](memory.md)
- [sdl](sdl.md)
- [vulkan API](../api/vulkan.md)

## Inferences

No prior Inferred rows existed for this subsystem. The sample converted the `VmaAllocator.VkAllocator` claim by asserting the property is null, and the extended sample converted the `DeviceEx`, descriptor, staging-pool, VMA image, and `VkAllocator` rows above into assertions. The remaining rows need macOS behavior, a deliberately failing function table, or a benchmark.

| Claim | Evidence | Confidence |
| --- | --- | --- |
| Calling a device-level function through `Device.PInvoke` whose pointer was not resolved by `vkGetDeviceProcAddr` dereferences a null function pointer and crashes the process. The generated table casts whatever the loader returns and no member checks it. | `VkDevice.gen.cs` casts every `getProc` result without a null test. The failure mode itself was not exercised. | medium |
| The macOS `VulkanEx` candidate and the packaged `libVulkanEx.dylib` make Homebrew and the SDK optional there. The resolver lists it last, so a system loader still wins when present. | `ImportResolver.cs` candidate order; native package layout. No macOS run. | medium |
| The `DeviceEx` allocator dedicates one `VkDeviceMemory` block per buffer or image, while VMA sub-allocates, so `DeviceEx` suits small or fixed resource counts and VMA suits allocation-heavy scenes. | `DeviceEx.AllocateBuffer` allocates one memory object per buffer and never sub-allocates; no benchmark was run. | medium |
