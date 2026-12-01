# KTX textures

**Subsystem:** `ktx`
**Libraries:** `Brutal.Ktx` (`Brutal.KtxApi`, `Brutal.KtxApi.Abstractions`)
**Sample:** [`samples/Docs/DocsKtx.cs`](../../samples/Docs/DocsKtx.cs) pinned to `Ahwoo.Brutal.Ktx@2026.10.2`

**Verification scope:** both (source and `Ahwoo.Brutal.Ktx@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.Ktx@2026.10.2`: the package metadata contains two compiler-generated nested types, `KtxAstcParams.<InputSwizzle>e__FixedBuffer` and `KtxBasisParams.<InputSwizzle>e__FixedBuffer`, produced from the `fixed byte InputSwizzle[4]` fields. No source-declared type is missing from the checkout.

## Purpose

`Brutal.Ktx` binds the native KTX library through `[LibraryImport("Ktx")]`. Every checked-in binding names a native entry point such as `ktxTexture2_Create1`, so the managed surface follows the native `ktx*` entry points. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `KtxTexture2.Create`, `Brutal.Ktx/Generated/KtxTexture.gen.cs`, `KtxTexture.CreateFromNamedFile`).

The library covers both container versions. `KtxTexture2` creates and manipulates KTX2 textures, including Basis compression, transcoding, Zstd and Zlib deflation, ASTC compression, and colour-model metadata. `KtxTexture1` creates KTX1 textures and can write them as KTX2. `KtxTexture` holds the operations that work on either version. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, all 42 public methods, `Brutal.Ktx/Generated/KtxTexture1.gen.cs`, `WriteKtx2ToNamedFile`, `WriteKtx2ToMemory`, `Brutal.Ktx/Generated/KtxTexture.gen.cs`, all 20 public methods).

The managed layer adds helpers that the raw bindings do not provide: `KtxNativeBuffer` for buffers allocated by the native writer, `KtxTextureExtensions` for UTF-8 paths, image-data spans, block extents, and handle casts, `GpuUploadUtils` for row-padding detection, and `StructSize` constructors on the two compression parameter structs. **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `Brutal.Ktx/Abstractions/GpuUploadUtils.cs`).

The checkout has no project files. **Verified** (repository root listing: no `.sln`, `.csproj`, or `Directory.*` file). The results quoted from `samples/Docs/DocsKtx.cs` are verified against `Ahwoo.Brutal.Ktx@2026.10.2`, not against this checkout.

## Key types

| Type | Namespace | Role | Evidence |
| --- | --- | --- | --- |
| `KtxTexture2` | `Brutal.KtxApi` | Static class of 42 methods for KTX2 creation, image access, iteration, compression, transcoding, and colour metadata. | **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `KtxTexture2.Create`, `CompressBasis`, `TranscodeBasis`) |
| `KtxTexture1` | `Brutal.KtxApi` | Static class of 23 methods for KTX1 creation and shared image operations, plus KTX2 output. | **Verified** (`Brutal.Ktx/Generated/KtxTexture1.gen.cs`, `Create`, `WriteKtx2ToNamedFile`) |
| `KtxTexture` | `Brutal.KtxApi` | Static class of 20 methods that accept the version-agnostic `KtxTextureHandle`. | **Verified** (`Brutal.Ktx/Generated/KtxTexture.gen.cs`, `GetData`, `IterateLevels`) |
| `KtxTexture2Handle` | `Brutal.KtxApi` | Disposable handle struct for a KTX2 texture, with KTX2 header properties and an implicit conversion to `KtxTextureHandle`. | **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `KtxTexture2Handle`) |
| `KtxTexture1Handle` | `Brutal.KtxApi` | Disposable handle struct for a KTX1 texture, with GL format properties. | **Verified** (`Brutal.Ktx/Generated/KtxTexture1Handle.gen.cs`, `KtxTexture1Handle`) |
| `KtxTextureHandle` | `Brutal.KtxApi` | Disposable handle struct for either version, with the common header properties. | **Verified** (`Brutal.Ktx/Generated/KtxTextureHandle.gen.cs`, `KtxTextureHandle`) |
| `KtxTextureNative`, `KtxTexture2Native`, `KtxTexture1Native` | `Brutal.KtxApi` | Explicit-layout mirrors of the native header structs, read through the handle's `Ptr` property. | **Verified** (`Brutal.Ktx/Generated/KtxTextureNative.gen.cs`, `Brutal.Ktx/Generated/KtxTexture2Native.gen.cs`, `Brutal.Ktx/Generated/KtxTexture1Native.gen.cs`) |
| `KtxTextureProtected` | `Brutal.KtxApi` | Partial mirror of the native protected data that exposes `FormatSize` at offset 24. | **Verified** (`Brutal.Ktx/Generated/KtxTextureProtected.gen.cs`, `KtxTextureProtected.FormatSize`) |
| `KtxFormatSize` | `Brutal.KtxApi` | Block size, block dimensions, and minimum block counts. | **Verified** (`Brutal.Ktx/Generated/KtxFormatSize.gen.cs`, `KtxFormatSize`) |
| `KtxTextureCreateInfo` | `Brutal.KtxApi` | Creation parameters passed by `ref readonly` to both create functions. | **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateInfo.gen.cs`, `KtxTextureCreateInfo`) |
| `KtxNativeBuffer` | `Brutal.KtxApi` | Owning wrapper for a buffer returned by `WriteToMemory` or `WriteKtx2ToMemory`. | **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `KtxNativeBuffer.Dispose`) |
| `KtxTextureExtensions` | `Brutal.KtxApi.Abstractions` | String path overloads, image-data spans, block extents, and version-checked handle casts. | **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `WriteToNamedFile`, `GetImageData`, `GetBlockExtent`, `AsKtxTexture2Handle`) |
| `GpuUploadUtils` | `Brutal.KtxApi.Abstractions` | Detects rows whose pitch exceeds the packed element width. | **Verified** (`Brutal.Ktx/Abstractions/GpuUploadUtils.cs`, `IsRowSize4BytePadded`) |
| `KtxBasisParams`, `KtxAstcParams` | `Brutal.KtxApi` | Compression parameter structs with hand-written `StructSize` constructors. | **Verified** (`Brutal.Ktx/Generated/KtxBasisParams.gen.cs`, `Brutal.Ktx/Abstractions/KtxBasisParamsPartial.cs`, `samples/Docs/DocsKtx.cs` prints `KtxBasisParams.Create().StructSize is 76`) |
| `KtxErrorCode`, `ClassId`, `VkFormat`, `KhrDfModel`, `KhrDfPrimaries`, `KhrDfTransfer`, `KtxTranscodeFmt`, `KtxSupercmpScheme`, `OrientationX`, `OrientationY`, `OrientationZ`, `KtxTextureCreateFlagBits`, `KtxTextureCreateStorageEnum`, `KtxTranscodeFlagBits`, `KtxPackUastcFlagBits`, `KtxPackAstcQualityLevels`, `KtxPackAstcBlockDimension` | `Brutal.KtxApi` | Result codes, class identifiers, Vulkan formats, colour metadata, transcode targets, supercompression schemes, orientation axes, and compression settings. | **Verified** (`Brutal.Ktx/Generated/`, the 17 enum files) |

## Lifecycle

1. Build a `KtxTextureCreateInfo` with the format, base extent, dimension count, mip count, layer count, and face count. Call `KtxTexture2.Create` or `KtxTexture1.Create` with `TextureCreateAllocStorage` to allocate image storage. The result is a `KtxErrorCode`. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `Create`, `Brutal.Ktx/Generated/KtxTextureCreateInfo.gen.cs`, `samples/Docs/DocsKtx.cs` prints `KtxTexture2.Create returned Success`).
2. Check `IsNull()` and `ClassId`, then read the header. `BaseWidth`, `BaseHeight`, `BaseDepth`, `NumDimensions`, `NumLevels`, `NumLayers`, `NumFaces`, `GetVkFormat()`, and `GetElementSize()` come from the native struct or a native call. **Verified** (`samples/Docs/DocsKtx.cs` prints `created extent is 4x4x1`, `NumLevels is 2`, `GetVkFormat is R8G8B8A8Unorm`, `GetElementSize is 4`).
3. Fill each mip level with `SetImageFromMemory(level, layer, faceSlice, ReadOnlySpan<byte>)`, or write through the pointer from `GetData()`. Read it back with `GetImageData(level, layer, faceSlice, out Span<byte>)`, and use `GetRowPitch`, `GetImageSize`, `GetLevelSize`, and `GetDataSize` for strides and sizes. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `GetImageData`, `samples/Docs/DocsKtx.cs` prints `level 0 row pitch is 16`, `level 0 image size is 64`, `level 1 image size is 16`, `data size is 80`, and the payloads match after `SetImageFromMemory`).
4. Write the container. `WriteToNamedFile(string)` appends a null terminator to the UTF-8 path and calls the native writer. `WriteToMemory(out KtxNativeBuffer)` returns a native buffer that owns its allocation. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `WriteToNamedFile(KtxTexture2Handle, string)`, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `WriteToMemory`, `samples/Docs/DocsKtx.cs` prints `wrote ... (348 bytes)`, `KtxNativeBuffer.Length is 348`, and `WriteToMemory bytes equal the written file`).
5. Load it back with `KtxTexture2.CreateFromNamedFile` and a null-terminated UTF-8 path, or with `KtxTexture2.CreateFromMemory` and `KtxTextureCreateFlagBits.LoadImageDataBit`. Both return a new handle. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `CreateFromNamedFile`, `CreateFromMemory`, `samples/Docs/DocsKtx.cs` prints `CreateFromNamedFile returned Success`, `CreateFromMemory returned Success`, and matching payloads for both).
6. Convert between handle types when an operation needs a specific version. `KtxTexture2Handle` and `KtxTexture1Handle` convert implicitly to `KtxTextureHandle`. `AsKtxTexture2Handle()` and `AsKtxTexture1Handle()` check `ClassId` and throw `InvalidCastException` on a mismatch. **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, the implicit operator, `Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `AsKtxTexture2Handle`, `samples/Docs/DocsKtx.cs` prints both accept and reject results).
7. Dispose every handle and every `KtxNativeBuffer`. A handle's `Dispose` exchanges its own `_impl` field with zero and calls the matching native `Destroy` only when the old value was non-zero. `KtxNativeBuffer.Dispose` calls the native free and clears `Pointer`. **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `Release`, `Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Dispose`, `samples/Docs/DocsKtx.cs` prints `KtxNativeBuffer.Dispose clears Pointer` and `KtxNativeBuffer.Length survives Dispose`).

## Interactions

| Direction | Detail | Source |
| --- | --- | --- |
| Uses `Brutal.Core` | Header booleans are `Bool8`, which converts implicitly to `bool`, and all three handles implement `Brutal.INullable`. The generated span wrappers call `Brutal.Pointers.Extensions.AsPointer`. | **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `IsArray`, `IsNull`, `Brutal.Ktx/Generated/KtxTexture.gen.cs`, `using Brutal.Pointers.Extensions`, `CreateFromMemory`, `samples/Docs/DocsKtx.cs` prints `IsArray=False IsCubemap=False`) |
| Uses `Brutal.Numerics` | `GetBlockExtent` returns `int3`, built from `KtxTextureProtected.FormatSize`. | **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `GetBlockExtent`, `samples/Docs/DocsKtx.cs` prints `block extent is 1x1x1`) |
| Used by `Brutal.Texture` | `Brutal.TextureApi.Ktx` creates KTX2 handles, loads from memory, holds `KtxTextureHandle`, casts with `AsKtxTexture2Handle`, and tests `KtxErrorCode`. | **Verified** (`Brutal.Texture/Ktx/KtxConverter.cs`, `ToKtxTexture2Handle`, `Brutal.Texture/Ktx/KtxTexture.cs`, `KtxTexture(KtxTextureHandle)`, `Brutal.Texture/Ktx/KtxTextureLoader.cs`, `Transcode`, `Brutal.Texture/Ktx/KtxTextureWriter.cs`, `Writer.SaveToFile`) |

The [texture](texture.md) dependency page documents that surface.

## Constraints and gotchas

- The three handles are structs that wrap one `nint`. Copying a handle copies the pointer, and `Dispose` zeroes only the copy it runs on. Keep one owning variable per texture. **Verified** (`Brutal.Ktx/Generated/KtxTextureHandle.gen.cs`, `_impl`, `Release`).
- `Ptr` and every property built on it dereference `_impl` without a null check. Call `IsNull()` before reading metadata. **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `Ptr`, `BaseWidth`, `IsNull`).
- `KtxNativeBuffer` must be released with its own `Dispose`, which calls `ktx_FreeWriteToMemoryBuffer1`. **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Dispose`, `Brutal.Ktx/Abstractions/KtxNativeMemory.cs`, `Free`). The type comment states the native writer allocated the buffer with `malloc` and that `Brutal.Memory.Mem.Free` uses a different allocator. **Unverified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, type comment).
- `KtxNativeBuffer.Span` casts `Length` with `checked((int)Length)`, so a buffer larger than `int.MaxValue` throws `OverflowException`. Use `Pointer` and `Length` for larger buffers. **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Span`).
- `GetImageData` returns a span over native storage without copying. It remains valid only while the handle is alive, and it casts `GetImageSize(level)` to `int`. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `GetImageData`).
- `new KtxBasisParams()` and `new KtxAstcParams()` set `StructSize`, but `default(...)`, array elements, and struct fields leave it at zero. Prefer the `Create()` factory. **Verified** (`Brutal.Ktx/Abstractions/KtxBasisParamsPartial.cs`, `KtxBasisParams`, `Brutal.Ktx/Abstractions/KtxAstcParamsPartial.cs`, `KtxAstcParams`, `samples/Docs/DocsKtx.cs` prints `default(...).StructSize is 0`, `76`, and `32`).
- `IterateLevels` visited level 1 before level 0 for a two-level KTX2 texture. Read the level index from the callback instead of assuming ascending order. **Verified** (`samples/Docs/DocsKtx.cs` prints `IterateLevels visit order: 1, 0`).
- `WriteToNamedFile(string)` appends the null terminator itself. The generated `ReadOnlySpan<byte>` overload does not, and `CreateFromNamedFile` was called with `Encoding.UTF8.GetBytes(path + "\0")` in the sample. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `WriteToNamedFile`, `samples/Docs/DocsKtx.cs`, `CreateFromNamedFile` call).
- `GpuUploadUtils.IsRowSize4BytePadded` returns `false` immediately when `ClassId` is `Texture2C`, and `false` when the element size is a multiple of four. Otherwise it compares the reported row pitch with `GetElementSize() * (BaseWidth >> level)`. A 3x3 RGB8 KTX1 texture reported row pitch 12 against 9 bytes of elements, so the method returned `true`. **Verified** (`Brutal.Ktx/Abstractions/GpuUploadUtils.cs`, `IsRowSize4BytePadded`, `samples/Docs/DocsKtx.cs` prints `KTX1 RGB8 3x3: rowPitch=12 elementSize=3 width=3 padded=True`).
- The `KtxTextureCreateInfo` field comments say `GlInternalformat` is ignored for KTX2 and `VkFormat` is ignored for KTX1. The sample sets conflicting values and asserts that the container-specific field wins. For KTX2 it sets `GlInternalformat = GL_RGB8` (3 bytes per texel) alongside `VkFormat = R8G8B8A8Unorm`, then checks `GetVkFormat`, `GetElementSize` (4), and `GetImageSize(0)` (64). For KTX1 it sets `VkFormat = R32G32B32A32Sfloat` (16 bytes per texel) alongside `GlInternalformat = GL_RGB8`, then checks `GlInternalformat` (0x8051), `GetElementSize` (3), and that `GetVkFormat` differs from the conflicting Vulkan format. **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateInfo.gen.cs`, field comments, `samples/Docs/DocsKtx.cs`, checks `KTX2 ignores conflicting GlInternalformat 0x8051 ...`, `KTX1 GlInternalformat is 0x8051 ...`, and `KTX1 ignores conflicting VkFormat 109 ...`).
- `KtxTextureCreateFlagBits` has values `NoFlags = 0`, `LoadImageDataBit = 1`, `RawKvdataBit = 2`, `SkipKvdataBit = 4`, and `CheckGltfBasisuBit = 8`. `LoadImageDataBit` was the only flag used in the sample. **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateFlagBits.gen.cs`, `KtxTextureCreateFlagBits`, `samples/Docs/DocsKtx.cs`, both load calls).
- The module-level functions return raw `byte*` strings, not managed strings. `Strings.KtxErrorString(KtxErrorCode.Success)` returned the bytes for `Operation succeeded.` after `Marshal.PtrToStringUTF8`. **Verified** (`Brutal.Ktx/Generated/Strings.gen.cs`, `KtxErrorString`, `samples/Docs/DocsKtx.cs` prints `KtxErrorString(Success) = Operation succeeded.`).
- The KTX2 file written by the sample begins with `AB 4B 54 58`, the KTX 2.0 identifier prefix. **Verified** (`samples/Docs/DocsKtx.cs` passes the identifier check for a 348-byte file).

## Minimal example

```csharp
var createInfo = new KtxTextureCreateInfo
{
    VkFormat = (uint)VkFormat.R8G8B8A8Unorm,
    BaseWidth = 4,
    BaseHeight = 4,
    BaseDepth = 1,
    NumDimensions = 2,
    NumLevels = 1,
    NumLayers = 1,
    NumFaces = 1,
};

var create = KtxTexture2.Create(ref createInfo, KtxTextureCreateStorageEnum.TextureCreateAllocStorage, out var texture);
if (create != KtxErrorCode.Success)
    throw new InvalidOperationException($"Create failed: {create}");

using (texture)
{
    texture.SetImageFromMemory(0, 0, 0, pixels);
    texture.WriteToNamedFile(path);

    KtxTexture2.CreateFromMemory(File.ReadAllBytes(path), KtxTextureCreateFlagBits.LoadImageDataBit, out var loaded);
    using (loaded)
    {
        Console.WriteLine($"{loaded.BaseWidth}x{loaded.BaseHeight} {loaded.GetVkFormat()} {loaded.NumLevels} level(s)");
    }
}
```

The full sample fills two mip levels, writes the texture to a file and to a `KtxNativeBuffer`, loads it back through both paths, compares payloads, checks the iterator delegate, both handle casts, the struct-size factories, and the GPU padding helper: [`samples/Docs/DocsKtx.cs`](../../samples/Docs/DocsKtx.cs). It built and ran with `dotnet build samples/Docs/DocsKtx.cs` and `dotnet run samples/Docs/DocsKtx.cs`, exit code 0, against package `2026.10.2`. **Verified** (run printed `all ktx checks passed`).

## Related pages

- [core](core.md)
- [numerics](numerics.md)
- [ktx API](../api/ktx.md)
- [ktx type index](../api/ktx.index.md)
- [ktx enum members](../api/ktx.enums.md)

## Inferences

None
