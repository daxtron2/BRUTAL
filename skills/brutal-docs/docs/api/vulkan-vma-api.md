# Vulkan VMA API

**Namespace:** `Brutal.VulkanApi.Vma`
**Library:** `Brutal.Vulkan.Vma`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.BRUTAL.Vulkan.Vma@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Vulkan.Vma@2026.10.3`: 44 source types and 44 comparison package types, 0 checkout-only, 0 kind mismatches. The extension block compiles to two additional nested compiler types.

## Hand-written types

### Namespace `Brutal.VulkanApi.Vma`

#### `IVmaAllocator`

```csharp
public interface IVmaAllocator
{
    public VmaAllocatorHandle VkHandle { get; }
}
```

- **Behavior:** The extension block `VmaAllocatorEx` is declared over this interface, so it applies to any wrapper that exposes a raw handle.
- **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `IVmaAllocator`; `Brutal.Vulkan.Vma/Generated/VmaAllocatorEx.gen.cs`, `extension<T>(T allocator) where T : IVmaAllocator`)

#### `VmaAllocatorHandle`

```csharp
public readonly struct VmaAllocatorHandle(nint handle)
{
    public VkObjectType VkObjectType { get; }
    public IntPtr VkHandle { get; }
    public bool IsNull();
}
```

- **Behavior:** `VkObjectType` always returns `VkObjectType.Unknown`. `IsNull` checks for a zero pointer. The generated `vma*` imports take this type directly, so no conversion is needed at the call site.
- **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `VmaAllocatorHandle`; `Brutal.Vulkan.Vma/Generated/Vma.gen.cs`, imports take `VmaAllocatorHandle`)

#### `VmaAllocator`

```csharp
public partial class VmaAllocator(Device device, VmaAllocatorHandle inHandle)
    : IVmaAllocator, IImageAllocator, IBufferAllocator
{
    public VmaAllocatorHandle VkHandle { get; }
    public VkAllocator? VkAllocator { get; }
    public Device GetDevice();
    public unsafe Ptr MapMemory(in AllocationMapInfo allocationMapInfo);
    public unsafe void UnmapMemory(in AllocationMapInfo allocationMapInfo);
    public BufferAllocationInfo AllocateBuffer(in VkBufferCreateInfo bufferCreateInfo, in AllocationInfo.CreateInfo allocateCreateInfo);
    public BufferAllocationInfo AllocateBuffer(in string name, in VkBufferCreateInfo bufferCreateInfo, in AllocationInfo.CreateInfo allocateCreateInfo);
    public void FreeAllocation(in BufferAllocationInfo inAllocation);
    public ImageAllocationInfo AllocateImage(in VkImageCreateInfo imageCreateInfo, in AllocationInfo.CreateInfo allocateCreateInfo);
    public ImageAllocationInfo AllocateImage(in string name, in VkImageCreateInfo imageCreateInfo, in AllocationInfo.CreateInfo allocateCreateInfo);
    public void FreeAllocation(in ImageAllocationInfo inAllocation);
}
```

- **Parameters:** The device supplies debug names through `SetDebugName` when the name is non-empty.
- **Behavior:** `AllocationInfo.CreateInfo` maps to VMA as follows: `PreferGpu` becomes `VmaMemoryUsage.AutoPreferDevice`, `PreferCpu` becomes `VmaMemoryUsage.Auto` plus `HostAccessRandomBit`, and a required host-visible or host-coherent bit adds `HostAccessRandomBit`. `PreferredProperties` become `PreferredFlags`, and `MemoryTypeBits` stays zero so VMA derives it. Freeing calls `vmaDestroyBuffer` or `vmaDestroyImage`.
- **Threading or ordering:** No synchronization is added. The caller's `VmaAllocatorCreateInfo.Flags` are forwarded unchanged, so `ExternallySynchronizedBit` is the caller's decision.
- **Exceptions:** `Exception` with `Vma Failed to create buffer` or `Vma Failed to create image` on a non-success result, `Exception` with `Failed to map memory` on a map failure, and `InvalidOperationException` for a foreign allocator or a null memory handle.
- **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, `ConvertInfo`, allocate and free overloads, `MapMemory`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` allocates and frees both a VMA buffer and a VMA image through `ImageEx`, checking the image extent, format, mip levels, layers, and nonzero allocation size.

The class does not implement `IDisposable`. Destroy it with `device.DestroyVmaAllocator(allocator)` or `Vma.PInvoke.vmaDestroyAllocator(handle)`. **Verified** (`Brutal.Vulkan.Vma/Manual/VmaAllocator.cs`, class declaration; `VmaDeviceExtensions.cs`, `DestroyVmaAllocator`).

#### `VmaDeviceExtensions`

```csharp
public static class VmaDeviceExtensions
{
    public static VmaAllocator CreateVmaAllocator(this Device device, VmaAllocatorCreateInfo pCreateInfo);
    public static unsafe VmaAllocatorHandle CreateVmaAllocatorHandle(this Device device, VmaAllocatorCreateInfo pCreateInfo);
    public static void DestroyVmaAllocator(this Device device, VmaAllocator allocator);
}
```

- **Parameters:** `pCreateInfo` is passed by value and mutated in the handle factory.
- **Behavior:** The factory fills `Instance` from `device.PhysicalDevice.Instance.Handle` when it is null, copies the caller's `PVulkanFunctions` or starts from `default`, fills `VkGetInstanceProcAddr` and `VkGetDeviceProcAddr` when their pointers are null, points the create info at that copy, and calls `vmaCreateAllocator`. A non-success result throws `Exception` with `Failed to create VmaAllocator`.
- **Exceptions:** `Exception` on allocator creation failure.
- **Verified** (`Brutal.Vulkan.Vma/Manual/VmaDeviceExtensions.cs`)

#### `VmaAllocatorEx` (generated extension block)

`VmaAllocatorEx` is generated, not hand-written, and is recorded here because it is the only extension block in the three packages. It declares one `extension<T>(T allocator) where T : IVmaAllocator` block with 71 public methods, such as `GetAllocatorInfo`, `GetPhysicalDeviceProperties`, `SetCurrentFrameIndex`, `CalculateStatistics`, `GetHeapBudgets`, `CreateBuffer`, `CreateImage`, `DestroyBuffer`, `DestroyImage`, `MapMemory`, `UnmapMemory`, `FlushAllocations`, `InvalidateAllocations`, `BeginDefragmentation`, `CreateVirtualBlock`, `VirtualAllocate`, `VirtualFree`, and `BuildStatsString`. Each forwards to the matching `Vma.PInvoke.vma*` import. **Verified** (`Brutal.Vulkan.Vma/Generated/VmaAllocatorEx.gen.cs`, one `extension<T>` block and 71 public members; `Brutal.Vulkan.Vma/Generated/Vma.gen.cs`, 73 imports).

