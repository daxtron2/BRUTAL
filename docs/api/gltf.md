# Brutal.Gltf API

**Namespace:** `Brutal.GltfApi`
**Library:** `Brutal.Gltf`
**Package version:** `2026.10.3` (sample only)

**Verification scope:** both (source and `Ahwoo.Brutal.Gltf@2026.10.3`)
**Package differences:** Pinned `Ahwoo.Brutal.Gltf@2026.10.3`: None found.

The checkout has no project files, so this page documents `Brutal.Gltf/`. **Verified** (repository root contains no `.sln`, `.csproj` or `Directory.*` files). `samples/Docs/DocsGltf.cs` pins `Ahwoo.Brutal.Gltf@2026.10.3`. Results quoted from running it are verified against that package, not against this checkout. **Verified** (`dotnet build samples/Docs/DocsGltf.cs` succeeded, `dotnet run samples/Docs/DocsGltf.cs` printed `154 checks, 0 failed` and exited 0).

The comparison covered the type list of the pinned assembly. **Verified** (`python docs/tools/compare_types.py --package-id Ahwoo.Brutal.Gltf --version 2026.10.3 --assembly Brutal.Gltf --library Brutal.Gltf` printed `checkout types: 72`, `package types: 72`, `missing from checkout index: 0`, `missing from package: 0`).

## Hand-written types

Twelve public types exist only in hand-written files. Five more, `Accessor`, `Gltf`, `Image`, `Material` and `Node`, are partial declarations that add members to generated schema classes. All seventeen are documented here. `GltfJsonContext` is internal and is not part of the public surface.

### Namespace `Brutal.GltfApi`

#### `IGltfLoader`

```csharp
public interface IGltfLoader
{
    public Gltf GltfJson { get; }
    public ReadOnlySpan<byte> GetBufferView(int bufferViewIndex);
}
```

- **Parameters:** `bufferViewIndex` indexes `GltfJson.BufferViews`.
- **Returns:** `GetBufferView` returns the bytes covered by one buffer view.
- **Behavior:** Contract for raw access to a parsed document. It imposes no caching and no ownership rules. `GltfLoader` is the only implementation in the library, and the sample supplies its own in-memory implementation.
- **Verified** (`Brutal.Gltf/GltfApi/GltfLoader.cs`, `IGltfLoader`, `samples/Docs/DocsGltf.cs` declares `InlineLoader`).

#### `IGltfCachedLoader`

```csharp
public interface IGltfCachedLoader : IGltfLoader
{
    public ReadOnlySpan<byte> GetOrLoadBuffer(int bufferIndex);
    public ITexture GetOrLoadImage(int imageIndex, TextureLoadSettings? loadInfo = null);
}
```

- **Parameters:** `bufferIndex` indexes `GltfJson.Buffers`. `imageIndex` indexes `GltfJson.Images`. `loadInfo` is forwarded to `TextureLoader`.
- **Returns:** A buffer as bytes, or an image as `ITexture`.
- **Behavior:** Adds deferred, cached resource access to `IGltfLoader`. The interface does not state whether the second call returns the same data.
- **Verified** (`Brutal.Gltf/GltfApi/GltfLoader.cs`, `IGltfCachedLoader`).

#### `GltfLoader`

```csharp
public class GltfLoader : IGltfCachedLoader, IDisposable
{
    public string FilePath { get; set; }
    public Func<string, byte[]>? ExternalResolveImage { get; set; }
    public Func<string, byte[]>? ExternalResolveBuffer { get; set; }
    public Gltf GltfJson { get; }
    public byte[]?[] LoadedBuffers { get; }
    public ITexture?[] LoadedImages { get; }

    public GltfLoader(string filePath);
    public void Dispose();
    public ReadOnlySpan<byte> GetOrLoadBuffer(int bufferIndex);
    public ReadOnlySpan<byte> GetBufferView(int bufferViewIndex);
    public ITexture GetOrLoadImage(int imageIndex, TextureLoadSettings? loadInfo = null);
    public void SaveAsGlb(string outputFilePath);
    public void SaveAsGlb(Stream outputStream);
    protected ITexture LoadImage(int imageIndex, TextureLoadSettings? loadInfo);
}
```

- **Parameters:** `filePath` is a `.gltf` or `.glb` file read with `File.OpenRead`. `bufferIndex` and `imageIndex` index the document arrays. `loadInfo` is an optional `TextureLoadSettings` forwarded to `TextureLoader`.
- **Returns:** `GetOrLoadBuffer` returns a span over the whole buffer. `GetBufferView` returns `ByteOffset` to `ByteOffset + ByteLength` of that buffer. `GetOrLoadImage` returns the decoded `ITexture`.
- **Behavior:**
  - The constructor parses the document, sizes `LoadedBuffers` from `GltfJson.Buffers` and `LoadedImages` from `GltfJson.Images`, and leaves every slot null.
  - `GetOrLoadBuffer` resolves the buffer in this order: a `data:application/gltf-buffer;base64,` or `data:application/octet-stream;base64,` URI, then `ExternalResolveBuffer` when set, then a file resolved against `FilePath` or the GLB BIN chunk when the URI is empty. The result is cached.
  - `LoadImage` resolves an image from a buffer view, a `data:` URI, `ExternalResolveImage`, or a file resolved against `FilePath`. Buffer-view images require a MIME type and only PNG and JPEG are decoded.
  - `GetOrLoadImage` caches the returned texture.
  - `SaveAsGlb` deep-copies the document through `SerializeModelJson` and `DeserializeModelJson`, loads every buffer, and packs buffers and non-embedded images into one GLB. The loaded document keeps its URIs and offsets.
  - `Dispose` calls `TextureLoader.Unload` for every non-null image slot and sets the slot to null. The class has no finalizer.
- **Threading or ordering:** No member takes a lock. Lazy loads write to the cache arrays, so concurrent calls on one loader are unsafe. Call the transform extensions after loading and before extracting data.
- **Exceptions:** The index-based members throw `IndexOutOfRangeException` for an index outside the allocated slot array. `GetOrLoadBuffer` throws `InvalidOperationException` when the resolver path returns null, and `InvalidDataException` when the loaded bytes are shorter than `ByteLength` or more than three bytes longer. `GetBufferView` throws `NullReferenceException` when the document has no `BufferViews`. `LoadImage` throws `InvalidOperationException` for a buffer-view image without a MIME type, `NotSupportedException` for a MIME type other than PNG or JPEG, and `InvalidOperationException` for an external resolver that returns no bytes.
- **Verified** (`Brutal.Gltf/GltfApi/GltfLoader.cs`, `GltfLoader`, all members, `samples/Docs/DocsGltf.cs` asserts every behavior listed here).

#### `GltfLoaderExtensions`

```csharp
public static partial class GltfLoaderExtensions
{
    public static ReadOnlySpan<byte> GetAccessorBufferSpan(this IGltfLoader loader, int accessorIndex);

    public static void SaveAsGltf(this IGltfLoader loader, string filePath);
    public static void SaveAsGltf(this IGltfLoader loader, Stream stream);

    public static void FlipHandedness(this GltfLoader loader);
    public static void FlipZAxis(this GltfLoader loader);
    public static void FlipXAxis(this GltfLoader loader);
    public static void FlipYAxis(this GltfLoader loader);
    public static void SwapYZAxes(this GltfLoader loader);
    public static void SwapXYAxes(this GltfLoader loader);
    public static void SwapXZAxes(this GltfLoader loader);
    public static void Scale(this GltfLoader loader, float scale);
}
```

- **Parameters:** `accessorIndex` indexes `GltfJson.Accessors`. `filePath` and `stream` are the save destination. `scale` is a uniform multiplier for positional data.
- **Returns:** `GetAccessorBufferSpan` returns `Count * stride` bytes starting at the accessor `ByteOffset`. The stride is `BufferView.ByteStride` when present, otherwise `Accessor.ElementSize()`.
- **Behavior:**
  - `GetAccessorBufferSpan` throws a plain `Exception` when the accessor has no `BufferView`, so sparse accessors are rejected.
  - `SaveAsGltf` serializes `GltfJson` with the library's JSON options.
  - `FlipHandedness` is an alias for `FlipZAxis`.
  - `FlipZAxis`, `FlipXAxis` and `FlipYAxis` negate one axis in node translations, node rotations, node matrices, mesh positions, normals, tangents and handedness, index winding, skin inverse bind matrices, and animation translation and rotation output.
  - `SwapXYAxes`, `SwapXZAxes` and `SwapYZAxes` permute the same data and reverse index winding and tangent handedness.
  - `Scale` multiplies node translations, node matrix translation rows, mesh positions, inverse-bind-matrix translation rows and animation translation output. It leaves rotations, normals, tangents and local scale values unchanged.
  - All transforms write through the loader's cached buffers, so the change is what a later save writes.
- **Threading or ordering:** The transforms mutate the document and the cached buffers in place. Call them on a freshly loaded loader and not from several threads.
- **Verified** (`Brutal.Gltf/GltfApi/GltfLoader.cs`, `GetAccessorBufferSpan`, `SaveAsGltf`, `Brutal.Gltf/GltfApi/GltfLoader.Transform.cs`, `FlipAxisImpl`, `SwapAxesImpl`, `Scale`, `samples/Docs/DocsGltf.cs` prints every flip, swap-equivalent and scale assertion).

#### `GltfUtility`

```csharp
public static class GltfUtility
{
    public static Gltf LoadModel(string filePath);
    public static Gltf LoadModel(Stream stream);
    public static Gltf DeserializeModelJson(string fileData);
    public static string SerializeModelJson(this Gltf model);

    public static byte[] OpenEmbeddedImage(this Image image, out string? extension);
    public static bool IsEmbedded(this Image image);
    public static byte[] LoadBinaryBuffer(this Gltf model, int bufferIndex, Func<string, byte[]> externalReferenceSolver);
    public static byte[] LoadBinaryBuffer(this Gltf model, int bufferIndex, string baseFilePath);
    public static Stream OpenImageFile(this Gltf model, int imageIndex, Func<string, byte[]> externalReferenceSolver);
    public static Stream OpenImageFile(this Gltf model, int imageIndex, string baseFilePath);

    public static void SaveModel(this Gltf model, string path);
    public static void SaveModel(this Gltf model, Stream stream);
    public static void SaveBinaryModel(this Gltf model, byte[] buffer, string filePath);
    public static void SaveBinaryModel(this Gltf model, byte[] buffer, Stream stream);
    public static void SaveBinaryModel(this Gltf model, byte[]? buffer, BinaryWriter binaryWriter);
    public static byte[] MergeBuffers(this Gltf model, byte[][] buffers);

    public static void SaveBinaryModelPacked(this Gltf model, string outputFile, string gltfFilePath, byte[]? glbBinChunk = null);
    public static void SaveBinaryModelPacked(this Gltf model, string outputFile, byte[][] buffers, string? gltfFilePath = null);
    public static void SaveBinaryModelPacked(this Gltf model, BinaryWriter binaryWriter, string gltfFilePath, byte[]? glbBinChunk = null);
    public static void SaveBinaryModelPacked(this Gltf model, BinaryWriter binaryWriter, byte[][] buffers, string? gltfFilePath = null);
    public static void SaveBinaryModelPacked(this Gltf model, string outputFile, byte[][] buffers, Func<string, byte[]> externalResolveImage);
    public static void SaveBinaryModelPacked(this Gltf model, BinaryWriter binaryWriter, byte[][] buffers, Func<string, byte[]> externalResolveImage);

    public static void Unpack(string inputFilePath, string outputDirectoryPath);
    public static void Pack(string inputGltfFilePath, string outputGlbFile);
}
```

- **Parameters:** `filePath` and `inputFilePath` are source files. `baseFilePath` is the `.gltf` path used to resolve relative URIs. `externalReferenceSolver` and `externalResolveImage` map a URI to bytes. `buffers` is one pre-loaded byte array per `Gltf.Buffers` entry. `glbBinChunk` supplies the BIN chunk for the first buffer when it has a null URI. `outputDirectoryPath` must already exist.
- **Returns:** `LoadModel` and `DeserializeModelJson` return a `Gltf`. `SerializeModelJson` returns UTF-8 JSON text. `MergeBuffers` returns the combined bytes. The save and pack methods return nothing.
- **Behavior:**
  - `LoadModel` detects GLB by the first four bytes, validates header, version 2 and total length, and reads the JSON chunk. Otherwise it reads the stream as UTF-8 text. Both paths dispose the caller's stream through their reader.
  - `DeserializeModelJson` throws `NullReferenceException` when the serializer returns null. Otherwise it uses the source-generated `GltfJsonContext` options, with reflection-based metadata added only when `JsonSerializer.IsReflectionEnabledByDefault` is true.
  - `SerializeModelJson` omits null properties and writes default-valued non-null properties.
  - `IsEmbedded` reports whether the URI starts with `data:image/`. `OpenEmbeddedImage` accepts only the prefixes `png`, `jpg`, `jpeg` and `ktx2` and returns the base64 payload plus the extension name.
  - `LoadBinaryBuffer` accepts up to three extra bytes beyond the declared `ByteLength`. `OpenImageFile` re-reads the whole underlying buffer on every call.
  - `SaveModel` writes JSON text with a UTF-8 encoder that throws on invalid bytes. `SaveBinaryModel` writes a GLB from an explicit buffer. A null-URI buffer must be the first buffer and there can be at most one.
  - `MergeBuffers` aligns each input to four bytes, concatenates them, points every `BufferView` at buffer zero, and replaces `Buffers` with one entry.
  - `SaveBinaryModelPacked` rewrites every buffer view and non-embedded image into one buffer, clears image URIs, and writes a self-contained GLB. It mutates the model it is given.
  - `Pack` loads a `.gltf` and writes a packed `.glb`. `Unpack` extracts a GLB into a `.gltf`, a `.bin`, and image files, and remaps accessor and image buffer-view references.
- **Threading or ordering:** All members are static and hold no state. `SaveBinaryModelPacked`, `MergeBuffers` and `Unpack` mutate their model, so do not run them while another thread reads it.
- **Exceptions:** `LoadModel` throws `InvalidDataException` for a GLB version other than 2 or a malformed chunk, `FileNotFoundException` for a missing path, and `JsonException` for malformed JSON. `DeserializeModelJson` propagates `JsonException` for missing required properties and `ArgumentException` for invalid array lengths. `OpenEmbeddedImage` throws `ArgumentException` for a URI that is not an embedded image. `LoadBinaryBuffer` throws `InvalidDataException` for a length mismatch. `Unpack` throws `ArgumentNullException` for either argument and `ArgumentException` for a missing input file or output directory. `Pack` throws `ArgumentException` for a missing input file.
- **Verified** (`Brutal.Gltf/GltfApi/GltfUtility.cs`, every listed member, `samples/Docs/DocsGltf.cs` asserts the load, save, pack, unpack, merge and error behaviors).

#### `IExtensionGltfObject`

```csharp
public interface IExtensionGltfObject
{
    public Dictionary<string, object>? Extensions { get; }
}
```

- **Behavior:** Marks a schema type that can hold extension objects. `Gltf`, `Node` and `Material` implement it through their hand-written partial declarations. Deserialized entries hold `JsonElement` values. Programmatically assigned entries can hold any typed object.
- **Verified** (`Brutal.Gltf/GltfApi/IExtensionGltfObject.cs`, `IExtensionGltfObject`, `Gltf.cs`, `Node.cs`, `Material.cs`).

#### `GltfExtensions`

```csharp
public static class GltfExtensions
{
    public static T? GetExtension<T>(this IExtensionGltfObject obj, string extensionName) where T : class;
    public static T? GetExtension<T>(this IExtensionGltfObject obj, string extensionName, JsonTypeInfo<T> jsonTypeInfo) where T : class;
}
```

- **Parameters:** `extensionName` is the extension key, for example `KHR_lights_punctual`. `jsonTypeInfo` optionally supplies trimming-safe metadata for `T`.
- **Returns:** The typed extension object, or null when the map or key is absent.
- **Behavior:** A value already of type `T` is returned as is. A `JsonElement` is deserialized with the supplied metadata or with `GltfUtility`'s options. Any other stored type throws `InvalidCastException`.
- **Verified** (`Brutal.Gltf/GltfApi/IExtensionGltfObject.cs`, `GltfExtensions.GetExtension`, `samples/Docs/DocsGltf.cs` prints the typed, absent and programmatic cases).
- **Unverified:** The remarks state that under trimming or Native AOT `T` must be one of the extension types the library defines. The code resolves unknown types through `GltfUtility.JsonOptions.GetTypeInfo`, which would fail under trimming.

#### `JsonHelpers`

```csharp
public static class JsonHelpers { }
```

- **Behavior:** Container for the four nested converters. It declares no member of its own. The converters read a JSON array of numbers position by position and throw `JsonException` naming the component when a token is not a number. Writing emits a flat array of numbers. All four are registered on `GltfJsonContext`.
- **Verified** (`Brutal.Gltf/GltfApi/JsonHelpers.cs`, `JsonHelpers`, `GltfJsonContext.cs`, `Converters`).

#### `JsonHelpers.Float3JsonConverter`

```csharp
public class Float3JsonConverter : JsonConverter<float3>
{
    public override float3 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);
    public override void Write(Utf8JsonWriter writer, float3 value, JsonSerializerOptions options);
}
```

- **Behavior:** Reads exactly three numbers from one array into `float3` and writes the three components as an array.
- **Exceptions:** `JsonException` for a token other than a number or a missing end of array.
- **Verified** (`Brutal.Gltf/GltfApi/JsonHelpers.cs`, `Float3JsonConverter`).

#### `JsonHelpers.Float4JsonConverter`

```csharp
public class Float4JsonConverter : JsonConverter<float4>
{
    public override float4 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);
    public override void Write(Utf8JsonWriter writer, float4 value, JsonSerializerOptions options);
}
```

- **Behavior:** Reads exactly four numbers into `float4` and writes them as an array. The sample reads a material `baseColorFactor` through this converter.
- **Exceptions:** `JsonException` for a token other than a number or a missing end of array.
- **Verified** (`Brutal.Gltf/GltfApi/JsonHelpers.cs`, `Float4JsonConverter`, `samples/Docs/DocsGltf.cs` prints `baseColorFactor is parsed`).

#### `JsonHelpers.FloatQuatJsonConverter`

```csharp
public class FloatQuatJsonConverter : JsonConverter<floatQuat>
{
    public override floatQuat Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);
    public override void Write(Utf8JsonWriter writer, floatQuat value, JsonSerializerOptions options);
}
```

- **Behavior:** Reads exactly four numbers in X, Y, Z, W order into `floatQuat` and writes them in the same order.
- **Exceptions:** `JsonException` for a token other than a number or a missing end of array.
- **Verified** (`Brutal.Gltf/GltfApi/JsonHelpers.cs`, `FloatQuatJsonConverter`, `samples/Docs/DocsGltf.cs` reads the node rotation).

#### `JsonHelpers.Float4X4JsonConverter`

```csharp
public class Float4X4JsonConverter : JsonConverter<float4x4>
{
    public override float4x4 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);
    public override void Write(Utf8JsonWriter writer, float4x4 value, JsonSerializerOptions options);
}
```

- **Behavior:** Reads 16 numbers into a stack buffer and constructs `float4x4` from them in memory order. Writes `value.AsSpan()` as 16 numbers, so output uses the same order.
- **Exceptions:** `JsonException` for a token other than a number or a missing end of array.
- **Verified** (`Brutal.Gltf/GltfApi/JsonHelpers.cs`, `Float4X4JsonConverter`).

#### `Accessor`

```csharp
public partial class Accessor
{
    public ByteSize ElementSize();
}
```

- **Returns:** One element in bytes, equal to the component size times the component count.
- **Behavior:** Component sizes are 1 for `Byte` and `UnsignedByte`, 2 for `Short` and `UnsignedShort`, and 4 for `UnsignedInt` and `Float`. Type counts are 1 for `Scalar`, 2, 3 and 4 for `Vec2` to `Vec4`, and 4, 9 and 16 for `Mat2` to `Mat4`. A matrix whose column size is not a multiple of four throws, because the glTF column padding is not implemented.
- **Exceptions:** `InvalidOperationException` for an unknown component or accessor type. `NotSupportedException` for `Mat2/byte`, `Mat3/byte` and `Mat3/short`.
- **Verified** (`Brutal.Gltf/GltfApi/Accessor.cs`, `Accessor.ElementSize`, `samples/Docs/DocsGltf.cs` prints the element size and rejection assertions).

Generated members: `BufferView` (`int?`), `ByteOffset` (`int`, default 0), `ComponentType` (required), `Normalized` (`bool`, default false), `Count` (`int`, required, at least 1), `Type` (required, serialized as a string), `Max` and `Min` (`float[]`), `Sparse` (`AccessorSparse`), `Name`, `Extensions` and `Extras`, plus the nested enums `ComponentTypeEnum` and `TypeEnum`. **Verified** (`GeneratedSchema/Accessor.gen.cs`, `Accessor`).

#### `Gltf`

```csharp
public partial class Gltf : IExtensionGltfObject
{
    public LightsPunctualGltfDocumentExtension? LightData { get; }
}
```

- **Returns:** The `KHR_lights_punctual` document extension, or null when the document does not contain it.
- **Behavior:** The getter calls `GetExtension<LightsPunctualGltfDocumentExtension>("KHR_lights_punctual")` once and stores the result in a private field, so later calls return the same object. The property is public and get-only, and the serializer writes it as a top-level `LightData` property.
- **Verified** (`Brutal.Gltf/GltfApi/Gltf.cs`, `Gltf.LightData`, `samples/Docs/DocsGltf.cs` prints the light extension, caching and leak assertions).

Generated members: `ExtensionsUsed` and `ExtensionsRequired` (`string[]`), `Accessors`, `Animations`, `Buffers`, `BufferViews`, `Cameras`, `Images`, `Materials`, `Meshes`, `Nodes`, `Samplers`, `Scenes`, `Skins` and `Textures` (arrays), `Asset` (required), `Scene` (`int?`), `Extensions`, `Extras`. Arrays are null when the property is absent. `Gltf` declares `Extensions` and `Extras` itself rather than inheriting them. **Verified** (`GeneratedSchema/Gltf.gen.cs`, `Gltf`).

#### `Node`

```csharp
public partial class Node : IExtensionGltfObject
{
    public int? LightIndex { get; }
}
```

- **Returns:** The `light` index inside the `KHR_lights_punctual` node extension, or null when the extension or the property is absent.
- **Behavior:** Reads `Extensions["KHR_lights_punctual"]` only when it holds a `JsonElement`, then reads the property `"light"`. A programmatically assigned typed extension object makes the property return null.
- **Verified** (`Brutal.Gltf/GltfApi/Node.cs`, `Node.LightIndex`, `samples/Docs/DocsGltf.cs` prints both `LightIndex` assertions).

Generated members: `Camera` (`int?`), `Children` (`int[]`), `Skin` (`int?`), `Mesh` (`int?`), `Matrix` (`float4x4`, identity), `Rotation` (`floatQuat`, identity), `Scale` (`float3`, one), `Translation` (`float3`, zero), `Weights` (`float[]`), `Name`, `Extensions`, `Extras`. **Verified** (`GeneratedSchema/Node.gen.cs`, backing fields and properties).

#### `Image`

```csharp
public partial class Image
{
    public const string MimeTypePng = "image/png";
    public const string MimeTypeJpeg = "image/jpeg";
    public const string MimeTypeKtx2 = "image/ktx2";
}
```

- **Behavior:** The constants name the MIME types the loader and the packer recognize. `MimeTypeKtx2` is recognized only for packing and MIME classification. `GltfLoader.LoadImage` rejects it.
- **Verified** (`Brutal.Gltf/GltfApi/Image.cs`, the three constants, `Brutal.Gltf/GltfApi/GltfLoader.cs`, `LoadImage`, `samples/Docs/DocsGltf.cs` prints the KTX2 rejection).

Generated members: `Uri` (`string`), `MimeType` (`string`), `BufferView` (`int?`), `Name`, `Extensions`, `Extras`. **Verified** (`GeneratedSchema/Image.gen.cs`, `Image`).

#### `Material`

```csharp
public partial class Material : IExtensionGltfObject { }
```

- **Behavior:** Adds only the extension contract to the generated material class.
- **Verified** (`Brutal.Gltf/GltfApi/Material.cs`, `Material`).

Generated members: `PbrMetallicRoughness`, `NormalTexture`, `OcclusionTexture`, `EmissiveTexture`, `EmissiveFactor` (`float3`, zero), `AlphaMode` (`Opaque`), `AlphaCutoff` (`0.5`), `DoubleSided` (`false`), `Name`, `Extensions`, `Extras`, plus `AlphaModeEnum`. **Verified** (`GeneratedSchema/Material.gen.cs`, backing fields and properties, `samples/Docs/DocsGltf.cs` prints the parsed alpha and PBR assertions).

## Generated bindings

Generator: `unknown`. Every file starts with `// <auto-generated>` and `This code was generated by a tool.`, and no file names the tool. **Verified** (`GeneratedSchema/Accessor.gen.cs`, file header).

Native source: none. The types are generated from the Khronos glTF 2.0 JSON schemas and the schemas for `KHR_draco_mesh_compression`, `KHR_lights_punctual`, the nine `KHR_materials_*` extensions, `KHR_texture_basisu` and `KHR_texture_transform`. **Verified** (`Brutal.Gltf/LICENSES/BRUTAL-GLTF-THIRD-PARTY-NOTICES.txt`).

The generated half supplies every document, extension and helper type in the schema. Classes are mutable with public get and set accessors, `[JsonPropertyName]` maps each member to its glTF name, `[JsonRequired]` marks required properties, and setters validate ranges and minimum array lengths. Each file also carries `ShouldSerialize*` methods, but the configured `System.Text.Json` serializer does not call them. **Verified** (`GeneratedSchema/Gltf.gen.cs`, `ShouldSerializeMeshes`, `GeneratedSchema/Accessor.gen.cs`, `Count` setter, `samples/Docs/DocsGltf.cs` prints default values in the saved JSON).

The five hand-written partial classes above add `LightData`, `LightIndex`, `ElementSize`, the MIME constants and the extension interface. Everything else is generated. **Verified** (`Gltf.cs`, `Node.cs`, `Accessor.cs`, `Image.cs`, `Material.cs`).

Five enums carry `JsonStringEnumConverter` and are written as member names: `Accessor.TypeEnum`, `AnimationChannelTarget.PathEnum`, `AnimationSampler.InterpolationEnum`, `Camera.TypeEnum` and `Material.AlphaModeEnum`. The other eight are numeric and keep the schema integers, for example `"componentType":5126` and `"mode":4`. **Verified** (`GeneratedSchema/Accessor.gen.cs`, `Type` attribute, `GeneratedSchema/MeshPrimitive.gen.cs`, `Mode`, `samples/Docs/DocsGltf.cs` prints `SaveAsGltf writes the numeric primitive mode` and the two string-enum assertions).

55 types are generated only:

| Type | Kind | Role |
| --- | --- | --- |
| `Accessor.ComponentTypeEnum` | enum | Component data type values 5120 to 5126. |
| `Accessor.TypeEnum` | enum | Scalar, vector and matrix element types. |
| `AccessorSparse` | class | Sparse storage block holding indices and values. |
| `AccessorSparseIndices` | class | Sparse index buffer view and component type. |
| `AccessorSparseIndices.ComponentTypeEnum` | enum | Sparse index component types. |
| `AccessorSparseValues` | class | Sparse value buffer view and offset. |
| `Animation` | class | Channels and samplers of one animation. |
| `AnimationChannel` | class | Sampler reference and target node path. |
| `AnimationChannelTarget` | class | Target node index and path. |
| `AnimationChannelTarget.PathEnum` | enum | Translation, rotation, scale, weights. |
| `AnimationSampler` | class | Input, output and interpolation of a sampler. |
| `AnimationSampler.InterpolationEnum` | enum | Linear, step, cubic spline. |
| `Asset` | class | Version, minVersion, generator and copyright. |
| `Buffer` | class | URI, byte length and name of one buffer. |
| `BufferView` | class | Buffer index, offset, length, stride and target. |
| `BufferView.TargetEnum` | enum | Array buffer and element array buffer targets. |
| `Camera` | class | Orthographic or perspective camera. |
| `Camera.TypeEnum` | enum | Perspective and orthographic. |
| `CameraOrthographic` | class | Magnification bounds and clip planes. |
| `CameraPerspective` | class | Aspect ratio, field of view and clip planes. |
| `DracoMeshCompressionGltfMeshPrimitiveExtension` | class | `KHR_draco_mesh_compression` primitive extension. |
| `Extension` | class | Empty placeholder for the schema's extension object. |
| `Extras` | class | Empty placeholder for application data. |
| `GltfChildOfRootProperty` | class | Name, extensions and extras base shape. |
| `GltfProperty` | class | Extensions and extras base shape. |
| `LightsPunctualGltfDocumentExtension` | class | `KHR_lights_punctual` document extension holding lights. |
| `LightsPunctualLightProperties` | class | One punctual light: type, colour, intensity, range, spot. |
| `LightsPunctualLightSpotProperties` | class | Spot cone angles and falloff. |
| `Material.AlphaModeEnum` | enum | Opaque, mask, blend. |
| `MaterialNormalTextureInfo` | class | Normal texture reference with scale. |
| `MaterialOcclusionTextureInfo` | class | Occlusion texture reference with strength. |
| `MaterialPbrMetallicRoughness` | class | Base colour, metalness, roughness and their textures. |
| `MaterialsAnisotropyGltfMaterialExtension` | class | `KHR_materials_anisotropy` material extension. |
| `MaterialsClearcoatGltfMaterialExtension` | class | `KHR_materials_clearcoat` material extension. |
| `MaterialsEmissiveStrengthGltfMaterialExtension` | class | `KHR_materials_emissive_strength` material extension. |
| `MaterialsIridescenceGltfMaterialExtension` | class | `KHR_materials_iridescence` material extension. |
| `MaterialsSheenGltfMaterialExtension` | class | `KHR_materials_sheen` material extension. |
| `MaterialsSpecularGltfMaterialExtension` | class | `KHR_materials_specular` material extension. |
| `MaterialsTransmissionGltfMaterialExtension` | class | `KHR_materials_transmission` material extension. |
| `MaterialsUnlitGltfMaterialExtension` | class | `KHR_materials_unlit` material extension. |
| `MaterialsVolumeGltfMaterialExtension` | class | `KHR_materials_volume` material extension. |
| `Mesh` | class | Primitive array, weights and name. |
| `MeshPrimitive` | class | Attributes, indices, material, mode and morph targets. |
| `MeshPrimitive.ModeEnum` | enum | Points, lines, line loop, line strip, triangles, triangle strip, triangle fan. |
| `Sampler` | class | Minification, magnification and wrap modes. |
| `Sampler.MagFilterEnum` | enum | Nearest and linear. |
| `Sampler.MinFilterEnum` | enum | Nearest and linear, each with both mipmap forms. |
| `Sampler.WrapSEnum` | enum | Clamp to edge, mirrored repeat, repeat. |
| `Sampler.WrapTEnum` | enum | Clamp to edge, mirrored repeat, repeat. |
| `Scene` | class | Root node indices and name. |
| `Skin` | class | Joints, skeleton, inverse bind matrices and name. |
| `Texture` | class | Sampler and source image indices. |
| `TextureBasisuGltfTextureExtension` | class | `KHR_texture_basisu` texture extension. |
| `TextureInfo` | class | Texture index and texture coordinate set. |
| `TextureTransformGltfTextureinfoExtension` | class | `KHR_texture_transform` offset, rotation, scale and coordinate set. |

`GltfJsonContext.gen.cs` declares the internal `JsonSerializerContext` registrations, including one `JsonSerializable` attribute per document and extension root and per nested enum, with `TypeInfoPropertyName` set for each enum. **Verified** (`GeneratedSchema/GltfJsonContext.gen.cs`, `GltfJsonContext`).

## Skipped public types

None. The five shared partial classes are documented above and the remaining 55 generated types are listed in the generated-type table.

## Full type index

[`gltf.index.md`](gltf.index.md) — generated by `python docs/tools/gen_type_index.py Brutal.Gltf --output docs/api/gltf.index.md --enums-output docs/api/gltf.enums.md`.

Full enum member list with values: [`gltf.enums.md`](gltf.enums.md).

## Inferences

None.
