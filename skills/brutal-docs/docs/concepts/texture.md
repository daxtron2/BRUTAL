# Textures

**Subsystem:** `texture`
**Libraries:** `Brutal.Texture` (`Brutal.TextureApi`, `Brutal.TextureApi.Stb`, `Brutal.TextureApi.Ktx`, `Brutal.TextureApi.Gli`)
**Sample:** [`samples/Docs/DocsTexture.cs`](../../samples/Docs/DocsTexture.cs) pinned to `Ahwoo.Brutal.Texture@2026.10.3`

**Verification scope:** both (source and `Ahwoo.Brutal.Texture@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Texture@2026.10.3`: None found. `compare_types.py` reports 39 public types on both sides, with no missing or extra type.

## Purpose

`Brutal.Texture` gives texture data one interface and one file-level entry point. `ITexture` exposes the payload, the extent, the format, and the layer, level, face and dimension counts. **Verified** (`Brutal.Texture/ITexture.cs`, `ITexture`).

`TextureLoader` and `TextureWriter` choose a backend from the extension or the `FormatType`. Three backends implement the interface: `StbTexture` wraps stb_image, `KtxTexture` wraps the KTX library, and `GliTexture` wraps GLI. **Verified** (`Brutal.Texture/TextureLoader.cs`, `LoadFromFile`, `Brutal.Texture/TextureWriter.cs`, `SaveToFile`, `Brutal.Texture/Stb/StbTexture.cs`, `Brutal.Texture/Ktx/KtxTexture.cs`, `Brutal.Texture/Gli/GliTexture.cs`).

The loader counts live and lifetime loads, and can record a stack trace per load when tracing is enabled. `ScopedTexture` turns an `ITexture` into a disposable so a `using` block unloads it. **Verified** (`Brutal.Texture/TextureLoader.cs`, `TotalLoadedCount`, `CurrentLoadedCount`, `LoadDiagnostics`, `Brutal.Texture/ScopedTexture.cs`, `ScopedTexture`).

The checkout has no project files. **Verified** (repository root listing: no `.sln`, `.csproj`, or `Directory.*` file). Every result quoted from `samples/Docs/DocsTexture.cs` comes from the pinned packages, not from this checkout.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `ITexture` | `Brutal.TextureApi` | Payload and shape contract implemented by all three backends and by `GenericTexture`. | **Verified** (`Brutal.Texture/ITexture.cs`, `ITexture`) |
| `TextureFormat` | `Brutal.TextureApi` | 250 formats numbered as Vulkan `VkFormat` values, which the KTX backend uses directly. | **Verified** (`Brutal.Texture/TextureFormat.cs`, `samples/Docs/DocsTexture.cs` maps all 250 members to `Ahwoo.BRUTAL.Vulkan@2026.10.3` `VkFormat` by name and prints `PASS every TextureFormat member matches a VkFormat member by name and value`, `PASS the 250 matches land on 250 distinct VkFormat values`, and `TextureFormat/VkFormat: 250/250 name and value pairs equal, alias spellings=3, vkAliases=57, vkOnly=48`) |
| `TextureLoader` | `Brutal.TextureApi` | File and memory loading, extension lookup, unload, counters, load tracing. | **Verified** (`Brutal.Texture/TextureLoader.cs`, `LoadFromFile`, `Unload`, `GetCurrentTracedLoads`) |
| `TextureWriter` | `Brutal.TextureApi` | File saving by extension, dispatching to the KTX, Stb or GLI writer. | **Verified** (`Brutal.Texture/TextureWriter.cs`, `SaveToFile`) |
| `TextureDescriptor` | `Brutal.TextureApi` | Stack-only property bag for saving without an `ITexture`. | **Verified** (`Brutal.Texture/TextureDescriptor.cs`, `samples/Docs/DocsTexture.cs` prints `Descriptor KTX2: levels=1 bytes=256`) |
| `TextureLoadSettings` | `Brutal.TextureApi` | Empty base class for backend load options. | **Verified** (`Brutal.Texture/TextureLoadSettings.cs`, `TextureLoadSettings`) |
| `ITextureExtensions.ScopedTexture` | `Brutal.TextureApi` | `ref struct` wrapper whose `Dispose` unloads through `TextureLoader`. | **Verified** (`Brutal.Texture/ScopedTexture.cs`, `ScopedTexture.Dispose`, `samples/Docs/DocsTexture.cs` prints `ScopedTexture: current count 1 -> 0`) |
| `DerivedTexturePropertiesExtensions` | `Brutal.TextureApi` | `Is2d`, `Width`, `Height` and per-level `Extent(level)` on any `ITexture`. | **Verified** (`Brutal.Texture/DerivedTexturePropertiesExtensions.cs`, `samples/Docs/DocsTexture.cs` prints `PASS source Extent(1)`) |
| `TexelCount3` | `Brutal.TextureApi` | Record struct with the texel counts on each axis. | **Verified** (`Brutal.Texture/TexelCount3.cs`, `TexelCount3`) |
| `StbTexture8`, `StbTexture16`, `StbTextureF` | `Brutal.TextureApi.Stb` | stb-backed 8-bit, 16-bit and float textures. Every instance is 2D with one level, layer and face. | **Verified** (`Brutal.Texture/Stb/StbTexture.cs`, `LevelCount`, `samples/Docs/DocsTexture.cs` prints `PNG: type=StbTexture8 8x8 format=R8G8B8A8_UNorm levels=1 layers=1 faces=1 bytes=256`) |
| `KtxTexture` | `Brutal.TextureApi.Ktx` | KTX1 or KTX2 texture, with lazy loading, mip chains, and native save. | **Verified** (`Brutal.Texture/Ktx/KtxTexture.cs`, `KtxTexture`, `samples/Docs/DocsTexture.cs` prints `Mip KTX2: levels=4 bytes=340`) |
| `GliTexture` | `Brutal.TextureApi.Gli` | GLI-backed texture for DDS, KTX and KMG containers. | **Verified** (`Brutal.Texture/Gli/GliTexture.cs`, `GliTexture`, `samples/Docs/DocsTexture.cs` prints `DDS: type=GliTexture format=R8G8B8A8_UNorm levels=1 bytes=256`) |
| `TextureException` | `Brutal.TextureApi` | Base exception for Stb, KTX and GLI failures. `StbTextureWriteException` is outside it. | **Verified** (`Brutal.Texture/TextureException.cs`, `StbTextureException`, `KtxTextureException`, `GliTextureException` derive from it, `Brutal.Texture/Stb/StbTextureWriter.cs`, `StbTextureWriteException`) |

## Lifecycle

1. Produce a texture. Load one with `TextureLoader.LoadFromFile`, or build one in memory. `GenericTexture` in `Brutal.Texture.Abstractions` implements `ITexture` and allocates its own storage. **Verified** (`samples/Docs/DocsTexture.cs` builds `GenericTexture.Defaults.RGBA8UNorm(new int2(8, 8))` and prints `Source: 8x8 format=R8G8B8A8_UNorm levels=1 layers=1 faces=1 rowPitch=32 bytes=256`).
2. Fill the payload through `Data`. The sample copies 256 bytes into `source.Data` and reads them back unchanged. **Verified** (`samples/Docs/DocsTexture.cs` prints `PASS source payload`).
3. Save with `TextureWriter.SaveToFile(texture, path)`, or with a backend writer that takes a `TextureDescriptor`. The extension picks the backend. **Verified** (`Brutal.Texture/TextureWriter.cs`, `SaveToFile`, `samples/Docs/DocsTexture.cs` prints `PASS png file written` and `PASS ktx2 file written`).
4. Read the container back with `TextureLoader.LoadFromFile`, or decode bytes already in memory with `TextureLoader.LoadFromMemory(data, TextureLoader.FormatType.Png)`. Both record the load in the counters. **Verified** (`samples/Docs/DocsTexture.cs` prints `Memory PNG: format=R8G8B8A8_UNorm levels=1 bytes=256` and `PASS two loads counted as current`).
5. Query shape and payload. `Extent`, `Format`, `LevelCount`, `LayerCount`, `FaceCount`, `RowPitch(level)` and `ImageData(level, layer, face)` answer from the backend. **Verified** (`samples/Docs/DocsTexture.cs` prints `PASS loaded ktx2 extent`, `PASS loaded ktx2 format`, `PASS loaded ktx2 level count`, `PASS loaded ktx2 row pitch`, and `PASS loaded ktx2 payload`).
6. Release with `TextureLoader.Unload(texture)`, or hand the texture to a `ScopedTexture` through `texture.Using()` so scope exit unloads it. `Unload` decrements `CurrentLoadedCount` and calls the backend's `Destroy`. **Verified** (`Brutal.Texture/TextureLoader.cs`, `Unload`, `samples/Docs/DocsTexture.cs` prints `PASS scoped dispose unloads the texture` and `PASS current count returns to the starting value`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses [stb](stb.md) | The Stb `Loader` calls `Stb.Load`, `Load16` and `LoadF` for files and the matching memory loads, and `Stb.Writer` calls `WritePng`, `WriteBmp`, `WriteTga`, `WriteJpg` and `WriteHdr`. | **Verified** (`Brutal.Texture/Stb/StbTextureLoader.cs`, `LoadFromFile`, `Brutal.Texture/Stb/StbTextureWriter.cs`, `SaveToFile`) |
| Uses [KTX](ktx.md) | The KTX `Converter` calls `KtxTexture2.Create` and copies into `GetData()`. The loader calls `KtxTexture.CreateFromNamedFile`, `KtxTexture2.CreateFromMemory` and `TranscodeBasis`. `KtxTexture` calls `GetData`, `GetDataSize`, `GetImageData`, `GetVkFormat`, `LoadImageData` and `WriteToNamedFile`. | **Verified** (`Brutal.Texture/Ktx/KtxConverter.cs`, `ToKtxTexture2Handle`, `Brutal.Texture/Ktx/KtxTextureLoader.cs`, `LoadFromFile`, `Transcode`, `Brutal.Texture/Ktx/KtxTexture.cs`, all members) |
| Uses [GLI](gli.md) | `GliTexture` holds `GliApi.Gli.Texture`. `GliConversionUtils` builds one with a `Target`, a `Format` and `Swizzles.Identity`, and `Gli.Writer` calls `Save`. | **Verified** (`Brutal.Texture/Gli/GliTexture.cs`, `GliTexture`, `Brutal.Texture/Gli/GliConversionUtils.cs`, `ToGliTexture`, `Brutal.Texture/Gli/GliTextureWriter.cs`, `SaveToFileImpl`) |
| Uses [core](core.md) | `ByteSize` carries row pitches and payload sizes. `INullable` and `Brutal.Pointers.Extensions.AsPointer` are used by the Stb and GLI loaders. `ByteSize` is the return type of `ITexture.RowPitch`. | **Verified** (`Brutal.Texture/ITexture.cs`, `RowPitch`, `Brutal.Texture/Stb/StbTexture.cs`, `ByteSize.Of`, `Brutal.Texture/Gli/GliTextureLoader.cs`, `using Brutal.Pointers.Extensions`) |
| Uses [numerics](numerics.md) | `int2` carries the Stb extent and `int3` is not used. | **Verified** (`Brutal.Texture/Stb/StbTexture.cs`, `CreateInfo.Extent`, `Brutal.Texture/Stb/StbTextureLoader.cs`, `new int2(...)`) |
| Works with [texture abstractions](texture-abstractions.md) | `GenericTexture` implements `ITexture` and is the usual source for a save. `Brutal.Texture` does not reference the abstractions assembly. The sample references both. | **Verified** (`Brutal.Texture/` has no `using Brutal.TextureApi.Abstractions`, `Brutal.Texture/Ktx/KtxConverter.cs`, `ToKtxTexture2Handle` accepts only `ITexture`, `samples/Docs/DocsTexture.cs`, the package list) |
| Used by `Brutal.Texture.Abstractions` | The abstractions package depends on `Ahwoo.BRUTAL.Texture` 2026.10.3 and implements `ITexture`. | **Verified** (`C:/Users/daxtr/.nuget/packages/ahwoo.brutal.texture.abstractions/2026.10.3/ahwoo.brutal.texture.abstractions.nuspec`, the dependency group) |

## Related pages

- [Brutal.Texture API](../api/texture.md)
- [stb](stb.md)
- [KTX](ktx.md)
- [GLI](gli.md)
- [texture abstractions](texture-abstractions.md)

## Constraints and gotchas

- `TextureFormat` maps one-to-one into `VkFormat` without covering it. All 250 members have a `VkFormat` member with the same name (underscores removed) and the same number. `VkFormat` declares 356 names for 299 values, so 57 names are aliases, and 48 formats have no `TextureFormat` member: 30 ASTC 3x3x3 to 6x6x6 `_EXT` block formats, `R8BoolARM`, the three ARM float-encoding formats and 14 ARM packed formats. Three `TextureFormat` members use the alias spelling of a value that `VkFormat` also declares under its promoted name: `R16G16S105NV` is `R16G16Sfixed5NV`, `A1B5G5R5_UNorm_Pack16KHR` is `A1B5G5R5UNormPack16`, and `A8_UNormKHR` is `A8UNorm`. **Verified** (`samples/Docs/DocsTexture.cs` prints `PASS three TextureFormat members use a VkFormat alias spelling`, `PASS the alias spellings are R16G16S105NV, A1B5G5R5_UNorm_Pack16KHR and A8_UNormKHR`, `PASS 48 VkFormat formats have no TextureFormat member`, and `TextureFormat/VkFormat: 250/250 name and value pairs equal, alias spellings=3, vkAliases=57, vkOnly=48`).
- Dispatch is by extension, not by content. A PNG renamed to `.dds` reaches the GLI loader and fails, while the same bytes renamed to `.tga` decode through stb. **Verified** (`samples/Docs/DocsTexture.cs` prints `PASS a png renamed to dds fails in the GLI loader` and `PASS a png renamed to tga decodes through stb`).
- The KTX extension set is tested before the GLI set, so a `.ktx` path handled by `TextureWriter` receives a KTX2 container and is read back by the KTX loader. Only `.kmg` and `.dds` reach GLI. **Verified** (`Brutal.Texture/TextureWriter.cs`, `SaveToFile`, `Brutal.Texture/Gli/GliTextureLoader.cs`, `SupportedExtensions`, `samples/Docs/DocsTexture.cs` prints `.ktx: type=KtxTexture format=R8G8B8A8_UNorm bytes=256`).
- `TextureWriter` has no memory overload. `TextureLoader.LoadFromMemory` exists, so saving to memory is not offered by this library. **Verified** (`Brutal.Texture/TextureWriter.cs`, the single `SaveToFile` method, `Brutal.Texture/TextureLoader.cs`, `LoadFromMemory`).
- gif, pgm, pic, ppm and psd decode but do not encode. `TextureWriter` throws `NotSupportedException` for them. **Verified** (`Brutal.Texture/Stb/StbTextureLoader.cs`, `SupportedExtensions`, `Brutal.Texture/Stb/StbTextureWriter.cs`, `SupportedExtensions`, `samples/Docs/DocsTexture.cs` prints `PASS gif is load-only`).
- PNG keeps one level. Writing a four-level texture as PNG and loading it back yields one level holding the source level 0. **Verified** (`samples/Docs/DocsTexture.cs` prints `Mip PNG: levels=1 bytes=256` and `PASS mip chain png stores the first level`).
- KTX2 keeps the whole mip chain. A four-level 8x8 RGBA8 texture round-trips as 340 bytes with pitches 32, 16, 8 and 4. **Verified** (`samples/Docs/DocsTexture.cs` prints `Mip KTX2: levels=4 bytes=340 pitches=32,16,8,4`).
- Stb textures always report `LevelCount`, `LayerCount` and `FaceCount` of 1 and `DimensionCount` of 2, and `ImageData` rejects any index other than 0. **Verified** (`Brutal.Texture/Stb/StbTexture.cs`, `LevelCount`, `ImageData`, `samples/Docs/DocsTexture.cs` prints `PASS png image data level check`).
- `StbTextureWriteException` derives from `Exception`, not from `TextureException`, so a `catch (TextureException)` does not see it. **Verified** (`Brutal.Texture/Stb/StbTextureWriter.cs`, `StbTextureWriteException`, `samples/Docs/DocsTexture.cs` catches it by its own type).
- Three namespaces declare a public `Loader` and `Writer` pair, so `using` all three namespaces at once requires qualified names at the call site. **Verified** (`docs/api/texture.index.md`, rows `Loader` under `Brutal.TextureApi.Stb`, `Brutal.TextureApi.Ktx` and `Brutal.TextureApi.Gli`, and `Writer` in the same three).
- `Unload` accepts only `StbTexture`, `KtxTexture` and `GliTexture`. Any other `ITexture`, including a `GenericTexture`, throws `ArgumentException`. **Verified** (`Brutal.Texture/TextureLoader.cs`, `Unload`, `samples/Docs/DocsTexture.cs` prints `PASS unload rejects a texture not loaded by TextureLoader`).
- Load counters are static and process-wide, so they measure every texture in the process. **Verified** (`Brutal.Texture/TextureLoader.cs`, `_totalLoadedCount`, `_currentLoadedCount`, `samples/Docs/DocsTexture.cs` compares relative values).
- Friendly traces drop frames that have no declaring namespace. A loader written in top-level statements produces an empty frame list even though the load is tracked. **Verified** (`Brutal.Texture/Resources/StackTraceFormatting.cs`, `GetFirstClientStackFrameIndex`, `samples/Docs/DocsTexture.cs` prints `Trace: loads=1 frames=0`).
- Default transcode target for a supercompressed KTX2 file is `KtxTranscodeFmt.Bc7Rgba`. The loader transcodes with `HighQuality` before returning. **Verified** (`Brutal.Texture/Ktx/KtxTextureLoader.cs`, `LoadSettings.SuperCompressionTranscodeFormat`, `Transcode`).
- `ScopedTexture` is a `ref struct`, so it cannot be stored in a field, boxed, or captured by a lambda. **Verified** (`Brutal.Texture/ScopedTexture.cs`, `public ref struct ScopedTexture`, `samples/Docs/DocsTexture.cs` prints `PASS ScopedTexture is a ref struct`).

## Minimal example

```csharp
var source = GenericTexture.Defaults.RGBA8UNorm(new int2(Width, Height));
original.CopyTo(source.Data);

TextureWriter.SaveToFile(source, pngPath);
TextureWriter.SaveToFile(source, ktx2Path);

var ktx = TextureLoader.LoadFromFile(ktx2Path);
Check(ktx.Extent == new TexelCount3(Width, Height, 1), "loaded ktx2 extent");
Check(ktx.Format == rgba8, "loaded ktx2 format");
Check(ktx.LevelCount == 1, "loaded ktx2 level count");
Check(ktx.Data.SequenceEqual(original), "loaded ktx2 payload");
```

The full sample also covers the mip chain, descriptor writes, lazy loads, Stb channel forcing, GLI conversions, tracing, and the rejection paths. **Verified** (`samples/Docs/DocsTexture.cs` prints `All assertions passed.`).

## Inferences

| Claim | Evidence | Confidence |
| --- | --- | --- |
| A KTX1 container passed to `TextureLoader.LoadFromMemory` with `FormatType.Ktx` fails, because `Brutal.TextureApi.Ktx.Loader.LoadFromMemory` only calls `KtxTexture2.CreateFromMemory`. | `Brutal.Texture/Ktx/KtxTextureLoader.cs`, `LoadFromMemory`. The file overload uses the version-agnostic `KtxTexture.CreateFromNamedFile`. | medium |
