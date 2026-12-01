# Brutal.Vulkan API

**Namespace:** `Brutal.VulkanApi`, `Brutal.VulkanApi.Abstractions`, `Brutal.VulkanApi.Vma`
**Library:** `Brutal.Vulkan`, `Brutal.Vulkan.Abstractions`, `Brutal.Vulkan.Vma`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.BRUTAL.Vulkan@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Vulkan@2026.10.3`: 2,903 exported types against 2,782 source types. All 2,782 source types are present with matching kinds and the 121 extras are compiler fixed buffers. `Brutal.Vulkan.Abstractions` matches 103 to 103. `Brutal.Vulkan.Vma` matches all 44 declared types, and its extension block compiles to two additional nested types.

The checkout has no project files, so this page documents the three source folders. **Verified** (no `.sln` or `.csproj` in the repository root). `samples/Docs/DocsVulkan.cs` pins `Ahwoo.BRUTAL.Vulkan@2026.10.3`, `Ahwoo.BRUTAL.Vulkan.Abstractions@2026.10.3`, and `Ahwoo.BRUTAL.Vulkan.Vma@2026.10.3`. Results quoted from running it are verified against those packages, not against this checkout.

The three type counts were re-derived from the package assemblies with `Assembly.GetExportedTypes()` and compared name by name and kind by kind against the generated indexes. The counts and the name diffs are recorded in the Package differences line. **Verified** (the three pinned assemblies; `docs/api/vulkan.index.md`, `vulkan-abstractions.index.md`, `vulkan-vma.index.md`).

## Hand-written types

### Namespace `Brutal.VulkanApi`

#### `Vulkan`

```csharp
public static partial class Vulkan
{
    public static LogCategory Log;
    public static VkGetInstanceProcAddr GetInstanceProcAddr { get; }
    public static Instance CreateInstance(Instance.CreateInfo createInfo);
}
```

- **Parameters:** `createInfo` carries the application info, instance flags, extension and layer name sets, a `pNext` chain, and an optional `VkAllocator`.
- **Returns:** `CreateInstance` returns a live `Instance`.
- **Behavior:** The static constructor loads the native loader, registers a `NativeLibrary.SetDllImportResolver` delegate on the `Brutal.Vulkan` assembly that answers only the import name `vulkan`, and resolves `vkGetInstanceProcAddr` with `NativeLibrary.GetExport(Dll, "vkGetInstanceProcAddr")`. It throws `NullReferenceException` when that export resolves to a null pointer. `CreateInstance` forwards to the internal `Instance` constructor. `Log` is a mutable static field, not a readonly property.
- **Threading or ordering:** The loader and resolver are installed by the type initializer, before any `[LibraryImport]` in the assembly resolves. `Log` can be replaced at any time.
- **Exceptions:** `DllNotFoundException` when no loader candidate loads, surfaced through `TypeInitializationException` on the first `Vulkan` member access. `NullReferenceException` when the loader lacks `vkGetInstanceProcAddr`.
- **Verified** (`Brutal.Vulkan/ImportResolver.cs`, static constructor, `PInvokeDllName`, `LoadVulkanLibrary`, `GetInstanceProcAddr`; `Brutal.Vulkan/Manual/Partials/Vulkan.cs`, `Log`, `CreateInstance`)

Loader search order. Windows calls `NativeLibrary.Load("vulkan-1", assembly, DllImportSearchPath.System32)`. macOS tries `libvulkan.1.dylib`, `/opt/homebrew/lib/libvulkan.1.dylib`, `/usr/local/lib/libvulkan.1.dylib`, then `VulkanEx`. Linux tries `libvulkan.so.1`, then `vulkan`. Other platforms get an empty list and the `DllNotFoundException` names it. **Verified** (`Brutal.Vulkan/ImportResolver.cs`, `LoadVulkanLibrary`, `Candidates` inline in that method).

#### `Instance`

```csharp
public class Instance : VulkanHandleWrapper<VkInstance, VkInstance.FunctionTable>, IDisposable
{
    public unsafe ref struct CreateInfo
    {
        public VkApplicationInfo AppInfo;
        public VkInstanceCreateFlags Flags;
        public HashSet<string> EnabledExtensions;
        public HashSet<string> EnabledLayers;
        public void* Next;
        public VkAllocator? Allocator;
    }

    public readonly PhysicalDevice[] PhysicalDevices;
    public VkInstance Handle { get; init; }
    public ref VkInstance.FunctionTable PInvoke { get; }
    public VkObjectType VkObjectType { get; }
    public IntPtr VkHandle { get; }
    public bool IsNull();
    public bool IsExtensionEnabled(string inExtensionName);
    public void Dispose();
    public static implicit operator VkInstance(Instance instance);
}
```

- **Parameters:** `CreateInfo` is consumed by the internal constructor. Both `HashSet` fields are read with `.Count` and iterated, so they must be non-null.
- **Returns:** `PInvoke` returns a `ref` into the heap copy of the instance function table. `IsExtensionEnabled` returns whether the name was in `EnabledExtensions` at construction.
- **Behavior:** The constructor builds `VkInstanceCreateInfo`, encodes the extension names followed by the layer names into one stack buffer, creates the instance, allocates a `VkInstance.FunctionTable` with `Mem.AllocAndCopy`, and fills `PhysicalDevices` through `EnumeratePhysicalDevicesInternal_Count` and `_Write`.
- **Threading or ordering:** Construction is not thread-safe. `Dispose` is not idempotent and does not clear `Handle`. The finalizer logs a warning, then destroys the instance only when `Allocator` is null, and frees the function-table block.
- **Exceptions:** `VkResultError` from the generated create helper. `NullReferenceException` for a null extension or layer set. `Exception` with the text `Failed to encode extension name to UTF-8` when encoding fails.
- **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, everything above; `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApiEx.gen.cs`, `CreateInstanceInternal`)

#### `PhysicalDevice`

```csharp
public class PhysicalDevice : VulkanHandleWrapper<VkPhysicalDevice, VkInstance.FunctionTable>
{
    public Instance Instance { get; }
    public HashSet<string> ExtensionNames { get; }
    public VkPhysicalDevice Handle { get; init; }
    public ref VkInstance.FunctionTable PInvoke { get; }
    public VkObjectType VkObjectType { get; }
    public IntPtr VkHandle { get; }
    public int GetFirstQueueFamilyWithFlag(VkQueueFlags flag);
    public int FindMemoryType(int memoryTypeFilter, VkMemoryPropertyFlags requiredProperties);
    public int FindMemoryType(int memoryTypeFilter, VkMemoryPropertyFlags requiredProperties,
        VkMemoryPropertyFlags preferredProperties);
    public bool SupportsExtension(ReadOnlySpan<byte> utf8Name);
    public bool SupportsExtension(string extension);
    public Device CreateDevice(Device.CreateInfo createInfo);
    public bool IsNull();
    public static implicit operator VkPhysicalDevice(PhysicalDevice physicalDevice);
}
```

- **Parameters:** `flag` is a single queue capability bit. `memoryTypeFilter` is the `MemoryTypeBits` mask from a memory-requirements query. `utf8Name` is a UTF-8 literal such as `"VK_KHR_swapchain"u8`.
- **Returns:** `GetFirstQueueFamilyWithFlag` returns the first matching family index or `-1`. `FindMemoryType` returns a memory-type index. `SupportsExtension` returns a bool.
- **Behavior:** Extension names are enumerated once into `byte[][]` and decoded to strings only when `ExtensionNames` is read. The two-overload `FindMemoryType` scores preferred-property hits with `BitOperations.PopCount` and returns the first perfect match. `CreateDevice` constructs a `Device`.
- **Exceptions:** `FindMemoryType` throws `Exception` with the text `failed to find suitable memory type!` when no type matches. `ExtensionNames` throws `InvalidOperationException` when the native enumeration fails.
- **Verified** (`Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs`, `ExtensionNamesUtf8`, `ExtensionNames`, `FindMemoryType`, `SupportsExtension`, `CreateDevice`, the exception text)

The members above are all in the hand-written file except `Handle`, `PInvoke`, `VkObjectType`, `VkHandle`, and `IsNull`, which are the wrapper contract. The type is never constructed by callers: `Instance` creates it. **Verified** (`Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs`, `internal PhysicalDevice(Instance, VkPhysicalDevice)`).

#### `Device`

```csharp
public class Device : VulkanHandleWrapper<VkDevice, VkDevice.FunctionTable>, IDisposable
{
    public ref struct CreateInfo()
    {
        public HashSet<string> Extensions = [];
        public Ptr<VkPhysicalDeviceFeatures> Features = null;
        public ReadOnlySpan<VkDeviceQueueCreateInfo> QueueCreateInfos = [];
        public Ptr Next = null;
        public VkAllocator? Allocator = null;
    }

    public PhysicalDevice PhysicalDevice { get; }
    public readonly HashSet<string> EnabledExtensions;
    public VkDevice Handle { get; init; }
    public ref VkDevice.FunctionTable PInvoke { get; }
    public VkObjectType VkObjectType { get; }
    public IntPtr VkHandle { get; }
    public Queue GetQueue(int queueFamilyIndex, int queueIndex);
    public bool IsNull();
    public virtual void Dispose();
    public static implicit operator VkDevice(Device device);
}
```

- **Parameters:** `QueueCreateInfos` is pinned for the create call. `Features` and `Next` are forwarded unchanged.
- **Returns:** `GetQueue` returns a cached `Queue` for the family and index pair.
- **Behavior:** The constructor encodes extension names on the stack, calls `CreateDeviceInternal`, then resolves `vkGetDeviceProcAddr` via `Instance.GetProcAddr` and builds `VkDevice.FunctionTable`. `Dispose` calls `DestroyDeviceInternal`, frees the function-table block, and suppresses finalization. `Dispose` is `virtual`, so `DeviceEx` can inherit.
- **Threading or ordering:** The queue cache is a plain `Dictionary` with no lock. Dispose does not clear `Handle` and is not idempotent. The finalizer only logs a warning and never destroys the device.
- **Exceptions:** `VkResultError` from `CreateDeviceInternal`. `Exception` for a UTF-8 encoding failure.
- **Verified** (`Brutal.Vulkan/Manual/Classes/Device.cs`, everything above; `Brutal.Vulkan/Generated/Extensions/VkInstanceExtensions.gen.cs`, `CreateDeviceInternal`, `GetProcAddr`)

#### `Queue`

```csharp
public class Queue : VulkanHandleWrapper<VkQueue, VkDevice.FunctionTable>
{
    public int Family { get; }
    public int Index { get; }
    public Device Device { get; init; }
    public VkQueue Handle { get; init; }
    public ref VkDevice.FunctionTable PInvoke { get; }
    public void WaitIdle();
    public void BindSparse(ReadOnlySpan<VkBindSparseInfo> inBindInfo, VkFence inFence);
    public void BeginDebugUtilsLabelEXT(VkDebugUtilsLabelEXT inLabelInfo);
    public void EndDebugUtilsLabelEXT();
    public void InsertDebugUtilsLabelEXT(VkDebugUtilsLabelEXT inLabelInfo);
    public void Submit(Span<VkSubmitInfo> inSubmits, VkFence inFence);
    public void Submit2(Span<VkSubmitInfo2> inSubmits, VkFence inFence);
    public VkResult PresentKHR(VkPresentInfoKHR inPresentInfo);
    public bool IsNull();
    public static implicit operator VkQueue(Queue queue);
}
```

- **Parameters:** `inSubmits` is a mutable span because the generated wrapper takes `Span`. `inPresentInfo` is passed by value.
- **Returns:** `PresentKHR` returns the raw `VkResult`. All other methods return `void` and throw through the generated wrapper on mapped error codes.
- **Behavior:** Every member takes the private `_lock` and forwards to the matching internal extension method. `Submit` and `Submit2` do not add a fence when `inFence` is null.
- **Threading or ordering:** The lock serializes hand-written calls on one `Queue` object only. Calls through `PInvoke` bypass it. `Device.GetQueue` returns the same object for the same pair, but two different `Device` instances never share one.
- **Exceptions:** `VkResultError` from the generated submit helpers on mapped error codes.
- **Verified** (`Brutal.Vulkan/Manual/Classes/Queue.cs`, all members; `Brutal.Vulkan/Manual/Classes/Device.cs`, `_queues`)

#### `CommandBuffer`

```csharp
public struct CommandBuffer : VulkanHandleWrapper<VkCommandBuffer, VkDevice.FunctionTable>
{
    public CommandBuffer(Device device, VkCommandBuffer handle);
    public VkCommandBuffer Handle { get; init; }
    public ref VkDevice.FunctionTable PInvoke { get; }
    public VkObjectType VkObjectType { get; }
    public IntPtr VkHandle { get; }
    public bool IsNull();
    public static implicit operator VkCommandBuffer(CommandBuffer commandBuffer);
}
```

- **Parameters:** `device` supplies the shared function-table pointer. `handle` is the native command buffer.
- **Returns:** Not applicable.
- **Behavior:** A value type that copies the device's `Ptr<VkDevice.FunctionTable>`. It owns no native resource, implements no `IDisposable`, and performs no null check on `device`.
- **Threading or ordering:** Copies may be used concurrently only as far as Vulkan permits concurrent recording of distinct command buffers from one pool.
- **Verified** (`Brutal.Vulkan/Manual/Classes/CommandBuffer.cs`)

#### `VulkanHandleWrapper<THandleType, TFunctionTable>`

```csharp
public interface VulkanHandleWrapper<THandleType, TFunctionTable> : IVulkanHandle
    where THandleType : unmanaged, IVulkanHandle
    where TFunctionTable : unmanaged
{
    internal THandleType Handle { get; init; }
    public ref TFunctionTable PInvoke { get; }
}
```

- **Behavior:** A public interface, despite the `Classes/` folder. The generated extension methods are declared on `this VulkanHandleWrapper<VkInstance, VkInstance.FunctionTable>` and similar, so they apply to the classes that implement it. `Handle` is `internal` on the interface and redeclared public on each implementing class.
- **Verified** (`Brutal.Vulkan/Manual/Classes/VulkanHandleWrapper.cs`; `Brutal.Vulkan/Generated/Extensions/VkInstanceExtensions.gen.cs`, `DestroyInstanceInternal`)

#### `IVulkanHandle`

```csharp
public interface IVulkanHandle : INullable
{
    public VkObjectType VkObjectType { get; }
    public nint VkHandle { get; }
}
```

- **Behavior:** Implemented by every generated handle struct. `VmaAllocatorHandle` exposes the same two members but does not declare this interface.
- **Verified** (`Brutal.Vulkan/Manual/Interfaces/IVulkanHandle.cs`; `Brutal.Vulkan/Generated/Handles/VkInstance.gen.cs`, `IVulkanHandle`; `Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `VmaAllocatorHandle`)

#### `VkAllocator`

```csharp
public class VkAllocator(VkAllocationCallbacks callbacks) : IDisposable
{
    public static unsafe implicit operator VkAllocationCallbacks*(VkAllocator? allocator);
    public void Dispose();
}
```

- **Parameters:** `callbacks` is copied into a `PtrOwner<VkAllocationCallbacks>`.
- **Returns:** The implicit conversion returns the copied pointer, or null for a null `VkAllocator`.
- **Behavior:** Dispose frees the copy, so no instance or device created with it may outlive the `VkAllocator`.
- **Threading or ordering:** No synchronization. Disposal order is the caller's responsibility.
- **Verified** (`Brutal.Vulkan/Manual/Classes/VkAllocator.cs`, `ptr`, implicit operator, `Dispose`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` edits the source struct after construction and reads back the unchanged copy, runs the callbacks for a second instance and `DeviceEx`, disposes the allocator last, and asserts the conversion returns null afterwards.

#### `VkResultError`

```csharp
public class VkResultError : Exception
{
    public VkResult Result { get; }
    public VkResultError(VkResult result, string message);
}
```

- **Parameters:** `result` is the failing code. `message` is the text produced by the generated helper.
- **Behavior:** Nothing else is added. The generated internal helpers throw it only for the error codes in their switch and return other results to the caller.
- **Verified** (`Brutal.Vulkan/Manual/Classes/VkResultError.cs`; `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApiEx.gen.cs`, `CreateInstanceInternal`)

#### `VK` hand-written additions

```csharp
public static partial class VK
{
    public const string LAYER_KHRONOS_VALIDATION = "VK_LAYER_KHRONOS_validation";
    public static ReadOnlySpan<byte> LAYER_KHRONOS_VALIDATION_UTF8 { get; }
    public static readonly ByteSize WHOLE_SIZE;
}
```

- **Behavior:** `WHOLE_SIZE` is `ByteSize.Of(unchecked((int)~0UL))`. The UTF-8 member is a property returning a `u8` literal span, which the validation check compares without allocating.
- **Verified** (`Brutal.Vulkan/Manual/Constants/VK.cs`, `WHOLE_SIZE`; `Brutal.Vulkan/Manual/Partials/VK.cs`, the layer constant and UTF-8 property; `Brutal.Vulkan.Abstractions/VulkanHelpers.cs`, `Validation.CheckSupport`)

#### `VkEmptyTable`

```csharp
public struct VkEmptyTable { }
```

- **Behavior:** Placeholder table type for handles that have no function table. `DescriptorSetLayoutEx` and `DescriptorPoolEx` use it and throw `NotImplementedException` from `PInvoke`.
- **Verified** (`Brutal.Vulkan/Manual/Classes/Instance.cs`, top of file; `Brutal.Vulkan.Abstractions/DescriptorSetLayoutEx.cs`, `PInvoke`)

#### Hand-written struct additions

```csharp
public partial struct VkRect2D { public VkRect2D(VkExtent2D extent); public VkRect2D(int width, int height); }
public partial struct VkExtent2D { public VkExtent2D(int width, int height); }
public partial struct VkExtent3D { public VkExtent3D(int width, int height, int depth); }
public partial struct VkOffset2D { public VkOffset2D(int x, int y); }
public partial struct VkOffset3D { public VkOffset3D(int x, int y, int z); }
public partial struct VkClearValue
{
    public static implicit operator VkClearValue(VkClearColorValue color);
    public static implicit operator VkClearValue(VkClearDepthStencilValue depthStencil);
}
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VkTransformMatrixKHR { public float4 X; public float4 Y; public float4 Z; }
public readonly record struct VkFlags(uint Value);
public readonly record struct VkFlags64(ulong Value);
public readonly record struct VkSampleMask(uint Value);
public readonly record struct VkDeviceAddress(ulong Value);
public readonly record struct VkRemoteAddressNV(nint Value);
```

- **Behavior:** The constructors zero the struct first, so every field not passed is zero. The `VkRect2D` constructors set the offset to `(0, 0)`. Each record struct has one implicit conversion from `int`. `VkTransformMatrixKHR` uses `Pack = 1` and represents the 3x4 matrix as three `float4` rows.
- **Verified** (`Brutal.Vulkan/Manual/Partials/`, those files; `Brutal.Vulkan/Manual/Structs/`, those files)

## Hand-written API split

The hand-written surface is split for context size:

- **Vulkan core API (this page, above)** — loader, instance, physical device, device, queue, command buffer, allocator, errors.
- [Vulkan abstractions API](vulkan-abstractions-api.md) — allocator interfaces, buffers, images, staging, descriptors, helpers, and presets.
- [Vulkan abstractions partitioners API](vulkan-abstractions-partitioners-api.md) — buffer, image-view, atlas, quadtree, and texture-array partitioners.
- [Vulkan VMA API](vulkan-vma-api.md) — VMA allocator and extension block.

## Generated bindings

Generator: not recorded. No file under `Brutal.Vulkan/Generated/`, `Brutal.Vulkan.Vma/Generated/`, or the abstractions tree carries a header comment naming a generator. **Verified** (grep for `Generated by` over `Brutal.Vulkan/Generated` returns nothing; the files begin with `namespace` or `global using`).

Native source: the Khronos Vulkan API registry and C headers. The third-party notice names Vulkan-Headers `upstream v1.4.335`, and the generated constants declare `HEADER_VERSION = 357` with `HEADER_VERSION_COMPLETE` equal to `1.4.357`. The two disagree. **Verified** (`Brutal.Vulkan/LICENSES/BRUTAL-VULKAN-THIRD-PARTY-NOTICES.txt`, `Version upstream v1.4.335`; `Brutal.Vulkan/Generated/Constants/VK.gen.cs`, `HEADER_VERSION`, `HEADER_VERSION_COMPLETE`). **Known discrepancy**: the notice version and the header constant version name different patch releases.

The generated tree is 1,928 `.gen.cs` files and 2,782 public types. The hand-written tree in `Brutal.Vulkan` is 24 files under `Manual/` plus `ImportResolver.cs`, `BitFields.cs`, and `AssemblyInfo.cs`. The abstractions package is entirely hand-written. The VMA package has two hand-written files and four generated root files plus generated type folders. **Verified** (file counts from those directories).

| Generated group | Contents | Source |
| --- | --- | --- |
| Constants | `VK` partial with 1,050 `const` fields, including `HEADER_VERSION`, `MAX_MEMORY_TYPES`, `REMAINING_MIP_LEVELS`, `ATTACHMENT_UNUSED`, `QUEUE_FAMILY_EXTERNAL`, and `TRUE`/`FALSE`. | **Verified** (`Brutal.Vulkan/Generated/Constants/VK.gen.cs`) |
| Macros | `Vulkan` partial with `MakeVersion`, `VersionMajor`, `VersionMinor`, `VersionPatch`, and `MakeApiVersion`. The sample checks the first four. | **Verified** (`Brutal.Vulkan/Generated/Macros/Vulkan.gen.cs`; `samples/Docs/DocsVulkan.cs`) |
| Enums | 371 enum files, `[Flags]` where the spec defines a bitmask. Members and values are in the enum appendix. | **Verified** (`Brutal.Vulkan/Generated/Enums/`, 371 `*.gen.cs` files, two of them under `Platforms/`) |
| Structs | 1,486 struct files using explicit layout with named `FieldOffset` values, including video, platform, and `StdVideo` types. Fixed buffers appear as `fixed byte Field[N]`, which compiles to the 121 package-only nested types. | **Verified** (`Brutal.Vulkan/Generated/Structs/`, 1,486 files; `VkPhysicalDeviceProperties.gen.cs`, `DeviceName`; [`vulkan.generated-types.md`](vulkan.generated-types.md)) |
| Handles | 56 `readonly` handle structs with `IVulkanHandle` and `NullHandle`. Dispatchable handles declare a nested `FunctionTable`; `VkInstance.FunctionTable` takes `VkGetInstanceProcAddr`, `VkDevice.FunctionTable` takes `VkGetDeviceProcAddr`, and each table assigns every field from a UTF-8 name literal. Non-dispatchable handles such as `VkDescriptorSetLayout` have no table. | **Verified** (`Brutal.Vulkan/Generated/Handles/`, 56 files; `VkInstance.gen.cs`, `FunctionTable`; `VkDescriptorSetLayout.gen.cs`, no table) |
| Function pointers | Unmanaged function-pointer wrapper structs such as `VkGetInstanceProcAddr`, `PfnVkVoidFunction`, `PfnVkAllocationFunction`, and the debug callbacks, each with an `Invoke` field and an explicit cast from `PfnVkVoidFunction`. | **Verified** (`Brutal.Vulkan/Generated/Functions.gen.cs`) |
| Extensions | `VkInstanceExtensions` and `VkDeviceExtensions` with internal forwarding methods and public `_Count` and `_Write` helpers for two-call queries, plus six platform extension files under `Platforms/`. | **Verified** (`Brutal.Vulkan/Generated/Extensions/`, eight `*.gen.cs` files) |
| Instance P/Invoke | Four `[LibraryImport("vulkan")]` declarations in `Vulkan.PInvoke`: `vkCreateInstance`, `vkEnumerateInstanceExtensionProperties`, `vkEnumerateInstanceLayerProperties`, `vkEnumerateInstanceVersion`. | **Verified** (`Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs`, four imports) |
| Wrapper helpers | `VulkanApiEx` with internal `*Internal` wrappers that convert `VkResult` errors to `VkResultError`. | **Verified** (`Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApiEx.gen.cs`, `CreateInstanceInternal`) |
| Inline arrays | Structs such as `byte_16`, `VkMemoryType_32`, and `VkPhysicalDevice_32` used for fixed-size array fields. Names that add a numeric suffix are listed in the naming exceptions. | **Verified** (`Brutal.Vulkan/Generated/InlineArrays.gen.cs`; [`vulkan.exceptions.md`](vulkan.exceptions.md)) |
| Global aliases | `global using` aliases that map promoted or vendor-suffixed types to their canonical type, for example `VkAccelerationStructureCreateFlagsKHR` to `VkFlags`. | **Verified** (`Brutal.Vulkan/Generated/Globals.gen.cs`) |

Naming rule coverage for the generated tree is 21,161 of 21,206 symbols (99.79%). The 45 exceptions are 41 generated inline-array and infrastructure names and 4 raw `vk` P/Invoke declarations. **Verified** (`docs/api/vulkan.exceptions.md`, header and table; re-ran `python docs/tools/check_names.py Brutal.Vulkan`, which printed `45 exceptions; coverage 21161/21206 (99.79%)`).

Both generated bindings and indexes share one scanner limitation: `docs/tools/symbol_index.cs` parses with `LanguageVersion.Preview` and no platform preprocessor symbols, so inactive `#if` branches are omitted. **Verified** (`docs/tools/symbol_index.cs`, `new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: defines)`).

## Skipped public types

Rows give the reason a type has no entry above. The complete machine-generated list of every public type is in the index files at the bottom of this page.

| Type | Reason |
| --- | --- |
| Generated declarations in `Brutal.Vulkan` | The index lists 2,782 public types. The hand-written ones have entries above; the rest are generated from the Vulkan registry and are listed in the index with kind, namespace, arity, and file. The enum appendix lists every member value. |
| 121 compiler fixed buffers | Nested compiler output for `fixed byte` fields. They have no source declaration and are listed in [`vulkan.generated-types.md`](vulkan.generated-types.md). |
| `VulkanHandleWrapper<THandleType, TFunctionTable>` implementers (`Instance`, `PhysicalDevice`, `Device`, `Queue`, `CommandBuffer`, `DescriptorPoolEx`, `DescriptorSetLayoutEx`) | The core implementers are above; the descriptor implementers are in [`vulkan-abstractions-api.md`](vulkan-abstractions-api.md). The interface is documented once. |
| `VkInstance.FunctionTable`, `VkDevice.FunctionTable`, and the other 54 `FunctionTable` structs | Generated per-handle tables. The mechanism is documented in the generated bindings table and the concept page. |
| `Vma` and `Vma.PInvoke` | Generated VMA import container with 73 `[LibraryImport("vma")]` declarations. The import name and native delivery are covered in the concept page. |
| `VmaAllocatorEx` | Generated extension block. It has an entry in [`vulkan-vma-api.md`](vulkan-vma-api.md) because it is the only extension block in the three packages. |
| Generated VMA structs and enums (`VmaAllocationCreateInfo`, `VmaAllocationInfo`, `VmaBudget`, `VmaStatistics`, `VmaTotalStatistics`, the flag enums) | Generated from the VMA headers. The index and enum appendix carry the complete lists. |

## Full type index

[`vulkan.index.md`](vulkan.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Vulkan --output docs/api/vulkan.index.md --enums-output docs/api/vulkan.enums.md`.

Full enum member list with values: [`vulkan.enums.md`](vulkan.enums.md).

[`vulkan-abstractions.index.md`](vulkan-abstractions.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Vulkan.Abstractions --output docs/api/vulkan-abstractions.index.md --enums-output docs/api/vulkan-abstractions.enums.md`.

Full enum member list with values: [`vulkan-abstractions.enums.md`](vulkan-abstractions.enums.md).

[`vulkan-vma.index.md`](vulkan-vma.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Vulkan.Vma --output docs/api/vulkan-vma.index.md --enums-output docs/api/vulkan-vma.enums.md`.

Full enum member list with values: [`vulkan-vma.enums.md`](vulkan-vma.enums.md).

Package-only generated types: [`vulkan.generated-types.md`](vulkan.generated-types.md) and [`vulkan-vma.generated-types.md`](vulkan-vma.generated-types.md). Naming exceptions: [`vulkan.exceptions.md`](vulkan.exceptions.md).

## Inferences

No prior Inferred rows existed for this subsystem. Each row below is kept for `docs/INFERENCES.md` because no deterministic sample can decide it.

| Claim | Evidence | Confidence |
| --- | --- | --- |
| A missing entry in a handle's `FunctionTable` is null, and invoking it crashes rather than throwing a managed exception. The generated constructor casts every loader result without a null test. | `VkInstance.gen.cs` and `VkDevice.gen.cs` `FunctionTable` constructors; no null check anywhere in the generated wrappers. | medium |
| `DeviceEx` is intended for small or fixed resource counts and `VmaAllocator` for allocation-heavy scenes, because `DeviceEx` dedicates one `VkDeviceMemory` per resource. | `DeviceEx.AllocateBuffer` allocates one memory object per buffer and never sub-allocates. No benchmark was run. | medium |
| The `HEADER_VERSION` of 357 reflects a newer registry snapshot than the `v1.4.335` named in the license notice, and the notice was not regenerated. | Constant and notice disagree; no generator metadata records the snapshot. | low |
