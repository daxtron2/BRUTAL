# Large-library documentation plan

This plan covers the five largest libraries by type count: Vulkan, Jolt, ImGui, Fmod, and Sdl. It defines the page contract and records the Fmod and Sdl pilot results.

## Status

- Pilots complete: **Fmod** and **Sdl**.
- Large libraries complete: **Vulkan**, **Jolt**, and **ImGui**, including their documented add-on packages.
- Tooling revised: Roslyn syntax scanner, summary lookup, naming validator, package diff classification, optional member-name comparison, extension-block emission, accessor reconciliation, and P/Invoke name validation.
- Written for all five: concept page, API page, generated type indexes, enum appendices, exceptions file, generated-types appendix, and a buildable sample.
- Fmod pilot outputs: `docs/concepts/fmod.md` (180 lines), `docs/api/fmod.md` (272), 380 index types, 102 enums with 940 members, 399 comparison package types and 19 package-only handles. Raw package has 409 types and 29 package-only including 10 compiler fixed buffers.
- Sdl pilot outputs: `docs/concepts/sdl.md` (140 lines), `docs/api/sdl.md` (340), 290 index types, 108 enums with 1,500 members, 299 comparison package types and 9 package-only handles. Raw package has 313 types and 23 package-only including 14 compiler fixed buffers.
- Vulkan, Jolt, and ImGui pages and samples are written. Phase 3b is complete.

## Symbol index format

One line per public symbol:

```
namespace|kind|DeclaringType|signature-with-return-type|modifiers|path
```

- `kind` is `class`, `struct`, `interface`, `enum`, `record`, `record-struct`, `delegate`, `method`, `constructor`, `property`, `field`, `event`, or `enum-member`.
- `DeclaringType` is `-` for a top-level type. For members it is the containing type. Nested type chains use dots and generic arity, such as `VulkanHandleWrapper<2>`.
- Methods include the return type: `void BindSparse(...)`.
- Constructors have no return type and use the declaring type as the name.
- Properties and fields include the declared type.
- `modifiers` is the declaration modifier list without the type keyword.
- `path` is repository-relative with forward slashes.

Implementation: `docs/tools/symbol_index.cs`, a Roslyn syntax-only scanner.

```sh
dotnet run docs/tools/symbol_index.cs -- Brutal.Vulkan --path-contains Manual \
  --kind class --kind interface --kind method \
  --symbol Device --symbol Instance --symbol PhysicalDevice --symbol Queue \
  --symbol VkAllocator --symbol VkResultError --symbol IVulkanHandle \
  --symbol VulkanHandleWrapper --symbol BeginDebugUtilsLabelEXT --symbol BindSparse
```

`docs/tools/gen_symbol_index.py` is now a compatibility wrapper. It forwards `--limit` and `--path-contains` to the Roslyn scanner and prints the six-field format. No old four-field output remains callable.

## Ten-line manual sample, verified

Every line below was checked against the declaration in the cited file.

```text
Brutal.VulkanApi|class|-|Device|public|Brutal.Vulkan/Manual/Classes/Device.cs
Brutal.VulkanApi|class|-|Instance|public|Brutal.Vulkan/Manual/Classes/Instance.cs
Brutal.VulkanApi|class|-|PhysicalDevice|public|Brutal.Vulkan/Manual/Classes/PhysicalDevice.cs
Brutal.VulkanApi|class|-|Queue|public|Brutal.Vulkan/Manual/Classes/Queue.cs
Brutal.VulkanApi|class|-|VkAllocator|public|Brutal.Vulkan/Manual/Classes/VkAllocator.cs
Brutal.VulkanApi|class|-|VkResultError|public|Brutal.Vulkan/Manual/Classes/VkResultError.cs
Brutal.VulkanApi|interface|-|IVulkanHandle|public|Brutal.Vulkan/Manual/Interfaces/IVulkanHandle.cs
Brutal.VulkanApi|interface|-|VulkanHandleWrapper<2>|public|Brutal.Vulkan/Manual/Classes/VulkanHandleWrapper.cs
Brutal.VulkanApi|method|Queue|void BeginDebugUtilsLabelEXT(VkDebugUtilsLabelEXT inLabelInfo)|public|Brutal.Vulkan/Manual/Classes/Queue.cs
Brutal.VulkanApi|method|Queue|void BindSparse(ReadOnlySpan<VkBindSparseInfo> inBindInfo, VkFence inFence)|public|Brutal.Vulkan/Manual/Classes/Queue.cs
```

Verification notes:

- `Device`, `Instance`, `PhysicalDevice`, `Queue`, `VkAllocator`, and `VkResultError` are `public class` declarations.
- `IVulkanHandle` is `public interface IVulkanHandle : INullable`.
- `VulkanHandleWrapper<THandleType, TFunctionTable>` is a `public interface` in `Manual/Classes/VulkanHandleWrapper.cs`. The folder is organizational. It does not imply a class. The kind is `interface`. **Verified** (source declaration).
- `BeginDebugUtilsLabelEXT` and `BindSparse` are public instance methods on `Queue`, returning `void`. **Verified** (`Queue.cs`).

## Ten-line generated sample

```text
Brutal.VulkanApi|struct|-|VkQueue|public readonly unsafe|Brutal.Vulkan/Generated/Handles/VkQueue.gen.cs
Brutal.VulkanApi|constructor|VkQueue|VkQueue(nint handle)|public|Brutal.Vulkan/Generated/Handles/VkQueue.gen.cs
Brutal.VulkanApi|property|VkQueue|nint VkHandle { get; }|public|Brutal.Vulkan/Generated/Handles/VkQueue.gen.cs
Brutal.VulkanApi.Android|struct|-|VkAndroidHardwareBufferFormatProperties2ANDROID|public unsafe partial|Brutal.Vulkan/Generated/Structs/Platforms/VkAndroidHardwareBufferFormatProperties2ANDROID.gen.cs
Brutal.VulkanApi.Android|field|VkAndroidHardwareBufferFormatProperties2ANDROID|VkChromaLocation SuggestedXChromaOffset|public|Brutal.Vulkan/Generated/Structs/Platforms/VkAndroidHardwareBufferFormatProperties2ANDROID.gen.cs
Brutal.VulkanApi.Metal|enum|-|VkExportMetalObjectTypeFlagsEXT|public|Brutal.Vulkan/Generated/Enums/Platforms/VkExportMetalObjectTypeFlagsEXT.gen.cs
Brutal.VulkanApi.Metal|enum-member|VkExportMetalObjectTypeFlagsEXT|VkExportMetalObjectTypeFlagsEXT MetalBufferBitEXT = 0x00000004|public|Brutal.Vulkan/Generated/Enums/Platforms/VkExportMetalObjectTypeFlagsEXT.gen.cs
Brutal.VulkanApi.Android|class|-|AndroidExtensions|public static unsafe partial|Brutal.Vulkan/Generated/Extensions/Platforms/AndroidExtensions.gen.cs
Brutal.VulkanApi.Android|method|AndroidExtensions|void CreateAndroidSurfaceKHR(this VulkanHandleWrapper<VkInstance, VkInstance.FunctionTable> handle, in VkAndroidSurfaceCreateInfoKHR pCreateInfo, VkAllocator? pAllocator, out VkSurfaceKHR pSurface)|public static unsafe|Brutal.Vulkan/Generated/Extensions/Platforms/AndroidExtensions.gen.cs
Brutal.VulkanApi.Metal|method|MetalExtensions|VkMemoryMetalHandlePropertiesEXT GetMemoryMetalHandlePropertiesEXT(this VulkanHandleWrapper<VkDevice, VkDevice.FunctionTable> handle, VkExternalMemoryHandleTypeFlags handleType, void* pHandle)|public static unsafe|Brutal.Vulkan/Generated/Extensions/Platforms/MetalExtensions.gen.cs
```

The sample covers one handle (`VkQueue`), its constructor and property, one struct and one struct field, one enum and one enum member, one static extension class, and two extension methods. All ten kinds were checked against the declarations.

### Generated doc comments

| Library | Generated `.gen.cs` files | Files with `/// <summary>` |
| --- | --- | --- |
| Vulkan | 1,928 | 1,925 |
| Jolt | 623 | 394 |
| ImGui | 1,108 | 1,107 |
| Fmod | 181 | 177 |
| Sdl | 122 | 11 |

Generated Vulkan, ImGui, and Fmod files carry upstream spec or API summaries almost everywhere. Jolt carries them in 394 of 623 files. Sdl carries them in 11 of 122.

Summary lookup is not a column in the index. It is a separate tool:

```sh
python docs/tools/lookup_symbol.py VkQueue Brutal.Vulkan
```

It prints the six-field symbol line, the first `<summary>` found above the declaration, and `summary tag: Unverified`. The summary is source text, not a verified behavior claim.

## Type differences against pinned packages

All differences are package-only. No checkout type is missing from any package.

| Library | Pinned | Checkout types | Package types | Package-only | Checkout-only |
| --- | --- | --- | --- | --- | --- |
| Vulkan | 2026.10.3 | 2,782 | 2,903 | 121 | 0 |
| Jolt | 2026.10.4 | 447 | 716 | 269 | 0 |
| ImGui | 2026.10.3 | 428 | 444 | 16 | 0 |
| ImGui.Abstractions | 2026.10.3 | 20 | 20 | 0 | 0 |
| ImGui.Backends | 2026.10.3 | 7 | 7 | 0 | 0 |
| ImGui.Extensions | 2026.10.3 | 2 | 2 | 0 | 0 |
| ImGui.FreeType | 2026.10.3 | 3 | 3 | 0 | 0 |
| ImPlot | 2026.10.3 | 115 | 116 | 1 | 0 |
| Fmod | 2026.10.4 | 380 | 409 | 29 | 0 |
| Sdl | 2026.10.3 | 290 | 313 | 23 | 0 |

Classification:

| Library | Package-only kind | Count | Class |
| --- | --- | --- | --- |
| Vulkan | compiler fixed buffers | 121 | Real compiler-generated nested `.<field>e__FixedBuffer` types |
| Jolt | `[InteropHandle]` handles | 269 | Real source-generator output |
| ImGui | compiler fixed buffers | 16 | Real compiler-generated nested types |
| ImPlot | compiler fixed buffer | 1 | Real compiler-generated nested type |
| Fmod | handles / fixed buffers | 19 / 10 | Real source-generator and compiler output |
| Sdl | handles / fixed buffers | 9 / 14 | Real source-generator and compiler output |

Roslyn confirms that no source-declared type is missing from any checkout index. All 458 names are package-side compiler-generated fixed buffers or source-generator handles. The `compare_types.py` path is unchanged and still uses `gen_type_index.py`, so these package-only names remain expected differences and must be listed on each page's Package differences line. They must not be presented as missing API.

The full name list is in the appendix.

## Roslyn scanner and comparison effort

The Roslyn syntax scanner is implemented at `docs/tools/symbol_index.cs`. It parses declarations, tracks nested types, and emits kinds, declaring types, return types, modifiers, and paths. Effort already spent: one session, about 130 lines.

Remaining effort:

| Task | Estimate |
| --- | --- |
| Harden the syntax scanner for records, explicit interface implementations, operators, indexers, and local functions | 1 day |
| Keep `gen_symbol_index.py` as a compatibility wrapper over the Roslyn scanner | Done |
| Extend `compare_types.py` to member names and parameter counts using reflection plus Roslyn source scanning | Done (`--members`) |
| Extend it to full signatures, attributes, and enum values | 2-3 additional days |
| Add tests for generic arity, nested types, and generated handles | 0.5 day |

`compare_types.py` compares namespace, type name, and generic arity by default. With `--members` it also compares public method, property, field, and event names and parameter counts for types present on both sides. It excludes constructors, enum members, and delegate compiler methods. It does not compare signatures, parameter types, return types, attributes, enum values, layouts, or constants. It is not a substitute for the Roslyn index.

## Naming-rule validator

Tool: `docs/tools/check_names.py`.

It runs the Roslyn symbol index, keeps `Generated/` paths, and applies per-library rules:

- Vulkan: spec types keep `Vk`/`StdVideo`, infrastructure types keep `PInvoke`/`FunctionTable`; methods and members PascalCase; constants SCREAMING_SNAKE_CASE.
- Jolt: types PascalCase; generated PInvoke entry points keep `Type_Method` and `_<n>` suffixes.
- ImGui: types keep `Im`/`stb`/`stbrp`; generated inline-array helpers may carry `_<n>`.
- Fmod: types and members PascalCase, no `FMOD_`.
- Sdl: types keep `Sdl`, members PascalCase, no `SDL_`.

Outputs:

| File | Exceptions |
| --- | --- |
| `docs/api/vulkan.exceptions.md` | 45 |
| `docs/api/jolt.exceptions.md` | 17 |
| `docs/api/imgui.exceptions.md` | 6 |
| `docs/api/fmod.exceptions.md` | 0 |
| `docs/api/sdl.exceptions.md` | 0 |

The counts are raw exceptions, not defects. They show where generated code keeps C-style names. Sdl struct fields are mostly snake_case. ImGui has C-style public fields. Vulkan has deliberate `_Count` and `_Write` wrapper names. These must be documented, not silently renamed.

## C-to-C# naming rules

These are the rules the validator applies. They are conventions derived from the generated source, not a formal upstream specification.

| Rule | Source form | C# form | Example |
| --- | --- | --- | --- |
| Type prefix | `VkQueue`, `JPH::Body`, `ImGuiIO`, `FMOD_SYSTEM`, `SDL_Window` | Keep the `Vk`/`Im`/`Sdl` prefix, drop `JPH::` and `FMOD_` | `VkQueue`, `Body`, `ImGuiIO`, `FmodSystem`, `SdlWindow` |
| Handle type | `VK_DEFINE_HANDLE(VkQueue)` | `readonly struct` named after the handle | `VkQueue` |
| Function | `vkCreateDevice`, `JPH::Body_Create`, `SDL_CreateWindow` | PascalCase method. Vulkan and SDL expose extension methods | `CreateDevice`, `Body_Create`, `CreateWindow` |
| P/Invoke wrapper | `<Type>_<Method>` with `_<n>` overload suffix | Keep `Type_Method` and numeric suffix | `AABox_Create_2` |
| Helper overload | Vulkan `_Write` and `_Count` variants | Keep the suffix | `GetSurfacePresentModes2EXT_Count` |
| Digit-leading enum member | `1011`, `10` | Prefix with `_` | `_1011`, `_10` |
| Extension suffix | `vkCreateSurfaceKHR`, `VK_KHR_surface` | Keep `KHR`/`EXT`/`NV` on the member | `CreateSurfaceKHR` |
| Constant | `SDL_ALPHA_OPAQUE`, `JPH::Length` | PascalCase or SCREAMING_SNAKE_CASE | `AlphaOpaque`, `FLAGS_ACTIVE_EDGE_BITS` |
| Struct field | `sType`, `pNext`, `always_ignore` | Preserve the generated field name. It is a documented exception, not a rename | `sType`, `pNext`, `always_ignore` |
| Enum type | `FMOD_CHANNELCONTROL_CALLBACK_TYPE` | PascalCase | `ChannelControlCallbackType` |
| Enum member | `FMOD_CHANNELCONTROL_CALLBACK_END` | PascalCase, prefix stripped | `End` |

Consequences for the exception files:

- Sdl and ImGui public fields keep C names. They dominate the Sdl exception count.
- Jolt P/Invoke wrappers use `Type_Method` and numeric suffixes. They are allowed.
- Vulkan `_Write` and `_Count` helpers are allowed.
- Leading-digit enum members use `_<digits>` and are allowed.

The validator reports anything left. The exceptions files are authoritative for the generated names that do not follow the table.

## Samples and hardware

Every large-library sample follows the same rule:

- Detect the required device, API, or native library before asserting behavior.
- If absent, print `SKIPPED: <reason>` and exit 0.
- Record the platform, GPU or audio device, driver version if available, and the skip reason in `STATUS.md`.
- Never treat a skip as a pass of the behavior under test.

Planned sample requirements:

| Library | Required environment | Skip condition |
| --- | --- | --- |
| Vulkan | Vulkan loader and a physical device with a graphics queue | No loader, no instance, or no suitable device |
| Jolt | CPU only | None |
| ImGui | Headless native `imgui` library | No library or context |
| Fmod | Audio device and native FMOD library | No audio device or library |
| Sdl | Display, audio, or input device depending on the check | Missing subsystem |

`STATUS.md` has a hardware table with one row per sample and the exact environment used.

## Size split and index purpose

| Library | Agent-written pages | Agent-written tokens | Generated reference lines | Symbol index lines | Generated tokens |
| --- | --- | --- | --- | --- | --- |
| Vulkan | 6-7 | 70k-95k | about 7,000 | 22,791 | about 380k |
| Jolt | 5-6 | 60k-85k | about 9,500 | 12,942 | about 275k |
| ImGui | 6-7 | 65k-95k | about 3,500 | 10,324 | about 180k |
| Fmod | 4-5 | 45k-65k | about 2,500 | 4,124 | about 82k |
| Sdl | 5-6 | 55k-80k | about 2,300 | 5,512 | about 105k |

Generated artifacts stay separate:

- `docs/api/<library>.index.md` answers “does this type exist, what kind, where”.
- `docs/api/<library>.enums.md` answers “what is this enum member's exact value”.
- `docs/symbols/<library>.symbols.txt` answers “what is this member declaration, signature, modifiers, and package”.

Merging them would force every lookup to load member lines. The enum appendix is small and exact-value oriented. The symbol index is large and grep-oriented. They have different regeneration costs.

The package symbol index is implemented for all 48 documented packages. `Fmod` and `Sdl` still use hand-written API pages for their main surface; their symbol files are generated from the pinned packages. The index has 80,141 lines and 9,955,184 bytes; the large-library share is 55,693 lines. Agents grep it through `search_symbols.py` or `rg`/`Select-String` and never read it whole.

## Rules for agents

- Agents grep the generated indexes and do not read them whole.
- No page may quote a generated member without a symbol-index line.
- Package differences must use the generated lists in the appendix.
- Pages link the exceptions file instead of listing every naming exception.

## Order

1. **Pilots Fmod and Sdl.** Both are written and built.
2. Stop for review of the pilot format, tagging, tone, and samples.
3. Run Vulkan, Jolt, and ImGui in parallel after approval.
4. Each library starts from the approved template, its generated indexes, and its exceptions file.

## Risks

- Generated reference volume is large. Vulkan alone has 20,897 symbols.
- The Roslyn syntax scanner does not have a semantic model. It can miss explicit interface implementations and operators until hardened.
- Package-only handles and fixed buffers are real. Do not hide them behind a “generated” label.
- Naming exceptions are numerous for Sdl and ImGui. Treat the exception file as the authoritative list.
- Native assets differ by platform. A skip is not a pass.

## Appendix: every differing type name

### Brutal.Vulkan (121 package-only)

- `Brutal.VulkanApi.StdVideoAV1CDEF.<CdefUvPriStrength>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1CDEF.<CdefUvSecStrength>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1CDEF.<CdefYPriStrength>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1CDEF.<CdefYSecStrength>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<ArCoeffsCbPlus_128>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<ArCoeffsCrPlus_128>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<ArCoeffsYPlus_128>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<PointCbScaling>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<PointCbValue>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<PointCrScaling>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<PointCrValue>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<PointYScaling>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1FilmGrain.<PointYValue>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1GlobalMotion.<GmType>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1LoopFilter.<LoopFilterRefDeltas>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1Segmentation.<FeatureEnabled>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1SequenceHeader.<Reserved1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoAV1TileInfo.<Reserved1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoDecodeAV1PictureInfo.<ExpectedFrameId>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoDecodeAV1PictureInfo.<OrderHints>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoDecodeAV1ReferenceInfo.<SavedOrderHints>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoDecodeH265PictureInfo.<RefPicSetLtCurr>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoDecodeH265PictureInfo.<RefPicSetStCurrAfter>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoDecodeH265PictureInfo.<RefPicSetStCurrBefore>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeAV1PictureInfo.<DeltaFrameIdMinus_1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeAV1PictureInfo.<RefFrameIdx>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeAV1PictureInfo.<RefOrderHint>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264ReferenceListsInfo.<RefPicList0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264ReferenceListsInfo.<RefPicList1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264ReferenceListsInfo.<Reserved1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264WeightTable.<LumaOffsetL0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264WeightTable.<LumaOffsetL1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264WeightTable.<LumaWeightL0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH264WeightTable.<LumaWeightL1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265LongTermRefPics.<DeltaPocMsbCycleLt>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265LongTermRefPics.<DeltaPocMsbPresentFlag>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265LongTermRefPics.<LtIdxSps>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265LongTermRefPics.<PocLsbLt>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265PictureInfo.<Reserved1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265ReferenceListsInfo.<ListEntryL0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265ReferenceListsInfo.<ListEntryL1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265ReferenceListsInfo.<RefPicList0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265ReferenceListsInfo.<RefPicList1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265WeightTable.<DeltaLumaWeightL0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265WeightTable.<DeltaLumaWeightL1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265WeightTable.<LumaOffsetL0>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoEncodeH265WeightTable.<LumaOffsetL1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH264HrdParameters.<BitRateValueMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH264HrdParameters.<CbrFlag>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH264HrdParameters.<CpbSizeValueMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265DecPicBufMgr.<MaxDecPicBufferingMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265DecPicBufMgr.<MaxLatencyIncreasePlus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265DecPicBufMgr.<MaxNumReorderPics>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265HrdParameters.<CpbCntMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265HrdParameters.<ElementalDurationInTcMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265LongTermRefPicsSps.<LtRefPicPocLsbSps>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265PictureParameterSet.<CbQpOffsetList>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265PictureParameterSet.<ColumnWidthMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265PictureParameterSet.<CrQpOffsetList>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265PictureParameterSet.<RowHeightMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265ScalingLists.<ScalingListDCCoef16x16>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265ShortTermRefPicSet.<DeltaPocS0Minus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265ShortTermRefPicSet.<DeltaPocS1Minus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265SubLayerHrdParameters.<BitRateDuValueMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265SubLayerHrdParameters.<BitRateValueMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265SubLayerHrdParameters.<CpbSizeDuValueMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoH265SubLayerHrdParameters.<CpbSizeValueMinus1>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoVP9Segmentation.<FeatureEnabled>e__FixedBuffer`
- `Brutal.VulkanApi.StdVideoVP9Segmentation.<SegmentationTreeProbs>e__FixedBuffer`
- `Brutal.VulkanApi.VkDataGraphTosaNameQualityARM.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkDeviceFaultInfoEXT.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkDeviceFaultInfoKHR.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkDeviceFaultVendorBinaryHeaderVersionOneKHR.<PipelineCacheUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkDeviceFaultVendorInfoKHR.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkDeviceGroupPresentCapabilitiesKHR.<PresentMask>e__FixedBuffer`
- `Brutal.VulkanApi.VkExtensionProperties.<ExtensionName>e__FixedBuffer`
- `Brutal.VulkanApi.VkLayerProperties.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkLayerProperties.<LayerName>e__FixedBuffer`
- `Brutal.VulkanApi.VkPartitionedAccelerationStructureWriteInstanceDataNV.<ExplicitAABB>e__FixedBuffer`
- `Brutal.VulkanApi.VkPerformanceCounterDescriptionARM.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPerformanceCounterDescriptionKHR.<Category>e__FixedBuffer`
- `Brutal.VulkanApi.VkPerformanceCounterDescriptionKHR.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkPerformanceCounterDescriptionKHR.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPerformanceCounterKHR.<Uuid>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceDataGraphOperationSupportARM.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceDriverProperties.<DriverInfo>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceDriverProperties.<DriverName>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceHostImageCopyProperties.<OptimalTilingLayoutUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceIdProperties.<DeviceLUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceIdProperties.<DeviceUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceIdProperties.<DriverUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceLayeredApiPropertiesKHR.<DeviceName>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceProperties.<DeviceName>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceProperties.<PipelineCacheUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceShaderModuleIdentifierPropertiesEXT.<ShaderModuleIdentifierAlgorithmUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceShaderObjectPropertiesEXT.<ShaderBinaryUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceToolProperties.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceToolProperties.<Layer>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceToolProperties.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceToolProperties.<Version>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceVulkan11Properties.<DeviceLUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceVulkan11Properties.<DeviceUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceVulkan11Properties.<DriverUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceVulkan12Properties.<DriverInfo>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceVulkan12Properties.<DriverName>e__FixedBuffer`
- `Brutal.VulkanApi.VkPhysicalDeviceVulkan14Properties.<OptimalTilingLayoutUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineBinaryKeyKHR.<Key>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineCacheHeaderVersionOne.<PipelineCacheUUID>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineExecutableInternalRepresentationKHR.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineExecutableInternalRepresentationKHR.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineExecutablePropertiesKHR.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineExecutablePropertiesKHR.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineExecutableStatisticKHR.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelineExecutableStatisticKHR.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkPipelinePropertiesIdentifierEXT.<PipelineIdentifier>e__FixedBuffer`
- `Brutal.VulkanApi.VkRenderPassSubpassFeedbackInfoEXT.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkShaderInstrumentationMetricDescriptionARM.<Description>e__FixedBuffer`
- `Brutal.VulkanApi.VkShaderInstrumentationMetricDescriptionARM.<Name>e__FixedBuffer`
- `Brutal.VulkanApi.VkShaderModuleIdentifierEXT.<Identifier>e__FixedBuffer`
- `Brutal.VulkanApi.VkVideoDecodeAV1PictureInfoKHR.<ReferenceNameSlotIndices>e__FixedBuffer`
- `Brutal.VulkanApi.VkVideoEncodeAV1PictureInfoKHR.<ReferenceNameSlotIndices>e__FixedBuffer`

### Brutal.Jolt (269 package-only)

- `Brutal.JoltApi.AABBTreeBuilder.Handle`
- `Brutal.JoltApi.AngleConstraintPart.Handle`
- `Brutal.JoltApi.AxisConstraintPart.Handle`
- `Brutal.JoltApi.Body.Handle`
- `Brutal.JoltApi.BodyActivationListener.Handle`
- `Brutal.JoltApi.BodyCreationSettings.Handle`
- `Brutal.JoltApi.BodyDrawFilter.Handle`
- `Brutal.JoltApi.BodyFilter.Handle`
- `Brutal.JoltApi.BodyInterface.Handle`
- `Brutal.JoltApi.BodyLockInterface.Handle`
- `Brutal.JoltApi.BodyLockInterfaceLocking.Handle`
- `Brutal.JoltApi.BodyLockInterfaceNoLock.Handle`
- `Brutal.JoltApi.BodyLockMultiRead.Handle`
- `Brutal.JoltApi.BodyLockMultiWrite.Handle`
- `Brutal.JoltApi.BodyLockRead.Handle`
- `Brutal.JoltApi.BodyLockWrite.Handle`
- `Brutal.JoltApi.BodyManager.Handle`
- `Brutal.JoltApi.BoxShape.Handle`
- `Brutal.JoltApi.BoxShapeSettings.Handle`
- `Brutal.JoltApi.BroadPhase.Handle`
- `Brutal.JoltApi.BroadPhaseBruteForce.Handle`
- `Brutal.JoltApi.BroadPhaseLayerFilter.Handle`
- `Brutal.JoltApi.BroadPhaseLayerInterface.Handle`
- `Brutal.JoltApi.BroadPhaseLayerInterfaceMask.Handle`
- `Brutal.JoltApi.BroadPhaseLayerInterfaceTable.Handle`
- `Brutal.JoltApi.BroadPhaseQuadTree.Handle`
- `Brutal.JoltApi.BroadPhaseQuery.Handle`
- `Brutal.JoltApi.ByteBuffer.Handle`
- `Brutal.JoltApi.CalculateSolverSteps.Handle`
- `Brutal.JoltApi.CapsuleShape.Handle`
- `Brutal.JoltApi.CapsuleShapeSettings.Handle`
- `Brutal.JoltApi.CastConvexVsTriangles.Handle`
- `Brutal.JoltApi.CastSphereVsTriangles.Handle`
- `Brutal.JoltApi.Character.Handle`
- `Brutal.JoltApi.CharacterBase.Handle`
- `Brutal.JoltApi.CharacterBaseSettings.Handle`
- `Brutal.JoltApi.CharacterContactListener.Handle`
- `Brutal.JoltApi.CharacterSettings.Handle`
- `Brutal.JoltApi.CharacterVirtual.Handle`
- `Brutal.JoltApi.CharacterVirtualSettings.Handle`
- `Brutal.JoltApi.CharacterVsCharacterCollision.Handle`
- `Brutal.JoltApi.CharacterVsCharacterCollisionSimple.Handle`
- `Brutal.JoltApi.CollideConvexVsTriangles.Handle`
- `Brutal.JoltApi.CollideSettingsBase.Handle`
- `Brutal.JoltApi.CollideShapeSettings.Handle`
- `Brutal.JoltApi.CollideSoftBodyVertexIterator.Handle`
- `Brutal.JoltApi.CollideSphereVsTriangles.Handle`
- `Brutal.JoltApi.CollisionCollectorTraitsCastRay.Handle`
- `Brutal.JoltApi.CollisionCollectorTraitsCastShape.Handle`
- `Brutal.JoltApi.CollisionCollectorTraitsCollideShape.Handle`
- `Brutal.JoltApi.CollisionDispatch.Handle`
- `Brutal.JoltApi.CollisionGroup.Handle`
- `Brutal.JoltApi.CompoundShape.Handle`
- `Brutal.JoltApi.CompoundShapeSettings.Handle`
- `Brutal.JoltApi.ConeConstraint.Handle`
- `Brutal.JoltApi.ConeConstraintSettings.Handle`
- `Brutal.JoltApi.Constraint.Handle`
- `Brutal.JoltApi.ConstraintManager.Handle`
- `Brutal.JoltApi.ConstraintSettings.Handle`
- `Brutal.JoltApi.ContactListener.Handle`
- `Brutal.JoltApi.ConvexHullBuilder.Handle`
- `Brutal.JoltApi.ConvexHullBuilder2D.Handle`
- `Brutal.JoltApi.ConvexHullShape.Handle`
- `Brutal.JoltApi.ConvexHullShapeSettings.Handle`
- `Brutal.JoltApi.ConvexShape.Handle`
- `Brutal.JoltApi.ConvexShapeSettings.Handle`
- `Brutal.JoltApi.CylinderShape.Handle`
- `Brutal.JoltApi.CylinderShapeSettings.Handle`
- `Brutal.JoltApi.DebugRenderer.Handle`
- `Brutal.JoltApi.DebugRendererPlayback.Handle`
- `Brutal.JoltApi.DebugRendererRecorder.Handle`
- `Brutal.JoltApi.DebugRendererSimple.Handle`
- `Brutal.JoltApi.DecoratedShape.Handle`
- `Brutal.JoltApi.DecoratedShapeSettings.Handle`
- `Brutal.JoltApi.DefaultBroadPhaseLayerFilter.Handle`
- `Brutal.JoltApi.DefaultObjectLayerFilter.Handle`
- `Brutal.JoltApi.DistanceConstraint.Handle`
- `Brutal.JoltApi.DistanceConstraintSettings.Handle`
- `Brutal.JoltApi.DualAxisConstraintPart.Handle`
- `Brutal.JoltApi.DummyCalculateSolverSteps.Handle`
- `Brutal.JoltApi.DynMatrix.Handle`
- `Brutal.JoltApi.EPAConvexHullBuilder.Handle`
- `Brutal.JoltApi.EPAPenetrationDepth.Handle`
- `Brutal.JoltApi.Ellipse.Handle`
- `Brutal.JoltApi.EmptyShape.Handle`
- `Brutal.JoltApi.EmptyShapeSettings.Handle`
- `Brutal.JoltApi.FPExceptionDisableDivByZero.Handle`
- `Brutal.JoltApi.FPExceptionDisableInvalid.Handle`
- `Brutal.JoltApi.FPExceptionDisableOverflow.Handle`
- `Brutal.JoltApi.FPExceptionsEnable.Handle`
- `Brutal.JoltApi.FPFlushDenormals.Handle`
- `Brutal.JoltApi.Factory.Handle`
- `Brutal.JoltApi.FixedConstraint.Handle`
- `Brutal.JoltApi.FixedConstraintSettings.Handle`
- `Brutal.JoltApi.GJKClosestPoint.Handle`
- `Brutal.JoltApi.GearConstraint.Handle`
- `Brutal.JoltApi.GearConstraintPart.Handle`
- `Brutal.JoltApi.GearConstraintSettings.Handle`
- `Brutal.JoltApi.GetTrianglesContextMultiVertexList.Handle`
- `Brutal.JoltApi.GetTrianglesContextVertexList.Handle`
- `Brutal.JoltApi.GroupFilter.Handle`
- `Brutal.JoltApi.GroupFilterTable.Handle`
- `Brutal.JoltApi.GroupFilterToIDMap.Handle`
- `Brutal.JoltApi.HeightFieldShape.Handle`
- `Brutal.JoltApi.HeightFieldShapeSettings.Handle`
- `Brutal.JoltApi.HingeConstraint.Handle`
- `Brutal.JoltApi.HingeConstraintSettings.Handle`
- `Brutal.JoltApi.HingeRotationConstraintPart.Handle`
- `Brutal.JoltApi.IDToGroupFilterMap.Handle`
- `Brutal.JoltApi.IDToMaterialMap.Handle`
- `Brutal.JoltApi.IDToShapeMap.Handle`
- `Brutal.JoltApi.IDToSharedSettingsMap.Handle`
- `Brutal.JoltApi.IgnoreMultipleBodiesFilter.Handle`
- `Brutal.JoltApi.IgnoreSingleBodyFilter.Handle`
- `Brutal.JoltApi.IgnoreSingleBodyFilterChained.Handle`
- `Brutal.JoltApi.IndependentAxisConstraintPart.Handle`
- `Brutal.JoltApi.InternalEdgeRemovingCollector.Handle`
- `Brutal.JoltApi.IslandBuilder.Handle`
- `Brutal.JoltApi.JobSystem.Handle`
- `Brutal.JoltApi.JobSystemSingleThreaded.Handle`
- `Brutal.JoltApi.JobSystemThreadPool.Handle`
- `Brutal.JoltApi.JobSystemWithBarrier.Handle`
- `Brutal.JoltApi.LFHMAllocator.Handle`
- `Brutal.JoltApi.LFHMAllocatorContext.Handle`
- `Brutal.JoltApi.LargeIslandSplitter.Handle`
- `Brutal.JoltApi.LinearCurve.Handle`
- `Brutal.JoltApi.MassProperties.Handle`
- `Brutal.JoltApi.MaterialToIDMap.Handle`
- `Brutal.JoltApi.MeshShape.Handle`
- `Brutal.JoltApi.MeshShapeSettings.Handle`
- `Brutal.JoltApi.MortonCode.Handle`
- `Brutal.JoltApi.MotionProperties.Handle`
- `Brutal.JoltApi.MotorSettings.Handle`
- `Brutal.JoltApi.MotorcycleController.Handle`
- `Brutal.JoltApi.MotorcycleControllerSettings.Handle`
- `Brutal.JoltApi.MutableCompoundShape.Handle`
- `Brutal.JoltApi.MutableCompoundShapeSettings.Handle`
- `Brutal.JoltApi.NarrowPhaseQuery.Handle`
- `Brutal.JoltApi.ObjectLayerFilter.Handle`
- `Brutal.JoltApi.ObjectLayerPairFilter.Handle`
- `Brutal.JoltApi.ObjectLayerPairFilterMask.Handle`
- `Brutal.JoltApi.ObjectLayerPairFilterTable.Handle`
- `Brutal.JoltApi.ObjectVsBroadPhaseLayerFilter.Handle`
- `Brutal.JoltApi.ObjectVsBroadPhaseLayerFilterMask.Handle`
- `Brutal.JoltApi.ObjectVsBroadPhaseLayerFilterTable.Handle`
- `Brutal.JoltApi.OffsetCenterOfMassShape.Handle`
- `Brutal.JoltApi.OffsetCenterOfMassShapeSettings.Handle`
- `Brutal.JoltApi.OrientedBox.Handle`
- `Brutal.JoltApi.PathConstraint.Handle`
- `Brutal.JoltApi.PathConstraintPath.Handle`
- `Brutal.JoltApi.PathConstraintPathHermite.Handle`
- `Brutal.JoltApi.PathConstraintSettings.Handle`
- `Brutal.JoltApi.PhysicsLock.Handle`
- `Brutal.JoltApi.PhysicsMaterial.Handle`
- `Brutal.JoltApi.PhysicsMaterialSimple.Handle`
- `Brutal.JoltApi.PhysicsScene.Handle`
- `Brutal.JoltApi.PhysicsStepListener.Handle`
- `Brutal.JoltApi.PhysicsStepListenerContext.Handle`
- `Brutal.JoltApi.PhysicsSystem.Handle`
- `Brutal.JoltApi.PhysicsUpdateContext.Handle`
- `Brutal.JoltApi.PlaneShape.Handle`
- `Brutal.JoltApi.PlaneShapeSettings.Handle`
- `Brutal.JoltApi.PointConstraint.Handle`
- `Brutal.JoltApi.PointConstraintPart.Handle`
- `Brutal.JoltApi.PointConstraintSettings.Handle`
- `Brutal.JoltApi.PolyhedronSubmergedVolumeCalculator.Handle`
- `Brutal.JoltApi.PulleyConstraint.Handle`
- `Brutal.JoltApi.PulleyConstraintSettings.Handle`
- `Brutal.JoltApi.QuadTree.Handle`
- `Brutal.JoltApi.RTTI.Handle`
- `Brutal.JoltApi.RackAndPinionConstraint.Handle`
- `Brutal.JoltApi.RackAndPinionConstraintPart.Handle`
- `Brutal.JoltApi.RackAndPinionConstraintSettings.Handle`
- `Brutal.JoltApi.Ragdoll.Handle`
- `Brutal.JoltApi.RagdollSettings.Handle`
- `Brutal.JoltApi.RayCastSettings.Handle`
- `Brutal.JoltApi.RayInvDirection.Handle`
- `Brutal.JoltApi.ReversedShapeFilter.Handle`
- `Brutal.JoltApi.RotatedTranslatedShape.Handle`
- `Brutal.JoltApi.RotatedTranslatedShapeSettings.Handle`
- `Brutal.JoltApi.RotationEulerConstraintPart.Handle`
- `Brutal.JoltApi.RotationQuatConstraintPart.Handle`
- `Brutal.JoltApi.ScaledShape.Handle`
- `Brutal.JoltApi.ScaledShapeSettings.Handle`
- `Brutal.JoltApi.Semaphore.Handle`
- `Brutal.JoltApi.Shape.Handle`
- `Brutal.JoltApi.ShapeCastSettings.Handle`
- `Brutal.JoltApi.ShapeFilter.Handle`
- `Brutal.JoltApi.ShapeFunctions.Handle`
- `Brutal.JoltApi.ShapeSettings.Handle`
- `Brutal.JoltApi.ShapeToIDMap.Handle`
- `Brutal.JoltApi.SharedSettingsToIDMap.Handle`
- `Brutal.JoltApi.SimShapeFilter.Handle`
- `Brutal.JoltApi.SimShapeFilterWrapper.Handle`
- `Brutal.JoltApi.SixDOFConstraint.Handle`
- `Brutal.JoltApi.SixDOFConstraintSettings.Handle`
- `Brutal.JoltApi.SkeletalAnimation.Handle`
- `Brutal.JoltApi.Skeleton.Handle`
- `Brutal.JoltApi.SkeletonMapper.Handle`
- `Brutal.JoltApi.SkeletonPose.Handle`
- `Brutal.JoltApi.SliderConstraint.Handle`
- `Brutal.JoltApi.SliderConstraintSettings.Handle`
- `Brutal.JoltApi.SoftBodyContactListener.Handle`
- `Brutal.JoltApi.SoftBodyCreationSettings.Handle`
- `Brutal.JoltApi.SoftBodyManifold.Handle`
- `Brutal.JoltApi.SoftBodyMotionProperties.Handle`
- `Brutal.JoltApi.SoftBodyShape.Handle`
- `Brutal.JoltApi.SoftBodySharedSettings.Handle`
- `Brutal.JoltApi.SoftBodyUpdateContext.Handle`
- `Brutal.JoltApi.SpecifiedBroadPhaseLayerFilter.Handle`
- `Brutal.JoltApi.SpecifiedObjectLayerFilter.Handle`
- `Brutal.JoltApi.Sphere.Handle`
- `Brutal.JoltApi.SphereShape.Handle`
- `Brutal.JoltApi.SphereShapeSettings.Handle`
- `Brutal.JoltApi.SpringPart.Handle`
- `Brutal.JoltApi.SpringSettings.Handle`
- `Brutal.JoltApi.StateRecorder.Handle`
- `Brutal.JoltApi.StateRecorderFilter.Handle`
- `Brutal.JoltApi.StateRecorderImpl.Handle`
- `Brutal.JoltApi.StaticCompoundShape.Handle`
- `Brutal.JoltApi.StaticCompoundShapeSettings.Handle`
- `Brutal.JoltApi.StreamIn.Handle`
- `Brutal.JoltApi.StreamInWrapper.Handle`
- `Brutal.JoltApi.StreamOut.Handle`
- `Brutal.JoltApi.StreamOutWrapper.Handle`
- `Brutal.JoltApi.SubShapeIDCreator.Handle`
- `Brutal.JoltApi.SwingTwistConstraint.Handle`
- `Brutal.JoltApi.SwingTwistConstraintPart.Handle`
- `Brutal.JoltApi.SwingTwistConstraintSettings.Handle`
- `Brutal.JoltApi.TaperedCapsuleShape.Handle`
- `Brutal.JoltApi.TaperedCapsuleShapeSettings.Handle`
- `Brutal.JoltApi.TaperedCylinderShape.Handle`
- `Brutal.JoltApi.TaperedCylinderShapeSettings.Handle`
- `Brutal.JoltApi.TempAllocator.Handle`
- `Brutal.JoltApi.TempAllocatorImpl.Handle`
- `Brutal.JoltApi.TempAllocatorImplWithMallocFallback.Handle`
- `Brutal.JoltApi.TempAllocatorMalloc.Handle`
- `Brutal.JoltApi.TrackedVehicleController.Handle`
- `Brutal.JoltApi.TrackedVehicleControllerSettings.Handle`
- `Brutal.JoltApi.TransformedShape.Handle`
- `Brutal.JoltApi.TriangleShape.Handle`
- `Brutal.JoltApi.TriangleShapeSettings.Handle`
- `Brutal.JoltApi.TriangleSplitter.Handle`
- `Brutal.JoltApi.TriangleSplitterBinning.Handle`
- `Brutal.JoltApi.TriangleSplitterMean.Handle`
- `Brutal.JoltApi.TwoBodyConstraint.Handle`
- `Brutal.JoltApi.TwoBodyConstraintSettings.Handle`
- `Brutal.JoltApi.VehicleCollisionTester.Handle`
- `Brutal.JoltApi.VehicleCollisionTesterCastCylinder.Handle`
- `Brutal.JoltApi.VehicleCollisionTesterCastSphere.Handle`
- `Brutal.JoltApi.VehicleCollisionTesterRay.Handle`
- `Brutal.JoltApi.VehicleConstraint.Handle`
- `Brutal.JoltApi.VehicleConstraintSettings.Handle`
- `Brutal.JoltApi.VehicleController.Handle`
- `Brutal.JoltApi.VehicleControllerSettings.Handle`
- `Brutal.JoltApi.VehicleEngine.Handle`
- `Brutal.JoltApi.VehicleEngineSettings.Handle`
- `Brutal.JoltApi.VehicleTrack.Handle`
- `Brutal.JoltApi.VehicleTrackSettings.Handle`
- `Brutal.JoltApi.VehicleTransmission.Handle`
- `Brutal.JoltApi.VehicleTransmissionSettings.Handle`
- `Brutal.JoltApi.Wheel.Handle`
- `Brutal.JoltApi.WheelSettings.Handle`
- `Brutal.JoltApi.WheelSettingsTV.Handle`
- `Brutal.JoltApi.WheelSettingsWV.Handle`
- `Brutal.JoltApi.WheelTV.Handle`
- `Brutal.JoltApi.WheelWV.Handle`
- `Brutal.JoltApi.WheeledVehicleController.Handle`
- `Brutal.JoltApi.WheeledVehicleControllerSettings.Handle`

### Brutal.ImGui (16 package-only)

- `Brutal.ImGuiApi.ImFontConfig.<Name>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiContext.<ContextName>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiContext.<DragDropPayloadBufLocal>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiContext.<FramerateSecPerFrame>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiContext.<TempKeychordName>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiIO.<MouseClickedTime>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiIO.<MouseDownDuration>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiIO.<MouseDownDurationPrev>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiIO.<MouseDragMaxDistanceSqr>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiIO.<MouseReleasedTime>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiPayload.<DataType>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiTextBuffer.<EmptyString>e__FixedBuffer`
- `Brutal.ImGuiApi.ImGuiTextFilter.<InputBuf>e__FixedBuffer`
- `Brutal.ImGuiApi.Internal.ImGuiStackLevelInfo.<Desc>e__FixedBuffer`
- `Brutal.ImGuiApi.Internal.ImGuiTypingSelectState.<SearchBuffer>e__FixedBuffer`
- `Brutal.ImGuiApi.Internal.stbrp_context_opaque.<data>e__FixedBuffer`

### Brutal.Fmod (29 package-only)

- `Brutal.FmodApi.Channel.Handle`
- `Brutal.FmodApi.ChannelControl.Handle`
- `Brutal.FmodApi.ChannelGroup.Handle`
- `Brutal.FmodApi.Dsp.Handle`
- `Brutal.FmodApi.DspConnection.Handle`
- `Brutal.FmodApi.DspDescription.<Name>e__FixedBuffer`
- `Brutal.FmodApi.DspLoudnessMeterInfoType.<LoudnessHistogram>e__FixedBuffer`
- `Brutal.FmodApi.DspLoudnessMeterWeightingType.<ChannelWeight>e__FixedBuffer`
- `Brutal.FmodApi.DspMeteringInfo.<PeakLevel>e__FixedBuffer`
- `Brutal.FmodApi.DspMeteringInfo.<RmsLevel>e__FixedBuffer`
- `Brutal.FmodApi.DspParameter3dAttributesMulti.<Weight>e__FixedBuffer`
- `Brutal.FmodApi.DspParameterDesc.<Label>e__FixedBuffer`
- `Brutal.FmodApi.DspParameterDesc.<Name>e__FixedBuffer`
- `Brutal.FmodApi.DspParameterDynamicResponse.<Rms>e__FixedBuffer`
- `Brutal.FmodApi.DspParameterFft.<Spectrum>e__FixedBuffer`
- `Brutal.FmodApi.FmodSystem.Handle`
- `Brutal.FmodApi.Geometry.Handle`
- `Brutal.FmodApi.Polygon.Handle`
- `Brutal.FmodApi.Reverb3d.Handle`
- `Brutal.FmodApi.Sound.Handle`
- `Brutal.FmodApi.SoundGroup.Handle`
- `Brutal.FmodApi.SyncPoint.Handle`
- `Brutal.FmodApi.Studio.Bank.Handle`
- `Brutal.FmodApi.Studio.Bus.Handle`
- `Brutal.FmodApi.Studio.CommandReplay.Handle`
- `Brutal.FmodApi.Studio.EventDescription.Handle`
- `Brutal.FmodApi.Studio.EventInstance.Handle`
- `Brutal.FmodApi.Studio.FmodStudioSystem.Handle`
- `Brutal.FmodApi.Studio.Vca.Handle`

### Brutal.Sdl (23 package-only)

- `Brutal.SdlApi.SdlAudioStream.Handle`
- `Brutal.SdlApi.SdlCamera.Handle`
- `Brutal.SdlApi.SdlCursor.Handle`
- `Brutal.SdlApi.SdlEvent.<padding>e__FixedBuffer`
- `Brutal.SdlApi.SdlGamepad.Handle`
- `Brutal.SdlApi.SdlGamepadSensorEvent.<data>e__FixedBuffer`
- `Brutal.SdlApi.SdlGpuDevice.Handle`
- `Brutal.SdlApi.SdlGuid.<data>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticCondition.<center>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticCondition.<deadband>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticCondition.<left_coeff>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticCondition.<left_sat>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticCondition.<right_coeff>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticCondition.<right_sat>e__FixedBuffer`
- `Brutal.SdlApi.SdlHapticDirection.<dir>e__FixedBuffer`
- `Brutal.SdlApi.SdlJoystick.Handle`
- `Brutal.SdlApi.SdlPixelFormatDetails.<padding>e__FixedBuffer`
- `Brutal.SdlApi.SdlRenderer.Handle`
- `Brutal.SdlApi.SdlSensorEvent.<data>e__FixedBuffer`
- `Brutal.SdlApi.SdlTexture.Handle`
- `Brutal.SdlApi.SdlVirtualJoystickDesc.<padding2>e__FixedBuffer`
- `Brutal.SdlApi.SdlVirtualJoystickTouchpadDesc.<padding>e__FixedBuffer`
- `Brutal.SdlApi.SdlWindow.Handle`

## Extension-block limitation

Extension-block emission was added to `symbol_index.cs` before the pages were written. It recovers instance members declared in C# `extension<T>(T receiver)` blocks and adds the receiver as the first parameter. Counts:

| Library family | Blocks | Public members |
| --- | ---: | ---: |
| Vulkan | 0 | 0 |
| Vulkan.Abstractions | 0 | 0 |
| Vulkan.Vma | 1 | 71 |
| Jolt | 0 | 0 |
| ImGui family | 0 | 0 |
| Sdl | 0 | 0 |

The VMA block hid 71 members before the fix. The scanner still omits inactive `#if` branches because it parses with `LanguageVersion.Preview` and no preprocessor symbols. Counts are platform-neutral source counts, not build-specific counts.
