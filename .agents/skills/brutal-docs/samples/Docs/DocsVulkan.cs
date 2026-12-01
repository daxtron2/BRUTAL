/*
 * DocsVulkan
 *
 * Exercises the hand-written Vulkan layer against the pinned package: the loader and import
 * resolver, instance creation, physical-device enumeration, queue-family lookup, device
 * properties, a logical device and queue, a command pool and command buffer, one VMA
 * allocation, and the version packing helpers. Prints SKIPPED and exits 0 when the loader,
 * an instance, a physical device, or a graphics queue family is unavailable.
 * This is a headless check. It creates no window or surface.
 *
 * Beyond the core path it also checks the Abstractions allocators against real native calls:
 * DeviceEx buffer and image allocation, map ref-counting and free-while-mapped rejection,
 * alignment-sized memory, descriptor-pool accounting and its typed exceptions, descriptor
 * PInvoke stubs, staging-pool recording, fence and buffer recycling, staging-pool disposal,
 * VMA image allocation, and a custom VkAllocator used for a second instance and device.
 */

#:property AllowUnsafeBlocks=true
#:package Ahwoo.BRUTAL.Vulkan@2026.10.3
#:package Ahwoo.BRUTAL.Vulkan.Abstractions@2026.10.3
#:package Ahwoo.BRUTAL.Vulkan.Vma@2026.10.3

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Brutal;
using Brutal.Pointers;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using Brutal.VulkanApi.Vma;

var failures = 0;

Instance? instance = null;
try
{
    instance = CreateInstance(out var skipReason);
    if (instance is null)
    {
        Console.WriteLine($"SKIPPED: {skipReason}");
        return 0;
    }

    Console.WriteLine($"instance created, PhysicalDevices={instance.PhysicalDevices.Length}");
    if (instance.PhysicalDevices.Length == 0)
    {
        Console.WriteLine("SKIPPED: zero physical devices");
        return 0;
    }

    PhysicalDevice? selected = null;
    var graphicsFamily = -1;
    foreach (var candidate in instance.PhysicalDevices)
    {
        var family = candidate.GetFirstQueueFamilyWithFlag(VkQueueFlags.GraphicsBit);
        if (family < 0)
            continue;

        selected = candidate;
        graphicsFamily = family;
        break;
    }

    if (selected is null)
    {
        Console.WriteLine("SKIPPED: no physical device exposes a graphics queue family");
        return 0;
    }

    var properties = selected.GetProperties();
    var deviceName = VulkanDeviceInfo.GetDeviceName(in properties);
    if (string.IsNullOrEmpty(deviceName))
        deviceName = "<unnamed>";

    Console.WriteLine($"GPU: {deviceName}");
    Console.WriteLine($"device type: {properties.DeviceType}");
    Console.WriteLine($"device API version: {VulkanDeviceInfo.FormatApiVersion(properties.ApiVersion)}");
    Console.WriteLine($"driver version: {VulkanDeviceInfo.FormatDriverVersion(in properties)}");
    Console.WriteLine($"vendor ID: 0x{properties.VendorID:X4}, device ID: 0x{properties.DeviceID:X4}");
    Console.WriteLine($"graphics queue family: {graphicsFamily}");

    Check(!string.IsNullOrEmpty(VulkanDeviceInfo.GetDeviceName(in properties)), "the device reports a non-empty name");
    Check(properties.ApiVersion > 0, $"ApiVersion is non-zero ({properties.ApiVersion})");
    Check(graphicsFamily >= 0, "a graphics queue family was found");

    var familyCount = selected.GetQueueFamilyProperties_Count();
    Check(familyCount > 0, $"the device reports {familyCount} queue family properties");
    Check(graphicsFamily < familyCount, $"graphics family index {graphicsFamily} is within {familyCount} families");

    var families = new VkQueueFamilyProperties[familyCount];
    selected.GetQueueFamilyProperties_Write(families);
    Check(
        families[graphicsFamily].QueueFlags.HasFlag(VkQueueFlags.GraphicsBit),
        "the selected family carries VkQueueFlags.GraphicsBit"
    );
    Check(families[graphicsFamily].QueueCount > 0, $"the selected family has {families[graphicsFamily].QueueCount} queues");

    // Deterministic checks that do not depend on the installed hardware.
    Check(Vulkan.MakeVersion(1, 2, 3) == ((1 << 22) | (2 << 12) | 3), "MakeVersion(1,2,3) is 0x00402003");
    var packed = Vulkan.MakeVersion(1, 3, 0);
    Check(Vulkan.VersionMajor(packed) == 1 && Vulkan.VersionMinor(packed) == 3 && Vulkan.VersionPatch(packed) == 0,
        "VersionMajor/Minor/Patch round-trip a packed 1.3.0");
    Check(VulkanDeviceInfo.FormatApiVersion(packed) == "1.3.0", "FormatApiVersion(1.3.0) is \"1.3.0\"");
    Check(!selected.SupportsExtension("VK_NOT_A_REAL_EXTENSION"u8), "an unknown extension name is reported unsupported");
    Check(!instance.IsExtensionEnabled("VK_KHR_surface"), "no instance extensions were requested, so none are enabled");
    Check(!instance.IsNull(), "the instance handle is not null");
    Check(instance.VkObjectType == VkObjectType.Instance, $"VkObjectType is {instance.VkObjectType}");

    VkInstance rawInstance = instance;
    Check(!rawInstance.IsNull(), "the implicit VkInstance conversion yields a live handle");

    // --- Logical device, queue, command buffer, and VMA ------------------

    Device? device = null;
    VkCommandPool commandPool = default;
    CommandBuffer commandBuffer = default;
    VmaAllocator? vmaAllocator = null;
    try
    {
        unsafe
        {
            var priority = 1.0f;
            var queueCreateInfo = new VkDeviceQueueCreateInfo
            {
                QueueFamilyIndex = graphicsFamily,
                QueueCount = 1,
                QueuePriorities = &priority,
            };
            device = selected.CreateDevice(new Device.CreateInfo
            {
                QueueCreateInfos = new ReadOnlySpan<VkDeviceQueueCreateInfo>(&queueCreateInfo, 1),
            });
        }

        Check(!device.IsNull(), "CreateDevice returned a non-null logical device");
        var queue = device.GetQueue(graphicsFamily, 0);
        Check(!queue.Handle.IsNull(), "GetQueue returned a non-null queue");
        Check(queue.Family == graphicsFamily && queue.Index == 0, "the queue reports its family and index");

        commandPool = device.CreateCommandPool(
            new VkCommandPoolCreateInfo { QueueFamilyIndex = graphicsFamily },
            null
        );
        Check(!commandPool.IsNull(), "CreateCommandPool returned a non-null pool");

        commandBuffer = device.AllocateCommandBuffer(
            new VkCommandBufferAllocateInfo
            {
                CommandPool = commandPool,
                Level = VkCommandBufferLevel.Primary,
            }
        );
        Check(!commandBuffer.IsNull(), "AllocateCommandBuffer returned a non-null command buffer");
        Check(commandBuffer.VkObjectType == VkObjectType.CommandBuffer, $"command buffer object type is {commandBuffer.VkObjectType}");

        unsafe
        {
            vmaAllocator = device.CreateVmaAllocator(new VmaAllocatorCreateInfo
            {
                Instance = instance.Handle,
                PhysicalDevice = selected.Handle,
                Device = device.Handle,
                VulkanApiVersion = (uint)Vulkan.MakeVersion(1, 0, 0),
            });
        }
        Check(!vmaAllocator.VkHandle.IsNull(), "CreateVmaAllocator returned a non-null VMA allocator");
        Check(vmaAllocator.VkAllocator == null, "VmaAllocator.VkAllocator is null");

        unsafe
        {
            var bufferCreateInfo = new VkBufferCreateInfo
            {
                Size = (ByteSize64)256,
                Usage = VkBufferUsageFlags.TransferSrcBit,
                SharingMode = VkSharingMode.Exclusive,
            };
            var allocationCreateInfo = new AllocationInfo.CreateInfo(
                MemoryPreference.PreferCpu,
                VkMemoryPropertyFlags.HostVisibleBit | VkMemoryPropertyFlags.HostCoherentBit,
                VkMemoryPropertyFlags.None,
                1.0f,
                default
            );
            var allocation = vmaAllocator.AllocateBuffer(bufferCreateInfo, allocationCreateInfo);
            Check(!allocation.VkBuffer.IsNull(), "VMA AllocateBuffer returned a non-null buffer");
            Check(allocation.AllocationInfo.AllocSize > 0, $"VMA allocation size is {allocation.AllocationInfo.AllocSize}");
            vmaAllocator.FreeAllocation(allocation);
            Console.WriteLine("VMA allocation freed");
        }

        // VMA image allocation and free through the ImageEx wrapper.
        var vmaImages = (IImageAllocator)vmaAllocator;
        var vmaImage = vmaImages.CreateImage(new ImageEx.CreateInfo
        {
            Name = "DocsVulkanVmaImage",
            ImageType = VkImageType._2D,
            ImageFormat = VkFormat.R8G8B8A8UNorm,
            ImageExtent = new VkExtent3D { Width = 64, Height = 64, Depth = 1 },
            ImageMipLevels = 1,
            ImageArrayLayers = 1,
            ImageSamples = VkSampleCountFlags._1Bit,
            ImageTiling = VkImageTiling.Optimal,
            ImageUsage = VkImageUsageFlags.SampledBit | VkImageUsageFlags.TransferDstBit,
            ImageSharingMode = VkSharingMode.Exclusive,
            ImageInitialLayout = VkImageLayout.Undefined,
            AllocPreference = MemoryPreference.PreferGpu,
            AllocPreferredProperties = VkMemoryPropertyFlags.DeviceLocalBit,
        });
        Check(!vmaImage.VkImage.IsNull(), "VMA AllocateImage returned a non-null image");
        Check(vmaImage.Extent.Width == 64 && vmaImage.Extent.Height == 64 && vmaImage.MipLevels == 1
            && vmaImage.ArrayLayers == 1 && vmaImage.Format == VkFormat.R8G8B8A8UNorm,
            "the VMA image allocation reports the requested extent, format, mip levels, and layers");
        Check(vmaImage.AllocationInfo.MemAllocationInfo.AllocSize > 0,
            $"the VMA image allocation reserved {vmaImage.AllocationInfo.MemAllocationInfo.AllocSize}");
        CheckDoesNotThrow(vmaImage.Dispose, "the VMA image allocation frees through ImageEx.Dispose");
    }
    finally
    {
        if (vmaAllocator is not null && device is not null)
        {
            device.DestroyVmaAllocator(vmaAllocator);
            Console.WriteLine("VMA allocator destroyed");
        }

        if (device is not null)
        {
            if (!commandBuffer.IsNull())
                device.FreeCommandBuffers(commandPool, [commandBuffer]);
            if (!commandPool.IsNull())
                device.DestroyCommandPool(commandPool, null);
            device.GetQueue(graphicsFamily, 0).WaitIdle();
            device.Dispose();
            Console.WriteLine("device disposed");
        }
    }

    // --- DeviceEx: buffer allocation, map ref-counting, alignment, images ---

    DeviceEx? deviceEx = null;
    BufferEx deviceExDestination = default;
    try
    {
        unsafe
        {
            var priority = 1.0f;
            var queueCreateInfo = new VkDeviceQueueCreateInfo
            {
                QueueFamilyIndex = graphicsFamily,
                QueueCount = 1,
                QueuePriorities = &priority,
            };
            deviceEx = selected.CreateDevice(new DeviceEx.CreateInfo
            {
                QueueCreateInfos = new ReadOnlySpan<VkDeviceQueueCreateInfo>(&queueCreateInfo, 1),
            });
        }

        Check(!deviceEx.IsNull(), "PhysicalDevice.CreateDevice(DeviceEx.CreateInfo) returned a non-null DeviceEx");
        var exQueue = deviceEx.GetQueue(graphicsFamily, 0);
        Check(!exQueue.Handle.IsNull(), "the DeviceEx queue is non-null");

        var requestedSize = (ByteSize)256;
        var hostAllocation = new AllocationInfo.CreateInfo(
            MemoryPreference.PreferCpu,
            VkMemoryPropertyFlags.HostVisibleBit | VkMemoryPropertyFlags.HostCoherentBit,
            VkMemoryPropertyFlags.None,
            1.0f,
            default
        );
        var bufferCreateInfo = new VkBufferCreateInfo
        {
            Size = requestedSize,
            Usage = VkBufferUsageFlags.TransferSrcBit | VkBufferUsageFlags.TransferDstBit,
            SharingMode = VkSharingMode.Exclusive,
        };

        var bufferAllocation = deviceEx.AllocateBuffer("DocsVulkanDeviceExBuffer", bufferCreateInfo, hostAllocation);
        Check(!bufferAllocation.VkBuffer.IsNull(), "DeviceEx.AllocateBuffer returned a non-null buffer");
        Check(bufferAllocation.AllocationInfo.AllocSize > 0,
            $"DeviceEx reserved {bufferAllocation.AllocationInfo.AllocSize} for the buffer");
        Check(bufferAllocation.BufferSize == requestedSize,
            $"DeviceEx stores the requested size ({requestedSize.Bytes} B) as BufferSize");

        var memoryRequirements = deviceEx.GetBufferMemoryRequirements(bufferAllocation.VkBuffer);
        Check(bufferAllocation.AllocationInfo.AllocSize == (ByteSize)memoryRequirements.Size,
            $"DeviceEx allocates the memory-requirements size ({memoryRequirements.Size.Bytes} B), not the requested size");
        Check(bufferAllocation.AllocationInfo.MemoryTypeIndex >= 0,
            $"the allocation uses memory type {bufferAllocation.AllocationInfo.MemoryTypeIndex}");

        var buffer = new BufferEx(bufferAllocation);

        // Map a narrow region first, then prove a wider second map is rejected.
        using (var narrow = buffer.Map(new IMappable.MapInfo
               {
                   Region = new MapRegion { Offset = ByteSize.Zero, Size = (ByteSize)128 },
               }))
        {
            Check(!narrow.MapPtr.IsNull(), "DeviceEx.MapMemory returned a non-null pointer");
            Check(narrow.AsSpan().Length == 128, "the mapped region spans the requested 128 bytes");
            narrow.AsSpan().Fill(0x11);
            CheckThrows<InvalidOperationException>(
                () => buffer.Map(),
                "a second map over a wider region than the live map throws InvalidOperationException"
            );

            using var nested = buffer.Map(new IMappable.MapInfo
            {
                Region = new MapRegion { Offset = (ByteSize)64, Size = (ByteSize)64 },
            });
            Check(!nested.MapPtr.IsNull(), "a subset map of the live mapping returns a pointer");
            Check((nint)nested.MapPtr == (nint)narrow.MapPtr + 64,
                "the subset map reuses the parent mapping at the requested offset (ref-counted)");
        }

        var mapped = buffer.Map();
        Check((nuint)mapped.AsSpan().Length == requestedSize.Bytes, "a whole-buffer map spans the buffer size");
        mapped.AsSpan().Fill(0x5A);
        var readBack = mapped.AsSpan();
        Check(readBack[0] == 0x5A && readBack[255] == 0x5A, "bytes written through the mapped pointer read back");

        var freeWhileMappedThrew = TryThrows<InvalidOperationException>(() => buffer.Dispose(), out var freeDetail);
        Check(freeWhileMappedThrew,
            freeWhileMappedThrew ? "freeing a mapped buffer throws InvalidOperationException" : $"freeing a mapped buffer did not throw ({freeDetail})");
        mapped.Dispose();

        if (freeWhileMappedThrew)
            CheckDoesNotThrow(() => buffer.Dispose(), "the buffer frees after the last unmap");

        // Image allocation and free through the same DeviceEx allocator.
        ImageEx deviceImage = default;
        try
        {
            IImageAllocator imageAllocator = deviceEx;
            deviceImage = imageAllocator.CreateImage(new ImageEx.CreateInfo
            {
                Name = "DocsVulkanDeviceExImage",
                ImageType = VkImageType._2D,
                ImageFormat = VkFormat.R8G8B8A8UNorm,
                ImageExtent = new VkExtent3D { Width = 64, Height = 64, Depth = 1 },
                ImageMipLevels = 1,
                ImageArrayLayers = 1,
                ImageSamples = VkSampleCountFlags._1Bit,
                ImageTiling = VkImageTiling.Optimal,
                ImageUsage = VkImageUsageFlags.SampledBit | VkImageUsageFlags.TransferDstBit,
                ImageSharingMode = VkSharingMode.Exclusive,
                ImageInitialLayout = VkImageLayout.Undefined,
                AllocPreference = MemoryPreference.PreferGpu,
                AllocPreferredProperties = VkMemoryPropertyFlags.DeviceLocalBit,
            });

            Check(!deviceImage.VkImage.IsNull(), "DeviceEx.AllocateImage returned a non-null image");
            Check(deviceImage.Extent.Width == 64 && deviceImage.Extent.Height == 64
                && deviceImage.Format == VkFormat.R8G8B8A8UNorm && deviceImage.MipLevels == 1
                && deviceImage.ArrayLayers == 1,
                "the DeviceEx image allocation reports the requested extent, format, mip levels, and layers");
            Check(deviceImage.AllocationInfo.MemAllocationInfo.AllocSize > 0,
                $"the DeviceEx image allocation reserved {deviceImage.AllocationInfo.MemAllocationInfo.AllocSize}");
            Check(deviceImage.AllocationInfo.MemAllocationInfo.Allocator == deviceEx,
                "the image allocation records the DeviceEx that owns it");
        }
        finally
        {
            if (!deviceImage.IsNull())
                CheckDoesNotThrow(deviceImage.Dispose, "the DeviceEx image allocation frees through ImageEx.Dispose");
        }

        // --- Descriptor layout and pool accounting ---

        DescriptorSetLayoutEx? layout = null;
        DescriptorSetLayoutEx? storageLayout = null;
        DescriptorPoolEx? pool = null;
        DescriptorPoolEx? poolWithoutFree = null;
        try
        {
            layout = deviceEx.CreateDescriptorSetLayout(
                new DescriptorSetLayoutEx.CreateInfo
                {
                    Bindings = new VkDescriptorSetLayoutBinding[]
                    {
                        new()
                        {
                            Binding = 0,
                            DescriptorType = VkDescriptorType.UniformBuffer,
                            DescriptorCount = 1,
                            StageFlags = VkShaderStageFlags.VertexBit | VkShaderStageFlags.FragmentBit,
                        },
                    },
                },
                null
            );
            Check(!layout.IsNull(), "CreateDescriptorSetLayout returned a non-null layout");
            Check(layout.Descriptors.Count == 1 && layout.Descriptors[VkDescriptorType.UniformBuffer] == 1,
                "the layout tallies one uniform-buffer descriptor");
            CheckThrows<NotImplementedException>(
                () => { _ = layout.PInvoke; },
                "DescriptorSetLayoutEx.PInvoke throws NotImplementedException"
            );

            pool = deviceEx.CreateDescriptorPool(
                new DescriptorPoolEx.CreateInfo
                {
                    MaxSets = 2,
                    Flags = VkDescriptorPoolCreateFlags.FreeDescriptorSetBit,
                    PoolSizes = new VkDescriptorPoolSize[]
                    {
                        new() { Type = VkDescriptorType.UniformBuffer, DescriptorCount = 2 },
                    },
                },
                null
            );
            Check(!pool.IsNull(), "CreateDescriptorPool returned a non-null pool");
            Check(pool.MaxSets == 2 && pool.RemainingSets == 2, "the pool starts with 2 of 2 sets remaining");
            CheckThrows<NotImplementedException>(
                () => { _ = pool.PInvoke; },
                "DescriptorPoolEx.PInvoke throws NotImplementedException"
            );

            var firstSet = deviceEx.AllocateDescriptorSet(pool, layout);
            Check(!firstSet.IsNull(), "the first descriptor set allocated");
            Check(pool.RemainingSets == 1 && pool.PoolSizes[0].RemainingCount == 1,
                "the pool decrements the set count and the per-type descriptor count");
            Check(pool.MappedDescriptorSets.ContainsKey(firstSet),
                "the allocated set is tracked in MappedDescriptorSets");

            var secondSet = deviceEx.AllocateDescriptorSet(pool, layout);
            Check(!secondSet.IsNull(), "the second descriptor set allocated");
            Check(pool.RemainingSets == 0 && pool.PoolSizes[0].RemainingCount == 0,
                "the pool reports zero sets and zero descriptors remaining");
            CheckThrows<DescriptorPoolOutOfMemoryException>(
                () => deviceEx.AllocateDescriptorSet(pool, layout),
                "allocating past MaxSets throws DescriptorPoolOutOfMemoryException from managed state"
            );

            deviceEx.FreeDescriptorSet(pool, firstSet);
            Check(pool.RemainingSets == 1 && pool.PoolSizes[0].RemainingCount == 1,
                "freeing a set credits the set count and descriptor count back");
            Check(!pool.MappedDescriptorSets.ContainsKey(firstSet),
                "the freed set is removed from MappedDescriptorSets");
            CheckThrows<DescriptorPoolInvalidOperationException>(
                () => deviceEx.FreeDescriptorSet(pool, firstSet),
                "freeing an already-freed set throws DescriptorPoolInvalidOperationException"
            );

            poolWithoutFree = deviceEx.CreateDescriptorPool(
                new DescriptorPoolEx.CreateInfo
                {
                    MaxSets = 1,
                    PoolSizes = new VkDescriptorPoolSize[]
                    {
                        new() { Type = VkDescriptorType.UniformBuffer, DescriptorCount = 1 },
                    },
                },
                null
            );
            Check(poolWithoutFree.Flags == VkDescriptorPoolCreateFlags.None,
                "the second pool was created without FreeDescriptorSetBit");

            storageLayout = deviceEx.CreateDescriptorSetLayout(
                new DescriptorSetLayoutEx.CreateInfo
                {
                    Bindings = new VkDescriptorSetLayoutBinding[]
                    {
                        new()
                        {
                            Binding = 1,
                            DescriptorType = VkDescriptorType.StorageBuffer,
                            DescriptorCount = 1,
                            StageFlags = VkShaderStageFlags.VertexBit,
                        },
                    },
                },
                null
            );
            CheckThrows<DescriptorPoolInvalidOperationException>(
                () => deviceEx.AllocateDescriptorSet(poolWithoutFree, storageLayout),
                "allocating a descriptor type absent from the pool throws DescriptorPoolInvalidOperationException"
            );
            Check(poolWithoutFree.RemainingSets == 1,
                "a rejected allocation leaves the pool accounting unchanged");

            var noFreeSet = deviceEx.AllocateDescriptorSet(poolWithoutFree, layout);
            Check(poolWithoutFree.RemainingSets == 0, "the second pool allocated its only set");
            CheckThrows<DescriptorPoolInvalidOperationException>(
                () => deviceEx.FreeDescriptorSet(poolWithoutFree, noFreeSet),
                "freeing a set from a pool without FreeDescriptorSetBit throws DescriptorPoolInvalidOperationException"
            );
            Check(poolWithoutFree.MappedDescriptorSets.ContainsKey(noFreeSet),
                "the rejected free leaves the set tracked");
        }
        finally
        {
            poolWithoutFree?.Dispose();
            pool?.Dispose();
            storageLayout?.Dispose();
            layout?.Dispose();
        }

        // --- Staging pool: recording, fence and buffer recycling, disposal ---

        var counting = new CountingAllocator(deviceEx);
        var graphicsQueue = deviceEx.GetQueue(graphicsFamily, 0);
        Span<byte> payload = new byte[] { 1, 2, 3, 4 };

        BufferAllocationInfo destinationAllocation = default;
        try
        {
            var stagingPool = counting.CreateStagingPool(graphicsQueue, 2);
            try
            {
                var firstCommand = stagingPool.NextCommandBuffer();
                Check(!firstCommand.IsNull(), "NextCommandBuffer returned a non-null command buffer");

                var stagingBuffer = stagingPool.AddStagingBuffer(payload);
                Check(stagingBuffer.BufferSize == (ByteSize)payload.Length,
                    "AddStagingBuffer created a staging buffer of the requested size");
                Check(stagingBuffer.Usage == VkBufferUsageFlags.TransferSrcBit,
                    "the staging buffer was created with TransferSrcBit");

                destinationAllocation = deviceEx.AllocateBuffer(
                    "DocsVulkanStagingDestination",
                    new VkBufferCreateInfo
                    {
                        Size = (ByteSize)payload.Length,
                        Usage = VkBufferUsageFlags.TransferDstBit,
                        SharingMode = VkSharingMode.Exclusive,
                    },
                    new AllocationInfo.CreateInfo(
                        MemoryPreference.PreferGpu,
                        VkMemoryPropertyFlags.None,
                        VkMemoryPropertyFlags.DeviceLocalBit,
                        1.0f,
                        default
                    )
                );
                deviceExDestination = new BufferEx(destinationAllocation);

                firstCommand.Begin();
                firstCommand.CopyBuffer(stagingBuffer.VkBuffer, deviceExDestination.VkBuffer, (ByteSize)payload.Length);
                firstCommand.End();

                stagingPool.Submit();
                Check(stagingPool.WaitFor(1_000_000_000), "WaitFor returns true once the submitted fence signals");

                var recycled = stagingPool.AddStagingBuffer(payload);
                Check(recycled.VkBuffer.VkHandle == stagingBuffer.VkBuffer.VkHandle,
                    "a signalled staging buffer is recycled for the same size");

                var reused = stagingPool.NextCommandBuffer();
                Check(reused.Handle.VkHandle == firstCommand.Handle.VkHandle,
                    "the command pool rewound, so the first command buffer is reused");

                reused.Begin();
                reused.End();
                stagingPool.Submit();
                stagingPool.Wait();

                var replayed = stagingPool.NextCommandBuffer();
                replayed.Begin();
                replayed.End();
                Check(replayed.Handle.VkHandle == firstCommand.Handle.VkHandle,
                    "a second wait rewinds the pool again");
                stagingPool.Submit();

                var pending = stagingPool.NextCommandBuffer();
                pending.Begin();
                pending.End();

                Check(stagingPool.WaitFor(1_000_000_000),
                    "WaitFor succeeds while one recorded command buffer is still unsubmitted");
                var afterNoRewind = stagingPool.NextCommandBuffer();
                afterNoRewind.Begin();
                afterNoRewind.End();
                Check(afterNoRewind.Handle.VkHandle != replayed.Handle.VkHandle,
                    "the pool does not rewind while a recorded command buffer is unsubmitted");

                Check(counting.BufferFreeCalls == 0, "the live staging pool still owns its staging buffers");
                Check(counting.AllocatedBuffers == 1,
                    "the second AddStagingBuffer reused the recycled buffer instead of allocating another");
            }
            finally
            {
                stagingPool.Dispose();
            }
            Check(counting.BufferFreeCalls == 1,
                "disposing the staging pool freed its live and recycled staging buffers");
        }
        finally
        {
            if (!deviceExDestination.IsNull())
                deviceExDestination.Dispose();
        }

        // Disposal order: a pool with one recycled and one live staging buffer frees both.
        var freeCallsBeforeDisposal = counting.BufferFreeCalls;
        var allocatedBeforeDisposal = counting.AllocatedBuffers;
        var disposingPool = counting.CreateStagingPool(graphicsQueue, 1);
        try
        {
            var recycledCandidate = disposingPool.AddStagingBuffer((ByteSize)128);
            var disposingCommand = disposingPool.NextCommandBuffer();
            disposingCommand.Begin();
            disposingCommand.End();
            disposingPool.Submit();
            disposingPool.Wait();
            Check(disposingPool.AddStagingBuffer((ByteSize)128).VkBuffer.VkHandle == recycledCandidate.VkBuffer.VkHandle,
                "the disposal pool recycled its first staging buffer");
            disposingPool.AddStagingBuffer((ByteSize)512);
        }
        finally
        {
            disposingPool.Dispose();
        }
        Check(counting.BufferFreeCalls == freeCallsBeforeDisposal + 2,
            "StagingPool.Dispose frees every live and recycled staging buffer");
        Check(counting.AllocatedBuffers == allocatedBeforeDisposal + 2,
            "the disposal pool allocated exactly two staging buffers");
    }
    finally
    {
        deviceEx?.Dispose();
        Console.WriteLine("DeviceEx disposed");
    }

    // --- Custom VkAllocator: callback copying and lifetime ---

    VkAllocator? customAllocator = null;
    Instance? customInstance = null;
    DeviceEx? customDevice = null;
    try
    {
        var callbacks = MakeAllocationCallbacks();
        customAllocator = new VkAllocator(callbacks);

        unsafe
        {
            VkAllocationCallbacks* copy = customAllocator;
            Check(copy != null, "VkAllocator converts to a non-null VkAllocationCallbacks pointer");
            Check(copy->UserData == (void*)0x1234, "the stored callbacks carry the original UserData");
            Check(copy->PfnAllocation.Invoke != null && copy->PfnFree.Invoke != null,
                "the stored callbacks carry the allocation and free function pointers");

            callbacks.UserData = (void*)0xBEEF;
            Check(copy->UserData == (void*)0x1234,
                "VkAllocator copies the callbacks, so editing the source struct does not change the stored copy");
        }

        var allocationsBefore = TrackedAllocator.Allocations;
        customInstance = CreateInstance(out var customReason, customAllocator);
        Check(customInstance is not null, $"an instance can be created with a custom VkAllocator ({customReason})");

        if (customInstance is not null)
        {
            Check(TrackedAllocator.Allocations > allocationsBefore,
                $"the loader called the custom allocation callback {TrackedAllocator.Allocations - allocationsBefore} time(s)");

            PhysicalDevice? customSelected = null;
            var customFamily = -1;
            foreach (var candidate in customInstance.PhysicalDevices)
            {
                var family = candidate.GetFirstQueueFamilyWithFlag(VkQueueFlags.GraphicsBit);
                if (family < 0)
                    continue;
                customSelected = candidate;
                customFamily = family;
                break;
            }

            if (customSelected is not null)
            {
                var allocationsBeforeDevice = TrackedAllocator.Allocations;
                unsafe
                {
                    var priority = 1.0f;
                    var queueCreateInfo = new VkDeviceQueueCreateInfo
                    {
                        QueueFamilyIndex = customFamily,
                        QueueCount = 1,
                        QueuePriorities = &priority,
                    };
                    customDevice = customSelected.CreateDevice(new DeviceEx.CreateInfo
                    {
                        QueueCreateInfos = new ReadOnlySpan<VkDeviceQueueCreateInfo>(&queueCreateInfo, 1),
                        Allocator = customAllocator,
                    });
                }
                Check(!customDevice.IsNull(), "a DeviceEx can be created with a custom VkAllocator");
                Check(TrackedAllocator.Allocations > allocationsBeforeDevice,
                    $"device creation also ran through the custom allocation callback ({TrackedAllocator.Allocations - allocationsBeforeDevice} allocation(s))");
            }
        }
    }
    finally
    {
        customDevice?.Dispose();
        customInstance?.Dispose();

        var freesBeforeAllocatorDispose = TrackedAllocator.Frees;
        CheckDoesNotThrow(() => customAllocator?.Dispose(),
            "the VkAllocator disposes after the instance and device created with it");
        Check(freesBeforeAllocatorDispose > 0,
            $"the custom free callback ran {freesBeforeAllocatorDispose} time(s) during teardown");

        unsafe
        {
            VkAllocationCallbacks* stale = customAllocator;
            Check(stale == null, "the implicit conversion yields null after VkAllocator.Dispose freed its copy");
        }
    }
}
finally
{
    instance?.Dispose();
    Console.WriteLine("instance disposed");
}

Console.WriteLine(failures == 0 ? "STATUS: PASS" : $"STATUS: FAIL ({failures} checks failed)");
return failures == 0 ? 0 : 1;

Instance? CreateInstance(out string reason, VkAllocator? allocator = null)
{
    reason = "";
    try
    {
        var createInfo = new Instance.CreateInfo
        {
            AppInfo = new VkApplicationInfo { ApiVersion = Vulkan.MakeVersion(1, 0, 0) },
            EnabledExtensions = [],
            EnabledLayers = [],
            Allocator = allocator,
        };

        return Vulkan.CreateInstance(createInfo);
    }
    catch (TypeInitializationException ex) when (ex.InnerException is DllNotFoundException loaderMissing)
    {
        reason = $"Vulkan loader not found ({loaderMissing.Message})";
    }
    catch (DllNotFoundException ex)
    {
        reason = $"Vulkan loader not found ({ex.Message})";
    }
    catch (VkResultError ex)
    {
        reason = $"instance creation failed ({ex.Result}: {ex.Message})";
    }
    catch (Exception ex)
    {
        reason = $"instance creation failed ({ex.GetType().Name}: {ex.Message})";
    }

    return null;
}

unsafe VkAllocationCallbacks MakeAllocationCallbacks()
{
    return new VkAllocationCallbacks
    {
        UserData = (void*)0x1234,
        PfnAllocation = new PfnVkAllocationFunction(&TrackedAllocator.Allocate),
        PfnReallocation = new PfnVkReallocationFunction(&TrackedAllocator.Reallocate),
        PfnFree = new PfnVkFreeFunction(&TrackedAllocator.Free),
    };
}

void Check(bool condition, string message)
{
    if (condition)
        Console.WriteLine($"PASS: {message}");
    else
    {
        failures++;
        Console.WriteLine($"FAIL: {message}");
    }
}

bool TryThrows<T>(Action action, out string detail)
    where T : Exception
{
    try
    {
        action();
        detail = "no exception";
        return false;
    }
    catch (Exception ex)
    {
        if (ex is T)
        {
            detail = "";
            return true;
        }

        detail = $"threw {ex.GetType().Name}: {ex.Message}";
        return false;
    }
}

void CheckThrows<T>(Action action, string message)
    where T : Exception
{
    if (TryThrows<T>(action, out var detail))
        Console.WriteLine($"PASS: {message}");
    else
    {
        failures++;
        Console.WriteLine($"FAIL: {message} ({detail})");
    }
}

void CheckDoesNotThrow(Action action, string message)
{
    try
    {
        action();
        Console.WriteLine($"PASS: {message}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.WriteLine($"FAIL: {message} (threw {ex.GetType().Name}: {ex.Message})");
    }
}

/// <summary>
/// Pass-through allocator that counts the buffers its staging pools create and free.
/// </summary>
sealed class CountingAllocator(IGlobalAllocator inner) : IGlobalAllocator
{
    public int AllocatedBuffers;
    public int BufferFreeCalls;

    public Device GetDevice() => inner.GetDevice();

    public VkAllocator? VkAllocator => inner.VkAllocator;

    public Ptr MapMemory(in AllocationMapInfo allocationMapInfo) => inner.MapMemory(allocationMapInfo);

    public void UnmapMemory(in AllocationMapInfo allocationMapInfo) => inner.UnmapMemory(allocationMapInfo);

    public BufferAllocationInfo AllocateBuffer(
        in string name,
        in VkBufferCreateInfo bufferCreateInfo,
        in AllocationInfo.CreateInfo allocateCreateInfo
    )
    {
        AllocatedBuffers++;
        return inner.AllocateBuffer(name, bufferCreateInfo, allocateCreateInfo);
    }

    public void FreeAllocation(in BufferAllocationInfo inAllocation)
    {
        BufferFreeCalls++;
        inner.FreeAllocation(inAllocation);
    }

    public ImageAllocationInfo AllocateImage(
        in string name,
        in VkImageCreateInfo imageCreateInfo,
        in AllocationInfo.CreateInfo allocateCreateInfo
    ) => inner.AllocateImage(name, imageCreateInfo, allocateCreateInfo);

    public void FreeAllocation(in ImageAllocationInfo inAllocation) => inner.FreeAllocation(inAllocation);
}

/// <summary>
/// System allocator callbacks for the custom VkAllocator test. Each block stores its raw
/// pointer and requested size in a 16-byte header ahead of the returned aligned pointer.
/// </summary>
static unsafe class TrackedAllocator
{
    public static int Allocations;
    public static int Frees;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    public static void* Allocate(void* userData, nuint size, nuint alignment, VkSystemAllocationScope scope)
    {
        Interlocked.Increment(ref Allocations);
        return Alloc(size, alignment);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    public static void Free(void* userData, void* memory)
    {
        if (memory == null)
            return;

        Interlocked.Increment(ref Frees);
        Release(memory);
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    public static void* Reallocate(
        void* userData,
        void* original,
        nuint size,
        nuint alignment,
        VkSystemAllocationScope scope
    )
    {
        if (original == null)
            return Alloc(size, alignment);

        var oldSize = ((nuint*)original)[-1];
        var fresh = Alloc(size, alignment);
        if (fresh == null)
            return null;

        NativeMemory.Copy(original, fresh, oldSize < size ? oldSize : size);
        Release(original);
        return fresh;
    }

    private static void* Alloc(nuint size, nuint alignment)
    {
        if (alignment < 16)
            alignment = 16;

        var total = size + alignment + 2 * (nuint)sizeof(nuint);
        var raw = (byte*)NativeMemory.Alloc(total);
        if (raw == null)
            return null;

        var aligned = ((nuint)raw + 2 * (nuint)sizeof(nuint) + alignment - 1) & ~(alignment - 1);
        ((nuint*)aligned)[-2] = (nuint)raw;
        ((nuint*)aligned)[-1] = size;
        return (void*)aligned;
    }

    private static void Release(void* memory)
    {
        NativeMemory.Free((void*)((nuint*)memory)[-2]);
    }
}
