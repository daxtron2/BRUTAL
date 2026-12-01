# Vulkan Abstractions API

**Namespace:** `Brutal.VulkanApi.Abstractions`
**Library:** `Brutal.Vulkan.Abstractions`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.BRUTAL.Vulkan.Abstractions@2026.10.3`)
**Package differences:** Pinned `Ahwoo.BRUTAL.Vulkan.Abstractions@2026.10.3`: 103 source types and 103 package types, 0 checkout-only, 0 kind mismatches. See [`vulkan.md`](vulkan.md) for the family comparison.

## Hand-written types

### Namespace `Brutal.VulkanApi.Abstractions`

All 103 types in this namespace are hand-written. There is no `Generated/` folder in `Brutal.Vulkan.Abstractions`. **Verified** (`Brutal.Vulkan.Abstractions/` tree; `docs/api/vulkan-abstractions.index.md`).

#### `IAllocator`, `IBufferAllocator`, `IImageAllocator`, `IGlobalAllocator`

```csharp
public interface IAllocator
{
    Device GetDevice();
    VkAllocator? VkAllocator { get; }
    Ptr MapMemory(in AllocationMapInfo allocationMapInfo);
    void UnmapMemory(in AllocationMapInfo allocationMapInfo);
}

public interface IBufferAllocator : IAllocator
{
    BufferAllocationInfo AllocateBuffer(in string name, in VkBufferCreateInfo bufferCreateInfo,
        in AllocationInfo.CreateInfo allocateCreateInfo);
    void FreeAllocation(in BufferAllocationInfo inAllocation);
}

public interface IImageAllocator : IAllocator
{
    ImageAllocationInfo AllocateImage(in string name, in VkImageCreateInfo imageCreateInfo,
        in AllocationInfo.CreateInfo allocateCreateInfo);
    void FreeAllocation(in ImageAllocationInfo inAllocation);
}

public interface IGlobalAllocator : IBufferAllocator, IImageAllocator { }
```

- **Parameters:** Each allocate call takes a debug name, a Vulkan create info, and an allocation create info.
- **Returns:** A record struct or struct that carries the Vulkan handle, size, offset, usage, memory type, and the allocator itself.
- **Behavior:** The interface is the seam between direct allocation (`DeviceEx`) and VMA (`VmaAllocator`). `FreeAllocation` returns both the resource and its memory.
- **Threading or ordering:** Not specified by the interface. `DeviceEx` uses a ref-counting handle for maps.
- **Exceptions:** Implementations throw `InvalidOperationException` when freeing memory from a different allocator; `DeviceEx` also rejects a free while the buffer is mapped.
- **Verified** (`Brutal.Vulkan.Abstractions/Allocator/`, all four interfaces; `Classes/DeviceEx.cs`, `FreeAllocation`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` allocates a `DeviceEx` buffer, asserts a live map makes `FreeAllocation` throw `InvalidOperationException`, and frees it after the last unmap.

#### `AllocationInfo`, `AllocationInfo.CreateInfo`, `MemoryPreference`

```csharp
public readonly record struct AllocationInfo(
    IAllocator Allocator,
    VkDeviceMemory Memory,
    ByteSize AllocSize,
    ByteSize AllocOffset,
    int MemoryTypeIndex,
    nint AllocHandle);

public record struct AllocationInfo.CreateInfo(
    MemoryPreference Preference,
    VkMemoryPropertyFlags RequiredProperties,
    VkMemoryPropertyFlags PreferredProperties,
    float Priority,
    Ptr Next)
{
    public VkMemoryAllocateFlags AllocateFlags { get; set; }
}

public enum MemoryPreference : byte { None, PreferGpu, PreferCpu }
```

- **Behavior:** `CreateInfo.AllocateFlags`, when non-`None`, makes `DeviceEx` chain a `VkMemoryAllocateFlagsInfo` in front of `Next`. `VmaAllocator` ignores it.
- **Verified** (`Brutal.Vulkan.Abstractions/Allocator/Allocation.cs`; `Classes/DeviceEx.cs`, `AllocateMemoryFor`)

#### `BufferAllocationInfo`, `ImageAllocationInfo`

```csharp
public readonly record struct BufferAllocationInfo(
    VkBuffer VkBuffer, ByteSize BufferOffset, ByteSize BufferSize,
    VkBufferUsageFlags Usage, AllocationInfo AllocationInfo) : IMappable;

public struct ImageAllocationInfo
{
    public VkImage Image;
    public VkExtent3D Extent;
    public VkFormat Format;
    public int MipLevels;
    public int ArrayLayers;
    public AllocationInfo MemAllocationInfo;
    public nint AllocHandle { get; }
    public IImageAllocator Allocator { get; }
}
```

- **Behavior:** `BufferAllocationInfo` maps only its own byte range. `ImageAllocationInfo` is a plain mutable struct, and `Allocator` casts the stored `IAllocator`.
- **Verified** (`Brutal.Vulkan.Abstractions/Allocator/IBufferAllocator.cs`; `IImageAllocator.cs`)

#### `IMappable`, `IMappable.MapInfo`, `AllocationMapInfo`, `MappableExtensions`

```csharp
public interface IMappable
{
    AllocationInfo AllocationInfo { get; }
    ByteSize MapSize { get; }
    ByteSize MapOffset { get; }
    public readonly struct MapInfo();
}

public readonly record struct AllocationMapInfo(AllocationInfo AllocationInfo)
{
    public MapRegion Region { get; init; }
    public VkMemoryMapFlags Flags { get; init; }
    public record struct MapKey(Ptr MapPtr, ByteSize MapSize, ByteSize MapOffset);
    public bool IsSubsetOf(MapKey other);
}

public static class MappableExtensions
{
    public static MappedMemory Map<T>(this T mappable) where T : IMappable;
    public static MappedMemory Map<T>(this T mappable, IMappable.MapInfo mapInfo) where T : IMappable;
}
```

- **Behavior:** `Map` validates the offset and size against `MapSize`, expands `VK.WHOLE_SIZE` to the remaining bytes, shifts the region by `MapOffset`, and constructs `MappedMemory`.
- **Exceptions:** `ArgumentException` for an offset beyond the buffer and for data that exceeds it.
- **Verified** (`Brutal.Vulkan.Abstractions/IMappable.cs`)

#### `MappedMemory`, `MapRegion`, `MapInfo`

```csharp
public readonly struct MappedMemory : IDisposable, IEquatable<MappedMemory>
{
    public readonly Ptr MapPtr;
    public MapRegion Region { get; }
    public VkDeviceMemory DeviceMemory { get; }
    public MappedMemory Offset(MapRegion region);
    public MappedMemory Offset(ByteSize bytes);
    public void Unmap();
    public void Flush();
    public void Invalidate();
    public ref T As<T>() where T : unmanaged;
    public Span<byte> AsSpan();
    public Span<T> AsSpan<T>() where T : unmanaged;
    public void Dispose();
    public static MappedMemory Map(AllocationMapInfo allocationMapInfo);
}

public struct MapRegion { public ByteSize Offset { get; init; } public ByteSize Size { get; init; } }
public readonly struct MapInfo(VkDeviceMemory memory) { public readonly VkDeviceMemory Memory; public MapRegion Region { get; init; } public VkMemoryMapFlags Flags { get; init; } }
```

- **Behavior:** The constructor maps through the allocation's allocator. `Offset` creates a sub-view that reuses the parent pointer and refuses to leave the parent range. `Flush` and `Invalidate` submit one `VkMappedMemoryRange` for the region. `Dispose` unmaps.
- **Exceptions:** `ArgumentException` when a cast or sub-range exceeds the mapped region, and an assertion for a zero-size region.
- **Verified** (`Brutal.Vulkan.Abstractions/MappedMemory.cs`; `Extensions/MapInfo.cs`)

#### `BufferEx`, `BufferEx.CreateInfo`, `BufferExExtensions`

```csharp
public readonly struct BufferEx : IDisposable, INullable, IMappable, IBindBuffer
{
    public ref struct CreateInfo
    {
        public required string Name;
        public VkBufferCreateFlags BufferFlags;
        public ByteSize BufferSize;
        public VkBufferUsageFlags BufferUsage;
        public VkSharingMode BufferSharingMode;
        public int BufferQueueFamilyIndexCount;
        public unsafe int* BufferQueueFamilyIndices;
        public Ptr BufferNext { get; set; }
        public MemoryPreference AllocPreference;
        public VkMemoryPropertyFlags AllocRequiredProperties;
        public VkMemoryPropertyFlags AllocPreferredProperties;
        public float AllocPriority;
        public Ptr AllocNext { get; set; }
        public VkMemoryAllocateFlags AllocFlags;
        public unsafe VkBufferCreateInfo BufferCreateInfo { get; set; }
        public AllocationInfo.CreateInfo AllocationInfo { get; set; }
    }
    public readonly IBufferAllocator Allocator;
    public readonly BufferAllocationInfo BufferAllocationInfo;
    public ByteSize BufferSize { get; }
    public ByteSize BindOffset { get; }
    public VkBufferUsageFlags Usage { get; }
    public VkBuffer VkBuffer { get; }
    public VkDeviceMemory VkDeviceMemory { get; }
    public BufferEx(BufferAllocationInfo allocationInfo);
    public VkDeviceAddress GetDeviceAddress();
    public BufferPartitionInfo AsPartition();
    public bool IsNull();
    public void Dispose();
    public static implicit operator BufferPartitionInfo(BufferEx buffer);
}

public static class BufferExExtensions
{
    public static BufferEx CreateBuffer(this IBufferAllocator allocator, BufferEx.CreateInfo createInfo);
}
```

- **Parameters:** `CreateInfo` splits buffer and allocation settings into flat fields and exposes them as `BufferCreateInfo` and `AllocationInfo` properties.
- **Behavior:** The internal constructor allocates through the allocator. `Dispose` frees the allocation. `AsPartition` throws `NullReferenceException` for a null buffer. `IMappable.MapOffset` is zero, deliberately ignoring `BufferOffset`.
- **Exceptions:** `NullReferenceException` from `AsPartition` on a null handle.
- **Verified** (`Brutal.Vulkan.Abstractions/BufferEx.cs`)

#### `ImageEx`, `ImageEx.CreateInfo`, `ImageExExtensions`

```csharp
public readonly struct ImageEx : IDisposable, INullable
{
    public ref struct CreateInfo
    {
        public required string Name;
        public VkImageCreateFlags ImageFlags;
        public VkImageType ImageType;
        public VkFormat ImageFormat;
        public VkExtent3D ImageExtent;
        public int ImageMipLevels;
        public int ImageArrayLayers;
        public VkSampleCountFlags ImageSamples;
        public VkImageTiling ImageTiling;
        public VkImageUsageFlags ImageUsage;
        public VkSharingMode ImageSharingMode;
        public ReadOnlySpan<int> ImageQueueFamilyIndices;
        public VkImageLayout ImageInitialLayout;
        public Ptr ImageNext { get; set; }
        public MemoryPreference AllocPreference;
        public VkMemoryPropertyFlags AllocRequiredProperties;
        public VkMemoryPropertyFlags AllocPreferredProperties;
        public float AllocPriority;
        public Ptr AllocNext { get; set; }
        public VkMemoryAllocateFlags AllocFlags;
        public unsafe VkImageCreateInfo ImageCreateInfo { get; set; }
        public AllocationInfo.CreateInfo AllocationInfo { get; set; }
    }
    public readonly IImageAllocator Allocator;
    public readonly ImageAllocationInfo AllocationInfo;
    public VkImage VkImage { get; }
    public VkDeviceMemory VkDeviceMemory { get; }
    public VkExtent3D Extent { get; }
    public VkFormat Format { get; }
    public int MipLevels { get; }
    public int ArrayLayers { get; }
    public nint UserHandle { get; }
    public int MaxMipLevels { get; }
    public ImageViewEx CreateImageView(VkImageViewType imageViewType, VkImageSubresourceRange subresourceRange, VkAllocator? allocator);
    public VkImageSubresourceRange GetFullRange(VkImageAspectFlags aspectMask);
    public bool IsNull();
    public void Dispose();
}

public static class ImageExExtensions
{
    public static ImageEx CreateImage(this IImageAllocator allocator, ImageEx.CreateInfo createInfo);
}
```

- **Behavior:** Both constructors derive the full subresource range from the allocation's mip and layer counts. `GetFullRange` replaces only the aspect mask. `CreateImageView` creates the view and wraps it in `ImageViewEx`, which owns the view. `Dispose` frees the image allocation, not a view.
- **Verified** (`Brutal.Vulkan.Abstractions/ImageEx.cs`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` allocates and frees a `DeviceEx` image and a VMA image through `CreateImage`, checking the reported extent, format, mip levels, layers, and nonzero allocation size.

#### `ImageViewEx`, `IImageView`, `IImageSubresourceRange`

```csharp
public readonly struct ImageViewEx(Device device, ImageEx image, VkImageView imageView,
    VkImageViewType imageViewType, VkImageSubresourceRange subresourceRange, VkAllocator? allocator)
    : IDisposable, INullable, IImageView, IImageSubresourceRange
{
    public readonly ImageEx Image;
    public readonly VkImageView VkImageView;
    public readonly VkImageViewType Type;
    public readonly VkImageSubresourceRange SubresourceRange;
    public bool IsNull();
    public void Dispose();
    public ImageViewPartitionInfo AsPartition();
    public static implicit operator ImageViewPartitionInfo(ImageViewEx inValue);
}

public interface IImageView { VkImageView VkImageView { get; } }
public interface IImageSubresourceRange
{
    VkImage VkImage { get; }
    VkImageSubresourceRange SubresourceRange { get; }
    VkExtent3D Extent { get; }
}
```

- **Behavior:** `Extent` is computed from the base mip level with a clamp of 1, and depth is 1 for every view type except `_3D`. `Dispose` destroys the view through the device. `AsPartition` returns a full partition and throws `NullReferenceException` when the view is null.
- **Exceptions:** `NullReferenceException` from `AsPartition` on a null view.
- **Verified** (`Brutal.Vulkan.Abstractions/ImageViewEx.cs`; `IImageView.cs`)

#### `IBindBuffer`, `BindBufferExtensions`

```csharp
public interface IBindBuffer
{
    VkBuffer VkBuffer { get; }
    ByteSize BindOffset { get; }
}

public static class BindBufferExtensions
{
    public static void BindVertexBuffer<T>(this CommandBuffer inCommandBuffer, int inBinding, T inBuffer,
        ByteSize inAdditionalOffset = default) where T : IBindBuffer;
    public static void BindVertexBuffers<T>(this CommandBuffer inCommandBuffer, int inFirstBinding, Span<T> inBuffers)
        where T : IBindBuffer;
    public static void BindVertexBuffers<T>(this CommandBuffer inCommandBuffer, int inFirstBinding, Span<T> inBuffers,
        Span<ByteSize> inAdditionalOffsets) where T : IBindBuffer;
    public static void BindIndexBuffer<T>(this CommandBuffer inCommandBuffer, T inBuffer, VkIndexType inIndexType)
        where T : IBindBuffer;
    public static void BindIndexBuffer<T>(this CommandBuffer inCommandBuffer, T inBuffer,
        ByteSize inAdditionalOffset, VkIndexType inIndexType) where T : IBindBuffer;
    public static void DrawIndirect<T>(this CommandBuffer inCommandBuffer, T inBuffer,
        ElementCount inDrawCount, ByteSize inStride) where T : IBindBuffer;
    public static void DrawIndirect<T>(this CommandBuffer inCommandBuffer, T inBuffer,
        ByteSize inAdditionalOffset, ElementCount inDrawCount, ByteSize inStride) where T : IBindBuffer;
}
```

- **Behavior:** Each overload adds `BindOffset` to any additional offset and calls the generated command. The offsets are written into a stack `Span<ByteSize64>`.
- **Exceptions:** `ArgumentException` when `inBuffers` and `inAdditionalOffsets` differ in length.
- **Verified** (`Brutal.Vulkan.Abstractions/IBindBuffer.cs`)

#### `IDescriptorSetWrapper`, `IDescriptorSetLayoutWrapper`

```csharp
public interface IDescriptorSetLayoutWrapper { VkDescriptorSetLayout DescriptorSetLayout { get; } }
public interface IDescriptorSetWrapper : IDescriptorSetLayoutWrapper
{
    VkDescriptorSet DescriptorSet { get; }
    ReadOnlySpan<ByteSize32> DynamicOffsets => [];
}
```

- **Behavior:** A default interface member supplies an empty dynamic-offset span. Bind helpers read the set and offsets through the interface.
- **Verified** (`Brutal.Vulkan.Abstractions/IDescriptorSetWrapper.cs`; `Extensions/DeviceExtensions.cs`, `BindDescriptorSet`)

#### `DescriptorSetLayoutEx`, `DescriptorSetLayoutEx.CreateInfo`, `DescriptorSetLayoutExExtensions`

```csharp
public class DescriptorSetLayoutEx : VulkanHandleWrapper<VkDescriptorSetLayout, VkEmptyTable>,
    IDisposable, IDescriptorSetLayoutWrapper
{
    public Device Device { get; }
    public Dictionary<VkDescriptorType, int> Descriptors { get; }
    public unsafe ref struct CreateInfo { public void* Next; public VkDescriptorSetLayoutCreateFlags Flags; public Span<VkDescriptorSetLayoutBinding> Bindings; }
    public VkDescriptorSetLayout Handle { get; init; }
    public ref VkEmptyTable PInvoke { get; }
    public void Dispose();
    public static implicit operator VkDescriptorSetLayout(DescriptorSetLayoutEx descriptorSetLayout);
}

public static class DescriptorSetLayoutExExtensions
{
    public static DescriptorSetLayoutEx CreateDescriptorSetLayout(this Device device,
        DescriptorSetLayoutEx.CreateInfo createInfo, VkAllocator? allocator);
}
```

- **Behavior:** The constructor tallies `DescriptorCount` per `VkDescriptorType` into `Descriptors`, which `DescriptorPoolEx` uses for accounting. `PInvoke` throws `NotImplementedException` because the table type is empty.
- **Exceptions:** `NotImplementedException` from `PInvoke`.
- **Verified** (`Brutal.Vulkan.Abstractions/DescriptorSetLayoutEx.cs`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` creates a real layout with one uniform-buffer binding, asserts the tally in `Descriptors`, and asserts `PInvoke` throws `NotImplementedException`.

#### `DescriptorPoolEx`, `DescriptorPoolEx.CreateInfo`, `DescriptorPoolEx.PoolSize`, `DescriptorPoolExExtensions`

```csharp
public class DescriptorPoolEx : VulkanHandleWrapper<VkDescriptorPool, VkEmptyTable>, IDisposable
{
    public ref struct CreateInfo { public unsafe void* Next; public int MaxSets; public VkDescriptorPoolCreateFlags Flags; public Span<VkDescriptorPoolSize> PoolSizes; }
    public Device Device { get; }
    public int MaxSets { get; }
    public int RemainingSets { get; private set; }
    public VkDescriptorPoolCreateFlags Flags { get; }
    public record struct PoolSize(VkDescriptorType Type, int InitialCount, int RemainingCount);
    public readonly PoolSize[] PoolSizes;
    public readonly Dictionary<VkDescriptorSet, DescriptorSetLayoutEx> MappedDescriptorSets;
    public VkDescriptorPool Handle { get; init; }
    public ref VkEmptyTable PInvoke { get; }
    public void Dispose();
    public static implicit operator VkDescriptorPool(DescriptorPoolEx descriptorPool);
}

public static class DescriptorPoolExExtensions
{
    public static DescriptorPoolEx CreateDescriptorPool(this Device device, DescriptorPoolEx.CreateInfo createInfo, VkAllocator? allocator);
    public static VkDescriptorSet AllocateDescriptorSet(this Device inDevice, DescriptorPoolEx inDescriptorPool, DescriptorSetLayoutEx inDescriptorSetLayout);
    public static void AllocateDescriptorSets(this Device inDevice, DescriptorPoolEx inDescriptorPool,
        Span<DescriptorSetLayoutEx> inDescriptorSetLayouts, Span<VkDescriptorSet> outDescriptorSets);
    public static void AllocateDescriptorSets(this Device inDevice, DescriptorPoolEx inDescriptorPool,
        DescriptorSetLayoutEx inDescriptorSetLayout, Span<VkDescriptorSet> outDescriptorSets);
    public static void FreeDescriptorSet(this Device inDevice, DescriptorPoolEx inDescriptorPool, VkDescriptorSet inDescriptorSet);
    public static void FreeDescriptorSets(this Device inDevice, DescriptorPoolEx inDescriptorPool, Span<VkDescriptorSet> inDescriptorSets);
}
```

- **Behavior:** Allocation checks and decrements `RemainingSets` and per-type remaining counts before calling Vulkan. Freeing requires `VkDescriptorPoolCreateFlags.FreeDescriptorSetBit`, credits the counts back, and removes the set from `MappedDescriptorSets`. Dispose clears the map and destroys the pool.
- **Exceptions:** `DescriptorPoolOutOfMemoryException` and `DescriptorPoolInvalidOperationException`, and `ArgumentException` when a layout span and set span differ in length.
- **Verified** (`Brutal.Vulkan.Abstractions/DescriptorPoolEx.cs`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` allocates two sets from a `MaxSets = 2` pool, asserts the set and descriptor counts, the `MappedDescriptorSets` entries, and the `DescriptorPoolOutOfMemoryException` on a third allocation, then frees a set and asserts both counts are credited back and the entry removed. `PInvoke` throws `NotImplementedException`.

#### `DescriptorPoolInvalidOperationException`, `DescriptorPoolOutOfMemoryException`

```csharp
public class DescriptorPoolInvalidOperationException(DescriptorPoolEx pool, string message) : InvalidOperationException(message)
{
    public DescriptorPoolEx Pool;
    public static DescriptorPoolInvalidOperationException BadFreeOperation(DescriptorPoolEx pool);
    public static DescriptorPoolInvalidOperationException FreeInvalidDescriptorSet(DescriptorPoolEx pool, VkDescriptorSet descriptorSet);
    public static DescriptorPoolInvalidOperationException DescriptorTypeNotFound(DescriptorPoolEx pool, VkDescriptorType type);
}

public class DescriptorPoolOutOfMemoryException(DescriptorPoolEx pool, string message) : OutOfMemoryException(message)
{
    public DescriptorPoolEx Pool;
    public static DescriptorPoolOutOfMemoryException OutOfSets(DescriptorPoolEx pool, int required);
    public static DescriptorPoolOutOfMemoryException OutOfDescriptors(DescriptorPoolEx pool, VkDescriptorType type, int required);
}
```

- **Behavior:** Both carry the pool that rejected the call. The factories build messages that state the remaining count of sets or of the requested descriptor type.
- **Verified** (`Brutal.Vulkan.Abstractions/DescriptorPoolEx.cs`, both exception types). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` triggers `DescriptorPoolOutOfMemoryException` for an over-limit allocation and `DescriptorPoolInvalidOperationException` for a type absent from the pool, a free without `FreeDescriptorSetBit`, and a repeated free of the same set.

#### `DeviceEx`, `DeviceEx.CreateInfo`

```csharp
public class DeviceEx : Device, IGlobalAllocator
{
    public new ref struct CreateInfo()
    {
        public HashSet<string> Extensions = [];
        public Ptr<VkPhysicalDeviceFeatures> Features = null;
        public ReadOnlySpan<VkDeviceQueueCreateInfo> QueueCreateInfos = [];
        public Ptr Next = null;
        public VkAllocator? Allocator = null;
    }
    public ImageAllocationInfo AllocateImage(in string name, in VkImageCreateInfo imageCreateInfo, in AllocationInfo.CreateInfo allocateCreateInfo);
    public void FreeAllocation(in ImageAllocationInfo inAllocation);
    public unsafe BufferAllocationInfo AllocateBuffer(in string name, in VkBufferCreateInfo bufferCreateInfo, in AllocationInfo.CreateInfo allocateCreateInfo);
    public unsafe void FreeAllocation(in BufferAllocationInfo inAllocation);
    public VkAllocator? VkAllocator { get; }
}
```

- **Parameters:** `CreateInfo` mirrors the fields of `Device.CreateInfo`. The name is applied to the buffer or image and to the memory when it is non-empty.
- **Behavior:** One dedicated `VkDeviceMemory` allocation per resource. `MemoryPreference` is folded into preferred properties: GPU maps to `DeviceLocalBit`, CPU to `HostVisibleBit | HostCoherentBit`. Buffer maps are ref-counted and must be unmapped before free. `CreateDevice` on `PhysicalDevice` is the factory.
- **Exceptions:** `InvalidOperationException` for a foreign allocation, a null map-tracking handle, a second map at a different region, an unmapped unmap, or a free while mapped. `Exception` from `FindMemoryType` when no type matches.
- **Verified** (`Brutal.Vulkan.Abstractions/Classes/DeviceEx.cs`; `Extensions/PhysicalDeviceExtensions.cs`, `CreateDevice`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` creates a `DeviceEx`, asserts `BufferSize` is the requested size while `AllocSize` equals `vkGetBufferMemoryRequirements`, exercises subset and wider second maps, and asserts the `InvalidOperationException` paths for a differing map region and a free while mapped.

#### `SyncObjects`

```csharp
public class SyncObjects(Device inDevice) : IDisposable
{
    public required VkSemaphore ImageReadySemaphore;
    public required VkSemaphore RenderingFinishedSemaphore;
    public required VkFence Fence;
    public required CommandBuffer CommandBuffer;
    public VkCommandPool CommandPool = default;
    public required VkAllocator? Allocator;
    public void Dispose();
}
```

- **Behavior:** Dispose frees the command buffer only when `CommandPool` is set, then destroys the fence and both semaphores through the device and the stored allocator.
- **Verified** (`Brutal.Vulkan.Abstractions/SyncObjects.cs`)

#### `FrameResources`

```csharp
public class FrameResources(Device inDevice) : IDisposable
{
    public int FrameIndex;
    public VkFramebuffer Framebuffer;
    public VkImage ColorImage;
    public bool OwnsColorImage;
    public VkDeviceMemory ColorImageMemory;
    public VkImageView ColorImageView;
    public VkImage DepthImage;
    public VkDeviceMemory DepthImageMemory;
    public VkImageView DepthImageView;
    public VkImage MultisampledImage;
    public VkDeviceMemory MultisampledImageMemory;
    public VkImageView MultisampledImageView;
    public required VkAllocator? Allocator;
    public void Dispose();
}
```

- **Behavior:** Dispose destroys the three views, the color image and memory only when `OwnsColorImage` is set, then the depth and multisampled images with their memory, then the framebuffer. It does not null the fields.
- **Verified** (`Brutal.Vulkan.Abstractions/FrameResources.cs`)

#### `StagingPool`, `StagingPoolExtensions`

```csharp
public class StagingPool : IDisposable
{
    public CommandBuffer NextCommandBuffer();
    public BufferEx AddStagingBuffer(ByteSize value);
    public BufferEx AddStagingBuffer<T>(ElementCount inCount) where T : unmanaged;
    public BufferEx AddStagingBuffer<T>(Span<T> inData) where T : unmanaged;
    public StagingPool Submit();
    public StagingPool Submit(Span<VkSemaphore> waitSemaphores, Span<VkPipelineStageFlags> waitDstStageMask, Span<VkSemaphore> signalSemaphores);
    public bool WaitFor(nint waitTimeout);
    public void Wait();
    public void Dispose();
}

public static class StagingPoolExtensions
{
    public static StagingPool CreateStagingPool(this IBufferAllocator inAllocator, Queue inQueue,
        int inInitialCommandBufferCount, VkCommandBufferLevel inLevel = VkCommandBufferLevel.Primary);
}
```

- **Behavior:** Buffers are pooled by exact `ByteSize`, so a request for an existing size reuses a buffer. `Submit` creates or reuses a fence and submits every command buffer recorded since the last submit. `WaitFor` resets signalled fences, returns submitted staging buffers to their buckets, and rewinds the command pool only when all recorded buffers were submitted.
- **Exceptions:** `Exception` when the command-buffer index passes the allocation count, and `Exception` with the text `WaitForFences failed unexpectedly.` from `Wait`.
- **Verified** (`Brutal.Vulkan.Abstractions/StagingPool.cs`). **Sample-verified against the package**: `samples/Docs/DocsVulkan.cs` records a staging buffer copy, submits, waits, and asserts that the same staging-buffer and command-buffer handles are reused. It also asserts `WaitFor` succeeds with an unsubmitted buffer and that the pool then does not rewind, and a counting allocator shows that `Dispose` frees every live and recycled staging buffer.

#### `VulkanHelpers`, `VulkanHelpers.Api`, `VulkanHelpers.Validation`, `VulkanHelpers.DebugUtilsMessengerCallbacks`

```csharp
public static partial class VulkanHelpers
{
    public static int MaxMipLevels(int width, int height);
    public static int MaxMipLevels(int width, int height, int depth);
    public static int MaxMipLevels(VkExtent3D extent);
    public enum Api { VERSION_1_0, VERSION_1_1, VERSION_1_2, VERSION_1_3, VERSION_1_4 }
    public static class Validation { public static readonly bool IsSupported; }
    public static class DebugUtilsMessengerCallbacks
    {
        public static unsafe Bool32 Quiet(VkDebugUtilsMessageSeverityFlagsEXT messageSeverity,
            VkDebugUtilsMessageTypeFlagsEXT messageTypes, VkDebugUtilsMessengerCallbackDataEXT* pCallbackData,
            void* pUserData);
        public static unsafe Bool32 Default(VkDebugUtilsMessageSeverityFlagsEXT messageSeverity,
            VkDebugUtilsMessageTypeFlagsEXT messageTypes, VkDebugUtilsMessengerCallbackDataEXT* pCallbackData,
            void* pUserData);
        public static unsafe Bool32 Verbose(VkDebugUtilsMessageSeverityFlagsEXT messageSeverity,
            VkDebugUtilsMessageTypeFlagsEXT messageTypes, VkDebugUtilsMessengerCallbackDataEXT* pCallbackData,
            void* pUserData);
    }
    public static void AddPlatformRequiredExtensions(HashSet<string> extensions);
    public static void AddMetalRequiredExtensions(HashSet<string> extensions);
    public static void AddDebugExtensions(HashSet<string> extensions);
    public static void AddSurfaceExtensions(HashSet<string> extensions);
    public static void AddSwapchainExtensions(HashSet<string> extensions);
    public static void AddValidationLayers(HashSet<string> layers);
    public static VkInstanceCreateFlags GetPlatformRequiredInstanceCreateFlags();
    public static string[] GetMandatoryIfSupportedDeviceExtensions();
    public static void AddMandatoryIfSupportedDeviceExtensions(HashSet<string> extensions, PhysicalDevice physicalDevice);
    public static unsafe VkDebugUtilsMessengerCreateInfoEXT BuildDefaultDebugMessengerCreateInfo(PfnVkDebugUtilsMessengerCallbackEXT callback);
    public static bool VerboseLoggingEnabled { get; set; }
}
```

- **Behavior:** `Api` values are packed as `major << 22 | minor << 12`. `MaxMipLevels` is `floor(log2(max dimension)) + 1`. `Validation.IsSupported` enumerates instance layers once in its static constructor and compares UTF-8 bytes. The three callbacks are `[UnmanagedCallersOnly]` and log by severity. `Default` logs info and verbose only when the user-data flag is set, `Verbose` always logs all four levels, and `Quiet` logs only errors and warnings. All three return `false`.
- **Exceptions:** `Validation` propagates loader and P/Invoke failures from its static constructor.
- **Verified** (`Brutal.Vulkan.Abstractions/VulkanHelpers.cs`)

#### `VulkanDeviceInfo`

```csharp
public static class VulkanDeviceInfo
{
    public static unsafe string GetDeviceName(in VkPhysicalDeviceProperties properties);
    public static string GetDeviceName(this PhysicalDevice physicalDevice);
    public static string FormatApiVersion(int version);
    public static string FormatDriverVersion(int vendorId, int version);
    public static string FormatDriverVersion(in VkPhysicalDeviceProperties properties);
}
```

- **Behavior:** `FormatApiVersion` prints `major.minor.patch` and prefixes `variant:` when the variant is non-zero. `FormatDriverVersion` uses NVIDIA's packing for vendor `0x10DE`, Intel's two-part packing on Windows for `0x8086`, and the API packing otherwise. The sample printed `1.4.351` and `617.42.0.0` for an RTX 5080.
- **Verified** (`Brutal.Vulkan.Abstractions/VulkanDeviceInfo.cs`; the run output)

#### `DebugNameExtensions`

```csharp
public static class DebugNameExtensions
{
    [Conditional("DEBUG")]
    public static void SetDebugName<T>(this Device device, T handle, string name) where T : IVulkanHandle;
    [Conditional("DEBUG")]
    public static void SetDebugName<T>(this Device device, T handle, ReadOnlySpan<byte> name) where T : IVulkanHandle;
}
```

- **Behavior:** Both return immediately when `VK_EXT_debug_utils` was not enabled. Names are truncated to 255 bytes plus a NUL, and the byte overload backs off continuation bytes so the prefix stays valid UTF-8.
- **Verified** (`Brutal.Vulkan.Abstractions/DebugNameExtensions.cs`)

#### `ByteSizeExtensions`, `FormatExtensions`

```csharp
public static class ByteSizeExtensions
{
    public static ByteSize AlignUp(this ByteSize value, ByteSize alignment);
    public static bool IsAlignedTo(this ByteSize value, ByteSize alignment);
}

public static class FormatExtensions
{
    public static bool IsDepthFormat(this VkFormat format);
    public static bool IsStencilFormat(this VkFormat format);
    public static bool IsDepthStencilFormat(this VkFormat format);
    public static VkImageAspectFlags GetAspectMask(this VkFormat format);
}
```

- **Behavior:** `AlignUp` returns the value unchanged for a zero alignment and assumes a power of two otherwise. The format checks enumerate the depth and stencil formats explicitly; `GetAspectMask` returns `ColorBit` for every format not in those lists.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/ByteSizeExtensions.cs`; `FormatExtensions.cs`)

#### `Subresources`, `SubresourceExtensions`

```csharp
public static class Subresources
{
    public static VkImageSubresourceRange Full(VkImageAspectFlags aspectMask);
    public static VkImageSubresourceRange Single(VkImageAspectFlags aspectMask, int mipLevel = 0, int arrayLayer = 0);
    public static VkImageSubresourceRange Mips(VkImageAspectFlags aspectMask, int baseMipLevel, int levelCount, int arrayLayer = 0);
    public static VkImageSubresourceRange Layers(VkImageAspectFlags aspectMask, int baseArrayLayer, int layerCount, int mipLevel = 0);
}

public static class SubresourceExtensions
{
    public static VkImageSubresourceLayers ToLayers(this VkImageSubresourceRange range, int mipLevel = 0);
}
```

- **Behavior:** `Full` uses `VK.REMAINING_MIP_LEVELS` and `VK.REMAINING_ARRAY_LAYERS`. `ToLayers` adds the range's `BaseMipLevel` to the relative level and copies the aspect and layer fields.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/SubresourceExtensions.cs`)

#### `CommandBufferExtensions`, `DebugLabelScope`

```csharp
public readonly struct DebugLabelScope(CommandBuffer inCommandBuffer) : IDisposable
{
    public void Dispose();
}

public static class CommandBufferExtensions
{
    public static void Reset(this CommandBuffer inCommandBuffer);
    public static void Begin(this CommandBuffer inCommandBuffer);
    public static void Begin(this CommandBuffer inCommandBuffer, VkCommandBufferUsageFlags usage);
    public static void Begin(this CommandBuffer inCommandBuffer, VkCommandBufferUsageFlags usage,
        VkCommandBufferInheritanceInfo inheritanceInfo);
    public static unsafe void BeginDebugLabel(this CommandBuffer inCommandBuffer,
        in ReadOnlySpan<byte> label, in float4 color);
    public static void BeginDebugLabel(this CommandBuffer inCommandBuffer, string inLabel,
        in float4 inColor = default);
    public static DebugLabelScope DebugScope(this CommandBuffer inCommandBuffer, string inLabel,
        in float4 inColor = default);
    public static void EndDebugLabel(this CommandBuffer inCommandBuffer);
    public static void CopyBuffer(this CommandBuffer inCommandBuffer, VkBuffer inSrcBuffer,
        VkBuffer inDstBuffer, VkBufferCopy inRegion);
    public static void CopyBuffer(this CommandBuffer inCommandBuffer, VkBuffer inSrcBuffer,
        VkBuffer inDstBuffer, ByteSize inSize);
    public static void BindVertexBuffer(this CommandBuffer inCommandBuffer, int inBinding,
        VkBuffer inBuffer, ByteSize inOffset = default);
    public static void PushConstants<T>(this CommandBuffer inCommandBuffer, VkPipelineLayout inLayout,
        VkShaderStageFlags inStageFlags, ByteSize inOffset, T inData) where T : unmanaged;
    public static void PushConstants<T>(this CommandBuffer inCommandBuffer, VkPipelineLayout inLayout,
        VkShaderStageFlags inStageFlags, ByteSize inOffset, ReadOnlySpan<T> inData) where T : unmanaged;
}
```

- **Behavior:** Thin wrappers over the generated command calls. `DebugScope` begins the label and returns a struct whose `Dispose` calls `EndDebugLabel`. String labels are encoded into a 256-byte stack buffer and truncated at 255 bytes plus a terminator, backing off continuation bytes. The byte-span overload requires a null-terminated label. The size overload of `CopyBuffer` uses zero source and destination offsets.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/CommandBufferExtensions.cs`, all members, `MAX_DEBUG_LABEL_LENGTH`)

#### `DisposableExtensions`

```csharp
public static class DisposableExtensions
{
    public static void Dispose<T>(this Span<T> inObjects) where T : IDisposable;
    public static void Dispose<T>(this T[] inObjects) where T : IDisposable;
    public static void Destroy<T>(this IEnumerable<T> inObjects) where T : IDisposable;
}
```

- **Behavior:** Each iterates in order and calls `Dispose`. `Destroy` disposes the enumerator itself as well as the elements.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/DisposableExtensions.cs`)

#### `QueueExtensions`

```csharp
public static class QueueExtensions
{
    public static void Submit(this Queue queue, Span<VkSemaphore> waitSemaphores,
        Span<VkPipelineStageFlags> waitDstStageMask, Span<CommandBuffer> commandBuffers,
        Span<VkSemaphore> signalSemaphores, VkFence fence);
    public static void Submit(this Queue queue, Span<VkSemaphore> waitSemaphores,
        Span<VkPipelineStageFlags> waitDstStageMask, ReadOnlySpan<ulong> waitSemaphoreValues,
        Span<CommandBuffer> commandBuffers, Span<VkSemaphore> signalSemaphores,
        ReadOnlySpan<ulong> signalSemaphoreValues, VkFence fence);
}
```

- **Behavior:** Builds a `VkSubmitInfo` from the spans and forwards to `Queue.Submit`. The second overload chains a `VkTimelineSemaphoreSubmitInfo` with the wait and signal values.
- **Exceptions:** `ArgumentException` when the stage-mask, wait-value, or signal-value span length differs from its semaphore span.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/QueueExtensions.cs`)

#### `PhysicalDeviceExtensions`

```csharp
public static class PhysicalDeviceExtensions
{
    public static DeviceEx CreateDevice(this PhysicalDevice physicalDevice, DeviceEx.CreateInfo createInfo);
    public static VkFormat FindSupportedFormat(this PhysicalDevice physicalDevice, ReadOnlySpan<VkFormat> candidates,
        VkImageTiling tiling, VkFormatFeatureFlags features);
    public static int FindQueueFamily(this PhysicalDevice physicalDevice, VkQueueFlags requiredFlags,
        VkQueueFlags excludedFlags = VkQueueFlags.None);
}
```

- **Behavior:** `FindSupportedFormat` returns the first candidate whose optimal or linear tiling features contain every requested bit, else `VkFormat.Undefined`. `FindQueueFamily` prefers the family with the fewest extra capability bits and skips families that carry an excluded bit.
- **Returns:** `FindQueueFamily` returns `-1` when no family qualifies.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/PhysicalDeviceExtensions.cs`)

#### `DeviceExtensions`

```csharp
public static class DeviceExtensions
{
    public static unsafe VkRenderPass CreateDefaultRenderPass(this Device inDevice, bool sampleColor, bool sampleDepth,
        VkSampleCountFlags sampleCount, VkFormat colorFormat, VkFormat depthFormat, VkFormat resolvedFormat, VkAllocator? allocator);
    public static VkPipelineLayout CreatePipelineLayout(this Device inDevice, ReadOnlySpan<VkDescriptorSetLayout> setLayouts,
        ReadOnlySpan<VkPushConstantRange> pushConstantRanges, VkAllocator? allocator);
    public static unsafe VkPipeline CreateGraphicsPipeline(this Device inDevice, VkPipelineCache inPipelineCache,
        VkGraphicsPipelineCreateInfo inCreateInfo, VkAllocator? allocator);
    public static unsafe VkPipeline CreateComputePipeline(this Device inDevice, VkPipelineCache inPipelineCache,
        VkComputePipelineCreateInfo inCreateInfo, VkAllocator? allocator);
    public static VkDeviceAddress GetBufferDeviceAddress(this Device inDevice, VkBuffer inBuffer);
    public static unsafe CommandBuffer AllocateCommandBuffer(this Device device, VkCommandBufferAllocateInfo createInfo);
    public static unsafe void AllocateCommandBuffers(this Device device, VkCommandBufferAllocateInfo createInfo, Span<CommandBuffer> commandBuffers);
    public static VkDeviceMemory AllocateMemory(this Device inDevice, PhysicalDevice inPhysicalDevice, VkBuffer inBuffer, VkMemoryPropertyFlags inRequiredProperties, VkAllocator? allocator);
    public static VkDeviceMemory AllocateMemory(this Device inDevice, PhysicalDevice inPhysicalDevice, VkImage inImage, VkMemoryPropertyFlags inRequiredProperties, VkAllocator? allocator);
    public static Ptr<T> MapMemory<T>(this Device inDevice, in MapInfo mapInfo) where T : unmanaged;
    public static unsafe Ptr MapMemory(this Device inDevice, in MapInfo mapInfo);
    public static unsafe void WriteMemory<T>(this Device inDevice, Span<T> inSrc, VkDeviceMemory inDstMemory, ByteSize inOffset = default, VkMemoryMapFlags inFlags = VkMemoryMapFlags.None) where T : unmanaged;
    public static unsafe void WriteMemory<T>(this Device inDevice, ReadOnlySpan<T> inSrc, VkDeviceMemory inDstMemory, ByteSize inOffset = default, VkMemoryMapFlags inFlags = VkMemoryMapFlags.None) where T : unmanaged;
    public static void BindDescriptorSet(this CommandBuffer inCommandBuffer, VkPipelineBindPoint inPipelineBindPoint, VkPipelineLayout inLayout, int inSet, VkDescriptorSet inDescriptorSet, Span<ByteSize32> inDynamicOffsets);
    public static unsafe void BindDescriptorSet(this CommandBuffer inCommandBuffer, VkPipelineBindPoint inPipelineBindPoint, VkPipelineLayout inLayout, int inSet, IDescriptorSetWrapper inDescriptorSetWrapper);
    public static VkFence CreateFence(this Device inDevice, VkFenceCreateFlags inCreateFlags, VkAllocator? allocator);
    public static VkResult WaitForFence(this Device inDevice, VkFence inFence, nint inTimeout);
    public static unsafe void FreeCommandBuffers(this VulkanHandleWrapper<VkDevice, VkDevice.FunctionTable> handle, VkCommandPool commandPool, ReadOnlySpan<CommandBuffer> pCommandBuffers);
    public static void ExecuteCommands(this VulkanHandleWrapper<VkCommandBuffer, VkDevice.FunctionTable> handle, ReadOnlySpan<CommandBuffer> pCommandBuffers);
}
```

- **Behavior:** `CreateDefaultRenderPass` builds a color, depth, and optional resolve attachment plus subpass dependencies; multisampling is enabled when `sampleCount` is not `_1Bit`. The pipeline helpers create one pipeline and return the handle. `AllocateCommandBuffer` sets `CommandBufferCount` to 1 before calling. `WriteMemory` maps, copies, and unmaps. The `IDescriptorSetWrapper` bind pins the read-only dynamic offsets and calls the function pointer directly.
- **Exceptions:** `ArgumentException` for an empty command-buffer span, and `ArgumentOutOfRangeException` for a map size of zero that is not `VK.WHOLE_SIZE`.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/DeviceExtensions.cs`)

#### `ShaderModuleExtensions`

```csharp
public static class ShaderModuleExtensions
{
    public static unsafe VkShaderModule FromSpirv(Device device, ReadOnlySpan<byte> bytes, VkAllocator? allocator);
}
```

- **Behavior:** Casts the SPIR-V bytes to `int` and calls `vkCreateShaderModule` with `CodeSize` set to the byte length. It has no `this` modifier, so call it as `ShaderModuleExtensions.FromSpirv(...)`. The bytes must be a multiple of four.
- **Verified** (`Brutal.Vulkan.Abstractions/Extensions/ShaderModuleExtensions.cs`)

#### `InstanceExtensions`

```csharp
public static class InstanceExtensions { }
```

- **Behavior:** Empty type. No hand-written instance extensions exist. **Verified** (`Brutal.Vulkan.Abstractions/Extensions/InstanceExtensions.cs`).

#### `ShaderStages`

```csharp
public class ShaderStages(Device inDevice, Span<VkPipelineShaderStageCreateInfo> inStages, VkAllocator? allocator) : IDisposable
{
    public int Count { get; }
    public void Dispose();
    public static unsafe implicit operator VkPipelineShaderStageCreateInfo*(ShaderStages inValue);
    public static unsafe VkPipelineShaderStageCreateInfo* operator +(ShaderStages inStages, int inValue);
    public Span<VkPipelineShaderStageCreateInfo> Slice(int start);
    public Span<VkPipelineShaderStageCreateInfo> Slice(int start, int length);
}
```

- **Behavior:** Copies the stages into a `NativeList` and destroys each stage's `Module` on `Dispose`, then sets `Count` to zero. The pointer conversions expose the list to pipeline create calls.
- **Exceptions:** `ArgumentOutOfRangeException` for an offset at or past `Count`; slice exceptions come from `NativeList`.
- **Verified** (`Brutal.Vulkan.Abstractions/Shaders/ShaderStages.cs`)

#### `VertexInput` and its supporting types

```csharp
public enum Behavior { None, Normalize, Scale }
public class FixedPointConversionAttribute(Behavior mode) : Attribute { public Behavior Mode; }
public class VertexFormatAttribute(VkFormat format) : Attribute { public VkFormat Format; }

public class VertexInput
{
    public NativeList<VkVertexInputBindingDescription> Bindings;
    public NativeList<VkVertexInputAttributeDescription> Attributes;
    public enum Error { Ok, DuplicateBinding, DuplicateLocation, OffsetExceedsStride, AttributeReferencesNonExistentBinding, BindingHasZeroStride }
    public struct CreateAttributeInfo { public required int LayoutCount; public required VkFormat DefaultFormat; public required VkFormat NormalizedFormat; public required VkFormat ScaledFormat; }
    public class AttributeInfo
    {
        public readonly int Num;
        public readonly ByteSize Stride;
        public ByteSize GetBehaviourStride(Behavior mode);
        public ByteSize GetTotalSize(Behavior mode);
        public VkFormat GetFormat(Behavior mode);
        public static AttributeInfo Make<T>(CreateAttributeInfo info);
    }

    public VertexInput(int bindingCapacity, int attributeCapacity);
    public VertexInput(Span<VkVertexInputBindingDescription> bindings, Span<VkVertexInputAttributeDescription> attributes);
    public void Reset();
    public VertexInput Clone();
    public VertexInput AddBinding(int binding, ByteSize stride, VkVertexInputRate vertexInputRate);
    public VertexInput AddBinding<T>(int binding, VkVertexInputRate vertexInputRate);
    public VertexInput AddBinding(VkVertexInputBindingDescription binding);
    public VertexInput AddAttribute(int location, int binding, VkFormat format, ByteSize offset);
    public VertexInput AddAttribute<T>(int location, int binding, ByteSize offset, Behavior mode);
    public VertexInput AddAttribute(VkVertexInputAttributeDescription attribute);
    public VertexInput AddAttributeBinding<T>(int location, int binding, VkVertexInputRate vertexInputRate, Behavior mode = Behavior.None);
    public VertexInput AddBindingWithAttributes<T>(int firstLocation, int binding, VkVertexInputRate vertexInputRate);
    public VertexInput AddAttributes<T>(int firstLocation, int binding, ByteSize firstOffset);
    public static VertexInput For<TVertex>();
    public static VertexInput For<TVertex, TInstance>();
    public Error Test();
    public VertexInput Check();
    public static int Count(params Type[] types);
    public static int Count(params ReadOnlySpan<Type> types);
    public static unsafe implicit operator VkPipelineVertexInputStateCreateInfo*(VertexInput inValue);
}
```

- **Behavior:** `For<T>` reflects all instance fields of `T`, including non-public ones, maps each field type to a `VkFormat`, and builds bindings and attributes. Static fields are skipped. `[VertexFormat]` overrides the format of one field and `[FixedPointConversion]` selects `Behavior` for small integer or short types. The builder methods return `this` for chaining. `Test` returns `Error.Ok` or the first validation failure it finds, and `Check` throws when `Test` is not `Ok`. `Count` is a binary-compatibility shim over the span overload.
- **Exceptions:** `Check` throws `InvalidOperationException` with the text `Invalid vertex input: <error>`. `AttributeInfo.GetFormat` throws `InvalidOperationException` when the requested behavior has no format.
- **Verified** (`Brutal.Vulkan.Abstractions/VertexInput.cs`, `Test`, `Check`, `AttributeInfo.GetFormat`, `Count`)

#### `Presets` and its nested preset types

`Presets` is a static class holding one nested type per pipeline-state structure. All stored members are `public static readonly` fields unless the table says otherwise. Each nested type is a `struct`, and `Rasterization` also holds two nested static classes.

| Nested type | Stored type | Members |
| --- | --- | --- |
| `VertexInput` | `NativeList<VkPipelineVertexInputStateCreateInfo>` | `None` (one default entry) |
| `BlendState` | `PtrOwner<VkPipelineColorBlendStateCreateInfo>` | `BlendColorAlpha`, `BlendNone`, `BlendAdditive`, `BlendSoftAdditive`, `BlendMultiplicative` |
| `BlendAttachment` | `PtrOwner<VkPipelineColorBlendAttachmentState>` | `BlendNone`, `BlendColorAlpha`, `BlendColorAdditive`, `BlendColorSoftAdditive`, `BlendColorMultiplicative` |
| `DepthStencil` | `PtrOwner<VkPipelineDepthStencilStateCreateInfo>` | `DepthTestWrite`, `DepthTestNoWrite`, `DepthTestWriteStencil`, `DepthNoTestNoWriteStencil`, `NoDepthTest` |
| `InputAssembly` | `PtrOwner<VkPipelineInputAssemblyStateCreateInfo>` | `PointList`, `TriangleList`, `TriangleStrip`, `LineList`, `LineStrip`, `PatchList` |
| `Multisample` | `PtrOwner<VkPipelineMultisampleStateCreateInfo>` | `None` |
| `Rasterization` | `PtrOwner<VkPipelineRasterizationStateCreateInfo>` | `Fill` and `Line` static classes, each with `CullBack`, `CullFront`, `CullNone` |
| `Components` | `PtrOwner<VkComponentMapping>` | `Default` |
| `Entrypoint` | `byte*` | `Main` property and an implicit conversion to `byte*` |
| `ShaderStage` | `VkPipelineShaderStageCreateInfo` | `Make(stage, module)`, `Vertex`, `Fragment`, `Geometry`, `Evaluation`, `Control`, `Compute` |
| `Sampler` | `VkSamplerCreateInfo` | `SamplerLinearClamped`, `SamplerLinearRepeat`, `SamplerAnisotropicClamped`, `SamplerAnisotropicRepeat`, `SamplerPointClamped` (properties, not fields) |

- **Behavior:** Stored presets are `PtrOwner`-held `Vk*CreateInfo` values that can be passed directly wherever a pointer is expected. `Entrypoint.Main` is the `main` UTF-8 entry point, and `ShaderStage` and `Sampler` are factories rather than stored values.
- **Verified** (`Brutal.Vulkan.Abstractions/Presets.cs`)

