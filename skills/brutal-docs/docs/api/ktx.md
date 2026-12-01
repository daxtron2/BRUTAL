# Brutal.Ktx API

**Namespace:** `Brutal.KtxApi`, `Brutal.KtxApi.Abstractions`
**Library:** `Brutal.Ktx`
**Package version:** `2026.10.2` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Ktx@2026.10.2`)
**Package differences:** Pinned `Ahwoo.Brutal.Ktx@2026.10.2`: the package metadata contains two compiler-generated nested types, `KtxAstcParams.<InputSwizzle>e__FixedBuffer` and `KtxBasisParams.<InputSwizzle>e__FixedBuffer`, produced from the `fixed byte InputSwizzle[4]` fields. No source-declared type is missing from the checkout.

The checkout has no project files. This page documents `Brutal.Ktx/` source. Results quoted from `samples/Docs/DocsKtx.cs` are verified against `Ahwoo.Brutal.Ktx@2026.10.2`, not against this checkout. **Verified** (repository root listing: no `.sln`, `.csproj`, or `Directory.*` file).

## Hand-written types

### Namespace `Brutal.KtxApi`

#### `KtxNativeBuffer`

```csharp
public unsafe struct KtxNativeBuffer : IDisposable
{
    private byte* _pointer;

    public ulong Length { get; }
    public byte* Pointer { get; }
    public ReadOnlySpan<byte> Span { get; }

    internal KtxNativeBuffer(byte* pointer, ulong length);

    public void Dispose();
}
```

- **Properties:** `Length` is the byte count captured when the buffer was returned. `Pointer` is the native address. `Span` is a read-only view over `Pointer` and `Length`.
- **Returns:** `Span` returns `new ReadOnlySpan<byte>(_pointer, checked((int)Length))`.
- **Behavior:** `Dispose` returns immediately when `_pointer` is null. Otherwise it calls `KtxNativeMemory.Free(_pointer)` and sets `_pointer` to null. `Length` is not reset.
- **Owner:** `Dispose` calls `KtxNativeMemory.Free`, which binds `ktx_FreeWriteToMemoryBuffer1` from the `Ktx` native library. **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `KtxNativeBuffer.Dispose`, `Brutal.Ktx/Abstractions/KtxNativeMemory.cs`, `Free`). The type comment states the buffer was allocated with `malloc` and that freeing it with another allocator such as `Brutal.Memory.Mem.Free` is invalid. **Unverified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, type comment).
- **Exceptions:** `Span` throws `OverflowException` when `Length` exceeds `int.MaxValue`, because of the `checked` cast. **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Span`).
- **Ordering:** There is no thread affinity. Disposing twice is safe because the pointer is cleared. **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `Dispose`).
- **Verified** (`Brutal.Ktx/Abstractions/KtxNativeBuffer.cs`, `KtxNativeBuffer`, `samples/Docs/DocsKtx.cs` prints `KtxNativeBuffer.Length is 348`, `KtxNativeBuffer.Span.Length is 348`, `KtxNativeBuffer.Dispose clears Pointer`, and `KtxNativeBuffer.Length survives Dispose`).

`KtxAstcParams` and `KtxBasisParams` are generated structs with hand-written partials that initialise `StructSize`. Their entries are under [Generated bindings](#generated-bindings).

### Namespace `Brutal.KtxApi.Abstractions`

#### `KtxTextureExtensions`

```csharp
public static class KtxTextureExtensions
{
    public static KtxErrorCode WriteToNamedFile(this KtxTexture2Handle textureHandle, string filePath);
    public static KtxErrorCode WriteToNamedFile(this KtxTexture1Handle textureHandle, string filePath);
    public static KtxErrorCode WriteToNamedFile(this KtxTextureHandle textureHandle, string filePath);

    public static unsafe KtxErrorCode GetImageData(this KtxTextureHandle textureHandle, uint level, uint layer, uint faceSlice, out Span<byte> data);
    public static KtxErrorCode GetImageData(this KtxTexture2Handle textureHandle, uint level, uint layer, uint faceSlice, out Span<byte> data);
    public static KtxErrorCode GetImageData(this KtxTexture1Handle textureHandle, uint level, uint layer, uint faceSlice, out Span<byte> data);

    public static unsafe int3 GetBlockExtent(this KtxTextureHandle textureHandle);

    public static KtxTexture2Handle AsKtxTexture2Handle(this KtxTextureHandle handle);
    public static KtxTexture1Handle AsKtxTexture1Handle(this KtxTextureHandle handle);
}
```

- **Parameters:** `filePath` is a managed string. `level`, `layer`, and `faceSlice` select one image. `handle` or `textureHandle` is the source texture.
- **Returns:** The write overloads return the native `KtxErrorCode`. `GetImageData` returns the native result and writes a span to `data`. `GetBlockExtent` returns the block dimensions as `int3`. `AsKtxTexture2Handle` and `AsKtxTexture1Handle` return typed handles that keep the same native pointer.
- **Behavior (`WriteToNamedFile`):** Encodes `filePath + "\0"` as UTF-8 and forwards to the generated `WriteToNamedFile(ReadOnlySpan<byte>)`. The generated span overload does not append a terminator. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `WriteToNamedFile`, `samples/Docs/DocsKtx.cs` writes a 348-byte file with `Success`).
- **Behavior (`GetImageData`):** Calls `GetImageOffset(level, layer, faceSlice, out imageOffset)`. On a non-success result it sets `data` to an empty span and returns the code. On success it sets `data` to a span starting at `GetData() + imageOffset` with length `(int)GetImageSize(level)`. The span aliases native storage and is not copied. The 2 and 1 handle overloads cast to `KtxTextureHandle` and call the generic overload. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `GetImageData`, `samples/Docs/DocsKtx.cs` reads 64-byte and 16-byte level spans with `Success`).
- **Behavior (`GetBlockExtent`):** Reads `Protected->FormatSize.BlockWidth`, `BlockHeight`, and `BlockDepth` and returns them in `int3`. The extension is declared only for `KtxTextureHandle`. Call it on a typed handle through the implicit conversion. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `GetBlockExtent`, `samples/Docs/DocsKtx.cs` prints `block extent is 1x1x1`).
- **Behavior (casts):** `AsKtxTexture2Handle` throws unless `ClassId == ClassId.Texture2C`. `AsKtxTexture1Handle` throws unless `ClassId == ClassId.Texture1C`. Both construct a new handle over `handle.Impl`. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `AsKtxTexture2Handle`, `AsKtxTexture1Handle`, `samples/Docs/DocsKtx.cs` prints each accept and reject result).
- **Exceptions:** `AsKtxTexture2Handle` and `AsKtxTexture1Handle` throw `InvalidCastException` on a version mismatch. `GetImageData` throws no managed exception for a failed native call. **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, both cast methods, `samples/Docs/DocsKtx.cs` catches `InvalidCastException`).
- **Verified** (`Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `KtxTextureExtensions`).

#### `GpuUploadUtils`

```csharp
public static class GpuUploadUtils
{
    public static bool IsRowSize4BytePadded(KtxTextureHandle textureHandle, int level);
}
```

- **Parameters:** `textureHandle` is either texture version, normally obtained by the implicit conversion from a typed handle. `level` selects the mip level.
- **Returns:** `true` when the reported row pitch differs from `GetElementSize() * (BaseWidth >> level)`, and `false` otherwise.
- **Behavior:** Returns `false` immediately when `ClassId == ClassId.Texture2C`. Returns `false` when `GetElementSize() % 4 == 0`, which covers compressed formats and uncompressed formats with 4-byte elements. Otherwise it compares `GetRowPitch((uint)level)` with the packed row width. There is no upper bound check on `level`. **Verified** (`Brutal.Ktx/Abstractions/GpuUploadUtils.cs`, `IsRowSize4BytePadded`).
- **Sample result:** RGBA8 KTX2 reported no padding. A 3x3 RGB8 KTX1 texture reported row pitch 12 against 9 packed bytes, so the method returned `true`. **Verified** (`samples/Docs/DocsKtx.cs` prints `KTX1 RGB8 3x3: rowPitch=12 elementSize=3 width=3 padded=True` and passes `IsRowSize4BytePadded reports padding from row pitch 12 versus 9 bytes of elements`).

## Generated bindings

Generator: unknown. Every file under `Brutal.Ktx/Generated/` starts with `#pragma warning disable 1591`, a `using` block, and the type declaration. No file carries an `<auto-generated>` marker, a generator name, or a source comment. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs:1-8`, `Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs:1-8`, `Brutal.Ktx/Generated/VkFormat.gen.cs:1-5`).

Native source: the `Ktx` native library, through `[LibraryImport("Ktx", EntryPoint = "ktx...1")]`. Entry-point names follow the native `ktx*` functions, for example `ktxTexture2_Create1`, `ktxTexture_GetData1`, and `ktxTexture_WriteToMemory1`. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `KtxTexture2.Create`, `Brutal.Ktx/Generated/KtxTexture.gen.cs`, `GetData`, `WriteToMemory`).

The generated files declare the static binding classes, the handle structs and their `Release` bodies, the native-layout structs, the parameter structs, the delegate, `Strings`, all enums, and the span-based wrappers inside the binding classes. The hand-written files add the `StructSize` constructors for the two parameter structs, `KtxNativeBuffer`, `KtxTextureExtensions`, and `GpuUploadUtils`. `KtxNativeMemory` binds the native free and is `internal`, so it is not in the index. **Verified** (`Brutal.Ktx/Generated/` and `Brutal.Ktx/Abstractions/` file sets, `Brutal.Ktx/Abstractions/KtxNativeMemory.cs`, `internal static unsafe partial class KtxNativeMemory`).

### Namespace `Brutal.KtxApi`

#### `KtxTexture`

```csharp
public static unsafe partial class KtxTexture
```

- **Role:** Version-agnostic operations. Every method takes `KtxTextureHandle` and is declared as an extension method.
- **Method count:** 20 public static methods. **Verified** (`Brutal.Ktx/Generated/KtxTexture.gen.cs`).
- **Creation:** `CreateFromNamedFile(ReadOnlySpan<byte>, KtxTextureCreateFlagBits, out KtxTextureHandle)` and `CreateFromMemory(ReadOnlySpan<byte>, KtxTextureCreateFlagBits, out KtxTextureHandle)`.
- **Image access:** `GetData`, `GetRowPitch(uint)`, `GetElementSize`, `GetDataSize`, `GetDataSizeUncompressed`, `GetImageOffset(uint, uint, uint, out ulong)`, `GetImageSize(uint)`, `GetLevelSize(uint)`, `LoadImageData(Span<byte>)`, and `SetImageFromMemory(uint, uint, uint, ReadOnlySpan<byte>)`.
- **Iteration:** `IterateLevels`, `IterateLevelFaces`, and `IterateLoadLevelFaces`, each taking `IterateCallbackDelegate` and `IntPtr userdata`.
- **Metadata and lifetime:** `GetVkFormat`, `NeedsTranscoding`, and `Destroy`.
- **Output:** `WriteToNamedFile(ReadOnlySpan<byte>)` and `WriteToMemory(out KtxNativeBuffer)`.
- **Behavior:** The span overloads pass `AsPointer()` and the span length to private `...RealInterop` declarations. `WriteToMemory` always constructs a `KtxNativeBuffer` from the two native out values, even when the returned code is not `Success`. **Verified** (`Brutal.Ktx/Generated/KtxTexture.gen.cs`, `CreateFromMemory`, `WriteToMemory`).

#### `KtxTexture1`

```csharp
public static unsafe partial class KtxTexture1
```

- **Role:** KTX1 creation plus the shared image operations, with KTX2 output.
- **Method count:** 23 public static methods. **Verified** (`Brutal.Ktx/Generated/KtxTexture1.gen.cs`).
- **Creation:** `Create(ref readonly KtxTextureCreateInfo, KtxTextureCreateStorageEnum, out KtxTexture1Handle)`, `CreateFromNamedFile`, and `CreateFromMemory`.
- **Shared operations:** `GetData`, `GetRowPitch`, `GetElementSize`, `GetDataSize`, `GetDataSizeUncompressed`, `GetImageOffset`, `GetImageSize`, `GetLevelSize`, `LoadImageData`, `SetImageFromMemory`, `IterateLevels`, `IterateLevelFaces`, `IterateLoadLevelFaces`, `GetVkFormat`, `NeedsTranscoding`, `WriteToNamedFile`, `WriteToMemory`, and `Destroy`.
- **KTX2 output:** `WriteKtx2ToNamedFile`, `WriteKtx2ToMemory`, and their private interop declarations.
- **Verified** (`Brutal.Ktx/Generated/KtxTexture1.gen.cs`, `Create`, `WriteKtx2ToMemory`, `samples/Docs/DocsKtx.cs` prints `KtxTexture1.Create returned Success` and `KTX1 ClassId is Texture1C`).

#### `KtxTexture2`

```csharp
public static unsafe partial class KtxTexture2
```

- **Role:** KTX2 creation, image access, iteration, supercompression, Basis transcoding, ASTC compression, and colour metadata.
- **Method count:** 42 public static methods. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`).
- **Creation:** `Create`, `CreateFromNamedFile`, `CreateFromMemory`, and `CreateCopy(this KtxTexture2Handle, out KtxTexture2Handle)`.
- **Image access:** `GetData`, `GetRowPitch`, `GetElementSize`, `GetDataSize`, `GetDataSizeUncompressed`, `GetImageOffset`, `GetImageSize`, `GetLevelSize`, `LoadImageData`, and `SetImageFromMemory`.
- **Iteration:** `IterateLevels`, `IterateLevelFaces`, and `IterateLoadLevelFaces`.
- **Transcoding and compression:** `NeedsTranscoding`, `TranscodeBasis(KtxTranscodeFmt, KtxTranscodeFlagBits)`, `CompressBasis(uint quality)`, `CompressBasisEx(ref readonly KtxBasisParams)`, `CompressAstc(KtxPackAstcQualityLevels)`, `CompressAstcEx(ref readonly KtxAstcParams)`, `DecodeAstc`, `DeflateZstd(uint level)`, `DeflateZlib(uint level)`, and `LoadDeflatedImageData(Span<byte>)`.
- **Colour metadata:** `GetNumComponents`, `GetComponentInfo(out uint, out uint)`, `GetTransferFunctionE`, `GetOetf`, `GetOetfE`, `GetColorModelE`, `GetPremultipliedAlpha`, `GetPrimariesE`, `SetTransferFunction`, `SetOetf`, and `SetPrimaries`.
- **Format, output, and lifetime:** `GetVkFormat`, `WriteToNamedFile`, `WriteToMemory`, and `Destroy`.
- **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, all method names, `samples/Docs/DocsKtx.cs` calls `Create`, `CreateFromNamedFile`, `CreateFromMemory`, `SetImageFromMemory`, `IterateLevels`, `WriteToNamedFile`, and `WriteToMemory`).

#### `KtxTextureHandle`

```csharp
public partial struct KtxTextureHandle : INullable, IDisposable
{
    public KtxTextureHandle(nint impl);
    public bool IsNull();
    public void Dispose();

    public unsafe ref KtxTextureNative Ptr { get; }
    public ClassId ClassId { get; }
    public unsafe KtxTextureProtected* Protected { get; }
    public Bool8 IsArray { get; }
    public Bool8 IsCubemap { get; }
    public Bool8 IsCompressed { get; }
    public Bool8 GenerateMipmaps { get; }
    public uint BaseWidth { get; }
    public uint BaseHeight { get; }
    public uint BaseDepth { get; }
    public uint NumDimensions { get; }
    public uint NumLevels { get; }
    public uint NumLayers { get; }
    public uint NumFaces { get; }
    public Orientation Orientation { get; }
    public ulong DataSize { get; }
    public unsafe byte* PData { get; }
}
```

- **Parameters:** `impl` is the native pointer.
- **Returns:** `IsNull()` returns true when the pointer is zero. The properties read the native header through `Ptr`.
- **Behavior:** `Ptr` reinterprets `_impl` as `KtxTextureNative*` and returns a `ref` to it. Every property forwards to a field of `Ptr`. There is no null check. `Dispose` calls the private `Release`, which exchanges `_impl` with zero and calls `KtxTexture.Destroy` only when the old value was non-zero. The `Impl` property is `internal`. **Verified** (`Brutal.Ktx/Generated/KtxTextureHandle.gen.cs`, `KtxTextureHandle`, `Ptr`, `Release`).
- **Threading or ordering:** Release uses `Interlocked.Exchange` on its own field. Property reads are not synchronized. **Verified** (`Brutal.Ktx/Generated/KtxTextureHandle.gen.cs`, `Release`).
- **Verified** (`Brutal.Ktx/Generated/KtxTextureHandle.gen.cs`, `KtxTextureHandle`).

#### `KtxTexture2Handle`

```csharp
public partial struct KtxTexture2Handle : INullable, IDisposable
```

- **Role:** KTX2 handle. Declares the same members as `KtxTextureHandle` plus the KTX2 header fields and an implicit conversion.
- **Conversion:** `public static implicit operator KtxTextureHandle(KtxTexture2Handle handle)` constructs a generic handle over `handle.Impl`. **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, the conversion operator).
- **Additional properties:** `VkFormat`, `PDfd` (`uint*`), `SupercompressionScheme`, `IsVideo`, `Duration`, `Timescale`, and `Loopcount`. **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, the properties, `Brutal.Ktx/Generated/KtxTexture2Native.gen.cs`, the field offsets).
- **Release:** Calls `KtxTexture2.Destroy`. **Verified** (`Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `Release`).
- **Sample:** `ClassId is Texture2C`, `AsKtxTexture2Handle reports width 4`. **Verified** (`samples/Docs/DocsKtx.cs`).

#### `KtxTexture1Handle`

```csharp
public partial struct KtxTexture1Handle : INullable, IDisposable
```

- **Role:** KTX1 handle. Declares the same common members plus four GL format fields.
- **Conversion:** Implicit conversion to `KtxTextureHandle`. **Verified** (`Brutal.Ktx/Generated/KtxTexture1Handle.gen.cs`, the conversion operator).
- **Additional properties:** `GlFormat`, `GlInternalformat`, `GlBaseInternalformat`, and `GlType`, all `uint`. **Verified** (`Brutal.Ktx/Generated/KtxTexture1Handle.gen.cs`, the properties, `Brutal.Ktx/Generated/KtxTexture1Native.gen.cs`, field offsets 120 to 132).
- **Release:** Calls `KtxTexture1.Destroy`. **Verified** (`Brutal.Ktx/Generated/KtxTexture1Handle.gen.cs`, `Release`).
- **Sample:** `KTX1 ClassId is Texture1C`. **Verified** (`samples/Docs/DocsKtx.cs`).

#### `KtxTextureNative`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 8)]
public unsafe partial struct KtxTextureNative
```

- **Role:** Explicit-layout mirror of the common native texture header.
- **Fields:** `ClassId` at 0, `Protected` at 24, `IsArray` at 32, `IsCubemap` at 33, `IsCompressed` at 34, `GenerateMipmaps` at 35, `BaseWidth` at 36, `BaseHeight` at 40, `BaseDepth` at 44, `NumDimensions` at 48, `NumLevels` at 52, `NumLayers` at 56, `NumFaces` at 60, `Orientation` at 64, `DataSize` at 104, and `PData` at 112. All fields are `readonly`.
- **Behavior:** The struct is read-only from managed code. It has no methods. Offsets 4 to 23 and 76 to 103 are not modeled.
- **Verified** (`Brutal.Ktx/Generated/KtxTextureNative.gen.cs`, every field and offset).

#### `KtxTexture2Native`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 8)]
public unsafe partial struct KtxTexture2Native
```

- **Role:** KTX2 header mirror. Repeats every `KtxTextureNative` field and appends `VkFormat` at 120, `PDfd` at 128, `SupercompressionScheme` at 136, `IsVideo` at 140, `Duration` at 144, `Timescale` at 148, and `Loopcount` at 152.
- **Verified** (`Brutal.Ktx/Generated/KtxTexture2Native.gen.cs`, every field and offset).

#### `KtxTexture1Native`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 8)]
public unsafe partial struct KtxTexture1Native
```

- **Role:** KTX1 header mirror. Repeats every `KtxTextureNative` field and appends `GlFormat` at 120, `GlInternalformat` at 124, `GlBaseInternalformat` at 128, and `GlType` at 132.
- **Verified** (`Brutal.Ktx/Generated/KtxTexture1Native.gen.cs`, every field and offset).

#### `KtxTextureProtected`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 8)]
public unsafe partial struct KtxTextureProtected
{
    [FieldOffset(24)]
    public readonly KtxFormatSize FormatSize;
}
```

- **Role:** The only modeled part of the native protected data. `FormatSize` sits at offset 24.
- **Behavior:** Used by `KtxTextureExtensions.GetBlockExtent`. No other protected field is exposed.
- **Verified** (`Brutal.Ktx/Generated/KtxTextureProtected.gen.cs`, `KtxTextureProtected`, `Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `GetBlockExtent`).

#### `KtxFormatSize`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 4)]
public unsafe partial struct KtxFormatSize
{
    [FieldOffset(0)] public readonly uint Flags;
    [FieldOffset(4)] public readonly uint PaletteSizeInBits;
    [FieldOffset(8)] public readonly uint BlockSizeInBits;
    [FieldOffset(12)] public readonly uint BlockWidth;
    [FieldOffset(16)] public readonly uint BlockHeight;
    [FieldOffset(20)] public readonly uint BlockDepth;
    [FieldOffset(24)] public readonly uint MinBlocksX;
    [FieldOffset(28)] public readonly uint MinBlocksY;
}
```

- **Fields:** The source comments mark `PaletteSizeInBits` as KTX1-only and `BlockWidth`, `BlockHeight`, and `BlockDepth` as texel counts.
- **Behavior:** A plain data struct. No methods and no validation.
- **Verified** (`Brutal.Ktx/Generated/KtxFormatSize.gen.cs`, `KtxFormatSize` and every field, `samples/Docs/DocsKtx.cs` reads block extents 1x1x1 for RGBA8).

#### `KtxTextureCreateInfo`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 8)]
public unsafe partial struct KtxTextureCreateInfo
```

| Field | Offset | Type | Source comment |
| --- | --- | --- | --- |
| `GlInternalformat` | 0 | `uint` | Internal format, e.g. `GL_RGB8`. Ignored when creating a `ktxTexture2`. |
| `VkFormat` | 4 | `uint` | Vulkan format. Ignored when creating a `ktxTexture1`. |
| `PDfd` | 8 | `uint*` | DFD, used only for a KTX2 texture with `VK_FORMAT_UNDEFINED`. |
| `BaseWidth` | 16 | `uint` | Base level width. |
| `BaseHeight` | 20 | `uint` | Base level height. |
| `BaseDepth` | 24 | `uint` | Base level depth. |
| `NumDimensions` | 28 | `uint` | 1, 2, or 3. |
| `NumLevels` | 32 | `uint` | Mip level count. Should be 1 when mipmaps are generated. |
| `NumLayers` | 36 | `uint` | Array layer count. |
| `NumFaces` | 40 | `uint` | 6 for cube maps, 1 otherwise. |
| `IsArray` | 44 | `Bool8` | Array-texture flag. |
| `GenerateMipmaps` | 45 | `Bool8` | Generate mipmaps when loading into a 3D API. |

- **Behavior:** Passed by `ref readonly` to `KtxTexture1.Create` and `KtxTexture2.Create`. All fields are mutable and public. The struct has no methods. `GlInternalformat` is ignored when creating a KTX2 texture and `VkFormat` when creating a KTX1 texture. The sample supplies both fields with conflicting values: `GlInternalformat = GL_RGB8` against `VkFormat = R8G8B8A8Unorm` for KTX2, and `VkFormat = R32G32B32A32Sfloat` against `GlInternalformat = GL_RGB8` for KTX1. It then asserts that the KTX2 `GetVkFormat`, `GetElementSize`, and `GetImageSize`, and the KTX1 `GlInternalformat`, `GetElementSize`, and `GetVkFormat` all follow the container-specific field. **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateInfo.gen.cs`, field comments, `samples/Docs/DocsKtx.cs`, checks `KTX2 ignores conflicting GlInternalformat 0x8051 ...`, `KTX1 GlInternalformat is 0x8051 ...`, and `KTX1 ignores conflicting VkFormat 109 ...`).
- **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateInfo.gen.cs`, `KtxTextureCreateInfo` and every field, `samples/Docs/DocsKtx.cs` fills `VkFormat`, extents, dimensions, levels, layers, and faces for KTX2 and `GlInternalformat` for KTX1).

#### `KtxBasisParams`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 4)]
public unsafe partial struct KtxBasisParams
```

| Field | Offset | Type |
| --- | --- | --- |
| `StructSize` | 0 | `uint` |
| `Uastc` | 4 | `Bool8` |
| `Verbose` | 5 | `Bool8` |
| `NoSse` | 6 | `Bool8` |
| `ThreadCount` | 8 | `uint` |
| `CompressionLevel` | 12 | `uint` |
| `QualityLevel` | 16 | `uint` |
| `MaxEndpoints` | 20 | `uint` |
| `EndpointRdoThreshold` | 24 | `float` |
| `MaxSelectors` | 28 | `uint` |
| `SelectorRdoThreshold` | 32 | `float` |
| `InputSwizzle` | 36 | `fixed byte[4]` |
| `NormalMap` | 40 | `Bool8` |
| `SeparateRgtORgbA` | 41 | `Bool8` |
| `PreSwizzle` | 42 | `Bool8` |
| `NoEndpointRdo` | 43 | `Bool8` |
| `NoSelectorRdo` | 44 | `Bool8` |
| `UastcFlags` | 48 | `KtxPackUastcFlagBits` |
| `UastcRdo` | 52 | `Bool8` |
| `UastcRdoQualityScalar` | 56 | `float` |
| `UastcRdoDictSize` | 60 | `uint` |
| `UastcRdoMaxSmoothBlockErrorScale` | 64 | `float` |
| `UastcRdoMaxSmoothBlockStdDev` | 68 | `float` |
| `UastcRdoDontFavorSimplerModes` | 72 | `Bool8` |
| `UastcRdoNoMultithreading` | 73 | `Bool8` |

- **Layout:** `Pack = 4`. The last field starts at byte 73, and `sizeof(KtxBasisParams)` is 76.
- **Hand-written members:** `public KtxBasisParams()` sets `StructSize` to `(uint)sizeof(KtxBasisParams)`. `public static KtxBasisParams Create()` returns that initialised form. `default(KtxBasisParams)`, array elements, and struct fields bypass the constructor and leave `StructSize` at zero. **Verified** (`Brutal.Ktx/Abstractions/KtxBasisParamsPartial.cs`, `KtxBasisParams()`, `Create`).
- **Behavior:** The source comments group `CompressionLevel` through `SelectorRdoThreshold` as ETC1S parameters and `UastcFlags` through `UastcRdoNoMultithreading` as UASTC parameters. `KtxTexture2.CompressBasisEx` reads the struct by `ref readonly`.
- **Verified** (`Brutal.Ktx/Generated/KtxBasisParams.gen.cs`, every field and offset, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `CompressBasisEx`, `samples/Docs/DocsKtx.cs` prints `KtxBasisParams.Create().StructSize is 76`).

#### `KtxAstcParams`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 4)]
public unsafe partial struct KtxAstcParams
```

| Field | Offset | Type |
| --- | --- | --- |
| `StructSize` | 0 | `uint` |
| `Verbose` | 4 | `Bool8` |
| `ThreadCount` | 8 | `uint` |
| `BlockDimension` | 12 | `uint` |
| `Mode` | 16 | `uint` |
| `QualityLevel` | 20 | `uint` |
| `NormalMap` | 24 | `Bool8` |
| `Perceptual` | 25 | `Bool8` |
| `InputSwizzle` | 26 | `fixed byte[4]` |

- **Layout:** `Pack = 4`. The fixed buffer ends at byte 29, and `sizeof(KtxAstcParams)` is 32.
- **Hand-written members:** `public KtxAstcParams()` sets `StructSize` to `(uint)sizeof(KtxAstcParams)`. `public static KtxAstcParams Create()` returns that initialised form. `default(KtxAstcParams)`, array elements, and struct fields bypass the constructor and leave `StructSize` at zero. **Verified** (`Brutal.Ktx/Abstractions/KtxAstcParamsPartial.cs`, `KtxAstcParams()`, `Create`).
- **Behavior:** The source groups `BlockDimension` through `QualityLevel` as astcenc parameters. `KtxTexture2.CompressAstcEx` reads the struct by `ref readonly`.
- **Verified** (`Brutal.Ktx/Generated/KtxAstcParams.gen.cs`, every field and offset, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `CompressAstcEx`, `samples/Docs/DocsKtx.cs` prints `KtxAstcParams.Create().StructSize is 32`).

#### `Orientation`

```csharp
[StructLayout(LayoutKind.Explicit, Pack = 4)]
public unsafe partial struct Orientation
{
    [FieldOffset(0)] public readonly OrientationX X;
    [FieldOffset(4)] public readonly OrientationY Y;
    [FieldOffset(8)] public readonly OrientationZ Z;
}
```

- **Fields:** Three axis orientations. The struct is 12 bytes.
- **Behavior:** Read through a handle's `Orientation` property. The sample does not inspect it.
- **Verified** (`Brutal.Ktx/Generated/Orientation.gen.cs`, `Orientation` and every field).

#### `IterateCallbackDelegate`

```csharp
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate KtxErrorCode IterateCallbackDelegate(
    int miplevel,
    int face,
    int width,
    int height,
    int depth,
    ulong faceLodSize,
    IntPtr pixels,
    IntPtr userdata
);
```

- **Parameters:** Level, face, dimensions, byte size of the face or level, pixel pointer, and the caller's `userdata` value.
- **Returns:** `KtxErrorCode`. The sample returns `Success` from every callback. The effect of a non-success return is not tested.
- **Behavior:** Passed to `IterateLevels`, `IterateLevelFaces`, and `IterateLoadLevelFaces`. The delegate uses the cdecl calling convention. The sample collects two levels, with `face = 0` and a non-null pixel pointer. **Verified** (`Brutal.Ktx/Generated/IterateCallbackDelegate.gen.cs`, `IterateCallbackDelegate`, `samples/Docs/DocsKtx.cs` prints `IterateLevels returned Success` and `IterateLevels visited 2 levels`).

#### `Strings`

```csharp
public static unsafe partial class Strings
{
    [LibraryImport("Ktx", EntryPoint = "ktxErrorString1")]
    public static partial byte* KtxErrorString(KtxErrorCode error);

    [LibraryImport("Ktx", EntryPoint = "ktxSupercompressionSchemeString1")]
    public static partial byte* KtxSupercompressionSchemeString(KtxSupercmpScheme scheme);

    [LibraryImport("Ktx", EntryPoint = "ktxTranscodeFormatString1")]
    public static partial byte* KtxTranscodeFormatString(KtxTranscodeFmt format);
}
```

- **Returns:** A raw `byte*` to a native string. The pointer is not a managed `string` and is not copied.
- **Behavior:** `KtxErrorString(KtxErrorCode.Success)` points at the bytes for `Operation succeeded.`. The sample converts with `Marshal.PtrToStringUTF8`. **Verified** (`Brutal.Ktx/Generated/Strings.gen.cs`, `KtxErrorString`, `samples/Docs/DocsKtx.cs` prints `KtxErrorString(Success) = Operation succeeded.`).

#### `ClassId`

```csharp
public enum ClassId : int
{
    Texture1C = 1,
    Texture2C = 2,
}
```

- **Behavior:** Reports the native texture version through the handle's `ClassId` property. The cast extensions compare against `Texture1C` and `Texture2C`. **Verified** (`Brutal.Ktx/Generated/ClassId.gen.cs`, `ClassId`, `Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `AsKtxTexture2Handle`, `samples/Docs/DocsKtx.cs` prints `created ClassId is Texture2C` and `KTX1 ClassId is Texture1C`).

#### `KtxErrorCode`

```csharp
public enum KtxErrorCode : int
```

- **Values:** `Success = 0` is the only success value. The failure codes are declared in source order from `FileDataError = 1` through `DecompressChecksumError = 20`. `ErrorMaxEnum = 20` is an alias of the final code. The source comments describe each failure.
- **Behavior:** Returned by every fallible binding. The managed layer does not throw on a non-success result. It returns the code, except for the two cast extensions. **Verified** (`Brutal.Ktx/Generated/KtxErrorCode.gen.cs`, `KtxErrorCode`, `Brutal.Ktx/Abstractions/KtxTextureExtensions.cs`, `AsKtxTexture1Handle`).
- **Full list:** the enum appendix links every member with its value.

#### `KtxTextureCreateFlagBits`

```csharp
[System.Flags]
public enum KtxTextureCreateFlagBits : int
{
    NoFlags = 0,
    LoadImageDataBit = 1,
    RawKvdataBit = 2,
    SkipKvdataBit = 4,
    CheckGltfBasisuBit = 8,
}
```

- **Behavior:** Flags passed to `CreateFromNamedFile` and `CreateFromMemory`. The sample uses `LoadImageDataBit` for both load paths. **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateFlagBits.gen.cs`, `KtxTextureCreateFlagBits`, `samples/Docs/DocsKtx.cs`, both load calls).

#### `KtxTextureCreateStorageEnum`

```csharp
public enum KtxTextureCreateStorageEnum : int
{
    TextureCreateNoStorage = 0,
    TextureCreateAllocStorage = 1,
}
```

- **Behavior:** Selects whether `Create` allocates image storage. The sample passes `TextureCreateAllocStorage` before writing image data. **Verified** (`Brutal.Ktx/Generated/KtxTextureCreateStorageEnum.gen.cs`, `KtxTextureCreateStorageEnum`, `samples/Docs/DocsKtx.cs` passes `TextureCreateAllocStorage` and writes image data).

#### `KtxTranscodeFlagBits`

```csharp
[System.Flags]
public enum KtxTranscodeFlagBits : int
{
    PvrtcDecodeToNextPow2 = 2,
    TranscodeAlphaDataToOpaqueFormats = 4,
    HighQuality = 32,
}
```

- **Values:** Bit 1 is not declared. `HighQuality` is bit 5.
- **Behavior:** Passed to `KtxTexture2.TranscodeBasis`. The sample does not transcode.
- **Verified** (`Brutal.Ktx/Generated/KtxTranscodeFlagBits.gen.cs`, `KtxTranscodeFlagBits`, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `TranscodeBasis`).

#### `KtxTranscodeFmt`

```csharp
public enum KtxTranscodeFmt : int
```

- **Values:** ETC, BC, PVRTC, ASTC, ETC2/EAC, and uncompressed targets. `Noselection = 2147483647` requests automatic selection.
- **Aliases:** The trailing members repeat earlier values for source compatibility: `Etc1 = 0`, `Etc2 = 22`, `Bc1 = 2`, `Bc3 = 3`, `Bc4 = 4`, `Bc5 = 5`, `Bc7M6Rgb = 6`, `Bc7M5Rgba = 6`, `Bc7M6OpaqueOnly = 6`, and `Pvrtc14OpaqueOnly = 8`. The uncompressed targets `Rgba32`, `Rgb565`, `Bgr565`, and `Rgba4444` use values 13 through 16 rather than following the compressed block values.
- **Behavior:** Passed to `TranscodeBasis`. No managed validation.
- **Verified** (`Brutal.Ktx/Generated/KtxTranscodeFmt.gen.cs`, `KtxTranscodeFmt`).

#### `KtxSupercmpScheme`

```csharp
public enum KtxSupercmpScheme : int
{
    None = 0,
    BasisLz = 1,
    Zstd = 2,
    Zlib = 3,
    BeginRange = 0,
    EndRange = 3,
    BeginVendorRange = 65536,
    EndVendorRange = 131071,
    BeginReserved = 131072,
}
```

- **Behavior:** Read from `KtxTexture2Handle.SupercompressionScheme` and returned as a value by the native reader. The range members are markers.
- **Verified** (`Brutal.Ktx/Generated/KtxSupercmpScheme.gen.cs`, `KtxSupercmpScheme`, `Brutal.Ktx/Generated/KtxTexture2Handle.gen.cs`, `SupercompressionScheme`).

#### `KtxPackUastcFlagBits`

```csharp
[System.Flags]
public enum KtxPackUastcFlagBits : int
{
    LevelFastest = 0,
    LevelFaster = 1,
    LevelDefault = 2,
    LevelSlower = 3,
    LevelVeryslow = 4,
    MaxLevel = 4,
    LevelMask = 15,
    FavorUastcError = 8,
    FavorBc7Error = 16,
    Etc1FasterHints = 64,
    Etc1FastestHints = 128,
    Etc1DisableFlipAndIndividual = 256,
}
```

- **Values:** The level members are a small ordinal range, not independent bits. `FavorUastcError` and `FavorBc7Error` are bit 3 and bit 4. The ETC1 hint members are bits 6, 7, and 8.
- **Behavior:** Stored in `KtxBasisParams.UastcFlags` and passed to `CompressBasisEx`. The managed layer does not validate combinations.
- **Verified** (`Brutal.Ktx/Generated/KtxPackUastcFlagBits.gen.cs`, `KtxPackUastcFlagBits`, `Brutal.Ktx/Generated/KtxBasisParams.gen.cs`, `UastcFlags`).

#### `KtxPackAstcQualityLevels`

```csharp
public enum KtxPackAstcQualityLevels : int
{
    Fastest = 0,
    Fast = 10,
    Medium = 60,
    Thorough = 98,
    Exhaustive = 100,
    Max = 100,
}
```

- **Behavior:** Passed to `KtxTexture2.CompressAstc`. `Exhaustive` and `Max` are the same value.
- **Verified** (`Brutal.Ktx/Generated/KtxPackAstcQualityLevels.gen.cs`, `KtxPackAstcQualityLevels`, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `CompressAstc`).

#### `KtxPackAstcBlockDimension`

```csharp
public enum KtxPackAstcBlockDimension : int
```

- **Values:** `BlockDimension4X4 = 0` through `BlockDimension6X6X6 = 22` in declaration order. `BlockDimensionMax = 23`. The source comments give the bits per pixel for each block.
- **Behavior:** Stored as a `uint` in `KtxAstcParams.BlockDimension`. `CompressAstcEx` reads it from the struct.
- **Verified** (`Brutal.Ktx/Generated/KtxPackAstcBlockDimension.gen.cs`, `KtxPackAstcBlockDimension`, `Brutal.Ktx/Generated/KtxAstcParams.gen.cs`, `BlockDimension`).

#### `KhrDfModel`

```csharp
public enum KhrDfModel : int
```

- **Values:** Colour models numbered 0 through 15, compressed-format models starting at 128, and `Max = 255`. `Dxt1A` and `Bc1A` alias 128. `Dxt2`, `Dxt3`, and `Bc2` alias 129. `Dxt4`, `Dxt5`, and `Bc3` alias 130. `Ati1N`, `Dxt5A`, and `Bc4` alias 131. `Ati2NXy`, `Dxn`, and `Bc5` alias 132.
- **Behavior:** Returned by `KtxTexture2.GetColorModelE`. The sample does not read it.
- **Verified** (`Brutal.Ktx/Generated/KhrDfModel.gen.cs`, `KhrDfModel`, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `GetColorModelE`).

#### `KhrDfPrimaries`

```csharp
public enum KhrDfPrimaries : int
```

- **Values:** Primaries numbered 0 through 11, then `Max = 255`. `Srgb` aliases `Bt709 = 1`, and `Bt2100` aliases `Bt2020 = 4`.
- **Behavior:** Returned by `KtxTexture2.GetPrimariesE` and accepted by `SetPrimaries`. The sample does not read it.
- **Verified** (`Brutal.Ktx/Generated/KhrDfPrimaries.gen.cs`, `KhrDfPrimaries`, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `GetPrimariesE`, `SetPrimaries`).

#### `KhrDfTransfer`

```csharp
public enum KhrDfTransfer : int
```

- **Values:** Transfer functions numbered 0 through 19, then `Max = 255`. Many members have `Oetf` and `Eotf` aliases that repeat the same value, for example `Srgb = 2` and `SrgbEotf = 2`, and `St240`, `St240Oetf`, and `St240Eotf` all equal 15.
- **Behavior:** Returned by `GetTransferFunctionE` and `GetOetfE`, and accepted by `SetTransferFunction` and `SetOetf`. The sample does not read it.
- **Verified** (`Brutal.Ktx/Generated/KhrDfTransfer.gen.cs`, `KhrDfTransfer`, `Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `GetTransferFunctionE`, `SetTransferFunction`).

#### `OrientationX`

```csharp
public enum OrientationX : int
{
    OrientXLeft = 108,
    OrientXRight = 114,
}
```

- **Values:** The numeric values are the ASCII codes for `l` and `r`. **Verified** (`Brutal.Ktx/Generated/OrientationX.gen.cs`, `OrientationX`).

#### `OrientationY`

```csharp
public enum OrientationY : int
{
    OrientYUp = 117,
    OrientYDown = 100,
}
```

- **Values:** The numeric values are the ASCII codes for `u` and `d`. **Verified** (`Brutal.Ktx/Generated/OrientationY.gen.cs`, `OrientationY`).

#### `OrientationZ`

```csharp
public enum OrientationZ : int
{
    OrientZIn = 105,
    OrientZOut = 111,
}
```

- **Values:** The numeric values are the ASCII codes for `i` and `o`. **Verified** (`Brutal.Ktx/Generated/OrientationZ.gen.cs`, `OrientationZ`).

#### `VkFormat`

```csharp
public enum VkFormat : int
```

- **Values:** Vulkan core and extension formats. `Undefined = 0`, `R8G8B8A8Unorm = 37`, and `MaxEnum = 2147483647`. The enum has 336 members. **Verified** (`Brutal.Ktx/Generated/VkFormat.gen.cs`, `VkFormat`, `R8G8B8A8Unorm`, `MaxEnum`).
- **Behavior:** `KtxTexture2.GetVkFormat` returns this enum. `KtxTextureCreateInfo.VkFormat` carries the value as a `uint`. The sample creates an `R8G8B8A8Unorm` texture and reads the same value back after both load paths. **Verified** (`Brutal.Ktx/Generated/KtxTexture2.gen.cs`, `GetVkFormat`, `samples/Docs/DocsKtx.cs` prints `created GetVkFormat is R8G8B8A8Unorm`, `file-loaded GetVkFormat is R8G8B8A8Unorm`, and `loaded GetVkFormat is R8G8B8A8Unorm`).

## Skipped public types

None. The generated index lists 37 types, and every one has an entry above. `KtxNativeMemory` is `internal`, so the index does not list it. The two `<InputSwizzle>e__FixedBuffer` types in the package are compiler-generated from the `fixed` fields and are not source declarations.

## Full type index

[`ktx.index.md`](ktx.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Ktx --output docs/api/ktx.index.md --enums-output docs/api/ktx.enums.md --command "python docs/tools/gen_type_index.py Brutal.Ktx --output docs/api/ktx.index.md --enums-output docs/api/ktx.enums.md"`.

Full enum member list with values: [`ktx.enums.md`](ktx.enums.md).

## Inferences

None
