# Brutal.Vulkan naming exceptions

Vulkan spec types keep `Vk`/`StdVideo`; methods, properties, and enum members are PascalCase. Generated struct fields preserve C names. Constants are SCREAMING_SNAKE_CASE.

Generated source only. 45 exceptions.

Rule coverage: 21161 / 21206 symbols (99.79%).

| Kind | Rule | Count |
| --- | --- | ---: |
| `class` | type name | 1 |
| `method` | member name | 4 |
| `struct` | type name | 40 |

| Kind | Symbol | Rule | Source |
| --- | --- | --- | --- |
| `class` | `PInvoke` | type name | `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs` |
| `method` | `vkCreateInstance` | member name | `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs` |
| `method` | `vkEnumerateInstanceExtensionProperties` | member name | `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs` |
| `method` | `vkEnumerateInstanceLayerProperties` | member name | `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs` |
| `method` | `vkEnumerateInstanceVersion` | member name | `Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs` |
| `struct` | `ByteSize64_16` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `FunctionTable` | type name | `Brutal.Vulkan/Generated/Handles/VkDevice.gen.cs` |
| `struct` | `FunctionTable` | type name | `Brutal.Vulkan/Generated/Handles/VkInstance.gen.cs` |
| `struct` | `PfnVkAllocationFunction` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkDebugReportCallbackEXT` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkDebugUtilsMessengerCallbackEXT` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkDeviceMemoryReportCallbackEXT` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkFreeFunction` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkGetInstanceProcAddrLUNARG` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkInternalAllocationNotification` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkInternalFreeNotification` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkReallocationFunction` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `PfnVkVoidFunction` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `StdVideoAV1FrameRestorationType_3` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VkFragmentShadingRateCombinerOpKHR_2` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VkMemoryHeap_16` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VkMemoryType_32` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VkOffset3D_2` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VkPhysicalDevice_32` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VkQueueGlobalPriority_16` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `VxDestroyBufferViews` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `VxDestroyBuffers` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `VxDestroyImageViews` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `VxDestroyImages` | type name | `Brutal.Vulkan/Generated/Functions.gen.cs` |
| `struct` | `byte_16` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_16_6` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_2` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_2_15` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_2_32` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_64` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_64_2` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `byte_64_6` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `int_6` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `int_6_8` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `short_4` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `short_4_8` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `short_8` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `short_8_8` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `ushort_128` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
| `struct` | `ushort_128_3` | type name | `Brutal.Vulkan/Generated/InlineArrays.gen.cs` |
