# Vulkan Abstractions Partitioners API

**Namespace:** `Brutal.VulkanApi.Abstractions`
**Library:** `Brutal.Vulkan.Abstractions`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.BRUTAL.Vulkan.Abstractions@2026.10.3`)
**Package differences:** Same package comparison as [`vulkan-abstractions-api.md`](vulkan-abstractions-api.md): 103/103 types, 0 checkout-only.

## Hand-written types

#### `IBufferPartitioner`, `IRecycleBufferPartitioner`, `BufferPartitionerExtensions`

```csharp
public interface IBufferPartitioner
{
    BufferPartitionInfo BackingPartition { get; set; }
    void Reset(BufferPartitionInfo info);
    bool TryCreatePartition(BufferPartitionInfo.CreateInfo createInfo, out BufferPartitionInfo partition);
}

public interface IRecycleBufferPartitioner : IBufferPartitioner
{
    void FreePartition(in BufferPartitionInfo inAllocation);
}

public static class BufferPartitionerExtensions
{
    public static BufferPartitionInfo CreatePartition<T>(this T partitioner, ByteSize size) where T : IBufferPartitioner;
    public static void Reset(this IBufferPartitioner partitioner);
}
```

- **Behavior:** `Reset` clears the partitioner and invalidates every outstanding partition. `Reset(partitioner)` resets from the current `BackingPartition`. `CreatePartition` throws when the partitioner rejects the request.
- **Exceptions:** `OutOfMemoryException` with the text `Failed to create partition`.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Buffer/IBufferPartitioner.cs`, `CreatePartition`, `Reset`)

#### `BufferPartitionInfo`, `BufferPartitionInfo.CreateInfo`

```csharp
public readonly record struct BufferPartitionInfo(
    IBufferPartitioner? Partitioner,
    BufferAllocationInfo BufferInfo,
    ByteSize PartitionOffset,
    ByteSize PartitionSize
) : IMappable, IBindBuffer
{
    public record struct CreateInfo(ByteSize Size);
    public VkBuffer VkBuffer { get; }
    public ByteSize BindOffset { get; }
    public ByteSize MemoryOffset { get; }
    public bool IsFullPartition { get; }
    public static BufferPartitionInfo FullPartition(BufferAllocationInfo bufferAllocationInfo);
    public void Free();
}
```

- **Behavior:** `BindOffset` is the buffer offset plus the partition offset. `MemoryOffset` adds the allocation offset. `Free` routes to the recycling partitioner, frees the whole allocation for a full partition, and does nothing for a non-recycling partitioner.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Buffer/BufferPartitionInfo.cs`)

#### `LinearBufferPartitioner`

```csharp
public class LinearBufferPartitioner : IBufferPartitioner, ISize
{
    public LinearBufferPartitioner(BufferPartitionInfo backingPartition, ByteSize alignment = default);
    public BufferPartitionInfo BackingPartition { get; set; }
    public ByteSize Capacity { get; }
    public ByteSize CurrentOffset { get; private set; }
    public readonly ByteSize Alignment;
    public ByteSize FreeSpace { get; }
    public bool TryCreatePartition(BufferPartitionInfo.CreateInfo info, out BufferPartitionInfo partition);
    public void Reset(BufferPartitionInfo info);
    public static ByteSize GetAlignedOffset(ByteSize alignment, ByteSize offset);
}
```

- **Behavior:** Bump allocation with optional alignment. `TryCreatePartition` aligns the requested size, returns false when the padded size would exceed `Capacity`, and otherwise advances `CurrentOffset`. Space returns only through `Reset`, because the type is not a recycling partitioner.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Buffer/LinearBufferPartitioner.cs`, `TryCreatePartition`, `GetAlignedOffset`)

#### `BinaryTreeBufferPartitioner`, `BinaryTreeBufferPartitioner.Range`

```csharp
public class BinaryTreeBufferPartitioner : IRecycleBufferPartitioner, ISize
{
    public readonly record struct Range(ByteSize Offset, ByteSize Size);
    public BinaryTreeBufferPartitioner(BufferPartitionInfo backingPartition,
        ByteSize maxElementSize = default, ByteSize minElementSize = default);
    public BufferPartitionInfo BackingPartition { get; set; }
    public ByteSize Capacity { get; }
    public ByteSize MaxElementSize { get; }
    public ByteSize MinElementSize { get; }
    public int Count { get; }
    public ByteSize FreeSpace { get; }
    public bool TryCreatePartition(BufferPartitionInfo.CreateInfo createInfo, out BufferPartitionInfo partition);
    public void FreePartition(in BufferPartitionInfo inAllocation);
    public int Alloc(ByteSize size);
    public bool Free(int id);
    public Range GetRange(int id);
    public void Cleanup();
    public void Reset(BufferPartitionInfo info);
}
```

- **Behavior:** Best-fit allocation over a binary tree of free ranges, rounded up to a power of two and clamped to `[MinElementSize, MaxElementSize]`. The backing size must be a power of two. `Alloc` and `Free` expose the raw node ids used by the record-based overloads.
- **Exceptions:** `ArgumentException` from `FreePartition` when the partition offset does not match a live block, and from `Initialize` for a non-power-of-two backing size or element sizes.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Buffer/BinaryTreeBufferPartitioner.cs`, constructor, `Alloc`, `FreePartition`)

#### `IImageViewPartitioner`, `IRecycleImageViewPartitioner`, `ImageViewPartitionerExtensions`

```csharp
public interface IImageViewPartitioner
{
    ImageViewPartitionInfo BackingPartition { get; protected set; }
    void Reset(ImageViewPartitionInfo info);
    bool TryCreatePartition(ImageViewPartitionInfo.CreateInfo createInfo, out ImageViewPartitionInfo partition);
}

public interface IRecycleImageViewPartitioner : IImageViewPartitioner
{
    void FreePartition(in ImageViewPartitionInfo inAllocation);
}

public static class ImageViewPartitionerExtensions
{
    public static ImageViewPartitionInfo CreatePartition<T>(this T partitioner,
        ImageViewPartitionInfo.CreateInfo createInfo) where T : IImageViewPartitioner;
}
```

- **Behavior:** The interface declares `BackingPartition` with a public getter and a protected setter. All three image partitioners implement it with a public `get; set;`. `ImageViewPartitionerExtensions.CreatePartition` throws when no partition is available.
- **Exceptions:** `OutOfMemoryException` with the text `Failed to create partition` from `CreatePartition`.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Image/IImageViewPartitioner.cs`, `CreatePartition`; `Atlas2DPartitioner.cs`, `QuadTreePartitioner.cs`, `TextureArrayPartitioner.cs`, `BackingPartition`)

#### `ImageViewPartitionInfo`, `ImageViewPartitionInfo.CreateInfo`

```csharp
public readonly record struct ImageViewPartitionInfo(
    ImageViewEx ImageView, int ArrayCount, int ArrayOffset,
    VkExtent3D Extent, VkOffset3D Offset, IImageViewPartitioner? Partitioner)
{
    public record struct CreateInfo(VkExtent3D Extent, int LayerCount);
    public bool IsFullPartition { get; }
    public ImageEx Image { get; }
    public VkImage VkImage { get; }
    public VkImageSubresourceRange LocalSubresourceRange { get; }
    public void Free();
    public float3 GetNormalizedOffset();
    public float3 GetNormalizedExtent();
}
```

- **Behavior:** `LocalSubresourceRange` shifts the view's range by `ArrayOffset` and replaces the layer count. The normalized helpers divide the offset and extent by the image extent for UV mapping. `Free` is a no-op for a full partition or a non-recycling partitioner.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Image/ImageViewPartitionInfo.cs`)

#### `ImageStagingRange`

```csharp
public struct ImageStagingRange
{
    public VkImage Image;
    public VkImageSubresourceRange SubresourceRange;
    public VkOffset3D Offset;
    public VkExtent3D Extent;
    public int MipLevels { get; }
    public static ImageStagingRange FromImage(VkImage image, VkExtent3D extent3D, VkImageSubresourceRange subresourceRange);
    public static ImageStagingRange FromPartition(ImageViewPartitionInfo subImage);
}
```

- **Behavior:** `MipLevels` reports `SubresourceRange.LevelCount`. `FromImage` sets a zero offset. `FromPartition` copies the partition's image, local range, offset, and extent.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Image/ImageStagingRange.cs`)

#### `Atlas2DPartitioner`

```csharp
public class Atlas2DPartitioner : IRecycleImageViewPartitioner, ISize2D
{
    public ImageViewPartitionInfo BackingPartition { get; set; }
    public int AtlasSize { get; }
    public int Width { get; }
    public int Height { get; }
    public Atlas2DPartitioner(ImageViewPartitionInfo backingPartition);
    public bool TryCreatePartition(ImageViewPartitionInfo.CreateInfo createInfo, out ImageViewPartitionInfo partition);
    public void FreePartition(in ImageViewPartitionInfo inAllocation);
    public void Reset(ImageViewPartitionInfo info);
}
```

- **Behavior:** Splits the atlas into rows sized by texture size and packs equal-sized textures into the matching row. Each row keeps a free-list index pool. `AtlasSize` is the backing image width, and `Width` and `Height` both report it.
- **Exceptions:** `ArgumentException` when the requested extent has a depth other than 1 or a layer count other than 1.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Image/Atlas2DPartitioner.cs`, constructor, `TryCreatePartition`)

#### `QuadTreePartitioner`, `QuadTreePartitioner.Rect`

```csharp
public class QuadTreePartitioner : IRecycleImageViewPartitioner, ISize2D
{
    public readonly record struct Rect(int X, int Y, int Size);
    public QuadTreePartitioner(ImageViewPartitionInfo backingPartition, int maxElementSize = 0, int minElementSize = 1);
    public ImageViewPartitionInfo BackingPartition { get; set; }
    public int TotalSize { get; }
    public int MaxElementSize { get; }
    public int MinElementSize { get; }
    public int Count { get; }
    public int Width { get; }
    public int Height { get; }
    public bool TryCreatePartition(ImageViewPartitionInfo.CreateInfo createInfo, out ImageViewPartitionInfo partition);
    public void FreePartition(in ImageViewPartitionInfo inAllocation);
    public int Alloc(int size);
    public bool Free(int id);
    public Rect GetRect(int id);
    public int GetSize(int id);
    public void Cleanup();
    public void Reset(ImageViewPartitionInfo info);
}
```

- **Behavior:** Square power-of-two sub-image allocation with best-fit selection over a quadtree. A `maxElementSize` of 0 accepts the whole atlas size.
- **Exceptions:** `ArgumentException` when the backing extent has a depth other than 1, is not square, or its size or element sizes are not powers of two.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Image/QuadTreePartitioner.cs`, `Initialize`)

#### `TextureArrayPartitioner`

```csharp
public class TextureArrayPartitioner : IRecycleImageViewPartitioner
{
    public ImageViewPartitionInfo BackingPartition { get; set; }
    public int TotalSlots { get; }
    public TextureArrayPartitioner(ImageViewPartitionInfo backingPartition);
    public bool TryCreatePartition(ImageViewPartitionInfo.CreateInfo createInfo, out ImageViewPartitionInfo partition);
    public bool TryAllocateSlot(out int slot);
    public void FreePartition(in ImageViewPartitionInfo inAllocation);
    public void FreeSlot(int slot);
    public void Reset(ImageViewPartitionInfo info);
}
```

- **Behavior:** Hands out array layers of the backing view. `TotalSlots` is the view's layer count. `TryAllocateSlot` returns the layer index without building a partition.
- **Verified** (`Brutal.Vulkan.Abstractions/Partitioner/Image/TextureArrayPartitioner.cs`)

