# P/Invoke native-name validation

Generated on 2026-10-28 by `python docs/tools/validate_pinvoke_names.py`.

The probe reads every `[LibraryImport]` attribute and the declaration that follows it. It compares the C# method name to the native name when the generated source contains one. A mismatch is a source-level name difference, not a runtime export test.

| Library family | Files | Declarations | Explicit `EntryPoint` | Independently named | Exact match | Contract match | Unexplained mismatch |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Vulkan | 2 | 4 | 0 | 4 | 4 | 0 | 0 |
| Jolt | 276 | 3,220 | 3,220 | 3,220 | 3,133 | 87 | 0 |
| ImGui | 383 | 590 | 0 | 0 | 0 | 0 | 0 |
| ImGui.FreeType | 3 | 3 | 0 | 0 | 0 | 0 | 0 |
| Fmod | 180 | 575 | 575 | 575 | 0 | 575 | 0 |

## Vulkan

`Brutal.Vulkan/Generated/PInvoke/VulkanApi/VulkanApi.gen.cs` contains four imports. Each attribute is `[LibraryImport("vulkan")]` with no `EntryPoint`, so the C# method name is the native entry point. The generated XML summary names the same function in a registry link. All four C# names match that link: `vkCreateInstance`, `vkEnumerateInstanceExtensionProperties`, `vkEnumerateInstanceLayerProperties`, `vkEnumerateInstanceVersion`. **Verified** (`docs/tools/validate_pinvoke_names.py`, Vulkan row).

## Jolt

All 3,220 generated imports carry an explicit `EntryPoint`. Of these, 3,133 C# names equal the entry point exactly. The other 87 are the top-level math and allocator helpers whose native entry point has the `Jolt_` prefix while the C# method drops it, for example `RegisterDefaultAllocator` → `Jolt_RegisterDefaultAllocator`. The probe confirms every one of the 87 follows that prefix rule; there are no unexplained differences. **Verified** (`docs/tools/validate_pinvoke_names.py`, Jolt row and prefix check).

## Fmod

All 575 Fmod Core and Studio imports carry an explicit `EntryPoint`. None keeps the native spelling as its C# name: the binding removes the `FMOD5_` or `FMOD_Studio_` prefix and all underscores. Examples: `MemoryInitialize` → `FMOD5_Memory_Initialize`, `SystemCreate` → `FMOD_Studio_System_Create`, and `ParseId` → `FMOD_Studio_ParseID`. The probe treats all 575 as contract matches and reports no unexplained differences. **Verified** (`docs/tools/validate_pinvoke_names.py`, Fmod row).

## ImGui and ImGui.FreeType

The 590 ImGui imports and 3 FreeType imports use `[LibraryImport("imgui")]` with no `EntryPoint`. The generated source does not contain an independent native name. The import therefore exports under the C# method name, and the C# name cannot be checked against a second source value. This is a naming-convention limitation, not a passing validation. **Verified** (`Brutal.ImGui/Generated/PInvoke/Begin.gen.cs`, `Begin`, `[LibraryImport("imgui")]`; `Brutal.ImGui.FreeType/Generated/PInvoke/GetFontLoader.gen.cs`).

No runtime export table was inspected. The probe does not prove that any native library exports these symbols.
